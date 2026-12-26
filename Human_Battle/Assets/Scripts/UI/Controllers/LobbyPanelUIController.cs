using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public class LobbyPanelUIController : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private int initialPanel = 2;
        [SerializeField, Min(0.01f)] private float transitionTime = 0.2f;
        private bool _isDragging;
        private float _velocity;

        public int CurrentPanelIndex { get; private set; }
        public event Action<int> PanelSelected;
        private int PanelCount => scrollRect.content.childCount;

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            SelectPanel(initialPanel);
            scrollRect.horizontalNormalizedPosition = GetPanelPosition(CurrentPanelIndex);
        }

        private void Update()
        {
            if (_isDragging) return;
            float target = GetPanelPosition(CurrentPanelIndex);
            float position = scrollRect.horizontalNormalizedPosition;
            scrollRect.horizontalNormalizedPosition = Mathf.Abs(position - target) < 0.0001f
                ? target
                : Mathf.SmoothDamp(position, target, ref _velocity, transitionTime, Mathf.Infinity, Time.unscaledDeltaTime);
        }

        public void SelectPanel(int index)
        {
            CurrentPanelIndex = Mathf.Clamp(index, 0, PanelCount - 1);
            _velocity = 0f;
            scrollRect.StopMovement();
            PanelSelected?.Invoke(CurrentPanelIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            _isDragging = true;
            _velocity = 0f;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            _isDragging = false;
            SelectPanel(Mathf.RoundToInt(scrollRect.horizontalNormalizedPosition * (PanelCount - 1)));
        }

        private float GetPanelPosition(int index) => index / (PanelCount - 1f);
    }
}
