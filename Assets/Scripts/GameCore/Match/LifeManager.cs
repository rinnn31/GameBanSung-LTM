using GunGunAZ.GameCore.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class LifeManager {
        private readonly Bounds _mapBounds;
        private readonly WalkMask _mask;
        private readonly List<Land> _validLands = new List<Land>();

        public event Action<ServerPlayer> PlayerDied;
        public event Action<ServerPlayer, Vector2> PlayerRespawned;

        public LifeManager(Bounds mapBounds, WalkMask mask) {
            _mapBounds = mapBounds;
            _mask = mask;
            CacheValidLands();
        }

        private void CacheValidLands() {
            _validLands.Clear();
            if (_mask == null || _mask.Lands == null) return;

            float minWidth = GameConfig.PlayerSize.x;
            foreach (Land land in _mask.Lands) {
                if (land.Width >= minWidth) {
                    _validLands.Add(land);
                }
            }

            if (_validLands.Count == 0) {
                _validLands.AddRange(_mask.Lands);
            }
        }

        public void Step(ServerPlayer player, float dt) {
            if (player == null) return;

            if (!player.IsAlive && player.RemainingLives > 0) {
                player.RespawnTimerLeft = Mathf.Max(0, player.RespawnTimerLeft - dt);
                if (player.RespawnTimerLeft == 0) {
                    Vector2 spawnPos = GetSafeSpawnPosition();

                    player.LastDamagedSource = null;
                    player.IsAlive = true;
                    PlayerRespawned?.Invoke(player, spawnPos);

                    return;
                }
            }

            if (player.IsAlive) {
                if (Time.time - player.LastDamagedTime > GameConfig.InvulnerabilityTime) {
                    player.LastDamagedSource = null;
                }

                if (player.Position.y < _mapBounds.min.y * 3f) {
                    player.RespawnTimerLeft = GameConfig.RespawnTime;
                    player.IsAlive = false;
                    player.RemainingLives--;

                    PlayerDied?.Invoke(player);
                }
            }
        }

        private Vector2 GetSafeSpawnPosition() {
            float spawnY = _mapBounds.max.y + 5f;

            if (_validLands.Count > 0) {
                Land land = _validLands[UnityEngine.Random.Range(0, _validLands.Count)];
                float halfPlayerWidth = GameConfig.PlayerSize.x * 0.5f;

                float minX = land.MinX + halfPlayerWidth;
                float maxX = land.MaxX - halfPlayerWidth;
                float spawnX = (minX <= maxX)
                    ? UnityEngine.Random.Range(minX, maxX)
                    : land.CenterX;

                // Đảm bảo luôn cao hơn bệ đứng được chọn để nhân vật rơi từ trên xuống
                spawnY = Mathf.Max(spawnY, land.Y + 1.5f);
                return new Vector2(spawnX, spawnY);
            }

            // Fallback nếu map không có dữ liệu Land
            float fallbackX = UnityEngine.Random.Range(_mapBounds.min.x, _mapBounds.max.x);
            return new Vector2(fallbackX, spawnY);
        }
    }
}