using System;
using System.Threading;
using System.Threading.Tasks;
using CoreSystem.SceneManagement;
using Networking;
using Networking.Dtos;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class GuildUIController : MonoBehaviour
    {
        [SerializeField] private LobbyPanelUIController panelController;
        [SerializeField] private RectTransform noGuildPanel;
        [SerializeField] private RectTransform inGuildPanel;
        [SerializeField] private RectTransform chatPanel;
        [SerializeField] private RectTransform infoPanel;
        [SerializeField] private RectTransform browseContent;
        [SerializeField] private RectTransform membersContent;
        [SerializeField] private RectTransform requestsContent;
        [SerializeField] private RectTransform requestsSection;
        [SerializeField] private RectTransform guildTemplate;
        [SerializeField] private RectTransform memberTemplate;
        [SerializeField] private RectTransform requestTemplate;
        [SerializeField] private TextMeshProUGUI messageTemplate;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text pendingText;
        [SerializeField] private TMP_Text connectionText;
        [SerializeField] private TMP_Text pageText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private GameObject emptyChat;
        [SerializeField] private GameObject emptyList;
        [SerializeField] private GameObject emptyRequests;
        [SerializeField] private TMP_InputField searchInput;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_InputField messageInput;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button searchButton;
        [SerializeField] private Button modeButton;
        [SerializeField] private Button createButton;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button infoButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private ScrollRect chatScroll;
        private GuildClient _client;
        private CancellationTokenSource _lifetime;
        private bool _approval = true;
        private bool _busy;
        private bool _sending;
        private bool _showInfo;
        private int? _displayedGuildId;
        private int _page = 1;
        private int _listVersion;

        private void Awake()
        {
            _client = GuildClient.Instance;
            BindButtons();
        }

        private void OnEnable()
        {
            _lifetime = new CancellationTokenSource();
            _showInfo = false;
            _client.OnChanged += HandleChanged;
            panelController.PanelSelected += HandlePanelSelected;
            ChatClient.Instance.OnMessage += HandleMessage;
            ChatClient.Instance.OnHistoryChanged += RenderHistory;
            ChatClient.Instance.OnConnectionChanged += HandleConnectionChanged;
            RenderState();
            RenderHistory();
            _ = RefreshAsync();
        }

        private void OnDisable()
        {
            _listVersion++;
            _lifetime?.Cancel();
            _lifetime?.Dispose();
            _lifetime = null;
            if (_client != null) _client.OnChanged -= HandleChanged;
            panelController.PanelSelected -= HandlePanelSelected;
            if (ChatClient.Instance != null)
            {
                ChatClient.Instance.OnMessage -= HandleMessage;
                ChatClient.Instance.OnHistoryChanged -= RenderHistory;
                ChatClient.Instance.OnConnectionChanged -= HandleConnectionChanged;
            }
        }

        private void BindButtons()
        {
            refreshButton.onClick.AddListener(() => _ = RefreshAsync());
            loginButton.onClick.AddListener(() => _ = LogoutAsync());
            searchButton.onClick.AddListener(Search);
            searchInput.onSubmit.AddListener(value => Search());
            modeButton.onClick.AddListener(() =>
            {
                _approval = !_approval;
                modeButton.GetComponentInChildren<TMP_Text>().text = _approval ? "승인제" : "자유가입";
            });
            createButton.onClick.AddListener(() => _ = RunAsync(
                ct => GuildApi.CreateAsync(nameInput.text.Trim(), _approval, ct), "길드를 생성했습니다."));
            cancelButton.onClick.AddListener(() => _ = RunAsync(GuildApi.CancelMyRequestAsync, "가입 신청을 취소했습니다."));
            previousButton.onClick.AddListener(() => { _page--; _ = LoadListsAsync(); });
            nextButton.onClick.AddListener(() => { _page++; _ = LoadListsAsync(); });
            infoButton.onClick.AddListener(() => ShowInfo(true));
            backButton.onClick.AddListener(() => ShowInfo(false));
            leaveButton.onClick.AddListener(() => _ = RunAsync(GuildApi.LeaveAsync, "길드에서 탈퇴했습니다."));
            sendButton.onClick.AddListener(() => _ = SendAsync());
            messageInput.onSubmit.AddListener(value => _ = SendAsync());
            messageInput.onValueChanged.AddListener(value => HandleConnectionChanged(ChatClient.Instance.IsConnected));
        }

        private void HandlePanelSelected(int index)
        {
            if (index != 4) return;
            ShowInfo(false);
            _ = RefreshAsync();
        }

        private void Search()
        {
            _page = 1;
            _ = LoadListsAsync();
        }

        private void ShowInfo(bool show)
        {
            _showInfo = show;
            chatPanel.gameObject.SetActive(!show);
            infoPanel.gameObject.SetActive(show);
            infoButton.gameObject.SetActive(!show);
            backButton.gameObject.SetActive(show);
            if (!show) ScrollToLatest();
        }

        private void HandleChanged()
        {
            if (_lifetime == null) return;
            RenderState();
            _ = LoadListsAsync();
        }

        private void RenderState()
        {
            GuildResponse guild = _client.CurrentGuild;
            bool ready = ApiClient.Instance.HasToken && _client.IsReady;
            if (_displayedGuildId != guild?.Id)
            {
                _displayedGuildId = guild?.Id;
                _showInfo = false;
                messageInput.text = "";
                _page = 1;
            }
            noGuildPanel.gameObject.SetActive(ready && guild == null);
            inGuildPanel.gameObject.SetActive(ready && guild != null);
            titleText.text = guild == null ? "길드" : $"{guild.Name}  {guild.MemberCount}/{guild.Capacity}";
            SetStatus(!ApiClient.Instance.HasToken ? "로그인 후 길드를 이용할 수 있습니다."
                : _client.LastError ?? (_client.IsReady ? "" : "길드 정보를 불러오는 중..."));
            bool pending = _client.MyRequests.Count > 0;
            pendingText.text = pending ? $"{_client.MyRequests[0].GuildName} 가입 승인 대기 중" : "가입할 길드를 선택하세요.";
            cancelButton.gameObject.SetActive(pending);
            requestsSection.gameObject.SetActive(guild != null && _client.AmIMaster);
            Clear(membersContent, memberTemplate);
            if (guild != null)
            {
                infoText.text = $"{guild.Name}\n멤버 {guild.MemberCount}/{guild.Capacity} · {(guild.JoinMode == "Approval" ? "승인제" : "자유가입")}";
                foreach (GuildMemberResponse member in guild.Members)
                {
                    RectTransform row = AddRow(memberTemplate, membersContent);
                    row.GetComponentInChildren<TMP_Text>().text = member.Nickname + (member.Role == "Master" ? " (길드장)" : "");
                    Button transfer = row.Find("Transfer").GetComponent<Button>();
                    Button kick = row.Find("Kick").GetComponent<Button>();
                    bool canManage = _client.AmIMaster && member.UserId != Session.CurrentUser?.Id;
                    transfer.gameObject.SetActive(canManage);
                    kick.gameObject.SetActive(canManage);
                    int target = member.UserId;
                    transfer.onClick.AddListener(() => _ = RunAsync(ct => GuildApi.TransferAsync(target, ct), "길드장을 위임했습니다."));
                    kick.onClick.AddListener(() => _ = RunAsync(ct => GuildApi.KickAsync(target, ct), "멤버를 강퇴했습니다."));
                }
            }
            ShowInfo(_showInfo);
            HandleConnectionChanged(ChatClient.Instance.IsConnected);
        }

        private async Task RefreshAsync()
        {
            CancellationToken ct = _lifetime.Token;
            try
            {
                await _client.RefreshAsync();
                if (ct.IsCancellationRequested) return;
                RenderState();
                await ChatClient.Instance.EnsureConnectedAsync();
            }
            catch (Exception exception) { if (!ct.IsCancellationRequested) ShowError(exception); }
        }

        private async Task LoadListsAsync()
        {
            if (_lifetime == null || !ApiClient.Instance.HasToken || !_client.IsReady) return;
            int version = ++_listVersion;
            string token = ApiClient.Instance.Token;
            CancellationToken ct = _lifetime.Token;
            try
            {
                if (_client.CurrentGuild == null)
                {
                    previousButton.interactable = false;
                    nextButton.interactable = false;
                    var result = await GuildApi.ListAsync(searchInput.text.Trim(), _page, ct);
                    if (!IsCurrent(version, token)) return;
                    if (!result.IsSuccess) { SetStatus(result.Error.ToUserMessage()); return; }
                    Clear(browseContent, guildTemplate);
                    foreach (GuildListItem guild in result.Data)
                    {
                        RectTransform row = AddRow(guildTemplate, browseContent);
                        bool approval = guild.JoinMode == "Approval";
                        row.GetComponentInChildren<TMP_Text>().text = $"{guild.Name}\n{guild.MemberCount}/{guild.Capacity} · {(approval ? "승인제" : "자유가입")}";
                        int id = guild.Id;
                        Button join = row.Find("Join").GetComponent<Button>();
                        join.GetComponentInChildren<TMP_Text>().text = approval ? "가입 신청" : "가입";
                        join.onClick.AddListener(() => _ = RunAsync(ct2 => GuildApi.JoinAsync(id, ct2), "길드에 가입했습니다."));
                        join.interactable = guild.MemberCount < guild.Capacity && (_client.MyRequests.Count == 0 || !approval);
                    }
                    emptyList.SetActive(result.Data.Count == 0);
                    previousButton.interactable = _page > 1;
                    nextButton.interactable = result.Data.Count == 20;
                    pageText.text = $"{_page} 페이지";
                }
                else if (_client.AmIMaster)
                {
                    var result = await GuildApi.RequestsAsync(ct);
                    if (!IsCurrent(version, token)) return;
                    if (!result.IsSuccess) { SetStatus(result.Error.ToUserMessage()); return; }
                    Clear(requestsContent, requestTemplate);
                    foreach (GuildJoinRequestItem request in result.Data)
                    {
                        RectTransform row = AddRow(requestTemplate, requestsContent);
                        row.GetComponentInChildren<TMP_Text>().text = request.Nickname;
                        int id = request.Id;
                        row.Find("Approve").GetComponent<Button>().onClick.AddListener(() => _ = RunAsync(
                            ct2 => GuildApi.ApproveAsync(id, ct2), "가입을 승인했습니다."));
                        row.Find("Reject").GetComponent<Button>().onClick.AddListener(() => _ = RunAsync(
                            ct2 => GuildApi.RejectAsync(id, ct2), "가입 신청을 거절했습니다."));
                    }
                    emptyRequests.SetActive(result.Data.Count == 0);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception exception) { if (IsCurrent(version, token)) ShowError(exception); }
        }

        private async Task RunAsync<T>(Func<CancellationToken, Task<ApiResult<T>>> operation, string success)
        {
            if (_busy || _lifetime == null || !ApiClient.Instance.HasToken) return;
            _busy = true;
            string token = ApiClient.Instance.Token;
            CancellationToken ct = _lifetime.Token;
            try
            {
                var result = await operation(ct);
                if (ct.IsCancellationRequested || token != ApiClient.Instance.Token) return;
                if (!result.IsSuccess)
                {
                    string error = result.Error.ToUserMessage();
                    if (result.StatusCode == 401) ApiClient.Instance.ClearToken();
                    else await _client.RefreshAsync();
                    if (!ct.IsCancellationRequested) SetStatus(error);
                    return;
                }
                if (result.Data is GuildJoinResponse join && join.Status == "Pending") success = "가입 신청을 보냈습니다. 승인을 기다려주세요.";
                await _client.RefreshAsync();
                await ChatClient.Instance.RefreshGroupsAsync();
                if (!ct.IsCancellationRequested && token == ApiClient.Instance.Token) SetStatus(success);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception exception) { if (!ct.IsCancellationRequested && token == ApiClient.Instance.Token) ShowError(exception); }
            finally { _busy = false; }
        }

        private async Task SendAsync()
        {
            if (_sending || _lifetime == null || !_client.IsReady || _client.CurrentGuild == null) return;
            string text = messageInput.text;
            if (string.IsNullOrWhiteSpace(text)) return;
            _sending = true;
            string token = ApiClient.Instance.Token;
            CancellationToken ct = _lifetime.Token;
            int? guildId = _client.CurrentGuild?.Id;
            HandleConnectionChanged(ChatClient.Instance.IsConnected);
            try
            {
                await ChatClient.Instance.SendMessageAsync(text);
                if (!ct.IsCancellationRequested && token == ApiClient.Instance.Token
                    && guildId == _client.CurrentGuild?.Id && messageInput.text == text)
                    messageInput.text = "";
            }
            catch (Exception exception) { if (!ct.IsCancellationRequested && token == ApiClient.Instance.Token) ShowError(exception); }
            finally
            {
                _sending = false;
                if (_lifetime != null) HandleConnectionChanged(ChatClient.Instance.IsConnected);
            }
        }

        private void HandleMessage(ChatMessage message)
        {
            if (_lifetime == null || message.GuildId != _client.CurrentGuild?.Id) return;
            AppendMessage(message);
        }

        private void RenderHistory()
        {
            if (chatScroll.content == null) return;
            Clear(chatScroll.content, messageTemplate.transform);
            emptyChat.SetActive(ChatClient.Instance.History.Count == 0);
            foreach (ChatMessage message in ChatClient.Instance.History) AppendMessage(message);
        }

        private void AppendMessage(ChatMessage message)
        {
            emptyChat.SetActive(false);
            TextMeshProUGUI line = Instantiate(messageTemplate, chatScroll.content);
            line.text = $"{message.Nickname}  {message.SentAt.ToLocalTime():HH:mm}\n{message.Text}";
            line.gameObject.SetActive(true);
            if (chatScroll.content.childCount > 101) Remove(chatScroll.content.GetChild(1));
            ScrollToLatest();
        }

        private void ScrollToLatest()
        {
            Canvas.ForceUpdateCanvases();
            chatScroll.verticalNormalizedPosition = 0;
        }

        private void HandleConnectionChanged(bool connected)
        {
            connectionText.text = connected ? "길드 채팅" : "채팅 연결 중 / 재연결 대기";
            bool canSend = connected && _client.IsReady && _client.CurrentGuild != null;
            messageInput.interactable = canSend;
            sendButton.interactable = canSend && !_sending && !string.IsNullOrWhiteSpace(messageInput.text);
        }

        private async Task LogoutAsync()
        {
            try
            {
                await AuthApi.LogoutAsync();
                if (this != null) SceneLoadManager.Instance.LoadScene("AuthScene");
            }
            catch (Exception exception) { ShowError(exception); }
        }

        private static RectTransform AddRow(RectTransform template, Transform parent)
        {
            RectTransform row = Instantiate(template, parent);
            row.gameObject.SetActive(true);
            return row;
        }

        private static void Clear(Transform parent, Transform template)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i) != template) Remove(parent.GetChild(i));
        }

        private static void Remove(Transform child)
        {
            child.gameObject.SetActive(false);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        private void SetStatus(string message)
        {
            statusText.text = message;
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        private bool IsCurrent(int version, string token)
            => this != null && _lifetime != null && version == _listVersion && token == ApiClient.Instance.Token;

        private void ShowError(Exception exception)
        {
            if (this != null && _lifetime != null) SetStatus(exception.Message);
        }
    }
}
