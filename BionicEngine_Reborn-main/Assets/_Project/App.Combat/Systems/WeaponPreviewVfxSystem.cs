using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 把 WeaponPreviewState 转换成真正的表现预制体实例
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateAfter(typeof(WeaponPreviewSystem))]
    public partial struct WeaponPreviewVfxSystem : ISystem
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

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (preview, vfx, transform, entity) in SystemAPI.Query<RefRW<WeaponPreviewState>, RefRO<WeaponPreviewVfx>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (!preview.ValueRO.FirePulse)
                    continue;

                float3 weaponPos = transform.ValueRO.Position;
                quaternion weaponRot = transform.ValueRO.Rotation;

                if (vfx.ValueRO.MuzzleFlashPrefab != Entity.Null)
                {
                    var flash = ecb.Instantiate(vfx.ValueRO.MuzzleFlashPrefab);
                    ecb.SetComponent(flash, LocalTransform.FromPositionRotation(weaponPos, weaponRot));
                }

                if (vfx.ValueRO.AimLinePrefab != Entity.Null)
                {
                    var line = ecb.Instantiate(vfx.ValueRO.AimLinePrefab);
                    ecb.SetComponent(line, LocalTransform.FromPositionRotation(weaponPos, weaponRot));
                }

                if (vfx.ValueRO.TargetIndicatorPrefab != Entity.Null)
                {
                    var marker = ecb.Instantiate(vfx.ValueRO.TargetIndicatorPrefab);
                    ecb.SetComponent(marker, LocalTransform.FromPositionRotation(weaponPos, weaponRot));
                }

                preview.ValueRW.FirePulse = false;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
