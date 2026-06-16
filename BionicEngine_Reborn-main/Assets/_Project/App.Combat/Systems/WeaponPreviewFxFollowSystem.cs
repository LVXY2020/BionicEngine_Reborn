using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace App.Combat
{
    // 让瞄准线/目标圈跟随武器和目标位置
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateAfter(typeof(WeaponPreviewFxSpawnSystem))]
    [BurstCompile]
    public partial struct WeaponPreviewFxFollowSystem : ISystem
    {
        private ComponentLookup<LocalTransform> _transformLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _transformLookup = state.GetComponentLookup<LocalTransform>(true);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _transformLookup.Update(ref state);

            foreach (var (fxState, transform) in SystemAPI.Query<RefRO<WeaponPreviewFxState>, RefRW<LocalTransform>>())
            {
                if (fxState.ValueRO.OwnerWeapon != Entity.Null && _transformLookup.HasComponent(fxState.ValueRO.OwnerWeapon))
                {
                    var weaponTransform = _transformLookup[fxState.ValueRO.OwnerWeapon];
                    transform.ValueRW.Position = weaponTransform.Position;
                    transform.ValueRW.Rotation = weaponTransform.Rotation;
                }

                if (fxState.ValueRO.TargetEntity != Entity.Null && _transformLookup.HasComponent(fxState.ValueRO.TargetEntity))
                {
                    var targetTransform = _transformLookup[fxState.ValueRO.TargetEntity];
                    if (fxState.ValueRO.FxType == WeaponPreviewFxType.AimLine || fxState.ValueRO.FxType == WeaponPreviewFxType.TargetIndicator)
                    {
                        var dir = math.normalizesafe(targetTransform.Position - transform.ValueRO.Position, math.forward());
                        transform.ValueRW.Rotation = quaternion.LookRotationSafe(dir, math.up());
                    }
                }
            }
        }
    }
}
