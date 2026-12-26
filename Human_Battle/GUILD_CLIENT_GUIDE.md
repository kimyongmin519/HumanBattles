# 길드와 길드 채팅 클라이언트

## 사용

서버에서 길드 마이그레이션을 적용하고 실행한 뒤 AuthScene에서 로그인한다. LobbyScene 하단의 길드 탭을 선택한다. `Canvas/MiddleBar/LobbyPanelViewport/PanelContent/GuildPanel`에 GuildUIController와 기본 uGUI 화면이 저장되어 있으며 Inspector 참조도 연결되어 있다.

- 무소속: 이름 검색, 이전/다음 페이지, 길드 생성(승인제/자유가입), 가입, 신청 취소.
- 소속: 길드 채팅방을 기본으로 표시한다. 상단 길드 정보 버튼으로 멤버 목록과 탈퇴 화면을 열고 채팅방 버튼으로 돌아간다. 길드 탭을 다시 선택하면 채팅방이 열린다.
- 길드장: 길드 정보 화면에서 가입 신청 승인/거절, 멤버 강퇴/길드장 위임.
- 상단 로그인/종료: 현재 토큰·프로필·소속·채팅 연결을 정리하고 AuthScene으로 이동.

UI는 Unity 기본 Image·Button·InputField와 TextMeshPro를 사용하며 기존 GuildPanel/Title의 폰트를 사용한다. 닉네임과 채팅 내용에는 리치 텍스트를 적용하지 않는다. 배치는 `GuildPanel/GuildUI` 아래의 `NoGuild`, `InGuild/ChatPanel`, `InGuild/InfoPanel`에서 직접 수정한다. 비활성화된 GuildTemplate·MemberTemplate·RequestTemplate·MessageTemplate은 런타임에 복제하는 행의 원본이므로 유지한다.

GuildUIController는 씬 참조를 사용해 상태 전환과 입력을 처리한다. GuildUIBuilder와 Editor/GuildLobbySceneSetup은 에디터 배치 생성용이며 플레이어 빌드에는 포함되지 않는다. 새 빈 GuildPanel을 구성할 때는 LobbyScene을 열고 Tools > Lobby > Build Guild Panel을 사용할 수 있다. 기존 GuildUI가 있으면 중복 생성하지 않는다. 목록과 채팅의 DirectionalScrollRect는 세로 스크롤과 로비 가로 스와이프를 구분한다.

소속 조회가 끝나기 전에는 목록·채팅을 숨기고 조회 상태를 표시한다. 가입 또는 승인 알림을 받으면 채팅방으로 전환하며, 탈퇴·강퇴 시 목록으로 돌아가고 이전 길드의 채팅과 입력을 정리한다. 채팅은 닉네임·시간·본문을 표시하고 긴 본문은 줄바꿈한다.

## 통신과 수명

GuildApi는 기존 ApiClient를 사용한다. GuildClient는 내 길드와 대기 신청 상태를 유지하고 GuildChanged 및 재연결 이후 REST로 다시 확인한다. 404는 code가 NotInGuild인 경우에만 정상적인 무소속으로 처리한다. 네트워크 오류를 무소속으로 취급하지 않는다.

GuildChatConnection은 공식 Microsoft.AspNetCore.SignalR.Client 기반 전송 계층이다. ChatClient가 연결 수명과 메인 스레드 큐, 최대 100개 기록을 관리한다. Hub는 /hubs/chat이며 호출은 SendMessage("guild", text), RefreshGroups(), 수신은 ReceiveMessage와 GuildChanged다.

로그인 후에는 무소속이어도 연결하여 승인 알림을 받는다. 최초 연결 실패는 5초 간격으로 재시도하며, 연결 후 끊김은 SignalR 자동 재연결을 사용한다. 재연결 중에는 중복 연결을 만들지 않는다. 토큰을 새로 설정하면 이전 연결을 종료하고 새 토큰을 사용한다. 이 프로젝트에는 토큰 갱신 API가 없으므로 만료로 401이 확인되면 다시 로그인해야 한다.

