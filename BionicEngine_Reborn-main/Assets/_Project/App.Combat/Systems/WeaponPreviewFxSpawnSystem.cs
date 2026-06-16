using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    // 负责根据预演脉冲生成真正的特效实体
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateAfter(typeof(WeaponPreviewSystem))]
    public partial struct WeaponPreviewFxSpawnSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (preview, vfx, transform, weaponEntity) in SystemAPI.Query<RefRW<WeaponPreviewState>, RefRO<WeaponPreviewVfx>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (!preview.ValueRO.FirePulse)
                    continue;

                SpawnFx(ecb, vfx.ValueRO.MuzzleFlashPrefab, weaponEntity, Entity.Null, transform.ValueRO, WeaponPreviewFxType.MuzzleFlash, vfx.ValueRO.PreviewLifeTime);
                SpawnFx(ecb, vfx.ValueRO.AimLinePrefab, weaponEntity, Entity.Null, transform.ValueRO, WeaponPreviewFxType.AimLine, vfx.ValueRO.PreviewLifeTime);
                SpawnFx(ecb, vfx.ValueRO.TargetIndicatorPrefab, weaponEntity, Entity.Null, transform.ValueRO, WeaponPreviewFxType.TargetIndicator, vfx.ValueRO.PreviewLifeTime);

                preview.ValueRW.FirePulse = false;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private static void SpawnFx(EntityCommandBuffer ecb, Entity prefab, Entity ownerWeapon, Entity targetEntity, LocalTransform weaponTransform, byte fxType, float lifetime)
        {
            if (prefab == Entity.Null)
                return;

            var fxEntity = ecb.Instantiate(prefab);
            ecb.SetComponent(fxEntity, weaponTransform);
            ecb.AddComponent(fxEntity, new WeaponPreviewFxState
            {
                Lifetime = lifetime,
                Elapsed = 0f,
                OwnerWeapon = ownerWeapon,
                TargetEntity = targetEntity,
                FxType = fxType
            });
        }
    }
}
