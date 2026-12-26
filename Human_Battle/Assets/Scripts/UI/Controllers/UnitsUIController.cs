using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Networking;
using Networking.Dtos;
using TMPro;
using Units;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class UnitsUIController : MonoBehaviour
    {
        [SerializeField] private LobbyPanelUIController panelController;
        [SerializeField] private UnitDefinitionSO[] unitDefinitions;
        [SerializeField] private UnitCardUI cardTemplate;
        [SerializeField] private UnitCardSectionUI unownedSection;
        [SerializeField] private UnitCardSectionUI ownedSection;
        [SerializeField] private UnitCardUI[] deckSlots;
        [SerializeField] private TMP_Text deckCountText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private ScrollRect cardsScrollRect;
        private readonly List<UnitCardUI> _cards = new();
        private List<UnitDefinitionResponse> _definitions = new();
        private Dictionary<int, UserUnitResponse> _owned = new();
        private UnitDeck _deck = new();
        private ApiClient _api;
        private CancellationTokenSource _lifetime;
        private int _version;
        private bool _busy;
        private bool _hasData;

        private void Awake() => refreshButton.onClick.AddListener(() => _ = RefreshAsync());

        private void OnEnable()
        {
            _api = ApiClient.EnsureInstance();
            _lifetime = new CancellationTokenSource();
            _api.TokenChanged += HandleTokenChanged;
            panelController.PanelSelected += HandlePanelSelected;
            ResetData("카드 정보를 불러오는 중...");
            _ = RefreshAsync();
        }

        private void OnDisable()
        {
            _version++;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _api.TokenChanged -= HandleTokenChanged;
            panelController.PanelSelected -= HandlePanelSelected;
            _busy = false;
        }

        private void HandlePanelSelected(int index)
        {
            if (index == 1) _ = RefreshAsync();
        }

        private void HandleTokenChanged(string token)
        {
            _version++;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _lifetime = new CancellationTokenSource();
            _busy = false;
            ResetData("카드 정보를 불러오는 중...");
            _ = RefreshAsync();
        }

        private void ResetData(string message)
        {
            _hasData = false;
            _definitions.Clear();
            _owned.Clear();
            _deck = new UnitDeck();
            _cards.Clear();
            unownedSection.ResetCards(0, message);
            ownedSection.ResetCards(0, message);
            RenderDeck();
            statusText.text = message;
            SetBusy(false);
        }

        private async Task RefreshAsync()
        {
            if (_busy) return;
            if (!_api.HasToken)
            {
                ResetData("로그인 후 카드를 조회할 수 있습니다.");
                return;
            }
            int version = ++_version;
            CancellationToken ct = _lifetime.Token;
            SetBusy(true);
            statusText.text = "카드와 덱을 불러오는 중...";
            try
            {
                var definitionsTask = UnitApi.DefinitionsAsync(ct);
                var ownedTask = UnitApi.MeAsync(ct);
                var deckTask = UnitApi.GetDeckAsync(ct);
                await Task.WhenAll(definitionsTask, ownedTask, deckTask);
                if (this == null || version != _version) return;
                var definitions = await definitionsTask;
                var owned = await ownedTask;
                var deck = await deckTask;
                if (!definitions.IsSuccess) { ShowError(definitions.Error); return; }
                if (!owned.IsSuccess) { ShowError(owned.Error); return; }
                if (!deck.IsSuccess) { ShowError(deck.Error); return; }
                _definitions = definitions.Data.OrderBy(unit => unit.Id).ToList();
                _owned = owned.Data.ToDictionary(unit => unit.UnitDefinitionId);
                _deck = new UnitDeck(deck.Data.UnitDefinitionIds);
                RenderCards();
                statusText.text = "보유 카드 클릭: 덱 추가 / 덱 슬롯 클릭: 제거 (최대 3개)";
                if (!_hasData) cardsScrollRect.verticalNormalizedPosition = 1f;
                _hasData = true;
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                if (this == null || version != _version) return;
                Debug.LogWarning($"[UnitsUI] 카드 조회 실패: {exception.GetType().Name}");
                ShowError(null);
            }
            finally
            {
                if (this != null && version == _version) SetBusy(false);
            }
        }

        private void RenderCards()
        {
            float position = cardsScrollRect.verticalNormalizedPosition;
            _cards.Clear();
            var unowned = _definitions.Where(unit => !_owned.ContainsKey(unit.Id)).ToArray();
            var owned = _definitions.Where(unit => _owned.ContainsKey(unit.Id)).ToArray();
            unownedSection.ResetCards(unowned.Length, "모든 카드를 획득했습니다.");
            ownedSection.ResetCards(owned.Length, "획득한 카드가 없습니다.");
            foreach (UnitDefinitionResponse definition in unowned)
            {
                UnitCardUI card = unownedSection.AddCard(cardTemplate);
                card.Bind(definition.Name, GetIcon(definition.Id), "미획득", "", "미획득", false, null);
                _cards.Add(card);
            }
            foreach (UnitDefinitionResponse definition in owned)
            {
                int id = definition.Id;
                UserUnitResponse unit = _owned[id];
                bool selected = _deck.Contains(id);
                UnitCardUI card = ownedSection.AddCard(cardTemplate);
                card.Bind(definition.Name, GetIcon(id), $"Lv. {unit.Level}", $"카드 {unit.CardCount:N0}장",
                    selected ? "덱 편성 중" : "덱에 추가", !selected, () => AddUnit(id));
                card.SetBusy(_busy);
                _cards.Add(card);
            }
            RenderDeck();
            Canvas.ForceUpdateCanvases();
            cardsScrollRect.verticalNormalizedPosition = position;
        }

        private void RenderDeck()
        {
            deckCountText.text = $"현재 덱 ({_deck.UnitIds.Count}/{UnitDeck.Capacity})";
            for (int i = 0; i < deckSlots.Length; i++)
            {
                int slot = i;
                UnitCardUI card = deckSlots[i];
                if (i >= _deck.UnitIds.Count)
                    card.Bind($"빈 슬롯 {i + 1}", null, "", "", "미편성", false, null);
                else
                {
                    int id = _deck.UnitIds[i];
                    UserUnitResponse unit = _owned[id];
                    card.Bind(unit.Name, GetIcon(id), $"Lv. {unit.Level}", $"카드 {unit.CardCount:N0}장",
                        "덱에서 제거", true, () => RemoveUnit(slot));
                }
                card.SetBusy(_busy);
            }
        }

        private Sprite GetIcon(int id) => unitDefinitions.FirstOrDefault(unit => unit.Id == id)?.Icon;

        private void AddUnit(int id)
        {
            if (_busy) return;
            var draft = new UnitDeck(_deck.UnitIds);
            if (!draft.TryAdd(id))
            {
                statusText.text = "덱에는 최대 3개의 유닛을 중복 없이 편성할 수 있습니다.";
                return;
            }
            _ = SaveDraftAsync(draft);
        }

        private void RemoveUnit(int slot)
        {
            if (_busy) return;
            var draft = new UnitDeck(_deck.UnitIds);
            draft.RemoveAt(slot);
            _ = SaveDraftAsync(draft);
        }

        private async Task SaveDraftAsync(UnitDeck draft)
        {
            int version = _version;
            SetBusy(true);
            statusText.text = "덱을 서버에 저장하는 중...";
            try
            {
                var result = await UnitApi.SaveDeckAsync(draft.UnitIds, _lifetime.Token);
                if (this == null || version != _version) return;
                if (!result.IsSuccess) { ShowError(result.Error); return; }
                _deck = new UnitDeck(result.Data.UnitDefinitionIds);
                RenderCards();
                statusText.text = "덱을 서버에 저장했습니다.";
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                if (this == null || version != _version) return;
                Debug.LogWarning($"[UnitsUI] 덱 저장 실패: {exception.GetType().Name}");
                statusText.text = "덱을 저장하지 못했습니다. 다시 시도해주세요.";
            }
            finally
            {
                if (this != null && version == _version) SetBusy(false);
            }
        }

        private void ShowError(ApiError error)
        {
            if (error?.Status == 401) { _api.ClearToken(); return; }
            statusText.text = error?.ToUserMessage() ?? "카드 요청에 실패했습니다. 새로고침해주세요.";
            if (_hasData) return;
            unownedSection.ResetCards(0, "목록을 불러오지 못했습니다.");
            ownedSection.ResetCards(0, "목록을 불러오지 못했습니다.");
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            refreshButton.interactable = !busy && _api.HasToken;
            foreach (UnitCardUI card in _cards) card.SetBusy(busy);
            foreach (UnitCardUI slot in deckSlots) slot.SetBusy(busy);
        }
    }
}
