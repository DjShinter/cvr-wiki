---
title: UdonSharp 코드 포팅 예제
description: "큐브 회전부터 비헤이비어 간 통신까지, VRChat 문서의 짧은 UdonSharp 예제 여섯 개와 각 예제를 CVR WASM으로 옮긴 코드를 소개합니다."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

VRChat 월드 스크립팅을 배울 때 처음 접하는 UdonSharp 코드 예제 여섯 개를 모았습니다. 각 예제에서 CVR WASM으로 포팅한 코드를 원본과 나란히 보고 어떤 부분이 달라졌는지 확인할 수 있습니다.

## 1. 큐브 회전

큐브가 Y축을 중심으로 초당 90° 회전합니다. 기반 클래스만 바뀌므로 여섯 예제 중 가장 옮기기 쉽습니다. 다음은 UdonSharp 원본입니다.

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

CVR WASM에서는 이렇게 작성합니다.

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

`UdonSharpBehaviour`를 `WasmBehaviour`로 바꿉니다. 바인더가 클래스의 나머지 부분을 생성할 수 있도록 클래스를 `partial`로 선언해야 합니다.

소스는 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)에서 확인할 수 있습니다.

## 2. 플레이어 설정

이 예제는 이제 거의 그대로 옮길 수 있습니다. VRChat 월드 스크립트에서는 `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed`, `SetGravityStrength`를 `VRCPlayerApi`에서 호출해 플레이어의 움직임을 조절합니다. CVR에서는 `LocalPlayer.CharacterController`로 로컬 캐릭터 컨트롤러에 접근해 `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`를 호출할 수 있습니다. 달리기 속도를 따로 바꾸는 설정자는 없습니다. 포팅한 코드는 `OnDestroy`에서 컨트롤러를 초기 상태로 되돌립니다. UdonSharp의 호출 방식은 다음과 같습니다.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM에서 같은 동작에 가장 가까운 코드는 다음과 같습니다.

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

`SetOverrideGravity`는 정렬 모드를 `int`로 받습니다. 게임의 `GravitySystem.PlayerAlignmentMode`에는 `Auto`(0), `Disabled`(1), `Instantly`(2), `Custom`(3)이 있습니다.

소스는 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)에서 확인할 수 있습니다.

## 3. 상호작용

GameObject를 클릭하면 해당 오브젝트가 비활성화됩니다. UdonSharp에서는 이렇게 작성합니다.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM에서는 이렇게 작성합니다.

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

CVR에는 재정의할 `Interact()` 메서드가 없습니다. 오브젝트에 CCK의 `CVRInteractable`을 추가하고 `OnInteractDown` 액션과 `MethodCall` 작업을 설정하세요. 작업의 UnityEvent는 `OnInteracted`에 연결하고, 그 메서드는 `public`으로 선언한 뒤 `[ExternallyVisible]`을 붙이세요. 영구 호출이 WASM 게스트에 전달되는 방식은 [Unity 이벤트 재연결](../../unity-events-rewiring.md)에서 설명합니다.

소스는 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)에서 확인할 수 있습니다.

## 4. 플레이어 텔레포트

클릭하면 로컬 플레이어가 지정한 트랜스폼으로 텔레포트합니다. UdonSharp에서는 이렇게 작성합니다.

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

CVR WASM에서는 이렇게 작성합니다.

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

`Networking.LocalPlayer.TeleportTo(...)`를 `LocalPlayer.CharacterController.TeleportTo(...)`로 바꿉니다. CVR에는 소환 방향을 지정하는 인수가 없습니다. 이동을 보간할지, 지면에 다시 맞출지, 현재 속도를 유지할지를 선택할 수 있습니다. 상호작용 예제와 같은 방식으로 `CVRInteractable`에 연결하세요.

소스는 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)에서 확인할 수 있습니다.

## 5. 플레이어 목록 가져오기

인스턴스에 있는 모든 플레이어의 목록을 표시합니다. UdonSharp에서는 이렇게 작성합니다.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM에서는 이렇게 작성합니다.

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

두 코드의 차이는 다음과 같습니다.

| UdonSharp | CVR WASM |
| --- | --- |
| 호출하는 쪽에서 최대 인원수에 맞춰 배열을 할당합니다. | `Player.GetAllPlayers()`가 현재 인원수에 맞는 새 `Player[]`를 반환합니다. |
| `.displayName` 속성 | `.GetUsername()` 메서드 |
| null인 항목을 직접 건너뜁니다. | 빈 슬롯은 없지만 간단한 방어 조건을 넣어도 무방합니다. |

자신을 제외한 플레이어만 가져오려면 `Player.GetRemotePlayers()`를 사용하세요.

소스는 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)에서 확인할 수 있습니다.

## 6. 비헤이비어 간 통신

Udon 예제에서는 다른 비헤이비어의 필드 읽기, 메서드 호출하기, 모두에게 브로드캐스트하기, 소유자에게만 보내기를 보여 줍니다. CVR에서는 스크립트가 처리 권한을 가진 플레이어를 정합니다. WASM에서는 처음 두 가지를 일반 C# 코드로 처리하고, 네트워크 메시지는 직접 보냅니다.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean`(두 비헤이비어가 같은 WASM 모듈에 있으므로 필드에 직접 접근합니다.) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + 태그 바이트 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

포팅한 코드는 두 비헤이비어(`CommsExample`, `AnotherExample`)를 한 파일에 둡니다. 각각 `Networking.OnReceiveMessage`를 구독하고 메시지 첫 바이트의 태그를 보고 호출할 메서드를 고릅니다. `CommsExample.DoStuff()`는 `MSG_NETWORK_EVENT_STUFF`를 브로드캐스트합니다. 이 메시지를 받으면 `NetworkEventStuff()`가 `other.publicBoolean`을 바꾸고 `other.RunMethod()`를 호출한 뒤, 처리 권한을 가진 플레이어에게 `MSG_DO_OWNER_STUFF`를 보냅니다. CVR에는 오브젝트별 소유자가 없고 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 따라서 `GetAuthority()`는 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 고릅니다. 모든 클라이언트가 같은 플레이어를 고르는 방식은 [네트워킹](/wasm/networking#authority-patterns)에서 설명합니다.

모듈에서는 기본적으로 리플렉션이 꺼져 있습니다. Udon 버전보다 코드가 길어지더라도 이름을 검색하는 대신 어떤 태그 바이트가 어느 메서드에 대응하는지 코드에 직접 정해야 합니다. 메시지는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다.

소스는 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)에서 확인할 수 있습니다.
