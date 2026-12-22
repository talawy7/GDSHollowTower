// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 29 Nov: Claude added conversations: answers (thank, advice, the tower, her story, why help,
//         rude, goodbye), callbacks to your last answer, trust changes.
//
// The Scribe's AI (GDD 6):
//   Memory        ScribeMemory inside save.json (+ runs, wins, deaths by enemy from SaveData).
//   Mood          state machine: Stranger -> Wary -> Interested -> Ally, and Worried
//                 after 3 early deaths in a row (back to her old mood after a better run).
//   What to say   utility AI: every topic gets  score = relevance x importance x newness,
//                 the best topic wins, then a line she hasn't said recently is picked.
//   Boon          a small help for the next run, at most one per run:
//                 Worried -> +20 max health;  Interested / Ally -> 20% less damage from
//                 the enemy that killed you most.
//   Fallbacks     broken save -> "My ledger is smudged..."; missing blank -> line without it;
//                 nothing to say -> lore or a greeting.
// 22 Dec (Tala): the AI mode. The player can type to her; MorganaLLM asks a language model, which PROPOSES
//   her reply, the player's intent and a boon. ApplyModel() DECIDES: intent friendly/rude/help changes trust like
//   the written answers do, and a boon is given only from the fixed list, at most once per run, never to a rude
//   witch or by a Stranger. MemorySummary() is what the model is told. No model answer -> ModelFallback().

using System.Collections.Generic;
using System.Linq;
using HollowTower.Core;
using HollowTower.Data;
using UnityEngine;

namespace HollowTower.Scribe
{
    public struct ScribeReply
    {
        public string text;
        public string boonText; // null = no boon this time
    }

    public enum ScribeChoiceId { Thank, Advice, Tower, WhoAreYou, WhyHelp, Rude, Goodbye, Teach }

    public struct ScribeChoice
    {
        public ScribeChoiceId id;
        public string label;
        public ScribeChoice(ScribeChoiceId id, string label) { this.id = id; this.label = label; }
    }

    public static class ScribeBrain
    {
        public const string BoonVitality = "vitality";
        public const string BoonLessDamage = "less_damage";
        public const int VitalityAmount = 20;
        public const float LessDamageFactor = 0.8f;
        private const int TrustForInterested = 6;

        private static bool thankedThisVisit, rudeThisVisit, choseSomething;
        private static readonly HashSet<ScribeChoiceId> usedThisVisit = new HashSet<ScribeChoiceId>();
        private static readonly HashSet<string> saidThisVisit = new HashSet<string>();
        private static int adviceThisVisit;
        private static int questionsThisVisit;
        /// <summary>How many things the player can say before only Goodbye is left (keeps each talk short).</summary>
        public const int MaxQuestionsPerVisit = 2;
        /// <summary>How many answers are shown at once (plus Goodbye).</summary>
        public const int MaxChoicesShown = 3;

        private static ScribeMemory M => SaveSystem.Data.scribe;
        private static SaveData Save => SaveSystem.Data;

        public static ScribeMood Mood =>
            System.Enum.TryParse(M.mood, out ScribeMood m) ? m : ScribeMood.Stranger;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => NewVisit();

        /// <summary>New visit to the Cell: she can be thanked again.</summary>
        public static void NewVisit()
        {
            thankedThisVisit = rudeThisVisit = choseSomething = false;
            usedThisVisit.Clear();
            saidThisVisit.Clear();
            adviceThisVisit = 0;
            questionsThisVisit = 0;
        }

        // ---------- run events (called by RunManager) ----------

        public static void OnRunStarted()
        {
            M.activeBoon = M.pendingBoon;
            M.activeBoonEnemy = M.pendingBoonEnemy;
            M.pendingBoon = M.pendingBoonEnemy = "";
            M.runElementUse.Clear();
        }

        public static void OnCast(ElementType element) => ScribeMemory.Add(M.runElementUse, element.ToString(), 1);

