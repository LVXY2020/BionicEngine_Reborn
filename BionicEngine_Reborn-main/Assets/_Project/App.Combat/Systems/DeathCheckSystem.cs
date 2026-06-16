using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    // 死亡检查阶段：只负责把 Health <= 0 的怪物转成 DeathEvent。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageApplySystem))]
    [UpdateBefore(typeof(DropExpSystem))]
    [BurstCompile]
    public partial struct DeathCheckSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (health, transform, entity) in SystemAPI.Query<RefRO<Health>, RefRO<LocalTransform>>().WithAll<MonsterTag>().WithNone<DeadTag>().WithEntityAccess())
            {
                if (health.ValueRO.Current > 0f)
                    continue;

                ecb.AddComponent<DeadTag>(entity);

                Entity deathEvent = ecb.CreateEntity();
                ecb.AddComponent(deathEvent, new DeathEvent
                {
                    DeadEntity = entity,
                    DeathPosition = transform.ValueRO.Position
                });
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
