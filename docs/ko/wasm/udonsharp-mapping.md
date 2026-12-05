---
title: UdonSharp ↔ CVR WASM 대응표
description: "VRChat 제작자가 UdonSharp의 기본 클래스, 이벤트, 네트워킹, 소유권, 입력 처리를 CVR WASM 스크립트로 옮길 때 참고할 수 있는 문서입니다."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

VRChat에서 넘어왔다면 UdonSharp에서 익힌 개념 대부분을 그대로 활용할 수 있습니다. UdonSharp는 C#의 일부 기능만 지원하며 코드를 VRChat의 Udon 바이트코드로 컴파일합니다. CVR WASM 스크립팅은 더 다양한 C# 기능을 지원하며, NativeAOT로 WebAssembly를 빌드해 Wasmtime에서 실행합니다. 둘 다 기본 비헤이비어를 상속해 스크립트를 작성하며, `Player`와 비슷한 API, 플레이어, 프롭, 월드 이벤트, 네트워크 메시지를 제공합니다.

포팅할 때 특히 중요한 차이는 두 가지입니다. Udon은 필드를 자동으로 동기화하지만 WASM에서는 공유 상태를 메시지로 직접 보내야 합니다. WASM은 Udon에서 쓸 수 없는 제네릭, LINQ, 상속, try/catch, 바이너리 직렬화를 지원합니다. 아래 표를 참고해 스크립트의 각 부분을 하나씩 옮기세요.

