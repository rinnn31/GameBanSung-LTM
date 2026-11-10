using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "NewItem", menuName = "Game/ItemData")]
    public class ItemData : ScriptableObject {
        public string Id;
        public string Name;
        [TextArea] public string Description;
        public Sprite Icon;
        public int Cooldown;
    }
}
