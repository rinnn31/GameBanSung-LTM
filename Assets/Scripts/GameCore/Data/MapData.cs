using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapData", menuName = "Game/MapData")]
    public class MapData : ScriptableObject {
        public string Id;
        public string Name;
        public Sprite Overview;
        public Sprite Background;
        public Sprite Terrain;
        public Texture2D WalkableMask;
        public float GroundFriction;
        public float GroundAccel;
    }
}
