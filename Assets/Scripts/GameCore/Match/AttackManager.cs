using GunGunAZ.GameCore.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class AttackManager {
        private class HitStreak {
            public int Count;
            public float Timer;
        }

        private const float HitComboWindow = 1.5f;

        private Dictionary<uint, ServerProjectile> _projectiles = new Dictionary<uint, ServerProjectile>();
        private readonly Dictionary<string, HitStreak> _hitStreaks = new Dictionary<string, HitStreak>();
        private uint _projectileCounter = 0;
        private readonly List<uint> _removeIds = new List<uint>();
        private readonly List<string> _expiredStreaks = new List<string>();

        public event Action<ServerPlayer, Projectile, int> OnHit;
        public event Action<ServerPlayer, List<Projectile>> OnFired;
        public event Action<ServerPlayer, WeaponData> OnWeaponChanged;

        public IReadOnlyCollection<ServerProjectile> ActiveProjectiles => _projectiles.Values;

        public void EquipWeapon(ServerPlayer player, WeaponData weapon, float swapDelay, int? ammo = null) {
            player.CurrentWeapon = weapon;
            player.RemainingBullets = ammo ?? weapon.Ammo;
            player.FireCooldown = 0f;
            player.WeaponSwapTimer = swapDelay;
            OnWeaponChanged?.Invoke(player, weapon);
        }

        public WeaponData GetStarterOrDefaultWeapon() {
            WeaponList list = GameManager.Instance.WeaponDatas;

            WeaponData weapon = list.Elements.Where(w => w.StarterWeapon).FirstOrDefault();
            if (weapon == null) {
                weapon = list.Elements[0];
            }

            return weapon;
        }

        private int RegisterHit(string attackerSource) {
            if (string.IsNullOrEmpty(attackerSource)) {
                return 1;
            }

            if (_hitStreaks.TryGetValue(attackerSource, out HitStreak streak) && streak.Timer > 0f) {
                streak.Count++;
                streak.Timer = HitComboWindow;
            } else {
                streak = new HitStreak {
                    Count = 1,
                    Timer = HitComboWindow
                };
                _hitStreaks[attackerSource] = streak;
            }

            return streak.Count;
        }

        private void StepHitStreaks(float dt) {
            if (_hitStreaks.Count == 0) return;

            _expiredStreaks.Clear();
            foreach (var kvp in _hitStreaks) {
                kvp.Value.Timer -= dt;
                if (kvp.Value.Timer <= 0f) {
                    _expiredStreaks.Add(kvp.Key);
                }
            }

            foreach (string key in _expiredStreaks) {
                _hitStreaks.Remove(key);
            }
        }

        public void StepPlayer(ServerPlayer player, float dt) {
            InputState state = player.InputState;
            WeaponData currentWeapon = player.CurrentWeapon;
            player.FireCooldown = Mathf.Max(0f, player.FireCooldown - dt);
            player.WeaponSwapTimer = Mathf.Max(0f, player.WeaponSwapTimer - dt);

            if (state.FireKeyPressed) {
                player.Aiming = true;
                player.AimingTimer = 2f;
            } else {
                player.AimingTimer = Mathf.Max(0f, player.AimingTimer - dt);
                if (player.AimingTimer <= 0f) {
                    player.Aiming = false;
                }
            }

            if (state.FireKeyPressed && player.FireCooldown <= 0f && player.WeaponSwapTimer <= 0f) {
                List<Projectile> playerProjectiles = new List<Projectile>();

                float face = player.FacingRight ? 1f : -1f;


                Vector2 origin = player.Position + new Vector2(
                    face * (GameConfig.Grip.x + currentWeapon.MuzzleOffset.x),
                    GameConfig.Grip.y + currentWeapon.MuzzleOffset.y);

                int count = Mathf.Max(1, currentWeapon.ProjectileCount);
                for (int i = 0; i < count; i++) {
                    float angle = count == 1
                        ? 0f
                        : -currentWeapon.SpreadAngle * 0.5f + currentWeapon.SpreadAngle * i / (count - 1);
                    float rad = angle * Mathf.Deg2Rad;

                    ServerProjectile projectile = new ServerProjectile() {
                        Id = _projectileCounter++,
                        Position = origin,
                        Velocity = new Vector2(face * Mathf.Cos(rad), Mathf.Sin(rad)) * currentWeapon.BulletSpeed,
                        Source = player.Name,
                        Power = currentWeapon.Power,
                        MaxDistance = currentWeapon.MaxDistance,
                        Traveled = 0f,
                    };

                    playerProjectiles.Add(projectile);
                    _projectiles.Add(projectile.Id, projectile);
                }

                player.FireCooldown = currentWeapon.FireCooldown;

                player.KnockControlLockTimer = 0.12f;

                bool shouldSwapWeapon = false;
                if (player.RemainingBullets > 0) {
                    player.RemainingBullets--;

                    if (player.RemainingBullets == 0) {
                        shouldSwapWeapon = true;
                    }
                }

                OnFired?.Invoke(player, playerProjectiles);
                if (shouldSwapWeapon) {
                    EquipWeapon(player, GetStarterOrDefaultWeapon(), GameConfig.WeaponSwapDelay, -1);
                }

            }
        }

        public void StepProjectiles(float dt, IReadOnlyCollection<ServerPlayer> players) {
            StepHitStreaks(dt);
            _removeIds.Clear();

            foreach (ServerProjectile projectile in _projectiles.Values) {
                Vector2 from = projectile.Position;
                Vector2 to = from + projectile.Velocity * dt;
                Vector2 seg = to - from;
                projectile.Position = to;
                projectile.Traveled += seg.magnitude;

                ServerPlayer hitPlayer = null;
                float bestT = float.MaxValue;

                foreach (ServerPlayer victim in players) {
                    if (victim == null || !victim.IsAlive || victim.RespawnTimerLeft > 0f || victim.Name == projectile.Source) {
                        continue;
                    }

                    Vector2 min = new Vector2(victim.Position.x - GameConfig.PlayerSize.x * 0.5f, victim.Position.y);
                    Vector2 max = new Vector2(victim.Position.x + GameConfig.PlayerSize.x * 0.5f, victim.Position.y + GameConfig.PlayerSize.y);

                    if (SegmentHitsBox(from, seg, min, max, out float t) && t < bestT) {
                        bestT = t;
                        hitPlayer = victim;
                    }
                }

                if (hitPlayer != null) {
                    Vector2 dir = projectile.Velocity.normalized;
                    Vector2 kb = dir.normalized * projectile.Power;

                    hitPlayer.KnockVelX += kb.x;
                    if (kb.y > 0f) {
                        hitPlayer.Velocity = new Vector2(hitPlayer.Velocity.x, kb.y);
                        hitPlayer.IsGrounded = false;
                    }

                    hitPlayer.IsHitKnockback = true;

                    // [MỚI] Khoá phanh ngược knockback một lúc để cú bật không bị triệt tiêu ngay lập tức
                    hitPlayer.KnockControlLockTimer = GameConfig.HitBrakeLock;

                    hitPlayer.LastDamagedSource = projectile.Source;
                    hitPlayer.LastDamagedTime = Time.time;

                    // Tính hit count và truyền vào OnHit
                    int hitCount = RegisterHit(projectile.Source);
                    OnHit?.Invoke(hitPlayer, projectile, hitCount);

                    _removeIds.Add(projectile.Id);
                } else if (Mathf.Abs(projectile.Position.x) >= 100f || (projectile.MaxDistance > 0 && projectile.Traveled >= projectile.MaxDistance)) {
                    _removeIds.Add(projectile.Id);
                }
            }

            foreach (uint id in _removeIds) {
                _projectiles.Remove(id);
            }
        }

        private static bool SegmentHitsBox(Vector2 from, Vector2 seg, Vector2 min, Vector2 max, out float t) {
            t = 0f;
            float tMin = 0f;
            float tMax = 1f;

            for (int axis = 0; axis < 2; axis++) {
                float s = axis == 0 ? seg.x : seg.y;
                float f = axis == 0 ? from.x : from.y;
                float mn = axis == 0 ? min.x : min.y;
                float mx = axis == 0 ? max.x : max.y;

                if (Mathf.Abs(s) < 1e-6f) {
                    if (f < mn || f > mx) {
                        return false;
                    }
                } else {
                    float t1 = (mn - f) / s;
                    float t2 = (mx - f) / s;
                    if (t1 > t2) {
                        float tmp = t1;
                        t1 = t2;
                        t2 = tmp;
                    }
                    tMin = Mathf.Max(tMin, t1);
                    tMax = Mathf.Min(tMax, t2);
                    if (tMin > tMax) {
                        return false;
                    }
                }
            }

            t = tMin;
            return true;
        }
    }
}