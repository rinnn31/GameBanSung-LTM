using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    [CreateAssetMenu(fileName = "MapData", menuName = "Game/MapData")]
    public class MapData : ScriptableObject {
        public string Id;
        public string Name;
        public Texture2D TerrainTexture;
        public Sprite BackgroundTexture;
        public Sprite Overview;
        public bool Destroyable;
        public Vector2[] SpawnPositions;
        public Vector2 Size;
        public Vector2 TerrainPosition;
    }
}
