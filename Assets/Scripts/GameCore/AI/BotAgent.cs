using System;
using System.Collections.Generic;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;

namespace GunGunAZ.GameCore.AI {
    public class BotAgent : Agent {
        private const int ObservationSize = 69;

        private const float StepPenalty = -0.00001f;
        private const float DeathPenalty = -0.2f;
        private const float EnemyDeathReward = 0.2f;
        private const float KillBonus = 0.1f;

        private const float HitReward = 0.02f;
        private const float HitStreakReward = 0.003f;
        private const float HitPowerReward = 0.01f;
        private const float HitTowardLedgeReward = 0.015f;
        private const float LedgeKnockRange = 2.5f;

        private const float CrateReward = 0.06f;
        private const float CrateRewardNoNeed = 0.01f;

        private const float MineThrowCost = -0.003f;
        private const float MineAimBonus = 0.006f;
        private const float MineSelfRiskPenalty = -0.004f;
        private const float MineHitReward = 0.03f;
        private const float MineHitFalloffReward = 0.03f;
        private const float MineSelfHitPenalty = -0.01f;

        private const float LedgeScan = 5f;
        private const float ThreatHorizon = 1.5f;

        private MatchController _match;
        private string _botName;
        private bool _prevJumpPressed;
        private bool _prevMinePressed;
        private bool _needWeapon;

        private int _maxLives = 5;
        private Func<string, int> _livesLeftProvider;

        private int _obsCount;
        private bool _obsChecked;

        private readonly Dictionary<string, float> _rewardParts = new Dictionary<string, float>();

        public bool isTraining = false;

        public string BotName => _botName;

        public void SetLivesInfo(int maxLives, Func<string, int> livesLeftProvider) {
            _maxLives = Mathf.Max(1, maxLives);
            _livesLeftProvider = livesLeftProvider;
        }

        public void BindMatch(MatchController match, string botName) {
            UnbindMatch();
            _match = match;
            _botName = botName;
            _prevJumpPressed = false;
            _prevMinePressed = false;
            _needWeapon = true;

            if (_match != null) {
                _match.PlayerRespawned += OnPlayerRespawned;
                if (isTraining) {
                    _match.PlayerHitDetailed += OnPlayerHitDetailed;
                    _match.PlayerDied += OnPlayerDied;
                    _match.CrateCollected += OnCrateCollected;
                    _match.MineHit += OnMineHit;
                }
            }
        }

        public void UnbindMatch() {
            if (_match != null) {
                _match.PlayerRespawned -= OnPlayerRespawned;
                if (isTraining) {
                    _match.PlayerHitDetailed -= OnPlayerHitDetailed;
                    _match.PlayerDied -= OnPlayerDied;
                    _match.CrateCollected -= OnCrateCollected;
                    _match.MineHit -= OnMineHit;
                }
                _match = null;
            }
        }

        private void Give(string part, float value) {
            if (!isTraining) return;

            AddReward(value);
            _rewardParts.TryGetValue(part, out float sum);
            _rewardParts[part] = sum + value;
        }

        private void FlushRewardStats() {
            foreach (var kv in _rewardParts) {
                Academy.Instance.StatsRecorder.Add("Reward/" + kv.Key, kv.Value);
            }
            _rewardParts.Clear();
        }

        // Kết thúc episode với kết quả (+1 thắng, -1 thua, 0 hòa) và đảm bảo dấu reward bước cuối khớp kết quả để ML-Agents tính ELO.
        public void FinishEpisode(float result) {
            FlushRewardStats();
            if (Mathf.Approximately(result, 0f)) {
                SetReward(0f);
            } else {
                AddReward(result);
            }
            EndEpisode();
        }

        private void OnDestroy() {
            UnbindMatch();
        }

        public override void OnEpisodeBegin() {
            _prevJumpPressed = false;
            _prevMinePressed = false;
            _needWeapon = true;
            _rewardParts.Clear();
        }

