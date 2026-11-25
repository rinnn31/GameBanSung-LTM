using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class MessageBoxManager : MonoBehaviour {
        private sealed class ActiveMessage {
            public GameObject messageObj;
            public float ExpireAt;

            public ActiveMessage(GameObject messageObj, float expireAt) {
                this.messageObj = messageObj;
                ExpireAt = expireAt;
            }
        }

        public TMP_Text txtMessagePrefab;
        public int maxMessage = 5;
        public float messageDuration = 3;

        private LinkedList<ActiveMessage> _activeMessages = new LinkedList<ActiveMessage>();

        private void PushMessage(string message) {
            while (_activeMessages.Count >= maxMessage) {
                ActiveMessage oldest = _activeMessages.First.Value;
                _activeMessages.RemoveFirst();
                if (oldest.messageObj != null) {
                    Destroy(oldest.messageObj);
                }
            }

            TMP_Text instance = Instantiate<TMP_Text>(txtMessagePrefab, transform);
            instance.text = message;

            instance.transform.SetAsLastSibling();

            _activeMessages.AddLast(new ActiveMessage(instance.gameObject, Time.time + messageDuration));
        }

        public void AddPlayerLeftMessage(string playerName, Color playerColor) {
            PushMessage($"<color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{playerName}</color> đã rời khỏi trận");
        }

        public void AddPlayerDiedMessage(string playerName, Color playerColor, string sourcePlayer, Color sourcePlayerColor) {
            if (string.IsNullOrEmpty(sourcePlayer)) {
                PushMessage($"<color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{playerName}</color> đã rơi xuống vực");
            } else {
                if (playerName.Equals(sourcePlayer)) {
                    PushMessage($"<color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{playerName}</color> đã tự bóp bản thân");
                } else {
                    PushMessage($"<color=#{ColorUtility.ToHtmlStringRGB(sourcePlayerColor)}>{sourcePlayer}</color> đã hạ <color=#{ColorUtility.ToHtmlStringRGB(playerColor)}>{playerName}</color>");
                }

            }

        }

        private void Update() {
            while (_activeMessages.First != null && _activeMessages.First.Value.ExpireAt <= Time.time) {
                ActiveMessage oldest = _activeMessages.First.Value;
                _activeMessages.RemoveFirst();
                if (oldest.messageObj != null) {
                    Destroy(oldest.messageObj);
                }
            }
        }
    }
}
