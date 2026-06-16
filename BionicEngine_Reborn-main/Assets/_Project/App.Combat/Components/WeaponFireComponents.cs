using Unity.Entities;
using Unity.Mathematics;

namespace App.Combat
{
    // 真实开火请求：只在满足冷却时打一发，避免和视觉预演抢同一个开关
    public struct WeaponFireRequest : IComponentData
    {
        public Entity TargetEntity;
        public float3 FireOrigin;
        public float3 FireDirection;
        public byte Pending;
    }
}
