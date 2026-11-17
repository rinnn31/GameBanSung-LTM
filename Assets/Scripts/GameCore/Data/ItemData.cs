using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    /// <summary>Loại item (DOC mục 5.3, 7.2).</summary>
    public enum ItemType {
        Heal = 0,       // Hồi máu – item tức thời
        Teleport = 1,   // Đạn dịch chuyển – item đạn
        Swap = 2,       // Hoán đổi – item đạn
        BombRain = 3,   // Mưa bom – item đạn
    }

    /// <summary>
    /// Dữ liệu một item (DOC mục 7.4). Server và client đọc cùng ItemDataList theo Id.
    /// Chỉ các trường đúng loại item mới được dùng.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "Game/ItemData")]
    public class ItemData : ScriptableObject {
        [Header("Chung")]
        public string Id;
        public string Name;
        [TextArea] public string Description;
        public Sprite Icon;
        public ItemType Type;

        /// <summary>Số lượt của chính người dùng phải chờ để dùng lại (DOC 7.1).</summary>
        [Tooltip("Số lượt của chính người dùng phải chờ để dùng lại")]
        public int Cooldown;

        [Header("Heal")]
        [Tooltip("Số HP hồi, tối đa PlayerHp")]
        public int HealAmount;

        [Header("Swap")]
        [Tooltip("Bán kính tìm mục tiêu quanh điểm chạm (đơn vị thế giới)")]
        public float SwapSearchRadius;

        [Header("BombRain")]
        [Tooltip("Số bom con")]
        public int ChildCount;
        [Tooltip("Khoảng cách ngang giữa các bom (đơn vị thế giới)")]
        public float ChildSpread;
        [Tooltip("Độ cao sinh bom so với điểm chạm (đơn vị thế giới)")]
        public float ChildDropHeight;
        [Tooltip("Bán kính nổ mỗi bom (đơn vị thế giới)")]
        public float ChildExplosionRadius;
        [Tooltip("Sát thương tại tâm mỗi bom")]
        public int ChildMaxDamage;
        [Tooltip("Số giây giữa hai lần sinh bom")]
        public float ChildSpawnInterval;

        /// <summary>Tên theo DOC 7.4; cùng giá trị với <see cref="Cooldown"/>.</summary>
        public int CooldownTurns => Cooldown;

        /// <summary>Item tức thời (dùng bằng C2SUseItemPacket), hiện chỉ có Hồi máu.</summary>
        public bool IsInstant => Type == ItemType.Heal;

        /// <summary>Item đạn (dùng khi bắn, thay cho đạn thường).</summary>
        public bool IsProjectile => !IsInstant;
    }
}
