using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.Shared;
using GunGunAZ.UI.Helpers;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Widgets {
    public class ItemSelectWidget : MonoBehaviour {
        public GridLayoutGroup itemLayout;
        public Image itemSlot1;
        public Image itemSlot2;
        public Image itemSlot3;
        public Image itemSlot4;
        public Image itemSlot5;
        public Image itemSlot6;
        public Button btnClose;

        public Canvas mainCanvas;

        public GameObject tooltipPanel;
        public Image tooltipIcon;
        public TextMeshProUGUI tooltipName;
        public TextMeshProUGUI tooltipDesc;
        public TextMeshProUGUI tooltipCooldown;

        public event Action<List<ItemData>> SelectedItemChanged;

        private List<ItemData> _allAvailableItems = new List<ItemData>();
        private List<ItemData> _currentSelectedItems = new List<ItemData>(new ItemData[Constants.MaxItemSlots]);
        private List<SlotUIHandler> _slotHandlers = new List<SlotUIHandler>();

        private void Awake() {
            if (mainCanvas == null)
                mainCanvas = GetComponentInParent<Canvas>();

            SetupSlots();
            BuildItemGrid();

            btnClose.onClick.AddListener(() => {
                gameObject.SetActive(false);
            });
        }

        private void SetupSlots() {
            Image[] slots = { itemSlot1, itemSlot2, itemSlot3, itemSlot4, itemSlot5, itemSlot6 };
            for (int i = 0; i < slots.Length; i++) {
                int index = i;
                SlotUIHandler handler = slots[i].gameObject.GetComponent<SlotUIHandler>();
                if (handler == null) handler = slots[i].gameObject.AddComponent<SlotUIHandler>();

                handler.slotIndex = index;
                handler.widgetManager = this;
                handler.mainCanvas = mainCanvas;
                handler.onDropItem = (itemData, slotIdx) => OnItemDroppedIntoSlot(itemData, slotIdx);
                handler.onRemoveItem = (slotIdx) => OnItemRemovedFromSlot(slotIdx);

                _slotHandlers.Add(handler);
            }
        }

        private void BuildItemGrid() {
            _allAvailableItems = GameManager.Instance.Items.List;
            if (_allAvailableItems == null) return;

            foreach (ItemData item in _allAvailableItems) {
                GameObject newItem = new GameObject($"SourceItem_{item.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                newItem.transform.SetParent(itemLayout.transform, false);

                RectTransform rect = newItem.GetComponent<RectTransform>();
                if (itemLayout != null) rect.sizeDelta = itemLayout.cellSize;

                Image img = newItem.GetComponent<Image>();
                img.sprite = item.Icon;

                // Gắn component cho phép kéo item này ra ngoài
                SourceItemDragHandler dragHandler = newItem.AddComponent<SourceItemDragHandler>();
                dragHandler.itemData = item;
                dragHandler.mainCanvas = mainCanvas;
                dragHandler.widgetManager = this;
            }
        }

        private void OnItemDroppedIntoSlot(ItemData item, int slotIndex) {
            if (slotIndex < 0 || slotIndex >= Constants.MaxItemSlots) return;

            _currentSelectedItems[slotIndex] = item;
            UpdateSlotsDisplay();
            NotifyChanged();
        }

        // Khi kéo item ra khỏi slot
        private void OnItemRemovedFromSlot(int slotIndex) {
            if (slotIndex < 0 || slotIndex >= Constants.MaxItemSlots) return;

            _currentSelectedItems[slotIndex] = null;
            UpdateSlotsDisplay();
            NotifyChanged();
        }

        private void UpdateSlotsDisplay() {
            for (int i = 0; i < 6; i++) {
                ItemData item = _currentSelectedItems[i];
                SlotUIHandler handler = _slotHandlers[i];

                if (item != null) {
                    handler.slotImage.sprite = item.Icon;
                    handler.slotImage.color = Color.white;
                    handler.hasItem = true;
                } else {
                    handler.slotImage.sprite = null;
                    handler.slotImage.color = new Color(1, 1, 1, 0f);
                    handler.hasItem = false;
                }
            }
        }

        private void NotifyChanged() {
            // Lọc ra các item không null để trả về event
            List<ItemData> validList = new List<ItemData>();
            foreach (var item in _currentSelectedItems) {
                if (item != null) validList.Add(item);
            }
            SelectedItemChanged?.Invoke(validList);
        }

        public void Show(List<ItemData> selectedItems) {
            gameObject.SetActive(true);

            // Reset 6 slot
            for (int i = 0; i < 6; i++) _currentSelectedItems[i] = null;

            if (selectedItems != null) {
                for (int i = 0; i < Mathf.Min(selectedItems.Count, 6); i++) {
                    _currentSelectedItems[i] = selectedItems[i];
                }
            }

            UpdateSlotsDisplay();
        }

        public void ShowTooltip(ItemData item, Vector3 position) {
            if (item == null || tooltipPanel == null) return;

            tooltipPanel.SetActive(true);
            if (tooltipIcon != null) tooltipIcon.sprite = item.Icon;

            if (tooltipName != null) tooltipName.text = "Tên: " + item.Name;
            if (tooltipDesc != null) tooltipDesc.text = item.Description;
            if (tooltipCooldown != null) tooltipCooldown.text = $"Hồi chiêu: {item.Cooldown} lượt";
            // Đặt vị trí tooltip theo chuột (hoặc cạnh item) nếu cần
            RectTransform canvasRect = mainCanvas.transform as RectTransform;
            Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                position,
                cam,
                out Vector2 localPoint)) {
                RectTransform tooltipRect = tooltipPanel.GetComponent<RectTransform>();

                // Nếu bạn muốn tooltip tự động neo theo góc chuột, có thể cộng thêm offset
                tooltipRect.pivot = new Vector2(0f, 0.5f);

                // Đặt vị trí anchoredPosition lệch sang phải chuột một khoảng để không đè lên con trỏ
                tooltipRect.anchoredPosition = localPoint + new Vector2(50f, 0f);
            }
        }

        public void HideTooltip() {
            if (tooltipPanel != null) {
                tooltipPanel.SetActive(false);
            }
        }
    }
}