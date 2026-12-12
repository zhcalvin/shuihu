using UnityEngine;
using UnityEngine.Rendering;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Building blocks the painted stages share: a far backdrop painting, a textured ground slab,
    /// Tripo props standing on the ground, and the sun / ambient light setup.
    /// </summary>
    public static class StageKit
    {
        /// <summary>Backdrop paintings are 3584 × 1536.</summary>
        public const float BackdropAspect = 3584f / 1536f;
        public const float BackdropZ = 42f;
        public const float BackdropWidth = 58f;

        public static Transform Root(Transform parent, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        public static GameObject Backdrop(Transform root, Texture2D texture, float centerY)
        {
            var quad = ViewUtil.Unlit(PrimitiveType.Quad, root, "Backdrop", Color.white);
            quad.transform.localPosition = new Vector3(0f, centerY, BackdropZ);
            quad.transform.localScale = new Vector3(BackdropWidth, BackdropWidth / BackdropAspect, 1f);
            quad.GetComponent<Renderer>().sharedMaterial.mainTexture = texture;
            return quad;
        }

        /// <summary>A lit slab whose top is at y = 0, tiled with a seamless texture every <paramref name="tileMeters"/>.</summary>
        public static GameObject Ground(Transform root, string name, Texture2D texture, float width, float frontZ, float backZ,
            float tileMeters, Color tint, float smoothness)
        {
            float depth = backZ - frontZ;
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = name;
            Object.Destroy(slab.GetComponent<Collider>());
            slab.transform.SetParent(root, false);
            slab.transform.localPosition = new Vector3(0f, -0.15f, (frontZ + backZ) * 0.5f);
            slab.transform.localScale = new Vector3(width, 0.3f, depth);

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", texture);
            mat.SetTextureScale("_BaseMap", new Vector2(width / tileMeters, depth / tileMeters));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            var r = slab.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return slab;
        }

        /// <summary>Places a Tripo prop (normalized to ~1 unit) standing on the ground at the given height.</summary>
        public static GameObject Prop(Transform root, string resource, Vector3 position, float height, float yaw)
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, root, false);
            go.name = resource.Substring(resource.LastIndexOf('/') + 1);
            // Keep the importer's Z-up → Y-up correction; add our yaw on top.
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
            float k = height / Mathf.Max(Bounds(go).size.y, 0.01f);
            go.transform.localScale *= k;
            go.transform.localPosition = position;
            go.transform.localPosition += new Vector3(0f, position.y - Bounds(go).min.y, 0f);
            return go;
        }

        /// <summary>
        /// Recolours a prop without touching its shared material (e.g. a warm tint pulls a too-blue
        /// generated rock toward grey) and sets how glossy it is.
        /// </summary>
        public static void Tint(GameObject prop, Color tint, float smoothness)
        {
            if (prop == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in prop.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", tint);
                block.SetFloat("_Smoothness", smoothness);
                r.SetPropertyBlock(block);
            }
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Key light plus a three-colour ambient (sky / horizon / ground).</summary>
        public static void Light(Light sun, Vector3 euler, Color color, float intensity, Color sky, Color equator, Color ground)
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(euler);
                sun.color = color;
                sun.intensity = intensity;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
        }
    }
}
