using System.Collections.Generic;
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

        private static readonly Dictionary<PrimitiveType, Mesh> Meshes = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>
        /// A primitive's mesh and renderer, without the collider <c>GameObject.CreatePrimitive</c> adds.
        /// The game never uses physics and player builds strip the physics module, so adding a collider
        /// there fails and logs an error (which opens the Development Console on phones). The renderer
        /// has no material yet: callers assign one.
        /// </summary>
        public static GameObject Primitive(PrimitiveType type, string name)
        {
            if (!Meshes.TryGetValue(type, out var mesh))
            {
                mesh = Resources.GetBuiltinResource<Mesh>(type + ".fbx");
                Meshes[type] = mesh;
            }
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return go;
        }

        /// <summary>Primitive with its own lit material.</summary>
        public static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color)
        {
            var go = Primitive(type, name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MaterialFactory.Lit(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        /// <summary>Unlit, shadowless primitive (effects, smears). Alpha in the color is respected.</summary>
        public static GameObject Unlit(PrimitiveType type, Transform parent, string name, Color color)
        {
            var go = Primitive(type, name);
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MaterialFactory.Unlit(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>
    /// Materials for code-built scenery. Lit ones use URP Lit (in the build because the models'
    /// materials use it; the pipeline's default material is an editor-only property); unlit ones use
    /// Sprites/Default, which is always included in builds.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _unlit;
        private static Shader _lit;

        public static Material Lit(Color color)
        {
            if (_lit == null)
            {
                _lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (_lit == null) Debug.LogError("[Shuihu] No lit shader found (URP Lit or Standard).");
            }
            return new Material(_lit) { color = color };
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
