using GunGunAZ.GameCore;
using GunGunAZ.UI.Views;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Game {
    public class OffscreenIndicatorManager : MonoBehaviour {
        [Serializable]
        public class Indicator {
            public RectTransform root;
            public Image imgArrow;
            public TMP_Text txtDistance;
        }

        public Camera cam;
        public float margin = 60f;
        public float labelOffset = 50f;
        public Indicator[] indicators;

        private List<PlayerController> _players;

        public void Inititalize(List<PlayerController> players) {
            _players = players;
            for (int i = 0; i < _players.Count; i++) {
                indicators[i].txtDistance.color = Color.white;
                indicators[i].imgArrow.color = _players[i].PlayerColor;
            }
        }

        void LateUpdate() {
            if (_players == null) {
                return;
            }

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 half = new Vector2(center.x - margin, center.y - margin);
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector3 cp = cam.transform.position;

            for (int i = 0; i < _players.Count; i++) {

                Indicator indicator = indicators[i];
                PlayerController players = _players[i];

                if (players == null || !players.gameObject.activeSelf) {
                    SetActive(indicator, false);
                    continue;
                }

                Vector3 target = players.transform.position + Vector3.up * GameConfig.PlayerSize.y * 0.5f;
                float dx = Mathf.Max(0f, Mathf.Abs(target.x - cp.x) - halfW);
                float dy = Mathf.Max(0f, Mathf.Abs(target.y - cp.y) - halfH);

                if (dx <= 0f && dy <= 0f) {
                    SetActive(indicator, false);
                    continue;
                }

                Vector3 sp = cam.WorldToScreenPoint(target);
                Vector2 dir = new Vector2(sp.x - center.x, sp.y - center.y);
                float sx = Mathf.Abs(dir.x) > 0.001f ? half.x / Mathf.Abs(dir.x) : float.MaxValue;
                float sy = Mathf.Abs(dir.y) > 0.001f ? half.y / Mathf.Abs(dir.y) : float.MaxValue;
                Vector2 pos = center + dir * Mathf.Min(sx, sy);
                Vector2 n = dir.normalized;

                SetActive(indicator, true);
                indicator.root.position = new Vector3(pos.x, pos.y, 0f);
                indicator.imgArrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg + 45f); // Ảnh ban đầu xoay về góc -45 độ
                indicator.txtDistance.rectTransform.anchoredPosition = -n * labelOffset;

                string text = Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy) * GameConfig.PixelsPerUnit) + "m";
                if (indicator.txtDistance.text != text) {
                    indicator.txtDistance.text = text;
                }
            }
        }

        static void SetActive(Indicator indicator, bool active) {
            if (indicator.root.gameObject.activeSelf != active) {
                indicator.root.gameObject.SetActive(active);
            }
        }
    }
}
