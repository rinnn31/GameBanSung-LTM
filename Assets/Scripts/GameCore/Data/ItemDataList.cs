using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "ItemDataList", menuName = "Game/ItemDataList")]
    public class ItemDataList : ScriptableObject {
        public List<ItemData> List;

        public ItemData Get(string id) => List?.Find(i => i.Id == id);
    }
}
