---
title: 짧은 UdonSharp 예제의 포팅
description: "VRChat 문서의 짧은 UdonSharp 예제 여섯 개를 CVR WASM으로 옮겼습니다. 큐브 회전부터 비헤이비어 간 통신까지 다룹니다."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

VRChat 월드 스크립팅을 처음 배울 때 자주 접하는 UdonSharp 코드 예제 여섯 개입니다. 각각 CVR WASM으로 포팅한 코드와 함께 달라진 부분을 설명합니다.

## 1. 큐브 회전 [#1-spinning-cube]

큐브는 Y축을 중심으로 초당 90° 회전합니다. 기본 클래스만 바꾸면 되므로 이 중 포팅이 가장 간단한 예제입니다. UdonSharp 원본은 다음과 같습니다.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

CVR WASM 버전입니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

`UdonSharpBehaviour`를 `WasmBehaviour`로 바꿉니다. 빌드할 때 CCK가 클래스의 나머지 코드를 생성하므로 클래스는 `partial`로 선언해야 합니다.

소스는 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)에 있습니다.

## 2. 플레이어 설정 [#2-player-settings]

이 예제는 이제 거의 그대로 포팅할 수 있습니다. VRChat 월드 스크립트는 `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed`, `SetGravityStrength`를 `VRCPlayerApi`에서 호출해 플레이어의 이동을 조절합니다. CVR에서는 `LocalPlayer.CharacterController`로 로컬 캐릭터 컨트롤러에 접근해 `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`를 사용할 수 있지만 달리기 속도만 따로 설정하는 메서드는 없습니다. 포팅 예제는 `OnDestroy`에서 컨트롤러를 초기 상태로 되돌립니다. 참고로 UdonSharp 호출 코드는 다음과 같습니다.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM에서 가장 가까운 구현은 다음과 같습니다.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity`는 정렬 모드를 `int`로 받습니다. `0`은 Auto, `1`은 Disabled, `2`는 Instantly, `3`은 Custom에 해당하며 마지막 인수는 Custom에서 적용할 정렬 속도입니다. 이러한 플레이어 설정은 월드와 프롭 스크립트에서 모두 사용할 수 있습니다. 게임 플레이가 끝나면 `LocalPlayer.CharacterController.Reset()`을 호출해 플레이어의 이동을 원래대로 복원합니다.

소스는 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)에 있습니다.

## 3. 상호작용 [#3-interact]

GameObject를 클릭하면 해당 오브젝트가 비활성화됩니다. UdonSharp 코드는 다음과 같습니다.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM에서는 다음과 같이 구현합니다.

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

CVR에서는 `Interact()`를 오버라이드할 수 없습니다. 오브젝트에 CCK의 `CVRInteractable`을 추가하고 `OnInteractDown` 액션과 `MethodCall` 작업을 설정한 뒤 해당 UnityEvent를 `OnInteracted`에 연결합니다. 이 메서드는 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다. Inspector에서 설정한 이벤트가 메서드를 호출하는 방식은 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에 나와 있습니다.

소스는 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)에 있습니다.

## 4. 플레이어 텔레포트 [#4-teleport-player]

클릭하면 로컬 플레이어가 지정한 트랜스폼으로 텔레포트합니다. UdonSharp 코드는 다음과 같습니다.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

CVR WASM에서는 다음과 같이 구현합니다.

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

`Networking.LocalPlayer.TeleportTo(...)`를 `LocalPlayer.CharacterController.TeleportTo(...)`로 바꿉니다. CVR에는 소환 방향을 설정하는 인수가 없으며, 이동 보간, 지면에 다시 맞추기, 현재 속도 유지 여부를 지정할 수 있습니다. 상호작용 예제에서와 같이 `CVRInteractable`을 통해 연결합니다.

소스는 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)에 있습니다.

## 5. 인스턴스의 플레이어 목록 [#5-get-players]

인스턴스에 있는 모든 플레이어의 목록을 가져옵니다. UdonSharp 코드는 다음과 같습니다.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM에서는 다음과 같이 구현합니다.

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

두 구현의 차이는 다음과 같습니다.

| UdonSharp | CVR WASM |
| --- | --- |
| 호출 측에서 최대 인원수만큼 배열을 할당합니다. | `Player.GetAllPlayers()`는 현재 인원수에 맞는 새 `Player[]`를 반환합니다. |
| `.displayName` 속성 | `.GetUsername()` 메서드 |
| null 항목은 직접 건너뜁니다. | 빈 슬롯은 없지만 간단한 null 검사를 해도 부담이 적습니다. |

로컬 플레이어를 제외한 목록은 `Player.GetRemotePlayers()`로 가져옵니다.

소스는 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)에 있습니다.

## 6. 비헤이비어 간 통신 [#6-cross-behaviour-communication]

Udon 예제는 다른 비헤이비어의 필드를 읽고 메서드를 호출하는 방법, 전체 브로드캐스트와 소유자에게만 전송하는 방법을 보여 줍니다. CVR에서는 스크립트가 처리 권한을 가진 플레이어를 선택합니다. WASM에서는 앞의 두 동작을 일반 C# 코드로 처리하고 네트워크 메시지는 직접 전송합니다.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (두 비헤이비어는 같은 WASM 모듈에 있으므로 필드에 직접 접근합니다.) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + 1바이트 태그 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

포팅 예제에서는 두 비헤이비어(`CommsExample`, `AnotherExample`)를 한 파일에 둡니다. 각각 `Networking.OnReceiveMessage`를 구독하고 메시지 첫 바이트의 태그에 따라 처리합니다. `CommsExample.DoStuff()`가 `MSG_NETWORK_EVENT_STUFF`를 브로드캐스트하면 수신 측의 `NetworkEventStuff()`가 `other.publicBoolean`의 값을 변경하고 `other.RunMethod()`를 호출한 뒤 처리 권한을 가진 플레이어에게 `MSG_DO_OWNER_STUFF`를 보냅니다. CVR에는 오브젝트별 소유자가 없고 현재 게임 빌드에서는 `Networking.GetInstanceOwner()`가 실제 플레이어를 반환하지 않습니다. 따라서 `GetAuthority()`에서 `Player.GetAllPlayers()`를 호출해 네트워크 ID가 가장 낮은 플레이어를 선택합니다. 이렇게 하면 모든 클라이언트가 같은 플레이어를 선택합니다([네트워킹](/wasm/networking#authority-patterns)에서 이 방식을 설명합니다).

불가피하게 Udon 버전보다 코드가 길어집니다. 모듈은 기본적으로 리플렉션을 지원하지 않으므로 메서드 이름을 검색하는 대신 코드에서 네트워크 메시지의 1바이트 태그를 메서드에 직접 대응시킵니다. 메시지는 `BufferWriter`로 작성하고 `BufferReader`로 읽습니다.

소스는 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)에 있습니다.

## 예제 동작 테스트 [#testing-the-snippets]

각 예제는 월드 스크립트입니다. 테스트 월드의 GameObject에 추가하고 필요한 `CVR Interactable`이나 필드를 연결한 뒤 CCK 빌더의 Build & Test를 사용합니다. 큐브 회전, 플레이어 설정, 상호작용, 텔레포트 예제는 바로 결과를 볼 수 있으며, 플레이어 목록 예제는 게임 로그에 출력합니다([게임 로그](/logs/)). 비헤이비어 간 통신 예제의 네트워크 동작은 같은 인스턴스에 두 번째 클라이언트가 있어야 확인할 수 있으므로 월드를 업로드합니다.
