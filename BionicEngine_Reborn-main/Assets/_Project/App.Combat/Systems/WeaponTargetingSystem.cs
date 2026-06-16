using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 稳定索敌阶段：先不依赖 Psyshock Layer，直接从 MonsterTag + LocalTransform 中找最近目标。
    // 目标：优先保证武器能稳定拿到 TargetEntity，从而让开火链路可验证。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BionicIntegrationSystem))]
    [UpdateBefore(typeof(WeaponFireRequestSystem))]
    [BurstCompile]
    public partial struct WeaponTargetingSystem : ISystem
    {
        private EntityQuery _monsterQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            var builder = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<MonsterTag, LocalTransform>();

            _monsterQuery = state.GetEntityQuery(builder);
            builder.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int monsterCount = _monsterQuery.CalculateEntityCount();
            if (monsterCount == 0)
            {
                foreach (var target in SystemAPI.Query<RefRW<WeaponTarget>>())
                    target.ValueRW.TargetEntity = Entity.Null;
                return;
            }

            var monsterEntities = _monsterQuery.ToEntityArray(Allocator.TempJob);
            var monsterTransforms = _monsterQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);

            state.Dependency = new TargetingJob
            {
                MonsterEntities = monsterEntities,
                MonsterTransforms = monsterTransforms
            }.ScheduleParallel(state.Dependency);

            state.Dependency.Complete();
            monsterEntities.Dispose();
            monsterTransforms.Dispose();
        }
    }

    [BurstCompile]
    public partial struct TargetingJob : IJobEntity
    {
        [ReadOnly] public NativeArray<Entity> MonsterEntities;
        [ReadOnly] public NativeArray<LocalTransform> MonsterTransforms;

        public void Execute(ref WeaponTarget target, in WeaponStats stats, in LocalTransform weaponTransform)
        {
            float3 weaponPos = weaponTransform.Position;
            float maxRangeSq = stats.AttackRange * stats.AttackRange;
            Entity closestEntity = Entity.Null;
            float closestDistSq = maxRangeSq;

            for (int i = 0; i < MonsterEntities.Length; i++)
            {
                float3 monsterPos = MonsterTransforms[i].Position;
                float distSq = math.distancesq(weaponPos, monsterPos);

                if (distSq <= closestDistSq)
                {
                    closestDistSq = distSq;
                    closestEntity = MonsterEntities[i];
                }
            }

            target.TargetEntity = closestEntity;
        }
    }
}
