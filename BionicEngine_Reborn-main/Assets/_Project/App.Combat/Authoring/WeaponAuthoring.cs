using Unity.Entities;
using UnityEngine;

namespace App.Combat
{
    // 武器蓝图：负责把场景里的武器对象转换成 ECS 武器实体
    // 武器本体不直接开火，真正的发射逻辑由后续系统统一接管
    public class WeaponAuthoring : MonoBehaviour
    {
        [Header("武器参数")]
        public float Range = 10f;
        public float FireRate = 0.5f;
        public float BulletSpeed = 20f;
        public float BulletDamage = 10f;

        [Header("弹药配置")]
        public GameObject BulletPrefab; // 先保留，后续接真正发射时再用

        [Header("视觉预演特效")]
        public GameObject MuzzleFlashPrefab;
        public GameObject AimLinePrefab;
        public GameObject TargetIndicatorPrefab;
        public float PreviewPulseInterval = 0.5f;
        public float PreviewLifeTime = 0.12f;

        public class WeaponBaker : Baker<WeaponAuthoring>
        {
            public override void Bake(WeaponAuthoring authoring)
            {
                // 武器需要动态变换能力，以便在世界中拥有位置和朝向
                var entity = GetEntity(TransformUsageFlags.Dynamic);

                // 将子弹预制体降维为 ECS 实体蓝图，先保留不用
                var bulletEntity = authoring.BulletPrefab != null
                    ? GetEntity(authoring.BulletPrefab, TransformUsageFlags.Dynamic)
                    : Entity.Null;

                var muzzleFlashEntity = authoring.MuzzleFlashPrefab != null
                    ? GetEntity(authoring.MuzzleFlashPrefab, TransformUsageFlags.Dynamic)
                    : Entity.Null;

                var aimLineEntity = authoring.AimLinePrefab != null
                    ? GetEntity(authoring.AimLinePrefab, TransformUsageFlags.Dynamic)
                    : Entity.Null;

                var targetIndicatorEntity = authoring.TargetIndicatorPrefab != null
                    ? GetEntity(authoring.TargetIndicatorPrefab, TransformUsageFlags.Dynamic)
                    : Entity.Null;

                // 注入武器基础参数：射程、射速、弹速、伤害与子弹蓝图
                AddComponent(entity, new WeaponStats
                {
                    AttackRange = authoring.Range,
                    FireRate = authoring.FireRate,
                    CurrentTimer = 0f,
                    BulletSpeed = authoring.BulletSpeed,
                    BulletDamage = authoring.BulletDamage,
                    BulletPrefab = bulletEntity
                });

                // 初始化索敌记忆
                AddComponent(entity, new WeaponTarget { TargetEntity = Entity.Null });

                // 初始化预演状态
                AddComponent(entity, new WeaponPreviewState { FirePulse = false, PulseTimer = 0f });

                // 初始化开火请求
                AddComponent(entity, new WeaponFireRequest
                {
                    TargetEntity = Entity.Null,
                    FireOrigin = Unity.Mathematics.float3.zero,
                    FireDirection = Unity.Mathematics.float3.zero,
                    Pending = 0
                });

                // 预演特效资源
                AddComponent(entity, new WeaponPreviewVfx
                {
                    MuzzleFlashPrefab = muzzleFlashEntity,
                    AimLinePrefab = aimLineEntity,
                    TargetIndicatorPrefab = targetIndicatorEntity,
                    PreviewLifeTime = authoring.PreviewLifeTime,
                    PreviewPulseInterval = authoring.PreviewPulseInterval
                });
            }
        }
    }
}
