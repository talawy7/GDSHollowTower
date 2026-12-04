// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hover and click sounds for a UI button. GameAudio adds it to every Button
// it finds, including the ones the menus build in code.
// Buttons that go back or close (Back, Close, Resume, Cancel...) play the
// softer "back" click instead of the normal one.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HollowTower.Audio
{
    [RequireComponent(typeof(Button))]
    public class UIButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        private static readonly string[] BackWords = { "back", "close", "resume", "cancel", "leave", "return", "no" };

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClick);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable) Sound.Play("SFX_UI_Hover", 0.35f, 0.03f, 0.04f);
        }

        private void OnClick() => Sound.Play(IsBackButton() ? "SFX_UI_Back" : "SFX_UI_Click", 0.7f, 0.03f);

        private bool IsBackButton()
        {
            var t = GetComponentInChildren<Text>();
            string label = (t != null ? t.text : name).Trim().ToLowerInvariant();
            foreach (var w in BackWords)
                if (label == w || label.StartsWith(w + " ")) return true;
            return false;
        }
    }
}
