// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// A looping sound attached to an object (torch, flying fireball, ghost...).
// It gets quieter the further the object is from the witch and is silent past
// hearRange. Made by Sound.Loop(); destroy it (or its parent) to stop the loop.
// 21 Dec (Tala: Morgana stops humming while you talk to her): Gain (0-1) fades the loop out or back in smoothly.
// 23 Dec (Kerem, sound course): a real 3D source now. Unity makes it quieter with distance (same curve as before) and pans it
//   left / right; it also goes through the mixer.

using HollowTower.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace HollowTower.Audio
{
    public class LoopEmitter : MonoBehaviour
    {
        private AudioSource source;
        private float baseVolume;
        private float fadeIn;
        /// <summary>21 Dec: 1 = heard, 0 = silent. Changes fade over about half a second.</summary>
        public float Gain { get; set; } = 1f;
        private float gainNow;

        internal void Begin(AudioClip clip, float volume, float range, AudioMixerGroup group)
        {
            baseVolume = volume;
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.maxDistance = Mathf.Max(1f, range);
            // full volume in the first 30 % of the range, then down to silence at the end of it
            var curve = new AnimationCurve();
            curve.AddKey(new Keyframe(0f, 1f, 0f, 0f));
            for (int i = 0; i <= 7; i++) { float t = 1f - i / 7f; curve.AddKey(new Keyframe(0.3f + 0.1f * i, t * t, i == 0 ? 0f : -2f * t / 0.7f, -2f * t / 0.7f)); }
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
            SoundManager.Soften(source);
            transform.position = SoundManager.OnEarHeight(transform.position);
            source.volume = 0f;
            source.time = Random.Range(0f, clip.length * 0.9f); // several torches don't crackle in sync
            source.Play();
        }

        private void Update()
        {
            if (source == null) return;
            fadeIn = Mathf.MoveTowards(fadeIn, 1f, Time.unscaledDeltaTime * 4f);
            gainNow = Mathf.MoveTowards(gainNow, Gain, Time.unscaledDeltaTime * 2f);

            if (transform.parent != null) transform.position = SoundManager.OnEarHeight(transform.parent.position);
            source.volume = baseVolume * SoundManager.WorldLevel * fadeIn * gainNow * GameSettings.SfxVolume;
        }
    }
}
