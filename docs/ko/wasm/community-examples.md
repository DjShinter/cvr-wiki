---
title: 커뮤니티 예제
description: CVR 제작자가 공유한 WASM 프로젝트의 주요 기능과 현재 CCK에서 빌드하기 위해 필요한 수정 사항입니다.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

CVR 테스트 커뮤니티에서 제작자들이 공유한 WASM 프로젝트를 살펴봅니다. 각 예제로 어떤 기능을 구현할 수 있는지, 현재 CCK인 4.0.3-Preview.2-WASM에 맞추려면 어떤 호출을 바꿔야 하는지 정리했습니다. 오래된 스크립트에서 손볼 부분은 대체로 비슷합니다. 속성에서 읽던 값은 메서드로 가져오도록 바뀌어, 예를 들어 `Player.Username`으로 읽던 사용자 이름은 이제 `GetUsername()`으로 가져옵니다. 또한 `BufferReaderWriter`는 `BufferWriter`와 `BufferReader`로 나뉘었고, 로컬 플레이어의 이동을 다루는 API는 `LocalPlayer.CharacterController`로 옮겨졌습니다.

## 기존 스크립트에 적용할 API 변경 사항 [#api-moves-to-check]

| 이전 API | 현재 API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` 또는 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | `LocalPlayer.CharacterController`의 같은 메서드(`SetPosition` 호출에는 `updateGround` 플래그를 넘깁니다) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()`, `Respawn()`은 이전과 같이 `LocalPlayer`에서 사용할 수 있습니다.

## GB Emulator [#gb-emulator]

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 소스 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 폴더 | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 사용 방법 | 위 폴더에 `.gb` 파일을 넣습니다. 게임에서 `Insert` 키를 누를 때마다 감지한 ROM 목록에서 다음 ROM으로 전환됩니다. |

CPU 에뮬레이션과 PPU 렌더링부터 MBC3 매퍼와 조이패드 매핑까지 갖춘 Game Boy 에뮬레이터를 WASM 스크립트 안에서 실행하는 프로젝트입니다. WASM 런타임으로 어느 정도까지 구현할 수 있는지 보여 줍니다.

`FileStorage.GetFiles()`로 ROM을 찾아 원시 파일 내용을 읽습니다. 원시 파일 읽기는 월드에서만 가능하며 `FileStorageReadRawFiles` 권한이 필요합니다. 프레임마다 `Update`에서 호출당 에포크 연산 한도(현재 게임 빌드의 월드 VM은 50 ms) 안에서 CPU를 에뮬레이션하고, LCD 화면을 `Texture2D`에 그립니다.

실행 시간을 재는 데는 `System.Diagnostics.Stopwatch`를 사용합니다. 검증기는 `Process` 때문에 `System.Diagnostics`를 금지된 네임스페이스로 표시하지만, `Stopwatch`는 시간만 재므로 이 네임스페이스에서 Stopwatch만 쓴다면 해당 경고는 오탐으로 봐도 됩니다.

빌드하기 전에 위 표의 API 변경 사항을 코드와 대조합니다. 월드에서 `FileStorageApiAllowed`와 `FileStorageReadRawFiles` 권한을 요청해 승인을 받아야 합니다. 저장소의 `Assets/test_UdonProgramSources/`라는 폴더 이름은 예전 Udon(VRChat) 이식판의 스크립트를 가져와 수정한 흔적입니다.

## Optime GBA [#optime-gba]

프로젝트 소스는 https://github.com/Exterrata/CVROptimeGBA 에 있습니다.

Optime GBA 에뮬레이터 이식판으로, CCK에 자체 스텁이 없던 시기에 작성한 `Proxies/` 폴더를 함께 배포합니다. 이 폴더에는 직접 작성한 `WasmBehaviour`와 `ExternallyVisibleAttribute`, 그리고 기존 타입과의 호환을 위한 코드(`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`)가 들어 있습니다.

패키지에 포함된 `Proxies/WasmBehaviour.cs`는 런타임 리플렉션으로 `TriggerScriptEvent` 호출을 전달합니다. 이를 위해 `CCKWasmProjectDescriptor.enableReflection = true`로 설정해야 하며, 이 설정을 켜면 컴파일된 `.wasm` 파일이 훨씬 커집니다.

현재 CCK에 맞추려면 `Proxies/`를 삭제하고 CCK의 소스 생성기와 스텁에서 이벤트 전달을 처리하도록 바꿉니다. 이렇게 하면 리플렉션을 끈 상태로 둘 수 있고 모듈 크기도 줄어듭니다. `BufferReadWriter` 호환 코드는 `BufferWriter`와 `BufferReader`로 교체하고, 에뮬레이터에서 속성으로 값을 읽는 부분(예: `player.Username`)은 `Get*()` 메서드 호출로 바꿉니다.

공유된 코드는 이전 시점의 버전이므로, 현재 CCK에서 문제없이 빌드하려면 위와 같이 수정해야 합니다.

## Example Gimmicks World [#example-gimmicks-world]

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 소스 패키지 | `WasmExamplesWorld.unitypackage` (ProBuilder, TextMeshPro, 최신 WASM CCK 필요) |

이 월드는 플레이어의 `join`, `leave`, `respawn` 이벤트를 로그에 남기며 네트워크로 텍스트 채팅을 주고받을 수 있습니다. 프롭 제거 구역에서는 프롭을 들어 올려 회전시키고 크기를 줄인 뒤 `Prop.Destroy()`를 호출합니다. 로컬 플레이어의 모습을 거울처럼 렌더링하는 복제본, 크기 차이를 보정하는 카메라를 갖춘 월드 속 미니 월드, 간단한 로그 기록 기법도 볼 수 있습니다.

