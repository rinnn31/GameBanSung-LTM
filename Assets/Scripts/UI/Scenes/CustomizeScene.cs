using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CollectionScripts;
using GunGunAZ.Shared.Player;
using GunGunAZ.UI.Widgets;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Scenes {
    public class CustomizeScene : MonoBehaviour {
        public SpriteCollection spriteCollection;

        public StyleEditorWidget hairEditor;
        public StyleEditorWidget maskEditor;
        public StyleEditorWidget helmetEditor;
        public StyleEditorWidget armorEditor;

        public TMP_InputField inputPlayerName;
        public Button btnSave;
        public Button btnBack;

        public CharacterBuilder characterBuilder;

        private List<string> _helmets;
        private List<string> _hairs;
        private List<string> _masks;
        private List<string> _armors;

        void Start() {
            _helmets = new List<string>();
            _helmets.Add("Không");
            _helmets.AddRange(spriteCollection.Layers.Where(layer => layer.Name == "Helmet").First().Textures.Select(x => x.name));

            _hairs = new List<string>();
            _hairs.Add("Không");
            _hairs.AddRange(spriteCollection.Layers.Where(layer => layer.Name == "Hair").First().Textures.Select(x => x.name));

            _masks = new List<string>();
            _masks.Add("Không");
            _masks.AddRange(spriteCollection.Layers.Where(layer => layer.Name == "Mask").First().Textures.Select(x => x.name));

            _armors = new List<string>();
            _armors.Add("Không");
            _armors.AddRange(spriteCollection.Layers.Where(layer => layer.Name == "Armor").First().Textures.Select(x => x.name));

            hairEditor.StyleChanged += (target, item, h, s, v) => OnStyleChanged(target, item, h, s, v);
            maskEditor.StyleChanged += (target, item, h, s, v) => OnStyleChanged(target, item, h, s, v);
            helmetEditor.StyleChanged += (target, item, h, s, v) => OnStyleChanged(target, item, h, s, v);
            armorEditor.StyleChanged += (target, item, h, s, v) => OnStyleChanged(target, item, h, s, v);

            btnSave.onClick.AddListener(Save);
            btnBack.onClick.AddListener(() => SceneManager.LoadScene("MenuScene"));

            LoadPrefs();
        }

        private void LoadPrefs() {
            PlayerInfo player = PlayerInfo.FromPrefs();

            string playerName = player.PlayerName ?? "Player#123";

            var hairStyle = player.GetHairStyle();
            string hair = hairStyle.Item1;
            if (!_hairs.Contains(hair)) {
                hair = "Không";
            }

            var helmetStyle = player.GetHelmetStyle();
            string helmet = helmetStyle.Item1;
            if (!_helmets.Contains(helmet)) {
                helmet = "Không";
            }

            var maskStyle = player.GetMaskStyle();
            string mask = maskStyle.Item1;
            if (!_masks.Contains(mask)) {
                mask = "Không";
            }

            var armorStyle = player.GetArmorStyle();
            string armor = armorStyle.Item1;
            if (!_armors.Contains(armor)) {
                armor = "Không";
            }

            inputPlayerName.text = playerName;
            hairEditor.Initialize(_hairs, _hairs.IndexOf(hair), hairStyle.Item2, hairStyle.Item3, hairStyle.Item4);
            helmetEditor.Initialize(_helmets, _helmets.IndexOf(helmet), helmetStyle.Item2, helmetStyle.Item3, helmetStyle.Item4);
            maskEditor.Initialize(_masks, _masks.IndexOf(mask), maskStyle.Item2, maskStyle.Item3, maskStyle.Item4);
            armorEditor.Initialize(_armors, _armors.IndexOf(armor), armorStyle.Item2, armorStyle.Item3, armorStyle.Item4);

            Save();
        }

        private void Save() {
            string playerName = inputPlayerName.text;
            var hairStyle = hairEditor.Get();
            var helmetStyle = helmetEditor.Get();
            var maskStyle = maskEditor.Get();
            var armorStyle = armorEditor.Get();

            PlayerInfo player = new PlayerInfo();
            player.PlayerName = playerName;
            player.Hair = hairStyle.Item1;
            player.HairColor = $"{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            player.Helmet = helmetStyle.Item1;
            player.HelmetColor = $"{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            player.Mask = maskStyle.Item1;
            player.MaskColor = $"{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            player.Armor = armorStyle.Item1;
            player.ArmorColor = $"{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            player.SaveToPrefs();

        }

        private void OnStyleChanged(string layerName, string value, int h, int s, int v) {
            string final = value == "Không" ? "" : $"{value}/{h}:{s}:{v}";
            switch (layerName) {
                case "Hair":
                    characterBuilder.Hair = final;
                    break;
                case "Helmet":
                    characterBuilder.Helmet = final;
                    break;
                case "Mask":
                    characterBuilder.Mask = final;
                    break;
                case "Armor":
                    characterBuilder.Armor = final;
                    break;
            }

            characterBuilder.Rebuild();
        }
    }
}
