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
        private const float KillBonus = 0.25f;

        private const float HitReward = 0.007f;
        private const float HitStreakReward = 0.001f;
        private const float HitPowerReward = 0.004f;
        private const float HitTowardLedgeReward = 0.008f;
        private const float LedgeKnockRange = 2.5f;

        private const float CrateReward = 0.35f;
        private const float CrateRewardNoNeed = 0f;

        // Nhảy
        private const float JumpPenalty = -0.0005f;
        private const float DodgeMinTime = 0.10f;
        private const float DodgeMaxTime = 0.45f;

        // Mìn
        private const float MineThrowCost = -0.003f;
        private const float MineAimBonus = 0.008f;
        private const float MineWastedPenalty = -0.01f;
        private const float MineSelfRiskPenalty = -0.004f;
        private const float MineHitReward = 0.015f;
        private const float MineHitFalloffReward = 0.015f;
        private const float MineSelfHitPenalty = -0.01f;
        private const float MineMinInterval = 1.5f;
        private const float MineMaskRadiusMul = 1.6f;

        // Bắn
        private const float WastedShotPenalty = -0.003f;
        private const float FireAlignMargin = 0.12f;

        // Shaping dựa trên thế năng (tổng thưởng bị chặn, không farm được)
        private const float PotentialScaleEnemy = 0.01f;
        private const float PotentialScaleCrate = 0.04f;
        private const float PotentialWeightX = 0.3f;
        private const float PotentialWeightY = 1.0f;
        private const float PotentialCrateWeightX = 0.8f;
        private const float PotentialMaxStep = 0.6f;
        // Giữ khoảng cách giao tranh (chống lao vào mặt nhau)
        private const float PreferredRange = 2.5f;
        private const float TooClosePenalty = -0.0004f;
        private const float TooCloseX = 0.8f;
        private const float TooCloseSameFloorY = 0.4f;

        private const float LedgeScan = 5f;
        private const float DropScan = 6f;
        private const float ThreatHorizon = 1.5f;
        private const float JumpSideReach = 1.4f;

        private static float JumpReach =>
            GameConfig.MaxJump * GameConfig.JumpVelocity * GameConfig.JumpVelocity / (2f * GameConfig.Gravity) * 0.9f;

        private static readonly string[] AllRewardParts = {
            "Step", "Death", "EnemyDeath", "Kill",
            "HitDealt", "HitTaken", "Crate",
            "MineThrow", "MineHitDealt", "MineHitTaken", "MineSelf",
            "WastedShot", "Jump", "TooClose",
            "EnemyApproach", "CrateApproach"
        };

        private static readonly string[] AllBehaviorCounts = {
            "Steps",        // số bước ra quyết định
            "JumpPulse",    // số lần nhấn nhảy (cạnh lên)
            "DodgeJump",    // số lần nhảy trong cửa sổ né đạn
            "FirePress",    // số bước giữ nút bắn
            "MinePulse",    // số lần nhấn ném mìn
            "InRangeSteps"  // số bước có thể bắn trúng một địch (đo mức độ giữ tầm giao tranh)
        };

        private MatchController _match;
        private string _botName;
        private bool _prevJumpPressed;
        private bool _prevMinePressed;
        private bool _needWeapon;

        private float _lastMineTime = -999f;
        private float _prevDist;
        private bool _hasPrevDist;
        private string _prevTargetKey;

        private int _maxLives = 5;
        private Func<string, int> _livesLeftProvider;

        private int _obsCount;
        private bool _obsChecked;

        private readonly Dictionary<string, float> _rewardParts = new Dictionary<string, float>();
        private readonly Dictionary<string, int> _rewardCounts = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _behaviorCounts = new Dictionary<string, int>();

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
            ResetRuntimeState();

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

        private void ResetRuntimeState() {
            _prevJumpPressed = false;
            _prevMinePressed = false;
            _needWeapon = true;
            _lastMineTime = Time.time; // chưa cho ném mìn ngay đầu trận / ngay khi hồi sinh
            _hasPrevDist = false;
            _prevTargetKey = null;
        }

        // Trao reward + ghi cả tổng reward lẫn số lần trao.
        private void Give(string part, float value) {
            if (!isTraining) return;

            AddReward(value);
            _rewardParts.TryGetValue(part, out float sum);
            _rewardParts[part] = sum + value;
            _rewardCounts.TryGetValue(part, out int cnt);
            _rewardCounts[part] = cnt + 1;
        }

        // Đếm hành vi, không liên quan reward.
        private void Count(string name) {
            if (!isTraining) return;
            _behaviorCounts.TryGetValue(name, out int cnt);
            _behaviorCounts[name] = cnt + 1;
        }

        private void FlushRewardStats() {
            if (!isTraining) return;

            var recorder = Academy.Instance.StatsRecorder;

            // Ghi đủ toàn bộ khoá chuẩn (giá trị 0 nếu không xảy ra) để trung bình giữa các lần train so sánh được.
            for (int i = 0; i < AllRewardParts.Length; i++) {
                string key = AllRewardParts[i];
                _rewardParts.TryGetValue(key, out float sum);
                _rewardCounts.TryGetValue(key, out int cnt);
                recorder.Add("Reward/" + key, sum);
                recorder.Add("Count/" + key, cnt);
            }

            // Các khoá phát sinh ngoài danh sách chuẩn (nếu sau này thêm Give mới)
            foreach (var kv in _rewardParts) {
                if (Array.IndexOf(AllRewardParts, kv.Key) >= 0) continue;
                recorder.Add("Reward/" + kv.Key, kv.Value);
                _rewardCounts.TryGetValue(kv.Key, out int cnt);
                recorder.Add("Count/" + kv.Key, cnt);
            }

            for (int i = 0; i < AllBehaviorCounts.Length; i++) {
                string key = AllBehaviorCounts[i];
                _behaviorCounts.TryGetValue(key, out int cnt);
                recorder.Add("Count/" + key, cnt);
            }

            // Tỉ lệ nhảy / bước (dễ nhìn hơn số lần tuyệt đối khi độ dài episode thay đổi)
            _behaviorCounts.TryGetValue("Steps", out int steps);
            _behaviorCounts.TryGetValue("JumpPulse", out int jumps);
            recorder.Add("Rate/JumpPerStep", steps > 0 ? jumps / (float)steps : 0f);

            _rewardParts.Clear();
            _rewardCounts.Clear();
            _behaviorCounts.Clear();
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
            ResetRuntimeState();
            _rewardParts.Clear();
            _rewardCounts.Clear();
            _behaviorCounts.Clear();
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

            // Địa hình quanh chân (7) – ĐÃ ĐỔI: bục nhảy tới được tính theo độ cao nhảy thật (~1 đơn vị),
            // thêm ô "bục ngay trên đầu" và khoảng cách nhảy xuống bục dưới.
            Obs(sensor, LedgeDistance(mask, me, -1f) / LedgeScan);
            Obs(sensor, LedgeDistance(mask, me, 1f) / LedgeScan);
            Obs(sensor, HasReachablePlatform(mask, me.Position, 0f));
            Obs(sensor, HasReachablePlatform(mask, me.Position, -JumpSideReach));
            Obs(sensor, HasReachablePlatform(mask, me.Position, JumpSideReach));
            Obs(sensor, mask.HasSurfaceBelow(me.Position));
            Obs(sensor, DropDistance(mask, me.Position) / DropScan);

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
                // ĐÃ ĐỔI: kiểm tra tia đạn thật sự (tính cả tản đạn, tầm bắn, hướng nhìn hiện tại)
                Obs(sensor, CanHitEnemy(me, enemy, weapon, me.FacingRight));
            } else {
                Zeros(sensor, 15);
            }

            // Hòm vũ khí gần nhất (4) – ĐÃ ĐỔI: dùng vị trí hạ cánh (LandY) thay vì vị trí đang rơi
            Crate crate = FindNearestCrate(me.Position);
            if (crate != null) {
                Obs(sensor, 1f);
                Obs(sensor, C((crate.Position.x - me.Position.x) * invW));
                Obs(sensor, C((crate.LandY - me.Position.y) * invH));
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

            if ((!me.IsGrounded && me.JumpsLeft <= 0) || !JumpIsUseful(me)) {
                actionMask.SetActionEnabled(1, 1, false);
            }
            if (!me.IsGrounded || !_match.Mask.HasSurfaceBelow(me.Position)) {
                actionMask.SetActionEnabled(1, 2, false);
            }

            // Chỉ cho bắn khi có ít nhất một địch nằm trên tia đạn (với hướng nhìn trái hoặc phải,
            // vì bot có thể đổi hướng trong cùng bước ra lệnh).
            bool canFire = me.WeaponSwapTimer <= 0f
                && me.CurrentWeapon != null
                && (CanHitAnyEnemy(me, me.CurrentWeapon, true) || CanHitAnyEnemy(me, me.CurrentWeapon, false));
            if (!canFire) {
                actionMask.SetActionEnabled(2, 1, false);
            }

            // Chỉ cho ném mìn khi: còn mìn, đã qua giãn cách, và điểm rơi dự đoán gần một địch (không tự sát).
            bool canMine = me.RemainingMines > 0
                && Time.time - _lastMineTime >= MineMinInterval
                && MineHasUsefulTarget(me);
            if (!canMine) {
                actionMask.SetActionEnabled(3, 1, false);
            }
        }

        private bool JumpIsUseful(ServerPlayer me) {
            WalkMask mask = _match.Mask;

            // Né đạn: chỉ nhảy khi đạn sắp tới, không nhảy sớm
            ServerProjectile threat = FindMostThreatProjectile(me, out float tHit);
            if (threat != null && tHit >= DodgeMinTime && tHit <= DodgeMaxTime) return true;

            // Đang rơi ra ngoài, không còn bục nào bên dưới -> cần nhảy để cứu
            if (!me.IsGrounded && !mask.HasSurfaceBelow(me.Position)) return true;

            bool platformAbove =
                HasReachablePlatform(mask, me.Position, 0f) ||
                HasReachablePlatform(mask, me.Position, -JumpSideReach) ||
                HasReachablePlatform(mask, me.Position, JumpSideReach);
            if (!platformAbove) return false;

            Crate crate = _needWeapon ? FindNearestCrate(me.Position) : null;
            if (crate != null && crate.LandY - me.Position.y > 0.3f) return true;

            ServerPlayer enemy = FindNearestEnemy(me);
            if (enemy != null && enemy.Position.y - me.Position.y > 0.3f) return true;

            return false;
        }

        public override void OnActionReceived(ActionBuffers actions) {
            if (!TryGetMe(out ServerPlayer me)) return;

            if (!me.IsAlive) {
                _prevJumpPressed = false;
                _prevMinePressed = false;
                _hasPrevDist = false;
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

            Count("Steps");
            if (fireAct == 1) Count("FirePress");
            if (minePulse) Count("MinePulse");

            // [MỚI] Chi phí nhảy + đếm số lần nhảy / nhảy né đạn
            if (jumpPulse) {
                Count("JumpPulse");
                Give("Jump", JumpPenalty);

                if (isTraining) {
                    ServerProjectile threat = FindMostThreatProjectile(me, out float tHit);
                    if (threat != null && tHit >= DodgeMinTime && tHit <= DodgeMaxTime) {
                        Count("DodgeJump");
                    }
                }
            }

            // Hướng nhìn sau khi áp dụng phím di chuyển (server cập nhật hướng trước khi bắn/ném)
            bool faceRight = moveAct == 2 ? true : (moveAct == 1 ? false : me.FacingRight);

            // Shaping: tiến về mục tiêu (hòm nếu đang cần súng, ngược lại là địch)
            ApplyPotentialShaping(me);

            // Bắn: phạt phát bắn không thể trúng ai (tia đạn không chạm địch nào)
            if (fireAct == 1 && me.FireCooldown <= 0f && me.WeaponSwapTimer <= 0f && me.CurrentWeapon != null) {
                if (!CanHitAnyEnemy(me, me.CurrentWeapon, faceRight)) {
                    Give("WastedShot", WastedShotPenalty);
                }
            }

            // Ném mìn: thưởng nếu nhắm gần địch, phạt nếu ném bừa hoặc tự đặt mình vào vùng nổ
            bool willThrowMine = minePulse && me.RemainingMines > 0;
            if (willThrowMine) {
                _lastMineTime = Time.time;

                Vector2 land = _match.PredictMineLanding(_botName, faceRight);
                float radius = GameConfig.MineBlastRadius;
                float shaping = MineThrowCost;

                bool nearEnemy = false;
                foreach (var kvp in _match.Players) {
                    ServerPlayer p = kvp.Value;
                    if (p == me || !p.IsAlive) continue;
                    if (Vector2.Distance(land, p.Position) <= radius * MineMaskRadiusMul) {
                        nearEnemy = true;
                        break;
                    }
                }
                shaping += nearEnemy ? MineAimBonus : MineWastedPenalty;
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

        // ---------------------------------------------------------------------------------------------
        // Shaping dựa trên thế năng: thưởng = scale * (khoảng cách cũ - khoảng cách mới).
        // Khoảng cách ưu tiên lệch TẦNG (đạn bay ngang) nên bot được khuyến khích nhảy lên / thả xuống để
        // cùng tầng với mục tiêu. Đổi mục tiêu thì bỏ qua bước đó để không bị thưởng/phạt oan.
        //
        // [ĐÃ ĐỔI]
        //  - Hòm: trọng số X riêng (PotentialCrateWeightX) vì khi đã cùng tầng thì lệch ngang mới là thứ cần giảm.
        //  - Địch: nếu đã có thể bắn trúng thì NGỪNG thưởng tiến lại (chống lao vào mặt), phạt nhẹ nếu dí quá sát.
        //          Khoảng cách ngang chỉ tính phần vượt PreferredRange.
        // ---------------------------------------------------------------------------------------------
        private void ApplyPotentialShaping(ServerPlayer me) {
            if (!isTraining) return;

            string key = null;
            Vector2 target = Vector2.zero;
            float scale = 0f;
            string part = null;
            float weightX = PotentialWeightX;

            Crate crate = _needWeapon ? FindNearestCrate(me.Position) : null;
            if (crate != null) {
                key = "c" + crate.Id;
                target = new Vector2(crate.Position.x, crate.LandY);
                scale = PotentialScaleCrate;
                part = "CrateApproach";
                weightX = PotentialCrateWeightX;
            } else {
                ServerPlayer enemy = FindNearestEnemy(me);
                if (enemy != null) {
                    // Đã đủ gần để bắn trúng -> không cần tiến thêm
                    if (CanHitEnemy(me, enemy, me.CurrentWeapon, me.FacingRight)) {
                        Count("InRangeSteps");
                        _hasPrevDist = false;
                        _prevTargetKey = null;

                        float gapX = Mathf.Abs(enemy.Position.x - me.Position.x);
                        float gapY = Mathf.Abs(enemy.Position.y - me.Position.y);
                        if (gapX < TooCloseX && gapY < TooCloseSameFloorY) {
                            Give("TooClose", TooClosePenalty);
                        }
                        return;
                    }

                    key = "e" + enemy.Name;
                    target = enemy.Position;
                    scale = PotentialScaleEnemy;
                    part = "EnemyApproach";
                }
            }

            if (key == null) {
                _hasPrevDist = false;
                _prevTargetKey = null;
                return;
            }

            float dx = Mathf.Abs(target.x - me.Position.x);
            float dy = Mathf.Abs(target.y - me.Position.y);
            if (part == "EnemyApproach") {
                dx = Mathf.Max(0f, dx - PreferredRange);
            }

            float dist = dy * PotentialWeightY + dx * weightX;

            if (_hasPrevDist && key == _prevTargetKey) {
                float delta = Mathf.Clamp(_prevDist - dist, -PotentialMaxStep, PotentialMaxStep);
                Give(part, scale * delta);
            }

            _prevDist = dist;
            _prevTargetKey = key;
            _hasPrevDist = true;
        }

        private void OnPlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            if (playerName == _botName) {
                _prevJumpPressed = false;
                _prevMinePressed = false;
                _hasPrevDist = false;
                _lastMineTime = Time.time; // vừa được cấp lại 3 mìn: bắt chờ rồi mới được ném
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
            if (_match == null) return;

            float r = MineHitReward + MineHitFalloffReward * Mathf.Clamp01(falloff);
            if (victimName == ownerName) {
                if (ownerName == _botName) Give("MineSelf", MineSelfHitPenalty);
                return;
            }

            if (_match.Players.TryGetValue(victimName, out ServerPlayer victim) && victim.IsAlive) {
                if (LedgeDistance(_match.Mask, victim, -1f) <= LedgeKnockRange ||
                    LedgeDistance(_match.Mask, victim, 1f) <= LedgeKnockRange) {
                    r += HitTowardLedgeReward;
                }
            }

            if (ownerName == _botName) Give("MineHitDealt", r);
            else if (victimName == _botName) Give("MineHitTaken", -r);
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

        // Có bục nằm TRÊN đầu trong tầm nhảy (JumpReach) tại cột x + offsetX hay không.
        // FindSurface quét theo hàng pixel nên không bỏ sót bục dày 1px.
        private bool HasReachablePlatform(WalkMask mask, Vector2 pos, float offsetX) {
            return mask.FindSurface(pos.x + offsetX, pos.y + 0.05f, pos.y + JumpReach, out _);
        }

        // Khoảng cách tới bục kế tiếp bên dưới (bỏ qua phần đất đang đứng). DropScan nếu không có.
        private float DropDistance(WalkMask mask, Vector2 pos) {
            float y = pos.y - 0.005f;
            int guard = 0;
            while (guard++ < 300 && mask.IsSolidAt(pos.x, y)) {
                y -= 0.01f;
            }
            if (mask.FindSurface(pos.x, y - DropScan, y, out float surfaceY)) {
                return Mathf.Max(0f, pos.y - surfaceY);
            }
            return DropScan;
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

        // Tia đạn (theo đúng công thức của AttackManager) có chạm hộp địch không.
        private bool CanHitEnemy(ServerPlayer me, ServerPlayer enemy, WeaponData weapon, bool faceRight) {
            if (weapon == null || enemy == null || !enemy.IsAlive || enemy.RespawnTimerLeft > 0f) return false;

            float face = faceRight ? 1f : -1f;
            Vector2 origin = me.Position + new Vector2(
                face * (GameConfig.Grip.x + weapon.MuzzleOffset.x),
                GameConfig.Grip.y + weapon.MuzzleOffset.y);

            Vector2 min = new Vector2(
                enemy.Position.x - GameConfig.PlayerSize.x * 0.5f - FireAlignMargin,
                enemy.Position.y - FireAlignMargin);
            Vector2 max = new Vector2(
                enemy.Position.x + GameConfig.PlayerSize.x * 0.5f + FireAlignMargin,
                enemy.Position.y + GameConfig.PlayerSize.y + FireAlignMargin);

            float maxDist = weapon.MaxDistance > 0f ? weapon.MaxDistance : 100f;
            int count = Mathf.Max(1, weapon.ProjectileCount);
            for (int i = 0; i < count; i++) {
                float angle = count == 1
                    ? 0f
                    : -weapon.SpreadAngle * 0.5f + weapon.SpreadAngle * i / (count - 1);
                float rad = angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(face * Mathf.Cos(rad), Mathf.Sin(rad));
                if (RayHitsBox(origin, dir, min, max, maxDist)) return true;
            }
            return false;
        }

        private bool CanHitAnyEnemy(ServerPlayer me, WeaponData weapon, bool faceRight) {
            foreach (var kvp in _match.Players) {
                ServerPlayer p = kvp.Value;
                if (p == me) continue;
                if (CanHitEnemy(me, p, weapon, faceRight)) return true;
            }
            return false;
        }

        private static bool RayHitsBox(Vector2 origin, Vector2 dir, Vector2 min, Vector2 max, float maxDist) {
            float tMin = 0f;
            float tMax = maxDist;

            for (int axis = 0; axis < 2; axis++) {
                float d = axis == 0 ? dir.x : dir.y;
                float o = axis == 0 ? origin.x : origin.y;
                float mn = axis == 0 ? min.x : min.y;
                float mx = axis == 0 ? max.x : max.y;

                if (Mathf.Abs(d) < 1e-6f) {
                    if (o < mn || o > mx) return false;
                } else {
                    float t1 = (mn - o) / d;
                    float t2 = (mx - o) / d;
                    if (t1 > t2) {
                        float tmp = t1;
                        t1 = t2;
                        t2 = tmp;
                    }
                    tMin = Mathf.Max(tMin, t1);
                    tMax = Mathf.Min(tMax, t2);
                    if (tMin > tMax) return false;
                }
            }
            return true;
        }

        // Với một trong hai hướng ném, điểm rơi dự đoán có gần địch nào (và không dính vào chính mình) không.
        private bool MineHasUsefulTarget(ServerPlayer me) {
            float radius = Mathf.Max(0.1f, GameConfig.MineBlastRadius);

            for (int f = 0; f < 2; f++) {
                Vector2 land = _match.PredictMineLanding(_botName, f == 0);
                if (Vector2.Distance(land, me.Position) < radius * 0.8f) continue;

                foreach (var kvp in _match.Players) {
                    ServerPlayer p = kvp.Value;
                    if (p == me || !p.IsAlive) continue;
                    if (Vector2.Distance(land, p.Position) <= radius * MineMaskRadiusMul) return true;
                }
            }
            return false;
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

        // Chọn hòm theo điểm hạ cánh (x, LandY) để không đổi mục tiêu liên tục trong lúc hòm đang rơi.
        private Crate FindNearestCrate(Vector2 pos) {
            Crate best = null;
            float bestSqr = float.MaxValue;
            IReadOnlyList<Crate> crates = _match.ActiveCrates;
            for (int i = 0; i < crates.Count; i++) {
                Vector2 landPoint = new Vector2(crates[i].Position.x, crates[i].LandY);
                float sqr = (landPoint - pos).sqrMagnitude;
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