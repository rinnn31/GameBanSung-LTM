using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Menu {
    public class MessageBox : MonoBehaviour {
        public Button btnAction;
        public TMP_Text txtStatus;


        public void SetStatus(string status, Action onClose = null) {
            gameObject.SetActive(true);

            btnAction.gameObject.SetActive(true);
            btnAction.GetComponentInChildren<TMP_Text>().text = "OK";

            btnAction.onClick.RemoveAllListeners();
            btnAction.onClick.AddListener(() => {
                gameObject.SetActive(false);
                onClose?.Invoke();
            });
        }
    }
}
