using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Common {
    [RequireComponent(typeof(AudioSource))]
    public class UIButtonSfxManager : MonoBehaviour {
        public AudioClip clickSfx;
        [Range(0f, 1f)] public float volume = 0.8f;

        private AudioSource _audioSource;
        private readonly HashSet<Button> _registeredButtons = new HashSet<Button>();

        public AudioSource Source => _audioSource;

        private void Awake() {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
        }

        private void Start() {
            RegisterAllButtons();
        }

        public void RegisterAllButtons() {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++) {
                RegisterButton(buttons[i]);
            }
        }

        public void RegisterButton(Button button) {
            if (button == null || _registeredButtons.Contains(button)) return;

            _registeredButtons.Add(button);
            button.onClick.AddListener(PlayClick);
        }

        public void PlayClick() {
            if (clickSfx != null && _audioSource != null) {
                _audioSource.PlayOneShot(clickSfx, volume);
            }
        }
    }
}