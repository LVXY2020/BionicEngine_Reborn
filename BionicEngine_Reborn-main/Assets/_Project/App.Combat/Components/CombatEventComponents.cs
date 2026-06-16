using Unity.Entities;
using Unity.Mathematics;

namespace App.Combat
{
    // 通用伤害事件：任何伤害来源只要创建该事件，后续统一扣血。
    public struct DamageEvent : IComponentData
    {
        public Entity Source;
        public Entity Target;
        public float Amount;
    }

    // 通用死亡事件：死亡位置必须缓存，避免目标实体销毁后丢失掉落位置。
    public struct DeathEvent : IComponentData
    {
        public Entity DeadEntity;
        public float3 DeathPosition;
    }

    // 防止 DeathCheckSystem 每帧重复创建死亡事件。
    public struct DeadTag : IComponentData
    {
    }
}
