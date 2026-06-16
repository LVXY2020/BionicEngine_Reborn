using Unity.Entities;

namespace App.Combat
{
    // 子弹命中半径。
    public struct BulletShape : IComponentData
    {
        public float Radius;
    }

    // 子弹生命周期，归零后销毁。
    public struct BulletLifeTime : IComponentData
    {
        public float Remaining;
    }
}
