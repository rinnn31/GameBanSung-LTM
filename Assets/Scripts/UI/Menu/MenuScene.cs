using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Menu {
    public class MenuScene : MonoBehaviour {
        public Button btnCreateRoom;
        public Button btnJoinRoom;
        public Button btnCustomize;
        public Button btnQuit;
        public MessageBox stateReportWidget;
        public JoinRoomWidget joinRoomWidget;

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
        }

        private void CreateRoom() {
            GameServer server = GameManager.Instance.Server;
            if (server == null) {
                return;
            }

            gameObject.SetActive(false);
            stateReportWidget.SetStatus("Đang tạo phòng...", () => { gameObject.SetActive(true); });
            if (server.Start() && server.GetServerPort() > 0 ) {
                Debug.Log("Tạo phòng thành công: " + server.GetServerPort());
                JoinRoom("127.0.0.1", server.GetServerPort());
            } else {
                stateReportWidget.SetStatus("Lỗi tạo phòng", () => { gameObject.SetActive(true); });
            }
        }

        private void JoinRoom(string host, int port) {
            GameClient client = GameManager.Instance.Client;
            if (client == null) {
                return;
            }

            gameObject.SetActive(false);
            joinRoomWidget.gameObject.SetActive(false);

            //stateReportWidget.SetStatus(
            //    "Đang kết nối đến phòng...",
            //    StateType.Uncancellable
            //);

            Action tempConnectedHandler = () => {
                //stateReportWidget.SetStatus(
                //    "Kết nối thành công, đang vào phòng...",
                //    StateType.Uncancellable
                //);
            };

            Action<string> tempDisconnectedHandler = null;
            tempDisconnectedHandler = reason => {
                client.Connected -= tempConnectedHandler;
                client.Disconnected -= tempDisconnectedHandler;
                client.JoinAccepted -= tempJoinAccepted;

                client.Close();

                stateReportWidget.SetStatus(
                    "Lỗi kết nối: " + reason,
                    () => {
                        gameObject.SetActive(true);
                    }
                );
            };

            void tempJoinAccepted() {
                client.Connected -= tempConnectedHandler;
                client.Disconnected -= tempDisconnectedHandler;
                client.JoinAccepted -= tempJoinAccepted;

                SceneManager.LoadScene("LobbyScene");
            }

            client.Connected += tempConnectedHandler;
            client.Disconnected += tempDisconnectedHandler;
            client.JoinAccepted += tempJoinAccepted;

            client.Connect(host, port, PlayerInfo.FromPrefs());
        }
    }
}
