using Shuihu.Core;
using UnityEngine;

namespace Shuihu.Game.View
{
    public static class ViewUtil
    {
        public static float Meters(int units) => units / (float)Units.PerMeter;

        public static Vector3 World(int x, int y, float z = 0f) => new Vector3(Meters(x), Meters(y), z);

        public static Vector3 BoxCenter(Box b, float z = 0f) =>
            new Vector3(Meters(b.CenterX), Meters(b.CenterY), z);

        public static Vector3 BoxSize(Box b, float depth) =>
            new Vector3(Meters(b.Right - b.Left), Meters(b.Top - b.Bottom), depth);

        /// <summary>Primitive without a collider (we never use Unity physics), with its own lit material.</summary>
        public static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MaterialFactory.Lit(r.sharedMaterial, color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        /// <summary>Unlit, shadowless primitive (effects, smears). Alpha in the color is respected.</summary>
        public static GameObject Unlit(PrimitiveType type, Transform parent, string name, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MaterialFactory.Unlit(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>
    /// Materials that work in both the Built-in pipeline and URP. Lit materials clone the
    /// pipeline's default material; unlit ones use Sprites/Default, which is always included in builds.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _unlit;

        public static Material Lit(Material pipelineDefault, Color color)
        {
            var m = new Material(pipelineDefault) { color = color };
            return m;
        }

        public static Material Unlit(Color color)
        {
            if (_unlit == null)
            {
                _unlit = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
                if (_unlit == null) Debug.LogError("[Shuihu] No unlit shader found (Sprites/Default or UI/Default).");
            }
            return new Material(_unlit) { color = color };
        }
    }
}