        public static void OnRunEnded(bool won, int floorReached, bool reachedBoss)
        {
            foreach (var e in M.runElementUse) ScribeMemory.Add(M.elementUse, e.id, e.count);
            M.runElementUse.Clear();

            M.lastRunRecord = floorReached > Mathf.Max(M.bestFloor, 1);
            if (floorReached > M.bestFloor) M.bestFloor = floorReached;

            M.lastRunWon = won;
            M.lastRunFloor = floorReached;
            M.trust += 1 + (M.lastRunRecord ? 1 : 0) + (won ? 2 : 0);
            if (reachedBoss || won) M.reachedBoss = true;

            bool early = !won && floorReached <= 1;
            M.earlyDeathStreak = early ? M.earlyDeathStreak + 1 : 0;
            M.activeBoon = M.activeBoonEnemy = "";
            UpdateMood();
        }

        // ---------- mood (state machine) ----------

        public static void UpdateMood()
        {
            var current = Mood;
            ScribeMood next;
            if (Save.totalRuns == 0) next = ScribeMood.Stranger;
            else if (M.earlyDeathStreak >= 3) next = ScribeMood.Worried;
            else if (M.reachedBoss || Save.wins > 0) next = ScribeMood.Ally;
            else if (M.trust >= TrustForInterested) next = ScribeMood.Interested;
            else next = ScribeMood.Wary;

            if (next == ScribeMood.Worried && current != ScribeMood.Worried) M.moodBeforeWorried = current.ToString();
            M.mood = next.ToString();
        }

        // ---------- talking (utility AI) ----------

        /// <summary>She picks the best thing to say right now (and maybe gives a boon).</summary>
        public static ScribeReply Talk()
        {
            UpdateMood();
            var mood = Mood;
            var reply = new ScribeReply();

            if (SaveSystem.LoadedBroken && M.timesTalked == 0)
            {
                reply.text = Say(ScribeLines.All.First(l => l.topic == ScribeTopic.Smudged));
            }
            else
            {
                // Score every topic that has a line for her mood.
                ScribeTopic bestTopic = ScribeTopic.Lore;
                float bestScore = -1f;
                foreach (ScribeTopic t in System.Enum.GetValues(typeof(ScribeTopic)))
                {
                    if (t >= ScribeTopic.Thanks) continue; // answers are not opening lines
                    if (!ScribeLines.All.Any(l => l.topic == t && l.Fits(mood))) continue;
                    float score = Relevance(t, mood) * Importance(t, mood) * Newness(t) * Random.Range(0.9f, 1.1f);
                    if (score > bestScore) { bestScore = score; bestTopic = t; }
                }
                reply.text = PickLine(bestTopic, mood) ?? PickLine(ScribeTopic.Lore, mood) ?? PickLine(ScribeTopic.Greeting, mood) ?? "...";
                ScribeMemory.Set(M.topicLastSaid, bestTopic.ToString(), Save.totalRuns);
            }

            reply.boonText = TryGiveBoon(mood);
            M.timesTalked++;
            SaveSystem.Save();
            return reply;
        }

        // ---------- conversation (the player's answers) ----------

