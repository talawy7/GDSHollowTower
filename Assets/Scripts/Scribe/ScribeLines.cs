// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 29 Nov: Claude added conversations (advice, the tower's story, her story, rude answers,
//         farewells, callbacks) — about 140 lines.
//
// Everything the Scribe can say (GDD 6.4). Each line belongs to a topic and the
// moods it fits (none = any mood). Blanks in {braces} are filled from her memory;
// if a blank can't be filled, "fallback" is used instead (GDD 6.6).
// Edit, add or remove lines freely — keep each id unique.
// Lines in LoreChain and Story are told in order (one per question, over many visits).
//
// Blanks: {enemy} {count} {floor} {best} {runs} {nextRun} {element} {unusedElement}
//         {ink} {streak} {boonEnemy}

using System.Collections.Generic;

namespace HollowTower.Scribe
{
    public enum ScribeTopic
    {
        // Opening line (picked by the utility AI)
        Greeting, Death, SpellHabits, NewRecord, BossHint, UnlockReminder,
        Lore, Worried, Encouragement, Reactions, Callback,
        // Answers to the player's choices
        Thanks, Advice, LoreChain, Story, WhyHelp, Rude, Farewell, Refuse, Exhausted,
        Smudged,
    }

    public class ScribeLine
    {
        public string id;
        public ScribeTopic topic;
        public ScribeMood[] moods;     // empty = any mood
        public string text;
        public string fallback;        // used when a blank can't be filled (can be null)

        public bool Fits(ScribeMood m)
        {
            if (moods == null || moods.Length == 0) return true;
            foreach (var x in moods) if (x == m) return true;
            return false;
        }
    }

    public static class ScribeLines
    {
        private static readonly ScribeMood S = ScribeMood.Stranger, W = ScribeMood.Wary, I = ScribeMood.Interested,
                                           A = ScribeMood.Ally, Wo = ScribeMood.Worried;

        private static ScribeLine L(string id, ScribeTopic t, string text, string fallback = null, params ScribeMood[] moods)
            => new ScribeLine { id = id, topic = t, text = text, fallback = fallback, moods = moods };

