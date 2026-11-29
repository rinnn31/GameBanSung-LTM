using Assets.PixelFantasy.Common.Scripts;
using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Game;
using TMPro;
using UnityEngine;

namespace GunGunAZ.UI.Views {
    public class PlayerController : MonoBehaviour {
        public Character character;
        public TMP_Text txtPlayerName;
        public float aimingAngle;
        public float characterSpriteWidthRatio = 0.2f;
        public JumpVFX jumpVFX;
        public DustEffectManager dustEffectManager;
        public AudioSource sfxSource;
        public AudioClip jumpSFX;

        public System.Action<Sprite, Vector3, Quaternion, Vector3, bool, int, int> OnGunDiscarded;

        public string PlayerName { get; private set; }
        public Color PlayerColor { get; private set; }

        private static readonly int RUN_ANIMATOR = Animator.StringToHash("Run");
        private static readonly int FIRE_ANIMATOR = Animator.StringToHash("PowerFire");
        private static readonly int READY_ANIMATOR = Animator.StringToHash("Ready");
        private static readonly int IDLE_ANIMATOR = Animator.StringToHash("Idle");

        private bool _isRunning = false;
        private AudioClip _fireSfx;
        private bool _wasGrounded;
        private float _prevVy;
        private float _runDustTimer;
        private float _lastSnapshotTime;

        private AudioSource ActiveSfxSource => sfxSource != null ? sfxSource : character.AudioSource;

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

            const float baseCharacterRatio = 22f / 64f;
            float spriteHeight = character.Body.sprite.bounds.size.y;
            float scale = GameConfig.PlayerSize.y / (spriteHeight * baseCharacterRatio);
            transform.localScale = new Vector3(scale, scale, 1f);

            character.Firearm.Renderer.enabled = true;
        }

        public void SetGun(Sprite gunSprite, AudioClip fireSfx, AudioClip reloadSfx, bool tossOldGun = true) {
            SpriteRenderer firearmRenderer = character.Firearm.Renderer;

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

            AudioSource source = ActiveSfxSource;
            if (reloadSfx != null && tossOldGun && source != null) {
                source.pitch = Mathf.Clamp(Mathf.Max(1f, reloadSfx.length / GameConfig.WeaponSwapDelay), 1f, 3f);
                source.PlayOneShot(reloadSfx);
            }
        }

        public void PlayFiringAnimation() {
            character.Firearm.Animator.SetTrigger(FIRE_ANIMATOR);

            AudioSource source = ActiveSfxSource;
            if (_fireSfx != null && source != null) {
                source.pitch = Random.Range(0.95f, 1.05f);
                source.PlayOneShot(_fireSfx);
            }
        }

        public void HandlePlayerState(PlayerSnapshot snapshot) {
            float now = Time.time;
            float dt = _lastSnapshotTime > 0f ? (now - _lastSnapshotTime) : Time.deltaTime;
            _lastSnapshotTime = now;

            character.Body.transform.localScale = new Vector3(snapshot.FacingRight ? 1f : -1f, 1f, 1f);

            bool isGrounded = (snapshot.Flags & (byte)Flags.OnGround) == (byte)Flags.OnGround;
            Vector2 worldPos = transform.parent != null
                ? (Vector2)transform.parent.TransformPoint(snapshot.Position)
                : snapshot.Position;

            if (dustEffectManager != null) {
                if (isGrounded && !_wasGrounded && _prevVy <= -0.5f) {
                    dustEffectManager.EmitLandDust(worldPos, _prevVy);
                    _runDustTimer = 0.12f;

                    sfxSource?.PlayOneShot(jumpSFX, 0.6f);
                }

                if (isGrounded) {
                    if (Mathf.Abs(snapshot.Velocity.x) > 0.4f) {
                        _runDustTimer -= dt;
                        if (_runDustTimer <= 0f) {
                            dustEffectManager.EmitRunDust(worldPos, snapshot.Velocity.x);
                            _runDustTimer = 0.14f;
                        }
                    } else {
                        _runDustTimer = 0f;
                    }
                }
            }

            _wasGrounded = isGrounded;
            _prevVy = snapshot.Velocity.y;

            float gunAngle = (snapshot.Flags & (byte)Flags.Aiming) == (byte)Flags.Aiming
                ? aimingAngle
                : -20f;

            character.Firearm.Transform.localRotation = Quaternion.Euler(0f, 0f, gunAngle);

            bool isRunning = isGrounded && Mathf.Abs(snapshot.Velocity.x) > 0.05f;
            if (isRunning) {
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
                jumpVFX.Play(snapshot.Position);
            }

            gameObject.transform.localPosition = new Vector3(snapshot.Position.x, snapshot.Position.y, 0f);
        }
    }
}