---
title: UdonSharp ↔ CVR WASM 대응표
description: "VRChat 제작자용 포팅 레퍼런스: UdonSharp의 기본 클래스, 이벤트, 네트워킹, 소유권, 입력에 대응하는 CVR WASM 기능."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

VRChat에서 UdonSharp를 사용했다면 기존 지식 대부분을 CVR WASM에서도 활용할 수 있습니다. UdonSharp는 제한된 범위의 C# 코드를 VRChat의 Udon 바이트코드로 컴파일합니다. CVR WASM 스크립팅은 C#의 거의 모든 기능을 지원하며 코드를 WebAssembly로 컴파일하고, 게임은 호출마다 시간 제한을 두고 샌드박스에서 실행합니다. 두 환경 모두 기본 비헤이비어를 상속해 스크립트를 작성하며, `Player`와 유사한 API와 플레이어, 프롭, 월드 이벤트, 네트워크 메시지 기능을 제공합니다.

두 환경은 특히 두 가지 부분에서 크게 다릅니다. Udon은 필드를 자동으로 동기화하지만 WASM에서는 공유할 상태를 모두 메시지로 명시적으로 전송해야 합니다. WASM은 Udon에서 지원하지 않는 제네릭, LINQ, 상속, 예외 처리(try/catch), 바이너리 직렬화도 지원합니다. 아래 표에서 기능별 대응 관계를 확인하며 스크립트를 포팅할 수 있습니다.

