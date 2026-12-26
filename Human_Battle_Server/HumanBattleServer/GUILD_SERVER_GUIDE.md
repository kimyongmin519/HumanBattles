# 길드 서버와 길드 채팅

## 적용과 실행

서버 프로젝트 폴더에서 실행한다. 실행 중인 서버가 있다면 먼저 종료한다.

```powershell
dotnet ef database update
dotnet run
```

`AddGuilds` 마이그레이션은 Guilds, GuildMembers, GuildJoinRequests와 Users.GuildRevision을 추가한다. 기존 유저·유닛 데이터는 유지한다. API와 Hub는 모두 기존 게임 JWT를 사용한다. HTTP 프로필의 주소는 `http://localhost:5198`이다.

정원은 기본 20명이며 `Guild:Capacity` 설정(또는 `Guild__Capacity` 환경 변수)으로 1~1000 범위에서 변경한다. 길드 생성 비용은 없다. 성장·기부·특전은 이번 구현에 포함하지 않는다.

## 길드 규칙

- 한 계정은 한 길드에만 소속된다. 대기 중인 가입 신청도 계정당 하나다.
- 생성자가 길드장이 된다. 이름은 앞뒤 공백을 제거하고 정규화한 값으로 중복을 검사한다.
- JoinMode는 요청에서 Auto=0, Approval=1이다. 생략 시 Approval이다. 응답에는 문자열로 반환한다.
- 자동 가입 길드는 즉시 가입하고, 승인제 길드는 Pending 신청을 만든다. 신청 시점과 승인 시점 모두 정원을 확인한다.
- 길드를 생성하거나 자동 가입하면 이전 대기 신청은 Canceled가 된다.
- 승인·거절·강퇴·위임은 같은 길드의 길드장만 가능하다. 자신을 강퇴하거나 자신에게 위임할 수 없다.
- 길드장이 탈퇴하면 가장 먼저 가입한 남은 멤버에게 위임한다. 마지막 멤버가 탈퇴하면 길드와 그 길드의 신청 기록을 삭제한다.
- 길드 및 계정의 Revision을 EF Core 동시성 토큰으로 검사한다. 동시 변경 충돌은 409로 반환하며, 클라이언트는 상태를 다시 조회한다.

## REST API

모든 요청에 `Authorization: Bearer <게임 JWT>`를 넣는다. 사용자 ID는 요청 본문 대신 검증된 JWT의 sub에서 가져온다.

| 메서드 | 경로 | 기능 |
| --- | --- | --- |
| GET | /api/guild?search=검색어&page=1&pageSize=20 | 길드 목록 (이름 필터, 최대 페이지 크기 100) |
| GET | /api/guild/me | 내 길드와 멤버 목록, 무소속은 404 |
| POST | /api/guild | 생성, 201과 Location: /api/guild/me |
| POST | /api/guild/{guildId}/join | 즉시 가입 또는 가입 신청 |
| GET | /api/guild/requests | 길드장이 확인하는 대기 신청 |
| GET | /api/guild/requests/mine | 내 대기 신청 목록 |
| POST | /api/guild/requests/{requestId}/approve | 승인 |
| POST | /api/guild/requests/{requestId}/reject | 거절 |
| POST | /api/guild/requests/mine/cancel | 내 대기 신청 취소 |
| POST | /api/guild/leave | 탈퇴 |
| POST | /api/guild/members/{userId}/kick | 강퇴 |
| POST | /api/guild/members/{userId}/transfer | 길드장 위임 |

생성 본문:

```json
{ "name": "인간배틀", "joinMode": 1 }
```

승인제 길드에 신청한 응답:

```json
{ "status": "Pending", "guild": null, "requestId": 1 }
```

자동 가입 응답의 status는 Joined이며 guild에 상세 정보가 포함된다. 승인·강퇴·위임 성공도 길드 상세 정보를 반환한다. 거절·취소·탈퇴 성공은 `{ "message": "..." }`를 반환한다.

길드 상세에는 id, name, joinMode, createdAt, memberCount, capacity, members가 있다. 멤버에는 userId, nickname, role(Master/Member), joinedAt이 있다. 강의의 레벨·경험치·기부·특전 필드는 포함하지 않는다.

업무 오류는 `{ "code": "MasterRequired", "message": "길드장만 실행할 수 있습니다." }` 형식이다. 잘못된 입력은 400, 인증 실패는 401, 길드장 권한 부족은 403, 없는 소속/대상은 404, 정원·중복·동시 변경은 409다. 타 길드의 신청이나 멤버는 404로 처리한다.

