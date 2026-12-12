using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// The fight stages, built the first time each is shown and kept (switching back is instant).
    /// Showing one hides the others and applies its lighting. A stage whose art is missing falls back
    /// to the grey-box <see cref="StageView"/>.
    /// </summary>
    public sealed class StageSet
    {
        private readonly Transform _parent;
        private readonly MatchConfig _config;
        private readonly Light _sun;
        private readonly Dictionary<string, (Transform Root, Action<Light> Light)> _built = new Dictionary<string, (Transform, Action<Light>)>();

        public StageSet(Transform parent, MatchConfig config, Light sun)
        {
            _parent = parent;
            _config = config;
            _sun = sun;
        }

        /// <summary>The stage on screen (null before the first <see cref="Show"/>).</summary>
        public string Current { get; private set; }

        public void Show(string stageId)
        {
            string id = StageIds.All[StageIds.IndexOf(stageId)];
            if (id == Current) return;
            if (!_built.TryGetValue(id, out var stage))
            {
                stage = Build(id);
                _built[id] = stage;
            }
            foreach (var other in _built.Values) other.Root.gameObject.SetActive(other.Root == stage.Root);
            stage.Light(_sun);
            Current = id;
        }

        private (Transform, Action<Light>) Build(string id)
        {
            var root = id == StageIds.Jingyang ? JingyangStage.TryBuild(_parent, _config) : LiangshanStage.TryBuild(_parent, _config);
            if (root != null) return (root, id == StageIds.Jingyang ? JingyangStage.ApplyLighting : (Action<Light>)LiangshanStage.ApplyLighting);
            return (StageView.Build(_parent, _config), GreyBoxLight);
        }

        private static void GreyBoxLight(Light sun)
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.intensity = 1.15f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.52f);
        }
    }
}
