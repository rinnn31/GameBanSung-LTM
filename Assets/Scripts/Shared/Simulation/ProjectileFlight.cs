using System.Collections.Generic;
using GunGunAZ.Shared.Terrain;
using UnityEngine;

namespace GunGunAZ.Shared.Simulation {
    /// <summary>Trạng thái đạn sau một bước bay (TASKS.md B3).</summary>
    public enum FlightStatus { Flying, Hit, OutOfMap, Expired }

    /// <summary>Một người chơi có thể bị đạn trúng: slot và vị trí chân.</summary>
    public struct HitTarget {
        public int SlotIdx;
        public Vector2 Position;

        public HitTarget(int slotIdx, Vector2 position) {
            SlotIdx = slotIdx;
            Position = position;
        }
    }

    /// <summary>Thông số bay/va chạm của đạn (đơn vị thế giới, giây).</summary>
    public struct FlightSettings {
        public float Dt;
        public float Gravity;
        public float PlayerHitRadius;     // bán kính hitbox người chơi
        public float PlayerCenterOffsetY; // tâm hitbox cao hơn điểm chân bao nhiêu
        public float ShooterGraceSeconds; // trong khoảng này đạn không chạm người bắn
        public float MaxLifetimeSeconds;  // quá hạn thì Expired

        /// <summary>Giá trị khởi điểm theo DOC 6.7 (PlayerCenterOffsetY = nửa chiều cao thân, đề xuất).</summary>
        public static FlightSettings Default => new FlightSettings {
            Dt = 0.02f,
            Gravity = -20f,
            PlayerHitRadius = 0.5f,
            PlayerCenterOffsetY = 0.4f,
            ShooterGraceSeconds = 0.2f,
            MaxLifetimeSeconds = 15f,
        };
    }

    /// <summary>
    /// Lõi bay + va chạm của một viên đạn trên server (DOC 6.4). Mỗi bước: tích phân như
    /// <see cref="ProjectileMath.Integrate"/>, rồi quét đoạn vừa bay theo từng pixel để không xuyên đất mỏng.
    /// Không dùng Random/Time, nên cùng input cho cùng kết quả.
    /// </summary>
    public static class ProjectileFlight {
        /// <summary>
        /// Bay một bước Dt. <paramref name="age"/> là số giây đạn đã bay (tự tăng).
        /// Hit: chạm pixel đất hoặc hitbox người chơi (bỏ qua <paramref name="ownerSlot"/> khi age &lt; ShooterGraceSeconds);
        /// <paramref name="pos"/> là điểm chạm, <paramref name="hitSlot"/> là slot bị trúng (-1 nếu chạm đất).
        /// OutOfMap: ra ngoài biên trái/phải/đáy (bay cao hơn đỉnh map vẫn tiếp tục).
        /// Expired: bay quá MaxLifetimeSeconds.
        /// <paramref name="players"/> nên xếp theo slot tăng dần; người đứng trước được ưu tiên khi trúng cùng lúc.
        /// </summary>
        public static FlightStatus Step(ref Vector2 pos, ref Vector2 vel, ref float age, float wind, int ownerSlot,
            TerrainMask t, IReadOnlyList<HitTarget> players, in FlightSettings s, out int hitSlot) {
            hitSlot = -1;
            float ppu = t.PixelsPerUnit;
            Vector2 start = pos;
            float startAge = age;

            ProjectileMath.Integrate(ref pos, ref vel, wind, s.Gravity, s.Dt);
            age += s.Dt;

            Vector2 delta = pos - start;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) * ppu));
            for (int i = 1; i <= n; i++) {
                float k = (float)i / n;
                Vector2 p = start + delta * k;
                float pAge = startAge + s.Dt * k;

                if (p.x < 0f || p.x >= t.WorldWidth || p.y < 0f) {
                    pos = p;
                    return FlightStatus.OutOfMap;
                }

                if (t.IsSolid(Mathf.FloorToInt(p.x * ppu), Mathf.FloorToInt(p.y * ppu))) {
                    pos = p;
                    return FlightStatus.Hit;
                }

                int slot = HitPlayer(p, pAge, ownerSlot, players, s);
                if (slot >= 0) {
                    pos = p;
                    hitSlot = slot;
                    return FlightStatus.Hit;
                }
            }

            return age >= s.MaxLifetimeSeconds ? FlightStatus.Expired : FlightStatus.Flying;
        }

        private static int HitPlayer(Vector2 p, float age, int ownerSlot, IReadOnlyList<HitTarget> players,
            in FlightSettings s) {
            if (players == null) return -1;

            float r2 = s.PlayerHitRadius * s.PlayerHitRadius;
            for (int i = 0; i < players.Count; i++) {
                HitTarget target = players[i];
                if (target.SlotIdx == ownerSlot && age < s.ShooterGraceSeconds) continue;

                Vector2 center = target.Position + new Vector2(0f, s.PlayerCenterOffsetY);
                if ((p - center).sqrMagnitude <= r2) return target.SlotIdx;
            }
            return -1;
        }
    }
}
