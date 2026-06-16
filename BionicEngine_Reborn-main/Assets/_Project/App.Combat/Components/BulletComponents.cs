using Unity.Entities;
using Unity.Mathematics;

namespace App.Combat
{
    // 子弹运动与伤害
    public struct BulletMovement : IComponentData
    {
        public float3 Velocity; // 飞行向量
        public float Damage;    // 造成的伤害
        public float Radius;    // 子弹命中半径
    }

    // 子弹本次发射锁定的目标
    public struct BulletTarget : IComponentData
    {
        public Entity Target;
    }

    // 子弹上一帧位置，用于线段扫掠命中，避免高速穿透
    public struct BulletPreviousPosition : IComponentData
    {
        public float3 Value;
    }
}
