using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Editor
{
    public static class GuildLobbySceneSetup
    {
        [MenuItem("Tools/Lobby/Build Guild Panel")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드를 종료한 뒤 실행하세요.");
            var scene = EditorSceneManager.GetSceneByPath("Assets/00.Scenes/LobbyScene.unity");
            if (!scene.isLoaded) throw new InvalidOperationException("LobbyScene을 먼저 열어주세요.");
            LobbyPanelUIController pager = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LobbyPanelUIController>(true)).Single();
            Transform panel = pager.GetComponent<ScrollRect>().content.Find("GuildPanel");
            if (panel.Find("GuildUI") != null) throw new InvalidOperationException("기존 GuildUI가 있습니다. 배치는 Hierarchy에서 직접 수정하세요.");
            TMP_Text oldTitle = panel.Find("Title").GetComponent<TMP_Text>();
            var builder = new GuildUIBuilder(oldTitle.font, pager.GetComponent<ScrollRect>());
            Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Build Guild Panel");
            oldTitle.gameObject.SetActive(false);
            GuildUIController controller = Undo.AddComponent<GuildUIController>(panel.gameObject);
            var fields = new SerializedObject(controller);
            void Set(string name, UnityEngine.Object value) => fields.FindProperty(name).objectReferenceValue = value;
            Set("panelController", pager);

            RectTransform root = builder.Root(panel);
            RectTransform header = builder.Row("Header", root, 60);
            Set("titleText", builder.Label("Title", header, "길드", 58, 30));
            Set("refreshButton", builder.Button("Refresh", header, "새로고침", width: 120));
            Set("loginButton", builder.Button("Login", header, "로그인/종료", width: 140));
            Set("statusText", builder.Label("Status", root, "길드 정보를 불러오는 중...", 52, 22));

            RectTransform noGuild = builder.Column("NoGuild", root);
            Set("noGuildPanel", noGuild);
            RectTransform search = builder.Row("Search", noGuild, 56);
            Set("searchInput", builder.Input("SearchInput", search, "길드 이름 검색", 50));
            Set("searchButton", builder.Button("SearchButton", search, "검색", width: 100));
            RectTransform pending = builder.Row("Pending", noGuild, 54);
            Set("pendingText", builder.Label("PendingText", pending, "가입할 길드를 선택하세요.", 52, 22));
            Button cancel = builder.Button("Cancel", pending, "신청 취소", width: 130);
            Set("cancelButton", cancel);
            cancel.gameObject.SetActive(false);
            RectTransform guilds = builder.Scroll("GuildList", noGuild, out _);
            Set("browseContent", guilds);
            Set("emptyList", Empty(builder, guilds, "표시할 길드가 없습니다."));
            RectTransform guildTemplate = builder.Row("GuildTemplate", guilds, 88);
            builder.Label("Name", guildTemplate, "길드 이름\n0/50 · 자유가입", 86, 23);
            builder.Button("Join", guildTemplate, "가입", width: 130);
            Set("guildTemplate", guildTemplate);
            guildTemplate.gameObject.SetActive(false);
            RectTransform pages = builder.Row("Pages", noGuild, 48);
            Set("previousButton", builder.Button("Previous", pages, "이전", width: 100));
            Set("pageText", builder.Label("Page", pages, "1 페이지", 46, 23));
            Set("nextButton", builder.Button("Next", pages, "다음", width: 100));
            RectTransform create = builder.Row("Create", noGuild, 56);
            Set("nameInput", builder.Input("GuildName", create, "새 길드 이름", 30));
            Set("modeButton", builder.Button("JoinMode", create, "승인제", width: 110));
            Set("createButton", builder.Button("CreateButton", create, "생성", width: 100));

            RectTransform inGuild = builder.Column("InGuild", root);
            Set("inGuildPanel", inGuild);
            RectTransform navigation = builder.Row("Navigation", inGuild, 54);
            builder.Label("Heading", navigation, "내 길드", 52, 24);
            Set("infoButton", builder.Button("Info", navigation, "길드 정보", width: 140));
            Button back = builder.Button("BackToChat", navigation, "채팅방", width: 140);
            Set("backButton", back);
            back.gameObject.SetActive(false);
            RectTransform chat = builder.Column("ChatPanel", inGuild);
            Set("chatPanel", chat);
            Set("connectionText", builder.Label("ConnectionStatus", chat, "길드 채팅", 38, 22));
            RectTransform messages = builder.Scroll("Chat", chat, out ScrollRect chatScroll);
            Set("chatScroll", chatScroll);
            Set("emptyChat", Empty(builder, messages, "길드원에게 첫 메시지를 보내보세요.\n이전 접속의 채팅 기록은 보관되지 않습니다."));
            var messageTemplate = builder.Label("MessageTemplate", messages, "닉네임  12:00\n채팅 메시지", 60, 24);
            var messageSize = messageTemplate.GetComponent<LayoutElement>();
            messageSize.preferredHeight = -1;
            messageSize.minHeight = 64;
            Set("messageTemplate", messageTemplate);
            messageTemplate.gameObject.SetActive(false);
            RectTransform input = builder.Row("ChatInput", chat, 64);
            Set("messageInput", builder.Input("Message", input, "길드 메시지 (최대 500자)", 500));
            Set("sendButton", builder.Button("Send", input, "전송", width: 100));

            RectTransform info = builder.Column("InfoPanel", inGuild);
            Set("infoPanel", info);
            Set("infoText", builder.Label("GuildInfo", info, "길드 정보", 80, 24));
            builder.Label("MembersTitle", info, "길드 멤버", 40, 24);
            RectTransform members = builder.Scroll("Members", info, out _);
            Set("membersContent", members);
            RectTransform memberTemplate = builder.Row("MemberTemplate", members, 64);
            builder.Label("Nickname", memberTemplate, "닉네임", 62, 24);
            builder.Button("Transfer", memberTemplate, "위임", width: 90);
            builder.Button("Kick", memberTemplate, "강퇴", width: 90);
            Set("memberTemplate", memberTemplate);
            memberTemplate.gameObject.SetActive(false);
            RectTransform requestsSection = builder.Column("Requests", info);
            Set("requestsSection", requestsSection);
            builder.Label("RequestsTitle", requestsSection, "가입 신청 (길드장)", 40, 24);
            RectTransform requests = builder.Scroll("RequestList", requestsSection, out _);
            Set("requestsContent", requests);
            Set("emptyRequests", Empty(builder, requests, "대기 중인 가입 신청이 없습니다."));
            RectTransform requestTemplate = builder.Row("RequestTemplate", requests, 64);
            builder.Label("Nickname", requestTemplate, "닉네임", 62, 24);
            builder.Button("Approve", requestTemplate, "승인", width: 90);
            builder.Button("Reject", requestTemplate, "거절", width: 90);
            Set("requestTemplate", requestTemplate);
            requestTemplate.gameObject.SetActive(false);
            RectTransform footer = builder.Row("Footer", info, 54);
            builder.Label("LeaveNotice", footer, "다른 멤버가 있으면 위임 후 탈퇴하세요.", 52, 21);
            Set("leaveButton", builder.Button("Leave", footer, "탈퇴", width: 100));
            info.gameObject.SetActive(false);
            inGuild.gameObject.SetActive(false);

            fields.ApplyModifiedPropertiesWithoutUndo();
            Canvas.ForceUpdateCanvases();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = panel.gameObject;
        }

        private static GameObject Empty(GuildUIBuilder builder, RectTransform content, string text)
        {
            var label = builder.Label("Empty", content.parent.parent, text, 80, 23);
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(12, 12);
            label.rectTransform.offsetMax = new Vector2(-12, -12);
            label.gameObject.SetActive(false);
            return label.gameObject;
        }
    }
}
