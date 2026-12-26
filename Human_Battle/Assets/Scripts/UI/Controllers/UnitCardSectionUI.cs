using TMPro;
using UnityEngine;

namespace UI
{
    public class UnitCardSectionUI : MonoBehaviour
    {
        [SerializeField] private string title;
        [SerializeField] private TMP_Text headingText;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private RectTransform cardsRoot;

        public void ResetCards(int count, string emptyMessage)
        {
            for (int i = cardsRoot.childCount - 1; i >= 0; i--)
            {
                GameObject card = cardsRoot.GetChild(i).gameObject;
                card.SetActive(false);
                card.transform.SetParent(null, false);
                Destroy(card);
            }
            headingText.text = $"{title} ({count})";
            emptyText.text = emptyMessage;
            emptyText.gameObject.SetActive(count == 0);
            cardsRoot.gameObject.SetActive(count > 0);
        }

        public UnitCardUI AddCard(UnitCardUI template)
        {
            UnitCardUI card = Instantiate(template, cardsRoot);
            card.gameObject.SetActive(true);
            return card;
        }
    }
}
