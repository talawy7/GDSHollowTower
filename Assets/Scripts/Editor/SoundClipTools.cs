// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Small helpers to turn a downloaded sound (Freesound / Kenney, CC0) into a game sound:
// cut the useful part, fade it, make it loop if needed, match the loudness of the sound it
// replaces, mix several sounds into one, and write the result as a 16-bit WAV.
// Called from code (no menu): the source clips are first copied into Assets/_SoundWork.

using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class SoundClipTools
    {
        public const string WorkFolder = "Assets/_SoundWork";

        /// <summary>Samples of a clip, interleaved, after making sure Unity can read them.</summary>
        public static float[] Read(string assetPath, out int channels, out int rate)
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(assetPath);
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.DecompressOnLoad || imp.loadInBackground)
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = false;
                imp.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            clip.LoadAudioData();
            channels = clip.channels; rate = clip.frequency;
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            return data;
        }

        /// <summary>Mono, at 'rate'. Simple linear resampling is good enough for short effects.</summary>
        public static float[] ReadMono(string assetPath, int rate)
        {
            int ch, r;
            var d = Read(assetPath, out ch, out r);
            int n = d.Length / ch;
            var mono = new float[n];
            for (int i = 0; i < n; i++) { float sum = 0f; for (int c = 0; c < ch; c++) sum += d[i * ch + c]; mono[i] = sum / ch; }
            if (r == rate) return mono;
            int m = (int)((long)n * rate / r);
            var outp = new float[m];
            for (int i = 0; i < m; i++)
            {
                float t = (float)i * r / rate; int a = (int)t; float f = t - a;
                float x0 = mono[Mathf.Min(a, n - 1)], x1 = mono[Mathf.Min(a + 1, n - 1)];
                outp[i] = x0 + (x1 - x0) * f;
            }
            return outp;
        }

        /// <summary>First sample louder than 'threshold' of the peak (to skip silence at the start).</summary>
        public static int FirstSound(float[] x, float threshold = 0.05f)
        {
            float peak = 0f; foreach (var v in x) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < x.Length; i++) if (Mathf.Abs(x[i]) > peak * threshold) return i;
            return 0;
        }

        public static float[] Cut(float[] x, int start, int length)
        {
            start = Mathf.Clamp(start, 0, x.Length);
            length = Mathf.Clamp(length, 0, x.Length - start);
            var y = new float[length];
            System.Array.Copy(x, start, y, 0, length);
            return y;
        }

        public static void Fade(float[] x, int fadeIn, int fadeOut)
        {
            for (int i = 0; i < fadeIn && i < x.Length; i++) x[i] *= (float)i / fadeIn;
            for (int i = 0; i < fadeOut && i < x.Length; i++) x[x.Length - 1 - i] *= (float)i / fadeOut;
        }

        /// <summary>Seamless loop: the last 'cross' samples are blended into the start.</summary>
        public static float[] MakeLoop(float[] x, int cross)
        {
            cross = Mathf.Min(cross, x.Length / 3);
            var y = new float[x.Length - cross];
            System.Array.Copy(x, y, y.Length);
            for (int i = 0; i < cross; i++)
            {
                float t = (float)i / cross; // start of loop fades in while the tail fades out
                y[i] = x[i] * t + x[x.Length - cross + i] * (1f - t);
            }
            return y;
        }

        public static float Rms(float[] x)
        {
            double s = 0; foreach (var v in x) s += v * v;
            return x.Length == 0 ? 0f : (float)System.Math.Sqrt(s / x.Length);
        }

        /// <summary>Scale to the given RMS, never letting the peak go over 0.97.</summary>
        public static void MatchLoudness(float[] x, float targetRms)
        {
            float r = Rms(x); if (r < 1e-6f) return;
            float g = targetRms / r;
            float peak = 0f; foreach (var v in x) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak * g > 0.97f) g = 0.97f / peak;
            for (int i = 0; i < x.Length; i++) x[i] *= g;
        }

        /// <summary>Adds 'b' into 'a' starting at 'offset' (a grows if needed).</summary>
        public static float[] MixInto(float[] a, float[] b, int offset, float gain)
        {
            int len = Mathf.Max(a.Length, offset + b.Length);
            var y = new float[len];
            System.Array.Copy(a, y, a.Length);
            for (int i = 0; i < b.Length; i++) if (offset + i >= 0) y[offset + i] += b[i] * gain;
            return y;
        }

        public static void WriteWav(string path, float[] mono, int rate)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = mono.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var v in mono) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
            }
        }
    }
}
