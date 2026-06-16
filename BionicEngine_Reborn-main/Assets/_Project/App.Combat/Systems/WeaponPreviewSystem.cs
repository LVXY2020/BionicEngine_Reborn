using Unity.Burst;
using Unity.Entities;

namespace App.Combat
{
    // 视觉预演状态维护：只负责让 FirePulse 保持极短时间，不参与冷却和开火判断。
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WeaponFireRequestSystem))]
    [UpdateBefore(typeof(WeaponFiringSystem))]
    [BurstCompile]
    public partial struct WeaponPreviewSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var preview in SystemAPI.Query<RefRW<WeaponPreviewState>>())
            {
                if (!preview.ValueRO.FirePulse)
                    continue;

                preview.ValueRW.PulseTimer -= dt;
                if (preview.ValueRW.PulseTimer <= 0f)
                {
                    preview.ValueRW.FirePulse = false;
                    preview.ValueRW.PulseTimer = 0f;
                }
            }
        }
    }
}
