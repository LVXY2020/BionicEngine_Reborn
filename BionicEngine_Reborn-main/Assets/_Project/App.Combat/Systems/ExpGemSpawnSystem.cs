using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace App.Combat
{
    // 经验宝石生成阶段：只负责把 ExpGemDropRequest 转换成真实宝石实体。
    // 无 GlobalLevelConfig 或 ExpGemPrefab 为空时，也会消费请求，避免历史请求堆积。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ExpGemDropRequestSystem))]
    [UpdateBefore(typeof(DeathCleanupSystem))]
    [BurstCompile]
    public partial struct ExpGemSpawnSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            bool hasConfig = SystemAPI.TryGetSingleton<GlobalLevelConfig>(out var config);
            bool hasPrefab = hasConfig && config.ExpGemPrefab != Entity.Null;

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (request, requestEntity) in SystemAPI.Query<RefRO<ExpGemDropRequest>>().WithEntityAccess())
            {
                if (hasPrefab)
                {
                    Entity gemEntity = ecb.Instantiate(config.ExpGemPrefab);
                    ecb.SetComponent(gemEntity, LocalTransform.FromPosition(request.ValueRO.Position));
                    ecb.SetComponent(gemEntity, new ExpGem
                    {
                        ExpValue = request.ValueRO.ExpValue,
                        IsMagnetized = false
                    });
                }

                ecb.DestroyEntity(requestEntity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