        /// <summary>The answers the player can pick right now (Goodbye is always last).</summary>
        public static List<ScribeChoice> GetChoices()
        {
            var mood = Mood;
            var list = new List<ScribeChoice>();
            if (questionsThisVisit >= MaxQuestionsPerVisit)
            {
                list.Add(new ScribeChoice(ScribeChoiceId.Goodbye, "Goodbye."));
                return list;
            }
            // Her lessons (only in the Cell, not during a run). First in the list until you've done them once.
            bool inCell = HollowTower.Run.RunManager.Exists && !HollowTower.Run.RunManager.Instance.InRun;
            if (inCell && !Save.tutorialDone) list.Add(new ScribeChoice(ScribeChoiceId.Teach, "Teach me what you know."));
            if (!thankedThisVisit && !rudeThisVisit) list.Add(new ScribeChoice(ScribeChoiceId.Thank, "Thank you."));
            if (adviceThisVisit < 3) list.Add(new ScribeChoice(ScribeChoiceId.Advice, adviceThisVisit == 0 ? "Any advice?" : "Anything else I should know?"));
            if (!usedThisVisit.Contains(ScribeChoiceId.Tower))
                list.Add(new ScribeChoice(ScribeChoiceId.Tower, M.loreProgress == 0 ? "Tell me about the tower." : "Tell me more about the tower."));
            if (!usedThisVisit.Contains(ScribeChoiceId.WhoAreYou))
                list.Add(new ScribeChoice(ScribeChoiceId.WhoAreYou, M.storyProgress == 0 ? "Who are you?" : "Tell me more about yourself."));
            if ((mood == ScribeMood.Interested || mood == ScribeMood.Ally) && !usedThisVisit.Contains(ScribeChoiceId.WhyHelp))
                list.Add(new ScribeChoice(ScribeChoiceId.WhyHelp, "Why are you helping me?"));
            if (!rudeThisVisit && !thankedThisVisit)
                list.Add(new ScribeChoice(ScribeChoiceId.Rude, mood == ScribeMood.Stranger ? "Why should I listen to a prisoner?" : "Keep your riddles, old woman."));
            if (list.Count > MaxChoicesShown)
            {
                // keep the rude answer visible so the player always has a "bad" option
                int rude = list.FindIndex(c => c.id == ScribeChoiceId.Rude);
                ScribeChoice rudeChoice = rude >= 0 ? list[rude] : default;
                if (rude >= 0) list.RemoveAt(rude);
                int keep = rude >= 0 ? MaxChoicesShown - 1 : MaxChoicesShown;
                if (list.Count > keep) list.RemoveRange(keep, list.Count - keep);
                if (rude >= 0) list.Add(rudeChoice);
            }
            list.Add(new ScribeChoice(ScribeChoiceId.Goodbye, "Goodbye."));
            return list;
        }

        /// <summary>Her answer to the player's choice. endsConversation = true after Goodbye.</summary>
        public static string Choose(ScribeChoiceId id, out bool endsConversation)
        {
            endsConversation = false;
            usedThisVisit.Add(id);
            if (id != ScribeChoiceId.Goodbye) { choseSomething = true; questionsThisVisit++; }
            string text = null;
            switch (id)
            {
                case ScribeChoiceId.Thank:
                    if (!thankedThisVisit) { M.trust++; thankedThisVisit = true; }
                    M.lastAnswer = "thanked";
                    text = PickLine(ScribeTopic.Thanks, Mood);
                    break;

                case ScribeChoiceId.Advice:
                    adviceThisVisit++;
                    text = PickAdvice() ?? PickLine(ScribeTopic.Exhausted, Mood, "exhausted_advice");
                    break;

                case ScribeChoiceId.Tower:
                {
                    var chain = Chain(ScribeTopic.LoreChain);
                    if (Mood == ScribeMood.Stranger && M.loreProgress >= 2) text = PickLine(ScribeTopic.Refuse, Mood);
                    else if (M.loreProgress >= chain.Count) text = PickLine(ScribeTopic.Exhausted, Mood, "exhausted_lore");
                    else text = Say(chain[M.loreProgress++]);
                    break;
                }

                case ScribeChoiceId.WhoAreYou:
                {
                    var chain = Chain(ScribeTopic.Story);
                    var mood = Mood;
                    bool friendly = mood == ScribeMood.Interested || mood == ScribeMood.Ally;
                    bool allowed = !(rudeThisVisit || (M.lastAnswer == "rude" && mood != ScribeMood.Ally))
                                   && (M.storyProgress < 2 || friendly)
                                   && (M.storyProgress < 5 || mood == ScribeMood.Ally);
                    if (!allowed)
                        text = rudeThisVisit || M.lastAnswer == "rude"
                            ? PickLine(ScribeTopic.Refuse, mood, "refuse_4")
                            : PickLine(ScribeTopic.Refuse, mood);
                    else if (M.storyProgress >= chain.Count) text = PickLine(ScribeTopic.Exhausted, mood, "exhausted_story");
                    else text = Say(chain[M.storyProgress++]);
                    break;
                }

                case ScribeChoiceId.WhyHelp:
                    text = PickLine(ScribeTopic.WhyHelp, Mood);
                    break;

                case ScribeChoiceId.Rude:
                    M.trust = Mathf.Max(0, M.trust - 1);
                    M.rudeCount++;
                    M.lastAnswer = "rude";
                    rudeThisVisit = true;
                    text = PickLine(ScribeTopic.Rude, Mood);
                    break;

                case ScribeChoiceId.Goodbye:
                    endsConversation = true;
                    if (!choseSomething) M.lastAnswer = "left"; // walked off without a word
                    text = PickLine(ScribeTopic.Farewell, Mood);
                    break;
            }
            UpdateMood();
            SaveSystem.Save();
            return text ?? "...";
        }

