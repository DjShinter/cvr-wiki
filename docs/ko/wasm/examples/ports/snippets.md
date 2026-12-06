---
title: 짧은 UdonSharp 예제의 포팅
description: "VRChat 문서의 짧은 UdonSharp 예제 여섯 개와 각 예제를 CVR WASM으로 포팅한 코드를 소개합니다. 큐브 회전부터 비헤이비어 간 통신까지 다룹니다."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

VRChat 월드 스크립팅을 배울 때 흔히 처음 마주치는 짧은 UdonSharp 예제 여섯 개를 모았습니다. 원본과 CVR WASM으로 포팅한 코드를 나란히 제시하고 예제마다 달라진 부분을 짚습니다.

## 1. 큐브 회전 [#1-spinning-cube]

큐브가 Y축을 중심으로 초당 90° 회전하는 예제입니다. 기본 클래스만 바꾸면 되므로 여섯 예제 중 포팅이 가장 간단합니다. UdonSharp 원본은 다음과 같습니다.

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

CVR WASM으로 포팅한 코드는 다음과 같습니다.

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

기본 클래스를 `UdonSharpBehaviour`에서 `WasmBehaviour`로 바꾸고, 바인더가 클래스의 나머지 부분을 생성하므로 클래스는 `partial`로 선언해야 합니다.

전체 코드는 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)에 있습니다.

## 2. 플레이어 설정 [#2-player-settings]

이제 플레이어 설정은 거의 그대로 포팅할 수 있습니다. VRChat 월드 스크립트는 `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed`, `SetGravityStrength`를 `VRCPlayerApi`에서 호출해 점프 충격량, 걷기와 달리기 속도, 중력 세기를 조절합니다. CVR은 로컬 캐릭터 컨트롤러를 `LocalPlayer.CharacterController`로 제공하므로 `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`를 호출할 수 있지만 달리기 속도는 따로 설정할 수 없습니다. 포팅 예제에서는 `OnDestroy`에서 컨트롤러를 초기 상태로 되돌립니다. UdonSharp에서 사용한 호출은 다음과 같습니다.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM에서 원본과 가장 비슷하게 구현한 코드는 다음과 같습니다.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity`에 넘기는 정렬 모드의 타입은 `int`이며, 게임의 `GravitySystem.PlayerAlignmentMode`에 정의된 값은 `Auto`(0), `Disabled`(1), `Instantly`(2), `Custom`(3)입니다.

전체 코드는 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)에 있습니다.

## 3. 상호작용 [#3-interact]

게임 오브젝트를 클릭하면 그 오브젝트가 비활성화됩니다. UdonSharp에서는 이렇게 작성합니다.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM에서는 같은 동작을 다음과 같이 구현합니다.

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

CVR에서는 `Interact()`를 재정의할 수 없으므로 오브젝트에 CCK의 `CVRInteractable`을 추가한 뒤 `OnInteractDown` 액션과 `MethodCall` 작업을 설정합니다. 작업의 UnityEvent에 `OnInteracted`를 연결하며, 이 메서드는 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다. UnityEvent의 영구 호출이 WASM 게스트에 전달되는 과정은 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에서 설명합니다.

전체 코드는 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)에 있습니다.

## 4. 플레이어 텔레포트 [#4-teleport-player]

로컬 플레이어를 클릭 한 번으로 지정한 트랜스폼에 텔레포트하는 예제입니다. UdonSharp 구현은 다음과 같습니다.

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

CVR WASM으로 옮기면 다음과 같습니다.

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

포팅할 때는 `Networking.LocalPlayer.TeleportTo(...)`를 `LocalPlayer.CharacterController.TeleportTo(...)`로 바꿉니다. CVR에는 소환 방향을 지정하는 인수가 없으며, 이동 보간, 지면에 다시 맞추기, 현재 속도 유지 여부를 각각 지정할 수 있습니다. 상호작용 예제와 같은 방식으로 `CVRInteractable`에 연결합니다.

전체 코드는 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)에 있습니다.

## 5. 인스턴스의 플레이어 목록 [#5-get-players]

인스턴스에 있는 모든 플레이어를 나열하는 예제입니다. UdonSharp에서 목록을 가져오는 코드는 다음과 같습니다.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM에서 같은 목록을 가져오는 코드는 다음과 같습니다.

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

두 API는 배열을 할당하는 방식과 이름을 읽는 방법, 빈 항목의 처리에서 차이가 납니다.

| UdonSharp | CVR WASM |
| --- | --- |
| 호출하는 코드에서 최대 인원수만큼 배열을 할당합니다. | `Player.GetAllPlayers()`가 호출될 때마다 현재 인원수만큼의 슬롯을 갖는 새 `Player[]`를 반환합니다. |
| `.displayName` 속성 | `.GetUsername()` 메서드 |
| null 항목은 코드에서 직접 건너뜁니다. | 빈 항목은 없지만 간단한 null 검사를 남겨도 부담이 적습니다. |

로컬 플레이어를 제외한 목록이 필요하면 `Player.GetRemotePlayers()`를 사용합니다.

전체 코드는 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)에 있습니다.

## 6. 비헤이비어 간 통신 [#6-cross-behaviour-communication]

Udon 예제는 다른 비헤이비어의 필드에 접근하고 메서드를 호출하는 방법, 모두에게 브로드캐스트하는 방법, 소유자에게만 보내는 방법을 보여 줍니다. WASM에서는 필드 접근과 메서드 호출을 일반 C# 코드로 처리하되 네트워크 메시지는 직접 보내며, CVR에서 소유자에 해당하는 수신자는 스크립트가 처리 권한을 부여한 플레이어입니다.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (같은 WASM 모듈에 있는 두 비헤이비어는 서로의 필드에 직접 접근할 수 있습니다.) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + 1바이트 태그 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

포팅 예제는 두 비헤이비어(`CommsExample`, `AnotherExample`)를 한 파일에 정의합니다. 두 비헤이비어는 각각 `Networking.OnReceiveMessage`를 구독해 메시지 첫 바이트의 태그에 따라 호출할 메서드를 정합니다. `CommsExample.DoStuff()`가 `MSG_NETWORK_EVENT_STUFF`를 브로드캐스트하면, 수신 측의 `NetworkEventStuff()`가 `other.publicBoolean`의 값을 바꾸고 `other.RunMethod()`를 호출한 뒤 처리 권한을 가진 플레이어에게 `MSG_DO_OWNER_STUFF`를 보냅니다. CVR에는 오브젝트별 소유자가 없고 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로, `GetAuthority()`는 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 고릅니다. 이렇게 하면 모든 클라이언트가 같은 플레이어를 선택합니다. 이 방식은 [네트워킹](/wasm/networking#authority-patterns)에서 자세히 설명합니다.

모듈은 기본적으로 리플렉션을 사용하지 않으므로 Udon 버전보다 코드가 길어지더라도, 메서드 이름을 검색하는 대신 메시지의 1바이트 태그와 호출할 메서드를 코드에서 직접 연결해야 합니다. 메시지를 쓸 때는 `BufferWriter`를, 읽을 때는 `BufferReader`를 사용합니다.

전체 코드는 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)에 있습니다.
