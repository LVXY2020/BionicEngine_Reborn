using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 唯一开火请求阶段：负责扣冷却、校验目标、写入请求。
    // 注意：真实子弹生成只由 WeaponFiringSystem 消费 WeaponFireRequest.Pending。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WeaponTargetingSystem))]
    [UpdateBefore(typeof(WeaponFiringSystem))]
    [BurstCompile]
    public partial struct WeaponFireRequestSystem : ISystem
    {
        private ComponentLookup<LocalTransform> _transformLookup;
        private ComponentLookup<MonsterTag> _monsterLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _transformLookup = state.GetComponentLookup<LocalTransform>(true);
            _monsterLookup = state.GetComponentLookup<MonsterTag>(true);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _transformLookup.Update(ref state);
            _monsterLookup.Update(ref state);

            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (stats, target, request, preview, weaponTransform) in SystemAPI.Query<RefRW<WeaponStats>, RefRO<WeaponTarget>, RefRW<WeaponFireRequest>, RefRW<WeaponPreviewState>, RefRO<LocalTransform>>())
            {
                request.ValueRW.Pending = 0;
                request.ValueRW.TargetEntity = Entity.Null;
                request.ValueRW.FireOrigin = weaponTransform.ValueRO.Position;
                request.ValueRW.FireDirection = math.forward();

                preview.ValueRW.FirePulse = false;
                preview.ValueRW.PulseTimer = 0f;

                stats.ValueRW.CurrentTimer -= dt;
                if (stats.ValueRO.CurrentTimer > 0f)
                    continue;

                Entity targetEntity = target.ValueRO.TargetEntity;
                if (targetEntity == Entity.Null)
                    continue;
                if (!_monsterLookup.HasComponent(targetEntity))
                    continue;
                if (!_transformLookup.HasComponent(targetEntity))
                    continue;
                if (stats.ValueRO.BulletPrefab == Entity.Null)
                    continue;

                float3 weaponPos = weaponTransform.ValueRO.Position;
                float3 targetPos = _transformLookup[targetEntity].Position;
                float3 toTarget = targetPos - weaponPos;
                float rangeSq = stats.ValueRO.AttackRange * stats.ValueRO.AttackRange;
                if (math.lengthsq(toTarget) > rangeSq)
                    continue;

                request.ValueRW.Pending = 1;
                request.ValueRW.TargetEntity = targetEntity;
                request.ValueRW.FireOrigin = weaponPos;
                request.ValueRW.FireDirection = math.normalizesafe(toTarget, math.forward());

                // 表现层只读这个脉冲，不再参与开火判断。
                preview.ValueRW.FirePulse = true;
                preview.ValueRW.PulseTimer = 0.08f;
            }
        }
    }
}
