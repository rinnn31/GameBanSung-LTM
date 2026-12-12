using System.Threading;
using Cysharp.Threading.Tasks;
using GunGunAZ.GameCore;
using GunGunAZ.UI.Common;
using TMPro;
using UnityEngine;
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

        private CancellationTokenSource _countdownCts;
        private bool _hasLeft;

        private void Start() {
            btnMenu.onClick.AddListener(OnBtnMenuClicked);
            btnLobby.onClick.AddListener(OnBtnLobbyClicked);
        }

        private void OnDestroy() {
            CancelCountdown();
        }

        public void Show(string wonPlayer, Color playerColor) {
            platesLayout.SetActive(false);
            messagesLayout.SetActive(false);
            indicators.SetActive(false);

            if (string.IsNullOrEmpty(wonPlayer)) {
                txtTitle.text = "<color=#FF9838>HOÀ</color>";
                txtTitle.fontSize = 100;
            } else {
                txtTitle.text = $"<color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{wonPlayer}</color>\n         winnnnnn";
                txtTitle.fontSize = 80;
            }

            CancelCountdown();
            _countdownCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            CountdownRoutine(_countdownCts.Token).Forget();
        }

        private async UniTaskVoid CountdownRoutine(CancellationToken token) {
            for (int time = 10; time >= 0; time--) {
                txtCountdown.text = $"Tự động quay trở lại phòng chờ sau\n{time}s";
                if (time == 0) break;

                bool canceled = await UniTask.Delay(1000, DelayType.UnscaledDeltaTime, cancellationToken: token)
                    .SuppressCancellationThrow();
                if (canceled) return;
            }

            OnBtnLobbyClicked();
        }

        private void CancelCountdown() {
            if (_countdownCts == null) return;
            _countdownCts.Cancel();
            _countdownCts.Dispose();
            _countdownCts = null;
        }

        private void OnBtnMenuClicked() {
            if (_hasLeft) return;
            _hasLeft = true;
            CancelCountdown();

            GameManager.Instance.Client.LeaveToMenu();
            SceneTransitionManager.Instance.LoadScene("MenuScene");
        }

        private void OnBtnLobbyClicked() {
            if (_hasLeft) return;
            _hasLeft = true;
            CancelCountdown();

            if (GameManager.Instance.Client.ReturnToLobby()) {
                SceneTransitionManager.Instance.LoadScene("LobbyScene");
            } else {
                GameManager.Instance.Client.LeaveToMenu();
                SceneTransitionManager.Instance.LoadScene("MenuScene");
            }
        }
    }
}