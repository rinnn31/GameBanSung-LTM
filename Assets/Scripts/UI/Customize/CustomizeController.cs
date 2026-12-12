using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CollectionScripts;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Common;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Customize {
    public class CustomizeController : MonoBehaviour {
        public SpriteCollection spriteCollection;

        public StyleEditorWidget hairEditor;
        public StyleEditorWidget maskEditor;
        public StyleEditorWidget helmetEditor;
        public StyleEditorWidget armorEditor;

        public TMP_InputField inputPlayerName;
        public Button btnSave;
        public Button btnBack;

        public CharacterBuilder characterBuilder;

        [SerializeField] private float dragRebuildInterval = 0.065f; // ~15 FPS khi đang kéo

        private List<string> _helmets;
        private List<string> _hairs;
        private List<string> _masks;
        private List<string> _armors;

        private string _pendingLayer;
        private float _nextRebuildTime;

        void Start() {
            _helmets = new List<string> { "Không" };
            _helmets.AddRange(spriteCollection.Layers.First(layer => layer.Name == "Helmet").Textures.Select(x => x.name));

            _hairs = new List<string> { "Không" };
            _hairs.AddRange(spriteCollection.Layers.First(layer => layer.Name == "Hair").Textures.Select(x => x.name));

            _masks = new List<string> { "Không" };
            _masks.AddRange(spriteCollection.Layers.First(layer => layer.Name == "Mask").Textures.Select(x => x.name));

            _armors = new List<string> { "Không" };
            _armors.AddRange(spriteCollection.Layers.First(layer => layer.Name == "Armor").Textures.Select(x => x.name));

            BindEditor(hairEditor);
            BindEditor(maskEditor);
            BindEditor(helmetEditor);
            BindEditor(armorEditor);

            btnSave.onClick.AddListener(Save);
            btnBack.onClick.AddListener(() => SceneTransitionManager.Instance.LoadScene("MenuScene"));

            LoadPrefs();
        }

        private void BindEditor(StyleEditorWidget editor) {
            editor.StyleChanged += OnStyleChanged;
            editor.StyleCommitted += FlushPendingRebuild;
        }

        private void Update() {
            if (_pendingLayer != null && Time.unscaledTime >= _nextRebuildTime) {
                FlushPendingRebuild(_pendingLayer);
            }
        }

        private void LoadPrefs() {
            PlayerInfo player = PlayerInfo.FromPrefs();
            string playerName = player.PlayerName ?? "Player#123";

            var hairStyle = player.GetHairStyle();
            string hair = _hairs.Contains(hairStyle.Item1) ? hairStyle.Item1 : "Không";

            var helmetStyle = player.GetHelmetStyle();
            string helmet = _helmets.Contains(helmetStyle.Item1) ? helmetStyle.Item1 : "Không";

            var maskStyle = player.GetMaskStyle();
            string mask = _masks.Contains(maskStyle.Item1) ? maskStyle.Item1 : "Không";

            var armorStyle = player.GetArmorStyle();
            string armor = _armors.Contains(armorStyle.Item1) ? armorStyle.Item1 : "Không";

            inputPlayerName.text = playerName;
            hairEditor.Initialize(_hairs, _hairs.IndexOf(hair), hairStyle.Item2, hairStyle.Item3, hairStyle.Item4);
            helmetEditor.Initialize(_helmets, _helmets.IndexOf(helmet), helmetStyle.Item2, helmetStyle.Item3, helmetStyle.Item4);
            maskEditor.Initialize(_masks, _masks.IndexOf(mask), maskStyle.Item2, maskStyle.Item3, maskStyle.Item4);
            armorEditor.Initialize(_armors, _armors.IndexOf(armor), armorStyle.Item2, armorStyle.Item3, armorStyle.Item4);

            ApplyLayerValue("Hair", hair, hairStyle.Item2, hairStyle.Item3, hairStyle.Item4);
            ApplyLayerValue("Helmet", helmet, helmetStyle.Item2, helmetStyle.Item3, helmetStyle.Item4);
            ApplyLayerValue("Mask", mask, maskStyle.Item2, maskStyle.Item3, maskStyle.Item4);
            ApplyLayerValue("Armor", armor, armorStyle.Item2, armorStyle.Item3, armorStyle.Item4);

            characterBuilder.Rebuild();
            Save();
        }

        private void Save() {
            string playerName = inputPlayerName.text;
            var hairStyle = hairEditor.Get();
            var helmetStyle = helmetEditor.Get();
            var maskStyle = maskEditor.Get();
            var armorStyle = armorEditor.Get();

            PlayerInfo player = new PlayerInfo {
                PlayerName = playerName,
                Hair = hairStyle.Item1,
                HairColor = $"{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}",
                Helmet = helmetStyle.Item1,
                HelmetColor = $"{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}",
                Mask = maskStyle.Item1,
                MaskColor = $"{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}",
                Armor = armorStyle.Item1,
                ArmorColor = $"{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}"
            };

            player.SaveToPrefs();
        }

        private void OnStyleChanged(string layerName, string value, int h, int s, int v, bool isDragging) {
            ApplyLayerValue(layerName, value, h, s, v);

            if (isDragging) {
                _pendingLayer = layerName;
            } else {
                _pendingLayer = null;
                characterBuilder.Rebuild(layerName);
            }
        }

        private void FlushPendingRebuild(string layerName) {
            if (_pendingLayer == null) return;
            _pendingLayer = null;
            _nextRebuildTime = Time.unscaledTime + dragRebuildInterval;
            characterBuilder.Rebuild(layerName);
        }

        private void ApplyLayerValue(string layerName, string value, int h, int s, int v) {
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
        }
    }
}