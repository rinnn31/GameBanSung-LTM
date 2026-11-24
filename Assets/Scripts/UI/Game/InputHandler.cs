using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class InputHandler : MonoBehaviour {
        private bool _controlDisabled = false;
        private GameClient _client;

        private const float INPUT_INTERVAL = 1f / 30f;
        private float _inputTimer;

        public void SetControlState(bool controlDisabled) {
            _controlDisabled = controlDisabled;
            if (controlDisabled) {
                // Gửi lại trạng thái không điều khiển cho server biết để tránh di chuyển do trạng thái cũ
                _client.SendInput(new InputState(), true);
            }
        }

        private void OnEnable() {
            _client = GameManager.Instance.Client;
            _inputTimer = 0f;
        }

        private void Update() {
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
            bool jumpKey = Input.GetKey(KeyCode.Space);
            bool downKey = Input.GetKey(KeyCode.S);
            bool fireKey = Input.GetKey(KeyCode.F);

            InputState inputState = new InputState() {
                LeftKeyPressed = leftKey,
                RightKeyPressed = rightKey,
                JumpKeyPressed = jumpKey,
                DownKeyPressed = downKey,
                FireKeyPressed = fireKey
            };
            _client.SendInput(inputState);
        }
    }
}