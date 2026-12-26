using Networking;
using TMPro;
using UnityEngine;

namespace UI
{
    public class LobbyCurrencyUIController : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text gemsText;
        private long _gold = long.MinValue;
        private long _gems = long.MinValue;

        private void Update()
        {
            long gold = Session.CurrentUser?.Gold ?? 0;
            long gems = Session.CurrentUser?.Gems ?? 0;
            if (_gold != gold)
            {
                _gold = gold;
                goldText.text = $"골드: {gold:N0}";
            }
            if (_gems != gems)
            {
                _gems = gems;
                gemsText.text = $"보석: {gems:N0}";
            }
        }
    }
}
