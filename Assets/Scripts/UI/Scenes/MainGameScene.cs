using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Views;
using UnityEngine;

namespace GunGunAZ.UI.Scenes {
    public class MainGameScene : MonoBehaviour {
        public GameObject playerPrefab;

        private void Awake() {
            GameClient client = GameManager.Instance.Client;

            MapData map = GameManager.Instance.MapDatas.Get(client.SelectedMapId);


            GameObject player = Instantiate(playerPrefab);
            player.transform.position = new Vector3(100 / 32, 100 / 32, 1);
            player.GetComponent<PlayerView>().Initialize(client.ClientPlayer, 100, Color.green);
        }
    }
}
