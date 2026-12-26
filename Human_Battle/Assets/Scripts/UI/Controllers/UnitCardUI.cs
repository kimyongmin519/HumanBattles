using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class UnitCardUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text actionText;
        private bool _canInteract;

        public void Bind(string name, Sprite sprite, string level, string count, string action, bool canInteract, Action onClick)
        {
            nameText.text = name;
            levelText.text = level;
            countText.text = count;
            actionText.text = action;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            _canInteract = canInteract;
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
            SetBusy(false);
        }

        public void SetBusy(bool busy) => button.interactable = _canInteract && !busy;
    }
}
