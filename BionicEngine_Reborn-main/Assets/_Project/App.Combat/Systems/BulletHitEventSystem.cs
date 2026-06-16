using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 子弹命中阶段：只负责发现命中、创建 DamageEvent、销毁子弹。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BulletMovementSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    [BurstCompile]
    public partial struct BulletHitEventSystem : ISystem
    {
        private EntityQuery _monsterQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            var builder = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<MonsterTag, Health, BionicShape, LocalTransform>()
                .WithNone<DeadTag>();

            _monsterQuery = state.GetEntityQuery(builder);
            builder.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int monsterCount = _monsterQuery.CalculateEntityCount();
            if (monsterCount == 0)
                return;

            var monsterEntities = _monsterQuery.ToEntityArray(Allocator.TempJob);
            var monsterTransforms = _monsterQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            var monsterShapes = _monsterQuery.ToComponentDataArray<BionicShape>(Allocator.TempJob);

            var ecb = new EntityCommandBuffer(Allocator.TempJob);

            state.Dependency = new BulletHitJob
            {
                MonsterEntities = monsterEntities,
                MonsterTransforms = monsterTransforms,
                MonsterShapes = monsterShapes,
                ECB = ecb.AsParallelWriter(),
                ElapsedTime = (float)SystemAPI.Time.ElapsedTime
            }.ScheduleParallel(state.Dependency);

            state.Dependency.Complete();
            ecb.Playback(state.EntityManager);
            ecb.Dispose();

            monsterEntities.Dispose();
            monsterTransforms.Dispose();
            monsterShapes.Dispose();
        }
    }

    [BurstCompile]
    public partial struct BulletHitJob : IJobEntity
    {
        [ReadOnly] public NativeArray<Entity> MonsterEntities;
        [ReadOnly] public NativeArray<LocalTransform> MonsterTransforms;
        [ReadOnly] public NativeArray<BionicShape> MonsterShapes;
        public EntityCommandBuffer.ParallelWriter ECB;
        public float ElapsedTime;

        public void Execute(Entity bulletEntity, [EntityIndexInQuery] int sortKey, in LocalTransform bulletTransform, in BulletPreviousPosition previousPosition, in BulletShape bulletShape, in BulletMovement bullet, ref BulletHitState hitState)
        {
            float3 start = previousPosition.Value;
            float3 end = bulletTransform.Position;

            Entity hitTarget = Entity.Null;
            float bestDistanceSq = float.MaxValue;

            for (int i = 0; i < MonsterEntities.Length; i++)
            {
                float radius = math.max(bulletShape.Radius + MonsterShapes[i].Radius, 0.01f);
                float radiusSq = radius * radius;
                float distSq = SegmentPointDistanceSq(start, end, MonsterTransforms[i].Position);

                if (distSq <= radiusSq && distSq < bestDistanceSq)
                {
                    bestDistanceSq = distSq;
                    hitTarget = MonsterEntities[i];
                }
            }

            if (hitTarget == Entity.Null)
                return;

            hitState.HasHit = 1;
            hitState.LastHitTarget = hitTarget;
            hitState.LastHitTime = ElapsedTime;

            Entity damageEvent = ECB.CreateEntity(sortKey);
            ECB.AddComponent(sortKey, damageEvent, new DamageEvent
            {
                Source = bulletEntity,
                Target = hitTarget,
                Amount = bullet.Damage
            });

            ECB.DestroyEntity(sortKey, bulletEntity);
        }

        private static float SegmentPointDistanceSq(float3 segmentStart, float3 segmentEnd, float3 point)
        {
            float3 segment = segmentEnd - segmentStart;
            float lengthSq = math.lengthsq(segment);
            if (lengthSq <= 0.000001f)
                return math.distancesq(point, segmentEnd);

            float t = math.saturate(math.dot(point - segmentStart, segment) / lengthSq);
            float3 closest = segmentStart + segment * t;
            return math.distancesq(point, closest);
        }
    }
}
