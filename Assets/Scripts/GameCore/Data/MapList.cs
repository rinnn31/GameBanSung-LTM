using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapDataList", menuName = "Game/MapDataList")]
    public class MapList : ScriptableObject {
        public List<MapData> Elements;

        public MapData Get(string id) => Elements.Find(x => x.Id == id);
    }
}
