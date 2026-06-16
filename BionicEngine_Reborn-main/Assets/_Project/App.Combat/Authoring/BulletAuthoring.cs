using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace App.Combat
{
    // 子弹蓝图：负责把场景里的 Bullet Prefab 转换成 ECS 子弹实体
    public class BulletAuthoring : MonoBehaviour
    {
        [Header("子弹参数")]
        public float Speed = 20f;
        public float Damage = 10f;
        public float Radius = 0.18f;
        public float LifeTime = 5f;

        public class BulletBaker : Baker<BulletAuthoring>
        {
            public override void Bake(BulletAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);

                AddComponent(entity, new BulletMovement
                {
                    Velocity = float3.zero,
                    Damage = authoring.Damage
                });

                AddComponent(entity, new BulletShape
                {
                    Radius = math.max(authoring.Radius, 0.01f)
                });

                AddComponent(entity, new BulletPreviousPosition
                {
                    Value = float3.zero
                });

                AddComponent(entity, new BulletLifeTime
                {
                    Remaining = math.max(authoring.LifeTime, 0.01f)
                });

                AddComponent(entity, new BulletHitState
                {
                    LastHitTarget = Entity.Null,
                    LastHitTime = 0f,
                    HasHit = 0
                });
            }
        }
    }
}
