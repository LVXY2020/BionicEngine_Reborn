using Unity.Entities;
using UnityEngine;

namespace App.Combat
{
    // 战斗事件调试 HUD：用于定位“索敌 -> 开火 -> 子弹 -> 命中 -> 伤害 -> 死亡 -> 掉落”链路断点。
    public class CombatDebugHUD : MonoBehaviour
    {
        [Header("显示开关")]
        [Tooltip("是否显示调试 HUD。")]
        public bool Enabled = true;

        [Header("显示位置")]
        public Vector2 Position = new Vector2(12f, 12f);
        public float Width = 720f;
        public float LineHeight = 22f;

        private bool _worldReady;
        private bool _hasPlayer;
        private int _playerExp;
        private int _playerLevel;

        private int _playerCount;
        private int _monsterCount;
        private int _deadTaggedMonsterCount;
        private int _weaponCount;
        private int _targetedWeaponCount;
        private int _pendingFireRequestCount;
        private int _bulletCount;
        private int _hitBulletCount;
        private int _damageEventCount;
        private int _deathEventCount;
        private int _dropRequestCount;
        private int _gemCount;
        private bool _hasGlobalLevelConfig;
        private bool _hasExpGemPrefab;

        private Entity _lastHitTarget;
        private float _lastHitTime;
        private float _lastKnownTargetHealth;
        private string _statusText = "[CombatDebug] Waiting for ECS world...";

        private void Update()
        {
            if (!Enabled)
            {
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                ResetWorldState("[CombatDebug] ECS world not ready");
                return;
            }

            _worldReady = true;
            RefreshCombatState(world.EntityManager);
        }

        private void OnGUI()
        {
            if (!Enabled)
            {
                return;
            }

            float x = Position.x;
            float y = Position.y;

            DrawLine(ref y, x, _statusText);

            if (!_worldReady)
            {
                return;
            }

            DrawLine(ref y, x, $"Player: count={_playerCount} hasExp={_hasPlayer} level={_playerLevel} exp={_playerExp}");
            DrawLine(ref y, x, $"Enemies: monsters={_monsterCount} deadTagged={_deadTaggedMonsterCount}");
            DrawLine(ref y, x, $"Weapons: total={_weaponCount} targeted={_targetedWeaponCount} pendingFire={_pendingFireRequestCount}");
            DrawLine(ref y, x, $"Projectiles: bullets={_bulletCount} hitStateActive={_hitBulletCount}");
            DrawLine(ref y, x, $"Events: damage={_damageEventCount} death={_deathEventCount} dropRequests={_dropRequestCount}");
            DrawLine(ref y, x, $"DropConfig: hasGlobalConfig={_hasGlobalLevelConfig} hasExpGemPrefab={_hasExpGemPrefab} expGems={_gemCount}");
            DrawLine(ref y, x, $"LastHit: target={FormatEntity(_lastHitTarget)} time={_lastHitTime:F2} targetHealth={_lastKnownTargetHealth:F1}");
        }

        private void DrawLine(ref float y, float x, string text)
        {
            GUI.Label(new Rect(x, y, Width, LineHeight), text);
            y += LineHeight;
        }

        private void RefreshCombatState(EntityManager entityManager)
        {
            try
            {
                _playerCount = Count(entityManager, ComponentType.ReadOnly<PlayerTag>());
                _monsterCount = Count(entityManager, ComponentType.ReadOnly<MonsterTag>());
                _deadTaggedMonsterCount = Count(entityManager, ComponentType.ReadOnly<MonsterTag>(), ComponentType.ReadOnly<DeadTag>());
                _weaponCount = Count(entityManager, ComponentType.ReadOnly<WeaponStats>());
                _bulletCount = Count(entityManager, ComponentType.ReadOnly<BulletMovement>());
                _damageEventCount = Count(entityManager, ComponentType.ReadOnly<DamageEvent>());
                _deathEventCount = Count(entityManager, ComponentType.ReadOnly<DeathEvent>());
                _dropRequestCount = Count(entityManager, ComponentType.ReadOnly<ExpGemDropRequest>());
                _gemCount = Count(entityManager, ComponentType.ReadOnly<ExpGem>());

                RefreshDropConfigState(entityManager);
                RefreshPlayerState(entityManager);
                RefreshWeaponState(entityManager);
                RefreshBulletHitState(entityManager);

                _statusText = "[CombatDebug] Combat event pipeline refreshed";
            }
            catch (System.Exception ex)
            {
                _statusText = $"[CombatDebug] Refresh failed: {ex.Message}";
            }
        }

