using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Widgets;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunGunAZ.UI.Helpers {
    public class SlotUIHandler : MonoBehaviour, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler {
        public int slotIndex;
        public ItemData currentItemData;
        public ItemSelectWidget widgetManager;
        public Canvas mainCanvas;

        public Image slotImage => GetComponent<Image>();
        public bool hasItem = false;

        public Action<ItemData, int> onDropItem;
        public Action<int> onRemoveItem;

        private GameObject _dragIcon;
        private RectTransform _dragRect;

        public void OnDrop(PointerEventData eventData) {
            SourceItemDragHandler source = eventData.pointerDrag?.GetComponent<SourceItemDragHandler>();
            if (source != null) {
                onDropItem?.Invoke(source.itemData, slotIndex);
            }
        }

        public void OnBeginDrag(PointerEventData eventData) {
            if (!hasItem || currentItemData == null) return;
            widgetManager.HideTooltip();

            _dragIcon = new GameObject("DragIcon_Slot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _dragIcon.transform.SetParent(mainCanvas.transform, false);
            _dragIcon.transform.SetAsLastSibling();

            Image dragImg = _dragIcon.GetComponent<Image>();
            dragImg.sprite = slotImage.sprite;
            dragImg.color = slotImage.color;
            dragImg.raycastTarget = false;

            _dragRect = _dragIcon.GetComponent<RectTransform>();
            RectTransform sourceRect = GetComponent<RectTransform>();
            _dragRect.sizeDelta = sourceRect.sizeDelta;
            _dragRect.anchorMin = new Vector2(0.5f, 0.5f);
            _dragRect.anchorMax = new Vector2(0.5f, 0.5f);
            _dragRect.pivot = new Vector2(0.5f, 0.5f);

            UpdateDragPosition(eventData);

            // 3. Thêm CanvasGroup để xuyên tia chuột
            CanvasGroup canvasGroup = _dragIcon.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
        }

        public void OnDrag(PointerEventData eventData) {
            if (hasItem) {
                UpdateDragPosition(eventData);
            }
        }

        private void UpdateDragPosition(PointerEventData eventData) {
            if (_dragRect != null && mainCanvas != null) {
                Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    mainCanvas.transform as RectTransform,
                    eventData.position,
                    cam,
                    out Vector2 localPoint)) {
                    _dragRect.localPosition = localPoint;
                }
            }
        }

        public void OnEndDrag(PointerEventData eventData) {
            // Xóa icon kéo khi thả tay
            if (_dragIcon != null) {
                Destroy(_dragIcon);
            }

            // Nếu kéo thả văng ra ngoài khung slot -> Xóa item khỏi slot
            if (!RectTransformUtility.RectangleContainsScreenPoint(GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera)) {
                onRemoveItem?.Invoke(slotIndex);
            }
        }
    }
}
