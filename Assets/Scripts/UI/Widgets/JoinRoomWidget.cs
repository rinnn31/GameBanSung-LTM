using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Widgets {
    public class JoinRoomWidget : MonoBehaviour {
        public TMP_InputField InpHost;
        public TMP_InputField InpPort;
        public Button BtnCancel;
        public Button BtnJoin;
        public GameObject PnStateDialog;

        public event Action<string, int> JoinRoomPressed;
        public event Action WidgetClosed;

        private void Start() {
            BtnJoin.onClick.AddListener(() => {
                string hostStr = InpHost.text;
                string portStr = InpPort.text;
                int port = 0;
                if (string.IsNullOrEmpty(hostStr) || string.IsNullOrEmpty(portStr) || !int.TryParse(portStr, out port) || port <= 0 || port > 65565) {
                    return;
                }

                JoinRoomPressed?.Invoke(hostStr, port);
            });
            BtnCancel.onClick.AddListener(() => {
                gameObject.SetActive(false);
                WidgetClosed?.Invoke();
            });
        }
    }
}
