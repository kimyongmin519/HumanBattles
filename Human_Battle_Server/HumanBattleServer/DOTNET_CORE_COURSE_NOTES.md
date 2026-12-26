# 닷넷코어 기초 수업 1~8차시 학습 기록

작성일: 2026-12-05

## 이 기록의 목적과 사용법

선생님이 제공한 PDF 8개, 총 247쪽을 읽고 정리한 학습 참고 문서다. 학습 중 질문이 생기면 해당 차시의 설명, 클래스 이름, API 경로, 원문 페이지와 현재 프로젝트 코드를 함께 확인한다. 수업 전체 코드를 복제한 문서가 아니라 개념, 처리 흐름, 통신 계약, 차시 간 변경점, 오류 확인 지점을 정리했다.

- 작업 기준 루트: `D:\UnityProject\HumanBattles\Human_Battle_Server\HumanBattleServer`
- 서버 프로젝트: `HumanBattleServer.csproj`. Unity 클라이언트 루트 `D:\UnityProject\HumanBattles\Human_Battle`와 구분한다.
- PDF의 프로젝트명과 네임스페이스는 주로 `GameServer`다. 이를 현재 프로젝트의 `HumanBattleServer`와 혼동하지 않는다.
- 페이지는 각 PDF의 첫 페이지를 1로 세는 실제 PDF 페이지 번호다. 본문 중 수업 날짜나 “여기까지” 표시는 차시 순서나 현재 학습 진도를 뜻하지 않는다.
- 아래의 “수업 내용”은 원문의 설계와 예제를 설명한다. “코드 대조 주의점”은 원문에서 확인한 불일치나 별도 해설이다. 주의점의 수정 예시는 프로젝트에 적용한 코드가 아니다.
- PDF 안의 설치, 구현, 과제, 링크는 학습 자료의 내용이다. 이 기록 작업에서 이를 실제 실행하거나 서버 기능을 구현하지 않았다. PDF가 참조한 외부 Drive 파일과 DevLib 소스는 별도로 제공받거나 검사하지 않았다.
- PDF 전체 페이지의 텍스트를 확인하고, 도식·화면 설정·주요 불일치가 있는 대표 17쪽은 렌더링해서 대조했다. 원본 이미지나 외부 패키지의 모든 세부 동작을 실행 검증한 것은 아니다.
- 패키지 버전과 Google Console 화면은 수업 당시 예시다. 실제 설치·구현을 진행할 때 현재 프로젝트와 공식 문서에서 호환성을 다시 확인한다.

### 원본 자료와 페이지 색인

원본 공통 폴더는 `C:\Users\User\Downloads`다. 아래 링크는 이 컴퓨터의 실제 원본 경로다.

| 차시 | 원본 | 쪽수 | 주요 범위 |
| --- | --- | ---: | --- |
| 1 | [MySQL 설치와 EFCore 서버 제작](<C:/Users/User/Downloads/01. MySQL설치와 EFCore를 활용한서버 제작 (1).pdf>) | 16 | p.1~4 환경·Swagger·EF, p.5~9 모델·DB 연결·마이그레이션, p.10~16 회원가입 계층 |
| 2 | [Unity 클라이언트와 통신](<C:/Users/User/Downloads/02.유니티 클라이언트를 만들고 통신하기 .pdf>) | 26 | p.1~6 테마·로딩 화면, p.7~14 공통 HTTP·DTO·회원가입 API, p.15~18 테스트·로딩·씬, p.19~26 가입 UI |
| 3 | [JWT 로그인](<C:/Users/User/Downloads/03. 토큰인증(JWT)을 통한 로그인 구현하기.pdf>) | 18 | p.1~4 JWT·토큰 서비스, p.5~7 로그인·인증 설정, p.8~14 클라이언트 토큰·자동 로그인, p.15~18 메인 화면 |
| 4 | [로그인 데이터와 SignalR 채팅](<C:/Users/User/Downloads/04. 로그인데이터 사용과 SignalR을 이용한 채팅 구현.pdf>) | 34 | p.1~2 메인 메뉴, p.3~10 캐릭터·경험치 API, p.11~20 Town HUD, p.21~28 Hub·채팅 클라이언트, p.29~34 UI·버그 수정 |
| 5 | [던전·레벨업·보상](<C:/Users/User/Downloads/05. 던전 플레이와 플레이어 레벨업, 그리고 보상.pdf>) | 30 | p.1~7 마스터 데이터·런·DTO, p.8~12 서비스·API·설정, p.13~19 테스트 클라이언트, p.19~30 공통 HUD 분리 |
| 6 | [길드 시스템 서버](<C:/Users/User/Downloads/06 게임 컨텐츠 추가하기 - 길드시스템.pdf>) | 55 | p.1~12 기본 길드, p.13~27 승인·관리, p.28~38 성장·기부, p.38~55 특전·보상 연계 |
| 7 | [길드 시스템 클라이언트 연결](<C:/Users/User/Downloads/07. 길드시스템을 클라이언트와 연결하기..pdf>) | 47 | p.1~7 길드 그룹·변경 푸시, p.7~14 DTO·API·연결 수정, p.14~23 오버레이·이벤트, p.23~34 ViewModel·공통 섹션, p.35~47 개별 섹션 |
| 8 | [Google 로그인](<C:/Users/User/Downloads/08. 구글 로그인 구현하기.pdf>) | 21 | p.1~4 Google 설정, p.5~11 서버 검증·계정·JWT, p.11~18 데스크톱 OAuth·PKCE, p.19~21 게임 로그인 연결 |

### 현재까지 이 채팅에서 확인된 학습 상태

이 항목은 수업 예제의 구현 완료 목록과 구분한다.

