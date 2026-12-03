// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// EDITOR ONLY. Menu: Hollow Tower > Create Main Menu, Rewards and UI Theme
// Creates (only what's missing, nothing is overwritten):
//   Assets/LevelScenes/MainMenu.unity   (put first in Build Settings)
//   Assets/Resources/UITheme.asset      (colors, font, sprites for all menus)
//   Assets/Resources/Rewards/*.asset    (12 starting rewards — edit or add more)
//
// Also: Hollow Tower > Delete Save File (for testing "New Game" / "Continue").

using System.IO;
using System.Linq;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class MenuAndRewardsBuilder
    {
        private const string ScenePath = "Assets/LevelScenes/MainMenu.unity";
        private const string RewardDir = "Assets/Resources/Rewards";

        [MenuItem("Hollow Tower/Create Main Menu, Rewards and UI Theme")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SpellTestSceneBuilder.EnsureFolder("Assets", "Resources");
            SpellTestSceneBuilder.EnsureFolder("Assets/Resources", "Rewards");
            SpellTestSceneBuilder.EnsureFolder("Assets", "LevelScenes");

            SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            int made = CreateRewards();
            AssetDatabase.SaveAssets();

            bool sceneMade = false;
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.gameObject.AddComponent<AudioListener>();
                new GameObject("MainMenu").AddComponent<MainMenu>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                sceneMade = true;
            }

            // Main menu first in Build Settings (the game starts there).
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();

            Debug.Log($"[Hollow Tower] Main menu {(sceneMade ? "created" : "already existed")}, {made} new rewards. " +
                      "Press Play in the MainMenu scene to try it.");
        }

        private const string MenuArtPath = "Assets/Art/UI/MainMenu.png";

        private const string MenuFrontPath = "Assets/Art/UI/MainMenuFront.png";
        private const string CloudDir = "Assets/Art/UI/Clouds";
        private const string MenuShadePath = "Assets/Art/UI/MainMenuTowerShade.png";

        /// <summary>
        /// Sets up the main menu art in the UI theme:
        ///   Assets/Art/UI/MainMenu.png        the full picture (sky + tower + title + buttons)
        ///   Assets/Art/UI/MainMenuFront.png   the same picture with the sky cut out (clouds go behind it)
        ///   Assets/Art/UI/Clouds/*.png        single clouds with transparent backgrounds
        /// Also sets where the buttons, flames and title stars are in this picture.
        /// </summary>
        [MenuItem("Hollow Tower/Use Main Menu Art")]
        public static void UseMenuArt()
        {
            if (!MakeSprite(MenuArtPath, mipmaps: false))
            {
                Debug.LogError($"[Hollow Tower] Put the menu picture at {MenuArtPath} first.");
                return;
            }
            MakeSprite(MenuFrontPath, mipmaps: false);

            var clouds = new System.Collections.Generic.List<Sprite>();
            if (AssetDatabase.IsValidFolder(CloudDir))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CloudDir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (MakeSprite(path, mipmaps: true)) clouds.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
                }
            }

            SpellTestSceneBuilder.EnsureFolder("Assets", "Resources");
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            theme.menuBackground = AssetDatabase.LoadAssetAtPath<Sprite>(MenuArtPath);
            theme.menuForeground = AssetDatabase.LoadAssetAtPath<Sprite>(MenuFrontPath);
            if (MakeSprite(MenuShadePath, mipmaps: false))
                theme.menuTowerShade = AssetDatabase.LoadAssetAtPath<Sprite>(MenuShadePath);
            theme.menuClouds = clouds.ToArray();
            theme.menuArtHasTitleAndButtons = true;
            theme.menuArtMaterial = null; // the parallax cloud layers replace the old cloud-swirl shader

            // Positions in this picture (0-1, 0,0 = bottom-left). Change them in the UITheme if the art changes.
            theme.menuButtonAreas = new[]
            {
                new Rect(0.326f, 0.480f, 0.180f, 0.062f),
                new Rect(0.326f, 0.403f, 0.180f, 0.062f),
                new Rect(0.326f, 0.323f, 0.180f, 0.062f),
                new Rect(0.326f, 0.244f, 0.180f, 0.062f),
            };
            theme.menuFlameSpots = new[]
            {
                new Vector2(0.652f, 0.522f), new Vector2(0.547f, 0.373f), new Vector2(0.493f, 0.256f),
                new Vector2(0.943f, 0.362f), new Vector2(0.841f, 0.182f), new Vector2(0.807f, 0.724f),
            };
            theme.menuTwinkleSpots = new[] { new Vector2(0.314f, 0.841f), new Vector2(0.328f, 0.609f) };

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Main menu art set: {clouds.Count} clouds, tower cut-out {(theme.menuForeground != null ? "found" : "MISSING")}. Press Play in the MainMenu scene.");
        }

        private const string SettingsArtDir = "Assets/Art/UI/Settings";
        private const string FontPath = "Assets/Art/Fonts/EBGaramond-SemiBold.ttf"; // matches the settings mockups

        /// <summary>
        /// Puts Tala's settings art (Assets/Art/UI/Settings) and the EB Garamond font into the UI theme.
        /// Border numbers = how many pixels at each edge don't stretch (9-slice).
        /// </summary>
        [MenuItem("Hollow Tower/Use Settings Art")]
        public static void UseSettingsArt()
        {
            Sprite S(string file, Vector4 border = default, bool mip = false)
            {
                string path = $"{SettingsArtDir}/{file}.png";
                if (!MakeSprite(path, mip, border)) { Debug.LogWarning("[Hollow Tower] Missing " + path); return null; }
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            SpellTestSceneBuilder.EnsureFolder("Assets", "Resources");
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            // Vector4 border = (left, bottom, right, top)
            theme.settingsFrame = S("SettingsFrame");
            theme.keyButtonSprite = S("KeyButton", new Vector4(14, 9, 14, 9));
            theme.ornateButtonSprite = S("OrnateButton", new Vector4(48, 0, 48, 0));
            theme.dropdownSprite = S("Dropdown", new Vector4(12, 9, 44, 9));
            theme.checkBoxSprite = S("CheckBox");
            theme.checkMarkSprite = S("CheckMark");
            theme.sliderTrackSprite = S("SliderTrack", new Vector4(16, 0, 16, 0));
            theme.sliderFillSprite = S("SliderFill");
            theme.sliderHandleSprite = S("SliderHandle");

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null) theme.font = font;
            else Debug.LogWarning("[Hollow Tower] Font not found at " + FontPath);

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Settings art set in UITheme" + (theme.settingsFrame != null ? "." : " — frame MISSING."));
        }

        private const string PauseArtPath = "Assets/Art/UI/Pause/PauseMenu.png";
        private const string RewardCardDir = "Assets/Art/UI/Rewards";

        /// <summary>Tala's pause window (Assets/Art/UI/Pause/PauseMenu.png) into the UI theme.</summary>
        [MenuItem("Hollow Tower/Use Pause Menu Art")]
        public static void UsePauseArt()
        {
            if (!MakeSprite(PauseArtPath, mipmaps: false)) { Debug.LogWarning("[Hollow Tower] Missing " + PauseArtPath); return; }
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            theme.pauseFrame = AssetDatabase.LoadAssetAtPath<Sprite>(PauseArtPath);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Pause menu art set in UITheme.");
        }

        /// <summary>Gives each reward its card picture: Assets/Art/UI/Rewards/Card_&lt;reward id&gt;.png.</summary>
        [MenuItem("Hollow Tower/Use Reward Card Art")]
        public static void UseRewardCards()
        {
            int set = 0, missing = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:RewardData", new[] { RewardDir }))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardData>(AssetDatabase.GUIDToAssetPath(guid));
                string path = $"{RewardCardDir}/Card_{reward.id}.png";
                if (MakeSprite(path, mipmaps: false))
                {
                    reward.cardArt = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    EditorUtility.SetDirty(reward);
                    set++;
                }
                else
                {
                    missing++;
                    Debug.LogWarning($"[Hollow Tower] No card picture for reward '{reward.id}' (expected {path}). It will use the plain card.");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Reward card art: {set} set, {missing} missing.");
        }

        private const string IconDir = "Assets/Art/UI/Icons";

        /// <summary>
        /// Puts the skill and element icons (Assets/Art/UI/Icons/&lt;Element&gt;_&lt;Skill&gt;.png and
        /// Element_&lt;Element&gt;.png) on the element assets in Assets/Data/Elements, for the HUD.
        /// </summary>
        [MenuItem("Hollow Tower/Use Skill Icons")]
        public static void UseSkillIcons()
        {
            Sprite S(string file)
            {
                string path = $"{IconDir}/{file}.png";
                return MakeSprite(path, mipmaps: false) ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null;
            }

            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ElementData"))
            {
                var e = AssetDatabase.LoadAssetAtPath<ElementData>(AssetDatabase.GUIDToAssetPath(guid));
                string el = e.type.ToString(); // Fire / Ice / Lightning
                e.icon = S($"Element_{el}");
                e.normalAttackIcon = S($"{el}_Normal");
                e.projectileIcon = S($"{el}_Projectile");
                e.orbIcon = S($"{el}_Orb");
                e.novaIcon = S($"{el}_Nova");
                e.chainReactionIcon = S($"{el}_ChainReaction");
                e.fusionIcon = S($"{el}_Fusion") ?? S($"{el}_Arc"); // Fusion Strike (Q)
                EditorUtility.SetDirty(e);
                count++;
                if (e.icon == null || e.projectileIcon == null) Debug.LogWarning($"[Hollow Tower] Some icons missing for {el}.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Skill icons set on {count} elements.");
        }

        private const string UpgradeDir = "Assets/Resources/Upgrades";

        /// <summary>Creates the starting Soul Altar upgrades (only the missing ones).</summary>
        [MenuItem("Hollow Tower/Create Soul Altar Upgrades")]
        public static void CreateUpgrades()
        {
            SpellTestSceneBuilder.EnsureFolder("Assets", "Resources");
            SpellTestSceneBuilder.EnsureFolder("Assets/Resources", "Upgrades");
            int n = 0;
            // Elements: more damage, stronger effects.
            n += U("fire_power", "Ember Mastery", "+{0} damage with Fire spells.", UpgradeCategory.Fire, UpgradeStat.ElementDamage, 0.08f, true, 5, 40, 30, 0);
            n += U("fire_potency", "Searing Flames", "Burn is {0} stronger and lasts {0} longer.", UpgradeCategory.Fire, UpgradeStat.ElementPotency, 0.15f, true, 3, 60, 45, 1);
            n += U("ice_power", "Frost Mastery", "+{0} damage with Ice spells.", UpgradeCategory.Ice, UpgradeStat.ElementDamage, 0.08f, true, 5, 40, 30, 0);
            n += U("ice_potency", "Deep Freeze", "Freeze and slow last {0} longer.", UpgradeCategory.Ice, UpgradeStat.ElementPotency, 0.15f, true, 3, 60, 45, 1);
            n += U("lightning_power", "Storm Mastery", "+{0} damage with Lightning spells.", UpgradeCategory.Lightning, UpgradeStat.ElementDamage, 0.08f, true, 5, 40, 30, 0);
            n += U("lightning_potency", "High Voltage", "Shock is {0} stronger and lasts {0} longer.", UpgradeCategory.Lightning, UpgradeStat.ElementPotency, 0.15f, true, 3, 60, 45, 1);
            // Reactions: more damage.
            n += U("shatter_power", "Shatter", "Shatter (Fire + Ice) deals {0} more damage.", UpgradeCategory.Reactions, UpgradeStat.ShatterDamage, 0.25f, true, 4, 50, 40, 0);
            n += U("overload_power", "Overload", "Overload (Fire + Lightning) deals {0} more damage.", UpgradeCategory.Reactions, UpgradeStat.OverloadDamage, 0.25f, true, 4, 50, 40, 1);
            n += U("charged_freeze_power", "Charged Freeze", "Charged Freeze (Ice + Lightning) deals {0} more damage.", UpgradeCategory.Reactions, UpgradeStat.ChargedFreezeDamage, 0.25f, true, 4, 50, 40, 2);
            // The witch herself.
            n += U("vitality", "Vitality", "+{0} max health.", UpgradeCategory.Witch, UpgradeStat.MaxHealth, 10f, false, 5, 40, 30, 0);
            n += U("swift_feet", "Swift Feet", "Move {0} faster.", UpgradeCategory.Witch, UpgradeStat.MoveSpeed, 0.04f, true, 3, 50, 40, 1);
            n += U("shadow_step", "Shadow Step", "Dodge cooldown {0} shorter.", UpgradeCategory.Witch, UpgradeStat.DodgeCooldown, 0.08f, true, 3, 50, 40, 2);
            n += U("quick_casting", "Quick Casting", "Delivery style (E) cooldown {0} shorter.", UpgradeCategory.Witch, UpgradeStat.DeliveryCooldown, 0.06f, true, 3, 60, 45, 3);
            n += U("deep_focus", "Deep Focus", "Chain Reaction (Q) charges {0} faster.", UpgradeCategory.Witch, UpgradeStat.ChainCharge, 0.10f, true, 3, 60, 45, 4);
            n += U("soul_harvest", "Soul Harvest", "Enemies drop {0} more Soul Ink.", UpgradeCategory.Witch, UpgradeStat.SoulInkGain, 0.10f, true, 3, 70, 50, 5);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Soul Altar: {n} new upgrades in {UpgradeDir}. Press Tab in the Cell to open it.");
        }

        private static int U(string id, string name, string desc, UpgradeCategory cat, UpgradeStat stat, float value, bool percent,
                             int maxLevel, int baseCost, int increase, int order)
        {
            string path = $"{UpgradeDir}/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<UpgradeData>(path) != null) return 0;
            var u = ScriptableObject.CreateInstance<UpgradeData>();
            u.id = id; u.displayName = name; u.description = desc; u.category = cat; u.stat = stat;
            u.valuePerLevel = value; u.isPercent = percent; u.maxLevel = maxLevel;
            u.baseCost = baseCost; u.costIncrease = increase; u.order = order;
            AssetDatabase.CreateAsset(u, path);
            return 1;
        }

        /// <summary>For testing the Soul Altar.</summary>
        [MenuItem("Hollow Tower/Test: Give 500 Soul Ink")]
        public static void GiveInk()
        {
            SaveSystem.Load();
            SaveSystem.Data.soulInk += 500;
            SaveSystem.Save();
            Debug.Log($"[Hollow Tower] Soul Ink is now {SaveSystem.Data.soulInk}.");
        }

        /// <summary>Runs all the art setup steps at once.</summary>
        private const string HealthArtDir = "Assets/Art/UI/Health";
        private const string ScribeArtDir = "Assets/Art/UI/Scribe";
        private static string[] ScribeFaceNames => HollowTower.Scribe.ScribeDialogue.FaceNames;

        /// <summary>Thorny heart health bar: Assets/Art/UI/Health/HealthFrame/HealthBack/HealthFill.png.</summary>
        [MenuItem("Hollow Tower/Use Health Bar Art")]
        public static void UseHealthArt()
        {
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            Sprite Load(string n) => MakeSprite($"{HealthArtDir}/{n}.png", mipmaps: false) ? AssetDatabase.LoadAssetAtPath<Sprite>($"{HealthArtDir}/{n}.png") : null;
            theme.hpFrame = Load("HealthFrame");
            theme.hpBack = Load("HealthBack");
            theme.hpFill = Load("HealthFill");
            theme.hpFillRange = new Vector2(0.242f, 0.9315f);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log(theme.hpFrame != null ? "[Hollow Tower] Health bar art set in UITheme." : "[Hollow Tower] Missing health bar art in " + HealthArtDir);
        }

        /// <summary>Scribe dialogue box, answer button and her 6 faces: Assets/Art/UI/Scribe/.</summary>
        [MenuItem("Hollow Tower/Use Scribe Dialogue Art")]
        public static void UseScribeArt()
        {
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            Sprite Load(string n) => MakeSprite($"{ScribeArtDir}/{n}.png", mipmaps: false) ? AssetDatabase.LoadAssetAtPath<Sprite>($"{ScribeArtDir}/{n}.png") : null;
            theme.scribeFrame = Load("ScribeDialogFrame");
            theme.scribeButton = Load("ScribeButton");
            theme.scribeFaces = new Sprite[ScribeFaceNames.Length];
            for (int i = 0; i < ScribeFaceNames.Length; i++) theme.scribeFaces[i] = Load("Scribe_" + ScribeFaceNames[i]);
            if (theme.scribeFaces[0] != null) theme.scribePortrait = theme.scribeFaces[0];
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log(theme.scribeFrame != null ? "[Hollow Tower] Scribe dialogue art set in UITheme." : "[Hollow Tower] Missing Scribe art in " + ScribeArtDir);
        }

        /// <summary>Death and loading screens: Assets/Art/UI/Screens/DeathScreen, LoadingBack, LoadingBar.png.</summary>
        [MenuItem("Hollow Tower/Use Death, Loading And Altar Art")]
        public static void UseScreenArt()
        {
            const string dir = "Assets/Art/UI/Screens";
            var theme = SpellTestSceneBuilder.LoadOrCreate<UITheme>("Assets/Resources/UITheme.asset", _ => { });
            Sprite Load(string n) => MakeSprite($"{dir}/{n}.png", mipmaps: false) ? AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/{n}.png") : null;
            theme.deathScreen = Load("DeathScreen");
            theme.loadingBack = Load("LoadingBack");
            theme.loadingBar = Load("LoadingBar");
            theme.altarFrame = Load("AltarFrame");
            theme.altarTabLit = Load("Altar/TabLit");
            theme.altarCard = Load("Altar/UpgradeCard");
            theme.altarPill = Load("Altar/InkPill");
            string[] cats = { "Fire", "Ice", "Lightning", "Reactions", "Witch" };
            theme.altarTabIcons = new Sprite[cats.Length];
            for (int i = 0; i < cats.Length; i++) theme.altarTabIcons[i] = Load("Altar/TabIcon_" + cats[i]);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log(theme.deathScreen != null ? "[Hollow Tower] Death and loading screen art set in UITheme." : "[Hollow Tower] Missing art in " + dir);
        }

        [MenuItem("Hollow Tower/Use All UI Art", priority = 0)]
        public static void UseAllArt()
        {
            UseMenuArt();
            UseSettingsArt();
            UsePauseArt();
            UseRewardCards();
            UseSkillIcons();
            UseHealthArt();
            UseScribeArt();
            UseScreenArt();
        }

        private static bool MakeSprite(string path, bool mipmaps) => MakeSprite(path, mipmaps, Vector4.zero);

        private static bool MakeSprite(string path, bool mipmaps, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = mipmaps;
            importer.maxTextureSize = 4096;
            // UI art: full quality (no compression, no mipmaps = sharpest). Clouds keep mipmaps + compression (there are many).
            importer.textureCompression = mipmaps ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return true;
        }

        private const string CloudMaskPath = "Assets/Art/UI/MainMenuCloudMask.png";
        private const string CloudMatPath = "Assets/Art/UI/MenuCloudFlow.mat";

        /// <summary>Material that makes the clouds drift. Needs the cloud mask (white = clouds) next to the picture.</summary>
        private static Material CreateCloudMaterial()
        {
            var shader = Shader.Find("HollowTower/UI/MenuCloudFlow");
            var maskImporter = AssetImporter.GetAtPath(CloudMaskPath) as TextureImporter;
            if (shader == null || maskImporter == null)
            {
                Debug.LogWarning("[Hollow Tower] Cloud shader or mask missing, the clouds won't move.");
                return null;
            }
            maskImporter.textureType = TextureImporterType.Default;
            maskImporter.sRGBTexture = false;
            maskImporter.mipmapEnabled = false;
            maskImporter.wrapMode = TextureWrapMode.Clamp;
            maskImporter.textureCompression = TextureImporterCompression.Uncompressed;
            maskImporter.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(CloudMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, CloudMatPath);
            }
            mat.shader = shader;
            mat.SetTexture("_FlowMask", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudMaskPath));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Hollow Tower/Delete Save File")]
        public static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Delete save?", "Deletes save.json (Soul Ink, stats, current run). Settings are kept.", "Delete", "Cancel")) return;
            if (File.Exists(SaveSystem.FilePath)) File.Delete(SaveSystem.FilePath);
            SaveSystem.Load();
            Debug.Log("[Hollow Tower] Save deleted: " + SaveSystem.FilePath);
        }

        // ---------- rewards ----------

        private static int CreateRewards()
        {
            int n = 0;
            n += R("heal", "Mended Pages", "Restore 40% of your health.", RewardRarity.Common, (RewardEffect.Heal, 0.4f));
            n += R("max_health", "Thicker Binding", "+20 max health.", RewardRarity.Common, (RewardEffect.MaxHealth, 20f));
            n += R("all_damage", "Sharpened Quill", "All spells deal +15% damage.", RewardRarity.Rare, (RewardEffect.AllDamage, 0.15f));
            n += R("fire_damage", "Ember Ink", "Fire spells deal +30% damage.", RewardRarity.Common, (RewardEffect.FireDamage, 0.3f));
            n += R("ice_damage", "Frost Ink", "Ice spells deal +30% damage.", RewardRarity.Common, (RewardEffect.IceDamage, 0.3f));
            n += R("lightning_damage", "Storm Ink", "Lightning spells deal +30% damage.", RewardRarity.Common, (RewardEffect.LightningDamage, 0.3f));
            n += R("delivery_cooldown", "Quick Hands", "Delivery style (E) cooldown -25%.", RewardRarity.Rare, (RewardEffect.DeliveryCooldown, 0.25f));
            n += R("chain_charge", "Restless Spirit", "Chain Reaction (Q) charges 40% faster.", RewardRarity.Rare, (RewardEffect.ChainCharge, 0.4f));
            n += R("move_speed", "Light Steps", "Move 12% faster.", RewardRarity.Common, (RewardEffect.MoveSpeed, 0.12f));
            n += R("dodge_cooldown", "Shadow Slip", "Dodge cooldown -30%.", RewardRarity.Common, (RewardEffect.DodgeCooldown, 0.3f));
            n += R("soul_siphon", "Soul Siphon", "Heal 3 health for every enemy you kill.", RewardRarity.Rare, (RewardEffect.HealPerKill, 3f));
            n += R("glass_cannon", "Glass Cannon", "All spells deal +40% damage, but -20 max health.", RewardRarity.Epic,
                   (RewardEffect.AllDamage, 0.4f), (RewardEffect.MaxHealth, -20f));
            return n;
        }

        private static int R(string id, string name, string desc, RewardRarity rarity, params (RewardEffect e, float v)[] mods)
        {
            string path = $"{RewardDir}/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<RewardData>(path) != null) return 0;
            var r = ScriptableObject.CreateInstance<RewardData>();
            r.id = id;
            r.displayName = name;
            r.description = desc;
            r.rarity = rarity;
            foreach (var m in mods) r.modifiers.Add(new RewardModifier { effect = m.e, value = m.v });
            AssetDatabase.CreateAsset(r, path);
            return 1;
        }
    }
}
