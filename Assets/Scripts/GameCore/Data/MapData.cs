using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapData", menuName = "Game/MapData")]
    public class MapData : ScriptableObject {
        public string Id;
        public string Name;
        public Texture2D LandTexture;
        public Sprite BackgroundTexture;
        public Sprite Overview;
        public bool Destroyable;
        public Vector2[] SpawnPoints;
    }
}
