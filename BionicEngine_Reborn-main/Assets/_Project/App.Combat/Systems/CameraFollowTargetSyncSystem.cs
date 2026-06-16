using App.Core;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    public partial struct CameraFollowTargetSyncSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out var playerEntity))
            {
                CameraFollowTargetBridge.HasTarget = false;
                return;
            }

            if (!SystemAPI.HasComponent<LocalTransform>(playerEntity))
            {
                CameraFollowTargetBridge.HasTarget = false;
                return;
            }

            var transform = SystemAPI.GetComponent<LocalTransform>(playerEntity);
            CameraFollowTargetBridge.TargetPosition = transform.Position;
            CameraFollowTargetBridge.HasTarget = true;
        }
    }
}