## SignalR 계약

- 연결 경로: `/hubs/chat`
- 토큰: .NET/Unity 클라이언트의 AccessTokenProvider. 브라우저 WebSocket/SSE를 위한 access_token 쿼리는 이 Hub 경로에서만 허용한다.
- 토큰 만료 시 연결을 종료한다. 새 토큰으로 다시 연결한다.
- 호출: `SendMessage("guild", text)`
- 호출: `RefreshGroups()` (인자 없음, 현재 DB 소속으로 연결의 그룹 기록 갱신)
- 수신: `ReceiveMessage(ChatMessage)`
- 수신: `GuildChanged(reason)`

ReceiveMessage 데이터:

```json
{
  "channel": "guild",
  "nickname": "복서유저",
  "text": "안녕하세요",
  "guildId": 1,
  "senderId": 7,
  "sentAt": "2026-12-26T00:00:00Z"
}
```

전체 채팅, 임의 채널 가입, 임의 대상 길드 전송은 제공하지 않는다. 비회원은 연결하여 가입 승인 알림을 받을 수 있지만 메시지는 보낼 수 없다. 본문은 앞뒤 공백 제거 후 1~500자, 전송 빈도는 연결당 5초에 5개까지다. 채팅 메시지는 DB에 저장하지 않으며 재접속 시 과거 메시지를 재생하지 않는다.

연결 시 guild:{guildId} 그룹을 기록하지만 그룹 기록만으로 수신 권한을 판단하지 않는다. 송신마다 DB에서 발신자의 소속과 닉네임, 현재 멤버 ID 목록을 읽고 `Clients.Users`로 전달한다. 따라서 강퇴·탈퇴한 사용자가 RefreshGroups를 호출하지 않거나 여러 소켓을 유지해도, 변경이 완료된 뒤 조회한 수신 목록에서는 제외된다. 이미 전송 중이거나 클라이언트에 도착한 메시지를 회수하는 기능은 아니다.

가입 승인은 아직 RefreshGroups를 호출하지 않은 연결에도 반영된다. 재접속 시 그룹은 DB 기준으로 다시 설정된다. sub 기반 IUserIdProvider 덕분에 한 계정의 모든 연결이 동일한 사용자로 식별된다.

GuildChanged의 reason은 created, requested, joined, approved, rejected, canceled, kicked, transferred, left다. 클라이언트는 알림 후 내 길드/신청 목록을 재조회하고 필요하면 RefreshGroups를 호출한다. 길드가 바뀌면 이전 길드의 로컬 채팅 기록을 비우고 guildId가 맞는 메시지를 표시한다. 푸시가 끊긴 동안의 알림은 재생하지 않으므로 재접속 시에도 REST 상태를 다시 조회한다.

## 검증

테스트 프로젝트는 서버의 로컬 연결 설정으로 `hb_guild_test_` 접두사의 고유 임시 DB를 만들고 모든 마이그레이션을 적용한다. 별도 포트의 서버를 실행해 실제 HTTP와 SignalR WebSocket을 검사한 뒤 자신이 만든 DB와 프로세스만 정리한다. 설정된 게임 DB에는 마이그레이션을 적용하지 않는다. 테스트 실행 계정에는 테스트 DB 생성/삭제 권한이 필요하다.

```powershell
dotnet test ../HumanBattleServer.Tests/HumanBattleServer.Tests.csproj --configuration CodexValidation -p:UseAppHost=false
```

검사 범위: 인증, 입력 검증, 이름 중복, 신청/취소/승인/거절, 권한, 정원, 동시 가입과 신청, 위임, 자동 승계/해산, 다른 길드 격리, 다중 연결, 승인 직후 수신, 갱신하지 않은 강퇴/탈퇴 연결의 송수신 차단, 길드 변경, 재접속, 메시지 길이/빈도 제한.

## 참고한 강의

- 4강 p.21~28: Hub, JWT 전달, SendMessage/ReceiveMessage.
- 7강 p.1~7: 실제 길드 소속, RefreshGroups, sub 사용자 식별자, GuildChanged.
- 7강 p.7~13: 길드 API 및 DTO 계약. 성장 기능을 제외하고 서버 계약을 문서화했다.

원문과 다른 점: Hub 인증을 명시하고, 수신 권한이 클라이언트의 그룹 갱신에 의존하지 않게 구성했다. 강의의 일반 채팅, 데모 길드 그룹과 Unity UI 코드는 추가하지 않았다.
