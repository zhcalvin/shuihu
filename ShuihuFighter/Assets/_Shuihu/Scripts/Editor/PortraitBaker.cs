using System.IO;
using System.Threading.Tasks;
using Shuihu.Core;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;
using Shuihu.Game.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Bakes the select-screen art from the real in-game fighters (rigged model, mocap stance, weapons):
    /// a bust for the portrait grid and a full-body figure for the big display, both on a transparent
    /// background, into Resources/Portraits. Runs in Play mode (the views need the player loop):
    /// Shuihu → 生成选人头像. Re-run after adding or changing a character.
    /// </summary>
    public static class PortraitBaker
    {
        public const string Folder = "Assets/_Shuihu/Resources/Portraits";
        /// <summary>Unused layer the studio renders alone (the stage never shows up behind).</summary>
        private const int StudioLayer = 31;
        /// <summary>Far from the stage, so the game camera never sees the studio.</summary>
        private static readonly int StudioX = Units.Cm(100000);
        private const float Fov = 20f;
        private const int WarmUpFrames = 40;
        /// <summary>Idle frame the stance is frozen on (a confident moment of the bounce).</summary>
        private const int PoseFrame = 18;
        /// <summary>Extra turn toward the camera: the game shows fighters side-on, portraits three-quarters.</summary>
        private const float PortraitTurn = -32f;
        /// <summary>Bust: from a little above the head top down to mid-chest, sized to the character's height.</summary>
        private const float BustHeadroom = 0.12f;
        private const float BustWindowPerHeight = 0.52f;

        private sealed class Shot
        {
            public readonly string Suffix;
            /// <summary>World X the camera centres on; NaN = the fighter's position.</summary>
            public readonly float CenterX;
            public readonly int Width;
            public readonly int Height;
            /// <summary>Height (m) the camera centres on, and the height of the slice it frames.</summary>
            public readonly float CenterY;
            public readonly float WindowHeight;

            public Shot(string suffix, int width, int height, float centerY, float windowHeight, float centerX = float.NaN)
            {
                Suffix = suffix;
                CenterX = centerX;
                Width = width;
                Height = height;
                CenterY = centerY;
                WindowHeight = windowHeight;
            }
        }

        /// <summary>Full length on one scale for everyone (鲁智深 stands taller than 扈三娘).</summary>
        private static readonly Shot Full = new Shot("full", 640, 1024, 1.22f, 2.6f);

        [MenuItem("Shuihu/生成选人头像 (Bake Select Portraits)")]
        public static async void BakeFromMenu()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogError("[Shuihu] Enter Play mode first: the fighters need the player loop to take their stance.");
                return;
            }
            Debug.Log("[Shuihu] " + await BakeAll());
        }

        public static async Task<string> BakeAll()
        {
            if (!EditorApplication.isPlaying) return "Enter Play mode first";
            Directory.CreateDirectory(Folder);
            int count = 0;
            foreach (var def in CharacterRegistry.All)
            {
                await Bake(def.Id);
                count++;
            }
            return $"Baked {count} characters into {Folder}; refresh the AssetDatabase after leaving Play mode.";
        }

        private static async Task Bake(string characterId)
        {
            var root = new GameObject("Portrait studio (" + characterId + ")");
            var rim = MakeLight(root.transform, "Portrait rim light", new Color(0.75f, 0.82f, 1f), 0.9f, new Vector3(20f, 150f, 0f));
            var key = MakeLight(root.transform, "Portrait key light", new Color(1f, 0.93f, 0.84f), 0.75f, new Vector3(28f, 32f, 0f));
            var camera = MakeCamera(root.transform);
            try
            {
                var view = FighterViews.Create(root.transform, characterId, 0);
                for (int frame = 1; frame <= WarmUpFrames; frame++)
                {
                    view.Render(Idle(characterId, frame), false);
                    SetLayer(root.transform);
                    await NextFrame();
                }
                view.Render(Idle(characterId, PoseFrame), false);
                var body = ((Component)view).transform;
                body.rotation = Quaternion.Euler(0f, PortraitTurn, 0f);
                SetLayer(root.transform);
                var head = HeadTop(body);
                float window = head.y * BustWindowPerHeight;
                Save(camera, new Shot("face", 368, 448, head.y + BustHeadroom - window * 0.5f, window, head.x), characterId);
                Save(camera, Full, characterId);
            }
            finally
            {
                Object.Destroy(rim.gameObject);
                Object.Destroy(key.gameObject);
                Object.Destroy(root);
            }
        }

        private static FighterState Idle(string characterId, int frame) => new FighterState
        {
            CharacterId = characterId,
            X = StudioX,
            Facing = 1,
            Action = FighterAction.Idle,
            ActionFrame = frame,
            Health = CharacterRegistry.Get(characterId).MaxHealth,
        };

        private static void Save(Camera camera, Shot shot, string characterId)
        {
            var rt = RenderTexture.GetTemporary(shot.Width, shot.Height, 24, RenderTextureFormat.ARGB32);
            float distance = shot.WindowHeight * 0.5f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float x = float.IsNaN(shot.CenterX) ? ViewUtil.Meters(StudioX) : shot.CenterX;
            camera.transform.SetPositionAndRotation(new Vector3(x, shot.CenterY, -distance), Quaternion.identity);
            camera.aspect = shot.Width / (float)shot.Height;
            camera.targetTexture = rt;
            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var image = new Texture2D(shot.Width, shot.Height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, shot.Width, shot.Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);

            File.WriteAllBytes($"{Folder}/{characterId}_{shot.Suffix}.png", image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static Camera MakeCamera(Transform parent)
        {
            var camera = new GameObject("Portrait camera").AddComponent<Camera>();
            camera.transform.SetParent(parent, false);
            camera.enabled = false; // rendered on demand only
            camera.fieldOfView = Fov;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30f;
            camera.cullingMask = 1 << StudioLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.allowHDR = false;
            camera.allowMSAA = true;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            return camera;
        }

        /// <summary>
        /// Studio lights on the portrait layer only: a cool rim from behind so the silhouette reads on
        /// the dark select screen, and a warm key from the front so faces are not lost in shadow.
        /// </summary>
        private static Light MakeLight(Transform parent, string name, Color color, float intensity, Vector3 euler)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << StudioLayer;
            light.transform.rotation = Quaternion.Euler(euler);
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>World position of the top of the head (the rig's HeadTop end bone), or a 1.0-scale guess.</summary>
        private static Vector3 HeadTop(Transform body)
        {
            foreach (var t in body.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("HeadTop_End")) return t.position;
            }
            return body.position + new Vector3(0f, 1.95f, 0f);
        }

        private static void SetLayer(Transform t)
        {
            t.gameObject.layer = StudioLayer;
            foreach (Transform child in t) SetLayer(child);
        }

        private static async Task NextFrame()
        {
            int target = Time.frameCount + 1;
            while (Time.frameCount <= target) await Task.Delay(5);
        }
    }
}
