using System.Collections.Generic;
using Shuihu.Anim;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Plays Humanoid mocap clips on a rigged model at times chosen by <see cref="MocapTiming"/>
    /// (never by Unity's clock), so hitstop, rollback and replays freeze/rewind the animation exactly.
    /// Switching clips crossfades over a few rendered frames.
    /// </summary>
    public sealed class MocapPlayer
    {
        private const float CrossfadeSeconds = 0.08f;

        private readonly PlayableGraph _graph;
        private readonly AnimationMixerPlayable _mixer;
        private readonly Dictionary<string, AnimationClip> _clips;
        private AnimationClipPlayable _current;
        private AnimationClipPlayable _previous;
        private string _currentName;
        private float _previousTime;
        private float _blendStart = -1f;

        private MocapPlayer(Animator animator, Dictionary<string, AnimationClip> clips)
        {
            _clips = clips;
            _graph = PlayableGraph.Create("Mocap " + animator.name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            var output = AnimationPlayableOutput.Create(_graph, "Pose", animator);
            output.SetSourcePlayable(_mixer);
            animator.applyRootMotion = false;
        }

        /// <summary>Null if the model has no humanoid avatar or none of the clips load.</summary>
        public static MocapPlayer TryCreate(Animator animator, IEnumerable<string> clipNames)
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) return null;
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var name in clipNames)
            {
                if (clips.ContainsKey(name)) continue;
                var clip = Resources.Load<AnimationClip>("Animations/" + name);
                if (clip != null) clips.Add(name, clip);
            }
            return clips.Count == 0 ? null : new MocapPlayer(animator, clips);
        }

        public bool Has(string clip) => clip != null && _clips.ContainsKey(clip);

        public float LengthOf(string clip) => _clips.TryGetValue(clip, out var c) ? c.length : 0f;

        public void Play(MocapSample sample)
        {
            if (!_clips.TryGetValue(sample.Clip, out var clip)) return;
            if (sample.Clip != _currentName) Switch(clip, sample.Clip);

            _current.SetTime(sample.Time);
            float w = 1f;
            if (_previous.IsValid() && _blendStart >= 0f)
            {
                w = Mathf.Clamp01((Time.unscaledTime - _blendStart) / CrossfadeSeconds);
                _previous.SetTime(_previousTime);
                if (w >= 1f) DropPrevious();
            }
            _mixer.SetInputWeight(0, w);
            _mixer.SetInputWeight(1, 1f - w);
            _graph.Evaluate(0f);
        }

        /// <summary>Evaluates a clip at a time without blending (used to measure clips at load).</summary>
        public void Pose(string clip, float time)
        {
            Play(new MocapSample(clip, time));
            DropPrevious();
            _mixer.SetInputWeight(0, 1f);
            _graph.Evaluate(0f);
        }

        private void Switch(AnimationClip clip, string name)
        {
            DropPrevious();
            if (_current.IsValid())
            {
                _previousTime = (float)_current.GetTime();
                _graph.Disconnect(_mixer, 0);
                _previous = _current;
                _graph.Connect(_previous, 0, _mixer, 1);
                _blendStart = Time.unscaledTime;
            }
            _current = AnimationClipPlayable.Create(_graph, clip);
            _current.SetApplyFootIK(true);
            _graph.Connect(_current, 0, _mixer, 0);
            _currentName = name;
        }

        private void DropPrevious()
        {
            if (!_previous.IsValid()) return;
            _graph.Disconnect(_mixer, 1);
            _previous.Destroy();
            _blendStart = -1f;
        }

        public void Destroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
