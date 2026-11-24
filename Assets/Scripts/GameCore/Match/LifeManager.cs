using GunGunAZ.GameCore.Data;
using System;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class LifeManager {
        private readonly Bounds _mapBounds;
        public event Action<ServerPlayer> PlayerDied;
        public event Action<ServerPlayer, Vector2> PlayerRespawned;

        public LifeManager(Bounds mapBounds) {
            _mapBounds = mapBounds;
        }

        public void Step(ServerPlayer player, float dt) {
            if (player == null) return;

            if (!player.IsAlive && player.RemainingLives > 0) {
                player.RespawnTimerLeft = Mathf.Max(0, player.RespawnTimerLeft - dt);
                if (player.RespawnTimerLeft == 0) {
                    float spawnX = UnityEngine.Random.Range(_mapBounds.min.x, _mapBounds.max.x);
                    float spawnY = _mapBounds.max.y * 5f;

                    player.LastDamagedSource = null;
                    player.IsAlive = true;
                    PlayerRespawned?.Invoke(player, new Vector2(spawnX, spawnY));

                    return;
                }
            }

            if (player.IsAlive) {
                if (player.Position.y < _mapBounds.min.y * 1.5f) {
                    player.RespawnTimerLeft = GameConfig.RespawnTime;
                    player.IsAlive = false;
                    player.RemainingLives--;

                    PlayerDied?.Invoke(player);
                }
            }
        }
    }
}
