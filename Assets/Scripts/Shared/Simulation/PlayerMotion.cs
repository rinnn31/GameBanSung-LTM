using GunGunAZ.Shared.Terrain;
using UnityEngine;

namespace GunGunAZ.Shared.Simulation {
    /// <summary>Thông số chuyển động người chơi (đơn vị thế giới, giây).</summary>
    public struct PlayerMotionSettings {
        public float Dt;             // bước mô phỏng (FixedDt)
        public float MoveSpeed;      // tốc độ đi (đơn vị/giây)
        public float Gravity;        // gia tốc rơi (âm = xuống)
        public float BodyHeight;     // chiều cao thân, dùng kiểm tra đụng tường/trần
        public float MaxStepUp;      // độ cao tối đa leo được trong 1 bước đi (dốc nhỏ)
        public float MaxStepDown;    // độ sâu tối đa "bám" xuống khi đi xuống dốc trước khi coi là rơi
        public float GroundFriction; // giảm tốc trượt ngang trên mặt đất sau khi bị đẩy (đơn vị/giây²)

        /// <summary>Giá trị khởi điểm theo DOC 6.7 (các thông số không có trong DOC là đề xuất).</summary>
        public static PlayerMotionSettings Default => new PlayerMotionSettings {
            Dt = 0.02f,
            MoveSpeed = 2f,
            Gravity = -20f,
            BodyHeight = 0.8f,
            MaxStepUp = 0.15f,
            MaxStepDown = 0.15f,
            GroundFriction = 20f,
        };
    }

    public enum MotionResult { None, FellOff }

    /// <summary>
    /// Lõi mô phỏng người chơi trên TerrainMask (DOC 6.9). Người chơi coi như một cột thẳng đứng:
    /// <c>pos</c> là điểm chân (giữa đáy), thân cao <see cref="PlayerMotionSettings.BodyHeight"/>.
    /// Di chuyển chia nhỏ theo từng pixel nên không xuyên đất khi rơi nhanh. Không dùng Random/Time.
    /// </summary>
    public static class PlayerMotion {
        private const float RowEpsilon = 1e-3f;

        /// <summary>
        /// Một bước Dt: đi theo moveDir (khi đứng trên đất, còn budget, không bị đẩy), leo dốc nhỏ,
        /// bám xuống dốc, rơi theo trọng lực, áp vận tốc (knockback) có ma sát mặt đất.
        /// Trả FellOff nếu rơi qua đáy hoặc ra ngoài biên trái/phải.
        /// </summary>
        public static MotionResult Step(ref Vector2 pos, ref Vector2 vel, ref int facing, ref float moveBudget,
            int moveDir, TerrainMask t, in PlayerMotionSettings s) {
            if (IsOutside(t, pos)) return MotionResult.FellOff;

            if (moveDir != 0) facing = moveDir > 0 ? 1 : -1;

            if (IsGrounded(t, pos) && vel.y <= 0f) {
                vel.y = 0f;
                if (vel.x != 0f) {
                    // Trượt do bị đẩy: đi theo mặt đất, ma sát giảm dần.
                    MoveAlongGround(t, ref pos, vel.x * s.Dt, s, out bool blocked, out bool walkedOff);
                    if (blocked) {
                        vel.x = 0f;
                    } else if (!walkedOff) {
                        float dv = s.GroundFriction * s.Dt;
                        vel.x = Mathf.Abs(vel.x) <= dv ? 0f : vel.x - Mathf.Sign(vel.x) * dv;
                    }
                } else if (moveDir != 0 && moveBudget > 0f) {
                    float want = Mathf.Min(s.MoveSpeed * s.Dt, moveBudget);
                    float moved = MoveAlongGround(t, ref pos, (moveDir > 0 ? 1 : -1) * want, s, out _, out _);
                    moveBudget = Mathf.Max(0f, moveBudget - moved);
                }
            } else {
                AirStep(t, ref pos, ref vel, s);
            }

            return IsOutside(t, pos) ? MotionResult.FellOff : MotionResult.None;
        }

        /// <summary>Đứng yên: không còn vận tốc và không còn đang đi.</summary>
        public static bool IsSettled(Vector2 vel, int moveDir, float moveBudget) {
            return vel == Vector2.zero && (moveDir == 0 || moveBudget <= 0f);
        }

        /// <summary>Dưới chân (pixel ngay dưới điểm chân) là đất.</summary>
        public static bool IsGrounded(TerrainMask t, Vector2 pos) {
            return t.IsSolid(Col(t, pos.x), FeetRow(t, pos.y) - 1);
        }

        /// <summary>
        /// Nếu thân người tại <paramref name="desired"/> chạm đất thì đẩy thẳng lên tới vị trí trống gần nhất
        /// (dùng cho Dịch chuyển). Không chạm thì trả nguyên <paramref name="desired"/>.
        /// </summary>
        public static Vector2 FitPosition(TerrainMask t, Vector2 desired, in PlayerMotionSettings s) {
            int col = Col(t, desired.x);
            int row = FeetRow(t, desired.y);
            if (BodyClear(t, col, row, s)) return desired;

            int limit = t.Height + BodyPx(t, s);
            while (row < limit && !BodyClear(t, col, row, s)) row++;
            return new Vector2(desired.x, row / t.PixelsPerUnit);
        }