        private void Obs(VectorSensor s, float v) {
            s.AddObservation(v);
            _obsCount++;
        }

        private void Obs(VectorSensor s, bool b) {
            Obs(s, b ? 1f : 0f);
        }

        private void Zeros(VectorSensor s, int n) {
            for (int i = 0; i < n; i++) Obs(s, 0f);
        }

        private static float C(float v) {
            return Mathf.Clamp(v, -1f, 1f);
        }

        private bool TryGetMe(out ServerPlayer me) {
            me = null;
            if (_match == null || string.IsNullOrEmpty(_botName)) return false;
            return _match.Players.TryGetValue(_botName, out me);
        }

        public override void CollectObservations(VectorSensor sensor) {
            _obsCount = 0;

            if (!TryGetMe(out ServerPlayer me)) {
                Zeros(sensor, ObservationSize);
                return;
            }

            WalkMask mask = _match.Mask;
            float invW = 1f / Mathf.Max(1f, mask.HalfWidth);
            float invH = 1f / Mathf.Max(1f, mask.HalfHeight);
            WeaponData weapon = me.CurrentWeapon;

            // Bản thân (12)
            Obs(sensor, C(me.Position.x * invW));
            Obs(sensor, C(me.Position.y * invH));
            Obs(sensor, C(me.Velocity.x / 20f));
            Obs(sensor, C(me.Velocity.y / 20f));
            Obs(sensor, C(me.KnockVelX / 20f));
            Obs(sensor, me.FacingRight ? 1f : -1f);
            Obs(sensor, me.IsGrounded);
            Obs(sensor, me.JumpsLeft / (float)Mathf.Max(1, GameConfig.MaxJump));
            Obs(sensor, me.FireCooldown <= 0f);
            Obs(sensor, me.WeaponSwapTimer <= 0f);
            Obs(sensor, me.RemainingBullets < 0 ? 1f : Mathf.Clamp01(me.RemainingBullets / 30f));
            Obs(sensor, me.RemainingMines / (float)Mathf.Max(1, GameConfig.StartMines));

            // Súng hiện tại (7)
            if (weapon != null) {
                Obs(sensor, weapon.StarterWeapon);
                Obs(sensor, Mathf.Clamp01(weapon.FireCooldown / 2f));
                Obs(sensor, Mathf.Clamp01(weapon.BulletSpeed / 50f));
                Obs(sensor, Mathf.Clamp01(weapon.Power / 30f));
                Obs(sensor, WeaponRange01(weapon, invW));
                Obs(sensor, Mathf.Clamp01(weapon.ProjectileCount / 10f));
                Obs(sensor, Mathf.Clamp01(weapon.SpreadAngle / 90f));
            } else {
                Zeros(sensor, 7);
            }

            // Địa hình quanh chân & bục nhảy tới được (7)
            Obs(sensor, LedgeDistance(mask, me, -1f) / LedgeScan);
            Obs(sensor, LedgeDistance(mask, me, 1f) / LedgeScan);
            Obs(sensor, HasJumpablePlatform(mask, me.Position, -1.8f));
            Obs(sensor, HasJumpablePlatform(mask, me.Position, 1.8f));
            Obs(sensor, HasJumpablePlatform(mask, me.Position, -3.5f));
            Obs(sensor, HasJumpablePlatform(mask, me.Position, 3.5f));
            Obs(sensor, mask.HasSurfaceBelow(me.Position));

            // Hướng tới bục gần nhất khác bục đang đứng (2)
            if (TryFindOtherLand(mask, me.Position, out Vector2 landTarget)) {
                Vector2 d = landTarget - me.Position;
                Obs(sensor, C(d.x * invW));
                Obs(sensor, C(d.y * invH));
            } else {
                Zeros(sensor, 2);
            }

            // Đối thủ gần nhất (15)
            ServerPlayer enemy = FindNearestEnemy(me);
            if (enemy != null) {
                Vector2 d = enemy.Position - me.Position;
                WeaponData ew = enemy.CurrentWeapon;
                Obs(sensor, 1f);
                Obs(sensor, C(d.x * invW));
                Obs(sensor, C(d.y * invH));
                Obs(sensor, C(enemy.Velocity.x / 20f));
                Obs(sensor, C(enemy.Velocity.y / 20f));
                Obs(sensor, enemy.FacingRight ? 1f : -1f);
                Obs(sensor, enemy.IsGrounded);
                Obs(sensor, C(enemy.KnockVelX / 20f));
                Obs(sensor, enemy.FireCooldown <= 0f && enemy.WeaponSwapTimer <= 0f);
                Obs(sensor, WeaponRange01(ew, invW));
                Obs(sensor, ew != null ? Mathf.Clamp01(ew.Power / 30f) : 0f);
                Obs(sensor, LedgeDistance(mask, enemy, -1f) / LedgeScan);
                Obs(sensor, LedgeDistance(mask, enemy, 1f) / LedgeScan);
                Obs(sensor, enemy.RemainingMines > 0);
                Obs(sensor, CanHitNow(me, enemy, weapon));
            } else {
                Zeros(sensor, 15);
            }

            // Hòm vũ khí gần nhất (4)
            Crate crate = FindNearestCrate(me.Position);
            if (crate != null) {
                Vector2 d = crate.Position - me.Position;
                Obs(sensor, 1f);
                Obs(sensor, C(d.x * invW));
                Obs(sensor, C(d.y * invH));
                Obs(sensor, crate.Landed);
            } else {
                Zeros(sensor, 4);
            }

            // Mìn gần nhất theo điểm nổ: của mình (5) + của địch (5)
            ObserveMine(sensor, me, FindNearestMine(me.Position, true));
            ObserveMine(sensor, me, FindNearestMine(me.Position, false));

            // Đạn địch nguy hiểm nhất (6)
            ServerProjectile threat = FindMostThreatProjectile(me, out float timeToHit);
            if (threat != null) {
                Vector2 d = threat.Position - me.Position;
                Obs(sensor, 1f);
                Obs(sensor, C(d.x * invW));
                Obs(sensor, C(d.y * invH));
                Obs(sensor, C(threat.Velocity.x / 50f));
                Obs(sensor, C(threat.Velocity.y / 50f));
                Obs(sensor, Mathf.Clamp01(timeToHit / ThreatHorizon));
            } else {
                Zeros(sensor, 6);
            }

            // Dự đoán điểm rơi nếu ném mìn ngay lúc này (4)
            if (me.IsAlive && me.RemainingMines > 0) {
                Vector2 land = _match.PredictMineLanding(_botName, me.FacingRight);
                float radius = Mathf.Max(0.1f, GameConfig.MineBlastRadius);
                if (enemy != null) {
                    Vector2 de = enemy.Position - land;
                    float scale = 1f / (radius * 2f);
                    Obs(sensor, C(de.x * scale));
                    Obs(sensor, C(de.y * scale));
                    Obs(sensor, de.magnitude <= radius);
                } else {
                    Zeros(sensor, 3);
                }
                Obs(sensor, Vector2.Distance(land, me.Position) <= radius);
            } else {
                Zeros(sensor, 4);
            }

            // Tỷ lệ số mạng còn lại (2)
            Obs(sensor, LivesFraction(_botName));
            Obs(sensor, MinEnemyLivesFraction(me));

            VerifyObsCount();
        }