        // ---------- 22 Dec: the language model (MorganaLLM) ----------

        /// <summary>The player can still say something this visit (typed messages count like answers).</summary>
        public static bool CanAskMore => questionsThisVisit < MaxQuestionsPerVisit;

        /// <summary>Her memory as plain facts for the model (no numbers it could invent).</summary>
        public static string MemorySummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Your mood toward her: " + Mood + " (trust " + M.trust + ").");
            sb.AppendLine("Her runs: " + Save.totalRuns + ", wins: " + Save.wins + ", best floor reached: " + (M.bestFloor >= 5 ? "the Warden" : M.bestFloor.ToString()) + " of 4.");
            if (!string.IsNullOrEmpty(Save.lastKiller))
            {
                var k = Save.deathsByEnemy.Find(x => x.id == Save.lastKiller);
                sb.AppendLine("What killed her last: " + Save.lastKiller + (k != null ? " (" + k.count + " times in total)." : "."));
            }
            var deadly = MostDeadlyEnemy();
            if (!string.IsNullOrEmpty(deadly)) sb.AppendLine("What killed her most: " + deadly + ".");
            var fav = FavouriteElement();
            if (fav != null) sb.AppendLine("Her favourite element: " + fav + ".");
            var unused = UnusedElement();
            if (unused != null) sb.AppendLine("An element she never uses: " + unused + ".");
            if (M.earlyDeathStreak > 0) sb.AppendLine("She died early " + M.earlyDeathStreak + " runs in a row.");
            if (!string.IsNullOrEmpty(M.lastAnswer)) sb.AppendLine("Last time she " + (M.lastAnswer == "left" ? "walked off without a word" : M.lastAnswer == "rude" ? "was rude to you" : "thanked you") + ".");
            if (Save.totalRuns == 0) sb.AppendLine("She has not climbed yet.");
            return sb.ToString();
        }

        /// <summary>The code decides what the model's answer does. Returns the boon text, or null for no boon.</summary>
        public static string ApplyModel(string intent, string boon)
        {
            choseSomething = true;
            questionsThisVisit++;
            switch (intent)
            {
                case "friendly":
                    if (!thankedThisVisit) { M.trust++; thankedThisVisit = true; }
                    M.lastAnswer = "thanked";
                    break;
                case "rude":
                    M.trust = Mathf.Max(0, M.trust - 1);
                    M.rudeCount++;
                    M.lastAnswer = "rude";
                    rudeThisVisit = true;
                    break;
                case "help":
                    adviceThisVisit++;
                    break;
            }
            LastLineId = "model_" + intent;
            UpdateMood();

            string boonText = null;
            var mood = Mood;
            bool allowed = Save.totalRuns > 0 && M.lastBoonRun != Save.totalRuns && string.IsNullOrEmpty(M.pendingBoon)
                           && intent != "rude" && mood != ScribeMood.Stranger;
            if (allowed && boon == "less_damage")
            {
                string enemy = MostDeadlyEnemy();
                if (!string.IsNullOrEmpty(enemy)) { M.pendingBoon = BoonLessDamage; M.pendingBoonEnemy = enemy; }
            }
            else if (allowed && boon == "vitality") M.pendingBoon = BoonVitality;
            if (allowed && !string.IsNullOrEmpty(M.pendingBoon))
            {
                M.lastBoonRun = Save.totalRuns;
                boonText = BoonDescription(M.pendingBoon, M.pendingBoonEnemy);
            }
            SaveSystem.Save();
            return boonText;
        }

