using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapData", menuName = "Game/MapData")]
    public class MapData : ScriptableObject {
        public string Id;
        public string Name;
        public Sprite Overview;
        public Sprite Background;
        public Sprite LandTexture;
        public Texture2D WalkableMask;
    }
}