패키지에 포함된 스크립트 일곱 개 가운데 네 개는 현재 CCK에 맞게 조금 손봐야 합니다.

### 패키지에 포함된 스크립트 [#scripts-in-the-package]

| 스크립트 | 상태 | 참고 사항 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 정상 | 표식 역할만 하는 빈 비헤이비어여서 API 변경의 영향을 받지 않습니다. |
| `NetworkManager.cs` | 수정 필요 | `sender.Username`을 권한 없이 호출할 수 있는 `sender.GetUsername()`으로 바꿉니다. `AccessUserIdentity` 권한은 `GetUserId()`에만 필요합니다. |
| `PlayerClone.cs` | 수정 필요 | `LocalPlayer.GetPosition()`과 `GetRotation()`은 이제 `LocalPlayer.CharacterController`에서 호출합니다. `GetPlaySpaceScale()`은 이전과 같이 사용합니다. |
| `PropDestroyer.cs` | 수정 필요 | `prop.RootTransform`을 읽는 부분을 `prop.GetRootTransform()` 호출로 바꿉니다. |
| `SimpleLogger.cs` | 대부분 정상 | `System.IO.Path.GetFileNameWithoutExtension(filePath)`은 파일 시스템에 접근하지 않고 문자열만 처리하지만, 검증기는 `System.IO.Path`를 금지된 API로 표시합니다. `LastIndexOf`를 쓰는 간단한 헬퍼 메서드로 바꾸면 경고가 사라집니다. |
| `SmallWorld.cs` | 정상 | 이미 `GetPlaySpaceScale()`을 호출합니다. |
| `TextWall.cs` | 수정 필요 | `player.Username`을 사용하는 네 메서드(`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`)에서 각각 `player.GetUsername()`을 호출하도록 바꿉니다. |

### 현재 CCK에 맞춘 수정 사항 [#required-edits-for-current-cck]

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

`PlayerClone.cs`의 예시는 호출 방식을 보여 주며, 패키지에 들어 있는 코드의 변수 이름은 예시와 다를 수 있습니다. 스크립트에서 `BufferReaderWriter`로 네트워크 메시지도 구성한다면 페이지 상단 표에서 버퍼에 해당하는 변경 사항도 적용합니다.

### 샌드박스 검증기에서의 확인 결과 [#cross-reference-against-the-sandbox-validator]

수정 전 `TextWall.cs`를 [스크립트 검증기](validator.mdx)에 붙여 넣으면 `` `Player.Username` not found `` 오류가 네 곳에서 발생하며, 검증기는 가장 가까운 이름으로 `GetUsername`을 제시합니다. 정보 메시지로 `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`도 표시되며, 수정한 버전에서는 이벤트를 감지했다는 이 메시지만 표시됩니다.

## 사용자 ID 허용 목록 예제 [#simple-whitelist]

사용자 ID가 목록에 있는지에 따라 GameObject에 접근하거나 콜백을 실행할 수 있는지를 정하는 간단한 예제입니다. 보상 장비나 관리자 오버레이, 개발자만 볼 수 있는 디버그 패널 등에 적용할 수 있습니다.

### 처음 공유된 코드(이전 CCK용) [#original-snippet-outdated]

처음 공유된 코드는 이전 API의 `Player.UserId` 속성을 사용해 현재 CCK로는 컴파일할 수 없습니다.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

이 속성을 대신하는 `GetUserId()` 메서드에도 이전과 같이 월드 권한 `AccessUserIdentity`가 필요합니다. 권한이 없으면 게임이 실제 사용자 ID 대신 0으로만 이루어진 GUID(`00000000-0000-0000-0000-000000000000`)를 반환하므로, 월드가 먼저 권한을 요청해야 합니다.

### 수정된 코드(현재 CCK용) [#fixed-version-current-cck]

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

수정한 코드는 `UserId` 속성 대신 `GetUserId()` 메서드를 호출합니다. `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`로 권한을 한 번 요청해 승인을 받으면 `GetUserId()`가 0으로만 이루어진 GUID 대신 실제 사용자 ID를 반환합니다. 사용자가 요청을 승인하면 `OnWorldPermissionsChanged()`가 허용 목록을 다시 확인하고, 요청을 거부하면 별도 메시지 없이 허용 목록에 없는 상태로 남습니다. null, 빈 값, 0으로만 이루어진 GUID를 만나면 검사를 바로 끝내므로 같은 내용이 로그에 반복해서 쌓이지 않습니다.

### 다른 스크립트에서 허용 여부 확인 [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted`는 최초 검사 결과를 캐시에 저장하므로, 다른 스크립트는 매 프레임 바인딩을 호출할 필요 없이 이 값을 읽을 수 있습니다.

## 예제별 권한 요구 사항 [#permissions-reminder]

권한이 필요한 것은 허용 목록 예제뿐입니다. Example Gimmicks World의 `NetworkManager`와 `TextWall`이 호출하는 `GetUsername()`은 권한 없이 동작합니다. 허용 목록 예제의 `GetUserId()`는 `AccessUserIdentity` 권한이 없으면 0으로만 이루어진 GUID를 반환하므로, 월드에서 이 권한 플래그를 요청해야 합니다. 요청부터 승인까지의 절차는 [월드 권한](world-permissions.md)에 나와 있습니다.

## 관련 문서 [#related]

위 스크립트를 [스크립트 검증기](validator.mdx)에 붙여 넣으면 현재 CCK를 기준으로 어떤 오류가 발생하는지 확인할 수 있습니다. 속성이 `Get*()` 메서드로 바뀐 이유는 [API 규칙](api-conventions.md)에, API별 변경 시점은 [CCK 변경 기록](changelog/index.md)에 나와 있습니다. 예제에 사용한 플레이어, 프롭, 네트워크 이벤트는 [이벤트](events.md)에서 설명합니다.
