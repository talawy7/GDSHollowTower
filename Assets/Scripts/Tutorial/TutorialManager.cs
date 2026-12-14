// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
// 12 Dec (Tala): new look, plain text only (no boxes): the Scribe's line at the top middle (her name
//   small above it, typed out), and what to do on the left side, in the middle: "LESSON 2 OF 12 - DODGE",
//   the task, and diamond pips (done / now / to come). A finished task flashes gold. Text has a soft
//   shadow so it reads over the floor.
//
// "The Scribe's Memory": the combat tutorial (scene: Tutorial).
// The Scribe offers it the first time you wake in the Cell (or when you ask "Teach me").
// A list of small tasks, one at a time, with a line from the Scribe for each:
//   move -> dodge -> hit with Fire, Ice, Lightning -> Shatter, Overload, Charged Freeze -> E -> Q -> beat the goblins.
// The tutorial sets your two element slots for each task, so you can't get stuck.
//   (1 Dec: + Fusion Strike after the Chain Reaction step.)
// You can't die here: at low health she heals you and warns you.
// When the goblins come, the dummies vanish.
// Hold Backspace to skip. At the end you go back to the Cell (save: tutorialDone).
//
// The room is a placeholder: redesign it freely. Keep the Player, the dummies (any TrainingDummy)
// and the "GoblinSpawn" points; the tasks find them on their own.
// 14 Dec (Tala): the Scribe's name shows as "Morgana". Tutorial text: the lesson block moved in from the
//   screen edge, no fake bold (it blurred the letters), slightly bigger text. The goblins are skeletons now ("Defeat the skeletons").

