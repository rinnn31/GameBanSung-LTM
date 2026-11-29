using Cysharp.Threading.Tasks;
using GunGunAZ.GameCore;
using GunGunAZ.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Game {
    public class EndgameUI : MonoBehaviour {
        public TMP_Text txtTitle;
        public TMP_Text txtCountdown;
        public Button btnMenu;
        public Button btnLobby;

        public GameObject platesLayout;
        public GameObject messagesLayout;
        public GameObject indicators;

        private void Start() {
            btnMenu.onClick.AddListener(OnBtnMenuClicked);
            btnLobby.onClick.AddListener(OnBtnLobbyClicked);
        }

        public void Show(string wonPlayer, Color playerColor) {
            platesLayout.SetActive(false);
            messagesLayout.SetActive(false);
            indicators.SetActive(false);

            if (string.IsNullOrEmpty(wonPlayer)) {
                txtTitle.text = "<color=#FF9838>HOÀ</color>";
                txtTitle.fontSize = 100;
            } else {
                txtTitle.text = $"<color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{wonPlayer}</color>\n         winnnnn";
                txtTitle.fontSize = 80;
            }

            UniTask.RunOnThreadPool(async () => {
                int time = 10;
                while (time > 0) {
                    await UniTask.SwitchToMainThread();
                    txtCountdown.text = $"Tự động quay trở lại phòng chờ sau\n{time}s";
                    await UniTask.SwitchToThreadPool();

                    await UniTask.Delay(1000);
                    time--;
                }

                txtCountdown.text = $"Tự động quay trở lại phòng chờ sau\n{time}s";

                OnBtnLobbyClicked();
            });
        }

        private void OnBtnMenuClicked() {
            GameManager.Instance.Client.LeaveToMenu();
            SceneTransitionManager.Instance.LoadScene("MenuScene");
        }

        private void OnBtnLobbyClicked() {
            if (GameManager.Instance.Client.ReturnToLobby()) {
                SceneTransitionManager.Instance.LoadScene("LobbyScene");

            } else {
                OnBtnMenuClicked();
            }
        }

    }
}
