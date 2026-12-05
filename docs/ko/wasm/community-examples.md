---
title: 커뮤니티 예제
description: CVR 제작자가 공유한 WASM 프로젝트에서 무엇을 배울 수 있는지, 현재 CCK로 빌드하려면 무엇을 수정해야 하는지 설명합니다.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

CVR 테스트 커뮤니티에서 제작자들이 공유한 WASM 프로젝트입니다. 각 예제가 보여 주는 기능과 현재 CCK인 4.0.3-Preview.2-WASM에 맞춰 바꿔야 할 호출을 정리했습니다. 오래된 스크립트는 대부분 같은 부분에서 문제가 생깁니다. 속성으로 쓰던 멤버가 메서드로 바뀌었고(`Player.Username`은 이제 `GetUsername()`입니다), `BufferReaderWriter`는 `BufferWriter`와 `BufferReader`로 나뉘었습니다. 로컬 플레이어의 이동 기능은 `LocalPlayer.CharacterController`로 옮겨졌습니다.

## 확인할 API 변경 사항

| 이전 API | 현재 API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` 또는 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | `LocalPlayer.CharacterController`의 같은 메서드(`SetPosition`에는 `updateGround` 플래그를 전달합니다) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()`, `Respawn()`은 계속 `LocalPlayer`에서 쓸 수 있습니다.

## GB Emulator

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 소스 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 폴더 | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 사용법 | 위 폴더에 `.gb` 파일을 넣으세요. 게임에서 `Insert` 키를 누르면 감지된 ROM 중 다음 ROM으로 전환합니다. |

WASM 스크립트로 동작하는 완전한 Game Boy 에뮬레이터입니다. CPU 에뮬레이션, PPU 렌더링, MBC3 매퍼, 조이패드 매핑을 구현해 런타임으로 어디까지 구현할 수 있는지 보여 줍니다.

`FileStorage.GetFiles()`로 ROM을 찾고 파일의 원시 데이터를 읽습니다. 이 기능은 월드 전용이며 `FileStorageReadRawFiles` 권한이 필요합니다. 매 프레임 `Update`에서 호출당 에포크 연산 한도(현재 게임 빌드의 월드 VM에서는 50 ms) 안에서 CPU를 에뮬레이션하고 `Texture2D`에 LCD 화면을 그립니다.

시간 측정에는 `System.Diagnostics.Stopwatch`를 사용합니다. 검증기는 `Process` 때문에 `System.Diagnostics`를 금지된 네임스페이스로 표시합니다. `Stopwatch`는 시간만 재므로 Stopwatch만 쓴다면 이 경고는 오탐으로 봐도 됩니다.

빌드하기 전에 위의 API 변경 사항과 대조하세요. 월드가 `FileStorageApiAllowed`와 `FileStorageReadRawFiles` 권한을 요청하고 허용받아야 합니다. 저장소에 남아 있는 `Assets/test_UdonProgramSources/` 폴더 이름은 이 스크립트가 예전 Udon(VRChat) 이식판을 바탕으로 만들어졌기 때문입니다.

## Optime GBA

소스는 https://github.com/Exterrata/CVROptimeGBA 에서 확인할 수 있습니다.

Optime GBA 에뮬레이터를 이식한 프로젝트입니다. 자체 `Proxies/` 폴더에 직접 작성한 `WasmBehaviour`, `ExternallyVisibleAttribute`, 타입 호환 코드(`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`)가 들어 있습니다. 모두 CCK가 자체 스텁을 제공하기 전에 작성됐습니다.

함께 제공되는 `Proxies/WasmBehaviour.cs`는 런타임 리플렉션으로 `TriggerScriptEvent`를 전달합니다. 그러려면 `CCKWasmProjectDescriptor.enableReflection = true`로 설정해야 하므로 컴파일된 `.wasm` 파일이 훨씬 커집니다.

현재 CCK에 맞춰 이식할 때는 `Proxies/`를 지우고 CCK의 소스 생성기와 스텁에 이벤트 전달을 맡기세요. 그러면 모듈 크기가 줄고 리플렉션을 꺼 둘 수 있습니다. `BufferReadWriter` 호환 코드는 `BufferWriter`와 `BufferReader`로 교체하고, 에뮬레이터 코드에서 속성으로 쓰던 멤버(예: `player.Username`)는 `Get*()` 메서드 호출로 바꾸세요.

예전 버전을 공유한 프로젝트이므로 현재 CCK에서 빌드하려면 위와 같이 수정해야 합니다.

## Example Gimmicks World

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 소스 패키지 | `WasmExamplesWorld.unitypackage` (ProBuilder, TextMeshPro, 최신 WASM CCK 필요) |

플레이어의 `join`, `leave`, `respawn` 이벤트를 로그에 남기고 네트워크로 텍스트 채팅을 주고받는 월드입니다. 프롭을 들어 올려 돌리고 크기를 줄인 뒤 `Prop.Destroy()`를 호출하는 프롭 제거 구역도 있습니다. 로컬 플레이어를 거울처럼 렌더링하는 복제본, 월드 안에 축소해 넣은 미니 월드와 크기 차이를 보정하는 카메라, 간단한 로그 기록 예제도 들어 있습니다.

