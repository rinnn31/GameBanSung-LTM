using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Terrain;
using GunGunAZ.UI.Views;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Scenes {
    public class MainGameScene : MonoBehaviour {
        public TerrainView terrainView;
        public BackgroundLayer backgroundLayer;

        public GameObject playerPrefab;

        private List<GameObject> _players = new List<GameObject> ();

        private void Awake() {
            GameClient client = GameManager.Instance.Client;

            MapData map = GameManager.Instance.MapDatas.Get(client.SelectedMapId);

            terrainView.Initialize(map.TerrainTexture, 32, map.Size, map.TerrainPosition);
            backgroundLayer.Initialize(map.BackgroundTexture, map.Size, 32);

            GameObject player = Instantiate(playerPrefab);
            player.transform.position = new Vector3(100 / 32, 100 / 32, 1);
            player.GetComponent<PlayerView>().Initialize(client.ClientPlayer, 100, Color.green);
        }
    }
}