        private void VerifyObsCount() {
            if (_obsChecked) return;
            _obsChecked = true;
            if (_obsCount != ObservationSize) {
                Debug.LogError("Kích thước quan sát không khớp: " + _obsCount + " (dự kiến: " + ObservationSize + ")");
            }
        }

        private void ObserveMine(VectorSensor sensor, ServerPlayer me, Mine mine) {
            if (mine == null) {
                Zeros(sensor, 5);
                return;
            }

            Vector2 d = mine.LandPosition - me.Position;
            float radius = Mathf.Max(0.1f, GameConfig.MineBlastRadius);
            float scale = 1f / (radius * 2f);
            Obs(sensor, 1f);
            Obs(sensor, C(d.x * scale));
            Obs(sensor, C(d.y * scale));
            Obs(sensor, Mathf.Clamp01(1f - mine.ElapsedTime / Mathf.Max(0.1f, mine.FuseDuration)));
            Obs(sensor, d.magnitude <= radius);
        }

        public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask) {
            if (!TryGetMe(out ServerPlayer me) || !me.IsAlive) return;

            if (!me.IsGrounded && me.JumpsLeft <= 0) {
                actionMask.SetActionEnabled(1, 1, false);
            }
            if (!me.IsGrounded || !_match.Mask.HasSurfaceBelow(me.Position)) {
                actionMask.SetActionEnabled(1, 2, false);
            }
            if (me.WeaponSwapTimer > 0f) {
                actionMask.SetActionEnabled(2, 1, false);
            }
            if (me.RemainingMines <= 0) {
                actionMask.SetActionEnabled(3, 1, false);
            }
        }

