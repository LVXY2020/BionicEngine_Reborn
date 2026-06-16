using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 负责让预演特效跟随武器/目标并在到期后自动销毁
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateAfter(typeof(WeaponPreviewFxSpawnSystem))]
    public partial struct WeaponPreviewFxSystem : ISystem
    {
        private ComponentLookup<LocalTransform> _transformLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _transformLookup = state.GetComponentLookup<LocalTransform>(true);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _transformLookup.Update(ref state);

            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (fx, transform, entity) in SystemAPI.Query<RefRW<WeaponPreviewFxState>, RefRW<LocalTransform>>().WithEntityAccess())
            {
                fx.ValueRW.Elapsed += dt;

                if (fx.ValueRW.Elapsed >= fx.ValueRO.Lifetime)
                {
                    ecb.DestroyEntity(entity);
                    continue;
                }

                if (fx.ValueRO.OwnerWeapon != Entity.Null && _transformLookup.HasComponent(fx.ValueRO.OwnerWeapon))
                {
                    var weaponTransform = _transformLookup[fx.ValueRO.OwnerWeapon];
                    transform.ValueRW.Position = weaponTransform.Position;
                    transform.ValueRW.Rotation = weaponTransform.Rotation;
                }

                if (fx.ValueRO.TargetEntity != Entity.Null && _transformLookup.HasComponent(fx.ValueRO.TargetEntity))
                {
                    var targetTransform = _transformLookup[fx.ValueRO.TargetEntity];
                    if (fx.ValueRO.FxType == WeaponPreviewFxType.AimLine || fx.ValueRO.FxType == WeaponPreviewFxType.TargetIndicator)
                    {
                        var dir = math.normalizesafe(targetTransform.Position - transform.ValueRO.Position, math.forward());
                        transform.ValueRW.Rotation = quaternion.LookRotationSafe(dir, math.up());
                    }
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
