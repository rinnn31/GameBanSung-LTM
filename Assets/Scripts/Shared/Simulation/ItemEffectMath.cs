using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.Shared.Simulation {
    /// <summary>Một quả bom con của Mưa bom: vị trí sinh và thời điểm sinh (tính từ lúc đạn đánh dấu chạm).</summary>
    public struct BombDrop {
        public int Index;
        public Vector2 Origin;
        public int SpawnTick;     // số tick sau khi marker chạm (số nguyên để tất định)
        public float SpawnDelay;  // = SpawnTick * dt (giây), để hiển thị/log
    }

    /// <summary>Toán của item đạn Hoán đổi và Mưa bom (DOC 7.3). Hàm thuần, tất định.</summary>
    public static class ItemEffectMath {
        /// <summary>
        /// Chọn mục tiêu Hoán đổi: người <b>còn sống</b>, <b>khác người bắn</b>, có tâm thân gần điểm chạm nhất
        /// và nằm trong <paramref name="searchRadius"/>. Bằng khoảng cách thì chọn người đứng trước trong danh sách
        /// (danh sách nên xếp slot tăng dần). Không có ai thì trả -1.
        /// <paramref name="alivePlayers"/> chỉ chứa người còn sống.
        /// </summary>
        public static int FindSwapTarget(Vector2 touchPos, IReadOnlyList<HitTarget> alivePlayers, int shooterSlot,
            float searchRadius, float centerOffsetY) {
            if (alivePlayers == null || searchRadius < 0f) return -1;

            float best = searchRadius * searchRadius;
            int bestSlot = -1;
            for (int i = 0; i < alivePlayers.Count; i++) {
                HitTarget p = alivePlayers[i];
                if (p.SlotIdx == shooterSlot) continue;

                Vector2 center = p.Position + new Vector2(0f, centerOffsetY);
                float d2 = (center - touchPos).sqrMagnitude;
                if (d2 < best || (d2 == best && bestSlot < 0)) {
                    best = d2;
                    bestSlot = p.SlotIdx;
                }
            }
            return bestSlot;
        }

        /// <summary>
        /// Vị trí và thời điểm sinh <paramref name="count"/> quả bom con quanh điểm chạm:
        /// Origin.x = touch.x + (i − (count−1)/2) × spread; Origin.y = min(touch.y + dropHeight, mapTopY);
        /// quả thứ i sinh sau round(i × interval / dt) tick. Vận tốc ban đầu (0, 0) do resolver đặt.
        /// </summary>
        public static List<BombDrop> PlanBombRain(Vector2 touchPos, int count, float spread, float dropHeight,
            float mapTopY, float interval, float dt) {
            var drops = new List<BombDrop>(count > 0 ? count : 0);
            if (count <= 0) return drops;

            float mid = (count - 1) / 2f;
            float y = Mathf.Min(touchPos.y + dropHeight, mapTopY);
            for (int i = 0; i < count; i++) {
                int tick = dt > 0f ? Mathf.RoundToInt(i * interval / dt) : 0;
                drops.Add(new BombDrop {
                    Index = i,
                    Origin = new Vector2(touchPos.x + (i - mid) * spread, y),
                    SpawnTick = tick,
                    SpawnDelay = tick * dt,
                });
            }
            return drops;
        }
    }
}
