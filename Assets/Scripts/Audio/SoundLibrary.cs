// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Every sound and music file of the game, found by its file name.
// Variants (SFX_Footstep_Stone_01, _02, _03) are grouped under one id
// ("SFX_Footstep_Stone") and one of them is picked at random.
//
// You don't fill this by hand: Hollow Tower > Audio > Rebuild Sound Library
// (it also rebuilds itself when files in Assets/Audio change).
// The asset lives in Resources/Audio so the game can load it from anywhere.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowTower.Audio
{
    [CreateAssetMenu(menuName = "Hollow Tower/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/SoundLibrary";

        [Serializable]
        public class Entry
        {
            public string id;
            public AudioClip[] clips;
            [Tooltip("This sound's own volume. Tweak it here if one sound is too loud or too quiet.")]
            [Range(0f, 1f)] public float volume = 1f;
        }

        public List<Entry> entries = new List<Entry>();

        private Dictionary<string, Entry> lookup;

        // The lookup is only a cache: forget it whenever the list is rebuilt or edited,
        // otherwise a replaced sound file (same number of sounds) keeps pointing at the old one.
        public void ClearCache() => lookup = null;
        private void OnEnable() => lookup = null;

        public Entry Find(string id)
        {
            if (lookup == null || lookup.Count != entries.Count)
            {
                lookup = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.id)) lookup[e.id] = e;
            }
            return lookup.TryGetValue(id, out var entry) ? entry : null;
        }

        /// <summary>A random clip for this id, or null if there is none.</summary>
        public AudioClip Pick(string id, out float volume)
        {
            volume = 1f;
            var e = Find(id);
            if (e == null || e.clips == null || e.clips.Length == 0) return null;
            volume = e.volume;
            return e.clips[UnityEngine.Random.Range(0, e.clips.Length)];
        }

        public bool Has(string id) => Find(id) != null;

        private void OnValidate() => lookup = null;
    }
}