        /// <summary>No usable model answer: she gives a written line instead (her advice), so play goes on.</summary>
        public static string ModelFallback() => Choose(ScribeChoiceId.Advice, out _);

        /// <summary>Leaving with Esc: counts as walking off if nothing was said.</summary>
        public static void LeaveSilently()
        {
            if (!choseSomething) M.lastAnswer = "left";
            SaveSystem.Save();
        }

        private static List<ScribeLine> Chain(ScribeTopic topic) =>
            ScribeLines.All.Where(l => l.topic == topic).OrderBy(l => l.id).ToList();

        /// <summary>Advice about what actually troubles you first (your killer, unused elements), then general tips.</summary>
        private static string PickAdvice()
        {
            var mood = Mood;
            var pool = ScribeLines.All.Where(l => l.topic == ScribeTopic.Advice && l.Fits(mood) && !saidThisVisit.Contains(l.id)).ToList();
            string killer = string.IsNullOrEmpty(Save.lastKiller) ? null : Save.lastKiller.ToLowerInvariant();
            float Score(ScribeLine l)
            {
                float s = 1f;
                if (killer != null && l.id.StartsWith("advice_" + killer)) s = 3f;
                else if (l.id.StartsWith("advice_goblin") || l.id.StartsWith("advice_knight") || l.id.StartsWith("advice_ghost")) s = 0.6f;
                if (l.id.StartsWith("advice_worried")) s = mood == ScribeMood.Worried ? 3f : 0.3f;
                if (l.id.StartsWith("advice_element")) s = UnusedElement() != null ? 2f : 0.2f;
                if (l.id.StartsWith("advice_altar")) s = CanAffordAnyUpgrade() ? 1.5f : 0.4f;
                int last = ScribeMemory.Get(M.lineLastSaid, l.id);
                float newness = last < 0 ? 1f : Save.totalRuns - last <= 0 ? 0.2f : Save.totalRuns - last == 1 ? 0.5f : 1f;
                return s * newness * Random.Range(0.85f, 1.15f);
            }
            foreach (var line in pool.OrderByDescending(Score))
            {
                string text = Say(line);
                if (text != null) return text;
            }
            return null;
        }

        private static float Relevance(ScribeTopic t, ScribeMood mood)
        {
            switch (t)
            {
                case ScribeTopic.Greeting: return mood == ScribeMood.Stranger ? 1f : 0.3f;
                case ScribeTopic.Death:
                    return Save.totalRuns > 0 && !M.lastRunWon && !string.IsNullOrEmpty(Save.lastKiller) ? 1f : 0f;
                case ScribeTopic.SpellHabits:
                {
                    int total = M.elementUse.Sum(e => e.count);
                    if (total < 15) return 0f;
                    float top = M.elementUse.Max(e => e.count) / (float)total;
                    return top > 0.7f || UnusedElement() != null ? 0.8f : 0.2f;
                }
                case ScribeTopic.NewRecord: return M.lastRunRecord ? 1f : 0f;
                case ScribeTopic.BossHint: return M.reachedBoss || M.lastRunFloor >= 4 ? 0.9f : (mood >= ScribeMood.Interested ? 0.3f : 0f);
                case ScribeTopic.UnlockReminder: return CanAffordAnyUpgrade() ? 0.9f : 0f;
                case ScribeTopic.Lore: return 0.35f;
                case ScribeTopic.Worried: return mood == ScribeMood.Worried ? 1f : 0f;
                case ScribeTopic.Encouragement: return Save.totalRuns >= 5 || Save.wins > 0 ? 0.5f : 0f;
                case ScribeTopic.Reactions: return Save.totalRuns >= 1 ? 0.4f : 0f;
                case ScribeTopic.Callback: return string.IsNullOrEmpty(M.lastAnswer) || M.timesTalked == 0 ? 0f : 0.7f;
                default: return 0f;
            }
        }

