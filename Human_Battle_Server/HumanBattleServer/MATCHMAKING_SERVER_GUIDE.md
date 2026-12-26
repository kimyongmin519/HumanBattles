# 랜덤 덱 매칭 API

모든 요청에 로그인 응답의 JWT를 `Authorization: Bearer <token>` 헤더로 전달한다.

| 메서드 | 경로 | 동작 |
| --- | --- | --- |
| GET | `/api/units/deck` | 기존 공통 덱 조회 |
| PUT | `/api/units/deck` | 기존 공통 덱 교체. `{"unitDefinitionIds":[2,1]}` |
| POST | `/api/matchmaking` | 자신을 제외한 덱 보유 유저 중 한 명을 무작위로 선택 |

덱은 기존 `UserDeckSlots`를 사용한다. 별도의 매칭 전용 덱은 없다. 덱 저장 시에는 보유한 유닛의 **종류 ID**(`unitDefinitionId`)를 전달한다. 기존 규칙대로 최대 3개, 중복 금지이며 순서를 유지한다. 빈 배열로 덱을 해제하면 매칭 후보에서 제외된다.

매칭 응답 예시:

```json
{
  "opponentUserId": 23,
  "opponentNickname": "상대유저",
  "opponentDeck": {
    "units": [
      { "userUnitId": 15, "unitDefinitionId": 2, "name": "카우보이", "level": 1 },
      { "userUnitId": 12, "unitDefinitionId": 1, "name": "복서", "level": 2 }
    ]
  },
  "matchedAt": "2026-12-26T14:00:00Z"
}
```

레벨은 매칭 시점의 DB 값을 사용한다. 상대 접속 여부와 점수는 검사하지 않는다. 상대의 로그인 ID, 비밀번호 해시, 카드 수량 등은 반환하지 않는다.

자신의 덱이 없어도 매칭 요청은 가능하다. 상대 후보가 없으면 404와 `{"code":"NoOpponent","message":"매칭 가능한 상대가 없습니다."}`를 반환한다. 삭제된 계정의 토큰이라면 404와 `UserNotFound`를 반환한다. 요청을 반복하면 같은 상대가 다시 선택될 수 있다. 후보 수 조회부터 상대 덱 읽기까지 동일한 DB 스냅샷을 사용하므로 동시에 변경된 덱의 일부만 섞어 반환하지 않는다.

이 API는 상대와 덱을 즉시 반환한다. 대기열, 상대 독점 배정, 전투 시뮬레이션, 전투 기록 저장, 결과 제출, 보상 지급은 포함하지 않는다. 응답을 받은 클라이언트에서 해당 상대 덱으로 전투를 시작한다.

## DB 적용 및 확인

매칭 자체에는 추가 DB 마이그레이션이 필요 없다. 기존 공통 덱 기능의 `AddUserDeck` 마이그레이션이 아직 적용되지 않았다면 서버 프로젝트 폴더에서 적용한다.

```powershell
dotnet ef database update
```

`Matchmaking.http`에 포트와 토큰을 넣으면 API를 호출할 수 있다. 두 계정을 만들고 한 계정의 덱을 저장한 뒤 다른 계정으로 매칭을 요청한다.

통합 테스트는 기존 길드 테스트의 임시 MySQL DB 및 HTTP 서버를 공유하며, 임시 DB에 마이그레이션을 적용해 검증하고 종료 시 삭제한다. 운영 DB에는 적용하지 않는다.

```powershell
dotnet test ../HumanBattleServer.Tests/HumanBattleServer.Tests.csproj -c Release
```
