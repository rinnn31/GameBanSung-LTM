using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Widgets {
    public enum StateType {
        Result,
        Cancellable,
        Uncancellable
        
    }
    public class StateReportWidget : MonoBehaviour {
        public Button btnAction;
        public TMP_Text txtStatus;


        public void SetStatus(string status, StateType type, Action onCancelOrClose = null) {
            gameObject.SetActive(true);

            txtStatus.text = status;

            if (type == StateType.Result) {
                btnAction.gameObject.SetActive(true);
                btnAction.GetComponentInChildren<TMP_Text>().text = "OK";

                btnAction.onClick.RemoveAllListeners();
                btnAction.onClick.AddListener(() => {
                    gameObject.SetActive(false);
                    onCancelOrClose?.Invoke();
                });
            } else if (type == StateType.Cancellable) {
                btnAction.gameObject.SetActive(true);
                btnAction.GetComponentInChildren<TMP_Text>().text = "HUỶ";

                btnAction.onClick.RemoveAllListeners();
                btnAction.onClick.AddListener(() => {
                    onCancelOrClose?.Invoke();
                    gameObject.SetActive(false);
                });
            } else {
                btnAction.gameObject.SetActive(false);
            }
        }
    }
}
