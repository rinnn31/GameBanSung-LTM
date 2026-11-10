using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Widgets;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunGunAZ.UI.Helpers {
    public class SourceItemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler {
        public ItemData itemData;
        public Canvas mainCanvas;
        public ItemSelectWidget widgetManager; 

        private GameObject _dragIcon;
        private RectTransform _dragRect;
        private CanvasGroup _canvasGroup;

        public void OnBeginDrag(PointerEventData eventData) {
            _dragIcon = new GameObject("DragIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _dragIcon.transform.SetParent(mainCanvas.transform, false);
            _dragIcon.transform.SetAsLastSibling();

            Image img = _dragIcon.GetComponent<Image>();
            img.sprite = GetComponent<Image>().sprite;
            img.raycastTarget = false;

            _dragRect = _dragIcon.GetComponent<RectTransform>();
            _dragRect.sizeDelta = GetComponent<RectTransform>().sizeDelta;

            _canvasGroup = _dragIcon.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
        }

        public void OnDrag(PointerEventData eventData) {
            if (_dragRect != null && mainCanvas != null) {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    mainCanvas.transform as RectTransform,
                    eventData.position,
                    mainCanvas.worldCamera,
                    out Vector2 localPoint
                );
                _dragRect.localPosition = localPoint;
            }
        }

        public void OnEndDrag(PointerEventData eventData) {
            if (_dragIcon != null) Destroy(_dragIcon);
        }

        public void OnPointerEnter(PointerEventData eventData) {
            widgetManager.ShowTooltip(itemData, Input.mousePosition);
        }

        public void OnPointerExit(PointerEventData eventData) {
            widgetManager.HideTooltip();
        }
    }
}
