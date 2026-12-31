---
title: 커뮤니티 예제
description: CVR 제작자가 공유한 WASM 프로젝트의 구현 내용과 현재 CCK에서 빌드하는 데 필요한 수정 사항을 정리했습니다.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

CVR 테스트 커뮤니티에서 제작자들이 공개한 WASM 프로젝트입니다. 각 프로젝트에 어떤 기능이 구현돼 있는지, 현재 CCK인 4.0.3-Preview.2-WASM에 맞추려면 어느 API 호출을 수정해야 하는지 설명합니다. 이전 버전의 스크립트는 대부분 같은 부분에서 문제가 발생합니다. 속성 형식의 멤버는 메서드로 바뀌었고(`Player.Username`은 이제 `GetUsername()`으로 호출합니다), `BufferReaderWriter`는 `BufferWriter`와 `BufferReader`로 분리됐으며 로컬 플레이어의 이동 관련 API는 `LocalPlayer.CharacterController`로 옮겨졌습니다.

## 확인할 API 변경 사항 [#api-moves-to-check]

| 이전 API | 현재 API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` 또는 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | `LocalPlayer.CharacterController`의 동일한 메서드(`SetPosition`에는 `updateGround` 플래그를 전달합니다) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()`, `Respawn()`은 계속 `LocalPlayer`에 남아 있습니다.

