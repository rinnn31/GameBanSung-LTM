using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Common;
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
        public MessageBox messageBox;
        public JoinRoomWidget joinRoomWidget;

        private void Start() {
            gameObject.SetActive(true);
            joinRoomWidget.gameObject.SetActive(false);
            messageBox.gameObject.SetActive(false);

            btnCreateRoom.onClick.AddListener(CreateRoom);
            btnJoinRoom.onClick.AddListener(() => {
                joinRoomWidget.gameObject.SetActive(true);
            });
            btnQuit.onClick.AddListener(() => {
                Application.Quit();
            });
            btnCustomize.onClick.AddListener(() => {
                SceneTransitionManager.Instance.LoadScene("CustomizeScene");
            });

            joinRoomWidget.JoinRoomPressed += (host, port) => JoinRoom(host, port);
        }

        private void CreateRoom() {
            GameServer server = GameManager.Instance.Server;
            if (server == null) {
                return;
            }

            gameObject.SetActive(false);
            messageBox.SetStatus("Đang tạo phòng...", false);
            if (server.Start() && server.GetServerPort() > 0 ) {
                Debug.Log("Tạo phòng thành công: " + server.GetServerPort());
                JoinRoom("127.0.0.1", server.GetServerPort());
            } else {
                messageBox.SetStatus("Lỗi tạo phòng", true);
            }
        }

        private void JoinRoom(string host, int port) {
            GameClient client = GameManager.Instance.Client;
            if (client == null) {
                return;
            }

            joinRoomWidget.gameObject.SetActive(false);

            messageBox.SetStatus(
                "Đang kết nối đến phòng...",
                false
            );

            Action tempConnectedHandler = () => {
                messageBox.SetStatus(
                    "Đang tham gia phòng...",
                    false
                );
            };

            Action<string> tempDisconnectedHandler = null;
            tempDisconnectedHandler = reason => {
                client.Connected -= tempConnectedHandler;
                client.Disconnected -= tempDisconnectedHandler;
                client.JoinAccepted -= tempJoinAccepted;

                client.Close();

                messageBox.SetStatus(
                    "Lỗi kết nối\n" + reason,
                    true
                );
            };

            void tempJoinAccepted() {
                client.Connected -= tempConnectedHandler;
                client.Disconnected -= tempDisconnectedHandler;
                client.JoinAccepted -= tempJoinAccepted;

                SceneTransitionManager.Instance.LoadScene("LobbyScene");
            }

            client.Connected += tempConnectedHandler;
            client.Disconnected += tempDisconnectedHandler;
            client.JoinAccepted += tempJoinAccepted;

            client.Connect(host, port, PlayerInfo.FromPrefs());
        }
    }
}
