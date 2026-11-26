using GunGunAZ.GameCore.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class MineManager {
        public event Action<Mine> OnMineSpawned;
        public event Action<uint> OnMineExploded;

        private readonly WalkMask _mask;
        private readonly Bounds _mapBounds;
        private readonly List<Mine> _mines = new List<Mine>();
        private uint _nextMineId = 1;

        public MineManager(WalkMask mask, Bounds mapBounds) {
            _mask = mask;
            _mapBounds = mapBounds;
        }

        public void TryThrowMine(ServerPlayer player) {
            if (!player.IsAlive || player.RemainingMines <= 0) return;

            player.RemainingMines--;
            float dir = player.FacingRight ? 1f : -1f;

            Vector2 startPos = player.Position + new Vector2(dir * 0.2f, 0.22f);
            Vector2 startVel = new Vector2(
                dir * GameConfig.MineThrowSpeedX + player.MoveVelX * 0.2f,
                GameConfig.MineThrowSpeedY
            );

            SimulateTrajectory(startPos, startVel, out Vector2 landPos, out float landTime);

            Mine mine = new Mine {
                Id = _nextMineId++,
                OwnerName = player.Name,
                Position = startPos,
                Velocity = startVel,
                LandPosition = landPos,
                LandTime = landTime,
                ElapsedTime = 0f,
                FuseDuration = GameConfig.MineFuseDuration
            };

            _mines.Add(mine);
            OnMineSpawned?.Invoke(mine);
        }

        private void SimulateTrajectory(Vector2 startPos, Vector2 startVel, out Vector2 landPos, out float landTime) {
            const float simDt = 1f / 60f;
            Vector2 pos = startPos;
            Vector2 vel = startVel;
            float time = 0f;

            while (time < GameConfig.MineFuseDuration) {
                time += simDt;
                Vector2 prevPos = pos;

                vel.y -= GameConfig.MineGravity * simDt;
                Vector2 nextPos = prevPos + vel * simDt;

                if (vel.y <= 0f && _mask.FindSurface(nextPos.x, nextPos.y, prevPos.y, out float top)) {
                    pos = new Vector2(nextPos.x, top);
                    if (Mathf.Abs(vel.y) > GameConfig.MineBounceMinVelocity) {
                        vel.y = -vel.y * GameConfig.MineBounceDamping;
                        vel.x *= GameConfig.MineGroundSlideDamping;
                    } else {
                        landPos = pos;
                        landTime = time;
                        return;
                    }
                } else {
                    pos = nextPos;
                }

                if (pos.y < _mapBounds.min.y) {
                    landPos = pos;
                    landTime = GameConfig.MineFuseDuration + 1f;
                    return;
                }
            }

            landPos = pos;
            landTime = GameConfig.MineFuseDuration;
        }

        public void Step(float dt, IEnumerable<ServerPlayer> players) {
            for (int i = _mines.Count - 1; i >= 0; i--) {
                Mine mine = _mines[i];
                mine.ElapsedTime += dt;

                if (mine.ElapsedTime >= mine.LandTime) {
                    mine.Position = mine.LandPosition;
                    mine.Velocity = Vector2.zero;
                } else if (mine.Velocity != Vector2.zero) {
                    Vector2 prevPos = mine.Position;
                    mine.Velocity.y -= GameConfig.MineGravity * dt;
                    Vector2 nextPos = prevPos + mine.Velocity * dt;

                    if (mine.Velocity.y <= 0f && _mask.FindSurface(nextPos.x, nextPos.y, prevPos.y, out float top)) {
                        mine.Position = new Vector2(nextPos.x, top);
                        if (Mathf.Abs(mine.Velocity.y) > GameConfig.MineBounceMinVelocity) {
                            mine.Velocity.y = -mine.Velocity.y * GameConfig.MineBounceDamping;
                            mine.Velocity.x *= GameConfig.MineGroundSlideDamping;
                        } else {
                            mine.Velocity = Vector2.zero;
                        }
                    } else {
                        mine.Position = nextPos;
                    }
                }

                if (mine.Position.y < _mapBounds.min.y) {
                    _mines.RemoveAt(i);
                    continue;
                }

                if (mine.ElapsedTime >= mine.FuseDuration) {
                    Explode(mine, players);
                    _mines.RemoveAt(i);
                }
            }
        }

        private void Explode(Mine mine, IEnumerable<ServerPlayer> players) {
            foreach (ServerPlayer p in players) {
                if (!p.IsAlive) continue;

                Vector2 diff = p.Position - mine.Position;
                float dist = diff.magnitude;
                if (dist > GameConfig.MineBlastRadius) continue;

                float falloff = Mathf.Clamp01(1f - (dist / GameConfig.MineBlastRadius) * 0.75f);
                float dirX = Mathf.Abs(diff.x) < 0.05f ? (p.FacingRight ? -1f : 1f) : Mathf.Sign(diff.x);

                p.KnockVelX += dirX * GameConfig.MineMaxKnockbackX * falloff;
                p.Velocity.y = Mathf.Max(p.Velocity.y, GameConfig.MineMaxKnockbackY * falloff);
                p.IsGrounded = false;
                p.IsHitKnockback = true;
                p.LastDamagedSource = mine.OwnerName;
            }

            OnMineExploded?.Invoke(mine.Id);
        }
    }
}