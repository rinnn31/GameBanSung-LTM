using Cysharp.Threading.Tasks;
using GunGunAZ.GameCore;
using GunGunAZ.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Game {
    public class PauseUI : MonoBehaviour {
        public Button btnExit;
        public Button btnContinue;

        private void Start() {
            btnExit.onClick.AddListener(OnBtnExitClicked);
            btnContinue.onClick.AddListener(OnBtnContinueClicked);
        }

        private void OnBtnExitClicked() {
            GameManager.Instance.Client.LeaveToMenu();
            SceneTransitionManager.Instance.LoadScene("MenuScene");
        }

        private void OnBtnContinueClicked() {
            gameObject.SetActive(false);
        }

    }
}
