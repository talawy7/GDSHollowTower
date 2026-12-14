// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 14 Dec (Tala's new UI pictures): fields for the two yes/no boxes, Morgana's boon card and the Soul Ink / floor
//   plates on the HUD. Empty = the old plain look, so nothing breaks.
//
// The look of all menus (main menu, settings, pause, rewards) in one asset:
// Assets/Resources/UITheme. Drop in your own font and sprites (e.g. made from
// the UI image prompts) and every menu updates. Empty sprite = flat color.
// Tip: set sprites to "Sprite (2D and UI)" with 9-slice borders so frames stretch nicely.

using System;
using UnityEngine;

namespace HollowTower.UI
{
    [CreateAssetMenu(fileName = "UITheme", menuName = "Hollow Tower/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Header("Font (empty = Unity's built-in font)")]
        public Font font;

        [Header("Sprites (optional)")]
        public Sprite panelSprite;
        public Sprite buttonSprite;
        public Sprite cardSprite;
        public Sprite menuBackground;

        [Header("Main menu art (positions are 0-1 of the picture, 0,0 = bottom-left)")]
        [Tooltip("The menu picture already has the title and the 4 buttons drawn in. The game puts clickable areas over them.")]
        public bool menuArtHasTitleAndButtons = true;
        [Tooltip("Continue, New Game, Settings, Quit — x, y = center, width, height.")]
        public Rect[] menuButtonAreas =
        {
            new Rect(0.329f, 0.467f, 0.186f, 0.062f),
            new Rect(0.329f, 0.387f, 0.186f, 0.060f),
            new Rect(0.329f, 0.306f, 0.186f, 0.060f),
            new Rect(0.329f, 0.225f, 0.186f, 0.060f),
        };
        [Tooltip("Glowing flames in the picture that flicker.")]
        public Vector2[] menuFlameSpots =
        {
            new Vector2(0.548f, 0.356f), new Vector2(0.654f, 0.518f), new Vector2(0.493f, 0.235f),
            new Vector2(0.955f, 0.352f), new Vector2(0.849f, 0.160f), new Vector2(0.813f, 0.724f),
        };
        [Tooltip("Stars on the title that twinkle.")]
        public Vector2[] menuTwinkleSpots = { new Vector2(0.315f, 0.85f), new Vector2(0.331f, 0.607f) };
        [Header("Settings window art (empty frame = plain style)")]
        [Tooltip("The whole window: frame, parchment, side tabs, title and Back are drawn in it.")]
        public Sprite settingsFrame;
        [Tooltip("Audio, Video, Gameplay, Controls side tabs in the frame — x, y = center, width, height (0-1, 0,0 = bottom-left).")]
        public Rect[] settingsTabAreas =
        {
            new Rect(0.126f, 0.780f, 0.150f, 0.068f),
            new Rect(0.126f, 0.690f, 0.150f, 0.068f),
            new Rect(0.127f, 0.599f, 0.150f, 0.068f),
            new Rect(0.128f, 0.507f, 0.150f, 0.068f),
        };
        public Rect settingsBackArea = new Rect(0.119f, 0.147f, 0.130f, 0.068f);
        [Tooltip("Where the rows go: x, y = bottom-left corner, width, height (0-1).")]
        public Rect settingsContentArea = new Rect(0.285f, 0.125f, 0.505f, 0.650f);
        public Sprite keyButtonSprite, ornateButtonSprite, dropdownSprite, checkBoxSprite, checkMarkSprite;
        public Sprite sliderTrackSprite, sliderFillSprite, sliderHandleSprite;
        public Color settingsText = new Color(0.12f, 0.03f, 0.11f, 1f);
        public Color settingsTextOnDark = new Color(1f, 0.95f, 0.9f, 1f);
        public Color settingsHighlight = new Color(1f, 0.85f, 0.9f, 1f);

        [Header("Soul Altar art (empty = plain window)")]
        public Sprite altarFrame;
        public Sprite altarTabLit;      // the glowing tab plate (open tab)
        public Sprite[] altarTabIcons;  // Fire, Ice, Lightning, Reactions, Witch
        public Sprite altarCard;        // one upgrade card
        public Sprite altarPill;        // the little cost plate on a card

        [Header("Death and loading screens")]
        public Sprite deathScreen;
        public Sprite loadingBack;
        public Sprite loadingBar;

        [Header("Health bar art (empty = plain bar)")]
        public Sprite hpFrame;
        public Sprite hpBack;
        public Sprite hpFill;
        [Tooltip("Where the red bar starts and ends in the picture (0-1 of its width).")]
        public Vector2 hpFillRange = new Vector2(0.242f, 0.9315f);

        [Header("The Scribe")]
        [Tooltip("Her picture in the dialogue box (empty = placeholder glow).")]
        public Sprite scribePortrait;
        [Tooltip("Dialogue box art with a hole for her face (empty = plain box).")]
        public Sprite scribeFrame;
        [Tooltip("One answer button (text is drawn on top).")]
        public Sprite scribeButton;
        [Tooltip("Her faces: Neutral, Interested, Happy, Wary, Angry, Surprised.")]
        public Sprite[] scribeFaces;

        [Header("Pause menu art (empty = plain style)")]
        [Tooltip("Whole pause window with its 5 buttons drawn in: Continue, Settings, Restart Run, Return to Main Menu, Quit.")]
        public Sprite pauseFrame;
        [Tooltip("The 5 drawn buttons — x, y = center, width, height (0-1 of the picture, 0,0 = bottom-left).")]
        public Rect[] pauseButtonAreas =
        {
            new Rect(0.506f, 0.681f, 0.667f, 0.075f),
            new Rect(0.506f, 0.576f, 0.667f, 0.075f),
            new Rect(0.506f, 0.474f, 0.667f, 0.075f),
            new Rect(0.506f, 0.372f, 0.667f, 0.075f),
            new Rect(0.506f, 0.265f, 0.667f, 0.075f),
        };

        [Header("Main menu clouds (parallax)")]
        [Tooltip("The menu picture with the sky cut out (tower, ruins, title, buttons). Clouds in layers that are not 'In Front' go behind it.")]
        public Sprite menuForeground;
        [Tooltip("Cloud pictures (transparent background). Each layer picks from these at random.")]
        public Sprite[] menuClouds;
        public MenuCloudLayer[] menuCloudLayers =
        {
            new MenuCloudLayer { name = "Background", count = 5, yRange = new Vector2(0.66f, 0.95f), heightRange = new Vector2(0.09f, 0.15f),
                                 speed = 0.004f, alpha = 0.55f, tint = new Color(0.72f, 0.68f, 0.85f), parallax = 0.3f, inFront = false },
            new MenuCloudLayer { name = "Middle", count = 4, yRange = new Vector2(0.40f, 0.70f), heightRange = new Vector2(0.16f, 0.26f),
                                 speed = 0.010f, alpha = 0.85f, tint = new Color(0.88f, 0.84f, 0.95f), parallax = 0.7f, inFront = false },
            new MenuCloudLayer { name = "Foreground", count = 4, yRange = new Vector2(-0.06f, 0.05f), heightRange = new Vector2(0.18f, 0.28f),
                                 speed = 0.024f, alpha = 0.95f, tint = new Color(0.6f, 0.52f, 0.7f), parallax = 1.6f, inFront = true },
        };

        [Header("Main menu mood")]
        [Tooltip("Dark layer shaped like the tower and ruins (title, buttons and lit windows left out).")]
        public Sprite menuTowerShade;
        [Range(0f, 1f)] public float menuTowerShadeStrength = 0.72f;
        public Color menuFogColor = new Color(0.42f, 0.32f, 0.55f, 1f);
        [Range(0f, 1f)] public float menuFogStrength = 0.38f;

        [Tooltip("Makes the clouds in the picture drift (HollowTower/UI/MenuCloudFlow). Empty = still picture.")]
        public Material menuArtMaterial;
        public Color menuGlow = new Color(0.85f, 0.75f, 1f, 1f);
        public Color menuFlame = new Color(1f, 0.42f, 0.35f, 1f);

        [Header("New UI (14 Dec): yes/no boxes, boon card, HUD plates (empty = plain style)")]
        [Tooltip("Dark yes/no box (main menu: New Game). Title, text and the 2 buttons are drawn on top.")]
        public Sprite confirmDark;
        [Tooltip("Parchment yes/no box (pause menu: Main Menu, Give up).")]
        public Sprite confirmLight;
        [Tooltip("Morgana's boon card (title and text are drawn on top).")]
        public Sprite boonCard;
        [Tooltip("Top-right HUD: the Soul Ink plate with the star and the soul flame.")]
        public Sprite hudInkPlate;
        [Tooltip("Top-right HUD: the small plate under it (The Cell / Floor 2/4 ...). Set left/right borders so it stretches.")]
        public Sprite hudFloorPlate;
        public Color dialogTextOnDark = new Color(0.94f, 0.87f, 0.76f, 1f);
        public Color dialogTextOnParchment = new Color(0.22f, 0.06f, 0.06f, 1f);

        [Header("Colors")]
        public Color screenDim = new Color(0f, 0f, 0f, 0.7f);
        public Color background = new Color(0.04f, 0.04f, 0.07f, 1f);
        public Color panel = new Color(0.10f, 0.10f, 0.14f, 0.97f);
        public Color panelBorder = new Color(0.35f, 0.32f, 0.40f, 1f);
        public Color button = new Color(0.17f, 0.16f, 0.22f, 1f);
        public Color buttonHover = new Color(0.27f, 0.25f, 0.35f, 1f);
        public Color buttonPressed = new Color(0.12f, 0.11f, 0.16f, 1f);
        public Color buttonDisabled = new Color(0.12f, 0.12f, 0.14f, 0.6f);
        public Color text = new Color(0.92f, 0.90f, 0.85f, 1f);
        public Color textDim = new Color(0.62f, 0.60f, 0.58f, 1f);
        public Color title = new Color(0.86f, 0.80f, 0.66f, 1f);
        [Tooltip("Soul Ink teal, used for highlights.")]
        public Color accent = new Color(0.30f, 0.88f, 0.82f, 1f);
        public Color danger = new Color(0.90f, 0.32f, 0.30f, 1f);
    }

    /// <summary>One layer of drifting clouds on the main menu.</summary>
    [Serializable]
    public class MenuCloudLayer
    {
        public string name = "Layer";
        public int count = 4;
        [Tooltip("Where the cloud centers can be, 0 = bottom of the picture, 1 = top.")]
        public Vector2 yRange = new Vector2(0.5f, 0.9f);
        [Tooltip("Cloud height as a part of the picture's height.")]
        public Vector2 heightRange = new Vector2(0.1f, 0.2f);
        [Tooltip("Picture widths per second (0.01 = crosses the screen in ~100 s).")]
        public float speed = 0.01f;
        [Range(0f, 1f)] public float alpha = 1f;
        public Color tint = Color.white;
        [Tooltip("How much this layer follows the mouse. Far layers small, near layers big.")]
        public float parallax = 1f;
        [Tooltip("In front of the tower (otherwise behind it).")]
        public bool inFront;
    }
}
