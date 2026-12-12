using Shuihu.Core.Modes;
using UnityEngine;

namespace Shuihu.Game.Feel
{
    /// <summary>
    /// Background music (Resources/Music, original tracks rendered by tools/MusicSynth). Plays the
    /// <see cref="MusicCue"/> it is given, crossfading from the previous one; asking for the cue that
    /// is already playing changes nothing, so callers can ask every frame. Clips are loaded on demand
    /// and unloaded once faded out. The on/off choice is saved.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private const string PrefKey = "shuihu.music";
        private const string Folder = "Music/";
        /// <summary>Under the fight sounds: hits and the announcer stay on top.</summary>
        private const float Volume = 0.5f;
        private const float FadeSeconds = 0.8f;

        private AudioSource _current;
        private AudioSource _previous;
        private float _fade = 1f;
        private float _previousStart;

        /// <summary>The cue last asked for (what is playing, or fading in).</summary>
        public MusicCue Cue { get; private set; } = MusicCue.Silence;

        /// <summary>Music on or off (saved between sessions).</summary>
        public bool On
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static MusicPlayer Create(Transform parent)
        {
            var go = new GameObject("Music");
            go.transform.SetParent(parent, false);
            var player = go.AddComponent<MusicPlayer>();
            player._current = player.NewSource();
            player._previous = player.NewSource();
            return player;
        }

        private AudioSource NewSource()
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.volume = 0f;
            return src;
        }

        public void Play(MusicCue cue)
        {
            if (cue == null || cue.Equals(Cue)) return;
            Cue = cue;
            (_current, _previous) = (_previous, _current);
            _previousStart = _previous.isPlaying ? _previous.volume : 0f;
            _fade = 0f;
            _current.Stop();
            // A cue changed again mid-crossfade: the track that was still fading out is dropped.
            var dropped = _current.clip;
            _current.clip = cue.Track == null ? null : Load(cue.Track);
            if (dropped != null && dropped != _current.clip && dropped != _previous.clip) Resources.UnloadAsset(dropped);
            if (_current.clip == null) return;
            _current.loop = cue.Loop;
            _current.volume = 0f;
            _current.Play();
        }

        private static AudioClip Load(string track)
        {
            var clip = Resources.Load<AudioClip>(Folder + track);
            if (clip == null) Debug.LogWarning($"[Shuihu] Missing music Resources/{Folder}{track}");
            return clip;
        }

        private void Update()
        {
            _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime / FadeSeconds);
            float level = On ? Volume : 0f;
            _current.volume = level * _fade;
            _previous.volume = Mathf.Min(level, _previousStart) * (1f - _fade);
            if (_fade >= 1f && _previous.clip != null)
            {
                var old = _previous.clip;
                _previous.Stop();
                _previous.clip = null;
                if (old != _current.clip) Resources.UnloadAsset(old);
            }
        }
    }
}
