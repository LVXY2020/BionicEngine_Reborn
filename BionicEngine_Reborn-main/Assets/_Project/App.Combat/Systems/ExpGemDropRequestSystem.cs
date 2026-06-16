using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace App.Combat
{
    // 掉落请求阶段：只负责把 DeathEvent 转换成 ExpGemDropRequest。
    // 不检查配置、不生成宝石、不销毁死亡实体和 DeathEvent。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DeathCheckSystem))]
    [UpdateBefore(typeof(ExpGemSpawnSystem))]
    [BurstCompile]
    public partial struct ExpGemDropRequestSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var deathEvent in SystemAPI.Query<RefRO<DeathEvent>>())
            {
                Entity requestEntity = ecb.CreateEntity();
                ecb.AddComponent(requestEntity, new ExpGemDropRequest
                {
                    Position = deathEvent.ValueRO.DeathPosition,
                    ExpValue = 1,
                    Source = deathEvent.ValueRO.DeadEntity
                });
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
