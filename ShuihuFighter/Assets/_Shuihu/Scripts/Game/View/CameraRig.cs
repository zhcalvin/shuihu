using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// 2.5D side camera: low-FOV perspective that frames both fighters, clamps at the stage walls,
    /// and adds screen shake, zoom punches and a super-move close-up.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        private const float Fov = 24f;
        private const float MinFrameWidth = 7.0f;   // meters visible at the fighters' depth
        private const float FramePadding = 3.8f;
        private const float Height = 1.45f;
        private const float LookHeight = 1.12f;
        private const float FollowSharpness = 10f;

        private Camera _camera;
        private Vector3 _position;
        private float _shake;
        private float _punch;
        private float _stageHalf;

        public Camera Camera => _camera;

        public static CameraRig Create(Transform parent, MatchConfig config)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            rig._camera = go.AddComponent<Camera>();
            rig._camera.fieldOfView = Fov;
            rig._camera.nearClipPlane = 0.3f;
            rig._camera.farClipPlane = 120f;
            rig._camera.clearFlags = CameraClearFlags.SolidColor;
            rig._camera.backgroundColor = new Color(0.93f, 0.91f, 0.85f);
            go.AddComponent<AudioListener>();
            rig._stageHalf = ViewUtil.Meters(config.StageHalfWidth);
            rig._position = new Vector3(0f, Height, -DistanceFor(MinFrameWidth, rig._camera.aspect));
            return rig;
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        public void Punch(float amount) => _punch = Mathf.Max(_punch, amount);

        public void Tick(MatchState s, float dt)
        {
            float x1 = ViewUtil.Meters(s.P1.X);
            float x2 = ViewUtil.Meters(s.P2.X);
            float width = Mathf.Max(MinFrameWidth, Mathf.Abs(x1 - x2) + FramePadding);
            float targetX = (x1 + x2) * 0.5f;
            float distance = DistanceFor(width, _camera.aspect);
            float targetY = Height;

            if (s.SuperFreeze > 0 && s.SuperFreezeOwner >= 0)
            {
                // Super close-up on the attacker during the freeze.
                targetX = ViewUtil.Meters(s.Fighter(s.SuperFreezeOwner).X);
                distance *= 0.6f;
                targetY = Height - 0.15f;
            }

            float halfVisible = distance * Mathf.Tan(HorizontalFov(_camera.aspect) * 0.5f * Mathf.Deg2Rad);
            float limit = Mathf.Max(0f, _stageHalf + 0.6f - halfVisible);
            targetX = Mathf.Clamp(targetX, -limit, limit);

            var target = new Vector3(targetX, targetY, -distance * (1f - _punch));
            float k = 1f - Mathf.Exp(-FollowSharpness * dt);
            _position = Vector3.Lerp(_position, target, k);

            var offset = Random.insideUnitCircle * _shake;
            transform.position = _position + new Vector3(offset.x, offset.y, 0f);
            transform.LookAt(new Vector3(_position.x + offset.x * 0.5f, LookHeight, 0f));

            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.9f);
            _punch = Mathf.MoveTowards(_punch, 0f, dt * 0.5f);
        }

        private static float HorizontalFov(float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * aspect) * Mathf.Rad2Deg;

        private static float DistanceFor(float width, float aspect) =>
            width * 0.5f / Mathf.Tan(HorizontalFov(aspect) * 0.5f * Mathf.Deg2Rad);
    }
}