        /// <summary>Mặt đất đặc đầu tiên dò từ trên xuống tại cột x; không có đất thì trả (x, 0).</summary>
        public static Vector2 FindSpawn(TerrainMask t, float x) {
            int col = Col(t, x);
            for (int row = t.Height - 1; row >= 0; row--) {
                if (t.IsSolid(col, row)) return new Vector2(x, (row + 1) / t.PixelsPerUnit);
            }
            return new Vector2(x, 0f);
        }

        // ---------- nội bộ ----------

        private static bool IsOutside(TerrainMask t, Vector2 pos) {
            return pos.y < 0f || pos.x < 0f || pos.x >= t.WorldWidth;
        }

        private static int Col(TerrainMask t, float x) => Mathf.FloorToInt(x * t.PixelsPerUnit);

        private static int FeetRow(TerrainMask t, float y) => Mathf.FloorToInt(y * t.PixelsPerUnit + RowEpsilon);

        private static int BodyPx(TerrainMask t, in PlayerMotionSettings s) =>
            Mathf.Max(1, Mathf.RoundToInt(s.BodyHeight * t.PixelsPerUnit));

        private static int Px(TerrainMask t, float units) => Mathf.Max(0, Mathf.RoundToInt(units * t.PixelsPerUnit));

        private static bool BodyClear(TerrainMask t, int col, int feetRow, in PlayerMotionSettings s) {
            int body = BodyPx(t, s);
            for (int k = 0; k < body; k++) {
                if (t.IsSolid(col, feetRow + k)) return false;
            }
            return true;
        }

        /// <summary>
        /// Đi ngang dx trên mặt đất theo từng pixel: leo lên tối đa MaxStepUp, bám xuống tối đa MaxStepDown.
        /// Gặp vách cao hơn thì dừng (blocked). Đi ra khỏi mép (không còn đất trong MaxStepDown) thì dừng
        /// ở mép ngoài, giữ độ cao (walkedOff) để bước sau rơi. Trả quãng đường ngang đã đi.
        /// </summary>
        private static float MoveAlongGround(TerrainMask t, ref Vector2 pos, float dx, in PlayerMotionSettings s,
            out bool blocked, out bool walkedOff) {
            blocked = false;
            walkedOff = false;
            if (dx == 0f) return 0f;

            float ppu = t.PixelsPerUnit;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(dx) * ppu));
            float step = dx / n;
            int row = FeetRow(t, pos.y);
            int maxUp = Px(t, s.MaxStepUp);
            int maxDown = Px(t, s.MaxStepDown);
            float moved = 0f;

            for (int i = 0; i < n; i++) {
                float nx = pos.x + step;
                int col = Col(t, nx);

                if (BodyClear(t, col, row, s)) {
                    int down = 0;
                    while (down < maxDown && !t.IsSolid(col, row - 1 - down)) down++;
                    if (!t.IsSolid(col, row - 1 - down)) {
                        pos.x = nx;
                        moved += Mathf.Abs(step);
                        walkedOff = true;
                        break;
                    }
                    row -= down;
                } else {
                    int up = 1;
                    while (up <= maxUp && !BodyClear(t, col, row + up, s)) up++;
                    if (up > maxUp) {
                        blocked = true;
                        break;
                    }
                    row += up;
                }

                pos.x = nx;
                pos.y = row / ppu;
                moved += Mathf.Abs(step);
            }

            return moved;
        }

        /// <summary>Bay/rơi một bước: trọng lực, rồi di chuyển từng pixel; đụng tường thì mất vận tốc ngang,
        /// đụng trần thì mất vận tốc lên, chạm đất thì đáp lên mặt đất (giữ vận tốc ngang để trượt).</summary>
        private static void AirStep(TerrainMask t, ref Vector2 pos, ref Vector2 vel, in PlayerMotionSettings s) {
            float ppu = t.PixelsPerUnit;
            vel.y += s.Gravity * s.Dt;

            float dx = vel.x * s.Dt;
            float dy = vel.y * s.Dt;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * ppu));
            float sx = dx / n;
            float sy = dy / n;
            bool landed = false;

            for (int i = 0; i < n; i++) {
                if (sx != 0f) {
                    float nx = pos.x + sx;
                    if (BodyClear(t, Col(t, nx), FeetRow(t, pos.y), s)) {
                        pos.x = nx;
                    } else {
                        vel.x = 0f;
                        sx = 0f;
                    }
                }

                if (sy != 0f) {
                    float ny = pos.y + sy;
                    int col = Col(t, pos.x);
                    int row = FeetRow(t, ny);
                    if (sy < 0f) {
                        if (t.IsSolid(col, row)) {
                            while (t.IsSolid(col, row)) row++;
                            pos.y = row / ppu;
                            vel.y = 0f;
                            landed = true;
                            break;
                        }
                        pos.y = ny;
                    } else if (BodyClear(t, col, row, s)) {
                        pos.y = ny;
                    } else {
                        vel.y = 0f;
                        sy = 0f;
                    }
                }
            }

            // Đang lơ lửng mà vận tốc vừa đúng bằng 0 (đỉnh nhảy, đụng trần): giữ một chút vận tốc rơi
            // để IsSettled không báo "đứng yên" giữa không trung.
            if (!landed && vel == Vector2.zero && !IsGrounded(t, pos)) {
                vel.y = -1e-4f;
            }
        }
    }
}
