using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 稳定伤害结算阶段：先用 LocalTransform + BionicShape 做距离命中，打通扣血/死亡/掉落闭环。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BulletMovementSystem))]
    [BurstCompile]
    public partial struct DamageCollisionSystem : ISystem
    {
        private EntityQuery _monsterQuery;
        private ComponentLookup<Health> _healthLookup;
        private ComponentLookup<LocalTransform> _transformLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GlobalLevelConfig>();

            var builder = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<MonsterTag, Health, BionicShape, LocalTransform>();

            _monsterQuery = state.GetEntityQuery(builder);
            builder.Dispose();

            _healthLookup = state.GetComponentLookup<Health>(false);
            _transformLookup = state.GetComponentLookup<LocalTransform>(true);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int monsterCount = _monsterQuery.CalculateEntityCount();
            if (monsterCount == 0)
                return;

            var config = SystemAPI.GetSingleton<GlobalLevelConfig>();
            if (config.ExpGemPrefab == Entity.Null)
                return;

            _healthLookup.Update(ref state);
            _transformLookup.Update(ref state);

            var monsterEntities = _monsterQuery.ToEntityArray(Allocator.TempJob);
            var monsterTransforms = _monsterQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            var monsterShapes = _monsterQuery.ToComponentDataArray<BionicShape>(Allocator.TempJob);

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (bulletTransform, bullet, bulletHitState, bulletEntity) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<BulletMovement>, RefRW<BulletHitState>>().WithEntityAccess())
            {
                float3 bulletPos = bulletTransform.ValueRO.Position;
                Entity hitMonster = Entity.Null;
                float bestDistSq = float.MaxValue;

                for (int i = 0; i < monsterEntities.Length; i++)
                {
                    Entity monsterEntity = monsterEntities[i];
                    if (!_healthLookup.HasComponent(monsterEntity))
                        continue;

                    Health health = _healthLookup[monsterEntity];
                    if (health.Current <= 0f)
                        continue;

                    float radius = math.max(monsterShapes[i].Radius, 0.05f);
                    float hitRangeSq = radius * radius;
                    float distSq = math.distancesq(bulletPos, monsterTransforms[i].Position);

                    if (distSq <= hitRangeSq && distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        hitMonster = monsterEntity;
                    }
                }

                if (hitMonster != Entity.Null)
                {
                    Health health = _healthLookup[hitMonster];
                    health.Current -= bullet.ValueRO.Damage;
                    _healthLookup[hitMonster] = health;

                    bulletHitState.ValueRW.HasHit = 1;
                    bulletHitState.ValueRW.LastHitTarget = hitMonster;
                    bulletHitState.ValueRW.LastHitTime = (float)SystemAPI.Time.ElapsedTime;

                    if (health.Current <= 0f)
                    {
                        if (_transformLookup.HasComponent(hitMonster))
                        {
                            var gemEntity = ecb.Instantiate(config.ExpGemPrefab);
                            ecb.SetComponent(gemEntity, _transformLookup[hitMonster]);
                        }

                        ecb.DestroyEntity(hitMonster);
                    }

                    ecb.DestroyEntity(bulletEntity);
                }
                else if (math.lengthsq(bulletPos) > 10000f)
                {
                    ecb.DestroyEntity(bulletEntity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();

            monsterEntities.Dispose();
            monsterTransforms.Dispose();
            monsterShapes.Dispose();
        }
    }
}