using System.Collections;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Enemies;
using HollowTower.Player;
using HollowTower.Spells;
using HollowTower.Testing;
using HollowTower.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.Tutorial
{
    public class TutorialManager : MonoBehaviour
    {
        [SerializeField] private ElementData fire;
        [SerializeField] private ElementData ice;
        [SerializeField] private ElementData lightning;
        [SerializeField] private GameObject goblinPrefab;
        [SerializeField] private int goblinCount = 3;
        [SerializeField] private string returnScene = "Cell";

        private enum Step { Move, Dodge, Fire, Ice, Lightning, Shatter, Overload, ChargedFreeze, BigSpell, Chain, Fusion, Fight, Done }

        private Step step = Step.Move;
        private PlayerController player;
        private SpellLoadout loadout;
        private ChainReactionAbility chain;
        private Health playerHealth;

        private Vector3 lastPos;
        private float moved;
        private ElementType? lastCast;
        private float lastCastTime;
        private int goblinsLeft;
        private float skipHeld;
        private bool finishing;

        // UI
        private Text taskTitle, taskText, scribeText, skipText;
        private Image face;
        private Image[] pips;
        private float doneFlash, pipPulse;
        private string fullLine = "";
        private float typed;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null) { Debug.LogError("[Tutorial] No player in the scene."); enabled = false; return; }
            loadout = player.GetComponent<SpellLoadout>();
            chain = player.GetComponent<ChainReactionAbility>();
            playerHealth = player.GetComponent<Health>();
            lastPos = player.transform.position;

            player.OnDodge += () => { if (step == Step.Dodge) Next(); };
            var caster = player.GetComponent<SpellCaster>();
            if (caster != null) caster.OnCast += p => { if (p.element != null) { lastCast = p.element.type; lastCastTime = Time.time; } };
            var delivery = player.GetComponent<DeliveryAbility>();
            if (delivery != null) delivery.OnUsed += _ => { if (step == Step.BigSpell) Next(); };
            if (chain != null) chain.OnFired += _ => { if (step == Step.Chain) Next(); };
            if (chain != null) chain.OnFusion += (_, __) => { if (step == Step.Fusion) Next(); };
            if (playerHealth != null) playerHealth.OnHealthChanged += OnPlayerHealth;

            Health.OnAnyDamaged += OnAnyDamaged;
            ElementalReactions.OnReaction += OnReaction;
            EnemyBase.OnAnyEnemyKilled += OnEnemyKilled;

            BuildUI();
            Enter(Step.Move);
        }

        private void OnDestroy()
        {
            Health.OnAnyDamaged -= OnAnyDamaged;
            ElementalReactions.OnReaction -= OnReaction;
            EnemyBase.OnAnyEnemyKilled -= OnEnemyKilled;
        }

        // ---------- steps ----------

        private void Enter(Step s)
        {
            step = s;
            switch (s)
            {
                case Step.Move:
                    Show("Walk", $"Move around with {Key(GameInput.Move)}.", "Neutral",
                         "This is a memory of the training hall. Nothing here can truly hurt you. Walk a little.");
                    break;
                case Step.Dodge:
                    Show("Dodge", $"Dodge with {Key(GameInput.Dodge)}.", "Interested",
                         "Good. Now dodge. In the tower, the ones who stand still are the ones I write about.");
                    break;
                case Step.Fire:
                    SetSlots(fire, ice, 0);
                    Show("Fire", $"Hit a dummy with Fire ({Key(GameInput.Cast)}).", "Determined",
                         "Your first hand holds Fire. Aim with the mouse and burn one of those dummies.");
                    break;
                case Step.Ice:
                    SetSlots(fire, ice, 0);
                    Show("Ice", $"Switch to Ice ({Key(GameInput.Slot2)} or the mouse wheel) and hit a dummy.", "Interested",
                         "Your second hand holds Ice. Switch to it. Ice slows, and enough of it freezes.");
                    break;
                case Step.Lightning:
                    SetSlots(fire, lightning, 0);
                    Show("Lightning", $"Lightning is in your second hand now. Switch ({Key(GameInput.Slot2)}) and hit a dummy.", "Amused",
                         "And the loud one. Lightning jumps from one enemy to the next.");
                    break;
                case Step.Shatter:
                    SetSlots(ice, fire, 0);
                    Show("Shatter", "Freeze a dummy with Ice, then hit it with Fire.", "Determined",
                         "Now the real lesson. Two elements on one enemy make a reaction. Freeze it, then burn it. Shatter.");
                    break;
                case Step.Overload:
                    SetSlots(fire, lightning, 0);
                    Show("Overload", "Hit a dummy with Fire, then with Lightning.", "Interested",
                         "Fire, then Lightning. Overload. It bursts and hurts everything nearby.");
                    break;
                case Step.ChargedFreeze:
                    SetSlots(ice, lightning, 0);
                    Show("Charged Freeze", "Hit a dummy with Ice, then with Lightning.", "Interested",
                         "Ice, then Lightning. Charged Freeze. It holds them still while the spark spreads.");
                    break;
                case Step.BigSpell:
                    SetSlots(fire, ice, 0);
                    Show("Big spell", $"Tap {Key(GameInput.Delivery)} to cast your big spell. (Hold {Key(GameInput.Delivery)} and scroll to change its form.)", "Proud",
                         "Your greater spell. Hold it and scroll to choose its shape; tap it to let it go. It needs time to return, so choose the moment.");
                    break;
                case Step.Chain:
                    if (chain != null && !chain.Ready) chain.FillCharge();
                    Show("Chain Reaction", $"Your reactions filled the chain. Tap {Key(GameInput.ChainReaction)}.", "Proud",
                         "Every reaction feeds your chain. When it is full, release it all at once.");
                    break;
                case Step.Fusion:
                    SetSlots(fire, ice, 0);
                    if (chain != null && !chain.Ready) chain.FillCharge();
                    Show("Fusion Strike", $"Hold {Key(GameInput.ChainReaction)}, scroll to Fusion Strike and let go. Then tap {Key(GameInput.ChainReaction)} at the dummies.", "Determined",
                         "Your chain has a second form. Fusion Strike carries both of your elements in one blast, so the reaction happens at once.");
                    break;
                case Step.Fight:
                    HideDummies();
                    SpawnGoblins();
                    Show("Final test", $"Defeat the skeletons ({goblinsLeft} left).", "Determined",
                         "Dummies don't bite. These do. Use everything I showed you.");
                    break;
                case Step.Done:
                    Show("Lesson learned", "Returning to the Cell...", "Proud",
                         "Not bad, little witch. Now go and climb. I will be here when you fall.");
                    StartCoroutine(Finish(4f));
                    break;
            }
        }

        private void Next()
        {
            if (step >= Step.Done) return;
            HollowTower.Audio.Sound.Play("SFX_Tutorial_TaskDone");
            doneFlash = 1f;
            Enter(step + 1);
        }

        private void Update()
        {
            TypeLine();
            AnimateUI();
            if (finishing) return;

            // Skip: hold Backspace.
            var kb = Keyboard.current;
            if (kb != null && kb.backspaceKey.isPressed && !GameInput.MenuOpen)
            {
                skipHeld += Time.unscaledDeltaTime;
                skipText.text = $"Skipping... {Mathf.CeilToInt(1.5f - skipHeld)}";
                if (skipHeld >= 1.5f) StartCoroutine(Finish(0f));
            }
            else if (skipHeld > 0f) { skipHeld = 0f; skipText.text = "Hold Backspace to skip the lesson"; }

            if (step == Step.Move && player != null)
            {
                Vector3 p = player.transform.position;
                moved += Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(lastPos.x, 0, lastPos.z));
                lastPos = p;
                if (moved > 5f) Next();
            }
        }

        private void OnAnyDamaged(Health target, float amount)
        {
            if (target == null || target.GetComponent<TrainingDummy>() == null) return;
            if (lastCast == null || Time.time - lastCastTime > 2.5f) return;
            var e = lastCast.Value;
            if ((step == Step.Fire && e == ElementType.Fire)
                || (step == Step.Ice && e == ElementType.Ice)
                || (step == Step.Lightning && e == ElementType.Lightning))
                Next();
        }

        private void OnReaction(ReactionType r, Vector3 pos)
        {
            if ((step == Step.Shatter && r == ReactionType.Shatter)
                || (step == Step.Overload && r == ReactionType.Overload)
                || (step == Step.ChargedFreeze && r == ReactionType.ChargedFreeze))
                Next();
        }

        private void OnEnemyKilled(EnemyBase e, GameObject killer)
        {
            if (step != Step.Fight) return;
            goblinsLeft = Mathf.Max(0, goblinsLeft - 1);
            taskText.text = $"Defeat the skeletons ({goblinsLeft} left).";
            if (goblinsLeft == 0) Next();
        }

        /// <summary>No dying in a memory: heal at low health.</summary>
        private void OnPlayerHealth(float current, float max)
        {
            if (finishing || playerHealth == null || current > max * 0.4f) return;
            playerHealth.SetCurrent(max);
            Say("Careful! In the real tower, that would have been your last breath. Again.", "Concerned");
        }

        private void SpawnGoblins()
        {
            goblinsLeft = 0;
            if (goblinPrefab == null) { Next(); return; }
            var spots = new List<Transform>();
            foreach (var t in FindObjectsByType<Transform>())
                if (t.name.StartsWith("GoblinSpawn")) spots.Add(t);
            for (int i = 0; i < goblinCount; i++)
            {
                Vector3 pos = spots.Count > 0 ? spots[i % spots.Count].position
                                              : player.transform.position + Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 8f;
                var g = Instantiate(goblinPrefab, pos, Quaternion.identity);
                var h = g.GetComponent<Health>();
                if (h != null) h.SetMax(h.Max * 0.6f, refill: true); // weaker than the real ones
                goblinsLeft++;
            }
        }

        /// <summary>The training dummies fade away when the real goblins arrive.</summary>
        private void HideDummies()
        {
            foreach (var d in FindObjectsByType<TrainingDummy>())
                StartCoroutine(FadeAway(d.gameObject));
        }

        private static IEnumerator FadeAway(GameObject go)
        {
            if (go == null) yield break;
            SpellVisuals.Burst(go.transform.position, new Color(0.75f, 0.2f, 0.25f), 1.2f);
            Vector3 start = go.transform.localScale;
            for (float t = 0; t < 0.4f && go != null; t += Time.deltaTime)
            {
                go.transform.localScale = Vector3.Lerp(start, Vector3.zero, t / 0.4f);
                yield return null;
            }
            if (go != null) go.SetActive(false);
        }

        private void SetSlots(ElementData a, ElementData b, int select)
        {
            if (loadout == null) return;
            if (a != null) loadout.SetSlot(0, a);
            if (b != null) loadout.SetSlot(1, b);
            loadout.Select(select);
        }

        private IEnumerator Finish(float wait)
        {
            if (finishing) yield break;
            finishing = true;
            SaveSystem.Data.tutorialDone = true;
            SaveSystem.Data.introDone = true;
            SaveSystem.Save();
            if (wait > 0f) yield return new WaitForSeconds(wait);
            LoadingScreen.Load(returnScene);
        }

        private static string Key(UnityEngine.InputSystem.InputAction a)
        {
            if (a == null) return "?";
            string s = a.GetBindingDisplayString();
            return string.IsNullOrEmpty(s) ? a.name : s;
        }

        // ---------- UI ----------

        private void BuildUI()
        {
            var theme = UIFactory.Theme;
            var canvas = UIFactory.CreateCanvas("TutorialUI", 40);
            var t = canvas.transform;
            if (TextLook) { BuildTextUI(t); return; } // 12 Dec: text-only look

            // Task card, top centre.
            var card = UIFactory.Image(t, "Task", new Color(0.08f, 0.03f, 0.05f, 0.82f), null);
            var cr = card.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 1f);
            cr.anchoredPosition = new Vector2(0, -24);
            cr.sizeDelta = new Vector2(820, 110);
            var line = UIFactory.Image(card.transform, "Line", new Color(0.75f, 0.2f, 0.22f, 0.9f), null);
            line.rectTransform.anchorMin = new Vector2(0.1f, 0f); line.rectTransform.anchorMax = new Vector2(0.9f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0, 2); line.rectTransform.anchoredPosition = new Vector2(0, 8);
            taskTitle = UIFactory.Label(card.transform, "", 24, new Color(0.85f, 0.45f, 0.45f));
            Anchor(taskTitle.rectTransform, 0.62f, 0.95f);
            taskText = UIFactory.Label(card.transform, "", 32, new Color(0.96f, 0.9f, 0.84f));
            Anchor(taskText.rectTransform, 0.12f, 0.64f);

            // The Scribe, bottom left: face + line.
            var bubble = UIFactory.Image(t, "Scribe", new Color(0.08f, 0.03f, 0.05f, 0.82f), null);
            var br = bubble.rectTransform;
            br.anchorMin = br.anchorMax = br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(20, 150); // above the spell bar
            br.sizeDelta = new Vector2(520, 150);
            face = UIFactory.Image(bubble.transform, "Face", Color.white, null);
            face.preserveAspect = true;
            var fr = face.rectTransform;
            fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1);
            fr.pivot = new Vector2(0, 0.5f);
            fr.offsetMin = new Vector2(8, 8); fr.offsetMax = new Vector2(100, -8);
            var name = UIFactory.Label(bubble.transform, "Morgana", 24, new Color(0.85f, 0.45f, 0.45f), TextAnchor.UpperLeft);
            var nr = name.rectTransform;
            nr.anchorMin = new Vector2(0, 1); nr.anchorMax = new Vector2(1, 1); nr.pivot = new Vector2(0, 1);
            nr.offsetMin = new Vector2(112, -40); nr.offsetMax = new Vector2(-16, -12);
            scribeText = UIFactory.Label(bubble.transform, "", 22, new Color(0.96f, 0.9f, 0.84f), TextAnchor.UpperLeft);
            var sr = scribeText.rectTransform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one;
            sr.offsetMin = new Vector2(112, 10); sr.offsetMax = new Vector2(-18, -48);

            skipText = UIFactory.Label(t, "Hold Backspace to skip the lesson", 20, new Color(0.8f, 0.75f, 0.72f, 0.6f), TextAnchor.LowerRight);
            var kr = skipText.rectTransform;
            kr.anchorMin = kr.anchorMax = kr.pivot = new Vector2(1f, 0f);
            kr.anchoredPosition = new Vector2(-24, 20);
            kr.sizeDelta = new Vector2(500, 30);
        }

        // ---------- text-only look (12 Dec) ----------
        private static readonly bool TextLook = true; // false = the old dark boxes
        private static readonly Color Cream = new Color(0.97f, 0.93f, 0.88f, 1f);
        private static readonly Color Rose = new Color(0.95f, 0.58f, 0.62f, 1f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.35f, 1f);
        private static readonly Color PipDone = new Color(0.8f, 0.2f, 0.25f, 1f);
        private static readonly Color PipNext = new Color(1f, 1f, 1f, 0.22f);

        private void BuildTextUI(Transform t)
        {
            // The Scribe: top middle.
            var top = UIFactory.Rect(t, "ScribeLine");
            top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = new Vector2(0f, -28f);
            top.sizeDelta = new Vector2(860f, 170f);
            var name = UIFactory.Label(top, "Morgana", 26, Rose, TextAnchor.UpperCenter, FontStyle.Italic);
            Soft(name);
            var nr = name.rectTransform;
            nr.anchorMin = new Vector2(0f, 1f); nr.anchorMax = new Vector2(1f, 1f); nr.pivot = new Vector2(0.5f, 1f);
            nr.sizeDelta = new Vector2(0f, 34f); nr.anchoredPosition = Vector2.zero;
            scribeText = UIFactory.Label(top, "", 36, Cream, TextAnchor.UpperCenter);
            Soft(scribeText);
            var sr = scribeText.rectTransform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one;
            sr.offsetMin = Vector2.zero; sr.offsetMax = new Vector2(0f, -40f);

            // What to do: left side, middle.
            var left = UIFactory.Rect(t, "Lesson");
            left.anchorMin = left.anchorMax = left.pivot = new Vector2(0f, 0.5f);
            left.anchoredPosition = new Vector2(96f, 40f); // 14 Dec: away from the screen edge
            left.sizeDelta = new Vector2(500f, 200f);
            taskTitle = UIFactory.Label(left, "", 24, Rose, TextAnchor.LowerLeft); // 14 Dec: no fake bold (blurry)
            Soft(taskTitle);
            var tr = taskTitle.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0f, 1f);
            tr.sizeDelta = new Vector2(0f, 32f); tr.anchoredPosition = Vector2.zero;
            var rule = UIFactory.Image(left, "Rule", new Color(Rose.r, Rose.g, Rose.b, 0.6f));
            var rr = rule.rectTransform;
            rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0f, 1f);
            rr.sizeDelta = new Vector2(180f, 2f); rr.anchoredPosition = new Vector2(0f, -38f);
            taskText = UIFactory.Label(left, "", 38, Cream, TextAnchor.UpperLeft);
            Soft(taskText);
            var kt = taskText.rectTransform;
            kt.anchorMin = Vector2.zero; kt.anchorMax = Vector2.one;
            kt.offsetMin = new Vector2(0f, 44f); kt.offsetMax = new Vector2(0f, -50f);

            int total = (int)Step.Done;
            var row = UIFactory.Rect(left, "Pips");
            row.anchorMin = new Vector2(0f, 0f); row.anchorMax = new Vector2(1f, 0f); row.pivot = new Vector2(0f, 0f);
            row.sizeDelta = new Vector2(0f, 30f); row.anchoredPosition = new Vector2(0f, 10f);
            pips = new Image[total];
            for (int i = 0; i < total; i++)
            {
                var pip = UIFactory.Image(row, "Pip" + (i + 1), PipNext);
                var pr = pip.rectTransform;
                pr.anchorMin = pr.anchorMax = new Vector2(0f, 0.5f);
                pr.pivot = new Vector2(0.5f, 0.5f);
                pr.anchoredPosition = new Vector2(10f + i * 26f, 0f);
                pr.sizeDelta = new Vector2(11f, 11f);
                pr.localRotation = Quaternion.Euler(0f, 0f, 45f);
                pips[i] = pip;
            }

            skipText = UIFactory.Label(t, "Hold Backspace to skip the lesson", 20, new Color(0.8f, 0.75f, 0.72f, 0.6f), TextAnchor.LowerRight);
            var kr = skipText.rectTransform;
            kr.anchorMin = kr.anchorMax = kr.pivot = new Vector2(1f, 0f);
            kr.anchoredPosition = new Vector2(-24, 20);
            kr.sizeDelta = new Vector2(500, 30);
        }

        /// <summary>A soft dark shadow around the letters so they read over any floor.</summary>
        private static void Soft(Text text)
        {
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.75f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            var sh = text.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
            sh.effectDistance = new Vector2(2f, -3f);
        }

        /// <summary>Pips (done / now / to come) and the gold flash of a finished task.</summary>
        private void AnimateUI()
        {
            if (pips == null) return;
            doneFlash = Mathf.MoveTowards(doneFlash, 0f, Time.unscaledDeltaTime * 1.4f);
            pipPulse += Time.unscaledDeltaTime;
            int now = (int)step;
            for (int i = 0; i < pips.Length; i++)
            {
                var p = pips[i];
                if (p == null) continue;
                if (i < now) { p.color = PipDone; p.rectTransform.localScale = Vector3.one; }
                else if (i == now)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(pipPulse * 4f);
                    p.color = Color.Lerp(PipDone, Gold, k);
                    p.rectTransform.localScale = Vector3.one * (1.3f + 0.2f * k);
                }
                else { p.color = PipNext; p.rectTransform.localScale = Vector3.one; }
            }
            if (taskText != null) taskText.color = Color.Lerp(Cream, Gold, doneFlash);
        }

        private static void Anchor(RectTransform r, float yMin, float yMax)
        {
            r.anchorMin = new Vector2(0, yMin); r.anchorMax = new Vector2(1, yMax);
            r.offsetMin = new Vector2(16, 0); r.offsetMax = new Vector2(-16, 0);
        }

        private void Show(string title, string task, string faceName, string scribeLine)
        {
            int n = (int)step + 1, total = (int)Step.Done;
            if (pips != null)
                taskTitle.text = step == Step.Done ? title.ToUpperInvariant() : $"LESSON {Mathf.Min(n, total)} OF {total}   ·   {title.ToUpperInvariant()}";
            else
                taskTitle.text = step == Step.Done ? title.ToUpperInvariant() : $"{title.ToUpperInvariant()}   ·   {Mathf.Min(n, total)} / {total}";
            taskText.text = task;
            Say(scribeLine, faceName);
        }

        private void Say(string text, string faceName)
        {
            fullLine = text;
            typed = 0f;
            if (face == null) return; // text-only look has no face
            var faces = UIFactory.Theme.scribeFaces;
            int i = System.Array.IndexOf(HollowTower.Scribe.ScribeDialogue.FaceNames, faceName);
            if (faces != null && faces.Length > 0)
                face.sprite = faces[i >= 0 && i < faces.Length && faces[i] != null ? i : 0];
            face.enabled = face.sprite != null;
        }

        private void TypeLine()
        {
            if (scribeText == null || typed >= fullLine.Length) return;
            typed += Time.unscaledDeltaTime * 50f;
            scribeText.text = fullLine.Substring(0, Mathf.Min(fullLine.Length, Mathf.FloorToInt(typed)));
            HollowTower.Audio.Sound.Play("SFX_Scribe_TextBlip", 0.25f, 0.1f, 0.07f);
        }
    }
}
