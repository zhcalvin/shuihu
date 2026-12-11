using Shuihu.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shuihu.Game.View
{
    /// <summary>
    /// 水泊梁山 stage: a wooden lakeside dock in front of a painted panorama of the marsh and the
    /// fortress (替天行道 banner), with a war drum and a weapon rack as 3D set dressing.
    /// Assets live in Resources/Stage and Resources/Props; returns null if they are missing.
    /// </summary>
    public static class LiangshanStage
    {
        private const float BackdropZ = 42f;
        private const float BackdropWidth = 58f;
        private const float BackdropAspect = 3584f / 1536f;
        private const float BackdropCenterY = -0.6f;
        private const float DockFrontZ = -4f;
        private const float DockBackZ = 3.6f;
        private const float WaterZ = 10f;
        private const float WaterBottomY = -1.2f;
        private const float WaterTopY = 0.55f;
        // The patch of the painting that is open water under the sun (no rocks, reeds or banner).
        private const float WaterUvLeft = 0.16f;
        private const float WaterUvRight = 0.52f;
        private const float WaterUvBottom = 0.13f;
        private const float WaterUvTop = 0.28f;
        private const float PlankTileMeters = 3f;

        public static Transform TryBuild(Transform parent, MatchConfig config, Light sun)
        {
            var backdrop = Resources.Load<Texture2D>("Stage/backdrop");
            var planks = Resources.Load<Texture2D>("Stage/ground");
            if (backdrop == null || planks == null) return null;

            var root = new GameObject("Stage (水泊梁山)").transform;
            root.SetParent(parent, false);
            float half = ViewUtil.Meters(config.StageHalfWidth);

            BuildBackdrop(root, backdrop);
            BuildDock(root, planks, half);
            BuildWater(root, backdrop);
            Prop(root, "Props/wardrum", new Vector3(-half + 0.6f, 0f, 2.6f), 1.5f, 25f);
            Prop(root, "Props/weaponrack", new Vector3(half - 0.9f, 0f, 2.8f), 2.3f, 75f); // model front faces +X
            Prop(root, "Props/weaponrack", new Vector3(-half - 3.5f, 0f, 3.5f), 2.3f, 100f);
            Prop(root, "Props/wardrum", new Vector3(half + 3.2f, 0f, 3.2f), 1.5f, -30f);
            Light(sun);
            return root;
        }

        private static void BuildBackdrop(Transform root, Texture2D texture)
        {
            var quad = ViewUtil.Unlit(PrimitiveType.Quad, root, "Backdrop", Color.white);
            quad.transform.localPosition = new Vector3(0f, BackdropCenterY, BackdropZ);
            quad.transform.localScale = new Vector3(BackdropWidth, BackdropWidth / BackdropAspect, 1f);
            quad.GetComponent<Renderer>().sharedMaterial.mainTexture = texture;
        }

        private static void BuildDock(Transform root, Texture2D planks, float half)
        {
            float width = half * 2f + 40f;
            float depth = DockBackZ - DockFrontZ;
            var dock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dock.name = "Dock";
            Object.Destroy(dock.GetComponent<Collider>());
            dock.transform.SetParent(root, false);
            dock.transform.localPosition = new Vector3(0f, -0.15f, (DockFrontZ + DockBackZ) * 0.5f);
            dock.transform.localScale = new Vector3(width, 0.3f, depth);

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", planks);
            mat.SetTextureScale("_BaseMap", new Vector2(width / PlankTileMeters, depth / PlankTileMeters));
            mat.SetColor("_BaseColor", new Color(0.85f, 0.78f, 0.72f));
            mat.SetFloat("_Smoothness", 0.35f);
            var r = dock.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Near lake: a strip of the painting's own water (sun glitter, reflections) stretched
        /// sideways on a vertical card just behind the dock, filling the gap up to the far shore.
        /// </summary>
        private static void BuildWater(Transform root, Texture2D painting)
        {
            var card = ViewUtil.Unlit(PrimitiveType.Quad, root, "Lake", Color.white);
            card.transform.localPosition = new Vector3(0f, (WaterBottomY + WaterTopY) * 0.5f, WaterZ);
            card.transform.localScale = new Vector3(BackdropWidth, WaterTopY - WaterBottomY, 1f);
            var mat = card.GetComponent<Renderer>().sharedMaterial;
            mat.mainTexture = painting;
            mat.mainTextureOffset = new Vector2(WaterUvLeft, WaterUvBottom);
            mat.mainTextureScale = new Vector2(WaterUvRight - WaterUvLeft, WaterUvTop - WaterUvBottom);
        }

        /// <summary>Places a Tripo prop (normalized to ~1 unit) standing on the dock at the given height.</summary>
        private static void Prop(Transform root, string resource, Vector3 position, float height, float yaw)
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null) return;
            var go = Object.Instantiate(prefab, root, false);
            go.name = resource.Substring(resource.LastIndexOf('/') + 1);
            // Keep the importer's Z-up → Y-up correction; add our yaw on top.
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
            float k = height / Mathf.Max(Bounds(go).size.y, 0.01f);
            go.transform.localScale *= k;
            go.transform.localPosition = position;
            go.transform.localPosition += new Vector3(0f, position.y - Bounds(go).min.y, 0f);
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Warm, low sunset key light from the painted sun (left), purple ambient from the sky.</summary>
        private static void Light(Light sun)
        {
            if (sun == null) return;
            sun.transform.rotation = Quaternion.Euler(28f, 62f, 0f);
            sun.color = new Color(1f, 0.80f, 0.62f);
            sun.intensity = 1.35f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.52f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.20f, 0.18f);
        }
    }
}
