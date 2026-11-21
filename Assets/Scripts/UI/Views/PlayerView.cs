using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore.Data;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Views {
    public class PlayerView : MonoBehaviour {
        public CharacterBuilder characterBuilder;
        public TMP_Text txtPlayerName;
        public TMP_Text txtPlayerHealth;
        public Image imgHealthFill;

        private int _maxHealth;

        public void Initialize(PlayerInfo playerInfo, int playerHealth, Color nameColor) {
            txtPlayerName.text = playerInfo.PlayerName;
            txtPlayerName.color = nameColor;

            _maxHealth = playerHealth;
            SetHealth(playerHealth);

            var hairStyle = playerInfo.GetHairStyle();
            characterBuilder.Hair = $"{hairStyle.Item1}/{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            var helmetStyle = playerInfo.GetHelmetStyle();
            characterBuilder.Helmet = $"{helmetStyle.Item1}/{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            var maskStyle = playerInfo.GetMaskStyle();
            characterBuilder.Mask = $"{maskStyle.Item1}/{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            var armorStyle = playerInfo.GetArmorStyle();
            characterBuilder.Armor = $"{armorStyle.Item1}/{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            characterBuilder.Rebuild();
        }

        public void SetHealth(int health) {
            float ratio = Mathf.Clamp(health / (float)_maxHealth, 0.0f, 1.0f);

            Vector2 size = imgHealthFill.rectTransform.sizeDelta;
            size.x *= ratio;
            imgHealthFill.rectTransform.sizeDelta = size;

            txtPlayerHealth.text = health.ToString();
        }

        public void SetFireArmAngle(float angle) {
            // Góc xoay ban đầu = -45 để ảnh súng nằm ngang
            float finalAngle = Math.Clamp(angle, -90, 90) + -45;

            Quaternion rot = characterBuilder.Character.Firearm.Transform.rotation;
            rot.z = finalAngle;
            characterBuilder.Character.Firearm.Transform.rotation = rot;
        }

        public void SetFacing(bool facingRight) {
            characterBuilder.Character.Body.transform.localScale = new Vector3(facingRight ? 1f : -1f, 1f, 1f);
        }
    }
}
