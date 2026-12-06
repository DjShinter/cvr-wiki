---
title: UdonSharp ↔ CVR WASM 대응표
description: "VRChat 제작자가 UdonSharp 스크립트를 CVR WASM으로 옮길 때 참고할 수 있도록 기본 클래스, 이벤트, 네트워킹, 소유권, 입력의 대응 관계를 정리합니다."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

VRChat에서 UdonSharp를 써 왔다면 익숙한 개념 대부분을 CVR WASM에서도 활용할 수 있습니다. UdonSharp는 C#의 일부 기능을 지원하며 코드를 VRChat의 Udon 바이트코드로 컴파일합니다. CVR WASM에서는 더 다양한 C# 기능을 쓸 수 있으며, NativeAOT를 거쳐 WebAssembly로 컴파일된 코드를 Wasmtime이 실행합니다. 두 환경 모두 기본 비헤이비어 클래스를 상속해 스크립트를 작성하며, `Player`와 비슷한 API와 함께 플레이어, 프롭, 월드 관련 이벤트와 네트워크 메시지 기능을 제공합니다.

두 환경의 차이는 동기화 방식과 C# 기능 지원 범위에서 특히 뚜렷합니다. Udon은 필드를 자동으로 동기화하지만 WASM에서는 공유할 상태를 메시지로 직접 보내야 합니다. 또한 WASM은 Udon에서 지원하지 않는 제네릭, LINQ, 상속, 예외 처리(try/catch), 바이너리 직렬화를 지원합니다. 아래 대응표를 보면 스크립트를 기능별로 나누어 옮길 수 있습니다.

