// AI-assisted: Claude (Anthropic) wrote this editor-only test tool.
// Team changes: (none yet)
// 22 Dec: menu "Hollow Tower > Debug > Test Morgana AI". It enters Play mode and sends three test lines
//   (friendly, rude, asking for help) through the real MorganaLLM.Ask, then logs each checked reply
//   and its time in ms to the Console. Nothing in the game uses it; it never changes the save.

using HollowTower.Scribe;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    [InitializeOnLoad]
    public static class MorganaAITest
    {
        private const string Flag = "MorganaAITest.Pending";
        private static readonly string[] Lines =
        {
            "Thank you for helping me, Morgana.",
            "Shut up, old woman.",
            "Help, the skeleton archers keep killing me.",
        };

        static MorganaAITest()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Hollow Tower/Debug/Test Morgana AI")]
        private static void Run()
        {
            if (EditorApplication.isPlaying) { SendAll(); return; }
            SessionState.SetBool(Flag, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            SendAll();
        }

        private static void SendAll()
        {
            Debug.Log("[Morgana test] key file found: " + MorganaLLM.HasKey);
            string memory = ScribeBrain.MemorySummary();
            foreach (var line in Lines)
            {
                string said = line;
                MorganaLLM.Ask(said, memory, r =>
                {
                    if (r == null) Debug.Log("[Morgana test] \"" + said + "\" -> no model answer, she uses a written line (fallback)");
                    else Debug.Log("[Morgana test] \"" + said + "\" -> " + r.ms + " ms | intent " + r.intent + " | boon " + r.boon + " | \"" + r.reply + "\"");
                });
            }
        }
    }
}