## GB Emulator [#gb-emulator]

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 소스 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 폴더 | 현재 게임 빌드에서는 `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\`를 사용합니다. 월드의 권한 페이지에서 Open Storage Folder 버튼을 누르면 이 폴더가 열립니다. |
| 사용 방법 | 위 폴더에 `.gb` 파일을 넣습니다. 게임에서 `Insert` 키를 누를 때마다 감지된 ROM 목록에서 다음 ROM으로 넘어갑니다. |

CPU 에뮬레이션, PPU 렌더링, MBC3 매퍼, 조이패드 매핑을 모두 갖춘 Game Boy 에뮬레이터를 WASM 스크립팅으로 실행합니다. 런타임으로 어디까지 구현할 수 있는지 보여 주는 예제입니다.

`FileStorage.GetFiles()`로 ROM을 찾아 플레이어 개인의 파일로 읽습니다. 이 기능은 월드 전용이며 Read User Files 권한(`FileStorageReadRawFiles`)이 필요합니다. 매 프레임 `Update`에서 월드의 호출당 최대 200ms, 초당 약 200ms의 실행 시간 제한([제한](limits.md#compute-budget) 참고) 안에서 CPU를 에뮬레이션하고 LCD 화면을 `Texture2D`에 그립니다.

시간 측정에는 스크립트에서 빌드하고 실행할 수 있는 `System.Diagnostics.Stopwatch`를 사용합니다. 검증기는 여전히 `using System.Diagnostics;`를 오류 `CVR0002`로 표시해 검증에 실패합니다. `System.Diagnostics.Stopwatch`라는 전체 이름을 사용하고 `using`을 생략하면 검증기에서 이 항목에 대한 메시지가 나오지 않습니다.

빌드 전에 위 표에 나온 API 변경 사항을 적용했는지 확인합니다. 월드는 `FileStorageApiAllowed`와 `FileStorageReadRawFiles` 권한을 요청하고 승인을 받아야 합니다. 저장소에 있는 `Assets/test_UdonProgramSources/`라는 폴더 이름은 이전 Udon(VRChat) 포팅 버전의 스크립트를 수정해 사용한 흔적입니다.

## Optime GBA [#optime-gba]

소스는 https://github.com/Exterrata/CVROptimeGBA 에 있습니다.

Optime GBA 에뮬레이터를 포팅한 프로젝트입니다. 자체 `Proxies/` 폴더에 수동으로 작성한 `WasmBehaviour`, `ExternallyVisibleAttribute`와 타입 호환 코드(`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`)를 함께 배포합니다. 모두 CCK에서 자체 스텁을 제공하기 전에 작성한 코드입니다.

포함된 `Proxies/WasmBehaviour.cs`는 런타임 리플렉션을 통해 `TriggerScriptEvent` 호출을 전달합니다. 따라서 `CCKWasmProjectDescriptor.enableReflection = true` 설정이 필요하며 이 설정으로 인해 컴파일된 `.wasm` 파일의 크기가 크게 늘어납니다.

현재 CCK에 맞게 코드를 정리할 때는 `Proxies/`를 삭제하고 CCK의 소스 생성기와 스텁으로 이벤트 전달을 처리합니다. 이렇게 하면 모듈의 크기가 줄고 리플렉션을 비활성화할 수 있습니다. `BufferReadWriter` 호환 코드를 `BufferWriter`와 `BufferReader`로 교체하고 에뮬레이터 코드에서 속성을 사용하는 부분(예를 들어 `player.Username`)을 `Get*()` 메서드 호출로 바꿉니다.

이전 버전의 코드를 공개한 프로젝트이므로 현재 CCK에서 정상적으로 빌드하려면 위와 같은 개편이 필요합니다.

## Example Gimmicks World [#example-gimmicks-world]

| 항목 | 값 |
| --- | --- |
| 월드 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 소스 패키지 | `WasmExamplesWorld.unitypackage` (ProBuilder, TextMeshPro, 최신 WASM CCK 필요) |

이 월드에서는 플레이어의 `join`, `leave`, `respawn` 이벤트를 로그에 남기고 네트워크를 통해 텍스트 채팅을 주고받습니다. 프롭을 들어 올리고 회전시키면서 크기를 줄인 다음 `Prop.Destroy()`를 호출하는 프롭 제거 구역, 거울처럼 로컬 플레이어를 렌더링하는 복제 플레이어, 미니 월드(월드 내부에 크기를 조절한 별도의 월드를 두고 카메라로 크기 차이를 보정하는 기능), 간단한 로그 기록 기법 몇 가지도 구현했습니다.

패키지의 스크립트 7개 중 4개에는 현재 CCK에 맞춘 소규모 수정이 필요합니다.

### 패키지에 포함된 스크립트 [#scripts-in-the-package]

| 스크립트 | 상태 | 참고 사항 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 정상 | 표시 용도로만 사용하는 빈 비헤이비어라 호환성 문제가 발생할 부분이 없습니다. |
| `NetworkManager.cs` | 수정 필요 | `sender.Username`을 권한 없이 사용할 수 있는 `sender.GetUsername()`으로 바꿉니다. `AccessUserIdentity`는 `GetUserId()`에만 필요합니다. |
| `PlayerClone.cs` | 수정 필요 | `LocalPlayer.GetPosition()`과 `GetRotation()`이 `LocalPlayer.CharacterController`로 이동했습니다. `GetPlaySpaceScale()`은 그대로입니다. |
| `PropDestroyer.cs` | 수정 필요 | `prop.RootTransform`을 `prop.GetRootTransform()`으로 바꿉니다. |
| `SimpleLogger.cs` | 대부분 정상 | `System.IO.Path.GetFileNameWithoutExtension(filePath)`은 문자열만 처리하므로 정상적으로 빌드되지만 검증기는 `System.IO.Path`를 오류 `CVR0003`으로 표시합니다. 대신 `LastIndexOf`를 활용한 간단한 헬퍼 메서드를 사용하면 오류가 사라집니다. |
| `SmallWorld.cs` | 정상 | 이미 `GetPlaySpaceScale()`을 사용합니다. |
| `TextWall.cs` | 수정 필요 | `player.Username`이 네 곳(`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`)에 나오며 각각 `player.GetUsername()`으로 바꿉니다. |

### 현재 CCK에서 빌드하는 데 필요한 수정 사항 [#required-edits-for-current-cck]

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

`PlayerClone.cs`의 코드는 메서드를 호출하는 방식에 대한 예시이며 실제 패키지의 변수 이름은 여기 나온 이름과 다를 수 있습니다. 스크립트에서 `BufferReaderWriter`로 네트워크 메시지도 구성하는 경우 페이지 위쪽의 표에서 버퍼 관련 수정 사항도 적용합니다.

### 샌드박스 검증기로 확인한 결과 [#cross-reference-against-the-sandbox-validator]

아직 수정하지 않은 `TextWall.cs`를 [스크립트 검증기](validator.mdx)에 넣으면 해당 속성을 사용하는 네 곳에서 `CS1061` ('Player' does not contain a definition for 'Username') 오류가 발생해 컴파일에 실패합니다. 정보 메시지인 `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`도 표시됩니다. 수정한 버전에서는 이벤트에 관한 이 정보 메시지만 나옵니다.

## 간단한 허용 목록 [#simple-whitelist]

사용자 ID 목록을 기준으로 GameObject에 대한 접근이나 콜백 실행을 제한하는 간단한 방식입니다. 보상 장비, 관리자 오버레이, 개발자에게만 표시할 디버그 패널 등에 활용할 수 있습니다.

### 최초 공개 코드(이전 CCK용) [#original-snippet-outdated]

처음 공개한 코드에서는 이전 API인 `Player.UserId` 속성을 사용하므로 현재 CCK에서 컴파일되지 않습니다.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

이 속성은 이제 `GetUserId()` 메서드로 바뀌었으며 여전히 월드 권한인 `AccessUserIdentity`가 필요합니다. 이 권한이 없으면 게임이 실제 사용자 ID 대신 모든 자리가 0인 GUID(`00000000-0000-0000-0000-000000000000`)를 반환하므로 월드에서 먼저 권한을 요청해야 합니다.

### 수정한 코드(현재 CCK용) [#fixed-version-current-cck]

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

기존 코드에서 `UserId`를 메서드인 `GetUserId()`로 변경했습니다. `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`로 한 번 권한을 요청하면 승인 후 `GetUserId()`에서 모든 자리가 0인 GUID 대신 실제 ID를 가져올 수 있습니다. 플레이어가 요청을 승인하면 `OnWorldPermissionsChanged()`에서 다음 프레임에 허용 목록을 검사하도록 예약합니다. 이 호출 안에서는 `GetUserId()`가 아직 이전 권한 선택을 기준으로 값을 반환하기 때문입니다. 플레이어가 거부하면 별다른 메시지 없이 허용 목록에 없는 상태로 남습니다. null, 빈 값, 모든 자리가 0인 값에 대한 검사는 불필요하게 로그를 반복해서 남기지 않고 바로 종료합니다.

### 다른 스크립트에서 결과 사용 [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted`에 검사 결과를 캐시하므로 다른 스크립트에서 결과가 나올 때까지 매 프레임 적은 비용으로 확인할 수 있습니다.

## 권한 요구 사항 [#permissions-reminder]

허용 목록 방식에만 권한이 필요합니다. Gimmicks 월드의 `NetworkManager`와 `TextWall`에서 사용하는 `GetUsername()`은 권한 없이 동작합니다. 허용 목록에서 사용하는 `GetUserId()`는 `AccessUserIdentity`가 없으면 모든 자리가 0인 GUID를 반환하므로 월드가 이 권한 플래그를 요청해야 합니다. [월드 권한](world-permissions.md)에서 플레이어에게 표시되는 화면, 일부 권한만 승인했을 때의 동작, 권한 요청 화면을 다시 테스트하는 방법을 설명합니다.

## 관련 문서 [#related]

위의 스크립트를 [스크립트 검증기](validator.mdx)에 붙여 넣으면 현재 CCK에서 어떤 오류가 발생하는지 확인할 수 있습니다. 속성이 `Get*()` 메서드로 바뀐 이유는 [API 규칙](api-conventions.md)에, 각 API가 변경된 시점은 [CCK 변경 기록](changelog/index.md)에 나와 있습니다. 위에서 사용한 플레이어, 프롭, 네트워크 이벤트는 [이벤트](events.md)에서 다룹니다.
