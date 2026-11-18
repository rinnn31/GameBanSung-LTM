using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Terrain;
using GunGunAZ.UI.Views;
using UnityEngine;

namespace GunGunAZ.UI.Scenes {
    public class MainGameScene : MonoBehaviour {
        public TerrainView terrainView;
        public BackgroundLayer backgroundLayer;

        private void Awake() {
            GameClient client = GameManager.Instance.Client;

            MapData map = GameManager.Instance.MapDatas.Get(client.SelectedMapId);

            terrainView.Initialize(map.TerrainTexture, 32, map.Size, map.TerrainPosition);
            backgroundLayer.Initialize(map.BackgroundTexture, map.Size, 32);
        }
    }
}
