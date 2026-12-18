// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 27 Nov: Claude hid the text panel behind F1 now that the real HUD exists.
// Week 4: Claude made it hide while a menu is open.
//
// TEST ONLY. On-screen readout for the combat test scene:
// health, the 2 element skills, delivery style (E) + cooldown, Q charge,
// Soul Ink from kills, and the controls.
// Test keys:  1 = change the current skill's element (was Z),  T = enemy AI on/off,
//             C = fill Q,  K = kill all enemies,  R = back to the Cell after dying / winning.
// Week 4: Claude added floor / wave info and the win message.
// The real HUD (week 5) will replace this.
// 18 Dec (Tala): damage numbers use the colour of the element that hit; big hits and killing blows are big;
//   damage the witch takes shows in red over her.
// 14 Dec (Tala): K also kills the Warden once his fight is on (not during his cutscene), and on the Boss level
//   "Floor Cleared / Find the exit book" only shows after the Warden is dead, not after the waves.
// 14 Dec: hidden while the win screen shows (no "Floor cleared" over "WARDEN FELLED").
// 14 Dec (Tala): the element change moved from Z to 1 (SpellLoadout.OnSlotPressedAgain).
// 14 Dec (Tala: "change the font when it says floor cleared"): it now uses the game font (EB Garamond, from
//   UITheme), warm gold with a soft shadow, "Floor Cleared" with "Find the exit book" under it.
// 10 Dec: no "Floor cleared — find the exit" while the Warden fight is on (it starts after the last wave).

