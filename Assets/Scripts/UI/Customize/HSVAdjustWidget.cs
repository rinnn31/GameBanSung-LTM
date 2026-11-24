using System;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Customize {
    public class HSVAdjustWidget : MonoBehaviour {
        public Button btnBackground;
        public Slider sliderH;
        public Slider sliderS;
        public Slider sliderV;
        public GameObject realPopup;

        public string target = null;

        public event Action<string, int, int, int> ValueChanged;

        public void Show(string target, int h, int s, int v, float posX, float posY) {
            gameObject.SetActive(true);

            this.target = target;

            if (sliderH != null) {
                sliderH.value = Math.Clamp(h, -180, 180);
            }
            if (sliderH != null) {
                sliderS.value = Math.Clamp(s, -100, 100);
            }
            if (sliderV != null) {
                sliderV.value = Math.Clamp(v, -100, 100);
            }

            realPopup.transform.localPosition = new Vector3(posX, posY);
        }

        private void Start() {
            btnBackground.onClick.AddListener(() => {
                gameObject.SetActive(false);
            });

            sliderH.onValueChanged.AddListener(v => {
                if (target != null) {
                    ValueChanged?.Invoke(target, (int)sliderH.value, (int)sliderS.value, (int)sliderV.value);
                }
            });
            sliderS.onValueChanged.AddListener(v => {
                if (target != null) {
                    ValueChanged?.Invoke(target, (int)sliderH.value, (int)sliderS.value, (int)sliderV.value);
                }
            });
            sliderV.onValueChanged.AddListener(v => {
                if (target != null) {
                    ValueChanged?.Invoke(target, (int)sliderH.value, (int)sliderS.value, (int)sliderV.value);
                }
            });
        }
    }
}