- 서버는 `net10.0`, `Microsoft.NET.Sdk.Web` 기반이다. 확인 당시 EF Core Design 및 Pomelo는 `9.0.0`이었다.
- 첫 마이그레이션 파일 `20261202061927_InitialCreateUser.cs`와 스냅샷이 있다.
- 사용자가 제공한 성공 로그에 `CREATE DATABASE human_battle`, `CREATE TABLE Users`, 마이그레이션 이력 INSERT와 `Done.`이 있다. 사용자는 HeidiSQL에서도 DB와 테이블 생성을 확인했다.
- 실제 프로젝트는 확인 당시 `UserName`, 수업 예제는 `Username`을 사용한다. 앞으로 서비스·DTO·매핑을 작성할 때 실제 코드를 확인한다.
- 현재 `AppDbContext`는 확인 당시 `Entities` 네임스페이스에 있었다. 수업의 `GameServer.Data` 경로를 그대로 가정하지 않는다.
- 회원가입 API, JWT, 캐릭터, 던전, 길드, Google 로그인까지 구현됐다고 가정하지 않는다. 이번 기록 작성은 기능 구현이 아니다.
- 앞서 발생한 인증 오류는 MySQL 계정 자리에 예시 문자열 `db-username-here`가 들어간 상태에서 발생했다. 실제 계정으로 수정한 후 업데이트가 성공했다.
- MySqlConnector `2.4.0`의 `NU1902` 경고에 대해 `2.6.1` 직접 참조를 안내했다. 실제 설치 완료 여부는 이 기록 시점에 확인하지 않았다. 해당 경고의 수정 버전은 [공식 2.6.1 릴리스](https://github.com/mysql-net/MySqlConnector/releases/tag/2.6.1)에서 확인했다.
- 실제 DB 비밀번호, JWT 비밀키, OAuth 비밀값은 이 문서에 기록하지 않는다.

## 공통 구조와 용어

| 구성 | 역할 | 수업에서의 예 |
| --- | --- | --- |
| ASP.NET Core | HTTP 요청을 받고 응답하는 웹 애플리케이션 기반 | `Program.cs`, 미들웨어, Controller |
| Entity | DB에 저장할 데이터의 모델 | `User`, `Character`, `DungeonRun`, `Guild` |
| DbContext | 모델·관계를 알고 조회·변경·저장을 수행하는 EF 작업 단위 | `AppDbContext` |
| DbSet | 특정 엔티티를 조회·추가하는 진입점 | `_db.Users`, `_db.GuildMembers` |
| DTO | 클라이언트와 서버 사이의 요청·응답 계약 | `RegisterRequest`, `LoginResponse` |
| Controller | 경로·HTTP 메서드·입력·인증을 받아 서비스 결과를 HTTP 응답으로 변환 | `AuthController`, `GuildController` |
| Service | 회원가입·보상·가입 승인 같은 처리 규칙 | `AuthService`, `DungeonService` |
| 마스터 데이터 | 몬스터·던전·길드 밸런스 같은 서버 소유 정의 | `GameData/*.json`, `GameCatalog` |
| 마이그레이션 | 모델 변경을 DB 구조 변경 코드로 기록 | `InitialCreateUser`, `AddGuild` |
| 인증 / 인가 | 누구인지 검증 / 해당 작업을 허용할지 판단 | JWT 검증 / 길드장 검사 |
| SignalR Hub | 연결된 클라이언트와 실시간 메서드 호출·이벤트 전송 | `ChatHub` |

처리 흐름은 다음과 같은 실제 호출의 순서로 읽으면 된다.

```csharp
// Unity: 통신 계약에 맞춘 요청
await ApiClient.Instance.PostAsync<UserResponse>("/api/auth/register", request);

// 서버 Controller: HTTP 진입점에서 서비스 호출
UserResponse? result = await _authService.RegisterAsync(request);

// 서버 Service: DB 변경 후 응답용 DTO로 변환
_db.Users.Add(user);
await _db.SaveChangesAsync();
return UserResponse.FromEntity(user);
```

Entity를 그대로 내보내지 않고 DTO로 변환하면 `PasswordHash`와 내부 관계를 응답에서 제외하고 클라이언트가 필요한 값만 전달할 수 있다. DTO를 바꾼다고 DB 컬럼이 자동으로 생기지는 않으며, Entity나 모델 구성을 바꾸면 마이그레이션 필요 여부를 확인한다.

DI는 필요한 객체를 생성자에 넣어주는 구성이다. 수업은 `AuthService`, `CharacterService`, `DungeonService`, `GuildService`를 Scoped로 등록하고, 마스터 데이터는 Singleton으로 공유한다. `AddDbContext`의 기본 수명은 Scoped이므로 같은 HTTP 요청의 서비스들이 같은 Context를 받는 구성이 중요하다. “Service라는 이름이면 무조건 Singleton 불가”라는 일반 규칙은 아니며, 보유 상태·의존 객체의 수명·동시 사용 방식을 기준으로 판단한다.

## 1차시 - MySQL, EF Core, 첫 회원가입 API

### 목표와 준비 (p.1~5)

클라이언트는 Unity, 웹 서버는 ASP.NET Core, 데이터 저장은 MySQL, DB 접근은 EF Core/Pomelo를 사용한다. 수업 예시 환경은 MySQL Community Server `8.0.46`, .NET SDK `10.0.301`, 타깃 `net10.0`이다. 이는 수업의 버전 기록이며 최신 버전 목록은 아니다.

`dotnet new webapi -o GameServer`로 프로젝트를 만들고 `dotnet run`으로 실행한다. 실제 포트는 `Properties/launchSettings.json`과 실행 로그로 확인한다. PDF에는 `5071`이 등장하지만 차시별 예제 주소가 항상 같지는 않다.

Swagger UI와 OpenAPI JSON은 서로 다르다. 수업은 `AddOpenApi`, `MapOpenApi`로 문서를 제공하고, `UseSwaggerUI`에서 `/openapi/v1.json`을 읽어 `/swagger/index.html`에 표시한다. 관련 매핑이 Development 조건 안에 있으므로 실행 환경에 따라 보이지 않을 수 있다.

수업의 주요 도구와 패키지는 다음과 같다.

```powershell
dotnet tool install --global dotnet-ef
dotnet add package Pomelo.EntityFrameworkCore.MySql --version 9.0.0
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.0.0
dotnet add package Swashbuckle.AspNetCore.SwaggerUI
```

`dotnet-ef`는 CLI 도구이며 서버 런타임 패키지와 구분한다. 새로 설치할 때는 무조건 수업의 버전 생략 명령을 반복하기보다 EF 도구·Design·Provider의 호환 버전을 확인한다.

### User, DbContext, 비밀 설정 (p.5~8)

`User`의 처음 필드는 `Id`, `Username`, `Nickname`, `PasswordHash`, `Gold`, `CreatedAt`이다. `Id`는 DB 내부 PK, `Username`은 로그인 ID, `Nickname`은 표시 이름이다. `Gold`는 계정 공용 재화이며 생성 시각은 UTC를 사용한다.

`AppDbContext.Users`가 `Users` 테이블의 진입점이다. `OnModelCreating`에서 `Username` 고유 인덱스를 설정한다.

```csharp
public DbSet<User> Users => Set<User>();

modelBuilder.Entity<User>()
    .HasIndex(u => u.Username)
    .IsUnique();
```

`OnModelCreating`은 EF 모델을 구성한다. 런타임 조회 때마다 직접 테이블을 만드는 함수가 아니다. 마이그레이션 도구도 이 모델을 이용하며, 모델 캐시는 구성 조건에 따라 재사용된다.

`dotnet user-secrets init`은 프로젝트에 `UserSecretsId`를 연결한다. 실제 개발용 값은 Windows의 `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`에서 관리한다. 로컬 설정 저장 방식이며 암호화 저장소라고 설명하지 않는다.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'server=localhost;port=3306;database=human_battle;user=<실제계정>;password=<실제비밀번호>'
```

위 `<...>`는 반드시 실제 값으로 바꿀 자리다. `database` 이름은 만들 DB를 지정하는 것이며, DB 로그인 계정을 생성하는 명령이 아니다. DB 생성에는 해당 계정의 권한도 필요하다. `GetConnectionString("DefaultConnection")`으로 읽고 `AddDbContext`의 `UseMySql`에 전달한다.

### 마이그레이션의 의미 (p.8~10)

```powershell
dotnet ef migrations add InitialCreateUser
dotnet ef database update
```

첫 명령은 현재 모델과 이전 모델 스냅샷의 차이를 C# 변경 파일로 만든다. `InitialCreateUser`는 개발자가 정하는 변경 이름이며 명령어·테이블 이름·예약어가 아니다. 둘째 명령은 미적용 변경을 실제 DB에 실행한다. `__EFMigrationsHistory`는 적용 이력을 기록한다.

- `Up`은 변경 적용, `Down`은 되돌릴 때 사용할 작업이다.
- `dotnet ef database update <마이그레이션이름>`은 DB를 그 대상 상태로 이동시킨다. 항상 롤백인 것은 아니며 현재 상태보다 뒤의 대상이면 적용도 한다.
- `dotnet ef database update 0`은 적용 전 상태로 되돌리는 명령이다. 수업의 설명용 명령이며 실제 데이터가 있는 DB에서 실행하기 전 삭제되는 구조·데이터를 확인한다.
- `dotnet ef migrations remove`는 마지막 마이그레이션을 제거하는 도구다. 이미 적용한 경우는 DB 상태와의 관계를 먼저 확인한다. 과거 파일을 탐색해 전부 자동 삭제하는 명령이 아니다.

### 회원가입 계층 (p.10~16)

`AddControllers()`로 컨트롤러 서비스를 등록하고 `MapControllers()`로 경로를 연결한다. `[Route("api/[controller]")]`의 `[controller]`는 `AuthController`에서 `Controller`를 제외한 이름을 사용하므로 `/api/auth`가 된다.

`RegisterRequest`의 검증은 아이디 3~50자, 닉네임 2~50자, 비밀번호 6~100자다. `[ApiController]`와 DataAnnotations가 유효하지 않은 요청에 400 응답을 만드는 구성이다. `null!`는 컴파일러의 nullable 경고를 억제하는 표현이며 런타임 null 검사를 대신하지 않는다.

`AuthService.RegisterAsync`의 순서는 아이디 중복 조회, User 생성, `IPasswordHasher<User>`로 해시 생성, `Add`, `SaveChangesAsync`, `UserResponse.FromEntity` 변환이다. `Add`만으로 INSERT가 완료되는 것은 아니다.

`AuthController.Register`는 중복 결과를 409 `Conflict`로, 성공을 201 `Created`로 보낸다. 예제의 `Location: /api/users/{id}`는 생성된 리소스 주소를 나타내지만 이 차시에 해당 조회 API까지 구현되어 있다고 가정하지 않는다.

확인 순서는 서버 빌드, DB 로그인, 마이그레이션 생성 여부, DB 적용, Controller·Service 등록, 실제 POST 순으로 잡는다. 인증 실패는 DB 구조 생성 이전 단계에서 발생할 수 있다.

## 2차시 - Unity 공통 HTTP 계층과 회원가입 화면

### UI와 씬 (p.1~6, p.15~26)

수업 UI는 UI Toolkit이다. `Desktop_Theme.tss`가 기본 런타임 테마와 `Variables.uss`, `CommonButton.uss`를 가져오고 `PanelSettings`와 `UIDocument`에 연결된다. SDF 글꼴은 `-unity-font-definition`을 사용한다. UGUI로 구현한 프로젝트라면 네트워크 구조만 대응시키고 UI Toolkit의 구성 자체를 강제로 따라갈 필요는 없다.

`AbstractUIScreenController`는 `OnEnable`에서 `rootVisualElement`를 얻어 `Bind()`를 호출하며, `Q<T>`, `Btn`, `Lbl`, 메시지 표시를 공통화한다. `LoadingUIController`는 `(labelText, Func<Task>)` 목록을 순회해 상태·진행률을 표시하고 최소 표시 시간 후 로그인 씬으로 간다. 예시 `Task.Delay`는 실제 서버 연결 확인이나 에셋 로딩을 대신하는 자리표시자다.

`SceneRouter`는 `LoadingScene`, `LoginScene`, `MainScene`, `TownScene` 이름을 모아 씬 이동을 호출한다. 씬 이름뿐 아니라 Unity Build 목록에 등록되어야 한다.

### 통신 결과와 오류 계약 (p.7~12)

| 타입 | 주요 값 | 의미 |
| --- | --- | --- |
| `ApiResult<T>` | `IsSuccess`, `Data`, `StatusCode`, `Error` | 성공 데이터와 실패 데이터를 일관된 형태로 전달 |
| `ApiError` | `Message`, `Status`, `Errors`, `Raw` | 표시 메시지·HTTP 상태·필드 검증 오류·원문 |
| `ProblemDetailsDto` | `Title`, `Message`, `Errors` | 서버 오류 JSON을 클라이언트가 읽는 형태 |

검증 오류의 `errors`는 필드 이름에 문자열 배열이 연결되는 구조다. `ApiError.ToUserMessage()`는 필드 오류 중 첫 항목을 우선 표시하고 일반 메시지로 대체한다. 단순 `{ message: ... }` 오류와 검증 오류의 형태가 다르기 때문에 공통 파싱이 필요하다.

### ApiClient 흐름 (p.8~14)

Unity 패키지 `com.unity.nuget.newtonsoft-json`으로 Newtonsoft JSON을 사용한다. `CamelCasePropertyNamesContractResolver`로 송신 JSON 이름을 camelCase로 맞추고 null 값은 생략한다. 실제 서버·클라이언트 필드명과 타입 계약이 맞아야 한다.

`ApiClient`는 씬 시작 전 Bootstrap으로 생성되고 `DontDestroyOnLoad`로 유지된다. 범용 `SendAsync<TRes>(method, path, body, ct)`가 다음을 처리한다.

1. 서버 URL과 경로 조합, `UnityWebRequest` 생성, 타임아웃·다운로드 핸들러 지정.
2. body가 있으면 JSON UTF-8 바이트로 변환해 업로드 핸들러와 `Content-Type` 지정.
3. `Accept: application/json` 설정, 취소 토큰 콜백에 `Abort` 연결, 전송 대기.
4. 성공이면 응답 JSON을 `TRes`로 읽고 `ApiResult.Success` 반환.
5. 실패면 `ParseError`로 본문과 전송 오류를 읽어 `ApiResult.Failure` 반환.

`GetAsync`, `PostAsync`, `PutAsync`, `DeleteAsync`는 이 함수를 감싼다. 수업은 CRUD에 GET/POST/PUT/DELETE를 대응시키지만 HTTP 메서드가 이 네 개뿐인 것은 아니다.

```csharp
return ApiClient.Instance.PostAsync<UserResponse>(
    "/api/auth/register", reqBody, ct);
```

`AuthApi.RegisterAsync`가 요청 DTO를 만들어 위와 같이 호출한다. UI는 HTTP 직렬화 코드를 직접 반복하지 않고 `AuthApi` 결과를 읽는다.

### 가입 UI 흐름과 확인점 (p.14~26)

`WebRequestTest.TestRegister`로 먼저 UI 없이 서버 저장을 확인한 후 `LoginUIController`를 붙인다. 로그인/가입 탭에 따라 닉네임·비밀번호 확인 입력창 표시를 바꾼다. 제출 시 아이디·비밀번호, 닉네임, 비밀번호 확인 일치를 확인하고 `_isBusy`로 중복 클릭을 막는다. 성공하면 로그인 탭으로 돌아가고 실패하면 `ApiError`를 표시한다. 실제 로그인은 3차시다.

`Button.clicked`는 `Action`이므로 `Task` 반환 함수를 직접 연결할 수 없다. 수업의 `TaskExtensions.Forget`는 `Task`의 예외를 관찰해 로그로 남기며 아래처럼 연결한다.

```csharp
_submitBtn.clicked += () => HandleSubmit().Forget();
```

코드 대조 주의점:

- p.8의 `serverUrl`은 `5203`, 다른 예제는 `5071`이다. 실행 중인 서버 주소를 기준으로 맞춘다.
- p.19의 로그인 UXML 제목이 `LoadingScreenView.uxml`로 표기되지만 내용은 로그인 화면이다.
- p.10의 `Content-Type` 설정 뒤 설명 문구는 C# 주석으로 처리되어야 한다. 복사할 때 일반 텍스트를 코드에 넣지 않는다.
- p.10~12의 `await using (ct.Register(...))`는 사용 중인 Unity/.NET API의 비동기 Dispose 지원 여부를 확인한다. 동기 `IDisposable` 등록이면 `using`으로 수명을 관리할 수 있다.
- `await req.SendWebRequest()`의 지원 여부는 Unity 버전 또는 제공된 확장에 달린다. PDF의 외부 라이브러리를 검사하지 않았으므로 모든 Unity 버전에서 같은 코드가 컴파일된다고 단정하지 않는다.
- 테스트 코드도 실패 결과에서 `Data.Id`를 바로 읽으면 안 된다. `IsSuccess`와 오류 본문을 먼저 확인한다.

## 3차시 - JWT 로그인, 프로필, 자동 로그인

### JWT와 서버 설정 (p.1~7)

JWT는 점으로 구분된 Header, Payload, Signature를 갖는다. 수업 방식은 HS256 대칭키 서명이다. Header·Payload는 Base64url로 읽을 수 있어 비밀번호나 비밀키를 넣는 저장소가 아니다. 서명 검증이 변조를 찾아내는 역할을 한다. 인코딩, 암호화, 서명은 서로 다른 개념이다.

`Microsoft.AspNetCore.Authentication.JwtBearer`를 추가하고 충분히 긴 랜덤 `Jwt:Key`는 User Secrets에 둔다. PDF의 공개 예시 비밀키를 실제 키로 재사용하지 않는다. `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes`는 설정 파일에 두며 수업 만료 시간 예시는 120분이다.

`TokenService.CreateToken(User)`는 `sub`에 내부 User ID, `unique_name`에 로그인 ID, `nickname`에 표시 이름, `jti`에 토큰 고유 ID를 넣는다. UTC 만료 시각과 HMAC 서명을 지정해 문자열 토큰과 만료 시각을 반환한다.

### 로그인과 인증 미들웨어 (p.4~7)

`LoginRequest`는 `Username`, `Password`, `LoginResponse`는 `Token`, `ExpiresAt`, `User`다. `AuthService.LoginAsync`는 User 조회, 저장된 비밀번호 해시 검증, 토큰 발급, 응답 DTO 변환을 한다. 실패 원인을 외부에 상세히 구분하지 않고 Controller에서 401로 돌려준다.

`GET /api/auth/me`는 `[Authorize]`를 붙이고 검증된 `User`의 `sub`에서 ID를 읽어 프로필을 조회한다. 클라이언트가 보내는 임의 User ID를 본인 식별 기준으로 쓰지 않는다.

```csharp
options.MapInboundClaims = false;
// 토큰에 넣은 "sub"라는 이름을 그대로 읽기 위한 설정

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

서버 검증 설정은 발급자, 수신자, 만료, 서명 키를 확인한다. 발급 코드와 검증 코드의 Issuer/Audience/Key가 맞아야 한다. `AddAuthorization()`과 서비스 등록도 필요하다. 인증은 신원을 만들고 인가는 접근 가능 여부를 확인하므로 순서를 구분한다.

### Unity 토큰과 세션 (p.8~14)

`ApiClient.SetToken`은 메모리 및 PlayerPrefs에 토큰을 저장하고 이후 HTTP 요청에 아래 헤더를 붙인다.

```csharp
req.SetRequestHeader("Authorization", $"Bearer {Token}");
```

`Session.CurrentUser`는 게임 실행 중 표시할 프로필 캐시다. 이 값이 있다고 서버 인증까지 통과하는 것은 아니다. 정적 Session은 `SubsystemRegistration`에서 초기화하여 Domain Reload를 끈 플레이에서도 이전 값이 남지 않도록 한다.

일반 로그인 성공 후 토큰 저장, Session 저장, MainScene 이동 순으로 처리한다. 자동 로그인은 저장된 토큰으로 `/api/auth/me`를 호출해 서버 검증을 통과한 경우만 진행한다. 예제는 실패 시 토큰을 지우지만, 실제 문제를 진단할 때는 일시적 네트워크 장애와 인증 거절을 구분한다.

### 메인 화면과 주의점 (p.15~18)

Main 화면은 Play, Option, Quit, 설정 팝업, 로그아웃 버튼을 준비한다. 동작은 4차시에서 연결한다.

- PlayerPrefs는 수업의 간단한 저장 예제다. 토큰을 암호화해 안전하게 보관하는 저장소라고 설명하지 않는다.
- p.12~13은 토큰 전체를 로그로 출력한다. 실제 사용에서는 토큰 원문을 진단 로그에 남기지 않는다.
- p.10의 `LoginRequest` 초기화 구문 `{]`는 문법상 불일치다. `{`로 시작하는 객체 초기화여야 한다.
- 이 수업은 Refresh Token 발급·회전·서버 토큰 폐기 목록을 구현하지 않는다. 토큰 저장과 자동 로그인만으로 그 기능까지 있다고 가정하지 않는다.

## 4차시 - 캐릭터와 SignalR 실시간 채팅

### 메인 메뉴와 User/Character 분리 (p.1~10)

`MainUIController`는 Session이 없으면 `/api/auth/me`로 조회하고, 유효한 프로필이 없으면 로그인 씬으로 보낸다. Play는 Town, 로그아웃은 토큰·Session 제거 후 Login, Quit은 앱 종료다.

계정은 인증·골드, 캐릭터는 레벨·경험치를 담당한다. `Character`에 `Id`, `UserId`, `User`, `Level=1`, `Exp=0`을 두고 `User.Character` 탐색 속성을 추가한다.

```csharp
modelBuilder.Entity<User>()
    .HasOne(u => u.Character)
    .WithOne(c => c.User)
    .HasForeignKey<Character>(c => c.UserId);
```

회원가입 시 Character를 함께 만들고, 로그인·프로필 조회 시 `.Include(u => u.Character)`로 관련 데이터를 읽는다. 기존 계정의 Character가 없으면 로그인 처리에서 생성한다. 마이그레이션 예시 이름은 `AddCharacterEntity`다. 테이블 생성만으로 모든 기존 User의 Character 행까지 자동 생성됐다고 가정하지 않는다.

`CharacterResponse`는 `Level`, `Exp`, `ExpToNextLevel`이다. `Leveling.RequiredExp(level) = 100L * level`이고, 경험치를 더한 뒤 while 문으로 여러 단계 레벨업을 처리한다.

```csharp
while (character.Exp >= Leveling.RequiredExp(character.Level))
{
    character.Exp -= Leveling.RequiredExp(character.Level);
    character.Level++;
}
```

예를 들어 1레벨 경험치 0에서 350을 받으면 100, 200을 차례로 소비해 3레벨 경험치 50이 된다. `ExpToNextLevel`은 이 코드에서 “다음 레벨 필요 총량”이며 “남은 양”은 아니다.

`CharacterService`는 `GetOrCreateAsync`, `GetByUserIdAsync`, `AddExpAsync`를 제공한다. `GET /api/character/me`, 테스트용 `POST /api/character/me/gain-exp`를 만들고 `CharacterService`를 Scoped 등록한다. 자유 경험치 요청은 5차시에서 제거한다.

### Town HUD (p.11~20)

Town UI에는 닉네임·레벨·HP·EXP, 스킬 슬롯 Q/E/R/F, 일반/길드 채팅, 마을 나가기가 있다. HP 100/100과 스킬 슬롯은 자리표시자이며 이 단계에서 전투·스킬 서버 기능은 없다. EXP는 서버 응답으로 비율을 계산해 표시한다.

### SignalR 서버 계약 (p.20~24)

REST는 요청에 응답하고, SignalR은 연결을 유지해 서버가 이벤트를 밀어줄 수 있다. 핵심은 Hub(메서드와 이벤트), Connection(한 연결), Group(연결 묶음)이다. 실제 전송 방식은 WebSocket 등을 사용하며 서버·클라이언트·플랫폼 지원에 따라 달라진다.

- 허브 경로: `/hubs/chat`
- 클라이언트가 부르는 서버 메서드: `SendMessage(channelCode, text)`
- 서버가 보내는 클라이언트 이벤트: `ReceiveMessage`
- DTO: `ChatMessage(Channel, Nickname, Text)`
- 4차시 그룹: `general`, 데모용 `guild:demo`

```csharp
builder.Services.AddSignalR();
app.MapHub<ChatHub>("/hubs/chat");
```

닉네임은 클라이언트가 보낸 임의 이름이 아니라 JWT의 `nickname` 클레임에서 읽는다. 수업은 `JwtBearerEvents.OnMessageReceived`에서 `/hubs/chat` 아래 요청의 `access_token` 쿼리를 읽는다. 헤더 사용 제약은 클라이언트·전송 방식에 따라 다르므로 “모든 WebSocket은 Authorization 헤더가 없다”로 일반화하지 않는다.

토큰 추출 설정만으로 Hub에 인증 필수가 강제되지는 않는다. 원문의 `ChatHub` 선언과 매핑 예시에는 `[Authorize]` 또는 `RequireAuthorization()`이 보이지 않는다. 인증된 사용자 전용 채팅을 구현할 때 실제 Hub 접근 제한도 별도로 확인한다.

### ChatClient와 UI (p.24~34)

수업은 NuGetForUnity로 `Microsoft.AspNetCore.SignalR.Client` `8.0.11`을 설치한다. Unity용 클라이언트 런타임과 서버 `net10.0`은 다른 대상이므로 서버 버전을 그대로 클라이언트 패키지에 대입하지 않는다.

`ChatClient`는 앱 수명 동안 연결을 유지한다. `HubConnectionBuilder`, `WithUrl`, `AccessTokenProvider`, `WithAutomaticReconnect`로 연결을 준비하고 `StartAsync`로 시작한다. `.On<ChatMessage>("ReceiveMessage", ...)`로 수신하고 `InvokeAsync("SendMessage", channel, text)`로 보낸다.

SignalR 콜백 작업은 `ConcurrentQueue<Action>`에 넣고 Unity `Update()`에서 실행한다. UI 변경과 히스토리 전달을 메인 스레드에서 처리하기 위해서다. 메시지 히스토리는 최대 100개, UI 채널 로그는 채널별 최대 200개다. 이 버퍼는 DB에 저장된 영구 채팅 기록이 아니다.

UI는 연결 이벤트를 구독하고 OnDisable에서 해제한다. 서버가 발신자에게도 브로드캐스트하므로 전송 시 로컬에 같은 메시지를 중복 삽입하지 않는다. 씬 이동 후 히스토리를 다시 표시한다.

Enter 키가 두 번 필요했던 문제는 `KeyDownEvent`를 `TrickleDown.TrickleDown` 단계에서 받아 전송하고 전파를 중단하는 방식으로 수정한다. 일반/길드 탭별 로그를 Dictionary로 분리하고 탭 변경 시 활성 채널을 다시 그린다.

두 Unity 테스트 플레이어가 같은 PlayerPrefs 토큰 키를 공유하면 동일 계정으로 보일 수 있다. 수업은 실행 인자 `-name`을 읽어 토큰 키에 접미사를 붙인다. 7차시에는 완료된 실패 연결 Task가 재시도를 막는 문제도 수정한다.

로그아웃·유저 교체에서는 HTTP 토큰·Session뿐 아니라 `ChatClient.DisconnectAsync()`의 연결·히스토리 정리도 연결되어 있는지 확인한다. 수업 초반 Main 로그아웃 코드에는 채팅 종료 호출이 아직 없다.

## 5차시 - 던전 런과 서버 보상 정산

### 정의 데이터와 플레이 기록 (p.1~7)

수업은 실제 던전 전투 대신 버튼으로 결과 제출을 시험한다. 던전 정의는 JSON, 한 판 진행 기록은 DB로 분리한다.

| 파일/타입 | 내용 |
| --- | --- |
| `GameData/monsters.json`, `MonsterDef` | 몬스터 ID·이름·경험치·골드 단가 |
| `GameData/dungeons.json`, `DungeonDef`, `DungeonSpawn` | 던전 ID·이름·클리어 골드·몬스터 종류와 최대 수 |
| `GameCatalog` | 시작 시 JSON 로드, ID Dictionary 구성, 참조 무결성 확인 |
| `DungeonRun` | User ID, Dungeon ID, 상태, 시작/완료 시각, 정산 결과 |

예시 몬스터는 슬라임(경험치20/골드10), 스켈레톤(35/25), 킹 슬라임(150/120)이다. 던전1은 슬라임10+킹슬라임1과 보너스150, 던전2는 슬라임10+스켈레톤10과 보너스250이다.

`GameCatalog.LoadFrom(ContentRootPath)`가 시작 시 데이터를 읽어 Singleton으로 제공한다. JSON을 수정해도 이 예제는 자동 재로딩되지 않으므로 서버를 재시작해 읽는다. DB 마이그레이션과는 별개다.

`DungeonRunStatus`는 `InProgress`, `Completed`이며 User와 Run은 1:N이다. `DungeonRuns`에 `(UserId, Status)` 인덱스를 두고 `CreateDungeonRun` 마이그레이션으로 테이블을 만든다.

### 입장과 정산의 계약 (p.5~12)

| 동작 | 요청 | 응답 |
| --- | --- | --- |
| 입장 | `POST /api/dungeon/{dungeonId}/enter`, 본문 없음 | `DungeonEnterResponse`: RunId·DungeonId·Name·Spawns |
| 완료 | `POST /api/dungeon/runs/{runId}/complete`, `Kills` 목록 | `DungeonResultResponse`: 처치 수·획득 골드/경험치·총 골드·캐릭터 |

입장 시 카탈로그에서 던전을 찾고 DB에 Run을 저장한다. 정산은 다음 순서다.

1. Run 존재, JWT 사용자와 소유자 일치, 진행 중 상태인지 확인.
2. Run의 DungeonId로 서버 정의를 읽고 몬스터별 스폰 상한을 구성.
3. 요청의 같은 MonsterId를 GroupBy로 합산.
4. 던전에 없는 몬스터는 무시하고 인정 처치 수를 0~상한으로 제한.
5. 서버 단가로 골드와 경험치를 계산하고 클리어 보너스를 추가.
6. User 골드·Run 완료 상태·시간·정산 값을 변경하고 Character 경험치와 레벨을 갱신.
7. 서버가 인정한 결과와 갱신 상태를 응답.

```csharp
int killed = Math.Clamp(claimedCount, 0, cap);
goldGained += (long)killed * monster.Gold;
expGained += (long)killed * monster.Exp;
```

Run 없음·던전 없음은 404, 타인 Run은 403, 이미 완료된 Run은 409다. 정상적인 순차 재제출을 상태 검사로 막는 예제이며, 동시에 도착한 두 정산 요청까지 안전하다고 보장하는 코드는 아니다.

이 예제의 검증은 처치 수 상한과 소유권·상태 등으로 제한된다. 실제 전투를 서버에서 재현하거나 클리어 시간을 검사하는 기능은 없다. 코드상 클리어 보너스도 제출 내용과 무관하게 더하므로 “결과 제출=실제 클리어 증명”으로 해석하지 않는다.

### 저장 경계, 파일 복사, 테스트 (p.10~19)

수업 `DungeonService.CompleteAsync`는 마지막 저장을 `CharacterService.AddExpAsync` 안의 `SaveChangesAsync`에 의존한다. 같은 Scoped DbContext가 주입됐을 때 그 Context가 추적하는 User·Run·Character 변경이 함께 저장되는 구조다. 서비스별로 별도 DB가 저장되는 것으로 이해하지 않는다.

`GetOrCreateAsync`가 새 Character를 만들며 중간에 먼저 저장하는 경로가 있으므로 모든 경우가 무조건 한 번의 저장이라는 설명은 피한다. 한 번의 SaveChanges 원자성과 여러 요청 사이의 경쟁 조건도 서로 다르다. 공식 근거는 문서 끝 참고 자료에 있다.

`GameData` JSON은 프로젝트에서 다음과 같이 출력 복사 설정을 추가한다. 실제 배포에서는 ContentRoot와 게시 결과물의 파일 존재도 확인한다.

```xml
<Content Update="GameData\**\*.json" CopyToOutputDirectory="PreserveNewest" />
```

`DungeonApi`와 클라이언트 DTO가 서버 경로·필드에 대응한다. `DungeonTestHarness`는 입장, 몬스터별 +/-/MAX, 결과 제출, 결과 표시를 제공한다. 성공 시 로컬 Run을 비우고 새 입장이 필요하도록 한다.

### 다음 단계로 넘어가며 바뀌는 구조 (p.19~30)

보상은 던전 정산에서 지급하므로 서버 `GainExpRequest`, CharacterController의 자유 경험치 endpoint, 클라이언트의 GainExp DTO/API는 제거 대상으로 설명된다. 내부 `CharacterService.AddExpAsync`는 던전 정산에 계속 사용한다.

Town에 있던 HUD·채팅·스킬 UI를 `GameHudView.uxml`, `GameHudStyle.uss`, `GameHudPresenter`로 옮겨 프리팹으로 재사용한다. TownUIController는 씬 이동 버튼 중심으로 축소한다. 공용 HUD 루트는 투명하며 `picking-mode="Ignore"` 설정을 확인한다. 테스트 GUI는 오른쪽으로 옮겨 HUD와 겹치지 않게 한다.

보상 직후 HUD가 바뀌지 않는 문제는 서버 저장 여부와 UI 갱신 경로를 나눠 확인한다. 예제 `LoadCharacter`는 Bind 때 조회하므로 결과 응답이 존재한다고 이미 표시 중인 HUD가 자동 갱신되는 것은 아니다.

## 6차시 - 길드 생성, 승인, 성장, 특전

### 기본 모델과 가입·탈퇴 (p.1~12)

`Guild`는 이름, 가입 방식, 레벨, 경험치, 특전 포인트, 생성 시각, Members를 갖는다. `GuildJoinMode`는 `Auto=0`, `Approval=1`이다. 생성자는 길드장이 된다.

`GuildMember`는 Guild와 User를 연결하면서 Role(Master/Member), JoinedAt, ContributedExp를 보관한다. 한 유저의 길드 소속은 하나이므로 `UserId`에 고유 인덱스를 둔다. 관계에 속한 데이터가 있어서 단순히 User에 GuildId만 넣는 방식과 구분한 설계다.

- Guild.Name 고유 인덱스: 길드 이름 중복 방지.
- GuildMember.UserId 고유 인덱스: 한 유저 한 길드.
- Guild 삭제: 소속 관계 행을 Cascade 삭제하며 User 자체를 삭제하는 것이 아니다.
- 기본 정원은 20명이며 차시 후반 특전 계산으로 대체된다.

`GuildService`의 기본 메서드는 `CreateAsync`, `JoinAsync`, `LeaveAsync`, `GetMyGuildAsync`, `ListAsync`, `LoadResponseAsync`다. `LoadResponseAsync`는 Members와 User를 Include하여 닉네임을 구성한다. 멤버는 역할, 가입일 순으로 정렬한다.

길드장이 탈퇴하면 가장 먼저 가입한 남은 멤버가 길드장이 되고, 혼자 남아 있으면 길드를 삭제한다. 초기 자동가입 구현은 승인제 길드에 `ApprovalRequired`를 반환하지만 차시 중반 가입 신청 기록을 만드는 방식으로 교체한다.

목록 DTO에는 멤버 상세를 빼고 `Id`, `Name`, `JoinMode`, `Level`, `MemberCount`, `Capacity`만 보낸다. 예제는 DB에서 필요한 값들을 조회한 후 enum을 메모리에서 문자열로 바꾼다. 복잡한 C# 계산이 전부 SQL로 번역된다고 가정하지 않는다.

서비스를 Scoped 등록하고 마이그레이션 이름 `AddGuild`로 적용한다. `.http` 파일로 두 사용자 토큰을 각각 넣어 서버를 시험할 수 있으며 토큰은 따옴표를 제외한 문자열을 Bearer 헤더에 넣는다.

### 가입 신청 상태와 길드장 권한 (p.13~27)

`GuildJoinRequest`는 GuildId, UserId, Status, RequestedAt, DecideAt을 DB에 보관한다. 상태는 `Pending`, `Approved`, `Rejected`, `Canceled`다. `(GuildId, Status)`, `(UserId, Status)` 인덱스는 대기 목록 조회용이다. `AddGuildJoinRequest` 마이그레이션으로 반영한다.

후반 `JoinAsync`는 `GuildJoinResponse`를 반환한다. `Status="Joined"`이면 Guild가 있고, `Status="Pending"`이면 RequestId를 보낸다. 이 변경 후에도 예전 `GuildResponse`만 역직렬화하면 계약이 맞지 않는다.

`RequireMasterAsync`는 멤버십과 Master 역할을 확인하는 공통 헬퍼다. 승인은 신청이 내 길드 것인지, Pending인지, 신청자가 이미 다른 길드에 가입하지 않았는지, 정원이 남았는지 검사한 후 멤버 추가와 승인 상태를 저장한다. 거절·신청 취소도 상태와 처리 시각을 남긴다.

`KickAsync`와 `TransferMasterAsync`는 길드장 전용이며 대상이 같은 길드 멤버여야 한다. 자신을 강퇴하거나 자신에게 길드장을 양도하는 것은 막는다. UI에서 버튼을 감추는 것과 별개로 서버에서 권한을 검사한다.

원문의 도입 설명은 여러 길드에 신청한 경우를 언급하지만 실제 `JoinAsync`는 사용자에게 Pending 요청이 하나라도 있으면 `AlreadyRequested`로 막는다. 자동가입 시 기존 신청은 `Canceled`로 바꾸므로 “다른 요청을 모두 Rejected로 변경”한다는 설명과도 다르다. 구현을 학습할 때는 실제 조건문·상태 변경을 기준으로 읽는다.

### 기부와 길드 성장 (p.28~38)

`guild-config.json`과 `GuildConfig`가 골드 환율을 제공하고 `GameCatalog`는 JSON 배열뿐 아니라 단일 객체를 읽도록 확장된다.

- 기본 기부 환율: 골드10당 길드 경험치1.
- 기부 골드25: 골드는25 차감, 경험치는 정수 나눗셈으로2. 잔돈5는 반환하지 않는 예제다.
- 길드 레벨 필요 경험치: `GuildLeveling.RequiredExp(level) = 1000L * level`.
- 레벨업마다 PerkPoints 1 증가, 초과 경험치는 다음 레벨로 이월.
- 던전 경험치의 5%를 길드에 추가 기여한다. 개인 경험치에서 빼는 방식이 아니다.

`DonateAsync`는 양수, 소속, 보유 골드를 검사하고 User 골드, 길드 경험치·레벨·포인트, 멤버 누적 기여도를 함께 저장한다. 응답은 갱신 Guild, ExpGained, LevelsGained, RemainingGold, ContributedExp다.

던전에서는 `AddExpFromMemberAsync`가 길드·기여도 값만 바꾸고 저장은 보류한다. 이후 캐릭터 경험치 지급 함수의 SaveChanges에서 같은 Context의 변경을 저장하려는 구조다. 결과에 `GuildExpGained`를 추가해 실제 기여치를 클라이언트에 보낸다.

### 특전 정의와 소유 데이터 분리 (p.38~51)

`guild-perks.json`은 특전 정의, `GuildPerk` DB 행은 길드가 해당 PerkId를 몇 스택 보유하는지만 저장한다. `(GuildId, PerkId)` 고유 인덱스가 중복 소유 행을 막는다. Guild에 Perks 탐색 컬렉션을 추가하고 `AddGuildPerk` 마이그레이션을 적용한다.

| PerkId | 효과 | 스택당 값 | 최대 스택 | 수업에서 실제 서버 반영 |
| ---: | --- | ---: | ---: | --- |
| 1 | Capacity / 정원 확장 | 5명 | 10 | 가입 정원 계산 |
| 2 | DungeonExp / 던전 경험치 | 0.01 = 1% | 5 | 던전 경험치 배율 |
| 3 | PhysicalAtk / 물리 공격력 | 3 | 10 | 정의만 존재, 전투 미구현 |
| 4 | MagicAtk / 마법 공격력 | 3 | 10 | 정의만 존재, 전투 미구현 |

`PerkEffect` enum으로 문자열 효과를 검증하고 수치·비율은 decimal을 사용한다. 설정은 시작 시 로드되고 유효한 환율·정원·비율·MaxStacks를 확인한다.

`GuildRules`의 후반 형태는 상수를 직접 들고 있던 초기 형태를 대체한다.

```csharp
// 의미를 요약한 계산식
capacity = baseCapacity + capacityPerStack * stacks;
multiplier = 1m + dungeonExpPerStack * stacks;
guildExp = (long)Math.Floor(memberExp * share);
```

실제 예제는 여러 특전 항목의 해당 효과를 합산한다. 특전3스택이면 이 정의에서는 경험치 배율1.03이다. `GetPerkAsync`는 전체 카탈로그와 보유 스택, 미사용 포인트를 조합한다. `UnlockPerkAsync`는 Master, 유효 PerkId, 포인트, 최대 스택을 검사하고 1포인트 차감·스택 증가를 저장한다.

### 최종 보상 계산과 원문 대조 주의점 (p.45~55)

의도된 흐름은 기본 처치 경험치 계산, 길드 특전 배율 적용, 최종 개인 경험치 결정, 그 값에서 길드 기여치 계산, 개인·길드·Run 상태 저장이다.

다음은 원문에서 직접 대조한 항목이다. 프로젝트 파일을 자동 수정한 결과가 아니다.

| 위치 | 원문 불일치 또는 확인점 | 학습 시 해석 |
| --- | --- | --- |
| p.6 | 1:N 멤버 관계 코드 옆에 1:1 설명 주석이 있음 | 실제 `HasOne().WithMany()` 코드는 1:N |
| p.26 | 회원가입 테스트 JSON의 Nickname 닫는 따옴표 누락 | 유효한 JSON으로 고쳐서 요청 |
| p.38 | 21000골드=2100exp 예시 설명에서 1000과2000을 모두 소모한다고 적음 | Lv1 exp0 기준이면 1000만 소모해 Lv2 exp1100, 포인트1 |
| p.39 | 설정 키가 `baseCapcity` | 모델 `BaseCapacity`에 대응하는 `baseCapacity`와 철자가 다름. 기본값20 때문에 오류가 가려질 수 있음 |
| p.45 | 배율 주석에 3스택=1.15라는 예가 있음 | p.39 정의 0.01 기준이면 1.03 |
| p.46 | Join에서 `targetGuild.Members`만 Include하고 CapacityFor 호출 | 특전 정원이 필요하면 Perks가 로드됐는지 확인. 자동 로딩이 없으면 확장 정원 누락 가능 |
| p.53 | 응답·Run에는 `expGained`, 캐릭터 지급은 `(int)baseExp` | 표시한 획득량과 실제 개인 경험치가 달라질 수 있음. 의도대로면 최종 획득량을 지급하는지 확인 |
| p.55 | 경험치 특전 시험을 perk4로 작성 | p.39 정의 기준 경험치 특전은 perk2, perk4는 마법 공격력 |

정원·포인트·중복 정산의 사전 검사와 실제 저장 사이에는 동시 요청이 들어올 수 있다. 고유 인덱스나 한 번의 SaveChanges가 모든 경쟁 조건까지 해결하는 것은 아니다. 이는 수업 예제의 범위를 설명하는 참고이며 별도 기능 구현 요청은 아니다.

## 7차시 - 길드별 실시간 채팅과 UI 연결

### 실제 소속 그룹과 사용자 식별 (p.1~7)

`guild:demo`를 제거하고 DB의 GuildMember에서 실제 소속을 찾아 `guild:{guildId}`에 연결을 넣는다. `Context.Items["guildGroup"]`는 현재 연결의 길드 그룹 이름을 기억하는 메모다. 메서드 호출 때마다 같은 Hub 객체가 계속 유지된다는 가정 대신 연결 Context에 보관한다.

`RefreshGroups`는 이전 그룹에서 나가고, Items를 지우고, 현재 DB 소속을 조회해 다시 가입한다. 무소속 사용자가 길드 메시지를 보내면 Caller에게 안내를 보낸다.

| 식별자 | 범위 | 보내는 API |
| --- | --- | --- |
| ConnectionId | 소켓 연결 하나 | `Clients.Client(connectionId)` |
| UserIdentifier | 한 사용자에 연결된 여러 소켓 | `Clients.User(userId)` |

`MapInboundClaims=false`이므로 기본 SignalR 식별자가 찾는 `NameIdentifier` 대신 JWT의 `sub`를 제공하는 `SubUserIdProvider : IUserIdProvider`를 등록한다.

```csharp
public string? GetUserId(HubConnectionContext connection)
    => connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
```

`GuildService`는 `IHubContext<ChatHub>`를 주입받고 승인·강퇴를 저장한 뒤 대상 사용자에게 `GuildChanged` 이벤트와 `approved`/`kicked` 이유를 보낸다. 외부 서비스가 `new ChatHub()`로 직접 Hub를 만들어 호출하는 방식이 아니다.

### ChatClient와 API 연결 (p.7~14)

`GuildApi`는 길드 CRUD와 신청·관리·기부·특전을 기존 `ApiClient`로 호출한다. 클라이언트 DTO도 변경된 `GuildJoinResponse`, 기여도, 정원, 특전 포인트 등의 필드를 맞춘다.

`ChatClient`는 `GuildChanged`를 수신하면 메인 스레드 큐에 작업을 넣고 `HandleGuildChanged`에서 그룹 갱신과 UI용 `OnGuildChanged` 이벤트를 발생시킨다. 자기 행동인 길드 생성·즉시 가입·탈퇴도 ViewModel에서 `RefreshGroupAsync`를 호출한다.

```csharp
if (_connectTask is { IsCompleted: false }) return _connectTask;
```

위 검사는 완료된 실패 Task를 계속 반환해 재연결을 막던 초기 코드를 보완한다. ApiClient와 ChatClient는 자신의 OnDestroy에서 Instance를 null로 정리하는 보완도 나온다.

### UI 역할 분리 (p.14~47)

| 타입 | 담당 |
| --- | --- |
| `GuildOverlayUIController` | 열기·닫기, 탭, 헤더, 섹션 생성, ViewModel/푸시 이벤트 연결 |
| `GuildViewModel` | Guild·Pending 상태, 내 역할 판단, API 호출과 결과 반영, OnChanged 발행 |
| `OpResult` | 작업 성공 여부와 안내 메시지 |
| `GuildUIHelper` | 표시 전환, 공용 행·버튼·빈 안내 생성 |
| `AbstractGuildUISection` | 공용 바인딩·조회·작업 실행·Render 계약 |
| `GuildBrowseSection` | 길드 목록·가입·신청 취소 |
| `GuildCreateSection` | 길드 이름과 승인제 토글로 생성 |
| `GuildMemberSection` | 멤버·기여도 표시, 길드장의 양도·강퇴 |
| `GuildDonateSection` | 현재 골드 재조회, 숫자 입력, 기부와 재표시 |
| `GuildPerkSection` | 특전·스택·효과·해제 버튼 |
| `GuildManageSection` | 대기 신청·승인·거절 |

무소속은 찾아보기·생성 화면, 소속은 멤버·기부·특전·관리 화면이다. 관리 탭은 Master만 보이며, 양도로 권한을 잃으면 멤버 탭으로 돌리는 코드가 있다. 헤더의 경험치 바는 Exp/ExpToNextLevel, 정원과 포인트는 서버 응답으로 표시한다.

Town 버튼은 `EventChannelSO`에 `OpenGuildOverlay`를 발행한다. 오버레이가 같은 채널을 구독해 창을 연다. DevLib 기반 타입은 PDF에 전부 정의되어 있지 않으므로 해당 라이브러리 없이 표준 Unity/.NET 내장 타입처럼 사용할 수 없다.

```csharp
// 서버 결과를 상태로 반영하고, 화면이 다시 그려지도록 알리는 흐름
Guild = res.Data;
await ChatClient.Instance.RefreshGroupAsync();
RaiseChanged();
```

UI는 위 변경 이벤트를 받아 현재 화면을 Render한다. 특전 해제 후에는 포인트·정원 등이 바뀌므로 Refresh를 수행하고, 승인·거절 후 관리 목록도 다시 읽는다.

### 원문의 미완성 부분과 진단 지점

- p.3 `ChatHub.GetUserId()`는 파싱 실패에 `0`을 반환한다. nullable 반환형과 “유효하지 않으면 return” 검사 의도에 맞추려면 null 처리가 일관적인지 확인한다.
- p.10 `GuildApi.LeaveAsync` 경로가 `api/guild//leave`다. 서버 계약은 `/api/guild/leave`다.
- p.29 클래스는 `AbstractGuildUISection`인데 생성자 이름이 `GuildUISection`이다. C# 생성자 이름은 해당 클래스명과 같아야 한다. 렌더링한 원문에서도 확인했다.
- p.37 멤버 액션 컨테이너는 `row-action`, 스타일은 `row-actions`다. 스타일이 빠지는 경우 대조한다.
- p.34 `HandleGuildChangePush`는 주석만 있고 실제 Refresh 호출이 없다. `ChatClient`에서 그룹 갱신은 실행해도 열린 길드 UI는 그대로일 수 있다. 임의 지연만 추가하면 해결된다고 단정하지 말고 이벤트 수신·조회·상태 반영을 확인한다.
- 마지막 완성 예시에도 `leave-submit`을 `LeaveAsync`에 연결하는 코드가 명시적으로 나오지 않는다. ViewModel 메서드가 존재하는 것과 버튼이 연결된 것은 다르다.
- ViewModel의 Pending은 메모리 상태다. 재실행 시 서버의 현재 대기 신청을 복원하는 조회 API는 이 PDF에 구현되지 않는다.
- `RefreshAsync`는 `/api/guild/me` 실패를 모두 Guild=null로 처리한다. 무소속 404와 통신 장애·인증 실패가 같은 화면으로 보일 수 있다.
- 강퇴 후 그룹 제거가 클라이언트의 `RefreshGroups` 호출에 의존한다. 원문의 방식만으로 비협조적인 클라이언트까지 서버가 즉시 그룹에서 제거한다고 보장하지 않는다.
- 원문이 설명한 길드 “찾아보기”는 전체 목록 조회다. 이름 필터·페이지네이션 API까지 구현한 것으로 읽지 않는다.

## 8차시 - Google 로그인과 게임 서버 JWT 연결

### Google 설정과 계정 모델 (p.1~7)

수업은 Google Cloud 프로젝트, OAuth 동의 화면, 테스트 사용자, OAuth 클라이언트를 만든다. p.4 화면의 애플리케이션 유형은 “데스크톱 앱”이다. 콘솔 메뉴 이름·게시 절차는 바뀔 수 있으므로 실제 설정 작업 시 공식 문서와 현재 화면을 확인한다.

서버 패키지는 `Google.Apis.Auth`다. `User.PasswordHash`를 nullable로 바꾸고 `[Required]`를 제거한다. `GoogleSub`와 표시용 `Email`을 추가하고 GoogleSub에 고유 인덱스를 둔다. 일반 계정은 GoogleSub가 null, Google 계정은 PasswordHash가 null인 예제다. `AddGoogleLogin` 마이그레이션으로 DB에 반영한다.

구글 계정의 안정적인 식별은 검증된 ID Token의 `sub`를 사용한다. Email은 표시용이며 계정 연결 키로 대신 사용하지 않는다. 게임 JWT의 `sub`는 여전히 우리 서버 User.Id이며 Google의 `sub`와 구분한다.

### 두 종류의 토큰과 서버 검증 (p.7~11)

| 값 | 누가 발급하는가 | 사용 목적 |
| --- | --- | --- |
| Google 인가 코드 `code` | Google | 클라이언트가 Google 토큰 endpoint에서 토큰으로 교환 |
| Google ID Token `id_token` | Google | 게임 서버에 구글 사용자 신원을 증명 |
| Google Access Token | Google | 허용된 Google API 접근. 이 예제 게임 JWT와 다름 |
| 게임 JWT `LoginResponse.Token` | 우리 게임 서버 | 기존 `/api/auth/me`, 던전·길드 등 게임 API 인증 |

서버 `GoogleLoginRequest`는 IdToken을 받는다. `GoogleJsonWebSignature.ValidateAsync`에 `Audience = new[] { Google:ClientId }`를 전달한다. Google 서명·발급자·만료·수신자 검증을 거친 payload를 사용해야 하며 단순 JSON 디코딩만으로 로그인시키지 않는다.

`GoogleLoginAsync`의 순서는 토큰 검증, GoogleSub로 User와 Character 조회, 처음이면 User/Character 생성, 게임 `TokenService.CreateToken`, 기존 LoginResponse 반환이다. 기존 계정이면 다시 회원가입하지 않는다. 비밀번호 로그인 메서드는 PasswordHash가 null인 계정을 거절하도록 바뀐다.

Google JWT를 RS256으로 “암호화”한다는 원문 설명은 서명과 구분해 읽는다. Google이 개인키로 서명하고 서버는 공개키로 검증하며, payload를 비밀로 숨기는 암호화는 아니다. 게임 JWT의 HS256도 인증을 위한 서명/MAC 구조다.

### Unity 데스크톱 OAuth + PKCE 흐름 (p.11~18)

`GoogleAuthClient`는 시스템 브라우저와 localhost 리스너를 사용하는 데스크톱 앱 흐름이다. `Assets/Resources/GoogleOAuth.json`에서 clientId/clientSecret 설정을 읽고, `GoogleLoginComplete.html`은 브라우저에 완료 안내를 표시한다.

1. 매 로그인 시 랜덤 verifier를 만들고 SHA256 + Base64url로 challenge 계산.
2. 별도 랜덤 state를 만들고 비어 있는 로컬 포트를 찾아 `HttpListener` 준비.
3. 시스템 브라우저로 Google 인가 URL을 열고 client_id, redirect_uri, scope, challenge, state 전송.
4. 사용자가 로그인·동의하면 로컬 리다이렉트로 code/state 또는 오류 수신.
5. 오류·code 존재·state 일치를 검사.
6. Google token endpoint에 code, 원문 verifier, 동일 redirect_uri 등으로 교환 요청.
7. 응답의 id_token을 게임 서버 `/api/auth/google`에 제출.

```csharp
challenge = Base64Url(sha.ComputeHash(Encoding.UTF8.GetBytes(verifier)));
// 인가 요청에는 challenge, 토큰 교환에는 원문 verifier를 보낸다.
```

PKCE는 인가 코드만 탈취한 쪽이 토큰으로 교환하기 어렵게 만드는 장치다. state는 지금 시작한 요청과 돌아온 응답을 연결한다. verifier를 처음 인가 요청에서 원문으로 미리 보내는 구조가 아니다.

수업 대기 시간은 240초이며 `Task.WhenAny`로 리다이렉트와 타임아웃 중 먼저 끝나는 것을 선택하고 finally에서 리스너를 닫는다. `Base64Url`은 `+`를 `-`, `/`를 `_`로 바꾸고 끝의 `=`를 제거한다.

브라우저 안내 페이지는 코드 수신 직후 표시되므로 이것만으로 Google 토큰 교환과 게임 서버 로그인이 모두 성공했다고 판단하지 않는다. Unity의 최종 API 응답도 확인해야 한다.

### 게임 로그인 UI와 코드 대조 주의점 (p.19~21)

`AuthApi.GoogleLoginAsync`는 `{ idToken }`을 POST하고 게임 JWT를 저장한다. UI는 Busy 표시, GoogleAuthClient 결과 확인, 게임 로그인 호출, Session 저장, MainScene 이동을 수행한다. 이후 게임 API는 일반 계정과 같은 인증 흐름을 사용한다.

- p.11 Controller는 `_authService.GoolgleLoginAsync`를 호출하지만 서비스 선언은 `GoogleLoginAsync`다. 철자가 일치해야 한다.
- 서버 예제의 ID Token 검증에는 `Google:ClientId`가 사용되며, p.4에서 저장하라는 `Google:ClientSecret`은 제시된 서버 검증 코드에서 사용되지 않는다. Unity의 코드 교환 설정과 서버 검증 설정을 구분한다.
- 데스크톱 공개 클라이언트에 배포된 설정은 비밀 보관을 보장하지 못한다. 원문의 “clientSecret 유출은 아무 문제 없다”를 모든 OAuth 클라이언트에 적용하지 않는다. 웹 서버용 비밀은 구분해 보호하며, 실제 흐름은 PKCE·리다이렉트·토큰 검증에 맞춰 구성한다. [Google 데스크톱 OAuth 공식 문서](https://developers.google.com/identity/protocols/oauth2/native-app)
- 루프백 HttpListener 방식은 이 수업의 데스크톱 대상 코드다. 모바일·WebGL까지 그대로 지원한다고 가정하지 않는다.
- Google ClientId가 서버 검증용과 토큰 발급 대상에서 다르면 aud 검증이 실패할 수 있다. [Google 서버 ID Token 검증 기준](https://developers.google.com/identity/sign-in/web/backend-auth)
- 기존 로컬 계정과 이메일이 같다는 이유로 자동 병합하는 기능은 이 자료에 없다. 기존 캐릭터 누락 보완, 동시 최초 로그인 충돌 처리도 구현 여부를 별도로 확인한다.

## 전체 API와 실시간 계약 빠른 색인

아래는 수업 기준 계약이다. 실제 프로젝트에 모두 구현되어 있다는 뜻은 아니다. 인증 항목의 “필요”는 수업의 보호된 컨트롤러 기준이며 실제 파일을 대조한다.

| 차시 | HTTP 메서드·경로 | 주요 요청/응답 | 인증 |
| --- | --- | --- | --- |
| 1 | `POST /api/auth/register` | RegisterRequest / UserResponse, 201·400·409 | 불필요 |
| 3 | `POST /api/auth/login` | LoginRequest / LoginResponse, 200·401 | 불필요 |
| 3 | `GET /api/auth/me` | UserResponse, 200·401·404 | 필요 |
| 4 | `GET /api/character/me` | CharacterResponse | 필요 |
| 4→5 | `POST /api/character/me/gain-exp` | GainExpRequest / CharacterResponse | 필요, 5차시 제거 대상 |
| 5 | `POST /api/dungeon/{dungeonId}/enter` | DungeonEnterResponse | 필요 |
| 5 | `POST /api/dungeon/runs/{runId}/complete` | DungeonCompleteRequest / DungeonResultResponse | 필요 |
| 6 | `GET /api/guild` | List<GuildListItem> | 필요 |
| 6 | `POST /api/guild` | CreateGuildRequest / GuildResponse | 필요 |
| 6 | `GET /api/guild/me` | GuildResponse, 무소속404 | 필요 |
| 6 | `POST /api/guild/{guildId}/join` | 최종 GuildJoinResponse | 필요 |
| 6 | `POST /api/guild/leave` | message | 필요 |
| 6 | `GET /api/guild/requests` | List<GuildJoinRequestItem> | 길드장 |
| 6 | `POST /api/guild/requests/{requestId}/approve` | GuildResponse | 길드장 |
| 6 | `POST /api/guild/requests/{requestId}/reject` | message | 길드장 |
| 6 | `POST /api/guild/requests/mine/cancel` | message | 신청자 본인 |
| 6 | `POST /api/guild/members/{targetUserId}/kick` | GuildResponse | 길드장 |
| 6 | `POST /api/guild/members/{targetUserId}/transfer` | GuildResponse | 길드장 |
| 6 | `POST /api/guild/donate` | GuildDonateRequest / GuildDonateResponse | 길드 소속 |
| 6 | `GET /api/guild/perks` | GuildPerkResponse | 길드 소속 |
| 6 | `POST /api/guild/perks/{perkId}/unlock` | GuildPerkResponse | 길드장 |
| 8 | `POST /api/auth/google` | GoogleLoginRequest / LoginResponse | Google ID Token 제출 |

| 차시 | SignalR 계약 | 방향과 역할 |
| --- | --- | --- |
| 4 | `/hubs/chat` | 연결 경로. REST API 경로와 구분 |
| 4 | `SendMessage(channelCode, text)` | 클라이언트→서버 메서드 |
| 4 | `ReceiveMessage(ChatMessage)` | 서버→클라이언트 이벤트 |
| 7 | `RefreshGroups()` | 클라이언트→서버, DB 기준 소속 재계산 |
| 7 | `GuildChanged(reason)` | 서버→해당 User의 연결들, 소속 변경 안내 |
| 4→7 | `general`, `guild:demo` → `guild:{guildId}` | 일반 그룹 유지, 데모 길드는 실제 소속으로 교체 |

## 마이그레이션과 데이터 변경 순서

| 차시 | 원문의 이름 | 모델 변경 |
| --- | --- | --- |
| 1 | `InitialCreateUser` | Users, 아이디 고유 인덱스 |
| 4 | `AddCharacterEntity` | Characters와 User 1:1 |
| 5 | `CreateDungeonRun` | DungeonRuns와 User 1:N, 조회 인덱스 |
| 6 | `AddGuild` | Guilds, GuildMembers, 이름·소속 유니크 |
| 6 | `AddGuildJoinRequest` | 신청 상태·시간·관계·조회 인덱스 |
| 6 | `AddGuildPerk` | GuildPerks, GuildId+PerkId 유니크 |
| 8 | `AddGoogleLogin` | PasswordHash nullable, GoogleSub·Email, 고유 인덱스 |

이름은 설명용이므로 실제 저장소에 있는 이름을 우선한다. 새 DTO·Controller·Hub를 추가하는 것 자체는 DB 마이그레이션이 아니고, JSON 마스터 데이터 변경도 DB 스키마 변경과 다르다. 이미 존재하는 이름으로 `migrations add`를 재실행하면 새 변경을 만들 수 없다.

## 막혔을 때 확인할 순서

| 증상 | 먼저 볼 것 | 관련 차시 |
| --- | --- | --- |
| `Access denied for user` | 실제 MySQL 사용자명·비밀번호·host 일치. 예시 자리표시자 여부 | 1 |
| HeidiSQL에 DB/테이블 없음 | migrations add가 아닌 database update의 성공 여부, 같은 MySQL 인스턴스인지, 새로고침 | 1 |
| 마이그레이션 이름 중복 | 기존 Migrations 파일 확인, 새 스키마 변경인지 판단 | 1 |
| Swagger 또는 API 404 | 실행 포트·환경, MapOpenApi·MapControllers, Route·Http 속성 | 1~3 |
| DI resolve 오류 | 생성자 의존 타입과 Program 서비스 등록, DbContext 수명 | 전 차시 |
| HTTP 400 | 요청 DTO 이름·타입, Content-Type, 필수값·길이, 검증 errors 본문 | 1~2 |
| HTTP 401 | 토큰 존재·Bearer 형식·만료·Key·Issuer·Audience·sub 매핑 | 3 |
| HTTP 403 | 인증 성공과 작업 권한은 별개. 타인 Run·비길드장 작업 | 5~6 |
| HTTP 409 | 중복 ID·가입 상태·이미 완료된 Run·특전 조건 등 상태 충돌 | 1·5·6 |
| Character 값이 기본값만 나옴 | Character 행 존재, Include, DTO 변환, 과거 계정 보완 | 4 |
| 채팅은 오지만 UI 오류 | 메인 스레드 큐, 수신 이벤트 구독·해제, DTO | 4 |
| Enter 두 번 필요 | TrickleDown 단계의 키 처리 | 4 |
| 두 테스트 플레이어가 같은 계정 | PlayerPrefs 키 분리·기존 저장 토큰 | 4 |
| 연결 실패 후 재시도 안 됨 | `_connectTask.IsCompleted`, 실제 연결 상태 | 7 |
| 던전 보상 중복·수치 불일치 | Run 상태·사용자, 처치 상한, 저장 위치, 동시 요청 여부 | 5~6 |
| 길드 정원 특전 미반영 | Perks Include, `baseCapacity` 철자, 실제 CapacityFor 호출 | 6 |
| 경험치 보상 표시는 증가, 실제 레벨업은 다름 | 최종 expGained와 AddExpAsync 인자, HUD 재조회 | 5~6 |
| 길드 탈퇴 요청404 | `api/guild//leave` 오타 | 7 |
| 길드 UI 컴파일 오류 | AbstractGuildUISection 생성자 이름, 네임스페이스·DevLib 참조 | 7 |
| 승인·강퇴 후 화면 그대로 | UserIdProvider, GuildChanged 수신, RefreshGroups, ViewModel Refresh 구현 | 7 |
| Google 토큰 검증401 | ID Token인지, 서버 ClientId와 aud, 만료·서명·발급자 검증 | 8 |
| Google 브라우저 완료 후 게임 로그인 실패 | code 수신과 최종 게임 JWT 발급은 별개. state·토큰 교환·게임 API 응답 분리 | 8 |

문제를 설명할 때는 현재 차시, 실행 명령 또는 호출 경로, 전체 오류, 관련 코드 일부, 기대 결과를 함께 확인하면 된다. 비밀번호·JWT·OAuth code 원문은 기록에 붙이지 않는다.

## 추가 검증 근거와 해설의 범위

원문 PDF와 실제 코드의 불일치는 해당 페이지를 대조해 기록했다. 현재 프로젝트를 그 예제대로 실행하거나 8차시 기능을 통합 검증한 결과는 아니다. 다음 공식 자료는 원문을 보완할 때 확인한 근거다.

- [EF Core 트랜잭션](https://learn.microsoft.com/en-us/ef/core/saving/transactions): 트랜잭션 지원 DB에서 한 번의 SaveChanges 변경은 함께 적용된다. 여러 번의 저장을 한 작업으로 묶는 것과 동시 요청 충돌 해결은 별도 고려다.
- [Google 데스크톱 OAuth](https://developers.google.com/identity/protocols/oauth2/native-app): 시스템 브라우저·로컬 리다이렉트와 PKCE 흐름, 설치 앱이 비밀을 보장할 수 없는 공개 클라이언트라는 설명을 확인했다.
- [Google 서버 ID Token 검증](https://developers.google.com/identity/sign-in/web/backend-auth): 서명, aud, iss, exp를 검증하고 검증된 신원으로 서버 세션·계정을 처리하는 기준을 확인했다.
- [MySqlConnector 2.6.1](https://github.com/mysql-net/MySqlConnector/releases/tag/2.6.1): 앞서 사용자 로그에 나온 `GHSA-473q-m89c-ghf8`의 수정 내역. 현재 설치 완료 여부와는 구분한다.

앞으로 질문에 답할 때 이 문서로 해당 수업 위치를 찾고, 원본 해당 페이지와 현재 서버 코드를 확인한다. 수업의 단순화된 예제와 프로젝트에 실제 적용할 구현을 구분하고, 아직 구현하지 않은 기능을 완료된 것으로 설명하지 않는다.
