using System;
using System.Collections.Generic;
using UnityEngine;
using GunGunAZ.GameCore.Data;

namespace GunGunAZ.GameCore.Match {
    public class CrateManager {
        private const int SpawnAttempts = 20;
        private const float SameFloorMaxDeltaY = 0.25f;

        private readonly List<Crate> _crates = new List<Crate>();
        private readonly List<WeaponData> _candidates = new List<WeaponData>();
        private readonly List<Land> _validLands = new List<Land>();
        private readonly WalkMask _mask;
        private readonly AttackManager _attackManager;
        private uint _crateCounter = 0;
        private float _spawnTimer = GameConfig.CrateSpawnInterval;

        public event Action<Crate> OnCrateSpawned;
        public event Action<Crate, ServerPlayer, WeaponData> OnCrateCollected;

        public IReadOnlyList<Crate> Crates => _crates;

        public CrateManager(WalkMask mask, AttackManager attackManager) {
            _mask = mask;
            _attackManager = attackManager;
            CacheValidLands();
        }

        private void CacheValidLands() {
            _validLands.Clear();
            float minWidth = GameConfig.CrateSize.x;

            foreach (Land land in _mask.Lands) {
                if (land.Width >= minWidth) {
                    _validLands.Add(land);
                }
            }

            if (_validLands.Count == 0) {
                _validLands.AddRange(_mask.Lands);
            }
        }

        public void Reset() {
            _crates.Clear();
            _crateCounter = 0;
            _spawnTimer = GameConfig.CrateSpawnInterval;
        }

        public void Step(float dt, List<ServerPlayer> players) {
            if (_crates.Count < GameConfig.MaxCrates) {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f) {
                    _spawnTimer = GameConfig.CrateSpawnInterval;
                    TrySpawn();
                }
            }

            for (int i = 0; i < _crates.Count; i++) {
                Crate crate = _crates[i];
                if (crate.Landed) {
                    continue;
                }

                float y = crate.Position.y - GameConfig.CrateFallSpeed * dt;
                if (y <= crate.LandY) {
                    y = crate.LandY;
                    crate.Landed = true;
                }
                crate.Position = new Vector2(crate.Position.x, y);
            }

            for (int i = _crates.Count - 1; i >= 0; i--) {
                Crate crate = _crates[i];
                if (!crate.Landed) {
                    continue;
                }

                ServerPlayer collector = FindCollector(crate, players);
                if (collector == null) {
                    continue;
                }

                WeaponData weapon = RollWeapon(collector);
                if (weapon == null) {
                    continue;
                }

                _crates.RemoveAt(i);
                OnCrateCollected?.Invoke(crate, collector, weapon);
                _attackManager.EquipWeapon(collector, weapon, GameConfig.WeaponSwapDelay);
            }
        }

        private void TrySpawn() {
            if (_crates.Count >= GameConfig.MaxCrates || _validLands.Count == 0) {
                return;
            }

            float halfCrateWidth = GameConfig.CrateSize.x * 0.5f;
            float spawnY = _mask.HalfHeight + 10f;

            for (int attempt = 0; attempt < SpawnAttempts; attempt++) {
                Land land = _validLands[UnityEngine.Random.Range(0, _validLands.Count)];

                float minX = land.MinX + halfCrateWidth;
                float maxX = land.MaxX - halfCrateWidth;
                float x = (minX <= maxX)
                    ? UnityEngine.Random.Range(minX, maxX)
                    : land.CenterX;

                if (IsTooClose(x)) {
                    continue;
                }

                Crate crate = new Crate() {
                    Id = _crateCounter++,
                    Position = new Vector2(x, spawnY),
                    LandY = land.Y,
                    Landed = false
                };
                _crates.Add(crate);
                OnCrateSpawned?.Invoke(crate);
                return;
            }
        }

        private bool IsTooClose(float x) {
            foreach (Crate crate in _crates) {
                if (Mathf.Abs(crate.Position.x - x) < GameConfig.CrateMinSpacing) {
                    return true;
                }
            }
            return false;
        }

        private ServerPlayer FindCollector(Crate crate, List<ServerPlayer> players) {
            if (!crate.Landed) {
                return null;
            }

            Vector2 cMin = new Vector2(crate.Position.x - GameConfig.CrateSize.x * 0.5f, crate.Position.y);
            Vector2 cMax = new Vector2(crate.Position.x + GameConfig.CrateSize.x * 0.5f, crate.Position.y + GameConfig.CrateSize.y);

            foreach (ServerPlayer player in players) {
                if (player == null || !player.IsAlive || player.RespawnTimerLeft > 0f) {
                    continue;
                }

                if (Mathf.Abs(player.Position.y - crate.Position.y) > SameFloorMaxDeltaY) {
                    continue;
                }

                Vector2 pMin = new Vector2(player.Position.x - GameConfig.PlayerSize.x * 0.5f, player.Position.y);
                Vector2 pMax = new Vector2(player.Position.x + GameConfig.PlayerSize.x * 0.5f, player.Position.y + GameConfig.PlayerSize.y);

                if (pMin.x <= cMax.x && pMax.x >= cMin.x && pMin.y <= cMax.y && pMax.y >= cMin.y) {
                    return player;
                }
            }
            return null;
        }

        private WeaponData RollWeapon(ServerPlayer player) {
            WeaponList list = GameManager.Instance.WeaponDatas;

            _candidates.Clear();
            foreach (WeaponData weapon in list.Elements) {
                if (!weapon.StarterWeapon) {
                    _candidates.Add(weapon);
                }
            }

            if (_candidates.Count > 1 && player.CurrentWeapon != null) {
                _candidates.Remove(player.CurrentWeapon);
            }
            if (_candidates.Count == 0) {
                return null;
            }

            return _candidates[UnityEngine.Random.Range(0, _candidates.Count)];
        }
    }
}