using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Enemies;
using HollowTower.Player;
using HollowTower.Run;
using HollowTower.Spells;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HollowTower.Testing
{
    public class SpellTestHUD : MonoBehaviour
    {
        [SerializeField] private GameObject player;
        [SerializeField] private ElementData[] allElements;

        private Health health;
        private PlayerController controller;
        private SpellLoadout loadout;
        private DeliveryAbility delivery;
        private ChainReactionAbility chain;
        private SpellCaster caster;

        private string lastCast = "-";
        private string lastKiller = "";
        private WaveSpawner waves;
        private bool won;
        private GUIStyle box, label, small, big, cleared;

        private static readonly Dictionary<ReactionType, (string, Color)> ReactionLabels = new Dictionary<ReactionType, (string, Color)>
        {
            { ReactionType.Shatter,       ("SHATTER!",        new Color(0.75f, 0.95f, 1f)) },
            { ReactionType.Overload,      ("OVERLOAD!",       new Color(1f, 0.6f, 0.35f)) },
            { ReactionType.ChargedFreeze, ("CHARGED FREEZE!", new Color(0.8f, 0.7f, 1f)) },
        };

        private void Start()
        {
            if (player == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) player = pc.gameObject;
            }
            waves = FindAnyObjectByType<WaveSpawner>();
            RunManager.Instance.OnRunWon += HandleWon;

            if (player != null)
            {
                health = player.GetComponent<Health>();
                controller = player.GetComponent<PlayerController>();
                loadout = player.GetComponent<SpellLoadout>();
                if (loadout != null) loadout.OnSlotPressedAgain += HandlePressedAgain;
                delivery = player.GetComponent<DeliveryAbility>();
                chain = player.GetComponent<ChainReactionAbility>();
                caster = player.GetComponent<SpellCaster>();
                if (caster != null) caster.OnCast += p => lastCast = p.FullName;
                if (health != null) health.OnDied += k => lastKiller = RunManager.KillerName(k);
            }

            // Damage numbers over every enemy, including ones spawned later by waves.
            Health.OnAnyDamaged += ShowDamage;
            ElementalReactions.OnReaction += ShowReaction;
            EnemyBase.AIEnabled = true;
        }

        private void OnDestroy()
        {
            ElementalReactions.OnReaction -= ShowReaction;
            Health.OnAnyDamaged -= ShowDamage;
            if (RunManager.Exists) RunManager.Instance.OnRunWon -= HandleWon;
            if (loadout != null) loadout.OnSlotPressedAgain -= HandlePressedAgain;
        }

        private void ShowReaction(ReactionType type, Vector3 pos)
        {
            var (text, color) = ReactionLabels[type];
            DamageNumbers.ShowText(pos, text, color);
        }

        private void ShowDamage(Health target, float amount)
        {
            if (target == null) return;
            if (target.Team == Team.Player)
            {
                DamageNumbers.Show(target.transform.position + Vector3.up * 2.1f, amount, new Color(1f, 0.25f, 0.2f), DamageNumbers.Kind.Player);
                return;
            }
            if (target.GetComponent<EnemyBase>() == null) return; // dummies show their own
            Color c = HollowTower.Spells.SpellHit.HitColor ?? new Color(1f, 0.85f, 0.7f); // no element (burn tick, Q): warm white
            bool big = target.IsDead || amount >= target.Max * 0.25f;
            DamageNumbers.Show(target.transform.position + Vector3.up * 2.2f, amount, c, big ? DamageNumbers.Kind.Big : DamageNumbers.Kind.Normal);
        }

        private void HandleWon() => won = true;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || HollowTower.Core.GameInput.MenuOpen) return;
            if (kb.f1Key.wasPressedThisFrame) ShowDebugPanel = !ShowDebugPanel;
            if (kb.tKey.wasPressedThisFrame) EnemyBase.AIEnabled = !EnemyBase.AIEnabled;
            if (kb.cKey.wasPressedThisFrame && chain != null) chain.FillCharge();
            if (kb.kKey.wasPressedThisFrame) KillAllEnemies();
            if (kb.rKey.wasPressedThisFrame && ((health != null && health.IsDead) || won))
                RunManager.Instance.ReturnToCell();
        }

        private static void KillAllEnemies()
        {
            foreach (var e in FindObjectsByType<EnemyBase>())
            {
                var h = e.GetComponent<Health>();
                if (h != null && !h.IsDead) h.TakeDamage(99999f, null);
            }
            // 14 Dec: the Warden too, but only during the fight itself (his cutscene and talk must play out).
            var boss = FindAnyObjectByType<HollowTower.Enemies.Boss.WardenBoss>();
            if (boss != null && boss.Fighting && !boss.Defeated)
            {
                var bh = boss.GetComponent<Health>();
                if (bh != null && !bh.IsDead) { bh.Invulnerable = false; bh.TakeDamage(bh.Max * 10f, null); }
            }
        }

        private void HandlePressedAgain(int slot) { if (!HollowTower.Core.GameInput.MenuOpen) CycleElement(); }

        private void CycleElement()
        {
            if (loadout == null || allElements == null || allElements.Length == 0) return;
            int i = System.Array.IndexOf(allElements, loadout.Current);
            loadout.SetSlot(loadout.CurrentIndex, allElements[(i + 1) % allElements.Length]);
        }

        // Set the text color explicitly: the default skin color isn't always white.
        private static GUIStyle WhiteLabel(int size)
        {
            // Built from scratch (not copied from GUI.skin) so the color can't be inherited wrongly.
            var st = new GUIStyle
            {
                fontSize = size,
                richText = true,
                wordWrap = false,
                margin = new RectOffset(2, 2, 2, 2),
                padding = new RectOffset(2, 2, 1, 1),
            };
            st.normal.textColor = Color.white;
            return st;
        }

        private string RunInfo()
        {
            var run = RunManager.Instance;
            string where;
            if (waves == null) where = "<b>Cell</b>";
            else if (run.InBoss) where = "<b>Boss</b>";
            else if (run.FloorCount > 0) where = $"<b>Floor {run.CurrentFloorNumber}/{run.FloorCount}</b>";
            else where = "<b>Test mode</b>";
            if (waves != null && waves.Floor != null)
            {
                where += $" <color=#BBBBBB>{waves.Floor.displayName}</color>";
                if (!waves.Cleared && waves.CurrentWave > 0) where += $"  Wave {waves.CurrentWave}/{waves.WaveCount}  ({waves.AliveCount} left)";
            }
            return where;
        }

        // Uncolored IMGUI text sometimes renders black in this project, so every line
        // is wrapped in an explicit white color tag (inner color tags still win).
        private static void Line(string text, GUIStyle style) => GUILayout.Label($"<color=#F2F2F2>{text}</color>", style);

        /// <summary>F1 shows the old text panel (the real HUD replaces it). Test keys always work.</summary>
        public static bool ShowDebugPanel;

        private void OnGUI()
        {
            if (HollowTower.UI.WinScreen.Showing) return; // 14 Dec: nothing over the win screen
            if (player == null || loadout == null) return;
            if (HollowTower.Core.GameInput.MenuOpen) return; // menus (pause, rewards) cover the HUD

            GUI.depth = -10; // draw on top of the dummies' health bars
            GUI.contentColor = Color.white;
            GUI.backgroundColor = Color.white;
            GUI.color = Color.white;

            box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(10, 10, 8, 8) };
            label ??= WhiteLabel(14);
            small ??= WhiteLabel(11);
            big ??= new GUIStyle(WhiteLabel(32)) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            bool drawPanel = ShowDebugPanel || !HollowTower.UI.GameHUD.Active;
            var panel = new Rect(10, drawPanel && HollowTower.UI.GameHUD.Active ? 90 : 10, 360, 275);
            if (drawPanel) {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(panel.x + 8, panel.y + 6, panel.width - 16, panel.height - 12));

            if (health != null)
                Line($"<b>Health</b>  {health.Current:0} / {health.Max:0}      <b>Soul Ink</b> {RunManager.Instance.SoulInkThisRun}", label);

            GUILayout.Space(2);
            Line(RunInfo(), label);
            Line("<b>Skills</b>  (scroll / 1-2)", label);
            for (int i = 0; i < loadout.Slots.Count; i++)
            {
                var e = loadout.Slots[i];
                string name = e != null ? $"<color=#{ColorUtility.ToHtmlStringRGB(e.color)}>{e.displayName}</color>" : "<color=#888888>Empty</color>";
                string arrow = i == loadout.CurrentIndex ? "<b>▶</b> " : "    ";
                Line($"{arrow}{i + 1}. {name}", label);
            }

            GUILayout.Space(2);
            if (delivery != null)
            {
                string state = delivery.Ready ? "<color=#7CFC00>READY</color>" : $"<color=#FF8C00>{delivery.CooldownLeft:0.0}s</color>";
                Line($"<b>E</b> Delivery: <b>{delivery.Selected}</b>  {state}", label);
                if (delivery.IsChoosing)
                {
                    string Opt(DeliveryType d) => d == delivery.Selected ? $"<color=#FFD700><b>[{d}]</b></color>" : $"<color=#AAAAAA>{d}</color>";
                    Line($"     {Opt(DeliveryType.Projectile)}  {Opt(DeliveryType.Orb)}  {Opt(DeliveryType.Nova)}", label);
                }
            }
            if (chain != null)
            {
                int pct = Mathf.RoundToInt(chain.Charge01 * 100f);
                string q = chain.Ready ? "<color=#FFD700>READY</color>" : $"<color=#AAAAAA>{pct}%</color>";
                Line($"<b>Q</b> Chain Reaction: {q}", label);
            }
            if (controller != null)
            {
                string dodge = controller.DodgeCooldown01 <= 0f ? "<color=#7CFC00>ready</color>" : "<color=#FF8C00>recharging</color>";
                Line($"<b>Space</b> Dodge: {dodge}", label);
            }

            GUILayout.Space(2);
            Line($"Last cast: {lastCast}", small);
            string ai = EnemyBase.AIEnabled ? "<color=#7CFC00>on</color>" : "<color=#FF6060>off</color>";
            Line($"<color=#AAAAAA>1 = element   C = fill Q   K = kill all   T = enemy AI ({ai}<color=#AAAAAA>)</color></color>", small);
            Line("<color=#AAAAAA>Hold E + scroll = pick delivery, tap E = cast   F1 = hide</color>", small);
            GUILayout.EndArea();
            }

            if (won)
            {
                var w = new Rect(0, Screen.height * 0.35f, Screen.width, 80);
                GUI.Label(w, "<color=#FFD966>YOU ESCAPED THE LOWER CELLS</color>\n<size=18><color=#F2F2F2>press R to return to the Cell</color></size>", big);
            }
            else if (waves != null && waves.Cleared && waves.WaveCount > 0 && !BossNotBeaten())
            {
                if (cleared == null)
                {
                    cleared = new GUIStyle(WhiteLabel(44)) { alignment = TextAnchor.MiddleCenter, richText = true };
                    var theme = HollowTower.UI.UIFactory.Theme;
                    if (theme != null && theme.font != null) cleared.font = theme.font;
                }
                float s = Screen.height / 1080f; // same size at any resolution
                cleared.fontSize = Mathf.RoundToInt(44 * s);
                string text = $"Floor Cleared\n<size={Mathf.RoundToInt(24 * s)}>Find the exit book</size>";
                var c = new Rect(0, 70 * s, Screen.width, 110 * s);
                GUI.Label(new Rect(c.x + 2 * s, c.y + 3 * s, c.width, c.height), $"<color=#000000B0>{text}</color>", cleared); // shadow
                GUI.Label(c, $"<color=#F3D9A0>{text}</color>", cleared);
            }

            if (health != null && health.IsDead && !HollowTower.UI.DeathScreen.Showing && !RunManager.Exists)
            {
                var r = new Rect(0, Screen.height * 0.35f, Screen.width, 80);
                GUI.Label(r, $"<color=#FF5050>YOU DIED</color>\n<size=18><color=#F2F2F2>killed by {lastKiller} — press R to restart</color></size>", big);
            }
        }
    
        /// <summary>10 Dec: the Warden is here and not beaten yet.</summary>
        private static HollowTower.Enemies.Boss.WardenEncounter warden;
        private static float wardenLookAt;
        /// <summary>14 Dec: the Boss level has a Warden who isn't dead yet (his fight comes after the waves).</summary>
        private static bool BossNotBeaten()
        {
            BossFightOn(); // finds the encounter
            return warden != null && !warden.Done;
        }

        private static bool BossFightOn()
        {
            if (warden == null && Time.unscaledTime >= wardenLookAt) // look again once a second at most
            {
                warden = FindAnyObjectByType<HollowTower.Enemies.Boss.WardenEncounter>();
                wardenLookAt = Time.unscaledTime + 1f;
            }
            return warden != null && warden.Started && !warden.Done;
        }
    }
}
