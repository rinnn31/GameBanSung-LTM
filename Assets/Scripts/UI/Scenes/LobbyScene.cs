using Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.Shared.Player;
using GunGunAZ.UI.Widgets;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Scenes {
    public class LobbyScene : MonoBehaviour {
        public List<GameObject> Players;

        public Button BtnQuit;
        public Button BtnStart;

        public Button BtnItems;
        public ItemSelectWidget ItemSelectWidget;

        public Button BtnPrevMap;
        public Button BtnNextMap;
        public TMP_Text TxtMapName;
        public Image ImgMap;

        private void Start() {
            GameClient client = GameManager.Instance.Client;

            client.PlayerJoined += (slotId, player) => LoadPlayer(slotId, player, false, false);
            client.MapChanged += (mapId) => LoadMap(mapId);

            BtnNextMap.onClick.AddListener(() => client.RequestChangeMap(1));
            BtnPrevMap.onClick.AddListener(() => client.RequestChangeMap(-1));
            
            ItemSelectWidget.SelectedItemChanged += (items) => {
                client.RequestChangeItems(items);
                LoadItem(items);
            };
            BtnItems.onClick.AddListener(() => {
                ItemSelectWidget.gameObject.SetActive(true);
                ItemSelectWidget.Show(client.PlayerItems);
            });
        }

        private void OnEnable() {
            GameClient client = GameManager.Instance.Client;

            PlayerData[] players = client.Players;
            for (int i = 0; i < players.Length; i++) {
                PlayerData player = players[i];

                if (player == null) {
                    Players[i].SetActive(false);
                } else {
                    LoadPlayer(i, player, client.ClientPlayer.IsSamePlayer(player), client.HostPlayerName.ToLower() == player.PlayerName.ToLower());
                }
            }

            if (!client.IsHost) {
                BtnNextMap.gameObject.SetActive(false);
                BtnPrevMap.gameObject.SetActive(false);

                BtnStart.gameObject.SetActive(false);

                var pos = BtnQuit.transform.localPosition;
                pos.x = 0;
                BtnQuit.transform.localPosition = pos;
            }

            LoadMap(client.SelectedMapId);
            LoadItem(client.PlayerItems);
        }

        private void LoadMap(string mapId) {
            Debug.Log("LoadMap called");
            MapData map = GameManager.Instance.MapDatas.Get(mapId);
            if (map == null) {
                TxtMapName.text = "???";
            } else {
                ImgMap.sprite = map.Overview;
                TxtMapName.text = map.Name;
            }
        }

        private void LoadPlayer(int playerIdx, PlayerData player, bool isClientPlayer, bool isHost) {
            Players[playerIdx].SetActive(true);

            Players[playerIdx].GetComponentInChildren<TMP_Text>().text = player.PlayerName + (isHost ? " [H]" : "");
            Players[playerIdx].GetComponentInChildren<TMP_Text>().color = isClientPlayer ? new Color(34.0f / 255, 139.0f / 255, 34.0f / 255) : Color.red;

            CharacterBuilder characterBuilder = Players[playerIdx].GetComponentInChildren<CharacterBuilder>();

            var hairStyle = player.GetHairStyle();
            characterBuilder.Hair = $"{hairStyle.Item1}/{hairStyle.Item2}:{hairStyle.Item3}:{hairStyle.Item4}";
            var helmetStyle = player.GetHelmetStyle();
            characterBuilder.Helmet = $"{helmetStyle.Item1}/{helmetStyle.Item2}:{helmetStyle.Item3}:{helmetStyle.Item4}";
            var maskStyle = player.GetMaskStyle();
            characterBuilder.Mask = $"{maskStyle.Item1}/{maskStyle.Item2}:{maskStyle.Item3}:{maskStyle.Item4}";
            var armorStyle = player.GetArmorStyle();
            characterBuilder.Armor = $"{armorStyle.Item1}/{armorStyle.Item2}:{armorStyle.Item3}:{armorStyle.Item4}";

            characterBuilder.Rebuild();
        }
    
        private void LoadItem(List<ItemData> items) {
            var imgs = BtnItems.GetComponentsInChildren<Image>();
            for(int i = 0; i< imgs.Length-1; i++) {
                if (i < items.Count) {
                    imgs[i+1].sprite = items[i].Icon;
                    imgs[i + 1].color = new Color(1f, 1f, 1f, 1f);
                } else {
                    imgs[i+1].color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }
    }
}
