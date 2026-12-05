---
title: 네트워킹
description: CVR WASM 스크립트가 다른 플레이어에게 바이트 메시지를 보내는 방법과 게임에서 메시지를 묶어 전송하고 한도를 적용하거나 폐기하는 방식입니다.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

스크립트에서 `Networking.SendMessage`를 호출하면 다른 클라이언트에서 실행 중인 같은 스크립트에 메시지를 보낼 수 있습니다. 다른 모든 플레이어에게 보내거나 플레이어의 네트워크 ID 목록으로 수신자를 지정하세요. 바이트 페이로드가 전송 대기열에 들어가면 CVR이 네트워크 틱마다 VM별 대기열의 메시지를 모드 네트워크 메시지로 묶습니다. VM 하나당 지속 전송 속도는 8 KB/s, 순간 전송 한도는 32 KB, 대기열 용량은 256 KB입니다. 메시지 하나의 페이로드는 8113바이트 미만이어야 합니다.

두 링커에 모두 있는 API이므로 월드, 프롭, 아바타에서 호출할 수 있습니다. 현재 게임 빌드에서는 착용자 클라이언트의 아바타 스크립트가 보낸 메시지가 다른 클라이언트의 같은 아바타 스크립트에 도달하지 않습니다. [메시지 일괄 처리와 전송](#batching-and-flushing)을 참고하세요.

## 게스트 API

게스트에서는 `WasmScripting.Networking`(`WasmScripting.Networking`)을 사용합니다.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

페이로드를 쓰고 읽을 때는 보통 [BufferWriter와 BufferReader](api/buffer-reader-writer.md)를 사용합니다.

## 호스트 임포트

아래 임포트는 모두 `CVR` 모듈에 있으며 `NetworkingBindings`에서 제공합니다. 어느 임포트도 `CheckAccess`를 호출하지 않습니다.

| 임포트 | 시그니처 | 설명 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids`는 `short` 타입의 네트워크 ID 배열입니다. 길이가 0이면 브로드캐스트합니다. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | [전송 용량 한도](#size-budget)를 참고하세요. |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 이 빌드에서는 원시 핸들 `0`을 반환하는 자리표시자입니다. 게스트에 전달되는 `Player` 래퍼는 실제 플레이어를 가리키지 않습니다. 대신 쓸 방법은 [처리 권한을 정하는 방식](#authority-patterns)을 참고하세요. |
| `Networking_get_Ping_1` | `() -> i32` | 게임 서버 연결의 핑을 ms 단위로 반환합니다. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 이 빌드에서는 0을 반환합니다. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 현재 Unix 시간(ms)에서 시작 시각을 뺍니다. 이 빌드에서는 시작 시각이 0이므로 현재 Unix 시간이 그대로 반환됩니다. |

`loopback` 플래그는 게스트 모듈 내부에서 처리하며 호스트로 전달되지 않습니다.

## 전송 모드

전송 모드는 `SendType` 열거형으로 지정합니다.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

호스트는 신뢰 전송과 비신뢰 전송만 구분합니다. `Reliable`에는 신뢰 전송을 사용하고 나머지 두 모드에는 모두 비신뢰 전송을 사용합니다. 랩 완주나 버튼 누름처럼 개별적으로 처리할 이벤트에는 `Reliable`을 사용하세요. 최신 값만 중요하고 자주 바뀌는 상태에는 `Unreliable`을 쓰세요. 비신뢰 전송에서도 순서가 중요하다면 시퀀스 번호를 직접 넣으세요.

## 보내기

`WasmNetworkManager.SendMessage`는 네 가지 경우에 메시지를 오류 없이 폐기합니다. 클라이언트가 현재 전송할 수 없어 `TempNetworkManager.CanSendMessage()`가 false를 반환하는 경우, 헤더 15바이트를 더한 페이로드 크기가 8128바이트를 넘는 경우, VM의 전송 대기열이 262144바이트를 넘게 되는 경우, 또는 수신자 목록을 지정했는데 클라이언트가 아는 원격 플레이어 ID가 하나도 없는 경우입니다.

수신자 목록에서 자기 클라이언트의 ID는 제거됩니다. 수신자가 28명을 넘으면 목록을 나누고 같은 메시지를 여러 개 복제해 대기열에 넣습니다.

## 메시지 일괄 처리와 전송

`FlushMessages`는 Unity 플레이어 루프의 `Initialization` 단계에서 VM마다 다음 작업을 수행합니다.

1. 전송 바이트 카운터를 초당 8192바이트씩 줄입니다.
2. 이전 전송 시점에서 `1 / MetaPort.SystemTickRate`초가 지난 뒤에 다음 전송을 처리합니다.
3. 클라이언트가 전송할 수 없으면 대기열을 모두 비웁니다.
4. 대기열에서 전송 신뢰성과 수신자가 같고 서로 이어지는 메시지를 찾아 한 묶음으로 만듭니다. 묶음은 최대 8128바이트이며 묶음 헤더 11바이트와 메시지당 4바이트를 포함합니다.
5. 묶음을 보내면 카운터에 반영되는 바이트 수가 32768을 넘는 경우 전송을 보류하고 이번 틱의 처리를 마칩니다.

각 묶음에는 VM의 `NetworkId`가 들어가며, 다른 클라이언트에서는 ID가 같은 VM에만 전달됩니다. 이 ID는 콘텐츠 루트 오브젝트 이름의 해시입니다(`ABI_RC.Systems.WasmScripting.WasmScriptingBridge`, `Assembly-CSharp.dll`). 월드와 프롭은 모든 클라이언트에서 루트 이름이 같으므로 각 클라이언트의 복사본끼리 ID가 일치합니다.

현재 게임 빌드에서는 아바타 복사본의 ID가 클라이언트에 따라 다릅니다. 아바타의 루트는 아바타가 속한 플레이어 오브젝트입니다. 다른 클라이언트에서는 이 오브젝트 이름이 착용자의 사용자 ID이지만, 착용자 자신의 클라이언트에서는 `_PLAYERLOCAL`입니다. 아바타가 로드될 때는 태그가 이미 `Player`에서 `LocalPlayer`로 바뀌어 있어 사용자 ID를 쓰는 분기로 들어가지 않습니다. 그래서 착용자 쪽 복사본의 ID가 다른 모든 복사본과 달라집니다. 착용자의 아바타가 보낸 메시지는 다른 클라이언트에서 폐기되거나 수신자 자신의 아바타 스크립트가 있는 경우 그쪽으로 전달됩니다. 착용자 쪽 복사본을 수신 대상으로 보낸 메시지는 도착하지 않습니다. 아바타를 보는 두 사람의 클라이언트에서는 복사본의 ID가 서로 같아 메시지를 주고받을 수 있습니다. 아바타에 네트워크로 동작하는 로직이 필요하면 [액세서리 토글](/wasm/examples/avatar/accessory-toggle/) 예제처럼 부착한 프롭에 넣으세요.

## 받기

수신 클라이언트에서 게임은 `NetworkId`로 VM을 찾고 송신자에 해당하는 `Player`를 확인한 뒤, 메시지마다 게스트 익스포트 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`를 한 번씩 호출합니다. 이 익스포트는 게스트에서 `Networking.OnReceiveMessage` 이벤트를 발생시킵니다.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

수신 클라이언트가 아직 알지 못하는 플레이어가 보낸 메시지는 무시합니다.

## 전송 용량 한도

`WasmNetworkManager`의 상수는 다음과 같습니다.

| 상수 | 값 | 의미 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM당 초당 지속 전송 한도 |
| `MaxBytesSendSpike` | 32768 | 전송 바이트 카운터에 적용하는 순간 전송 한도 |
| `MaxBytesQueued` | 262144 | VM당 대기열 용량 한도 |
| `MaxBatchBytes` | 8128 | 메시지 묶음의 최대 크기. 메시지 하나의 최대 페이로드는 8113바이트입니다. |

`WillMessageBeDropped(size)`는 대기열이 넘치거나 `size + 15 > 8128`이면 true를 반환합니다. 순간 전송 한도에 쓰는 카운터는 이 함수에서 확인하지 않습니다. 그 한도를 확인하려면 `NetworkCloggedPercentage()`를 사용하고, 값이 높은 동안에는 전송을 줄이세요. 반환값의 상한이 1로 고정되어 있지 않아 1을 넘을 수 있습니다.

자주 보내는 메시지는 작게 유지하고 비신뢰 전송을 사용하세요. 약 8 KB를 넘는 데이터는 수신자가 다시 조립할 수 있도록 식별 정보를 붙여 여러 조각으로 나누세요. `NetworkCloggedPercentage()`가 오르는 동안에는 꼭 필요하지 않은 갱신을 건너뛰세요.

## 수신자 지정

수신자는 `short` 타입의 네트워크 ID로 지정합니다. ID를 얻으려면 `Player.GetNetworkId()`를, 플레이어 목록을 얻으려면 `Player.GetAllPlayers()` 또는 `Player.GetRemotePlayers()`를 호출하세요. ID 목록이 비어 있거나 null이면 인스턴스의 다른 모든 플레이어에게 브로드캐스트합니다. 송신자가 자기 메시지를 받으려면 `loopback: true`를 넘기세요.

## 처리 권한을 정하는 방식

가장 간단한 방식은 처리 권한을 가진 플레이어 한 명만 공유 상태를 쓰고 나머지는 읽기만 하는 것입니다. 월드에서는 인스턴스 소유자가 이 역할에 자연스럽게 들어맞지만, 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 자리표시자입니다. `WasmScripting.NetworkingBindings`(`Assembly-CSharp.dll`)의 호스트 함수가 원시 핸들 `0`을 반환하므로 게스트가 받는 `Player` 래퍼는 실제 플레이어를 가리키지 않습니다. 따라서 어느 클라이언트에서도 `GetInstanceOwner() == LocalPlayer.PlayerObject`는 true가 되지 않습니다. `OnInstanceOwnerChange`는 소유자가 바뀔 때만 발생하므로 그 전에 누가 소유자인지 스크립트에서 알 수 없습니다.

각 클라이언트가 같은 기준으로 처리 권한을 가진 플레이어를 고르면 됩니다. `Player.GetAllPlayers()`에는 원격 플레이어와 로컬 플레이어가 모두 들어 있습니다. 네트워크 ID는 서버에서 할당하므로 클라이언트마다 같은 값을 봅니다. 네트워크 ID가 가장 작은 플레이어를 선택하면 메시지를 보내지 않고도 모든 클라이언트가 같은 플레이어를 고를 수 있습니다.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

로컬에서 값을 쓸 때마다 `IsAuthority()`를 확인하고, 받는 쪽에서는 `sender == GetAuthority()`일 때만 상태를 반영하세요. `OnPlayerJoined`에서는 처리 권한을 가진 플레이어가 새로 들어온 플레이어에게 현재 상태를 보냅니다. `OnPlayerLeft`가 실행되는 시점에는 나가는 플레이어가 아직 `GetAllPlayers()`의 목록에 남아 있을 수 있으니 이 플레이어를 `ignore`로 넘기세요. 나간 플레이어에게 처리 권한이 있었다면 다음으로 ID가 작은 플레이어가 즉시 검사를 통과합니다. 그 플레이어가 자신이 가진 상태를 다시 브로드캐스트하면 모두가 같은 상태를 유지할 수 있습니다. `GetAllPlayers()`가 반환하는 순서는 클라이언트마다 다릅니다. 팀이나 차례 순서 같은 역할은 목록에서의 위치를 기준으로 정하지 말고 네트워크 ID로 정렬하거나 비교하세요. [네트워크 카운터](examples/06-networked-counter.md), [턴제 게임](examples/world/turn-based.md), [네트워크 RPG](examples/world/networked-rpg.md) 예제에서 이 방식을 적용한 전체 코드를 볼 수 있습니다.

프롭에서는 프롭을 소환한 플레이어를 소유자로 삼으면 됩니다. 보내는 쪽에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 확인하고, 받는 쪽에서는 송신자를 `Prop.GetCurrentProp().GetSpawner()`와 비교하세요.

두 번째 방식은 각 플레이어가 자기 상태만 쓰게 하는 것입니다. 전송 비용은 적지만 메시지 도착 순서에 따라 결과가 달라질 수 있으니 타임스탬프나 시퀀스 번호를 넣으세요. 세 번째 방식은 개별 동작을 신뢰 전송으로 보내고 각 클라이언트가 받은 동작을 직접 적용하는 것입니다.

어느 방식을 쓰든 프롭이나 아바타 스크립트는 그 콘텐츠를 로드한 모든 클라이언트에서 실행됩니다. 프롭을 소환한 플레이어만 전송해야 한다면 프롭에서 `WasmUtils.GetOwnerContext()`를 확인하세요. 현재 게임 빌드에서는 아바타에서 이 호출이 `None`을 반환하므로 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 비교하세요.

## 프롭

현재 게임 빌드에서는 프롭도 월드와 같은 네트워킹 처리 과정을 따릅니다. 프롭 VM과 월드 VM은 같은 `WasmScripting.WasmNetworkManager` 코드와 상수를 사용합니다. 임포트에서 접근 검사를 하지 않으므로 프롭을 소환한 플레이어 쪽 복사본과 프롭을 보는 플레이어 쪽 복사본이 모두 메시지를 보낼 수 있습니다.

| 질문 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| 전송 용량 한도 | VM별로 적용하므로 로드된 프롭 인스턴스마다 초당 8192바이트를 지속 전송할 수 있습니다. 순간 전송 한도는 32768바이트, 대기열 용량은 262144바이트, 메시지당 최대 크기는 8113바이트입니다. |
| 누가 받나요? | 다른 클라이언트에 있는 같은 프롭 인스턴스의 복사본이 받습니다. 메시지 묶음에는 콘텐츠 루트 이름의 해시인 VM의 `NetworkId`가 들어갑니다. |
| 나중에 들어온 플레이어 | 이전 메시지는 다시 전송되지 않습니다. 호스트가 기록을 보관하지 않으므로 늦게 로드된 복사본은 로드 이후에 보낸 메시지만 받습니다. `Start`에서 프롭을 소환한 플레이어에게 상태를 요청하세요. |
| 프롭 이동 | 게임 자체의 프롭 동기화는 별도 시스템입니다. `WasmNetworkManager`를 거치지 않고 이 전송 용량 한도도 사용하지 않습니다. 스크립트만으로 루트를 움직였을 때 동기화되는지는 확인되지 않았습니다. 제작자들은 프롭을 소환한 플레이어 쪽에서 프롭의 `CVRParameterStream`도 실행할 때 동기화된다고 보고했으니, 이 동작에 의존하기 전에 테스트하세요. |
| 오류 없이 메시지가 폐기되는 경우 | 클라이언트가 전송할 수 없거나, 메시지가 8113바이트를 넘거나, 대기열이 262144바이트를 넘게 되거나, 수신자 목록에 자기 ID와 알 수 없는 ID만 있으면 `SendMessage`는 오류 없이 반환합니다. 연결이 끊기면 대기열을 비웁니다. |

모든 복사본이 메시지를 보낼 수 있으므로 처리 권한이 필요한 메시지는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`일 때만 보내고, 수신 쪽에서는 송신자를 `Prop.GetCurrentProp().GetSpawner()`와 비교하세요. [주사위 굴리기](examples/prop/dice-roller.md) 예제에는 두 검사 모두 들어 있습니다.

## 소스

| 소스 | 내용 |
| --- | --- |
| `NetworkingBindings` | 호스트 임포트 |
| `WasmNetworkManager` | 대기열, 일괄 처리, 전송 용량 한도, 수신 처리 과정 |
| `SendType` | 전송 모드 |
| `WasmScripting.Networking` | 게스트 API |

## 관련 문서

[BufferWriter와 BufferReader](api/buffer-reader-writer.md)에서 페이로드를 구성하는 방법을 확인하세요. [이벤트](events.md)에는 처리 권한 인계에 사용하는 `OnPlayerJoined`와 `OnPlayerLeft`가 나와 있고, [제한](limits.md)에는 각종 한도가 한곳에 정리되어 있습니다.
