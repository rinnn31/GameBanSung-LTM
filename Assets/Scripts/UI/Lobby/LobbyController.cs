using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using Cysharp.Threading.Tasks;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Common;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Lobby {
    public class LobbyController : MonoBehaviour {
        public TMP_Text txtPort;

        public List<GameObject> players;

        public Button btnQuit;
        public Button btnStart;
        public Button btnAddBot;

        public Button btnPrevMap;
        public Button btnNextMap;
        public TMP_Text txtMapName;
        public Image imgMap;

        private volatile bool _countdown = false;
        private GameClient _client;

        private void Awake() {
            _client = GameManager.Instance.Client;

            _client.PlayerJoined += HandlePlayerJoined;
            _client.MapChanged += LoadMap;
            _client.PlayerLeft += HandlePlayerLeft;
            _client.GameStarting += HandleGameStarting;
            _client.GameCountdownAborted += HandleGameCountdownAborted;
            _client.GameStarted += HandleGameStarted;
            _client.Disconnected += HandleDisconnected;

            btnNextMap.onClick.AddListener(() => _client.SendChangeMap(1));
            btnPrevMap.onClick.AddListener(() => _client.SendChangeMap(-1));

            btnStart.onClick.AddListener(() => _client.SendStartGame());
            btnQuit.onClick.AddListener(() => {
                _client.LeaveToMenu();
                SceneTransitionManager.Instance.LoadScene("MenuScene");
            });

            btnAddBot.onClick.AddListener(() => {
                _client.AddBot();
            });

            players.ForEach(p => {
                p.GetComponentInChildren<Button>(true).onClick.AddListener(() => {
                    string playerName = p.GetComponentInChildren<TMP_Text>().text;
                    if (playerName.StartsWith("[H]")) {
                        playerName = playerName.Substring(3);
                    }
                    _client.KickPlayer(playerName);
                });
            });
        }

        private void HandleDisconnected(string obj) {
            SceneTransitionManager.Instance.LoadScene("MenuScene");
        }

        private void OnDestroy() {
            _client.PlayerJoined -= HandlePlayerJoined;
            _client.MapChanged -= LoadMap;
            _client.PlayerLeft -= HandlePlayerLeft;
            _client.GameStarting -= HandleGameStarting;
            _client.PlayerLeft -= HandlePlayerLeft;
            _client.GameStarted -= HandleGameStarted;
            _client.Disconnected -= HandleDisconnected;
        }

        private void HandlePlayerJoined(int playerIdx, PlayerInfo playerInfo) {
            LoadPlayer(playerIdx, playerInfo, false, false);
        }

        private void ToggleState(bool enable) {
            // Chỉ host mới có thể bắt đầu game, nếu không phải host thì nút này chỉ hiển thị đếm ngược
            btnStart.interactable = enable && _client.IsHost;
            btnQuit.interactable = enable;
            btnNextMap.interactable = enable;
            btnPrevMap.interactable = enable;
            btnAddBot.interactable = enable;
            players.ForEach(p => {
                p.GetComponentInChildren<Button>(true).gameObject.SetActive(enable);
            });
        }

        private void HandleGameStarted() {
            SceneTransitionManager.Instance.LoadScene("MainGameScene");
        }

        private void HandleGameCountdownAborted() {
            _countdown = false;
            btnStart.GetComponentInChildren<TMP_Text>().text = _client.IsHost ? "Bắt đầu" : "";

            ToggleState(true);
        }

        private void HandleGameStarting(int obj) {
            ToggleState(false);

            _countdown = true;

            TMP_Text btnText = btnStart.GetComponentInChildren<TMP_Text>();

            UniTask.RunOnThreadPool(async () => {
                int time = obj;
                while (time > 0) {
                    if (!_countdown) return;

                    await UniTask.SwitchToMainThread();
                    btnText.text = $"Bắt đầu sau {time}s";
                    await UniTask.SwitchToThreadPool();

                    await UniTask.Delay(1000);
                    time--;
                }

                await UniTask.SwitchToMainThread();
                btnText.text = $"Bắt đầu sau 0s";
            });
        }

        private void OnEnable() {
            GameClient client = GameManager.Instance.Client;

            if (client.IsHost) {
                txtPort.gameObject.SetActive(true);
                txtPort.text = $"- ID: {GameManager.Instance.Server.GetServerPort()}";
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

                btnStart.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                btnStart.interactable = false;
                btnStart.GetComponentInChildren<TMP_Text>().text = "";
                btnStart.GetComponentInChildren<TMP_Text>().color = new Color(0f, 0f, 0f);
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

            players[playerIdx].GetComponentInChildren<TMP_Text>().text = (isHost ? "[H]" : "") + player.PlayerName;
            players[playerIdx].GetComponentInChildren<TMP_Text>().color = isClientPlayer ? new Color(34.0f / 255, 139.0f / 255, 34.0f / 255) : Color.black;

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

            Button btnKick = players[playerIdx].GetComponentInChildren<Button>(true);
            btnKick?.gameObject.SetActive(_client.IsHost && playerIdx != 0);

            // Nếu là host thì hiện nút thêm bot ở slot trống
            btnAddBot.gameObject.SetActive(false);
            if (_client.IsHost) {
                for (int i = 0; i < _client.LobbyPlayers.Length; i++) {
                    if (_client.LobbyPlayers[i] == null) {
                        btnAddBot.gameObject.SetActive(true);
                        btnAddBot.transform.SetParent(players[i].transform.parent);
                        btnAddBot.transform.localPosition = Vector3.zero;
                        return;
                    }
                }
            }
        }

        private void HandlePlayerLeft(string playerName) {
            for (int i = 0; i < _client.LobbyPlayers.Length; i++) {
                players[i].gameObject.SetActive(_client.LobbyPlayers[i] != null);
            }
            // Nếu là host thì hiện nút thêm bot ở slot trống
            btnAddBot.gameObject.SetActive(false);
            if (_client.IsHost) {
                for (int i = 0; i < _client.LobbyPlayers.Length; i++) {
                    if (_client.LobbyPlayers[i] == null) {
                        btnAddBot.gameObject.SetActive(true);
                        btnAddBot.transform.SetParent(players[i].transform.parent);
                        btnAddBot.transform.localPosition = Vector3.zero;
                        return;
                    }
                }
            }
        } 
    }
}