        private void RefreshDropConfigState(EntityManager entityManager)
        {
            using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<GlobalLevelConfig>());
            _hasGlobalLevelConfig = !query.IsEmptyIgnoreFilter;
            _hasExpGemPrefab = false;

            if (!_hasGlobalLevelConfig)
            {
                return;
            }

            var entity = query.GetSingletonEntity();
            var config = entityManager.GetComponentData<GlobalLevelConfig>(entity);
            _hasExpGemPrefab = config.ExpGemPrefab != Entity.Null;
        }

        private void RefreshPlayerState(EntityManager entityManager)
        {
            using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>(), ComponentType.ReadOnly<PlayerExp>());
            if (query.IsEmptyIgnoreFilter)
            {
                _hasPlayer = false;
                _playerExp = 0;
                _playerLevel = 0;
                return;
            }

            var entity = query.GetSingletonEntity();
            var playerExp = entityManager.GetComponentData<PlayerExp>(entity);
            _playerExp = playerExp.CurrentExp;
            _playerLevel = playerExp.Level;
            _hasPlayer = true;
        }

        private void RefreshWeaponState(EntityManager entityManager)
        {
            _targetedWeaponCount = 0;
            using (var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<WeaponTarget>()))
            using (var targets = query.ToComponentDataArray<WeaponTarget>(Unity.Collections.Allocator.Temp))
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i].TargetEntity != Entity.Null)
                    {
                        _targetedWeaponCount++;
                    }
                }
            }

            _pendingFireRequestCount = 0;
            using (var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<WeaponFireRequest>()))
            using (var requests = query.ToComponentDataArray<WeaponFireRequest>(Unity.Collections.Allocator.Temp))
            {
                for (int i = 0; i < requests.Length; i++)
                {
                    if (requests[i].Pending != 0)
                    {
                        _pendingFireRequestCount++;
                    }
                }
            }
        }

        private void RefreshBulletHitState(EntityManager entityManager)
        {
            _hitBulletCount = 0;
            _lastHitTarget = Entity.Null;
            _lastHitTime = 0f;
            _lastKnownTargetHealth = 0f;

            using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BulletHitState>());
            using var states = query.ToComponentDataArray<BulletHitState>(Unity.Collections.Allocator.Temp);

            for (int i = 0; i < states.Length; i++)
            {
                if (states[i].HasHit == 0)
                {
                    continue;
                }

                _hitBulletCount++;
                if (states[i].LastHitTime >= _lastHitTime)
                {
                    _lastHitTarget = states[i].LastHitTarget;
                    _lastHitTime = states[i].LastHitTime;
                }
            }

            if (_lastHitTarget != Entity.Null && entityManager.Exists(_lastHitTarget) && entityManager.HasComponent<Health>(_lastHitTarget))
            {
                _lastKnownTargetHealth = entityManager.GetComponentData<Health>(_lastHitTarget).Current;
            }
        }

        private int Count(EntityManager entityManager, params ComponentType[] componentTypes)
        {
            using var query = entityManager.CreateEntityQuery(componentTypes);
            return query.CalculateEntityCount();
        }

        private void ResetWorldState(string status)
        {
            _worldReady = false;
            _hasPlayer = false;
            _playerExp = 0;
            _playerLevel = 0;
            _playerCount = 0;
            _monsterCount = 0;
            _deadTaggedMonsterCount = 0;
            _weaponCount = 0;
            _targetedWeaponCount = 0;
            _pendingFireRequestCount = 0;
            _bulletCount = 0;
            _hitBulletCount = 0;
            _damageEventCount = 0;
            _deathEventCount = 0;
            _dropRequestCount = 0;
            _gemCount = 0;
            _hasGlobalLevelConfig = false;
            _hasExpGemPrefab = false;
            _lastHitTarget = Entity.Null;
            _lastHitTime = 0f;
            _lastKnownTargetHealth = 0f;
            _statusText = status;
        }

        private static string FormatEntity(Entity entity)
        {
            return entity == Entity.Null ? "None" : $"{entity.Index}:{entity.Version}";
        }
    }
}
