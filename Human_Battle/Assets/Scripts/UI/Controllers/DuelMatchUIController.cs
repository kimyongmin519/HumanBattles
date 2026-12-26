using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BattleSystem;
using CoreSystem.SceneManagement;
using Networking;
using Networking.Dtos;
using TMPro;
using Units;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class DuelMatchUIController : MonoBehaviour
    {
        [SerializeField] private Button matchButton;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private UnitDefinitionSO[] unitDefinitions;
        private ApiClient _api;
        private CancellationTokenSource _lifetime;
        private int _version;
        private bool _isMatching;

        private void OnEnable()
        {
            _api = ApiClient.EnsureInstance();
            _lifetime = new CancellationTokenSource();
            _api.TokenChanged += HandleTokenChanged;
            UpdateLoginState();
        }

        private void OnDisable()
        {
            _version++;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _api.TokenChanged -= HandleTokenChanged;
            _isMatching = false;
        }

        private void HandleTokenChanged(string token)
        {
            _version++;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _lifetime = new CancellationTokenSource();
            _isMatching = false;
            BattleSession.Clear();
            UpdateLoginState();
        }

        private void UpdateLoginState()
        {
            matchButton.interactable = _api.HasToken;
            messageText.text = _api.HasToken ? "유닛을 덱에 편성한 뒤 매칭을 시작하세요." : "로그인 후 매칭할 수 있습니다.";
        }

        public async void Match()
        {
            if (_isMatching || SceneLoadManager.Instance.IsLoading || !_api.HasToken) return;
            int version = ++_version;
            _isMatching = true;
            matchButton.interactable = false;
            BattleSession.Clear();
            messageText.text = "내 덱을 확인하는 중...";
            try
            {
                CancellationToken ct = _lifetime.Token;
                var deckTask = UnitApi.GetDeckAsync(ct);
                var ownedTask = UnitApi.MeAsync(ct);
                await Task.WhenAll(deckTask, ownedTask);
                if (!IsCurrent(version)) return;
                var deck = await deckTask;
                var owned = await ownedTask;
                if (!deck.IsSuccess) { ShowError(deck.Error); return; }
                if (!owned.IsSuccess) { ShowError(owned.Error); return; }
                if (deck.Data.UnitDefinitionIds.Count == 0)
                {
                    messageText.text = "유닛 탭에서 덱에 유닛을 먼저 편성해주세요.";
                    return;
                }
                var ownedUnits = owned.Data.ToDictionary(unit => unit.UnitDefinitionId);
                if (deck.Data.UnitDefinitionIds.Any(id => !ownedUnits.ContainsKey(id)))
                {
                    messageText.text = "내 덱 정보를 다시 확인해주세요.";
                    return;
                }
                var playerUnits = deck.Data.UnitDefinitionIds.Select(id => new BattleDeckUnitResponse
                {
                    UserUnitId = ownedUnits[id].Id, UnitDefinitionId = id,
                    Name = ownedUnits[id].Name, Level = ownedUnits[id].Level
                }).ToArray();
                messageText.text = "상대를 찾는 중...";
                var result = await MatchmakingApi.MatchAsync(ct);
                if (!IsCurrent(version)) return;
                if (!result.IsSuccess) { ShowError(result.Error); return; }
                var match = new BattleMatchData(playerUnits, result.Data);
                bool hasAllPrefabs = match.PlayerUnits.Concat(match.OpponentUnits).All(unit =>
                    unitDefinitions.Any(definition => definition.Id == unit.UnitDefinitionId && definition.Prefab != null));
                if (!hasAllPrefabs)
                {
                    messageText.text = "일부 유닛 정보를 불러오지 못했습니다.";
                    return;
                }
                BattleSession.Set(match);
                messageText.text = $"{match.OpponentNickname}님과 대결합니다.";
                SceneLoadManager.Instance.LoadScene("InGameScene");
            }
            catch (OperationCanceledException) { }
            catch (ArgumentException exception)
            {
                if (IsCurrent(version)) messageText.text = exception.Message;
            }
            catch (Exception exception)
            {
                if (!IsCurrent(version)) return;
                Debug.LogException(exception);
                messageText.text = "매칭 요청 중 오류가 발생했습니다. 다시 시도해주세요.";
            }
            finally
            {
                if (IsCurrent(version))
                {
                    _isMatching = false;
                    matchButton.interactable = _api.HasToken && !SceneLoadManager.Instance.IsLoading;
                }
            }
        }

        private bool IsCurrent(int version) => this != null && version == _version;

        private void ShowError(ApiError error)
        {
            if (error?.Status == 401) { _api.ClearToken(); return; }
            messageText.text = error?.ToUserMessage() ?? "매칭에 실패했습니다. 다시 시도해주세요.";
        }
    }
}
