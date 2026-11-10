using System.Collections.Generic;

namespace GunGunAZ.Shared.Game {
    public class RoomSettings {
        public static readonly int MinTurnDuration = 20;

        public int MapId { get; set; }

        // Danh sách các skill được phép dùng / bị cấm. Ưu tiên danh sách cho phép
        public List<int> AllowedSkills { get; set; }

        public List<int> BannedSkills { get; set; }

        // Lượng máu ban đầu
        public int PlayerMaxHealth { get; set; }

        // Thời gian đếm ngược mỗi lượt bắn
        public int TurnDuration { get; set; }

    }
}