        public override void OnActionReceived(ActionBuffers actions) {
            if (!TryGetMe(out ServerPlayer me)) return;

            if (!me.IsAlive) {
                _prevJumpPressed = false;
                _prevMinePressed = false;
                return;
            }

            _needWeapon = me.CurrentWeapon == null
                || me.CurrentWeapon.StarterWeapon
                || (me.RemainingBullets >= 0 && me.RemainingBullets <= 3);

            var discrete = actions.DiscreteActions;
            int moveAct = discrete[0];
            int vertAct = discrete[1];
            int fireAct = discrete[2];
            int mineAct = discrete[3];

            bool wantJump = vertAct == 1;
            bool wantMine = mineAct == 1;

            bool jumpPulse = wantJump && !_prevJumpPressed;
            bool minePulse = wantMine && !_prevMinePressed;
            _prevJumpPressed = wantJump;
            _prevMinePressed = wantMine;

            bool willThrowMine = minePulse && me.RemainingMines > 0;

            // Shaping khi ném mìn dựa trên điểm rơi dự đoán theo hướng nhìn mới
            if (willThrowMine) {
                bool faceRight = moveAct == 2 ? true : (moveAct == 1 ? false : me.FacingRight);
                Vector2 land = _match.PredictMineLanding(_botName, faceRight);
                float radius = GameConfig.MineBlastRadius;
                float shaping = MineThrowCost;

                ServerPlayer enemy = FindNearestEnemy(me);
                if (enemy != null && Vector2.Distance(land, enemy.Position) <= radius) shaping += MineAimBonus;
                if (Vector2.Distance(land, me.Position) <= radius) shaping += MineSelfRiskPenalty;
                Give("MineThrow", shaping);
            }

            InputState state = new InputState {
                LeftKeyPressed = moveAct == 1,
                RightKeyPressed = moveAct == 2,
                JumpKeyPressed = jumpPulse,
                DownKeyPressed = vertAct == 2,
                FireKeyPressed = fireAct == 1,
                MineKeyPressed = minePulse
            };

            _match.HandlePlayerInput(_botName, state);
            Give("Step", StepPenalty);
        }

        public override void Heuristic(in ActionBuffers actionsOut) {
            var discrete = actionsOut.DiscreteActions;
            discrete[0] = Input.GetKey(KeyCode.A) ? 1 : (Input.GetKey(KeyCode.D) ? 2 : 0);
            discrete[1] = Input.GetKey(KeyCode.W) ? 1 : (Input.GetKey(KeyCode.S) ? 2 : 0);
            discrete[2] = Input.GetKey(KeyCode.J) ? 1 : 0;
            discrete[3] = Input.GetKey(KeyCode.K) ? 1 : 0;
        }