        private static float Importance(ScribeTopic t, ScribeMood mood)
        {
            switch (t)
            {
                case ScribeTopic.Worried: return 1.3f;
                case ScribeTopic.Death: return 1f;
                case ScribeTopic.NewRecord: return 1.1f;
                case ScribeTopic.BossHint: return 0.9f;
                case ScribeTopic.UnlockReminder: return 0.8f;
                case ScribeTopic.SpellHabits: return 0.7f;
                case ScribeTopic.Reactions: return 0.6f;
                case ScribeTopic.Encouragement: return mood == ScribeMood.Ally ? 0.8f : 0.5f;
                case ScribeTopic.Greeting: return mood == ScribeMood.Stranger ? 1.5f : 0.5f;
                case ScribeTopic.Callback: return 0.9f;
                default: return 0.4f; // lore
            }
        }

        /// <summary>1 if never said, lower if said this run or last run (so she doesn't repeat herself).</summary>
        private static float Newness(ScribeTopic t)
        {
            int last = ScribeMemory.Get(M.topicLastSaid, t.ToString());
            if (last < 0) return 1f;
            int since = Save.totalRuns - last;
            return since <= 0 ? 0.15f : since == 1 ? 0.6f : 1f;
        }

        private static string PickLine(ScribeTopic topic, ScribeMood mood, string onlyId = null)
        {
            var candidates = ScribeLines.All.Where(l => l.topic == topic && (onlyId != null ? l.id == onlyId : l.Fits(mood))).ToList();
            // Enemy-specific death tips first, if that enemy killed you.
            if (topic == ScribeTopic.Death && !string.IsNullOrEmpty(Save.lastKiller))
            {
                string key = "death_" + Save.lastKiller.ToLowerInvariant();
                var specific = candidates.Where(l => l.id == key).ToList();
                if (specific.Count > 0 && Random.value < 0.5f) candidates = specific;
                else candidates.RemoveAll(l => (l.id == "death_goblin" || l.id == "death_knight" || l.id == "death_ghost") && l.id != key);
            }
            if (topic == ScribeTopic.Callback)
                candidates = candidates.Where(l => l.id.StartsWith("callback_" + M.lastAnswer)).ToList();
            // Least recently said first; never-said lines win.
            candidates = candidates.OrderBy(l => ScribeMemory.Get(M.lineLastSaid, l.id)).ThenBy(_ => Random.value).ToList();
            foreach (var line in candidates)
            {
                string text = Say(line);
                if (text != null) return text;
            }
            return null;
        }

        /// <summary>Fills the blanks and remembers that the line was said. Null if it can't be used.</summary>
        /// <summary>Id of the last line she said (the dialogue picks her face from it).</summary>
        public static string LastLineId { get; private set; } = "";

        private static string Say(ScribeLine line)
        {
            LastLineId = line.id ?? "";
            string text = Fill(line);
            if (text == null) return null;
            ScribeMemory.Set(M.lineLastSaid, line.id, Save.totalRuns);
            saidThisVisit.Add(line.id);
            return text;
        }