메시지를 보낼 때 로컬 에코를 추가하지 않고 서버 수신을 표시한다. 소속이 바뀌면 이전 길드 기록을 제거하고 현재 guildId의 메시지만 표시한다. 로그아웃/계정 변경 시 진행 중이던 이전 세션의 콜백과 조회 응답은 버린다. 채팅은 서버에 영구 보관하지 않는다.

ApiClient의 HTTP 오류도 ApiResult로 변환하여 가입 실패/무소속 등을 UI에서 처리한다. 취소 요청은 OperationCanceledException으로 전달한다. 서버 업무 오류의 code도 ApiError에 보관한다.

## 패키지

NuGetForUnity 4.5.0을 UPM Git 의존성으로 추가하고 Assets/packages.config에 SignalR 10.0.16과 의존 버전을 고정했다. .NET Standard 대상 어셈블리를 사용한다. 패키지를 다시 받으려면 Unity의 NuGet > Restore Packages 또는 NuGetForUnity CLI를 사용한다.

Unity 6.7에 이미 포함된 BCL 어셈블리와 중복되는 패키지 DLL은 PluginImporter에서 비활성화했다. 사용하지 않는 NuGet 소스 생성기 역시 비활성화하고 Unity가 제공하는 분석기를 유지한다.

```powershell
nugetforunity restore "D:/UnityProject/HumanBattles/Human_Battle"
```

Unity Pipeline은 실제 에디터 컴파일/실행 확인을 위한 도구다. 에이전트 스킬이나 AGENTS.md는 수정하지 않는다.

## 두 계정 테스트

플레이어 실행 인자에 서로 다른 `-name`을 주면 PlayerPrefs 토큰 키를 `token_이름`으로 분리한다. 인자가 없는 기존 실행은 기존 `token` 키를 유지한다. 두 플레이어에서 각각 다른 계정으로 로그인한다.

1. A가 승인제 길드를 생성한다.
2. B가 신청하고 A가 승인한다.
3. 두 플레이어에서 길드 메시지가 오고 가는지 확인한다.
4. A가 B를 강퇴하면 B의 소속 화면과 기록이 초기화되고 전송이 막혀야 한다.
5. A의 위임/탈퇴와 새 길드 가입, 재로그인, 연결 재시도도 확인한다.

서버 기본 주소는 ApiClient.ServerUrl 설정을 따른다. 같은 PC의 HTTP 프로필은 http://localhost:5198이다. 다른 기기에서는 localhost 대신 서버 PC 주소와 실제 포트를 사용한다.

## 검증 상태

Unity 6.7 에디터의 실제 스크립트 컴파일을 통과했고 씬의 GuildUIController 참조 누락이 없음을 확인했다.

서버의 UnityClientTransportConnectsReceivesAndLosesPermissionAfterKick 통합 테스트 1개가 통과했다. 실제 클라이언트의 GuildChatConnection 및 ChatMessage 소스를 포함해 접속, 승인 푸시, 메시지 역직렬화와 강퇴 후 발신 거부를 검사하며 고유한 임시 DB만 사용한다.

Unity 플레이 모드와 임시 로컬 HTTP/SignalR 서버로 목록·검색 결과 없음·정원 초과 가입 차단·가입 신청/취소·가입 후 채팅 전환·메시지 송수신·리치 텍스트 비활성화·긴 메시지·길드 정보/채팅 전환·소속 변경 알림 후 기록 초기화를 확인했다. 실제 계정과 기존 DB는 이 UI 검증에 사용하지 않았다. 검증 스크립트와 화면 캡처는 Temp/GuildLobbyImplementation에 있다.

반복 재생 검증에서는 기존 DisableDomainReload 설정에서 TMP OS 폰트의 추가 아틀라스가 파괴된 뒤 캐시에 남는 오류도 확인했다. 사용자 선택에 따라 폰트 코드·설정은 변경하지 않고 현재 에디터의 임시 폰트/머티리얼 캐시만 정리했다. 이 반복 재생 문제의 영구 수정은 이번 작업에 포함하지 않는다.
