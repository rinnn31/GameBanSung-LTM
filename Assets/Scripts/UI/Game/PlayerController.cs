using Assets.PixelFantasy.Common.Scripts;
using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using TMPro;
using UnityEngine;
namespace GunGunAZ.UI.Views {
    public class PlayerController : MonoBehaviour {
        public Character character;
        public TMP_Text txtPlayerName;
        // Góc xoay sprite súng khi đang nhắm bắn, cần tuỳ chỉnh dựa theo ảnh súng
        public float aimingAngle;
        public float characterSpriteWidthRatio = 0.2f;

        private static readonly int RUN_ANIMATOR = Animator.StringToHash("Run");
        private static readonly int FIRE_ANIMATOR = Animator.StringToHash("PowerFire");
        private static readonly int READY_ANIMATOR = Animator.StringToHash("Ready");
        private static readonly int IDLE_ANIMATOR = Animator.StringToHash("Idle");

        private bool _isRunning = false;
        private float _lastAiming = 0;

        public void Initialize(PlayerInfo playerInfo, Color nameColor) {
            txtPlayerName.text = playerInfo.PlayerName;
            txtPlayerName.color = nameColor;

            CharacterBuilder characterBuilder = character.GetComponent<CharacterBuilder>();

            var hairStyle = playerInfo.GetHairStyle();
            characterBuilder.Hair = $"{hairStyle.Item1}/{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            var helmetStyle = playerInfo.GetHelmetStyle();
            characterBuilder.Helmet = $"{helmetStyle.Item1}/{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            var maskStyle = playerInfo.GetMaskStyle();
            characterBuilder.Mask = $"{maskStyle.Item1}/{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            var armorStyle = playerInfo.GetArmorStyle();
            characterBuilder.Armor = $"{armorStyle.Item1}/{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            characterBuilder.Rebuild();

            float scale = GameConfig.PlayerSize.x / (character.Body.sprite.bounds.size.x * characterSpriteWidthRatio);
            transform.localScale = new Vector3(scale, scale, 1f);

            character.Firearm.Renderer.enabled = true;
        }

        public void SetGun(Sprite gunSpirte, AudioClip sfx) {
            character.Firearm.Renderer.sprite = gunSpirte;
            character.AudioSource.clip = sfx;
        }

        public void PlayFiringAnimation() {
            character.Firearm.Animator.SetTrigger(FIRE_ANIMATOR);
            character.AudioSource.Play();
        }

        public void HandlePlayerState(PlayerSnapshot snapshot) {
            character.Body.transform.localScale = new Vector3(snapshot.FacingRight ? 1f : -1f, 1f, 1f);

            float gunAngle = 0;
            if (Input.GetKey(KeyCode.F)) {
                gunAngle = aimingAngle;
            } else {
                gunAngle = aimingAngle - 20;
            }

            if (snapshot.Velocity.x != 0 && (snapshot.Flags & (byte)Flags.OnGround) == (byte)Flags.OnGround) {
                if (!_isRunning) {
                    character.Animator.SetBool(RUN_ANIMATOR, true);

                    character.Animator.SetBool(IDLE_ANIMATOR, false);
                    _isRunning = true;
                }
            } else {
                if (_isRunning) {
                    character.Animator.SetBool(RUN_ANIMATOR, false);

                    character.Animator.SetBool(IDLE_ANIMATOR, true);
                    _isRunning = false;
                }
            }
            character.Animator.SetBool(READY_ANIMATOR, false);

            if ((snapshot.Flags & (byte)Flags.JumpEvent) == (byte)Flags.JumpEvent) {
                EffectManager.Instance.CreateSpriteEffect(character, "Jump", 0, character.transform.parent);
            } else

            gameObject.transform.localPosition = new Vector3(snapshot.Position.x, snapshot.Position.y, 0);
        }

        private void Update() {
            float gunAngle = 0;
            if (Input.GetKey(KeyCode.F)) {
                gunAngle = aimingAngle;
                _lastAiming = Time.realtimeSinceStartup;
            } else if (Time.realtimeSinceStartup - _lastAiming > 2f) {
                gunAngle = gunAngle - 20;
            }

            character.Firearm.Transform.localRotation = Quaternion.Euler(0f, 0f, gunAngle);
        }
    }
}