        private static string Fill(ScribeLine line)
        {
            var values = new Dictionary<string, string>();
            string killer = Save.lastKiller;
            int killerCount = 0;
            if (!string.IsNullOrEmpty(killer))
            {
                var k = Save.deathsByEnemy.Find(x => x.id == killer);
                killerCount = k != null ? k.count : 0;
            }
            if (!string.IsNullOrEmpty(killer)) values["enemy"] = killer;
            if (killerCount > 0) values["count"] = killerCount.ToString();
            if (M.lastRunFloor > 0) values["floor"] = M.lastRunFloor >= 5 ? "the Warden" : M.lastRunFloor.ToString();
            if (M.bestFloor > 0) values["best"] = M.bestFloor >= 5 ? "of the Warden" : M.bestFloor.ToString();
            if (Save.totalRuns > 0) { values["runs"] = Save.totalRuns.ToString(); values["nextRun"] = (Save.totalRuns + 1).ToString(); }
            var fav = FavouriteElement();
            if (fav != null) values["element"] = fav;
            var unused = UnusedElement();
            if (unused != null) values["unusedElement"] = unused;
            if (Save.soulInk > 0) values["ink"] = Save.soulInk.ToString();
            if (M.earlyDeathStreak > 0) values["streak"] = M.earlyDeathStreak.ToString();
            var boonEnemy = !string.IsNullOrEmpty(M.pendingBoonEnemy) ? M.pendingBoonEnemy : MostDeadlyEnemy();
            if (!string.IsNullOrEmpty(boonEnemy)) values["boonEnemy"] = boonEnemy;

            // "Floor {floor}" / "floor {best}" need the plain number, even on the Warden's floor.
            if (M.lastRunFloor > 0 && (line.text.Contains("Floor {floor}") || line.text.Contains("floor {floor}"))) values["floor"] = M.lastRunFloor.ToString();
            if (M.bestFloor > 0 && (line.text.Contains("Floor {best}") || line.text.Contains("floor {best}"))) values["best"] = M.bestFloor.ToString();

            string result = line.text;
            foreach (var kv in values) result = result.Replace("{" + kv.Key + "}", kv.Value);
            if (result.Contains("{")) return line.fallback; // a blank is missing: use the version without it
            return result;
        }

        // ---------- boons ----------

        private static string TryGiveBoon(ScribeMood mood)
        {
            if (Save.totalRuns == 0 || M.lastBoonRun == Save.totalRuns || !string.IsNullOrEmpty(M.pendingBoon)) return null;
            string enemy = MostDeadlyEnemy();
            if (mood == ScribeMood.Worried)
            {
                if (!string.IsNullOrEmpty(enemy)) { M.pendingBoon = BoonLessDamage; M.pendingBoonEnemy = enemy; }
                else M.pendingBoon = BoonVitality;
            }
            else if ((mood == ScribeMood.Interested || mood == ScribeMood.Ally) && !string.IsNullOrEmpty(enemy) && Random.value < 0.6f)
            {
                M.pendingBoon = BoonLessDamage;
                M.pendingBoonEnemy = enemy;
            }
            else return null;
            M.lastBoonRun = Save.totalRuns;
            return BoonDescription(M.pendingBoon, M.pendingBoonEnemy);
        }

        public static string BoonDescription(string boon, string enemy) => boon switch
        {
            BoonVitality => $"+{VitalityAmount} max health for your next run.",
            BoonLessDamage => $"Take {Mathf.RoundToInt((1f - LessDamageFactor) * 100f)}% less damage from {enemy}s in your next run.",
            _ => null,
        };

        /// <summary>Adds the boon of the run in progress to the buffs (called by RunManager).</summary>
        public static void ApplyActiveBoon(RunBuffs b)
        {
            if (M.activeBoon == BoonVitality) b.maxHealthBonus += VitalityAmount;
            else if (M.activeBoon == BoonLessDamage && !string.IsNullOrEmpty(M.activeBoonEnemy))
            {
                b.boonEnemy = M.activeBoonEnemy;
                b.boonDamageTaken = LessDamageFactor;
            }
        }

        // ---------- memory helpers ----------

        private static string MostDeadlyEnemy()
        {
            var list = Save.deathsByEnemy.Where(d => d.id != "gave up" && d.id != "something" && d.id != "unknown").ToList();
            return list.Count == 0 ? null : list.OrderByDescending(d => d.count).First().id;
        }

        private static string FavouriteElement()
        {
            if (M.elementUse.Count == 0) return null;
            return M.elementUse.OrderByDescending(e => e.count).First().id;
        }

        private static string UnusedElement()
        {
            if (M.elementUse.Sum(e => e.count) < 15) return null;
            foreach (var name in new[] { "Lightning", "Ice", "Fire" })
                if (ScribeMemory.Get(M.elementUse, name) <= 0) return name;
            return null;
        }

        private static bool CanAffordAnyUpgrade()
        {
            foreach (var u in PermanentUpgrades.All)
                if (PermanentUpgrades.CanBuy(u)) return true;
            return false;
        }
    }
}
