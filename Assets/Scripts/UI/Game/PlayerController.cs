using Assets.PixelFantasy.Common.Scripts;
using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using TMPro;
using UnityEngine;
using static Unity.VisualScripting.Member;

namespace GunGunAZ.UI.Views {
    public class PlayerController : MonoBehaviour {
        public Character character;
        public TMP_Text txtPlayerName;
        // Góc xoay sprite súng khi đang nhắm bắn, cần tuỳ chỉnh dựa theo ảnh súng
        public float aimingAngle;
        public float characterSpriteWidthRatio = 0.2f;

        public System.Action<Sprite, Vector3, Quaternion, Vector3, bool, int, int> OnGunDiscarded;

        public string PlayerName { get; private set; }
        public Color PlayerColor { get; private set; }

        private static readonly int RUN_ANIMATOR = Animator.StringToHash("Run");
        private static readonly int FIRE_ANIMATOR = Animator.StringToHash("PowerFire");
        private static readonly int READY_ANIMATOR = Animator.StringToHash("Ready");
        private static readonly int IDLE_ANIMATOR = Animator.StringToHash("Idle");

        private bool _isRunning = false;
        private AudioClip _fireSfx;

        public void Initialize(PlayerInfo playerInfo, Color nameColor) {
            txtPlayerName.text = playerInfo.PlayerName;
            txtPlayerName.color = nameColor;

            PlayerName = playerInfo.PlayerName;
            PlayerColor = nameColor;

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

        public void SetGun(Sprite gunSprite, AudioClip fireSfx, AudioClip reloadSfx, bool tossOldGun = true) {
            SpriteRenderer firearmRenderer = character.Firearm.Renderer;

            // Nếu đang cầm súng cũ và nhân vật đang hiện trên sân thì ném khẩu cũ đi
            if (tossOldGun && gameObject.activeInHierarchy && firearmRenderer.sprite != null && firearmRenderer.sprite != gunSprite) {
                bool facingRight = character.Body.transform.localScale.x >= 0f;
                OnGunDiscarded?.Invoke(
                    firearmRenderer.sprite,
                    firearmRenderer.transform.position,
                    firearmRenderer.transform.rotation,
                    firearmRenderer.transform.lossyScale,
                    facingRight,
                    firearmRenderer.sortingLayerID,
                    firearmRenderer.sortingOrder
                );
            }

            character.Firearm.Renderer.sprite = gunSprite;
            _fireSfx = fireSfx;

            // Chạy âm thanh reload khi đổi súng nếu có ném súng cũ
            if (reloadSfx != null && tossOldGun) {
                character.AudioSource.pitch = Mathf.Clamp(Mathf.Max(1f, reloadSfx.length / GameConfig.WeaponSwapDelay), 1f, 3f);
                character.AudioSource.PlayOneShot(reloadSfx);
            }
        }

        public void PlayFiringAnimation() {
            character.Firearm.Animator.SetTrigger(FIRE_ANIMATOR);
            
            if (_fireSfx != null) {
                character.AudioSource.pitch = Random.Range(0.95f, 1.05f);
                character.AudioSource.PlayOneShot(_fireSfx);
            }
        }

        public void HandlePlayerState(PlayerSnapshot snapshot) {
            character.Body.transform.localScale = new Vector3(snapshot.FacingRight ? 1f : -1f, 1f, 1f);

            float gunAngle = 0;
            if ((snapshot.Flags & (byte)Flags.Aiming) == (byte)Flags.Aiming) {
                gunAngle = aimingAngle;
            } else {
                gunAngle = gunAngle - 20;
            }

            character.Firearm.Transform.localRotation = Quaternion.Euler(0f, 0f, gunAngle);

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
            }

            character.Firearm.Transform.localRotation = Quaternion.Euler(0f, 0f, gunAngle);

            gameObject.transform.localPosition = new Vector3(snapshot.Position.x, snapshot.Position.y, 0);
        }
    }
}
