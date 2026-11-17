using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameManager : MonoBehaviour {
        public static GameManager Instance { get; private set; }
        
        public readonly GameServer Server = new GameServer();
        public readonly GameClient Client = new GameClient();

        public ItemDataList Items;
        public MapDataList MapDatas;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy() {
            if (Instance == this) {
                Instance = null;
            }
        }

        private void Update() {
            Server.Update(Time.deltaTime);
            Client.Update();
        }
    }
}
