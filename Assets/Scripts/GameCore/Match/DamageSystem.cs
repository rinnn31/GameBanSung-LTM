using GunGunAZ.Shared;
using GunGunAZ.GameCore.Data;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public struct ExplosionHit {
        public int PlayerSlotIdx;
        public int Damage;
        public Vector2 Knockback;
    }

    public static class DamageSystem {
        public static List<ExplosionHit> Compute(Vector2 center, float radius, int maxDamage, IReadOnlyList<PlayerIngameData> players) {
            var hits = new List<ExplosionHit>();
            if (radius <= 0f || players == null) return hits;
            for (int i = 0; i < players.Count; i++) {
                PlayerIngameData player = players[i];
                if (player == null || !player.IsAlive) continue;
                Vector2 delta = player.Position - center;
                float distance = delta.magnitude;
                if (distance >= radius) continue;
                float falloff = 1f - distance / radius;
                hits.Add(new ExplosionHit {
                    PlayerSlotIdx = player.PlayerSlotIdx,
                    Damage = Mathf.RoundToInt(maxDamage * falloff),
                    Knockback = distance > 0f ? delta / distance * (GameConfig.KnockbackForce * falloff) : Vector2.zero
                });
            }
            return hits;
        }

        public static void Apply(IReadOnlyList<ExplosionHit> hits, IReadOnlyList<PlayerIngameData> players) {
            if (hits == null || players == null) return;
            foreach (ExplosionHit hit in hits) {
                if (hit.PlayerSlotIdx < 0 || hit.PlayerSlotIdx >= players.Count) continue;
                PlayerIngameData player = players[hit.PlayerSlotIdx];
                if (player == null || !player.IsAlive) continue;
                player.Hp = Mathf.Max(0, player.Hp - hit.Damage);
                player.Velocity += hit.Knockback;
                player.NeedsReliableSync = true;
            }
        }
    }
}