패키지에 들어 있는 스크립트 7개 중 4개는 현재 CCK에서 쓰려면 조금 수정해야 합니다.

### 패키지에 포함된 스크립트

| 스크립트 | 상태 | 참고 사항 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 정상 | 표시용으로만 쓰는 빈 비헤이비어라 바뀐 API에 영향을 받지 않습니다. |
| `NetworkManager.cs` | 수정 필요 | `sender.Username`을 권한이 필요 없는 `sender.GetUsername()`으로 바꾸세요. `AccessUserIdentity`가 필요한 것은 `GetUserId()`뿐입니다. |
| `PlayerClone.cs` | 수정 필요 | `LocalPlayer.GetPosition()`과 `GetRotation()`은 `LocalPlayer.CharacterController`로 옮겨졌습니다. `GetPlaySpaceScale()`은 그대로입니다. |
| `PropDestroyer.cs` | 수정 필요 | `prop.RootTransform`을 `prop.GetRootTransform()`으로 바꾸세요. |
| `SimpleLogger.cs` | 대부분 정상 | `System.IO.Path.GetFileNameWithoutExtension(filePath)`은 문자열만 처리하지만 검증기는 `System.IO.Path`를 금지된 것으로 표시합니다. `LastIndexOf`를 쓰는 짧은 헬퍼로 바꾸면 경고가 사라집니다. |
| `SmallWorld.cs` | 정상 | 이미 `GetPlaySpaceScale()`을 사용합니다. |
| `TextWall.cs` | 수정 필요 | `player.Username`이 나오는 네 곳(`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`)을 모두 `player.GetUsername()`으로 바꾸세요. |

### 현재 CCK에서 필요한 수정

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

`PlayerClone.cs` 예시는 호출 방식만 보여 주므로 실제 패키지의 변수 이름과는 다를 수 있습니다. 스크립트에서 `BufferReaderWriter`로 네트워크 메시지를 구성한다면 페이지 위쪽 표의 버퍼 관련 변경 사항도 적용하세요.

### 샌드박스 검증기로 확인하기

수정 전 `TextWall.cs`를 [스크립트 검증기](validator.mdx)에 붙여 넣으면 다음과 같이 표시됩니다. `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. 수정한 버전에서는 이벤트 알림만 표시됩니다.

## 간단한 허용 목록

사용자 ID 목록으로 GameObject에 대한 접근이나 콜백 실행을 제한하는 간단한 예제입니다. 보상 장비, 관리자 오버레이, 개발자만 볼 수 있는 디버그 패널 등에 활용할 수 있습니다.

### 처음 공유된 코드(이전 CCK)

처음 공유된 코드에서는 기존 속성 `Player.UserId`를 사용하므로 현재 CCK에서 컴파일되지 않습니다.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

이제 이 속성은 `GetUserId()` 메서드로 바뀌었으며, 여전히 월드 권한 `AccessUserIdentity`가 필요합니다. 이 권한이 없으면 게임이 실제 사용자 ID 대신 모두 0인 GUID(`00000000-0000-0000-0000-000000000000`)를 반환하므로 월드에서 먼저 권한을 요청해야 합니다.

### 수정한 코드(현재 CCK)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

기존 속성 `UserId`는 메서드 `GetUserId()`로 바꿨습니다. `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`로 권한을 한 번 요청하고 사용자가 허용하면 `GetUserId()`가 0으로만 이루어진 GUID 대신 실제 사용자 ID를 반환합니다. 사용자가 권한 요청을 승인하면 `OnWorldPermissionsChanged()`에서 허용 목록을 다시 확인합니다. 거부하면 별도 메시지 없이 허용 목록에 없는 것으로 처리합니다. null이나 빈 값을 받거나 GUID가 모두 0이면 로그를 반복해서 남기지 않고 검사를 끝냅니다.

### 다른 스크립트에서 사용하기

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted`는 처음 확인한 결과를 캐시합니다. 다른 스크립트에서는 매 프레임 바인딩을 호출할 필요 없이 이 값을 읽을 수 있습니다.

## 권한 확인

허용 목록 예제에서만 권한 요청이 필요합니다. Example Gimmicks World의 `NetworkManager`와 `TextWall`은 권한 없이도 동작하는 `GetUsername()`을 호출합니다. 허용 목록 예제의 `GetUserId()`에는 `AccessUserIdentity`가 필요합니다. 권한이 없으면 모두 0인 GUID가 반환되므로 월드에서 이 권한 플래그를 요청해야 합니다. 요청하고 승인받는 절차는 [월드 권한](world-permissions.md)에서 확인하세요.

## 관련 문서

위 스크립트를 [스크립트 검증기](validator.mdx)에 붙여 넣으면 현재 CCK에서 어떤 오류가 발생하는지 확인할 수 있습니다. [API 규칙](api-conventions.md)은 속성이 `Get*()` 메서드로 바뀐 이유를 설명합니다. [CCK 변경 기록](changelog/index.md)에는 각 API가 바뀐 시점이 나와 있습니다. 위 예제에서 사용한 플레이어, 프롭, 네트워크 이벤트는 [이벤트](events.md)에서 다룹니다.
