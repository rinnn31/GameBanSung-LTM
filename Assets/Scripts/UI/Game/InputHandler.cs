using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class InputHandler : MonoBehaviour {
        public PauseUI pauseUI;

        private bool _controlDisabled = false;
        private bool _escPressed = false;
        private GameClient _client;

        private const float INPUT_INTERVAL = 1f / 30f;
        private float _inputTimer;

        public void SetControlState(bool controlDisabled) {
            if (_controlDisabled == controlDisabled) return;
            _controlDisabled = controlDisabled;
            if (controlDisabled && _client != null) {
                _client.SendInput(new InputState(), true);
            }
        }

        private void Start() {
            _client = GameManager.Instance.Client;
            _inputTimer = 0f;

            _client.GameEnded += (s) => {
                pauseUI.gameObject.SetActive(false);
            };
        }

        private void Update() {
            if (Input.GetKeyDown(KeyCode.Escape)) {
                _escPressed = true;
            }

            if (_escPressed && Input.GetKeyUp(KeyCode.Escape)) {
                _escPressed = false;
                pauseUI.gameObject.SetActive(!pauseUI.gameObject.activeSelf);
            }

            SetControlState(pauseUI.gameObject.activeSelf);

            if (_controlDisabled || _client == null) {
                return;
            }

            _inputTimer += Time.deltaTime;
            if (_inputTimer < INPUT_INTERVAL) {
                return;
            }

            _inputTimer -= INPUT_INTERVAL;

            bool leftKey = Input.GetKey(KeyCode.A);
            bool rightKey = Input.GetKey(KeyCode.D);
            bool jumpKey = Input.GetKey(KeyCode.W);
            bool downKey = Input.GetKey(KeyCode.S);
            bool fireKey = Input.GetKey(KeyCode.F);
            bool throwKey = Input.GetKey(KeyCode.X);

            InputState inputState = new InputState() {
                LeftKeyPressed = leftKey,
                RightKeyPressed = rightKey,
                JumpKeyPressed = jumpKey,
                DownKeyPressed = downKey,
                FireKeyPressed = fireKey,
                MineKeyPressed = throwKey
            };
            _client.SendInput(inputState);
        }
    }
}