using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    // 掉落阶段：只负责消费 DeathEvent 的掉落副作用，不销毁怪物，不销毁事件实体。
    // 死亡清理由 DeathCleanupSystem 统一负责，避免掉落配置缺失卡住死亡下场。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DeathCheckSystem))]
    [UpdateBefore(typeof(DeathCleanupSystem))]
    [BurstCompile]
    public partial struct DropExpSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingleton<GlobalLevelConfig>(out var config))
                return;

            if (config.ExpGemPrefab == Entity.Null)
                return;

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var deathEvent in SystemAPI.Query<RefRO<DeathEvent>>())
            {
                Entity gemEntity = ecb.Instantiate(config.ExpGemPrefab);
                ecb.SetComponent(gemEntity, LocalTransform.FromPosition(deathEvent.ValueRO.DeathPosition));
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
