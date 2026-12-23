// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Put this next to an AudioSource to make it follow the Music or Effects
// volume from the settings. (Master volume is applied globally.)

using UnityEngine;

namespace HollowTower.Core
{
    public enum AudioChannelType { Music, Effects }

    [RequireComponent(typeof(AudioSource))]
    public class AudioChannel : MonoBehaviour
    {
        [SerializeField] private AudioChannelType channel = AudioChannelType.Effects;
        [Tooltip("This source's own volume before the settings are applied.")]
        [Range(0f, 1f)] [SerializeField] private float baseVolume = 1f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = HollowTower.Audio.SoundManager.Group(channel == AudioChannelType.Music ? "Music" : "SFX"); // 23 Dec
        }

        private void Update()
        {
            float v = channel == AudioChannelType.Music ? GameSettings.MusicVolume : GameSettings.SfxVolume;
            source.volume = baseVolume * v;
        }
    }
}
