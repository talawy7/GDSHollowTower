// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// A looping sound attached to an object (torch, flying fireball, ghost...).
// It gets quieter the further the object is from the witch and is silent past
// hearRange. Made by Sound.Loop(); destroy it (or its parent) to stop the loop.

using HollowTower.Core;
using UnityEngine;

namespace HollowTower.Audio
{
    public class LoopEmitter : MonoBehaviour
    {
        private AudioSource source;
        private float baseVolume, hearRange;
        private float fadeIn;

        internal void Begin(AudioClip clip, float volume, float range)
        {
            baseVolume = volume;
            hearRange = Mathf.Max(1f, range);
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.time = Random.Range(0f, clip.length * 0.9f); // several torches don't crackle in sync
            source.Play();
        }

        private void Update()
        {
            if (source == null) return;
            fadeIn = Mathf.MoveTowards(fadeIn, 1f, Time.unscaledDeltaTime * 4f);

            Vector3 ear = GameAudio.ListenerPosition;
            float d = Vector3.Distance(new Vector3(ear.x, 0f, ear.z), new Vector3(transform.position.x, 0f, transform.position.z));
            float near = hearRange * 0.3f;
            float t = d <= near ? 1f : 1f - Mathf.Clamp01((d - near) / (hearRange - near));
            source.volume = baseVolume * t * t * fadeIn * GameSettings.SfxVolume;
        }
    }
}
