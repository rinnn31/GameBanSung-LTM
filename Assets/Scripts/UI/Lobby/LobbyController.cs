using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using Cysharp.Threading.Tasks;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Lobby {
    public class LobbyController : MonoBehaviour {
        public TMP_Text txtPort;

        public List<GameObject> players;

        public Button btnQuit;
        public Button btnStart;

        public Button btnPrevMap;
        public Button btnNextMap;
        public TMP_Text txtMapName;
        public Image imgMap;

        public TMP_Text txtCountdown;

        private volatile bool _countdown = false;
        private GameClient _client;

        private void Start() {
            _client = GameManager.Instance.Client;

            _client.PlayerJoined += HandlePlayerJoined;
            _client.MapChanged += LoadMap;
            _client.PlayerLeft += HandlePlayerLeft;
            _client.GameStarting += HandleGameStarting;
            _client.GameCountdownAborted += HandleGameCountdownAborted;
            _client.GameStarted += HandleGameStarted;

            btnNextMap.onClick.AddListener(() => _client.SendChangeMap(1));
            btnPrevMap.onClick.AddListener(() => _client.SendChangeMap(-1));

            btnStart.onClick.AddListener(() => _client.SendStartGame());
            btnQuit.onClick.AddListener(() => {
                _client.LeaveToMenu();
                SceneManager.LoadScene("MenuScene");
            });
        }

        private void OnDestroy() {
            _client.PlayerJoined -= HandlePlayerJoined;
            _client.MapChanged -= LoadMap;
            _client.PlayerLeft -= HandlePlayerLeft;
            _client.GameStarting -= HandleGameStarting;
            _client.PlayerLeft -= HandlePlayerLeft;
            _client.GameStarted -= HandleGameStarted;
        }

        private void HandlePlayerJoined(int playerIdx, PlayerInfo playerInfo) {
            LoadPlayer(playerIdx, playerInfo, false, false);
        }

        private void HandleGameStarted() {
            SceneManager.LoadScene("MainGameScene");
        }

        private void HandleGameCountdownAborted() {
            _countdown = false;
            btnStart.transform.parent.gameObject.SetActive(true);
            txtCountdown.gameObject.SetActive(false);
        }

        private void HandleGameStarting(int obj) {
            btnStart.transform.parent.gameObject.SetActive(false);
            txtCountdown.gameObject.SetActive(true);
            _countdown = true;

            UniTask.RunOnThreadPool(async () => {
                int time = obj;
                while (time > 0) {
                    if (!_countdown) return;

                    await UniTask.SwitchToMainThread();
                    txtCountdown.text = $"Game bắt đầu sau\n{time}s";
                    await UniTask.SwitchToThreadPool();

                    await UniTask.Delay(1000);
                    time--;
                }

                await UniTask.SwitchToMainThread();
                txtCountdown.text = $"Game bắt đầu sau\n0s";
                await UniTask.SwitchToThreadPool();
            });
        }

        private void OnEnable() {
            GameClient client = GameManager.Instance.Client;

            if (client.IsHost) {
                txtPort.gameObject.SetActive(true);
                txtPort.text = $"PORT: {GameManager.Instance.Server.GetServerPort()}";
            } else {
                txtPort.gameObject.SetActive(false);
            }

            PlayerInfo[] players = client.LobbyPlayers;
            for (int i = 0; i < players.Length; i++) {
                PlayerInfo player = players[i];

                if (player == null) {
                    this.players[i].SetActive(false);
                } else {
                    LoadPlayer(i, player, client.ClientPlayer.IsSamePlayer(player), client.HostPlayerName.ToLower() == player.PlayerName.ToLower());
                }
            }

            if (!client.IsHost) {
                btnNextMap.gameObject.SetActive(false);
                btnPrevMap.gameObject.SetActive(false);

                btnStart.gameObject.SetActive(false);

                var pos = btnQuit.transform.localPosition;
                pos.x = 0;
                btnQuit.transform.localPosition = pos;
            }

            LoadMap(client.SelectedMapId);
        }

        private void LoadMap(string mapId) {
            MapData map = GameManager.Instance.MapDatas.Get(mapId);
            if (map == null) {
                txtMapName.text = "???";
            } else {
                imgMap.sprite = map.Overview;
                imgMap.preserveAspect = true;

                txtMapName.text = map.Name;
            }
        }

        private void LoadPlayer(int playerIdx, PlayerInfo player, bool isClientPlayer, bool isHost) {
            players[playerIdx].SetActive(true);

            players[playerIdx].GetComponentInChildren<TMP_Text>().text = player.PlayerName + (isHost ? " [H]" : "");
            players[playerIdx].GetComponentInChildren<TMP_Text>().color = isClientPlayer ? new Color(34.0f / 255, 139.0f / 255, 34.0f / 255) : Color.red;

            CharacterBuilder characterBuilder = players[playerIdx].GetComponentInChildren<CharacterBuilder>();

            var hairStyle = player.GetHairStyle();
            characterBuilder.Hair = $"{hairStyle.Item1}/{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            var helmetStyle = player.GetHelmetStyle();
            characterBuilder.Helmet = $"{helmetStyle.Item1}/{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            var maskStyle = player.GetMaskStyle();
            characterBuilder.Mask = $"{maskStyle.Item1}/{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            var armorStyle = player.GetArmorStyle();
            characterBuilder.Armor = $"{armorStyle.Item1}/{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            characterBuilder.Rebuild();
        }

        private void HandlePlayerLeft(string playerName) {
            for (int i = 0; i < _client.LobbyPlayers.Length; i++) {
                players[i].gameObject.SetActive(_client.LobbyPlayers[i] != null);
            }
        } 
    }
}
