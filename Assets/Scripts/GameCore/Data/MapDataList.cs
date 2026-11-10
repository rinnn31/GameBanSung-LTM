using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapDataList", menuName = "Game/MapDataList")]
    public class MapDataList : ScriptableObject {
        public List<MapData> List;

        public MapData Get(string id) => List.Find(x => x.Id == id);
    }
}
