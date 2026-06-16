using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace App.Combat
{
    // 伤害应用阶段：只消费 DamageEvent 并扣血，不处理死亡和掉落。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BulletHitEventSystem))]
    [UpdateBefore(typeof(DeathCheckSystem))]
    [BurstCompile]
    public partial struct DamageApplySystem : ISystem
    {
        private ComponentLookup<Health> _healthLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _healthLookup = state.GetComponentLookup<Health>(false);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _healthLookup.Update(ref state);
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (damageEvent, eventEntity) in SystemAPI.Query<RefRO<DamageEvent>>().WithEntityAccess())
            {
                Entity target = damageEvent.ValueRO.Target;
                if (target != Entity.Null && _healthLookup.HasComponent(target))
                {
                    Health health = _healthLookup[target];
                    if (health.Current > 0f)
                    {
                        health.Current -= damageEvent.ValueRO.Amount;
                        _healthLookup[target] = health;
                    }
                }

                ecb.DestroyEntity(eventEntity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
