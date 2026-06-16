using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace App.Combat
{
    // 死亡清理阶段：统一消费 DeathEvent，销毁死亡实体和事件实体。
    // 掉落、特效、统计等死亡副作用必须在本系统之前完成。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DropExpSystem))]
    [UpdateBefore(typeof(GemMagnetSystem))]
    [BurstCompile]
    public partial struct DeathCleanupSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (deathEvent, eventEntity) in SystemAPI.Query<RefRO<DeathEvent>>().WithEntityAccess())
            {
                Entity deadEntity = deathEvent.ValueRO.DeadEntity;
                if (deadEntity != Entity.Null && SystemAPI.Exists(deadEntity))
                {
                    ecb.DestroyEntity(deadEntity);
                }

                ecb.DestroyEntity(eventEntity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