비교 기준은 UdonSharp 코드(https://github.com/vrchat-community/UdonSharp)와 CCK Wasm 패키지에 포함된 `CVR` 및 `WasmScripting`의 스텁 클래스(`Assembly-CSharp.dll`)입니다.

## 런타임과 빌드 구조 [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 기본 클래스 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (`partial` 선언 필수) |
| 런타임 | Udon VM(자체 구현한 스택 기반 VM) | 에포크 기반 선점을 사용하는 Wasmtime 34 |
| C# 기능 지원 범위 | C#의 일부 기능만 지원하며, 제네릭, 대부분의 델리게이트, LINQ, 예외 처리(try/catch)는 사용할 수 없습니다. | NativeAOT로 C#의 모든 기능을 지원하며, 제네릭, LINQ, 예외 처리(try/catch), 단일 스레드 비동기 실행을 사용할 수 있습니다. |
| 컴파일 결과 | `UdonSharpProgramAsset`(`.asset`)에 저장되는 Udon 어셈블리 | `Assets/WasmModule.wasm` |
| 오브젝트당 스크립트 구성 | 컴포넌트당 `UdonSharpBehaviour` 하나 | 아바타, 프롭, 월드의 콘텐츠 루트마다 VM이 하나씩 있으며 여러 비헤이비어가 이 VM을 공유합니다. |
| 리플렉션 | 컴파일러가 생성하는 스텁으로 에뮬레이션합니다. | 기본적으로 비활성화되어 있으며(`<IlcDisableReflection>true</IlcDisableReflection>`), 프로젝트별로 활성화할 수 있습니다. |
| 스레드 구성 | 단일 스레드 | 단일 스레드(WASM 스레드 비활성화) |

CVR 쪽의 세부 동작은 [WASM 런타임 구조](architecture.md), [런타임 생명 주기](runtime-lifecycle.md), [WASM 스크립트 작성](authoring.md)에서 확인할 수 있습니다.

## 기본 클래스 비교 [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

빠뜨리기 쉬운 것은 `partial` 선언입니다. 소스 생성기가 직렬화용 코드를 별도의 부분 클래스에 생성하므로 `WasmBehaviour` 하위 클래스에는 이 선언이 필요합니다([WASM 스크립트 작성](authoring.md#create-a-behaviour) 참고).

## 주요 개념 [#concepts]

| 개념 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 로컬 플레이어 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 원격 플레이어 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 플레이어 표시 이름 | `player.displayName` | `player.GetUsername()` |
| 세션 간 유지되는 사용자 ID | `player.userId`(공개 API에서는 사용 비권장이며 세션이 바뀌면 값이 달라질 수 있습니다.) | `player.GetUserId()`를 호출하려면 `AccessUserIdentity` 월드 권한이 필요합니다. |
| 네트워크 ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| 월드와 씬 | `VRC.SDKBase.Utilities.IsValid(...)` | 월드 스크립트에서 씬은 항상 "Self" 범위에 속하며, 월드 정보는 `CVR.World`의 읽기 접근자로 가져옵니다. |
| 소유자 확인 | `Networking.IsOwner(gameObject)` 또는 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject별 소유권은 제공되지 않습니다. 월드에서는 각 클라이언트가 네트워크 ID가 가장 낮은 플레이어를 선택해 모두 같은 플레이어에게 처리 권한을 부여합니다([처리 권한을 정하는 방식](networking.md#authority-patterns) 참고). 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 로컬 플레이어가 프롭을 소환했는지 확인합니다. |
| 소유권 이전 | `Networking.SetOwner(player, gameObject)` | 직접 대응하는 내장 기능은 없습니다. 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 주는 방식에서는 그 플레이어가 나갈 때 `OnPlayerLeft`에서 권한이 자동으로 넘어갑니다. |
| 로그 기록 | `Debug.Log(...)` | `Debug.Log(...)`(`WasmScripting.Bindings.Manual.DebugLinks`에서 수동으로 바인딩) |

전체 플레이어 API는 [CVR 호스트 함수의 플레이어 항목](api/cvr-bindings.md#player)에, 소유권과 범위에 적용되는 규칙은 [권한과 접근 제어](permissions.md)에 나와 있습니다.

## 이벤트 콜백 [#event-callbacks]

| UdonSharp 이벤트 | 대응하는 CVR WASM 동작 | 설명 |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | 동일한 이름 | WASM에서는 Unity와 CVR 시스템이 실행을 마친 뒤에 동작하는 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`도 사용할 수 있습니다([실행 순서](events.md#execution-order) 참고). |
| `OnEnable`, `OnDisable`, `OnDestroy` | 동일한 이름 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 매개변수의 타입이 다릅니다. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | CVR 이벤트 이름에는 접미사 `-ed`가 붙습니다. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR에서는 플레이어만 인수로 전달되므로 어느 트리거에서 이벤트가 발생했는지 알 수 없습니다. 트리거마다 따로 처리하려면 Unity의 `OnTriggerEnter(Collider)`를 사용합니다([플레이어 이벤트](events.md#player-events) 참고). |
| `OnTriggerEnter(Collider)` | 동일한 이벤트 | 두 환경에서 같은 방식으로 동작하는 Unity 물리 이벤트입니다. |
| `OnCollisionEnter(Collision)` | 동일한 이벤트 | |
| `OnPickup`, `OnDrop` (VRCPickup) | 직접 대응하는 이벤트 없음 | CVR에서는 `CVRPointer` 또는 `CVRInteractable`을 사용하고 UnityEvent의 영구 호출로 상호작용을 연결합니다. |
| `OnPreSerialization`, `OnDeserialization` | 대응하는 이벤트 없음 | Udon은 자동으로 동기화하지만 CVR에서는 `Networking.SendMessage`로 보내고 `OnReceiveMessage`로 받아 직접 동기화합니다. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` 이벤트는 제공되지만 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 따라서 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 주고 `OnPlayerLeft`에서 다음 플레이어에게 인계합니다. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`에서 점프 입력을 확인하려면 `Update`에서 `CVRInput.GetButtonDown(CVRButton.Jump)`의 값을 읽거나 `OnInputReady`를 구독합니다. |
| `OnAvatarEyeHeightChanged` | 직접 대응하는 이벤트 없음 | `LocalPlayer.PlayerObject.GetCurrentHeight()`로 현재 키를 읽어 이전 값과 직접 비교합니다. |
| `OnStationEntered(VRCPlayerApi)` | 직접 대응하는 이벤트 없음 | CVR에서는 의자나 좌석 컴포넌트를 사용하며 내장 Station API는 제공되지 않습니다. |
| `VRCPlayerApi.IsUserInVR()` | 직접 대응하는 바인딩은 없지만 `LocalPlayer.GetPlaySpaceOffset()`의 반환값으로 VR 사용 여부를 추정할 수 있습니다. `PlayerSetup.GetPlayerPlaySpaceOffset`은 `isUsingVr == false`이면 `Vector3.zero`를 반환하므로 데스크톱에서는 항상 0이 나옵니다. VR에서는 사용자가 플레이 공간에서 움직여 추적 중심을 벗어나면 0이 아닌 값이 나오지만, 정확히 추적 중심에 있고 움직이지 않으면 0이 나옵니다. |

CVR에서 제공하는 모든 이벤트는 [이벤트](events.md)에 정리되어 있습니다.

## 네트워킹 [#networking]

두 환경의 동작이 가장 크게 다른 부분은 네트워킹입니다.

### Udon의 네트워크 상태 관리 [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon은 네트워크 전송 형식과 직렬화 시점은 물론, 나중에 들어온 플레이어와의 동기화까지 처리합니다. CVR에서는 이 세 가지를 스크립트에서 직접 구현합니다.

### CVR의 네트워크 상태 관리 [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

CVR에서는 프로토콜을 설계하고 SendType을 고른 뒤 메시지를 받으면 송신자에게 처리 권한이 있는지 확인합니다. CVR 팀은 대역폭 사용량을 예측할 수 있고 스크립트에서 요청한 전송만 일어난다는 점을 장점으로 보지만, 직접 작성해야 할 코드도 그만큼 늘어납니다. 전체 구현은 [네트워크 카운터 예제](examples/06-networked-counter.md), 데이터를 한 메시지로 묶는 방법은 [BufferReader와 BufferWriter](api/buffer-reader-writer.md), 전송 한도와 메시지가 폐기되는 조건은 [네트워킹](networking.md)에 나와 있습니다.

### 소유권 모델 [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 적용 단위 | `GameObject`별 | 내장 소유권 기능이 없으므로 스크립트에서 인스턴스 전체의 처리 권한을 맡을 플레이어 한 명을 고릅니다. |
| 소유권 획득 | `Networking.SetOwner(player, gameObject)` | 소유권을 직접 가져오는 기능은 없으며, 네트워크 ID가 가장 낮은 플레이어가 처리 권한을 갖습니다. |
| 소유권 해제 | 소유자의 연결이 끊기면 자동으로 해제됩니다. | 연결이 끊기면 `OnPlayerLeft`에서 남은 플레이어 중 네트워크 ID가 가장 낮은 플레이어에게 처리 권한이 자동으로 넘어갑니다. |
| 소유자 조회 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | `Player.GetAllPlayers()`로 가져온 목록을 바탕으로 `GetAuthority()`와 `IsAuthority()` 헬퍼를 직접 구현합니다. |
| 권한 인계 이벤트 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`에서 퇴장하는 플레이어를 후보에서 제외하도록 헬퍼에 전달합니다. |

CVR에 인스턴스 소유자는 있지만 현재 게임 빌드의 스크립트 API로는 조회할 수 없습니다. `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 자리표시자이고 `OnInstanceOwnerChange`는 소유자가 바뀔 때만 발생하므로, 어느 쪽도 처리 권한을 정하는 데 사용할 수 없습니다. 이를 대신할 헬퍼가 네트워크 ID가 가장 낮은 플레이어를 고르는 방법은 [처리 권한을 정하는 방식](networking.md#authority-patterns)에 나와 있습니다. 네트워크 ID는 모든 클라이언트에서 같지만 `Player.GetAllPlayers()`가 반환하는 순서는 클라이언트마다 다를 수 있으므로, 목록에서의 위치로 역할을 정하면 안 됩니다.

프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`인지 확인하면 로컬 플레이어가 소환한 프롭인지 알 수 있습니다. 현재 클라이언트는 아바타 스크립트의 소유자 컨텍스트를 `None`으로 판정합니다([권한과 접근 제어](permissions.md) 참고).

### 클라이언트 간 커스텀 이벤트 [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

처리 권한을 가진 플레이어에게만 이벤트를 보내려면 `GetAuthority()` 헬퍼로 해당 플레이어를 구한 뒤 `playerIds` 인수로 `new short[] { owner.GetNetworkId() }`를 넘깁니다.

## 입력 [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (VRC에서 제한하지만 U#에서는 동작합니다.) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC 입력 이벤트(`OnInputJump`, `OnInputMoveHorizontal` 등) | `Update`에서 `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` 등의 값을 읽습니다. |
| `UdonInputEventArgs.floatValue`로 입력값을 지정합니다. | `CVRInput.SetMovement(...)`로 입력값을 지정하며, 월드 스크립트에서 호출할 때만 적용됩니다. |

[CVR 입력](api/cvr-input.md)에서는 이중 버퍼링을 사용하는 메모리 모델과 입력값을 쓸 수 있는 스크립트의 범위를 설명합니다.

## 저장소 [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 월드 데이터 영구 저장 | 내장 저장 기능이 없어 외부 서비스에서 URL과 VRCString을 활용하는 방식으로 우회합니다. | `WasmScripting.FileStorage`는 월드에서만 사용할 수 있으며, 월드마다 별도의 할당량을 적용하고 데이터를 암호화해 디스크에 저장합니다. |
| 플레이어별 영구 저장 | 내장 저장 기능 없음 | 같은 월드 저장소를 사용하되 저장 파일 안에서 `Player.GetUserId()`의 반환값을 기준으로 데이터를 나눕니다. |
| 세션 내 상태 | `[UdonSynced]` 필드 | 비공개 필드에 `[WasmSerialized]`를 붙이고 `Networking.SendMessage`로 클라이언트 간 상태를 동기화합니다. |

한 월드 안에서 데이터를 계속 보관해야 할 때는 CVR에 내장된 저장소가 유용합니다. 사용법은 [파일 저장소](file-storage.md), 활용 사례는 [방치형 게임](examples/world/idle.md)과 [RPG](examples/world/rpg.md) 예제에서 확인할 수 있습니다.

## HTTP와 외부 입출력 [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 웹 요청 | `VRCImageDownloader` 또는 `VRCStringDownloader`를 사용하며, 제공 기능과 요청할 수 있는 도메인이 제한됩니다. | 현재 게임 빌드에서는 HTTP 호스트 함수를 제공하지 않지만 `HttpApiAllowed`와 `HttpAllowedDomains` 월드 권한은 이미 저장됩니다. 자세한 내용은 [월드 권한](world-permissions.md)에 나와 있습니다. |
| URL에서 텍스처 로드 | `VRCImageDownloader.DownloadImage` | 아직 지원하지 않으므로 텍스처를 월드에 포함합니다. |
| 원시 소켓 | 미지원 | 미지원 |

## 언어 기능 [#language-features]

| 기능 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 제네릭(`List<T>`, `Dictionary<K,V>`) | 기본 제공 제네릭만 사용할 수 있으며 커스텀 제네릭은 지원하지 않습니다. | NativeAOT를 통해 모든 제네릭을 지원합니다. |
| LINQ | 미지원 | 전체 지원 |
| `try` / `catch` / `finally` | 기능이 제한되거나 비활성화되어 있습니다. | 모든 기능을 지원하며 예외는 WASM 경계를 넘어 호스트에 전달됩니다. |
| `async` / `await` | 미지원 | C# 문법을 지원하지만 실행은 단일 스레드에서 이루어지며, 중단 지점 이후의 코드도 같은 호출 안에서 실행됩니다. |
| 비헤이비어가 아닌 커스텀 클래스 | `[System.Serializable]`을 사용하고 별도의 규칙을 따릅니다. | 클래스에 `[WasmSerialized]`를 붙이면 일반 규칙에 따라 필드가 직렬화됩니다. |
| 인터페이스 | 미지원 | 지원 |
| 상속 | `UdonSharpBehaviour`를 직접 상속해야 하며 그 사이에 추상 타입을 둘 수 없습니다. | 추상 타입을 중간에 두는 등 상속 계층을 자유롭게 구성할 수 있습니다. |
| `struct` | 부분 지원 | 읽기 전용 구조체와 레코드 구조체를 비롯한 모든 구조체를 지원합니다. |
| 델리게이트, `Action`, `Func` | 미지원 | 지원 |
| 안전하지 않은 코드와 포인터 | 미지원 | WASM에서 차단되며 원시 포인터도 사용할 수 없습니다. |
| 리플렉션 | `GetProgramVariable`과 `SendCustomEvent`에서만 리플렉션을 에뮬레이션합니다. | 기본적으로 비활성화되어 있으며(`IlcDisableReflection=true`), 프로젝트별로 활성화할 수 있습니다. |
| `Span<T>` / `ReadOnlySpan<T>` | 미지원 | 두 타입을 모두 지원하며 샌드박스 전반에서 사용합니다. |

UdonSharp의 제약에 걸리는 기능도 일반 C#으로 작성하면 WASM에서 동작하는 경우가 많습니다. 반대로 WASM에서 제약에 걸린 기능을 UdonSharp에서 구현할 수 있는 경우는 드뭅니다.

## 특성 [#attributes]

| UdonSharp 특성 | 대응하는 CVR WASM 기능 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 대응하는 특성이 없으므로 네트워크 메시지로 직접 동기화합니다. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 해당 없음 |
| `[FieldChangeCallback("PropertyName")]` | 필드를 속성으로 감싸고, 값이 바뀔 때 함께 실행할 로직은 속성의 설정자에 직접 작성합니다. |
| `[RecursiveMethod]` | WASM에서는 일반 재귀 호출을 지원하므로 이 특성이 필요하지 않습니다. |
| `[SerializeField]` | Unity에서와 동일하게 동작합니다. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | 이 특성은 지원하지만 프로젝트의 전처리기 기호에 `UNITY_EDITOR_ATTRIBUTES`를 추가하지 않으면 WASM 모듈에서 제거됩니다. 자세한 내용은 [사용할 수 있는 특성](api/available-attributes.md)에 나와 있습니다. |
| `[ExternallyVisible]` | Button.onClick 같은 UnityEvent의 영구 리스너, `CVRInteractable`, 애니메이션 이벤트 등에서 호스트가 이름으로 호출하는 모든 메서드에 붙여야 합니다. 이 특성이 없으면 호출해도 아무 동작도 하지 않으며 오류도 표시되지 않습니다. 생명 주기 이벤트(`Start`, `Update` 등)와 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft` 등)는 열거형의 이름으로 메서드를 찾으므로 이 특성이 필요하지 않습니다. 자세한 동작은 [Unity 이벤트 재연결](unity-events-rewiring.md#externallyvisible-is-required)에 나와 있습니다. |

## 대표 포팅 패턴 [#common-porting-patterns]

### 수동 동기화 카운터 [#manual-sync-counter]

Udon에서 수동으로 동기화하는 카운터입니다.

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR 구현에서는 네트워크 ID가 가장 낮은 플레이어 한 명이 처리 권한을 갖습니다.

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

[네트워크 카운터 예제](examples/06-networked-counter.md)에서 전체 CVR 구현을 확인하고 Udon 코드와 비교할 수 있습니다.

### 플레이어 목록 표시용 점수판 [#player-list-scoreboard]

Udon에서 플레이어 목록을 읽는 코드입니다.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR에서는 다음과 같이 플레이어 목록을 가져옵니다.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()`로 월드, 프롭, 아바타에서 플레이어 목록을 가져올 수 있습니다. 목록을 보관할 때는 반복해서 조회하는 대신 `OnPlayerJoined` 및 `OnPlayerLeft` 게임 이벤트가 발생할 때 갱신합니다.

### Station과 의자 컴포넌트 [#station--chair]

Udon은 내장 Station(`VRCStation`)을 제공하지만 CVR에서는 CCK의 `CVRSeat`와 같은 의자 및 좌석 컴포넌트를 사용하고 UnityEvent로 `WasmBehaviour`에 연결합니다. 착석은 컴포넌트가 처리하며 WASM 스크립트는 UnityEvent만 수신합니다.

## 포팅 시 별도 처리가 필요한 기능 [#things-that-dont-port-cleanly]

| Udon 기능 | CVR에서의 처리 방식 |
| --- | --- |
| Udon 동기화 값 보간 | Udon은 `[UdonSynced(UdonSyncMode.Linear)]`와 `Smooth`로 동기화된 부동 소수점 값을 보간합니다. CVR에는 같은 기능이 없으므로 로컬 시간과 수신한 상태를 바탕으로 직접 보간합니다. |
| VRChat의 상호작용 계층(`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR에서는 CCK 컴포넌트인 `CVRPointer` 또는 `CVRInteractable`을 UnityEvent의 영구 호출로 연결합니다. |
| Station | CVR에는 내장 Station이 없으므로 CCK의 좌석 컴포넌트를 사용합니다. |
| VRChat의 Quest 호환 방식 | WASM 스크립트는 플랫폼별 버전을 만들지 않고 모든 플랫폼에 동일하게 배포합니다. |
| URL에서 콘텐츠 로드 | CVR에는 HTTP용 월드 권한 플래그가 있지만 아직 HTTP 바인딩은 없습니다. 현재는 다운로드할 콘텐츠를 월드에 포함하도록 바꿉니다. |
| `OnPlayerHeldItemPickupDrop` | 대응하는 이벤트 없음 |

## CVR에서 추가로 제공하는 기능 [#things-cvr-has-that-udon-doesnt]

| 기능 | 설명 |
| --- | --- |
| `FileStorage` | 월드마다 저장 데이터를 영구 보관할 수 있습니다. |
| 더 넓은 C# 기능 지원 | 제네릭, LINQ, 비동기 코드와 전체 예외 처리 기능(try/catch)을 사용할 수 있습니다. |
| 세분화된 이벤트 | 모든 Unity 및 CVR 시스템이 실행을 마친 뒤 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`가 실행됩니다. |
| `BufferWriter` / `BufferReader` | 네트워크 메시지에 담을 데이터를 작은 바이너리 형식으로 묶을 수 있습니다. |
| `WorldPermissions` API | 사용자의 승인을 받아 사용자 식별 정보, HTTP, 저장소 할당량에 관한 기능을 사용할 수 있습니다. |
| 쓰기 가능한 `CVRInput`(월드 스크립트 전용) | 스크립트에서 로컬 플레이어의 입력을 제어할 수 있습니다. |
| 콘텐츠 루트당 VM 하나 | 컴포넌트마다 VM을 따로 띄우는 비용을 들이지 않고도 월드의 비헤이비어 수백 개가 상태를 공유하며 함께 동작할 수 있습니다. |
| 소스 생성기 기반 직렬화 | Udon에서 리플렉션을 사용하는 동기화보다 효율적입니다. |

## 자동 변환 계층의 실용성 [#is-a-translation-layer-feasible]

두 런타임의 기본 동작이 달라 UdonSharp 코드를 WASM으로 그대로 변환하는 방식은 실용적이지 않습니다. WASM에는 Udon의 GameObject별 소유권에 바로 대응하는 기능이 없으므로, 네트워크 ID가 가장 낮은 플레이어 한 명에게 처리 권한을 줄지, 프롭을 소환한 플레이어에게 줄지, 피어 간에 분산할지에 따라 구현이 달라집니다. `[UdonSynced]` 필드마다 브로드캐스트 주기, 변경분과 스냅샷 중 어느 쪽을 보낼지, 나중에 들어온 플레이어를 어떻게 처리할지를 정해야 하며, 변환기가 이런 설계 결정을 알아낼 수는 없습니다. 또한 Udon은 제네릭, LINQ, 예외 처리(try/catch)를 비활성화하므로 Udon 코드에서는 이 기능을 사용하지 않습니다. 따라서 이 기능을 쓰는 WASM 코드를 Udon으로 옮기면 동작하지 않을 수 있습니다.

이 문서와 예제를 참고해 직접 포팅하는 편이 현실적입니다. [예제](/wasm/examples/)에는 클릭 카운터, 턴제 게임, 네트워크 상태, 파일 저장소처럼 Udon 제작에 익숙한 패턴이 담겨 있습니다. [스크립트 검증기](validator.mdx)는 UdonSharp에서 포팅할 때 흔히 틀리는 속성 접근(`player.displayName` 대신 `player.GetUsername()` 사용)과 소유권 관련 호출, 그리고 바인딩이 없는 타입을 찾아냅니다.

## 관련 문서 [#related]

[WASM 런타임 구조](architecture.md)는 런타임의 구성, [권한과 접근 제어](permissions.md)는 링커 구성과 소유자 및 범위 검사를 설명합니다. [이벤트](events.md)에는 전체 이벤트 목록과 각 시그니처가 나와 있으며, 메시지 송수신 방식은 [네트워킹](networking.md)에서 확인할 수 있습니다. [예제](/wasm/examples/)의 코드는 자주 쓰이는 게임 로직을 바로 실행해 볼 수 있도록 구성되어 있으며, [노출되지 않은 API](api/not-exposed.md)에는 CVR 샌드박스에서 허용하지 않는 기능이 정리되어 있습니다.