        private void OnPlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            if (playerName == _botName) {
                _prevJumpPressed = false;
                _prevMinePressed = false;
            }
        }

        private void OnPlayerDied(string victimName, string killerName, int remainingLives) {
            if (victimName == _botName) {
                Give("Death", DeathPenalty);
            } else {
                Give("EnemyDeath", EnemyDeathReward);
                if (killerName == _botName) {
                    Give("Kill", KillBonus);
                }
            }
        }

        private void OnCrateCollected(uint crateId, string collectorName) {
            if (collectorName == _botName) {
                Give("Crate", _needWeapon ? CrateReward : CrateRewardNoNeed);
            }
        }

        private void OnPlayerHitDetailed(string victimName, string attackerName, Vector2 projectileVelocity, float power, int hitStreak) {
            if (_match == null || victimName == attackerName) return;

            bool iAttack = attackerName == _botName;
            bool iAmHit = victimName == _botName;
            if (!iAttack && !iAmHit) return;

            float r = HitReward
                + Mathf.Min(hitStreak, 5) * HitStreakReward
                + Mathf.Clamp01(power / 30f) * HitPowerReward;

            if (_match.Players.TryGetValue(victimName, out ServerPlayer victim) && victim.IsAlive && victim.IsGrounded) {
                float dirX = projectileVelocity.x >= 0f ? 1f : -1f;
                if (LedgeDistance(_match.Mask, victim, dirX) <= LedgeKnockRange) r += HitTowardLedgeReward;
            }

            if (iAttack) {
                Give("HitDealt", r);
            } else {
                Give("HitTaken", -r);
            }
        }

        private void OnMineHit(string victimName, string ownerName, float falloff) {
            float r = MineHitReward + MineHitFalloffReward * Mathf.Clamp01(falloff);
            if (victimName == ownerName) {
                if (ownerName == _botName) Give("MineSelf", MineSelfHitPenalty);
            } else if (ownerName == _botName) {
                Give("MineHitDealt", r);
            } else if (victimName == _botName) {
                Give("MineHitTaken", -r);
            }
        }

        private float LivesFraction(string playerName) {
            if (_livesLeftProvider == null) return 1f;
            return Mathf.Clamp01(_livesLeftProvider(playerName) / (float)_maxLives);
        }

        private float MinEnemyLivesFraction(ServerPlayer me) {
            float best = 1f;
            bool found = false;
            foreach (var kvp in _match.Players) {
                if (kvp.Value == me) continue;
                float f = LivesFraction(kvp.Key);
                if (!found || f < best) {
                    best = f;
                    found = true;
                }
            }
            return found ? best : 0f;
        }

        private static float WeaponRange01(WeaponData w, float invW) {
            if (w == null) return 0f;
            if (w.MaxDistance <= 0f) return 1f;
            return Mathf.Clamp01(w.MaxDistance * invW);
        }

        private float LedgeDistance(WalkMask mask, ServerPlayer p, float dirX) {
            if (!p.IsGrounded) return LedgeScan;

            const float step = 0.25f;
            float probeY = p.Position.y - 0.5f / GameConfig.PixelsPerUnit;
            for (float d = step; d <= LedgeScan; d += step) {
                if (!mask.IsSolidAt(p.Position.x + dirX * d, probeY)) {
                    return d;
                }
            }
            return LedgeScan;
        }

        private bool HasJumpablePlatform(WalkMask mask, Vector2 pos, float offsetX) {
            return mask.FindSurface(pos.x + offsetX, pos.y + 0.5f, pos.y + 3.5f, out _);
        }

        private bool TryFindOtherLand(WalkMask mask, Vector2 pos, out Vector2 target) {
            target = Vector2.zero;
            if (mask.Lands == null) return false;

            float bestSqr = float.MaxValue;
            bool found = false;
            foreach (Land land in mask.Lands) {
                float x = Mathf.Clamp(pos.x, land.MinX, land.MaxX);
                bool standingOn = Mathf.Abs(pos.x - x) < 0.01f && Mathf.Abs(pos.y - land.Y) < 0.3f;
                if (standingOn) continue;

                Vector2 p = new Vector2(x, land.Y);
                float sqr = (p - pos).sqrMagnitude;
                if (sqr < bestSqr) {
                    bestSqr = sqr;
                    target = p;
                    found = true;
                }
            }
            return found;
        }

        private bool CanHitNow(ServerPlayer me, ServerPlayer enemy, WeaponData weapon) {
            Vector2 d = enemy.Position - me.Position;
            bool facing = (d.x >= 0f) == me.FacingRight;
            bool aligned = Mathf.Abs(d.y) <= GameConfig.PlayerSize.y * 0.8f;
            bool inRange = weapon == null || weapon.MaxDistance <= 0f || Mathf.Abs(d.x) <= weapon.MaxDistance;
            return facing && aligned && inRange;
        }

        private ServerPlayer FindNearestEnemy(ServerPlayer me) {
            ServerPlayer best = null;
            float bestSqr = float.MaxValue;
            foreach (var kvp in _match.Players) {
                ServerPlayer p = kvp.Value;
                if (p == me || !p.IsAlive) continue;
                float sqr = (p.Position - me.Position).sqrMagnitude;
                if (sqr < bestSqr) {
                    bestSqr = sqr;
                    best = p;
                }
            }
            return best;
        }

        private Crate FindNearestCrate(Vector2 pos) {
            Crate best = null;
            float bestSqr = float.MaxValue;
            IReadOnlyList<Crate> crates = _match.ActiveCrates;
            for (int i = 0; i < crates.Count; i++) {
                float sqr = (crates[i].Position - pos).sqrMagnitude;
                if (sqr < bestSqr) {
                    bestSqr = sqr;
                    best = crates[i];
                }
            }
            return best;
        }

        private Mine FindNearestMine(Vector2 pos, bool own) {
            Mine best = null;
            float bestSqr = float.MaxValue;
            IReadOnlyList<Mine> mines = _match.ActiveMines;
            for (int i = 0; i < mines.Count; i++) {
                bool isOwn = mines[i].OwnerName == _botName;
                if (isOwn != own) continue;

                float sqr = (mines[i].LandPosition - pos).sqrMagnitude;
                if (sqr < bestSqr) {
                    bestSqr = sqr;
                    best = mines[i];
                }
            }
            return best;
        }

        // Tìm viên đạn địch sẽ trúng mình sớm nhất trong khoảng ThreatHorizon.
        private ServerProjectile FindMostThreatProjectile(ServerPlayer me, out float timeToHit) {
            ServerProjectile best = null;
            timeToHit = float.MaxValue;

            Vector2 center = me.Position + new Vector2(0f, GameConfig.PlayerSize.y * 0.5f);
            float halfX = GameConfig.PlayerSize.x * 0.5f + 0.15f;
            float halfY = GameConfig.PlayerSize.y * 0.5f + 0.15f;

            foreach (ServerProjectile proj in _match.ActiveProjectiles) {
                if (proj.Source == me.Name) continue;

                float speedSqr = proj.Velocity.sqrMagnitude;
                if (speedSqr < 1e-4f) continue;

                float t = Vector2.Dot(center - proj.Position, proj.Velocity) / speedSqr;
                if (t < 0f || t > ThreatHorizon) continue;

                if (proj.MaxDistance > 0f && proj.Traveled + Mathf.Sqrt(speedSqr) * t > proj.MaxDistance) continue;

                Vector2 closest = proj.Position + proj.Velocity * t;
                if (Mathf.Abs(closest.x - center.x) > halfX || Mathf.Abs(closest.y - center.y) > halfY) continue;

                if (t < timeToHit) {
                    timeToHit = t;
                    best = proj;
                }
            }

            if (best == null) timeToHit = 0f;
            return best;
        }
    }
}