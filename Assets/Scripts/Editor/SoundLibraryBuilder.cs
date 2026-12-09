// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Fills the SoundLibrary from the files in Assets/Audio, by file name.
//   SFX_Fire_Cast.mp3               -> id "SFX_Fire_Cast"
//   SFX_Footstep_Stone_01/02/03.mp3 -> id "SFX_Footstep_Stone" with 3 variants
// Runs by itself when audio files are added, removed or renamed, and from
// Hollow Tower > Audio > Rebuild Sound Library. Volumes you set in the
// library are kept when it rebuilds.
//
// It also sets import settings: sound effects mono + loaded into memory,
// music streamed from disk (a 1-minute WAV would otherwise sit in memory).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HollowTower.Audio;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public class SoundLibraryBuilder : AssetPostprocessor
    {
        private const string AudioRoot = "Assets/Audio";
        private const string LibraryPath = "Assets/Resources/Audio/SoundLibrary.asset";
        private static readonly Regex VariantSuffix = new Regex(@"_\d{2}$");

        [MenuItem("Hollow Tower/Audio/Rebuild Sound Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            bool isNew = lib == null;
            if (isNew) lib = ScriptableObject.CreateInstance<SoundLibrary>();

            var oldVolumes = lib.entries.Where(e => e != null && !string.IsNullOrEmpty(e.id))
                                        .GroupBy(e => e.id).ToDictionary(g => g.Key, g => g.First().volume);

            var groups = new SortedDictionary<string, List<AudioClip>>();
            if (AssetDatabase.IsValidFolder(AudioRoot))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) continue;
                    string id = VariantSuffix.Replace(Path.GetFileNameWithoutExtension(path), "");
                    if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<AudioClip>();
                    list.Add(clip);
                }
            }

            lib.entries = groups.Select(g => new SoundLibrary.Entry
            {
                id = g.Key,
                clips = g.Value.OrderBy(c => c.name).ToArray(),
                volume = oldVolumes.TryGetValue(g.Key, out float v) ? v : 1f,
            }).ToList();

            if (isNew) AssetDatabase.CreateAsset(lib, LibraryPath);
            lib.ClearCache();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sound] Sound library: {lib.entries.Count} sounds ({groups.Values.Sum(l => l.Count)} files).");
        }

        // ---------- automatic ----------

        private static bool IsOurAudio(string path) =>
            path.StartsWith(AudioRoot + "/") && (path.EndsWith(".wav") || path.EndsWith(".mp3") || path.EndsWith(".ogg"));

        private void OnPreprocessAudio()
        {
            if (!IsOurAudio(assetPath)) return;
            var importer = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/") || Path.GetFileName(assetPath).StartsWith("Music_");

            var s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.7f : 0.6f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = s;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(IsOurAudio))
                EditorApplication.delayCall += Rebuild; // after the import has finished
        }
    }
}