비교 기준은 UdonSharp(https://github.com/vrchat-community/UdonSharp )와 CCK의 WASM 모듈에 포함되어 스크립트 컴파일에 사용되는 `CVR` 및 `WasmScripting` 클래스입니다.

## 전체 구조 [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 기본 클래스 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (`partial` 필수) |
| 런타임 | Udon VM(자체 스택 기반 VM) | 샌드박스에서 실행되는 WebAssembly, 호출마다 시간 제한 적용([제한](limits.md#compute-budget) 참고) |
| 언어 지원 범위 | C#의 일부 기능만 지원하며 제네릭, 대부분의 델리게이트, LINQ, 예외 처리(try/catch)는 지원하지 않습니다. | C#의 거의 모든 기능을 미리 컴파일합니다(제네릭, LINQ, 예외 처리(try/catch), 단일 스레드 비동기 실행). |
| 컴파일 결과 | `UdonSharpProgramAsset`(`.asset`)에 저장되는 Udon 어셈블리 | `Assets/WasmModule.wasm` |
| 오브젝트당 스크립트 수 | 컴포넌트당 `UdonSharpBehaviour` 하나 | 콘텐츠(월드, 프롭, 아바타)마다 스크립트 모듈 하나를 사용하며, 모든 비헤이비어가 모듈과 시간 한도 및 네트워크 채널을 공유합니다. |
| 리플렉션 | 컴파일러가 생성한 스텁으로 에뮬레이션합니다. | 기본적으로 비활성화되어 있습니다. `enableReflection`을 `CCKWasmProjectDescriptor`에서 활성화하면 사용할 수 있으며 모듈 크기가 커집니다. |
| 스레드 구성 | 단일 스레드 | 단일 스레드, 작업자 스레드 없음 |

CVR에서 각 기능이 동작하는 방식은 [WASM 스크립트 실행 방식](architecture.md), [스크립트 생명 주기](runtime-lifecycle.md), [WASM 스크립트 작성](authoring.md)에 자세히 나와 있습니다.

## 기본 클래스 대응 [#base-class-mapping]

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

빠뜨리기 쉬운 선언은 `partial`입니다. CCK가 Inspector 값을 복원하고 이벤트를 전달하는 나머지 클래스 코드를 생성하므로 `WasmBehaviour` 하위 클래스에는 이 선언이 필요합니다([WASM 스크립트 작성](authoring.md#create-a-behaviour) 참고).

## 주요 개념 [#concepts]

| 개념 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 로컬 플레이어 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 원격 플레이어 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 플레이어 표시 이름 | `player.displayName` | `player.GetUsername()` |
| 세션 간 유지되는 사용자 ID | `player.userId`(공개 API에서 사용 비권장이며 세션이 바뀌면 값이 달라질 수 있음) | `player.GetUserId()`를 호출하려면 `AccessUserIdentity` 월드 권한이 필요합니다. |
| 네트워크 ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| 제거된 오브젝트 | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` 또는 `obj.IsDestroyed()`. 월드 스크립트는 해당 월드 씬의 모든 내용을 변경할 수 있습니다. |
| 소유자 확인 | `Networking.IsOwner(gameObject)` 또는 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject별 소유권은 없습니다. 월드에서는 각 클라이언트가 네트워크 ID가 가장 낮은 플레이어를 선택해 동일한 플레이어에게 처리 권한을 부여합니다([처리 권한을 정하는 방식](networking.md#authority-patterns) 참고). 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 소환한 플레이어인지 확인합니다. |
| 소유권 이전 | `Networking.SetOwner(player, gameObject)` | 직접 대응하는 내장 기능은 없습니다. 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 부여하는 방식에서는 해당 플레이어가 나가면 `OnPlayerLeft`에서 자동으로 권한을 인계합니다. |
| 로그 기록 | `Debug.Log(...)` | `Debug.Log(...)`로 게임의 `Player.log`에 기록합니다([컴파일러 오류와 디버깅](errors-and-debugging.md#where-the-log-is) 참고). |

전체 플레이어 API는 [CVR API의 Player 항목](api/cvr-bindings.md#player), 소유권과 범위에 적용되는 규칙은 [스크립트의 접근 범위](permissions.md)에서 확인할 수 있습니다.

## 이벤트 콜백 [#event-callbacks]

| UdonSharp 이벤트 | 대응하는 CVR WASM 이벤트 | 설명 |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | 동일한 이름 | WASM에서는 Unity와 CVR 시스템의 실행이 끝난 뒤 동작하는 `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`도 제공합니다([실행 순서](events.md#execution-order) 참고). |
| `OnEnable`, `OnDisable`, `OnDestroy` | 동일한 이름 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 매개변수 타입이 다릅니다. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 이름에 접미사 `-ed`가 붙습니다. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR에서는 인수를 하나만 받으므로 어느 콜라이더에 진입했는지 알 수 없으며, 플레이어 콜라이더에 대해서는 Unity의 `OnTriggerEnter(Collider)`가 발생하지 않습니다. 각 트리거 구역을 별도의 게임 오브젝트로 만들고 각각에 스크립트를 연결합니다([플레이어 이벤트](events.md#player-events) 참고). |
| `OnTriggerEnter(Collider)` | 동일한 이벤트 | 두 환경에서 같은 방식으로 동작하는 Unity 물리 이벤트 |
| `OnCollisionEnter(Collision)` | 동일한 이벤트 | |
| `OnPickup`, `OnDrop` (VRCPickup) | 직접 대응하는 이벤트 없음 | CVR에서는 `CVRPointer` / `CVRInteractable`과 UnityEvent의 영구 리스너로 상호작용을 연결합니다. |
| `OnPreSerialization`, `OnDeserialization` | 대응하는 이벤트 없음 | Udon은 자동으로 동기화하며 CVR에서는 `Networking.SendMessage` / `OnReceiveMessage`로 직접 동기화합니다. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)`는 제공되지만 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 부여하고 `OnPlayerLeft`에서 인계합니다. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`의 `CVRInput.GetButtonDown(CVRButton.Jump)` 값을 `Update`에서 읽거나 `OnInputReady`를 구독합니다. |
| `OnAvatarEyeHeightChanged` | 직접 대응하는 이벤트 없음 | `LocalPlayer.PlayerObject.GetCurrentHeight()`로 현재 키를 읽어 이전 값과 직접 비교합니다. |
| `OnStationEntered(VRCPlayerApi)` | 직접 대응하는 이벤트 없음 | CVR에서는 의자나 좌석 컴포넌트를 사용하며 내장 Station API는 없습니다. |
| `VRCPlayerApi.IsUserInVR()` | 직접 대응하는 기능은 없습니다. `LocalPlayer.GetPlaySpaceOffset()`의 반환값으로 VR 사용 여부를 추정할 수 있습니다. 게임은 데스크톱에서 항상 오프셋을 0으로 반환하고 VR 사용자가 플레이 공간에서 움직이면 0이 아닌 값을 반환합니다. VR 사용자가 정확히 추적 중심에서 움직이지 않고 있어도 0이 반환됩니다. |

CVR에서 제공하는 모든 이벤트는 [이벤트](events.md)에 정리되어 있습니다.

## 네트워킹 [#networking]

두 환경의 차이는 네트워킹에서 가장 두드러집니다.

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

Udon은 전송 데이터 형식과 직렬화 시점, 나중에 들어온 플레이어의 상태 동기화까지 처리합니다. CVR에서는 이 부분을 직접 구현합니다.

### CVR의 네트워크 상태 관리 [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

메시지 프로토콜을 설계하고 SendType을 선택한 뒤 송신자에게 처리 권한이 있는지 검사합니다. CVR 개발팀은 전송 대역폭을 예측할 수 있고 스크립트에서 요청하지 않은 처리가 발생하지 않는다는 점을 장점으로 봅니다. 다만 반복적으로 작성해야 할 코드가 늘어납니다. 완성된 코드는 [네트워크 카운터 예제](examples/06-networked-counter.md)에 있으며, 데이터 패킹 방법은 [BufferReader와 BufferWriter](api/buffer-reader-writer.md), 전송 한도와 메시지 폐기 규칙은 [네트워킹](networking.md)에서 확인할 수 있습니다.

### 소유권 모델 [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 적용 단위 | `GameObject`별 | 내장 기능이 없으며 스크립트에서 인스턴스 전체의 처리 권한을 가진 플레이어를 한 명 선택합니다. |
| 소유권 획득 | `Networking.SetOwner(player, gameObject)` | 직접 획득할 수 없으며 네트워크 ID가 가장 낮은 플레이어에게 처리 권한이 있습니다. |
| 소유권 해제 | 연결이 끊기면 자동 해제 | 연결이 끊기면 자동 해제되며 `OnPlayerLeft`에서 다음으로 네트워크 ID가 낮은 플레이어에게 처리 권한이 넘어갑니다. |
| 조회 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | `GetAuthority()` / `IsAuthority()` 보조 메서드를 직접 작성해 `Player.GetAllPlayers()`로 조회합니다. |
| 권한 인계 이벤트 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`에서 나가는 플레이어를 조회 대상에서 제외하도록 전달합니다. |

CVR에도 인스턴스 소유자가 있지만 현재 게임 빌드에서는 스크립트 API로 조회할 수 없습니다. `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 자리표시자이며, `OnInstanceOwnerChange`는 소유자가 바뀔 때만 발생하므로 둘 다 처리 권한을 정하는 데 쓸 수 없습니다. 대신 사용할 수 있는 최저 네트워크 ID 기반 보조 메서드는 [처리 권한을 정하는 방식](networking.md#authority-patterns)에 나와 있습니다. 네트워크 ID는 모든 클라이언트에서 동일하지만 `Player.GetAllPlayers()`의 반환 순서는 다르므로 목록의 위치를 기준으로 역할을 정하면 안 됩니다.

프롭이 로컬 플레이어의 소유인지 확인하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 사용합니다. 로컬 플레이어가 해당 프롭을 소환했음을 뜻합니다. 현재 클라이언트에서 아바타 스크립트의 소유자 컨텍스트는 `None`입니다([스크립트의 접근 범위](permissions.md) 참고).

### 클라이언트 간 커스텀 이벤트 [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

처리 권한을 가진 플레이어에게만 보내려면 직접 작성한 `GetAuthority()` 보조 메서드로 플레이어를 가져온 뒤 `new short[] { owner.GetNetworkId() }`를 `playerIds`로 전달합니다.

## 입력 [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (VRC에서 제한하지만 U#에서는 실행됨) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`의 값을 `WasButtonDown`과 비교해 버튼을 누르는 순간을 감지합니다(현재 CCK 모듈에서는 `WasPressedThisFrame`이 버튼을 놓을 때도 동작함). |
| VRC 입력 이벤트(`OnInputJump`, `OnInputMoveHorizontal`, ...) | `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` 등의 값을 `Update`에서 읽습니다. |
| `UdonInputEventArgs.floatValue`로 입력 설정 | `CVRInput.SetMovement(...)`로 입력값을 쓰며 월드 스크립트에서만 적용됩니다. |

입력값이 갱신되는 시점과 입력값을 쓸 수 있는 스크립트는 [CVR 입력](api/cvr-input.md)에 나와 있습니다.

## 데이터 저장 [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 지속되는 월드 저장 데이터 | 내장 기능 없음, 외부 서비스를 통해 URL/VRCString을 우회 활용 | `WasmScripting.FileStorage`는 월드 스크립트 전용이며 플레이어가 허용한 뒤 직접 정한 할당량 안에서 사용할 수 있습니다. |
| 플레이어별 데이터 저장 | 내장 기능 없음 | 위 기능에 포함되어 있으며 파일은 각 플레이어의 컴퓨터에 저장되므로 모든 저장 데이터가 플레이어별로 구분됩니다. |
| 세션 내 상태 | `[UdonSynced]` 필드 | 각 클라이언트가 개별적으로 유지하는 일반 필드와 공유에 사용하는 `Networking.SendMessage` |

한 월드 내에서 데이터를 지속적으로 보존할 수 있다는 점은 CVR 저장 기능의 큰 장점입니다. [파일 저장소](file-storage.md)와 [방치형 게임](examples/world/idle.md), [RPG](examples/world/rpg.md) 예제를 참고할 수 있습니다.

## HTTP 및 외부 입출력 [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 웹 요청 | `VRCImageDownloader` / `VRCStringDownloader`, 기능과 허용 도메인이 제한됨 | 현재 게임 빌드에는 스크립트용 HTTP API가 없습니다. `HttpApiAllowed` 및 `HttpAllowedDomains` 월드 권한이 있지만 값만 저장됩니다. [월드 권한](world-permissions.md) 참고 |
| URL에서 텍스처 로드 | `VRCImageDownloader.DownloadImage` | 아직 불가능하므로 텍스처를 월드에 포함해 배포합니다. |
| 원시 소켓 | 사용 불가 | 사용 불가 |

## 언어 기능 [#language-features]

| 기능 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 제네릭(`List<T>`, `Dictionary<K,V>`) | 일부 지원, 내장 제네릭만 가능하며 커스텀 제네릭은 불가 | NativeAOT를 통해 완전히 지원 |
| LINQ | 지원하지 않음 | 완전히 지원 |
| `try` / `catch` / `finally` | 제한되거나 비활성화됨 | 완전히 지원합니다. 게임 오류와 Debug 빌드에 따라 예외 타입이 달라지므로 `Exception`을 포착한 뒤 `e.GetBaseException()`을 읽습니다([스크립트의 예외](errors-and-debugging.md#exceptions-in-your-script) 참고). |
| `async` / `await` | 지원하지 않음 | 컴파일되지만 모든 작업이 단일 스레드에서 실행되므로 병렬 처리는 불가능합니다. |
| 커스텀 클래스(비헤이비어 제외) | 정해진 규칙에 따라 `[System.Serializable]` 사용 | 클래스나 구조체에 `[System.Serializable]` 및 `partial`을 지정합니다. 내부 필드가 모두 직렬화 가능한 타입이어야 하며 하나라도 불가능하면 타입 전체를 건너뜁니다([직렬화](serialization.md#your-own-classes-and-structs) 참고). 클래스에 `[WasmSerialized]`를 붙여도 빌드는 되지만 Unity가 필드를 표시하거나 저장하지 않습니다. |
| 인터페이스 | 지원하지 않음 | 지원 |
| 상속 | `UdonSharpBehaviour`를 직접 상속하는 하위 클래스만 가능(중간 추상 타입 불가) | 중간에 추상 클래스를 포함해 자유롭게 상속 가능 |
| `struct` | 일부 지원 | 읽기 전용 구조체 및 레코드 구조체를 포함해 완전히 지원 |
| 델리게이트 / `Action` / `Func` | 지원하지 않음 | 지원 |
| Unsafe 및 포인터 | 지원하지 않음 | 사용 가능, 포인터는 해당 스크립트 자체의 메모리를 가리킵니다. |
| 리플렉션 | `GetProgramVariable` / `SendCustomEvent`에서만 에뮬레이션 | 기본적으로 비활성화되어 있으며 `enableReflection`을 `CCKWasmProjectDescriptor`에서 설정해 활성화합니다. |
| `Span<T>` / `ReadOnlySpan<T>` | 지원하지 않음 | 완전히 지원, 네트워크 메시지와 파일 내용은 스팬으로 전달됩니다. |

대체로 UdonSharp의 제약에 막히는 코드는 일반 C#으로 작성하면 WASM에서 동작할 가능성이 높습니다. 반대의 경우는 드뭅니다.

## 특성 [#attributes]

| UdonSharp 특성 | 대응하는 CVR WASM 기능 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 대응하는 기능 없음, 메시지를 직접 보내 동기화합니다. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 해당 없음 |
| `[FieldChangeCallback("PropertyName")]` | 필드를 속성으로 감싸고 설정자에서 부수 효과를 처리하도록 직접 작성합니다. |
| `[RecursiveMethod]` | 필요 없음, WASM은 일반 재귀 호출을 지원합니다. |
| `[SerializeField]` | 일반 Unity와 동일하게 동작합니다. private 필드가 Inspector에 표시되며 설정한 값이 스크립트에 전달됩니다. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | 지원하지만 프로젝트 전처리기 기호에 `UNITY_EDITOR_ATTRIBUTES`를 추가하지 않으면 WASM 모듈에서 제거됩니다. [WASM 스크립트용 C# 특성](api/available-attributes.md) 참고 |
| `[ExternallyVisible]` | UnityEvent의 영구 리스너(Button.onClick 등), `CVRInteractable`의 Method Call 액션처럼 게임이 이름으로 호출하는 모든 메서드에 필요합니다. 인수가 없거나 `int`, `float`, `string`, `bool`, `Object` 중 한 타입의 인수를 받는 public 메서드에 붙입니다. 특성이 빠지면 호출해도 아무 동작도 하지 않습니다. 게임은 소수의 내장 애니메이션 이벤트를 제외한 모든 애니메이션 이벤트를 제거하므로 스크립트를 직접 호출할 수 없습니다. 이벤트 이름을 `CustomTrigger`로 설정하고 Animator가 있는 오브젝트에 `CVRInteractable`을 추가한 뒤 Method Call을 실행하는 On Custom Trigger 액션을 연결합니다. 생명 주기 이벤트(`Start`, `Update`, ...)와 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft`, ...)는 이름으로 찾아 호출하며 이 특성이 필요 없습니다. [Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md#externallyvisible-is-required) 참고 |

## 자주 사용하는 포팅 방식 [#common-porting-patterns]

### 수동 동기화 카운터 [#manual-sync-counter]

Udon:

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

CVR(네트워크 ID가 가장 낮은 플레이어 한 명에게 처리 권한 부여):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[네트워크 카운터 예제](examples/06-networked-counter.md)에서 처리 권한을 정하는 방식을 단계별로 설명합니다.

### 플레이어 목록을 이용한 점수판 [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()`는 월드, 프롭, 아바타에서 동작합니다. 계속 유지할 목록이라면 반복해서 조회하는 대신 `OnPlayerJoined` / `OnPlayerLeft` 게임 이벤트에서 갱신합니다.

### Station 및 의자 [#station--chair]

Udon은 Station(`VRCStation`)을 기본으로 제공하지만 CVR은 자체 의자 및 좌석 컴포넌트(CCK의 `CVRSeat`)를 사용하고 UnityEvent로 `WasmBehaviour`에 연결합니다. WASM 스크립트에서는 착석 동작 자체를 처리하지 않고 UnityEvent만 받습니다.

## 포팅이 까다로운 기능 [#things-that-dont-port-cleanly]

| Udon 기능 | CVR 지원 현황 |
| --- | --- |
| Udon의 동기화 보간 | `[UdonSynced(UdonSyncMode.Linear)]`와 `Smooth`는 동기화되는 부동 소수점 값을 보간합니다. CVR에는 대응하는 기능이 없으므로 로컬 시간과 수신한 상태를 기준으로 직접 보간합니다. |
| VRChat의 상호작용 레이어(`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR은 CCK 컴포넌트인 `CVRPointer` / `CVRInteractable`을 사용하며 UnityEvent의 영구 리스너로 연결합니다. |
| Station | CVR 내장 기능 없음, CCK의 좌석 컴포넌트를 사용합니다. |
| VRChat의 Quest 호환 방식 | WASM 스크립트는 플랫폼별 변형 없이 모든 플랫폼에 동일하게 배포됩니다. |
| URL 로드 | CVR에는 아직 스크립트용 HTTP API가 없으며 해당 월드 권한 플래그만 있습니다. 현재는 다운로드하는 데이터를 콘텐츠에 포함하도록 변경합니다. |
| `OnPlayerHeldItemPickupDrop` | 대응하는 기능 없음 |

## Udon에 없는 CVR 기능 [#things-cvr-has-that-udon-doesnt]

| 기능 | 용도 |
| --- | --- |
| `FileStorage` | 월드별 지속적인 데이터 저장 |
| 폭넓은 C# 언어 기능 | 제네릭, LINQ, 비동기 처리, 완전한 예외 처리(try/catch) |
| 세분화된 이벤트 | 모든 Unity 및 CVR 시스템이 실행된 뒤 동작하는 `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` |
| `BufferWriter` / `BufferReader` | 네트워크 메시지를 작은 바이너리 데이터로 패킹 |
| `WorldPermissions` API | 실제 사용자 ID, 파일 저장소 및 할당량 등 플레이어가 월드별로 승인하는 기능 |
| 쓰기 가능한 `CVRInput`(월드 스크립트 전용) | 코드로 로컬 플레이어의 입력 제어 |
| 콘텐츠당 스크립트 모듈 하나(컴포넌트별로 분리되지 않음) | 월드의 비헤이비어가 컴포넌트마다 별도의 프로그램을 사용하지 않고 상태를 직접 공유합니다. |
| 빌드 시 저장되는 Inspector 값 | 리플렉션 없이 Inspector의 필드 값이 스크립트에 전달됩니다. |

## 변환 계층의 실현 가능성 [#is-a-translation-layer-feasible]

UdonSharp 코드를 WASM으로 그대로 변환하는 도구는 런타임 구조가 근본적으로 달라 실용적이지 않습니다. Udon의 GameObject별 소유권은 WASM에 정확히 대응하는 기능이 없으며, 단일 플레이어(최저 네트워크 ID), 프롭을 소환한 플레이어, 분산 피어 투 피어 중 어떤 방식으로 처리 권한을 정하느냐에 따라 대체 구현이 달라집니다. 각 `[UdonSynced]` 필드의 전송 주기, 변경분 또는 스냅샷 전송, 나중에 들어온 플레이어 처리 방식도 설계해야 하므로 변환 도구가 임의로 정할 수 없습니다. 또한 Udon에서 제네릭, LINQ, 예외 처리(try/catch)를 사용할 수 없으므로 Udon 코드는 이런 기능을 사용하지 않으며, 반대 방향으로 포팅하면 코드가 동작하지 않을 위험이 있습니다.

이 문서와 예제를 참고해 직접 포팅하는 방식이 현실적입니다. [예제](/wasm/examples/)는 클릭 카운터, 턴제 게임, 네트워크 상태 관리, 파일 저장소 등 Udon에서 익숙한 구현 방식을 다룹니다. [스크립트 검증기](validator.mdx)는 UdonSharp에서 포팅할 때 자주 생기는 문제를 찾아냅니다. 속성 접근(`player.displayName` 대신 `player.GetUsername()` 사용), 소유권 관련 호출, 바인딩되지 않은 타입 등이 이에 해당합니다.

## 관련 문서 [#related]

[WASM 스크립트 실행 방식](architecture.md)에서는 WASM 런타임의 구조를, [스크립트의 접근 범위](permissions.md)에서는 월드, 프롭, 아바타 스크립트가 호출하거나 접근할 수 있는 대상을 설명합니다. [이벤트](events.md)에는 전체 이벤트 목록과 시그니처가 있으며 [네트워킹](networking.md)에서 메시지를 보내고 받는 방법을 확인할 수 있습니다. [예제](/wasm/examples/)는 게임 플레이에 자주 필요한 기능을 바로 테스트할 수 있는 코드로 제공하며, [노출되지 않은 API](api/not-exposed.md)는 CVR 샌드박스에서 차단하는 기능을 정리합니다.
