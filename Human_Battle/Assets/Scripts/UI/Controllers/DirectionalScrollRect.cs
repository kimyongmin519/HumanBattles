using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public class DirectionalScrollRect : ScrollRect
    {
        [SerializeField] private ScrollRect horizontalPager;
        private bool _routeToPager;

        public void SetHorizontalPager(ScrollRect pager) => horizontalPager = pager;

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            base.OnInitializePotentialDrag(eventData);
            ExecuteEvents.Execute(horizontalPager.gameObject, eventData, ExecuteEvents.initializePotentialDrag);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            Vector2 delta = eventData.position - eventData.pressPosition;
            _routeToPager = Mathf.Abs(delta.x) > Mathf.Abs(delta.y);
            if (_routeToPager) ExecuteEvents.Execute(horizontalPager.gameObject, eventData, ExecuteEvents.beginDragHandler);
            else base.OnBeginDrag(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (_routeToPager) ExecuteEvents.Execute(horizontalPager.gameObject, eventData, ExecuteEvents.dragHandler);
            else base.OnDrag(eventData);
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if (_routeToPager) ExecuteEvents.Execute(horizontalPager.gameObject, eventData, ExecuteEvents.endDragHandler);
            else base.OnEndDrag(eventData);
            _routeToPager = false;
        }
    }
}
