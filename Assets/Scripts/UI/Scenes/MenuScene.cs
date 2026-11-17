using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore;
using GunGunAZ.Shared.Player;
using GunGunAZ.UI.Widgets;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Scenes {
    public class MenuScene : MonoBehaviour {
        public Button btnCreateRoom;
        public Button btnJoinRoom;
        public Button btnCustomize;
        public Button btnQuit;
        public StateReportWidget stateReportWidget;
        public JoinRoomWidget joinRoomWidget;

        public CharacterBuilder characterBuilder;
        public TMP_Text txtPlayerName;

        private void Start() {
            gameObject.SetActive(true);
            joinRoomWidget.gameObject.SetActive(false);
            stateReportWidget.gameObject.SetActive(false);

            btnCreateRoom.onClick.AddListener(CreateRoom);
            btnJoinRoom.onClick.AddListener(() => {
                joinRoomWidget.gameObject.SetActive(true);
                gameObject.SetActive(false);
            });
            btnQuit.onClick.AddListener(() => {
                Application.Quit();
            });
            btnCustomize.onClick.AddListener(() => {
                SceneManager.LoadScene("CustomizeScene");
            });

            joinRoomWidget.JoinRoomPressed += (host, port) => JoinRoom(host, port);
            joinRoomWidget.WidgetClosed += () => gameObject.SetActive(true);
            LoadPlayerData();
        }

        private void LoadPlayerData() {
            PlayerData playerData = PlayerData.FromPrefs();
            txtPlayerName.text = playerData.PlayerName;

            var hairStyle = playerData.GetHairStyle();
            characterBuilder.Hair = $"{hairStyle.Item1}/{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            var helmetStyle = playerData.GetHelmetStyle();
            characterBuilder.Helmet = $"{helmetStyle.Item1}/{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            var maskStyle = playerData.GetMaskStyle();
            characterBuilder.Mask = $"{maskStyle.Item1}/{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            var armorStyle = playerData.GetArmorStyle();
            characterBuilder.Armor = $"{armorStyle.Item1}/{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            characterBuilder.Rebuild();
        }

        private void CreateRoom() {
            GameServer server = GameManager.Instance.Server;
            if (server == null) {
                return;
            }

            gameObject.SetActive(false);
            stateReportWidget.SetStatus("Đang tạo phòng...", StateType.Cancellable, () => { gameObject.SetActive(true); });
            if (server.Start(GameManager.Instance.MapDatas, GameManager.Instance.Items) && server.GetServerPort() > 0 ) {
                Debug.Log("Tạo phòng thành công: " + server.GetServerPort());
                JoinRoom("127.0.0.1", server.GetServerPort());
            } else {
                stateReportWidget.SetStatus("Lỗi tạo phòng", StateType.Result);
            }
        }

        private void JoinRoom(string host, int port) {
            GameClient client = GameManager.Instance.Client;
            if (client == null) { return; }

            gameObject.SetActive(false);
            joinRoomWidget.gameObject.SetActive(false);

            stateReportWidget.SetStatus("Đang kết nối đến phòng...", StateType.Uncancellable);

            Action tempConnectedHandler = () => {
                stateReportWidget.SetStatus("Kết nối thành công, đang vào phòng...", StateType.Uncancellable);
            };
            Action<string> tempDisconnectedHandler = (reason) => {
                stateReportWidget.SetStatus("Lỗi kết nối: " + reason, StateType.Result, () => {
                    client.Close();
                    gameObject.SetActive(true);
                });
            };
            void tempJoinAccepted() {
                client.Connected -= tempConnectedHandler;
                client.Disconnected -= tempDisconnectedHandler;
                client.JoinAccepted -= tempJoinAccepted;

                SceneManager.LoadScene("LobbyScene");
            };

            client.Connected += tempConnectedHandler;
            client.Disconnected += tempDisconnectedHandler;
            client.JoinAccepted += tempJoinAccepted;

            client.Connect(host, port, PlayerData.FromPrefs());
        }
    }
}
