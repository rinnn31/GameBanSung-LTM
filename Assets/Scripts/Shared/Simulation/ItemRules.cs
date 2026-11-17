namespace GunGunAZ.Shared.Simulation {
    /// <summary>Kết quả kiểm tra có dùng được item ở một ô hay không.</summary>
    public enum ItemUseCheck {
        Ok,
        InvalidSlot,          // chỉ số ô ngoài phạm vi
        OnCooldown,           // ô còn hồi chiêu
        AlreadyUsedThisTurn,  // đã dùng 1 item trong lượt này
    }

    /// <summary>
    /// Luật hồi chiêu và Hồi máu (DOC mục 7.1, 7.3). Hàm thuần trên mảng hồi chiêu theo ô,
    /// ItemSystem (B4) gọi lại với dữ liệu của PlayerIngameData.
    /// Hồi chiêu tính theo lượt của chính người dùng: dùng ở lượt k với CooldownTurns = N
    /// thì dùng lại được ở lượt k+N của người đó.
    /// </summary>
    public static class ItemRules {
        /// <summary>Đầu lượt của người chơi: mỗi ô giảm hồi chiêu 1 (tối thiểu 0).</summary>
        public static void TickCooldowns(byte[] cooldownLeft) {
            if (cooldownLeft == null) return;
            for (int i = 0; i < cooldownLeft.Length; i++) {
                if (cooldownLeft[i] > 0) cooldownLeft[i]--;
            }
        }

        /// <summary>Kiểm tra ô <paramref name="slotIdx"/>: hợp lệ, hết hồi chiêu, chưa dùng item trong lượt.</summary>
        public static ItemUseCheck CanUse(byte[] cooldownLeft, int slotIdx, bool itemUsedThisTurn) {
            if (cooldownLeft == null || slotIdx < 0 || slotIdx >= cooldownLeft.Length) return ItemUseCheck.InvalidSlot;
            if (itemUsedThisTurn) return ItemUseCheck.AlreadyUsedThisTurn;
            if (cooldownLeft[slotIdx] > 0) return ItemUseCheck.OnCooldown;
            return ItemUseCheck.Ok;
        }

        /// <summary>Bắt đầu hồi chiêu cho ô vừa dùng (kẹp trong 0..255).</summary>
        public static void StartCooldown(byte[] cooldownLeft, int slotIdx, int cooldownTurns) {
            if (cooldownLeft == null || slotIdx < 0 || slotIdx >= cooldownLeft.Length) return;
            int v = cooldownTurns < 0 ? 0 : (cooldownTurns > 255 ? 255 : cooldownTurns);
            cooldownLeft[slotIdx] = (byte)v;
        }

        /// <summary>Hồi máu bị từ chối khi đã đầy máu (DOC 7.3).</summary>
        public static bool CanHeal(int hp, int maxHp) => hp < maxHp;

        /// <summary>HP sau khi hồi: min(hp + amount, maxHp).</summary>
        public static int ApplyHeal(int hp, int amount, int maxHp) {
            int v = hp + (amount < 0 ? 0 : amount);
            return v > maxHp ? maxHp : v;
        }
    }
}
