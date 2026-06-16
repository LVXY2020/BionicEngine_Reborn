using Unity.Entities;
using Unity.Mathematics;

namespace App.Combat
{
    // 预演特效的生命周期信息
    public struct WeaponPreviewFxState : IComponentData
    {
        public float Lifetime;
        public float Elapsed;
        public Entity OwnerWeapon;
        public Entity TargetEntity;
        public byte FxType;
    }

    // 预演特效类型枚举：用 byte 存，省一点数据
    public static class WeaponPreviewFxType
    {
        public const byte MuzzleFlash = 1;
        public const byte AimLine = 2;
        public const byte TargetIndicator = 3;
    }

    // 预演特效的跟随偏移，可选使用
    public struct WeaponPreviewOffset : IComponentData
    {
        public float3 Value;
    }
}
