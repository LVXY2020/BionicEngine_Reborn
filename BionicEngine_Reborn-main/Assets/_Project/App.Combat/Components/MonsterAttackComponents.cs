using Unity.Entities;

namespace App.Combat
{
    // 1. 怪物攻击属性
    public struct MonsterAttackStats : IComponentData
    {
        public float Damage;
        public float AttackRangeSq; // 架构师Tip：用距离的平方做比较，省去极其消耗性能的开平方(Sqrt)运算！
        public float AttackCooldown;
    }

    // 2. 怪物攻击计时器
    public struct AttackTimer : IComponentData
    {
        public float Value;
    }
}
