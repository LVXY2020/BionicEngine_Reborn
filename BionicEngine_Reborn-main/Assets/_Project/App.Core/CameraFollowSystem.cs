using UnityEngine;

namespace App.Core
{
    /// <summary>
    /// 普通 Scene 中的 45 度俯视跟随相机。
    /// 通过静态桥接读取 SubScene 里的 ECS 玩家位置，避免 Core 侧直接引用 Entities。
    /// </summary>
    public class CameraFollowSystem : MonoBehaviour
    {
        [Header("跟随目标")]
        public Transform Target;

        [Header("相机偏移")]
        public Vector3 Offset = new Vector3(0f, 12f, -12f);

        [Header("平滑")]
        public float FollowSmoothTime = 0.12f;

        [Header("固定视角")]
        public bool UseFixedRotation = true;
        public Vector3 FixedEulerAngles = new Vector3(45f, 0f, 0f);

        private Vector3 _velocity;
        private Quaternion _fixedRotation;

        private void Awake()
        {
            _fixedRotation = UseFixedRotation
                ? Quaternion.Euler(FixedEulerAngles)
                : transform.rotation;
        }

        private void OnValidate()
        {
            if (UseFixedRotation)
            {
                _fixedRotation = Quaternion.Euler(FixedEulerAngles);
            }
        }

        private void LateUpdate()
        {
            if (!TryGetTargetPosition(out Vector3 targetPosition))
            {
                return;
            }

            Vector3 desiredPosition = targetPosition + Offset;
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _velocity,
                FollowSmoothTime);

            if (UseFixedRotation)
            {
                transform.rotation = _fixedRotation;
            }
        }

        private bool TryGetTargetPosition(out Vector3 targetPosition)
        {
            if (Target != null)
            {
                targetPosition = Target.position;
                return true;
            }

            if (CameraFollowTargetBridge.HasTarget)
            {
                targetPosition = CameraFollowTargetBridge.TargetPosition;
                return true;
            }

            targetPosition = default;
            return false;
        }
    }

    /// <summary>
    /// Core 侧的轻量桥接缓存，不直接依赖 Entities。
    /// </summary>
    public static class CameraFollowTargetBridge
    {
        public static bool HasTarget;
        public static Vector3 TargetPosition;
    }
}
