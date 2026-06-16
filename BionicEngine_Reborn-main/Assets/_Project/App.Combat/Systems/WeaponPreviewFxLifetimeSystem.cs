using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace App.Combat
{
    // 让预演特效自动到期销毁，避免场景里残留垃圾实体
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateAfter(typeof(WeaponPreviewFxFollowSystem))]
    [BurstCompile]
    public partial struct WeaponPreviewFxLifetimeSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (fxState, entity) in SystemAPI.Query<RefRW<WeaponPreviewFxState>>().WithEntityAccess())
            {
                fxState.ValueRW.Elapsed += dt;
                if (fxState.ValueRO.Elapsed >= fxState.ValueRO.Lifetime)
                {
                    ecb.DestroyEntity(entity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
