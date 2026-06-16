using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    // 子弹移动阶段：记录上一帧位置、推进位置、扣生命周期。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WeaponFiringSystem))]
    [UpdateBefore(typeof(BulletHitEventSystem))]
    [BurstCompile]
    public partial struct BulletMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.TempJob);

            state.Dependency = new MoveJob
            {
                DeltaTime = SystemAPI.Time.DeltaTime,
                ECB = ecb.AsParallelWriter()
            }.ScheduleParallel(state.Dependency);

            state.Dependency.Complete();
            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }

    [BurstCompile]
    public partial struct MoveJob : IJobEntity
    {
        public float DeltaTime;
        public EntityCommandBuffer.ParallelWriter ECB;

        public void Execute(Entity entity, [EntityIndexInQuery] int sortKey, ref LocalTransform transform, ref BulletPreviousPosition previousPosition, ref BulletLifeTime lifeTime, in BulletMovement bullet)
        {
            previousPosition.Value = transform.Position;
            transform.Position += bullet.Velocity * DeltaTime;
            lifeTime.Remaining -= DeltaTime;

            if (lifeTime.Remaining <= 0f)
            {
                ECB.DestroyEntity(sortKey, entity);
            }
        }
    }
}
