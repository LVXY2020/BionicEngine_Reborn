using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 真实开火阶段：根据独立请求生成子弹实体
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WeaponFireRequestSystem))]
    [UpdateBefore(typeof(BulletMovementSystem))]
    [BurstCompile]
    public partial struct WeaponFiringSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (stats, request, preview, weaponTransform, weaponEntity) in SystemAPI.Query<RefRW<WeaponStats>, RefRW<WeaponFireRequest>, RefRW<WeaponPreviewState>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (request.ValueRO.Pending == 0)
                    continue;
                if (stats.ValueRO.BulletPrefab == Entity.Null)
                    continue;
                if (request.ValueRO.TargetEntity == Entity.Null)
                    continue;

                var bulletEntity = ecb.Instantiate(stats.ValueRO.BulletPrefab);

                float3 weaponPos = request.ValueRO.FireOrigin;
                float3 fireDir = math.normalizesafe(request.ValueRO.FireDirection, math.forward());

                ecb.SetComponent(bulletEntity, LocalTransform.FromPositionRotation(weaponPos, quaternion.LookRotationSafe(fireDir, math.up())));
                ecb.SetComponent(bulletEntity, new BulletMovement
                {
                    Velocity = fireDir * stats.ValueRO.BulletSpeed,
                    Damage = stats.ValueRO.BulletDamage
                });

                stats.ValueRW.CurrentTimer = stats.ValueRO.FireRate;
                request.ValueRW.Pending = 0;
                preview.ValueRW.FirePulse = false;
                preview.ValueRW.PulseTimer = 0f;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
