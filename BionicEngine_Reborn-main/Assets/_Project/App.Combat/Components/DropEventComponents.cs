using Unity.Entities;
using Unity.Mathematics;

namespace App.Combat
{
    // 经验宝石掉落请求：由 DeathEvent 转换而来，后续由 ExpGemSpawnSystem 消费。
    public struct ExpGemDropRequest : IComponentData
    {
        public float3 Position;
        public int ExpValue;
        public Entity Source;
    }
}