이 문서는 UdonSharp(https://github.com/vrchat-community/UdonSharp)와 CCK Wasm 패키지에 포함된 `CVR` 및 `WasmScripting` 스텁 클래스(`Assembly-CSharp.dll`)를 기준으로 두 환경을 비교합니다.

## 전체 구조

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 기본 클래스 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (`partial` 필수) |
| 런타임 | Udon VM(자체 구현된 스택 기반 VM) | 에포크 기반 선점을 사용하는 Wasmtime 34 |
| 지원하는 언어 기능 | C#의 일부 기능만 지원합니다. 제네릭, 대부분의 델리게이트, LINQ, try/catch는 사용할 수 없습니다. | NativeAOT를 통해 C# 전체를 지원합니다. 제네릭, LINQ, try/catch, 단일 스레드 비동기 실행을 쓸 수 있습니다. |
| 컴파일 결과물 | Udon 어셈블리. `UdonSharpProgramAsset`(`.asset`)에 저장합니다. | `Assets/WasmModule.wasm` |
| 오브젝트당 스크립트 수 | 컴포넌트당 `UdonSharpBehaviour` 하나 | 콘텐츠 루트(아바타, 프롭, 월드)당 VM 하나를 여러 비헤이비어가 공유합니다. |
| 리플렉션 | 컴파일러가 생성한 스텁으로 에뮬레이션합니다. | 기본값은 비활성화(`<IlcDisableReflection>true</IlcDisableReflection>`)이며 프로젝트별로 활성화할 수 있습니다. |
| 스레드 | 단일 스레드 | 단일 스레드(WASM 스레드 비활성화) |

CVR의 동작을 더 자세히 살펴보려면 [WASM 런타임 구조](architecture.md), [런타임 생명 주기](runtime-lifecycle.md), [WASM 스크립트 작성하기](authoring.md)를 참고하세요.

## 기본 클래스 대응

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

빠뜨리기 쉬운 부분은 `partial`입니다. 소스 생성기가 직렬화에 필요한 코드를 별도의 부분 클래스에 생성하므로 `WasmBehaviour` 하위 클래스에 꼭 붙여야 합니다([WASM 스크립트 작성하기](authoring.md#create-a-behaviour) 참고).

## 주요 개념

| 개념 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 로컬 플레이어 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 원격 플레이어 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 플레이어 표시 이름 | `player.displayName` | `player.GetUsername()` |
| 영구 사용자 ID | `player.userId`(공개 API에서는 사용 중단됐으며 세션마다 달라질 수 있습니다.) | `player.GetUserId()`를 사용하며 `AccessUserIdentity` 월드 권한이 필요합니다. |
| 네트워크 ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| 월드 / 씬 | `VRC.SDKBase.Utilities.IsValid(...)` | 월드 스크립트에서 씬은 항상 "Self" 범위에 속합니다. 월드 정보는 `CVR.World`의 접근자로 읽습니다. |
| 소유자 확인 | `Networking.IsOwner(gameObject)` 또는 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject별 소유권은 없습니다. 월드에서는 각 클라이언트가 네트워크 ID가 가장 낮은 플레이어를 처리 권한을 가진 플레이어로 선택하므로 모두 같은 결과를 얻습니다([처리 권한을 정하는 방식](networking.md#authority-patterns) 참고). 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 소환한 플레이어인지 확인합니다. |
| 소유권 이전 | `Networking.SetOwner(player, gameObject)` | 직접 대응하는 API는 없습니다. 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 주는 방식에서는 그 플레이어가 나가면 `OnPlayerLeft`에서 자동으로 권한을 인계합니다. |
| 로그 | `Debug.Log(...)` | `Debug.Log(...)`(`WasmScripting.Bindings.Manual.DebugLinks`가 수동으로 바인딩합니다.) |

전체 플레이어 API는 [CVR 호스트 함수의 플레이어 항목](api/cvr-bindings.md#player), 소유권과 범위 규칙은 [권한과 접근 제어](permissions.md)를 참고하세요.

## 이벤트 콜백

| UdonSharp 이벤트 | 대응하는 CVR WASM 이벤트 | 참고 |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | 이름이 같습니다. | WASM은 Unity와 CVR 시스템이 실행된 뒤에 동작하는 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`도 제공합니다([실행 순서](events.md#execution-order) 참고). |
| `OnEnable`, `OnDisable`, `OnDestroy` | 이름이 같습니다. | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 파라미터 타입이 다릅니다. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 이름 끝에 `-ed`가 붙습니다. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR에서는 인수가 하나뿐이어서 어느 트리거인지 알 수 없습니다. 트리거별로 처리하려면 Unity의 `OnTriggerEnter(Collider)`를 사용하세요([플레이어 이벤트](events.md#player-events) 참고). |
| `OnTriggerEnter(Collider)` | 같습니다. | 동작이 같은 Unity 물리 이벤트입니다. |
| `OnCollisionEnter(Collision)` | 같습니다. | |
| `OnPickup`, `OnDrop` (VRCPickup) | 직접 대응하는 이벤트가 없습니다. | CVR에서는 `CVRPointer` / `CVRInteractable`과 영구 UnityEvent 호출로 상호작용을 연결합니다. |
| `OnPreSerialization`, `OnDeserialization` | 대응하는 이벤트가 없습니다. | Udon은 자동 동기화를 지원합니다. CVR에서는 `Networking.SendMessage` / `OnReceiveMessage`로 직접 동기화합니다. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)`는 있지만 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 주고 `OnPlayerLeft`에서 인계하세요. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`을 사용합니다. `Update`에서 `CVRInput.GetButtonDown(CVRButton.Jump)`을 읽거나 `OnInputReady`를 구독하세요. |
| `OnAvatarEyeHeightChanged` | 직접 대응하는 이벤트가 없습니다. | `LocalPlayer.PlayerObject.GetCurrentHeight()`를 읽어 이전 값과 직접 비교하세요. |
| `OnStationEntered(VRCPlayerApi)` | 직접 대응하는 이벤트가 없습니다. | CVR에서는 내장 Station API 대신 의자나 좌석 컴포넌트를 사용합니다. |
| `VRCPlayerApi.IsUserInVR()` | 직접 대응하는 바인딩은 없습니다. `LocalPlayer.GetPlaySpaceOffset()`으로 추정할 수 있습니다. `PlayerSetup.GetPlayerPlaySpaceOffset`은 `isUsingVr == false`일 때 `Vector3.zero`를 반환합니다. 따라서 데스크톱에서는 항상 0이고, VR 사용자가 플레이 공간에서 움직여 중심에서 벗어나면 0이 아닌 값이 나옵니다. VR 사용자도 트래킹 중심에 정확히 서서 움직이지 않으면 0이 나옵니다. |

전체 CVR 이벤트 목록은 [이벤트](events.md)를 참고하세요.

## 네트워킹

두 환경의 차이가 가장 큰 부분은 네트워킹입니다.

### 네트워크 상태: Udon 방식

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

Udon이 전송 형식, 직렬화 시점, 나중에 들어온 플레이어의 동기화까지 처리합니다. CVR에서는 이 부분을 직접 작성합니다.

### 네트워크 상태: CVR 방식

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

프로토콜을 설계하고 SendType을 선택한 다음, 송신자에게 처리 권한이 있는지 확인하세요. CVR 팀은 대역폭 사용량을 예측할 수 있고 스크립트에서 요청한 전송만 일어난다는 점을 장점으로 봅니다. 그만큼 직접 작성할 코드가 늘어납니다. 전체 코드는 [네트워크 카운터 예제](examples/06-networked-counter.md), 데이터 묶는 법은 [BufferReader와 BufferWriter](api/buffer-reader-writer.md), 전송 한도와 메시지 폐기 조건은 [네트워킹](networking.md)을 참고하세요.

### 소유권 모델

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 적용 단위 | `GameObject`별 | 내장 소유권 기능은 없습니다. 스크립트에서 인스턴스 전체의 처리를 맡을 플레이어 한 명을 고릅니다. |
| 소유권 가져오기 | `Networking.SetOwner(player, gameObject)` | 직접 가져올 수 없습니다. 네트워크 ID가 가장 낮은 플레이어가 처리 권한을 갖습니다. |
| 소유권 해제 | 연결을 끊으면 자동으로 해제됩니다. | 연결을 끊으면 자동으로 넘어갑니다. `OnPlayerLeft`에서 그다음으로 네트워크 ID가 낮은 플레이어가 처리 권한을 이어받습니다. |
| 조회 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | `Player.GetAllPlayers()`를 바탕으로 `GetAuthority()` / `IsAuthority()` 헬퍼를 직접 작성합니다. |
| 권한 인계 이벤트 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`에서 나가는 플레이어를 후보에서 제외하도록 전달합니다. |

CVR에는 인스턴스 소유자가 있지만 현재 게임 빌드에서는 스크립트 API로 확인할 수 없습니다. `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 자리표시자이고, `OnInstanceOwnerChange`는 소유자가 바뀔 때만 발생하므로 둘 다 처리 권한을 정하는 데 쓸 수 없습니다. 네트워크 ID가 가장 낮은 플레이어를 고르는 헬퍼는 [처리 권한을 정하는 방식](networking.md#authority-patterns)을 참고하세요. 네트워크 ID는 모든 클라이언트에서 같지만 `Player.GetAllPlayers()`가 반환하는 순서는 클라이언트마다 다를 수 있으므로 목록 순서로 역할을 정하지 마세요.

프롭을 자신이 소환했는지는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 확인합니다. 현재 클라이언트는 아바타 스크립트의 소유자 컨텍스트를 `None`으로 판정합니다([권한과 접근 제어](permissions.md) 참고).

### 클라이언트 간 커스텀 이벤트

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

처리 권한을 가진 플레이어에게만 보내려면 `GetAuthority()` 헬퍼로 해당 플레이어를 구한 뒤 `playerIds`에 `new short[] { owner.GetNetworkId() }`를 전달하세요.

## 입력

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`(VRC에서 제한하지만 U#에서는 실행됩니다.) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC 입력 이벤트(`OnInputJump`, `OnInputMoveHorizontal`, ...) | `Update`에서 `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` 등을 읽습니다. |
| `UdonInputEventArgs.floatValue`로 입력을 설정합니다. | `CVRInput.SetMovement(...)`로 설정합니다. 월드 스크립트에서만 적용됩니다. |

이중 버퍼링을 사용하는 메모리 모델과 입력 값을 쓸 수 있는 스크립트는 [CVR 입력](api/cvr-input.md)을 참고하세요.

## 저장소

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 월드 데이터 영구 저장 | 내장 기능은 없습니다. 외부 서비스와 URL/VRCString을 조합해 우회합니다. | `WasmScripting.FileStorage`는 월드 전용이며 월드별 할당량이 있습니다. 디스크에는 암호화해서 저장합니다. |
| 플레이어별 영구 저장 | 내장 기능은 없습니다. | 월드 저장소를 쓰고 저장 파일 안에서 `Player.GetUserId()`별로 데이터를 나눕니다. |
| 세션 중 상태 | `[UdonSynced]` 필드 | 비공개 필드에 `[WasmSerialized]`를 붙이고, 클라이언트 간 동기화에는 `Networking.SendMessage`를 사용합니다. |

한 월드 안에서 데이터를 계속 보관할 때는 CVR의 저장소를 활용할 수 있습니다. [파일 저장소](file-storage.md)와 [방치형 게임](examples/world/idle.md), [RPG](examples/world/rpg.md) 예제를 참고하세요.

## HTTP / 외부 입출력

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 웹 요청 | `VRCImageDownloader` / `VRCStringDownloader`를 사용하며 기능과 도메인에 제약이 있습니다. | 이 빌드에는 HTTP 호스트 함수가 없습니다. `HttpApiAllowed` 및 `HttpAllowedDomains` 월드 권한은 저장됩니다. [월드 권한](world-permissions.md)을 참고하세요. |
| URL에서 텍스처 불러오기 | `VRCImageDownloader.DownloadImage` | 아직 불가능합니다. 텍스처를 월드에 포함하세요. |
| 원시 소켓 | 사용할 수 없습니다. | 사용할 수 없습니다. |

## 언어 기능

| 기능 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 제네릭(`List<T>`, `Dictionary<K,V>`) | 일부 지원합니다. 기본 제공 제네릭만 쓸 수 있습니다. | NativeAOT를 통해 모두 지원합니다. |
| LINQ | 지원하지 않습니다. | 모두 지원합니다. |
| `try` / `catch` / `finally` | 제한되거나 비활성화되어 있습니다. | 모두 지원합니다. 예외는 WASM 경계를 넘어 호스트까지 전달됩니다. |
| `async` / `await` | 지원하지 않습니다. | C#에서 쓸 수 있지만 단일 스레드에서 동작하며, 중단 이후 코드도 같은 호출 안에서 실행됩니다. |
| 커스텀 클래스(비헤이비어 이외) | `[System.Serializable]`을 사용하며 별도 규칙을 따릅니다. | 클래스에 `[WasmSerialized]`를 붙이면 일반 규칙에 따라 필드가 직렬화됩니다. |
| 인터페이스 | 지원하지 않습니다. | 지원합니다. |
| 상속 | `UdonSharpBehaviour`를 직접 상속해야 하며 중간에 추상 타입을 둘 수 없습니다. | 중간에 추상 타입을 두는 등 상속 계층을 자유롭게 구성할 수 있습니다. |
| `struct` | 일부 지원합니다. | 읽기 전용 구조체와 레코드 구조체를 포함해 모두 지원합니다. |
| 델리게이트 / `Action` / `Func` | 지원하지 않습니다. | 지원합니다. |
| Unsafe / 포인터 | 지원하지 않습니다. | WASM에서 차단되며 원시 포인터도 제공하지 않습니다. |
| 리플렉션 | `GetProgramVariable` / `SendCustomEvent`에 한해 에뮬레이션합니다. | 기본값은 비활성화(`IlcDisableReflection=true`)이며 프로젝트별로 활성화할 수 있습니다. |
| `Span<T>` / `ReadOnlySpan<T>` | 지원하지 않습니다. | 모두 지원하며 샌드박스 전반에서 사용합니다. |

UdonSharp의 제약 때문에 막혔다면 일반 C#으로 작성한 코드가 WASM에서 동작할 가능성이 높습니다. 반대의 경우는 드뭅니다.

## 특성

| UdonSharp 특성 | 대응하는 CVR WASM 기능 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 대응하는 특성이 없습니다. 네트워크 메시지로 직접 동기화하세요. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 해당 사항이 없습니다. |
| `[FieldChangeCallback("PropertyName")]` | 필드를 속성으로 감싸고 값이 바뀔 때 실행할 로직을 설정자에 직접 작성하세요. |
| `[RecursiveMethod]` | WASM에서는 일반적인 재귀 호출을 지원하므로 필요하지 않습니다. |
| `[SerializeField]` | Unity에서와 같은 방식으로 동작합니다. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | 지원합니다. 프로젝트의 전처리기 기호에 `UNITY_EDITOR_ATTRIBUTES`를 추가하지 않으면 WASM 모듈에서 제거됩니다. [사용할 수 있는 특성](api/available-attributes.md)을 참고하세요. |
| `[ExternallyVisible]` | Button.onClick 같은 UnityEvent 영구 리스너, `CVRInteractable`, 애니메이션 이벤트 등 호스트가 이름으로 호출하는 모든 메서드에 필요합니다. 빠뜨리면 호출해도 오류 표시 없이 아무 동작도 하지 않습니다. 생명 주기 이벤트(`Start`, `Update`, ...)와 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft`, ...)는 열거형에 있는 이름으로 메서드를 찾으므로 이 특성이 필요하지 않습니다. [Unity 이벤트 재연결](unity-events-rewiring.md#externallyvisible-is-required)을 참고하세요. |

## 자주 쓰는 포팅 패턴

### 수동 동기화 카운터

Udon 코드입니다.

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

CVR에서는 네트워크 ID가 가장 낮은 플레이어 한 명에게 처리 권한을 줍니다.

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

[네트워크 카운터 예제](examples/06-networked-counter.md)에서 전체 CVR 코드를 비교해 보세요.

### 플레이어 목록을 표시하는 점수판

Udon 코드입니다.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR 코드입니다.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()`는 월드, 프롭, 아바타에서 동작합니다. 목록을 계속 보관할 경우 매번 조회하는 대신 `OnPlayerJoined` / `OnPlayerLeft` 게임 이벤트에서 갱신하세요.

### Station / 의자

Udon에는 내장 Station(`VRCStation`)이 있습니다. CVR에서는 CCK의 `CVRSeat` 같은 자체 의자 및 좌석 컴포넌트를 사용하고 UnityEvent로 `WasmBehaviour`에 연결합니다. 착석 처리는 컴포넌트가 맡고 WASM 스크립트는 UnityEvent만 받습니다.

## 그대로 옮기기 어려운 기능

| Udon 기능 | CVR에서의 처리 |
| --- | --- |
| Udon 동기화 값 보간 | `[UdonSynced(UdonSyncMode.Linear)]`와 `Smooth`는 동기화된 부동 소수점 값을 보간합니다. CVR에는 대응 기능이 없으므로 로컬 시간 정보와 수신한 상태를 바탕으로 직접 보간하세요. |
| VRChat의 상호작용 계층(`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR은 CCK 컴포넌트인 `CVRPointer` / `CVRInteractable`을 영구 UnityEvent 호출로 연결합니다. |
| Station | CVR에는 대응하는 내장 기능이 없습니다. CCK 좌석 컴포넌트를 사용하세요. |
| VRChat의 Quest 호환 방식 | WASM 스크립트는 플랫폼별로 나뉘지 않고 모든 플랫폼에서 동일하게 배포됩니다. |
| URL에서 불러오기 | CVR에는 HTTP용 월드 권한 플래그만 있고 HTTP 바인딩은 아직 없습니다. 당분간은 다운로드할 콘텐츠를 월드에 포함하세요. |
| `OnPlayerHeldItemPickupDrop` | 대응하는 이벤트가 없습니다. |

## CVR에서 추가로 제공하는 기능

| 기능 | 용도 |
| --- | --- |
| `FileStorage` | 저장 데이터를 월드별로 영구 보관합니다. |
| 더 넓은 C# 기능 지원 | 제네릭, LINQ, 비동기 코드, try/catch 전체를 사용할 수 있습니다. |
| 세분화된 이벤트 | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`는 모든 Unity 및 CVR 시스템이 실행된 뒤에 동작합니다. |
| `BufferWriter` / `BufferReader` | 네트워크 메시지를 크기가 작은 바이너리 형식으로 구성합니다. |
| `WorldPermissions` API | 사용자 식별 정보, HTTP, 저장소 할당량에 필요한 권한을 사용자에게 승인받습니다. |
| 쓰기 권한이 있는 `CVRInput`(월드 스크립트 전용) | 코드에서 로컬 플레이어의 입력을 제어합니다. |
| 콘텐츠 루트당 VM 하나 | 컴포넌트마다 VM을 만드는 비용 없이 월드의 비헤이비어 수백 개가 상태를 공유하며 함께 동작할 수 있습니다. |
| 소스 생성기를 통한 직렬화 | Udon의 리플렉션 기반 동기화보다 효율적입니다. |

## 자동 변환 계층을 만들 수 있나요?

UdonSharp 코드를 WASM으로 그대로 옮기는 변환기는 두 런타임의 기본 동작이 달라 실용적이지 않습니다. WASM에는 Udon의 GameObject별 소유권에 바로 대응하는 기능이 없습니다. 네트워크 ID가 가장 낮은 플레이어 한 명에게 처리를 맡길지, 프롭을 소환한 플레이어에게 맡길지, 피어 간에 분산할지에 따라 구현이 달라집니다. `[UdonSynced]` 필드마다 브로드캐스트 주기, 변경분과 스냅샷 중 무엇을 보낼지, 나중에 들어온 플레이어를 어떻게 처리할지 정해야 합니다. 변환기가 이런 설계 결정을 대신할 수는 없습니다. Udon 코드에는 제네릭, LINQ, try/catch가 쓰이지 않습니다. WASM에서 Udon으로 거꾸로 옮길 때는 이런 기능을 쓰는 코드가 깨질 수 있습니다.

이 문서와 예제를 참고해 직접 포팅하는 편이 현실적입니다. [예제](/wasm/examples/)에는 클릭 카운터, 턴제 게임, 네트워크 상태, 파일 저장소처럼 Udon에서 익숙한 패턴이 있습니다. [스크립트 검증기](validator.mdx)는 UdonSharp에서 옮길 때 흔히 틀리는 속성 접근(`player.displayName` 대신 `player.GetUsername()` 사용), 소유권 관련 호출, 바인딩되지 않은 타입을 찾아줍니다.

## 관련 문서

[WASM 런타임 구조](architecture.md)는 WASM 런타임의 구성, [권한과 접근 제어](permissions.md)는 링커가 나뉘는 방식과 소유자 및 범위 검사를 다룹니다. [이벤트](events.md)에는 전체 이벤트와 시그니처가 있으며, [네트워킹](networking.md)에서는 메시지 송수신을 설명합니다. [예제](/wasm/examples/)에서는 자주 쓰는 게임 로직을 바로 테스트할 수 있고, [노출되지 않은 API](api/not-exposed.md)에서는 CVR 샌드박스가 허용하지 않는 기능을 확인할 수 있습니다.
