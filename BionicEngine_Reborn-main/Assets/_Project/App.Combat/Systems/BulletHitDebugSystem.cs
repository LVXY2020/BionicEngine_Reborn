using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Latios;
using Latios.Psyshock;

namespace App.Combat
{
    // 子弹命中调试框架：只检测命中，不扣血，不杀怪
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BulletMovementSystem))]
    [BurstCompile]
    public partial struct BulletHitDebugSystem : ISystem
    {
        private ComponentLookup<LocalTransform> _transformLookup;
        private ComponentLookup<MonsterTag> _monsterLookup;
        private ComponentLookup<BulletHitState> _hitStateLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _transformLookup = state.GetComponentLookup<LocalTransform>(true);
            _monsterLookup = state.GetComponentLookup<MonsterTag>(true);
            _hitStateLookup = state.GetComponentLookup<BulletHitState>(false);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _transformLookup.Update(ref state);
            _monsterLookup.Update(ref state);
            _hitStateLookup.Update(ref state);

            if (!SystemAPI.TryGetSingletonEntity<BionicCollisionLayerSystem.Singleton>(out var layerEntity))
                return;

            var layer = SystemAPI.GetComponent<BionicCollisionLayerSystem.Singleton>(layerEntity).Layer;
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (transform, bullet, hitState, entity) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<BulletMovement>, RefRW<BulletHitState>>().WithEntityAccess())
            {
                float3 endPos = transform.ValueRO.Position;
                float3 startPos = endPos - bullet.ValueRO.Velocity * dt;
                var ray = new Latios.Psyshock.Ray(startPos, endPos);

                if (Latios.Psyshock.Physics.Raycast(ray, layer, out RaycastResult hit, out LayerBodyInfo hitInfo))
                {
                    Entity hitEntity = hitInfo.body.entity;
                    if (!_monsterLookup.HasComponent(hitEntity))
                        continue;

                    hitState.ValueRW.HasHit = 1;
                    hitState.ValueRW.LastHitTarget = hitEntity;
                    hitState.ValueRW.LastHitTime = (float)SystemAPI.Time.ElapsedTime;
                }
                else
                {
                    hitState.ValueRW.HasHit = 0;
                    hitState.ValueRW.LastHitTarget = Entity.Null;
                }

                if (math.lengthsq(endPos) > 10000f)
                {
                    // 仍然沿用子弹超界逻辑，但这里只标记，不在这里做销毁
                    hitState.ValueRW.HasHit = hitState.ValueRO.HasHit;
                }
            }
        }
    }
}
