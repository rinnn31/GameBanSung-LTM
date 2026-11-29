using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Common {
    [RequireComponent(typeof(AudioSource))]
    public class BackgroundMusicPlayer : MonoBehaviour {
        public List<AudioClip> bgmList = new List<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.5f;

        private AudioSource _audioSource;
        private int _lastIndex = -1;

        public AudioSource Source => _audioSource;

        private void Awake() {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.loop = false;
            _audioSource.playOnAwake = false;
            _audioSource.volume = volume;
        }

        private void Start() {
            PlayNextRandom();
        }

        private void Update() {
            if (bgmList.Count == 0) return;

            if (!_audioSource.isPlaying && Application.isFocused) {
                PlayNextRandom();
            }
        }

        public void PlayNextRandom() {
            if (bgmList == null || bgmList.Count == 0) return;

            int nextIndex = 0;
            if (bgmList.Count > 1) {
                nextIndex = _lastIndex;
                while (nextIndex == _lastIndex) {
                    nextIndex = Random.Range(0, bgmList.Count);
                }
            }

            _lastIndex = nextIndex;
            _audioSource.clip = bgmList[nextIndex];
            _audioSource.volume = volume;
            _audioSource.Play();
        }
    }
}