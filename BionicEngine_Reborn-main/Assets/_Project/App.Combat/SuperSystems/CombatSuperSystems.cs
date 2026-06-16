using Unity.Entities;
using Latios;
using Latios.Systems;

namespace App.Combat
{
    // 强制接管核心模拟组
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class CombatSimulationSuperSystem : RootSuperSystem
    {
        protected override void CreateSystems()
        {
            // ==========================================
            // 阶段一：世界降临
            // ==========================================
            GetOrCreateAndAddUnmanagedSystem<SpawnerSystem>();

            // ==========================================
            // 阶段二：仿生导航与绝对位移 (Bionic Engine)
            // ==========================================
            // 1. 扫描全场，建立物理空间哈希雷达网
            GetOrCreateAndAddUnmanagedSystem<BionicCollisionLayerSystem>();
            // 2. 指挥官动态索敌，下达追击目标
            GetOrCreateAndAddUnmanagedSystem<CommanderSystem>();
            // 3. 仿生大脑利用雷达网，计算排斥与同向免责的理想意图
            GetOrCreateAndAddUnmanagedSystem<BionicAvoidanceSystem>();
            // 4. 主角无视推挤，进行绝对空间位移
            GetOrCreateAndAddUnmanagedSystem<PlayerMoveSystem>();
            // 5. 怪物肌肉执行，将意图转化为平滑位移与转向
            GetOrCreateAndAddUnmanagedSystem<BionicIntegrationSystem>();

            // ==========================================
            // 阶段三：武器开火主链路
            // ==========================================
            // 1. 稳定索敌：先从 MonsterTag + LocalTransform 找最近目标
            GetOrCreateAndAddUnmanagedSystem<WeaponTargetingSystem>();
            // 2. 唯一开火请求：扣冷却、校验目标、写 Pending
            GetOrCreateAndAddUnmanagedSystem<WeaponFireRequestSystem>();
            // 3. 视觉脉冲维护：只负责短暂保留 FirePulse
            GetOrCreateAndAddUnmanagedSystem<WeaponPreviewSystem>();
            // 4. 真实开火：只消费 WeaponFireRequest，生成子弹实体
            GetOrCreateAndAddUnmanagedSystem<WeaponFiringSystem>();
            // 5. 子弹移动：记录上一帧位置、推进位置、扣生命周期
            GetOrCreateAndAddUnmanagedSystem<BulletMovementSystem>();

            // ==========================================
            // 阶段四：事件流伤害结算
            // ==========================================
            // 1. 子弹命中：只生成 DamageEvent 并销毁子弹
            GetOrCreateAndAddUnmanagedSystem<BulletHitEventSystem>();
            // 2. 伤害应用：只消费 DamageEvent 并扣血
            GetOrCreateAndAddUnmanagedSystem<DamageApplySystem>();
            // 3. 死亡检查：只生成 DeathEvent 并打 DeadTag
            GetOrCreateAndAddUnmanagedSystem<DeathCheckSystem>();
            // 4. 掉落请求：只把 DeathEvent 转换成 ExpGemDropRequest
            GetOrCreateAndAddUnmanagedSystem<ExpGemDropRequestSystem>();
            // 5. 宝石生成：只消费 ExpGemDropRequest 并生成经验宝石
            GetOrCreateAndAddUnmanagedSystem<ExpGemSpawnSystem>();
            // 6. 死亡清理：统一销毁死亡实体并消费 DeathEvent
            GetOrCreateAndAddUnmanagedSystem<DeathCleanupSystem>();

            // ==========================================
            // 阶段五：表现层特效播放
            // ==========================================
            GetOrCreateAndAddUnmanagedSystem<WeaponPreviewVfxSystem>();
            GetOrCreateAndAddUnmanagedSystem<WeaponPreviewFxSpawnSystem>();
            GetOrCreateAndAddUnmanagedSystem<WeaponPreviewFxFollowSystem>();
            GetOrCreateAndAddUnmanagedSystem<WeaponPreviewFxLifetimeSystem>();

            // ==========================================
            // 阶段六：战利品收割
            // ==========================================
            GetOrCreateAndAddUnmanagedSystem<GemMagnetSystem>();
        }
    }
}
