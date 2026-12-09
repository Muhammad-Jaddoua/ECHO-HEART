using System.Collections.Generic;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Crossfades the looping sounds of the moods. A clip shared by two moods keeps playing between them.</summary>
    public sealed class AtmosphereAmbience : MonoBehaviour
    {
        private readonly Dictionary<AudioClip, AudioSource> _sources = new Dictionary<AudioClip, AudioSource>();
        private readonly Dictionary<AudioClip, float> _targets = new Dictionary<AudioClip, float>();

        /// <summary>Lets a soundtrack turn the loops down, for example during a boss fight.</summary>
        public float Duck { get; set; } = 1f;

        public void Set(IReadOnlyDictionary<AtmosphereMood, float> weights, float volume)
        {
            _targets.Clear();
            foreach (KeyValuePair<AtmosphereMood, float> pair in weights)
            {
                Add(pair.Key.Ambience, pair.Key.AmbienceVolume * pair.Value);
                Add(pair.Key.Detail, pair.Key.DetailVolume * pair.Value);
            }
            foreach (AudioClip clip in _targets.Keys)
                if (!_sources.ContainsKey(clip)) _sources[clip] = Create(clip);

            foreach (KeyValuePair<AudioClip, AudioSource> pair in _sources)
            {
                _targets.TryGetValue(pair.Key, out float target);
                AudioSource source = pair.Value;
                source.volume = Mathf.MoveTowards(source.volume, target * volume * Duck, Time.unscaledDeltaTime * 0.4f);
                if (source.volume > 0.001f && !source.isPlaying) source.Play();
                else if (source.volume <= 0.001f && target <= 0f && source.isPlaying) source.Stop();
            }
        }

        private void Add(AudioClip clip, float volume)
        {
            if (clip == null || volume <= 0.001f) return;
            _targets.TryGetValue(clip, out float had);
            _targets[clip] = had + volume;
        }

        private AudioSource Create(AudioClip clip)
        {
            var go = new GameObject("Area loop " + clip.name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 96;
            return source;
        }
    }
}
