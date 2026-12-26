# 비동기 씬 로드와 아이리스 전환

화면 중앙의 원이 닫혀 화면을 완전히 가린 뒤 새 씬을 비동기로 로드합니다. 새 씬이 활성화되면 원이 열립니다.

## 사용법

이동할 씬을 Build Profiles의 Scene List에 등록한 뒤 매니저를 호출합니다.

```csharp
using CoreSystem.SceneManagement;

SceneLoadManager.Instance.LoadScene("Lobby");
```

기존 `ClickToLoadScene`도 이 매니저를 사용합니다. 인스펙터의 `Scene Name`은 기존처럼 지정하면 됩니다.

`Assets/Resources/SceneLoadManager.prefab`이 플레이 시작 시 자동 생성됩니다. 매니저와 생성된 전환 UI는 씬을 넘어 유지되므로 각 씬에 따로 배치할 필요가 없습니다. 전환이 끝날 때까지 `IsLoading`이 `true`이며, 그동안 추가 로드 요청은 무시합니다.

## 프리팹과 채널

| 경로 | 역할 |
| --- | --- |
| `Assets/Resources/SceneLoadManager.prefab` | 자동 생성되는 매니저. 전환 채널과 UI 프리팹이 연결되어 있음 |
| `Assets/03.GameModules/SceneManagement/IrisTransitionUI.prefab` | 화면 전체를 덮는 Overlay Canvas와 아이리스 UI |
| `Assets/03.GameModules/SceneManagement/SceneTransitionChannel.asset` | 매니저와 UI가 공유하는 `GameEventChannelSO` |

UI 프리팹의 `IrisTransitionUI` 컴포넌트에서 `Close Duration`과 `Open Duration`을 조절합니다. 기본값은 각각 0.4초입니다. 자식 `IrisMask`의 `IrisTransitionGraphic`에서 색상, 원의 분할 수, 가장자리 부드러움을 조절할 수 있습니다. 화면을 완전히 가리려면 색상의 알파를 1로 유지하세요.

아이리스는 화면 비율에 맞춰 원형으로 그려집니다. 전환 애니메이션은 `Time.unscaledDeltaTime`을 사용하므로 `Time.timeScale = 0`에서도 진행됩니다. 씬 전환 시 `Time.timeScale` 자체를 변경하지는 않습니다.

전환 중에는 화면 전체 UI가 포인터 입력을 가리고, 열림이 끝나면 마스크 오브젝트가 비활성화되어 입력을 다시 받습니다. 게임플레이 스크립트가 입력을 직접 읽는 경우에는 필요에 따라 `SceneLoadManager.Instance.IsLoading`을 확인하세요.

## 이벤트 흐름

매니저는 UI 컴포넌트의 전환 메서드를 직접 호출하지 않습니다. 기존 이벤트 채널을 통해 요청과 완료를 주고받습니다.

1. 매니저가 `SceneTransitionRequestEvent(true)`를 발행합니다.
2. UI가 원을 닫고 `SceneTransitionCompletedEvent(true)`를 발행합니다.
3. 매니저가 `LoadSceneAsync`를 시작하고, 준비가 끝나면 씬 활성화를 허용합니다.
4. 새 씬 활성화 후 매니저가 `SceneTransitionRequestEvent(false)`를 발행합니다.
5. UI가 원을 열고 `SceneTransitionCompletedEvent(false)`를 발행하면 전환이 끝납니다.

매니저의 전환 요청 코드는 다음과 같습니다.

```csharp
_waitingForClose = isClosing;
_transitionCompleted = false;
transitionChannel.RaiseEvent(new SceneTransitionRequestEvent(isClosing));
while (!_transitionCompleted) yield return null;
```

UI는 같은 채널에서 요청을 구독하고, 애니메이션이 끝난 뒤 완료 이벤트를 발행합니다.

```csharp
transitionChannel.AddListener<SceneTransitionRequestEvent>(HandleTransitionRequest);

// 아이리스 애니메이션 완료 후
transitionChannel.RaiseEvent(new SceneTransitionCompletedEvent(isClosing));
```

다른 전환 UI로 교체할 때도 같은 요청 이벤트를 구독하고 대응하는 완료 이벤트를 보내면 됩니다. 매니저와 UI에는 반드시 동일한 채널 에셋을 연결하세요. 완료 이벤트가 오기 전까지 매니저는 다음 단계로 넘어가지 않습니다.

## 확인할 사항

- `SceneLoadManager.prefab`의 Resources 경로와 파일명을 유지하세요. 자동 생성 코드가 이 이름으로 프리팹을 찾습니다.
- 씬 이름이 잘못되었거나 빌드 씬 목록에 없으면 로드를 시작하지 않고 오류를 출력합니다.
- `SceneManager.LoadScene`을 직접 호출하면 아이리스 전환을 거치지 않습니다. 전환이 필요한 호출은 매니저를 사용하세요.
- 닫힘 또는 열림에서 멈춘다면 매니저와 UI의 채널 연결, UI 활성 상태, 완료 이벤트 발행 여부를 확인하세요.
- UI 프리팹은 높은 Canvas 정렬 순서로 화면을 덮습니다. 다른 최상단 UI와 겹친다면 Canvas의 Sorting Order를 함께 확인하세요.