        public static readonly List<ScribeLine> All = new List<ScribeLine>
        {
            // ================= OPENING LINES =================

            // --- greetings ---
            L("greet_stranger_1", ScribeTopic.Greeting, "Another witch for the tower. Walk into the light, and try not to die on the first floor.", null, S),
            L("greet_stranger_2", ScribeTopic.Greeting, "Left click to cast. Hold E for something bigger. Q when the chains are full. That's all I'll tell a stranger.", null, S),
            L("greet_stranger_3", ScribeTopic.Greeting, "Don't stare. You'll be chained to something soon enough.", null, S),
            L("greet_wary_1", ScribeTopic.Greeting, "You again. Run {nextRun}, is it?", "You again.", W),
            L("greet_wary_2", ScribeTopic.Greeting, "Back so soon. The ink on your last page is still wet.", null, W),
            L("greet_wary_3", ScribeTopic.Greeting, "Hm. Still breathing. That's more than most.", null, W),
            L("greet_wary_4", ScribeTopic.Greeting, "I was in the middle of a sentence. Make it quick.", null, W),
            L("greet_int_1", ScribeTopic.Greeting, "Ah. I was hoping you'd come back.", null, I),
            L("greet_int_2", ScribeTopic.Greeting, "Sit for a moment. I've been reading your pages.", null, I),
            L("greet_int_3", ScribeTopic.Greeting, "There you are. I saved you a blank page.", null, I),
            L("greet_ally_1", ScribeTopic.Greeting, "My favourite chapter walks in.", null, A),
            L("greet_ally_2", ScribeTopic.Greeting, "Witch. Friend. The tower whispers your name now.", null, A),
            L("greet_ally_3", ScribeTopic.Greeting, "Come, come. Tell me everything — no, wait, I already wrote it.", null, A),
            L("greet_worried_1", ScribeTopic.Greeting, "You're shaking. Sit. The tower can wait a moment.", null, Wo),

            // --- death ---
            L("death_1", ScribeTopic.Death, "{enemy} again. That's {count} times now, witch.", "Dead again. I'm running out of ink for you.", W, I, A, Wo),
            L("death_2", ScribeTopic.Death, "The {enemy} got you. I wrote it down. I always write it down.", "You died. I wrote it down.", W, I),
            L("death_3", ScribeTopic.Death, "{count} pages, all ending with a {enemy}. Change the ending.", null, I, A),
            L("death_4", ScribeTopic.Death, "Floor {floor}. That's where your page went dark.", "Your page went dark again.", W, I, A, Wo),
            L("death_goblin", ScribeTopic.Death, "Goblins come in packs. Don't let them circle you — dodge through, not back.", null, W, I, A, Wo),
            L("death_knight", ScribeTopic.Death, "The Knight raises his blade before he swings. When you see the warning, move.", null, W, I, A, Wo),
            L("death_ghost", ScribeTopic.Death, "Ghosts hate being chased. Close the distance, or break their line of sight.", null, W, I, A, Wo),
            L("death_ally", ScribeTopic.Death, "Even the best stories have bad pages. The {enemy} was one of them.", null, A),

            // --- spell habits ---
            L("habit_1", ScribeTopic.SpellHabits, "Always {element}... Have you even tried {unusedElement}?", null, W, I, A),
            L("habit_2", ScribeTopic.SpellHabits, "Your pages smell of {element}. Burn something new, mix your elements.", null, I, A),
            L("habit_3", ScribeTopic.SpellHabits, "Two elements on one enemy make a reaction. That's where the real damage hides.", null, W, I, A),

            // --- new record ---
            L("record_1", ScribeTopic.NewRecord, "Floor {best}. You've never been this far.", "Further than ever. Good.", W, I, A),
            L("record_2", ScribeTopic.NewRecord, "Floor {best}! I had to turn a page to keep up with you.", null, I, A),
            L("record_3", ScribeTopic.NewRecord, "Floor {best}. Hm. Maybe you're not like the others.", null, W),

            // --- boss ---
            L("boss_1", ScribeTopic.BossHint, "The Warden's chains drag on the floor before he swings. Watch them.", null, I, A),
            L("boss_2", ScribeTopic.BossHint, "The Warden keeps the key on his belt. Bring him down and the door is yours.", null, I, A),
            L("boss_3", ScribeTopic.BossHint, "You reached him. Next time, save your chains for when his guards gather.", null, A),

            // --- Soul Ink / altar ---
            L("ink_1", ScribeTopic.UnlockReminder, "You have {ink} Soul Ink. Spend it at the altar — press Tab.", "You have Soul Ink to spend. The altar is waiting — press Tab.", W, I, A, Wo),
            L("ink_2", ScribeTopic.UnlockReminder, "{ink} Soul Ink in your pockets. The altar could write you something stronger.", null, I, A),
            L("ink_3", ScribeTopic.UnlockReminder, "Ink that isn't spent is just a stain. Go to the altar.", null, W, I, A),

            // --- lore openers ---
            L("lore_1", ScribeTopic.Lore, "I used to be the scribe here. Now I'm chained to my own book.", null),
            L("lore_4", ScribeTopic.Lore, "Soul Ink is what's left of the ones who didn't make it. Use it well.", null, W, I, A),
            L("lore_5", ScribeTopic.Lore, "Every floor below is a different nightmare. The tower shuffles them like cards.", null, W, I, A),
            L("lore_6", ScribeTopic.Lore, "I can't leave. But my words can follow you out.", null, A),
            L("lore_7", ScribeTopic.Lore, "The light by the door is the only warm thing in this tower. Walk into it.", null, S, W),
            L("lore_8", ScribeTopic.Lore, "Listen. The walls breathe at night. You get used to it.", null, W, I),

            // --- worried ---
            L("worried_1", ScribeTopic.Worried, "{streak} times in a row on the first floor. Slow down. Dodge more, cast from further away.", "You keep falling early. Slow down.", Wo),
            L("worried_2", ScribeTopic.Worried, "Breathe, witch. Take the healing card if it comes. Pride won't open the door.", null, Wo),
            L("worried_3", ScribeTopic.Worried, "Here. A little of my ink, so the {boonEnemy} hurts you less next time.", "Here. A little of my ink, to keep you standing.", Wo),

            // --- encouragement ---
            L("enc_1", ScribeTopic.Encouragement, "You're getting faster. I can hear it in your footsteps.", null, I, A),
            L("enc_2", ScribeTopic.Encouragement, "{runs} runs. Most give up long before this.", "Most give up long before this.", I, A),
            L("enc_escaped", ScribeTopic.Encouragement, "You escaped once. The tower remembers, and so do I. Do it again.", null, A),

            // --- reactions ---
            L("react_1", ScribeTopic.Reactions, "Fire on ice shatters it. Lightning on fire overloads. Ice and lightning... they hold a charge.", null, W, I, A),
            L("react_2", ScribeTopic.Reactions, "An enemy keeps your element on it for a few moments. Hit it with another before it fades.", null, I, A),

            // --- callbacks: how you treated her last time ---
            L("callback_thanked_1", ScribeTopic.Callback, "You thanked me last time. I haven't forgotten. Nobody says that here.", null, W, I),
            L("callback_thanked_2", ScribeTopic.Callback, "The polite one. Good. Manners are a kind of armour.", null, W, I, A),
            L("callback_left_1", ScribeTopic.Callback, "Last time you walked off without a word. I wrote that down too.", null, W, I),
            L("callback_left_2", ScribeTopic.Callback, "Ah, the one who leaves mid-sentence. Will you stay this time?", null, W, I, A),
            L("callback_rude_1", ScribeTopic.Callback, "You called me names last time. The ink remembers, witch.", null, S, W, I, Wo),
            L("callback_rude_2", ScribeTopic.Callback, "Back to insult the old woman again?", null, S, W, I, Wo),
            L("callback_rude_ally", ScribeTopic.Callback, "You were sharp with me last time. I'll forgive it. Friends do.", null, A),

            // ================= ANSWERS =================

            // --- "Thank you." ---
            L("thanks_1", ScribeTopic.Thanks, "Thank me by coming back alive.", null),
            L("thanks_2", ScribeTopic.Thanks, "Polite. Rare, in here.", null, S, W),
            L("thanks_3", ScribeTopic.Thanks, "You're welcome, friend.", null, I, A),
            L("thanks_4", ScribeTopic.Thanks, "Don't thank me. Thank the ones whose ink you carry.", null, W, I),
            L("thanks_5", ScribeTopic.Thanks, "...It's been a long time since someone said that to me.", null, I, A),
            L("thanks_6", ScribeTopic.Thanks, "Hmph. Fine. You're welcome.", null, S, W),

            // --- "Any advice?" ---
            L("advice_goblin_1", ScribeTopic.Advice, "Goblins are fast but fragile. A Nova in the middle of a pack ends the argument.", null),
            L("advice_goblin_2", ScribeTopic.Advice, "When goblins rush you, don't run into a corner. Run in circles and let them bunch up.", null),
            L("advice_goblin_3", ScribeTopic.Advice, "Chain Reaction pulls them together. Goblins in a pile burn very well.", null),
            L("advice_knight_1", ScribeTopic.Advice, "Knights are slow. Never stand in front of one. Hit, step aside, hit again.", null),
            L("advice_knight_2", ScribeTopic.Advice, "A frozen Knight can't swing. Ice first, then everything else.", null),
            L("advice_knight_3", ScribeTopic.Advice, "The Knight's armour shatters well. Freeze him, then burn him.", null),
            L("advice_ghost_1", ScribeTopic.Advice, "Ghosts shoot from afar. Use pillars and walls — they can't hit what they can't see.", null),
            L("advice_ghost_2", ScribeTopic.Advice, "Projectiles fly far. Ghosts don't like being hunted from a distance either.", null),
            L("advice_ghost_3", ScribeTopic.Advice, "Kill the ghosts first. A room is calmer when nothing is shooting at you.", null),
            L("advice_react_1", ScribeTopic.Advice, "Freeze something, then hit it with fire. The ice shatters, and so does whatever was inside.", null),
            L("advice_react_2", ScribeTopic.Advice, "Fire and lightning together make an Overload. Everything nearby gets thrown back and stunned.", null),
            L("advice_react_3", ScribeTopic.Advice, "Ice and lightning: Charged Freeze. The enemy freezes and keeps taking shocks.", null),
            L("advice_element_1", ScribeTopic.Advice, "You never use {unusedElement}. Try it for one run. Just one.", null),
            L("advice_element_2", ScribeTopic.Advice, "You lean on {element} too much. A second element turns damage into reactions.", null),
            L("advice_dodge_1", ScribeTopic.Advice, "You can't be hurt while you dodge. Learn the rhythm: their swing, your space bar.", null),
            L("advice_dodge_2", ScribeTopic.Advice, "Don't dodge early. Wait for the attack, then slip through it.", null),
            L("advice_e_1", ScribeTopic.Advice, "Hold E and scroll to pick your delivery. Orb pierces, Nova bursts. Choose before you need it.", null),
            L("advice_q_1", ScribeTopic.Advice, "Save Chain Reaction for crowds. Wasting it on one enemy is wasting ink.", null),
            L("advice_reward_1", ScribeTopic.Advice, "Pick rewards for the elements you actually use. A fire card does nothing for an ice witch.", null),
            L("advice_reward_2", ScribeTopic.Advice, "Glass Cannon is tempting. Take it only if you never get hit. You get hit.", null),
            L("advice_altar_1", ScribeTopic.Advice, "The altar's upgrades stay forever. Even a small one adds up over many deaths.", null),
            L("advice_boss_1", ScribeTopic.Advice, "Before the Warden, keep your Chain Reaction full. You'll want it when his guards come.", null, I, A),
            L("advice_worried_1", ScribeTopic.Advice, "Fight at the edge of the room, not the middle. Fewer enemies can reach you at once.", null),
            L("advice_worried_2", ScribeTopic.Advice, "Take Thicker Binding or Mended Pages if you see them. Living longer is the best damage.", null),

            // --- "Tell me about the tower." (told in order over many visits) ---

            // --- "Who are you?" (told in order, needs trust) ---

            // --- "Why are you helping me?" ---
            L("why_1", ScribeTopic.WhyHelp, "Because every witch who escapes is a page the Warden can't burn.", null, I, A),
            L("why_2", ScribeTopic.WhyHelp, "Because you keep coming back. Stubbornness is the only magic the tower can't break.", null, I, A),
            L("why_3", ScribeTopic.WhyHelp, "Because I'm tired of writing endings. I'd like to write one that's happy.", null, A),
            L("why_4", ScribeTopic.WhyHelp, "Don't get sentimental. You're useful to me. ...And maybe a little more than that.", null, A),

            // --- rude answer ---
            L("rude_1", ScribeTopic.Rude, "Rude. I'll remember that. I remember everything.", null),
            L("rude_2", ScribeTopic.Rude, "Insult the only one who knows the way out. Clever witch.", null, S, W, Wo),
            L("rude_3", ScribeTopic.Rude, "Hm. I've been called worse by better prisoners.", null, W, I),
            L("rude_4", ScribeTopic.Rude, "That hurt more than I'll admit. Go. Fight. Come back nicer.", null, I, A),
            L("rude_5", ScribeTopic.Rude, "My ink is wasted on you today.", null, S, W),

            // --- not enough trust yet ---
            L("refuse_1", ScribeTopic.Refuse, "That's not a story for strangers. Survive a few floors first.", null, S),
            L("refuse_2", ScribeTopic.Refuse, "Earn it, witch. Then ask again.", null, S, W),
            L("refuse_3", ScribeTopic.Refuse, "Maybe another day. When I know you'll still be alive tomorrow.", null, W, Wo),
            L("refuse_4", ScribeTopic.Refuse, "You were rude to me. Secrets are for friends.", null),

            // --- nothing more to tell ---
            L("exhausted_lore", ScribeTopic.Exhausted, "I've told you everything I know about the tower. The rest you'll have to see yourself.", null),
            L("exhausted_story", ScribeTopic.Exhausted, "That's all of my story. The ending is up to you now.", null),
            L("exhausted_advice", ScribeTopic.Exhausted, "I've no more advice today. Go and use what I gave you.", null),

            // --- "Goodbye." ---
            L("bye_stranger_1", ScribeTopic.Farewell, "Go on, then. The light is that way.", null, S),
            L("bye_stranger_2", ScribeTopic.Farewell, "Off you go. I'll start a fresh page for you.", null, S),
            L("bye_wary_1", ScribeTopic.Farewell, "Don't die stupidly.", null, W),
            L("bye_wary_2", ScribeTopic.Farewell, "Mind the goblins. And the knights. And everything else.", null, W),
            L("bye_int_1", ScribeTopic.Farewell, "Come back with a good story.", null, I),
            L("bye_int_2", ScribeTopic.Farewell, "I'll keep the ink warm for you.", null, I),
            L("bye_ally_1", ScribeTopic.Farewell, "Go, friend. Make the Warden regret building stairs.", null, A),
            L("bye_ally_2", ScribeTopic.Farewell, "I'll be right here. Where else would I be?", null, A),
            L("bye_worried_1", ScribeTopic.Farewell, "Slowly, this time. Promise me.", null, Wo),
            L("bye_worried_2", ScribeTopic.Farewell, "Breathe before every room. I mean it.", null, Wo),

            // --- broken memory (GDD 6.6) ---

            // ================= WRITTEN BATCH 2 (reviewed by Tala) =================
            // --- Greeting ---
            L("greet_stranger_01", ScribeTopic.Greeting, "Another prisoner. I wondered when they would send one.", null, S),
            L("greet_stranger_02", ScribeTopic.Greeting, "You may sit. Do not touch the book.", null, S),
            L("greet_stranger_03", ScribeTopic.Greeting, "Still breathing, I see. How fortunate.", null, S),
            L("greet_stranger_04", ScribeTopic.Greeting, "I suppose introductions are pointless in a place like this.", null, S),
            L("greet_wary_01", ScribeTopic.Greeting, "You again. The tower hasn't finished with you, then.", null, W),
            L("greet_wary_02", ScribeTopic.Greeting, "Back already? I was enjoying the silence.", null, W),
            L("greet_wary_03", ScribeTopic.Greeting, "What is it this time, witch?", null, W),
            L("greet_wary_04", ScribeTopic.Greeting, "Make yourself comfortable. Not too comfortable.", null, W),
            L("greet_interested_01", ScribeTopic.Greeting, "Ah, there you are. I wondered how far you would get.", null, I),
            L("greet_interested_02", ScribeTopic.Greeting, "You look different. The tower is teaching you something, then.", null, I),
            L("greet_interested_03", ScribeTopic.Greeting, "Sit. I have been thinking about your little escape.", null, I),
            L("greet_interested_04", ScribeTopic.Greeting, "I was beginning to miss the sound of your footsteps.", null, I),
            L("greet_ally_01", ScribeTopic.Greeting, "There you are, child. Come, rest a moment.", null, A),
            L("greet_ally_02", ScribeTopic.Greeting, "Good. I was hoping to see you again.", null, A),
            L("greet_ally_03", ScribeTopic.Greeting, "The cell feels rather empty without your complaints.", null, A),
            L("greet_ally_04", ScribeTopic.Greeting, "Welcome back, little witch. The book can wait.", null, A),
            L("greet_worried_01", ScribeTopic.Greeting, "Sit down. You look dreadful.", null, Wo),
            L("greet_worried_02", ScribeTopic.Greeting, "Again? Let me see your hands.", null, Wo),
            L("greet_worried_03", ScribeTopic.Greeting, "You need rest more than another battle.", null, Wo),
            L("greet_worried_04", ScribeTopic.Greeting, "Before you say anything, breathe. The stairs are not going anywhere.", null, Wo),

            // --- Death ---
            L("death_stranger_01", ScribeTopic.Death, "Killed by {enemy}. An unpleasant introduction to the tower.", null, S),
            L("death_stranger_02", ScribeTopic.Death, "Floor {floor}. Well, everyone begins somewhere.", null, S),
            L("death_stranger_03", ScribeTopic.Death, "Death rarely keeps its promises here.", null, S),
            L("death_stranger_04", ScribeTopic.Death, "You died. And yet, here you stand. Get used to it.", null, S),
            L("death_wary_01", ScribeTopic.Death, "{enemy} sent you back? Perhaps pay more attention next time.", null, W),
            L("death_wary_02", ScribeTopic.Death, "Floor {floor}, was it? There is little glory in dying on a staircase.", null, W),
            L("death_wary_03", ScribeTopic.Death, "I heard you fall. You were not particularly quiet about it.", null, W),
            L("death_wary_04", ScribeTopic.Death, "The tower has patience. You should learn from it.", null, W),
            L("death_interested_01", ScribeTopic.Death, "So {enemy} was your undoing. Remember how it happened.", null, I),
            L("death_interested_02", ScribeTopic.Death, "You reached floor {floor}. At least your death taught you something.", null, I),
            L("death_interested_03", ScribeTopic.Death, "Every defeat leaves a lesson. Try not to leave yours upstairs.", null, I),
            L("death_interested_04", ScribeTopic.Death, "Back among the living. More or less.", null, I),
            L("death_ally_01", ScribeTopic.Death, "There you are. I feared the tower might keep you this time.", null, A),
            L("death_ally_02", ScribeTopic.Death, "{enemy} may have beaten you, child. That does not make it stronger than you.", null, A),
            L("death_ally_03", ScribeTopic.Death, "Floor {floor}. You fought well to reach it.", null, A),
            L("death_ally_04", ScribeTopic.Death, "Death is cruel enough. There is no need to punish yourself as well.", null, A),
            L("death_worried_01", ScribeTopic.Death, "Another death. These returns are becoming far too familiar.", null, Wo),
            L("death_worried_02", ScribeTopic.Death, "{enemy} again? Change your approach before you face it.", null, Wo),
            L("death_worried_03", ScribeTopic.Death, "Whatever happened on floor {floor}, leave it there for a moment.", null, Wo),
            L("death_worried_04", ScribeTopic.Death, "You return each time, but I do not know what these deaths take from you.", null, Wo),

            // --- SpellHabits ---
            L("spellhabits_stranger_01", ScribeTopic.SpellHabits, "You favour {element}. A predictable habit, perhaps.", null, S),
            L("spellhabits_stranger_02", ScribeTopic.SpellHabits, "I have yet to see you use {unusedElement}. Is there a reason?", null, S),
            L("spellhabits_stranger_03", ScribeTopic.SpellHabits, "There are other elements besides {element}, you know.", null, S),
            L("spellhabits_stranger_04", ScribeTopic.SpellHabits, "Familiar magic is comfortable. Comfort rarely survives this tower.", null, S),
            L("spellhabits_wary_01", ScribeTopic.SpellHabits, "{element} again. Even the goblins must expect it by now.", null, W),
            L("spellhabits_wary_02", ScribeTopic.SpellHabits, "Does {unusedElement} offend you somehow?", null, W),
            L("spellhabits_wary_03", ScribeTopic.SpellHabits, "You wield {element} as though the other elements have insulted your family.", null, W),
            L("spellhabits_wary_04", ScribeTopic.SpellHabits, "A favourite spell is useful. Depending on it entirely is foolish.", null, W),
            L("spellhabits_interested_01", ScribeTopic.SpellHabits, "Your {element} magic is becoming rather impressive.", null, I),
            L("spellhabits_interested_02", ScribeTopic.SpellHabits, "Try {unusedElement} sometime. You may discover something worth keeping.", null, I),
            L("spellhabits_interested_03", ScribeTopic.SpellHabits, "You seem comfortable with {element}. I wonder what else you could master.", null, I),
            L("spellhabits_interested_04", ScribeTopic.SpellHabits, "Your habits are beginning to resemble a fighting style.", null, I),
            L("spellhabits_ally_01", ScribeTopic.SpellHabits, "{element} suits you, little witch. Though I would not neglect the others.", null, A),
            L("spellhabits_ally_02", ScribeTopic.SpellHabits, "I would like to see what you could do with {unusedElement}.", null, A),
            L("spellhabits_ally_03", ScribeTopic.SpellHabits, "Your command of {element} has grown. I hope you have noticed.", null, A),
            L("spellhabits_ally_04", ScribeTopic.SpellHabits, "Make your magic serve you, child. Never the other way around.", null, A),
            L("spellhabits_worried_01", ScribeTopic.SpellHabits, "Perhaps {element} alone is not enough to keep you alive.", null, Wo),
            L("spellhabits_worried_02", ScribeTopic.SpellHabits, "You have avoided {unusedElement} long enough. Give it a chance.", null, Wo),
            L("spellhabits_worried_03", ScribeTopic.SpellHabits, "Familiar spells can become dangerous habits.", null, Wo),
            L("spellhabits_worried_04", ScribeTopic.SpellHabits, "Change your magic before the tower forces you to.", null, Wo),

            // --- NewRecord ---
            L("newrecord_stranger_01", ScribeTopic.NewRecord, "Floor {best}. Better than before, apparently.", null, S),
            L("newrecord_stranger_02", ScribeTopic.NewRecord, "A new height. Do not mistake it for freedom.", null, S),
            L("newrecord_stranger_03", ScribeTopic.NewRecord, "I shall mark floor {best} in the book.", null, S),
            L("newrecord_stranger_04", ScribeTopic.NewRecord, "You climbed farther. Interesting.", null, S),
            L("newrecord_wary_01", ScribeTopic.NewRecord, "Floor {best}? Perhaps I underestimated you.", null, W),
            L("newrecord_wary_02", ScribeTopic.NewRecord, "A new record. Try not to become unbearable about it.", null, W),
            L("newrecord_wary_03", ScribeTopic.NewRecord, "Well, floor {best}. At least the stairs are getting some use.", null, W),
            L("newrecord_wary_04", ScribeTopic.NewRecord, "You have improved. I suppose even I must admit that.", null, W),
            L("newrecord_interested_01", ScribeTopic.NewRecord, "Floor {best}. You are beginning to make a habit of surprising me.", null, I),
            L("newrecord_interested_02", ScribeTopic.NewRecord, "Another page for your accomplishments. How curious.", null, I),
            L("newrecord_interested_03", ScribeTopic.NewRecord, "You reached floor {best}. Tell me you noticed how much you have improved.", null, I),
            L("newrecord_interested_04", ScribeTopic.NewRecord, "The tower seems a little smaller with every climb, doesn't it?", null, I),
            L("newrecord_ally_01", ScribeTopic.NewRecord, "Floor {best}. I knew those stubborn little feet would carry you farther.", null, A),
            L("newrecord_ally_02", ScribeTopic.NewRecord, "You have done well, child. Allow yourself that much.", null, A),
            L("newrecord_ally_03", ScribeTopic.NewRecord, "Another floor conquered. I am rather proud of you.", null, A),
            L("newrecord_ally_04", ScribeTopic.NewRecord, "One day, I shall write that you reached the very top.", null, A),
            L("newrecord_worried_01", ScribeTopic.NewRecord, "Floor {best}. Good. But please do not push yourself beyond reason.", null, Wo),
            L("newrecord_worried_02", ScribeTopic.NewRecord, "You made it farther. Perhaps your luck is finally changing.", null, Wo),
            L("newrecord_worried_03", ScribeTopic.NewRecord, "A new record is worth celebrating. Surviving is worth more.", null, Wo),
            L("newrecord_worried_04", ScribeTopic.NewRecord, "I am glad you reached floor {best}. I am gladder that you returned.", null, Wo),

            // --- BossHint ---
            L("bosshint_stranger_01", ScribeTopic.BossHint, "The Warden carries the key. He will not surrender it willingly.", null, S),
            L("bosshint_stranger_02", ScribeTopic.BossHint, "The Warden guards more than a door.", null, S),
            L("bosshint_stranger_03", ScribeTopic.BossHint, "Many have challenged the Warden. Their names remain in my book.", null, S),
            L("bosshint_stranger_04", ScribeTopic.BossHint, "Do not mistake the Warden for an ordinary knight.", null, S),
            L("bosshint_wary_01", ScribeTopic.BossHint, "Watch the Warden before attacking. His armour is not his only defence.", null, W),
            L("bosshint_wary_02", ScribeTopic.BossHint, "The Warden punishes impatience. You should find that particularly concerning.", null, W),
            L("bosshint_wary_03", ScribeTopic.BossHint, "Save your strongest magic for an opening. Wasting it would be unfortunate.", null, W),
            L("bosshint_wary_04", ScribeTopic.BossHint, "His size may frighten you. His reach should concern you more.", null, W),
            L("bosshint_interested_01", ScribeTopic.BossHint, "Study the Warden's movements. Every attack must begin somewhere.", null, I),
            L("bosshint_interested_02", ScribeTopic.BossHint, "The Warden has guarded that door for longer than I care to remember.", null, I),
            L("bosshint_interested_03", ScribeTopic.BossHint, "Combine your elements against him. One kind of magic may not be enough.", null, I),
            L("bosshint_interested_04", ScribeTopic.BossHint, "Do not chase the Warden's openings. Wait for them.", null, I),
            L("bosshint_ally_01", ScribeTopic.BossHint, "When you face the Warden, remember everything these floors have taught you.", null, A),
            L("bosshint_ally_02", ScribeTopic.BossHint, "Keep moving, child. Do not let his presence frighten you into standing still.", null, A),
            L("bosshint_ally_03", ScribeTopic.BossHint, "The Warden is powerful. He is not beyond defeat.", null, A),
            L("bosshint_ally_04", ScribeTopic.BossHint, "Take his key and leave this place. Do not linger for my sake.", null, A),
            L("bosshint_worried_01", ScribeTopic.BossHint, "You need not challenge the Warden before you are ready.", null, Wo),
            L("bosshint_worried_02", ScribeTopic.BossHint, "Save your strength for him. The climb is only part of the battle.", null, Wo),
            L("bosshint_worried_03", ScribeTopic.BossHint, "If you panic before the Warden, you will forget everything you know.", null, Wo),
            L("bosshint_worried_04", ScribeTopic.BossHint, "Learn his attacks before risking everything on your own.", null, Wo),

            // --- Worried ---
            L("worried_stranger_01", ScribeTopic.Worried, "{streak} early deaths. Something about your approach is clearly failing.", null, S),
            L("worried_stranger_02", ScribeTopic.Worried, "You have barely left the Lower Cells. Perhaps reconsider your methods.", null, S),
            L("worried_stranger_03", ScribeTopic.Worried, "Repeating a mistake does not make it a strategy.", null, S),
            L("worried_stranger_04", ScribeTopic.Worried, "The first floors should not trouble you this much.", null, S),
            L("worried_wary_01", ScribeTopic.Worried, "{streak} times. Even my patience is beginning to suffer.", null, W),
            L("worried_wary_02", ScribeTopic.Worried, "Are you attempting to escape or merely testing the curse?", null, W),
            L("worried_wary_03", ScribeTopic.Worried, "You keep returning before I finish a single page.", null, W),
            L("worried_wary_04", ScribeTopic.Worried, "Try surviving the first few rooms before planning your glorious escape.", null, W),
            L("worried_interested_01", ScribeTopic.Worried, "{streak} early deaths. Perhaps we should reconsider how you fight.", null, I),
            L("worried_interested_02", ScribeTopic.Worried, "Something is troubling you upstairs. Have you worked out what?", null, I),
            L("worried_interested_03", ScribeTopic.Worried, "You know enough magic to climb farther. Give yourself room to use it.", null, I),
            L("worried_interested_04", ScribeTopic.Worried, "Try something different. I would rather not record the same death again.", null, I),
            L("worried_ally_01", ScribeTopic.Worried, "{streak} times, child. Please, be more careful.", null, A),
            L("worried_ally_02", ScribeTopic.Worried, "You do not have to prove anything to me.", null, A),
            L("worried_ally_03", ScribeTopic.Worried, "Rest a little longer. I can keep you company.", null, A),
            L("worried_ally_04", ScribeTopic.Worried, "I have watched enough people suffer in this place. Do not make a habit of it.", null, A),
            L("worried_worried_01", ScribeTopic.Worried, "{streak} deaths before you could make much progress. I cannot pretend that does not concern me.", null, Wo),
            L("worried_worried_02", ScribeTopic.Worried, "Your hands are shaking. Stay here a little longer.", null, Wo),
            L("worried_worried_03", ScribeTopic.Worried, "Spend your Soul Ink. Strengthen yourself before another attempt.", null, Wo),
            L("worried_worried_04", ScribeTopic.Worried, "I know you return after death. That does not make watching you die any easier.", null, Wo),
            L("worried_worried_05", ScribeTopic.Worried, "Do not rush through those rooms. There is no shame in caution.", null, Wo),
            L("worried_worried_06", ScribeTopic.Worried, "Promise me you will try something different this time.", null, Wo),

            // --- Encouragement ---
            L("encouragement_stranger_01", ScribeTopic.Encouragement, "The stairs are there. Whether you climb them is your concern.", null, S),
            L("encouragement_stranger_02", ScribeTopic.Encouragement, "You have another chance. Make something of it.", null, S),
            L("encouragement_stranger_03", ScribeTopic.Encouragement, "The tower will not open itself.", null, S),
            L("encouragement_stranger_04", ScribeTopic.Encouragement, "Every floor begins with a single step.", null, S),
            L("encouragement_wary_01", ScribeTopic.Encouragement, "Surely you did not come this far to become my permanent neighbour.", null, W),
            L("encouragement_wary_02", ScribeTopic.Encouragement, "Go on. Give the tower something to complain about.", null, W),
            L("encouragement_wary_03", ScribeTopic.Encouragement, "You are stubborn. For once, that may be useful.", null, W),
            L("encouragement_wary_04", ScribeTopic.Encouragement, "You can sulk here or climb those stairs. Only one will get you anywhere.", null, W),
            L("encouragement_interested_01", ScribeTopic.Encouragement, "Every return makes you a little more difficult to defeat.", null, I),
            L("encouragement_interested_02", ScribeTopic.Encouragement, "You are learning things the tower would rather keep hidden.", null, I),
            L("encouragement_interested_03", ScribeTopic.Encouragement, "I suspect you have more strength than you realise.", null, I),
            L("encouragement_interested_04", ScribeTopic.Encouragement, "Your next attempt need not resemble your last.", null, I),
            L("encouragement_ally_01", ScribeTopic.Encouragement, "Keep climbing, child. There is a world beyond these walls.", null, A),
            L("encouragement_ally_02", ScribeTopic.Encouragement, "I would very much like to write a happy ending for once.", null, A),
            L("encouragement_ally_03", ScribeTopic.Encouragement, "You have already survived more than you should have had to.", null, A),
            L("encouragement_ally_04", ScribeTopic.Encouragement, "When your courage fails, let your stubbornness carry you.", null, A),
            L("encouragement_worried_01", ScribeTopic.Encouragement, "One room at a time. Forget the rest of the tower for now.", null, Wo),
            L("encouragement_worried_02", ScribeTopic.Encouragement, "You need not win every battle beautifully. Surviving will do.", null, Wo),
            L("encouragement_worried_03", ScribeTopic.Encouragement, "A small victory is still a victory, child.", null, Wo),
            L("encouragement_worried_04", ScribeTopic.Encouragement, "Go when you feel ready. I shall be here.", null, Wo),

            // --- Reactions ---
            L("reactions_stranger_01", ScribeTopic.Reactions, "Fire and Ice together produce Shatter. Try it before dismissing it.", null, S),
            L("reactions_stranger_02", ScribeTopic.Reactions, "Fire and Lightning cause Overload. Magic is rarely polite when mixed.", null, S),
            L("reactions_stranger_03", ScribeTopic.Reactions, "Ice and Lightning produce Charged Freeze. Remember that.", null, S),
            L("reactions_stranger_04", ScribeTopic.Reactions, "Elements become more dangerous when they meet.", null, S),
            L("reactions_wary_01", ScribeTopic.Reactions, "Freeze something before burning it. Shatter may accomplish what your usual spells cannot.", null, W),
            L("reactions_wary_02", ScribeTopic.Reactions, "Fire and Lightning. Overload. Even you should remember two ingredients.", null, W),
            L("reactions_wary_03", ScribeTopic.Reactions, "Mix Ice with Lightning. Charged Freeze is rather useful against troublesome enemies.", null, W),
            L("reactions_wary_04", ScribeTopic.Reactions, "Casting the same spell repeatedly is not the height of magical invention.", null, W),
            L("reactions_interested_01", ScribeTopic.Reactions, "You could make better use of Shatter. Let Fire and Ice work together.", null, I),
            L("reactions_interested_02", ScribeTopic.Reactions, "Overload is born from Fire and Lightning. An unpleasant meeting for your enemies.", null, I),
            L("reactions_interested_03", ScribeTopic.Reactions, "Charged Freeze combines Ice and Lightning. Experiment with it.", null, I),
            L("reactions_interested_04", ScribeTopic.Reactions, "Consider what your first spell leaves behind before choosing your second.", null, I),
            L("reactions_ally_01", ScribeTopic.Reactions, "Remember Shatter, child. Fire and Ice can be stronger together than apart.", null, A),
            L("reactions_ally_02", ScribeTopic.Reactions, "When Fire meets Lightning, you get Overload. Make good use of it.", null, A),
            L("reactions_ally_03", ScribeTopic.Reactions, "Ice and Lightning produce Charged Freeze. Keep that combination close.", null, A),
            L("reactions_ally_04", ScribeTopic.Reactions, "Your elements are not rivals, child. Let them help one another.", null, A),
            L("reactions_worried_01", ScribeTopic.Reactions, "Try Shatter. Combining Fire and Ice may help you finish fights sooner.", null, Wo),
            L("reactions_worried_02", ScribeTopic.Reactions, "Overload could make those difficult encounters easier. Use Fire with Lightning.", null, Wo),
            L("reactions_worried_03", ScribeTopic.Reactions, "Remember Charged Freeze. Ice and Lightning are worth trying together.", null, Wo),
            L("reactions_worried_04", ScribeTopic.Reactions, "Do not wait until you are surrounded to start combining your magic.", null, Wo),

            // --- Callback ---
            L("callback_thanked_stranger_01", ScribeTopic.Callback, "You thanked me last time. An unusual courtesy among prisoners.", null, S),
            L("callback_thanked_stranger_02", ScribeTopic.Callback, "Polite, at least. I suppose that counts for something.", null, S),
            L("callback_thanked_stranger_03", ScribeTopic.Callback, "Your gratitude was unnecessary. Though not unwelcome.", null, S),
            L("callback_thanked_wary_01", ScribeTopic.Callback, "You remembered your manners last time. How refreshing.", null, W),
            L("callback_thanked_wary_02", ScribeTopic.Callback, "Gratitude will not open the tower, but it makes this cell more tolerable.", null, W),
            L("callback_thanked_wary_03", ScribeTopic.Callback, "I expected another complaint. Your thanks were a pleasant change.", null, W),
            L("callback_thanked_interested_01", ScribeTopic.Callback, "I appreciated your words during our last conversation.", null, I),
            L("callback_thanked_interested_02", ScribeTopic.Callback, "It has been some time since anyone thanked me for anything.", null, I),
            L("callback_thanked_interested_03", ScribeTopic.Callback, "Your kindness stayed with me longer than I expected.", null, I),
            L("callback_thanked_ally_01", ScribeTopic.Callback, "You need not thank me every time, child. I am here willingly.", null, A),
            L("callback_thanked_ally_02", ScribeTopic.Callback, "Your words warmed this miserable cell a little.", null, A),
            L("callback_thanked_ally_03", ScribeTopic.Callback, "I thought about what you said last time. Thank you, too.", null, A),
            L("callback_thanked_worried_01", ScribeTopic.Callback, "You thanked me before leaving. I spent the rest of the time hoping you would return.", null, Wo),
            L("callback_thanked_worried_02", ScribeTopic.Callback, "Save your gratitude for when you are safely beyond these walls.", null, Wo),
            L("callback_thanked_worried_03", ScribeTopic.Callback, "You were kind to me last time. Try offering yourself the same kindness.", null, Wo),
            L("callback_left_stranger_01", ScribeTopic.Callback, "You left without a word last time. Efficient, I suppose.", null, S),
            L("callback_left_stranger_02", ScribeTopic.Callback, "No farewell. No explanation. Very well.", null, S),
            L("callback_left_stranger_03", ScribeTopic.Callback, "I assume conversation is not your preferred occupation.", null, S),
            L("callback_left_wary_01", ScribeTopic.Callback, "Shall I expect another silent departure?", null, W),
            L("callback_left_wary_02", ScribeTopic.Callback, "A farewell costs considerably less than a spell.", null, W),
            L("callback_left_wary_03", ScribeTopic.Callback, "You vanished rather abruptly last time. I nearly enjoyed the quiet.", null, W),
            L("callback_left_interested_01", ScribeTopic.Callback, "You seemed distracted when you left. Something on your mind?", null, I),
            L("callback_left_interested_02", ScribeTopic.Callback, "I had more to say last time. Perhaps another occasion.", null, I),
            L("callback_left_interested_03", ScribeTopic.Callback, "You need not speak if you have nothing to say.", null, I),
            L("callback_left_ally_01", ScribeTopic.Callback, "You left in quite a hurry. I hope nothing was wrong.", null, A),
            L("callback_left_ally_02", ScribeTopic.Callback, "A little farewell would be nice, child. I do worry.", null, A),
            L("callback_left_ally_03", ScribeTopic.Callback, "Silence is comfortable between friends. Though I prefer knowing when you leave.", null, A),
            L("callback_left_worried_01", ScribeTopic.Callback, "You rushed away without a word. I feared you were upset.", null, Wo),
            L("callback_left_worried_02", ScribeTopic.Callback, "Do not disappear so suddenly this time, please.", null, Wo),
            L("callback_left_worried_03", ScribeTopic.Callback, "You seemed troubled when you left. You may speak of it here.", null, Wo),
            L("callback_rude_stranger_01", ScribeTopic.Callback, "I remember your words. Keep your distance.", null, S),
            L("callback_rude_stranger_02", ScribeTopic.Callback, "If you have returned to insult me again, spare us both the effort.", null, S),
            L("callback_rude_stranger_03", ScribeTopic.Callback, "Your manners have left a rather poor impression.", null, S),
            L("callback_rude_wary_01", ScribeTopic.Callback, "Have you brought better manners this time?", null, W),
            L("callback_rude_wary_02", ScribeTopic.Callback, "I remember what you said. Age has not robbed me of that.", null, W),
            L("callback_rude_wary_03", ScribeTopic.Callback, "I was under the impression you had no use for my words.", null, W),
            L("callback_rude_interested_01", ScribeTopic.Callback, "I hope your temper has settled since our last conversation.", null, I),
            L("callback_rude_interested_02", ScribeTopic.Callback, "Your words were unkind. I would prefer not to hear them again.", null, I),
            L("callback_rude_interested_03", ScribeTopic.Callback, "I understand frustration. I do not particularly enjoy being its target.", null, I),
            L("callback_rude_ally_01", ScribeTopic.Callback, "Finished being cross with me, child?", null, A),
            L("callback_rude_ally_02", ScribeTopic.Callback, "I have forgiven your little outburst. Do not make it a tradition.", null, A),
            L("callback_rude_ally_03", ScribeTopic.Callback, "You have inherited a rather dreadful temper. Fortunately, mine is worse.", null, A),
            L("callback_rude_worried_01", ScribeTopic.Callback, "You were angry last time. I hope the tower has not made you cruel.", null, Wo),
            L("callback_rude_worried_02", ScribeTopic.Callback, "I know you are struggling. There is no need to turn your anger on me.", null, Wo),
            L("callback_rude_worried_03", ScribeTopic.Callback, "We can speak again, provided you are willing to be civil.", null, Wo),

            // --- Thanks ---
            L("thanks_stranger_01", ScribeTopic.Thanks, "There is no need.", null, S),
            L("thanks_stranger_02", ScribeTopic.Thanks, "Keep your gratitude. You may need it elsewhere.", null, S),
            L("thanks_stranger_03", ScribeTopic.Thanks, "I merely answered a question.", null, S),
            L("thanks_stranger_04", ScribeTopic.Thanks, "Very well. Off you go.", null, S),
            L("thanks_wary_01", ScribeTopic.Thanks, "So you do have manners.", null, W),
            L("thanks_wary_02", ScribeTopic.Thanks, "Do not make me regret helping you.", null, W),
            L("thanks_wary_03", ScribeTopic.Thanks, "You may thank me by putting my advice to use.", null, W),
            L("thanks_wary_04", ScribeTopic.Thanks, "How unexpectedly pleasant.", null, W),
            L("thanks_interested_01", ScribeTopic.Thanks, "You are quite welcome.", null, I),
            L("thanks_interested_02", ScribeTopic.Thanks, "I am glad my words still have some purpose.", null, I),
            L("thanks_interested_03", ScribeTopic.Thanks, "Perhaps this old woman is not entirely useless.", null, I),
            L("thanks_interested_04", ScribeTopic.Thanks, "Remember what I told you. That will be thanks enough.", null, I),
            L("thanks_ally_01", ScribeTopic.Thanks, "Always, child.", null, A),
            L("thanks_ally_02", ScribeTopic.Thanks, "You owe me nothing.", null, A),
            L("thanks_ally_03", ScribeTopic.Thanks, "Seeing you escape would be thanks enough.", null, A),
            L("thanks_ally_04", ScribeTopic.Thanks, "Go carefully. That is all I ask.", null, A),
            L("thanks_worried_01", ScribeTopic.Thanks, "Just promise to be careful.", null, Wo),
            L("thanks_worried_02", ScribeTopic.Thanks, "You are welcome. Now look after yourself.", null, Wo),
            L("thanks_worried_03", ScribeTopic.Thanks, "Put those words into practice, please.", null, Wo),
            L("thanks_worried_04", ScribeTopic.Thanks, "Return safely, child. Thank me then.", null, Wo),

            // --- Advice ---
            L("advice_stranger_01", ScribeTopic.Advice, "Dodge before the blow lands. Afterwards is rather pointless.", null, S),
            L("advice_stranger_02", ScribeTopic.Advice, "Your greater spell is bound to E. Use it when ordinary magic is insufficient.", null, S),
            L("advice_stranger_03", ScribeTopic.Advice, "When Q is charged, release your chain reaction. Do not forget it exists.", null, S),
            L("advice_stranger_04", ScribeTopic.Advice, "Spend Soul Ink at the altar. It will strengthen you beyond this life.", null, S),
            L("advice_stranger_05", ScribeTopic.Advice, "Choose rewards that complement the magic you actually use.", null, S),
            L("advice_stranger_06", ScribeTopic.Advice, "Two different elements can create a reaction. Repeating one will not.", null, S),
            L("advice_wary_01", ScribeTopic.Advice, "Dodging into another enemy defeats the purpose.", null, W),
            L("advice_wary_02", ScribeTopic.Advice, "Use E when several enemies threaten you. One little goblin hardly deserves your strongest spell.", null, W),
            L("advice_wary_03", ScribeTopic.Advice, "A charged Q is wasted if you die without using it.", null, W),
            L("advice_wary_04", ScribeTopic.Advice, "Hoarding Soul Ink will not impress the altar.", null, W),
            L("advice_wary_05", ScribeTopic.Advice, "A rare reward is not necessarily a useful reward.", null, W),
            L("advice_wary_06", ScribeTopic.Advice, "Combine your elements. There is a reason you carry more than one.", null, W),
            L("advice_interested_01", ScribeTopic.Advice, "Watch your enemies as closely as you watch your magic.", null, I),
            L("advice_interested_02", ScribeTopic.Advice, "Your E spell can turn a difficult encounter in your favour. Choose its moment carefully.", null, I),
            L("advice_interested_03", ScribeTopic.Advice, "Release Q when charged and enemies are gathered. Let the chain reaction do its work.", null, I),
            L("advice_interested_04", ScribeTopic.Advice, "The Soul Altar offers strength that death cannot take from you.", null, I),
            L("advice_interested_05", ScribeTopic.Advice, "A reward that strengthens your favourite element may serve you for the entire climb.", null, I),
            L("advice_interested_06", ScribeTopic.Advice, "Learn which reactions suit your fighting style. Not every combination will feel natural.", null, I),
            L("advice_ally_01", ScribeTopic.Advice, "Keep enough room to dodge, child. Never let the enemy decide where you stand.", null, A),
            L("advice_ally_02", ScribeTopic.Advice, "Use your greater spell when the fight turns against you. E may buy you breathing room.", null, A),
            L("advice_ally_03", ScribeTopic.Advice, "When Q is ready, make use of it. Do not carry unused magic to your grave.", null, A),
            L("advice_ally_04", ScribeTopic.Advice, "Spend your Soul Ink before leaving. Every permanent improvement brings freedom a little closer.", null, A),
            L("advice_ally_05", ScribeTopic.Advice, "If you are badly wounded, choose healing over greater power.", null, A),
            L("advice_ally_06", ScribeTopic.Advice, "Let your elements work together. You need every advantage you can find.", null, A),
            L("advice_worried_01", ScribeTopic.Advice, "Stop attacking long enough to dodge. Your spells cannot protect you from everything.", null, Wo),
            L("advice_worried_02", ScribeTopic.Advice, "Do not forget E when you are overwhelmed. Your greater spell may save you.", null, Wo),
            L("advice_worried_03", ScribeTopic.Advice, "Watch your Q charge. A well-timed chain reaction could prevent another death.", null, Wo),
            L("advice_worried_04", ScribeTopic.Advice, "Strengthen your health at the altar if you are struggling to survive.", null, Wo),
            L("advice_worried_05", ScribeTopic.Advice, "Choose a reward that helps you survive the next room, not one that merely sounds powerful.", null, Wo),
            L("advice_worried_06", ScribeTopic.Advice, "Practise combining your elements against weaker enemies before facing stronger ones.", null, Wo),

            // --- Rude ---
            L("rude_stranger_01", ScribeTopic.Rude, "Gladly. Find your own answers.", null, S),
            L("rude_stranger_02", ScribeTopic.Rude, "Then we have nothing further to discuss.", null, S),
            L("rude_stranger_03", ScribeTopic.Rude, "I shall not trouble you again.", null, S),
            L("rude_stranger_04", ScribeTopic.Rude, "Age is hardly the worst thing one can suffer here.", null, S),
            L("rude_wary_01", ScribeTopic.Rude, "An old woman with better manners than you, apparently.", null, W),
            L("rude_wary_02", ScribeTopic.Rude, "Very well. Perhaps the goblins will offer clearer explanations.", null, W),
            L("rude_wary_03", ScribeTopic.Rude, "Do not mistake my patience for an obligation.", null, W),
            L("rude_wary_04", ScribeTopic.Rude, "I have endured worse company. Though not much worse.", null, W),
            L("rude_interested_01", ScribeTopic.Rude, "I thought we were beginning to understand one another.", null, I),
            L("rude_interested_02", ScribeTopic.Rude, "That was unnecessary.", null, I),
            L("rude_interested_03", ScribeTopic.Rude, "I offer what little help I can. You need not accept it.", null, I),
            L("rude_interested_04", ScribeTopic.Rude, "I expected better from you. Perhaps that was my mistake.", null, I),
            L("rude_ally_01", ScribeTopic.Rude, "Old woman? How observant of you, child.", null, A),
            L("rude_ally_02", ScribeTopic.Rude, "Such a charming little witch. Whatever did I do to deserve you?", null, A),
            L("rude_ally_03", ScribeTopic.Rude, "Keep speaking like that and I shall start charging for advice.", null, A),
            L("rude_ally_04", ScribeTopic.Rude, "Very well, little menace. Go bother the Warden instead.", null, A),
            L("rude_worried_01", ScribeTopic.Rude, "Anger will not make those wounds disappear.", null, Wo),
            L("rude_worried_02", ScribeTopic.Rude, "I am trying to help you. Nothing more.", null, Wo),
            L("rude_worried_03", ScribeTopic.Rude, "You are hurting. That does not excuse hurting others.", null, Wo),
            L("rude_worried_04", ScribeTopic.Rude, "We shall speak when you are calmer.", null, Wo),

            // --- WhyHelp ---
            L("whyhelp_interested_01", ScribeTopic.WhyHelp, "I have recorded enough deaths. An escape would be a welcome change.", null, I),
            L("whyhelp_interested_02", ScribeTopic.WhyHelp, "You remind me of someone who deserved a better ending.", null, I),
            L("whyhelp_interested_03", ScribeTopic.WhyHelp, "I suppose I am curious to see whether you can succeed.", null, I),
            L("whyhelp_interested_04", ScribeTopic.WhyHelp, "Knowledge is of little use when kept inside a closed book.", null, I),
            L("whyhelp_interested_05", ScribeTopic.WhyHelp, "The tower has taken enough from its prisoners. Helping you seems a reasonable objection.", null, I),
            L("whyhelp_interested_06", ScribeTopic.WhyHelp, "Because no one explained these things to the prisoners who came before you.", null, I),
            L("whyhelp_ally_01", ScribeTopic.WhyHelp, "Someone should care whether you return.", null, A),
            L("whyhelp_ally_02", ScribeTopic.WhyHelp, "I could not help someone once. I would rather not repeat that mistake.", null, A),
            L("whyhelp_ally_03", ScribeTopic.WhyHelp, "Because you deserve a life beyond these walls, child.", null, A),
            L("whyhelp_ally_04", ScribeTopic.WhyHelp, "You have given this old woman something to hope for.", null, A),
            L("whyhelp_ally_05", ScribeTopic.WhyHelp, "Must kindness always have a reason?", null, A),
            L("whyhelp_ally_06", ScribeTopic.WhyHelp, "I have spent years writing endings. Perhaps you will let me witness a beginning.", null, A),

            // --- Farewell ---
            L("farewell_stranger_01", ScribeTopic.Farewell, "Until your next return.", null, S),
            L("farewell_stranger_02", ScribeTopic.Farewell, "Mind the stairs.", null, S),
            L("farewell_stranger_03", ScribeTopic.Farewell, "I have nothing more to offer.", null, S),
            L("farewell_stranger_04", ScribeTopic.Farewell, "Go, then. Leave me to my book.", null, S),
            L("farewell_wary_01", ScribeTopic.Farewell, "Try to stay gone a little longer this time.", null, W),
            L("farewell_wary_02", ScribeTopic.Farewell, "Do avoid unnecessary deaths. They interrupt my reading.", null, W),
            L("farewell_wary_03", ScribeTopic.Farewell, "Good luck. You appear to need it.", null, W),
            L("farewell_wary_04", ScribeTopic.Farewell, "Off with you. The tower awaits.", null, W),
            L("farewell_interested_01", ScribeTopic.Farewell, "I look forward to hearing what you discover.", null, I),
            L("farewell_interested_02", ScribeTopic.Farewell, "May your next climb prove more fruitful.", null, I),
            L("farewell_interested_03", ScribeTopic.Farewell, "Remember what we discussed.", null, I),
            L("farewell_interested_04", ScribeTopic.Farewell, "Until we meet again, witch.", null, I),
            L("farewell_ally_01", ScribeTopic.Farewell, "Be safe, little witch.", null, A),
            L("farewell_ally_02", ScribeTopic.Farewell, "May your feet carry you beyond these walls.", null, A),
            L("farewell_ally_03", ScribeTopic.Farewell, "I shall keep your place here.", null, A),
            L("farewell_ally_04", ScribeTopic.Farewell, "Go well, child. Give me something wonderful to write.", null, A),
            L("farewell_worried_01", ScribeTopic.Farewell, "Carefully, child. Please.", null, Wo),
            L("farewell_worried_02", ScribeTopic.Farewell, "Do not rush. The tower has waited this long.", null, Wo),
            L("farewell_worried_03", ScribeTopic.Farewell, "I shall be here if you need me.", null, Wo),
            L("farewell_worried_04", ScribeTopic.Farewell, "Remember to protect yourself. Nothing else matters more.", null, Wo),

            // --- Refuse ---
            L("refuse_stranger_01", ScribeTopic.Refuse, "My life is none of your concern.", null, S),
            L("refuse_stranger_02", ScribeTopic.Refuse, "We are strangers. Let us remain so.", null, S),
            L("refuse_stranger_03", ScribeTopic.Refuse, "Ask about the tower. Not about me.", null, S),
            L("refuse_stranger_04", ScribeTopic.Refuse, "That page is not yours to read.", null, S),
            L("refuse_wary_01", ScribeTopic.Refuse, "Curiosity does not entitle you to an answer.", null, W),
            L("refuse_wary_02", ScribeTopic.Refuse, "I have no reason to trust you with that.", null, W),
            L("refuse_wary_03", ScribeTopic.Refuse, "Perhaps when you have learned some manners.", null, W),
            L("refuse_wary_04", ScribeTopic.Refuse, "Some things are better left unwritten.", null, W),
            L("refuse_interested_01", ScribeTopic.Refuse, "Another time, perhaps.", null, I),
            L("refuse_interested_02", ScribeTopic.Refuse, "I am not quite ready to speak of that.", null, I),
            L("refuse_interested_03", ScribeTopic.Refuse, "We have spoken enough of the past today.", null, I),
            L("refuse_interested_04", ScribeTopic.Refuse, "I appreciate your curiosity. But not today.", null, I),
            L("refuse_ally_01", ScribeTopic.Refuse, "Even friends may keep a few secrets, child.", null, A),
            L("refuse_ally_02", ScribeTopic.Refuse, "I cannot speak of that just now. Forgive me.", null, A),
            L("refuse_ally_03", ScribeTopic.Refuse, "You have my trust. Please grant me a little patience.", null, A),
            L("refuse_ally_04", ScribeTopic.Refuse, "That memory is particularly heavy today.", null, A),
            L("refuse_worried_01", ScribeTopic.Refuse, "Your survival concerns me more than my past.", null, Wo),
            L("refuse_worried_02", ScribeTopic.Refuse, "There are more important things for us to discuss.", null, Wo),
            L("refuse_worried_03", ScribeTopic.Refuse, "I would rather not revisit old wounds while you are gathering new ones.", null, Wo),
            L("refuse_worried_04", ScribeTopic.Refuse, "Later, child. When things are a little better.", null, Wo),

            // --- LoreChain ---
            L("lorec_01", ScribeTopic.LoreChain, "These are the Lower Cells. Every prisoner begins here. Most never see what lies above.", null),
            L("lorec_02", ScribeTopic.LoreChain, "The tower was built to imprison those accused of forbidden magic. Eventually, it learned to imprison more than bodies.", null),
            L("lorec_03", ScribeTopic.LoreChain, "The goblins were prisoners once. The tower ate their names first. Their minds followed.", null),
            L("lorec_04", ScribeTopic.LoreChain, "The skeleton knights once guarded the cells. Death freed them from their flesh, but not from their orders.", null),
            L("lorec_05", ScribeTopic.LoreChain, "The ghosts remember fragments of their former lives. They wander the halls searching for something they can no longer name.", null),
            L("lorec_06", ScribeTopic.LoreChain, "The tower binds its prisoners to these stones. That is why death returns you to this cell.", null),
            L("lorec_07", ScribeTopic.LoreChain, "Soul Ink is what remains of a soul after the tower strips away its memories. Even forgotten lives possess a little strength.", null),
            L("lorec_08", ScribeTopic.LoreChain, "The Soul Altar predates the prison. It returns that stolen strength to the living. The tower cannot reclaim what it grants.", null),
            L("lorec_09", ScribeTopic.LoreChain, "The Warden carries the only key that can break the tower's hold. He has never allowed it to leave his possession.", null),
            L("lorec_10", ScribeTopic.LoreChain, "The light beside the final door comes from outside. It has never gone dark. Take the key, follow that light, and do not look back.", null),

            // --- Story ---
            L("story_01", ScribeTopic.Story, "I was the tower's record-keeper. Every prisoner passed through my book before passing through those doors.", null),
            L("story_02", ScribeTopic.Story, "I wrote their names, their crimes, and eventually their deaths. The last column was always the easiest to fill.", null),
            L("story_03", ScribeTopic.Story, "One morning, I found my sister among the new prisoners. They accused her of practising forbidden magic.", null, I, A),
            L("story_04", ScribeTopic.Story, "They ordered me to write her name. I obeyed. I thought obedience might persuade them to spare her.", null, I, A),
            L("story_05", ScribeTopic.Story, "She died somewhere above the Lower Cells. I never learned where. They brought me an empty death record and told me to finish it.", null, I, A),
            L("story_06", ScribeTopic.Story, "I refused to record her death. The Warden imprisoned me for it. Her entry remains unfinished, even now.", null, A),
            L("story_07", ScribeTopic.Story, "I stayed because I believed she might return. Eventually, I understood that waiting was easier than accepting she was gone.", null, A),
            L("story_08", ScribeTopic.Story, "I cannot change what I wrote that morning. But when you escape, I shall write your name beneath hers. And beside it, one word. Free.", null, A),

            // --- broken memory (GDD 6.6) (kept last) ---
            L("smudged_1", ScribeTopic.Smudged, "My ledger is smudged... remind me who you are.", null),
        };
    }
}
