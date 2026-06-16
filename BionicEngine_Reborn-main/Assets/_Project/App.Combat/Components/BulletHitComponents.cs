using Unity.Entities;

namespace App.Combat
{
    // 子弹命中调试状态：只记录是否发生过命中，不直接做伤害
    public struct BulletHitState : IComponentData
    {
        public Entity LastHitTarget;
        public float LastHitTime;
        public byte HasHit;
    }

    // 子弹命中模式：先只做命中框架，不接掉血
    public struct BulletHitConfig : IComponentData
    {
        public float MaxLifeTime;
        public float MaxTravelDistanceSq;
    }
}
