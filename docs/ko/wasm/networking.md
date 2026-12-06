---
title: 네트워킹
description: CVR WASM 스크립트에서 다른 플레이어에게 바이트 데이터를 보내는 방법과 게임이 메시지를 묶는 방식, 전송 한도와 폐기 조건을 설명합니다.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

스크립트는 `Networking.SendMessage`로 다른 클라이언트에서 실행 중인 같은 스크립트에 메시지를 보냅니다. 다른 모든 플레이어에게 보내거나 네트워크 ID 목록으로 수신자를 지정하면 바이트 페이로드가 대기열에 들어가고, CVR은 네트워크 틱마다 각 VM에 쌓인 데이터를 모드 네트워크 메시지로 묶습니다. VM당 지속 전송 한도는 8 KB/s, 순간 전송 한도는 32 KB, 대기열 용량은 256 KB이며, 메시지 하나의 페이로드는 8113바이트 미만이어야 합니다.

두 링커 모두 이 API를 제공하므로 월드, 프롭, 아바타에서 호출할 수 있습니다. 다만 현재 게임 빌드에서는 아바타 착용자 쪽 스크립트가 보낸 메시지가 다른 클라이언트의 같은 아바타 스크립트에 전달되지 않습니다. 그 이유는 [메시지 묶음과 전송](#batching-and-flushing)에 나와 있습니다.

## 게스트 API [#guest-api]

`WasmScripting.Networking`은 게스트에서 메시지를 주고받는 API입니다. 다음은 `WasmScripting.Networking`의 공개 멤버 선언입니다.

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

메시지에 담을 페이로드를 구성하고 읽을 때는 보통 [BufferWriter와 BufferReader](api/buffer-reader-writer.md)를 사용합니다.

## 호스트 임포트 [#host-imports]

아래 임포트는 모두 `CVR` 모듈에 속하며 `NetworkingBindings`에서 제공합니다. 이 함수들은 `CheckAccess`를 호출하지 않습니다.

| 임포트 | 시그니처 | 설명 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids`는 네트워크 ID를 담은 `short` 배열이며, 배열 길이가 0이면 브로드캐스트합니다. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | 반환 조건은 [전송 용량 한도](#size-budget)에 나와 있습니다. |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 이 빌드에서는 원시 핸들 `0`을 돌려주는 자리표시자이므로, 게스트가 받는 `Player` 래퍼는 실제 플레이어를 가리키지 않습니다. 대체 방법은 [처리 권한을 정하는 방식](#authority-patterns)에 나와 있습니다. |
| `Networking_get_Ping_1` | `() -> i32` | 게임 서버 연결에서 측정한 핑을 ms 단위로 반환합니다. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 현재 빌드의 반환값은 0입니다. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 현재 Unix 시간(ms)에서 서버 시작 시각을 뺀 값을 반환합니다. 이 빌드에서는 시작 시각이 0이라 현재 Unix 시간이 그대로 나옵니다. |

`loopback` 플래그는 게스트 모듈 내부에서 처리하며 호스트로 전달되지 않습니다.
게스트 모듈이 `loopback` 플래그를 자체적으로 처리하므로 호스트에는 이 값이 전달되지 않습니다.

## 전송 모드 [#delivery-modes]

전송 모드에 사용할 수 있는 값은 `SendType` 열거형에 정의되어 있습니다.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

호스트는 신뢰 전송과 비신뢰 전송만 구분하므로 `Reliable`만 신뢰 전송으로 처리하고 나머지 두 모드에는 비신뢰 전송을 사용합니다. 랩 완주나 버튼 입력처럼 한 건씩 처리해야 하는 이벤트에는 `Reliable`을, 자주 바뀌어 최신 값만 필요한 상태에는 `Unreliable`을 사용합니다. 비신뢰 전송에서 데이터 순서가 중요하면 메시지에 시퀀스 번호를 직접 넣습니다.

## 메시지 전송 [#sending]

`WasmNetworkManager.SendMessage`는 `TempNetworkManager.CanSendMessage()`의 반환값이 false여서 클라이언트가 당장 보낼 수 없거나, 헤더 15바이트를 포함한 메시지가 8128바이트를 넘거나, 메시지를 추가하면 VM의 전송 대기열이 262144바이트를 넘을 때 별도 알림 없이 메시지를 폐기합니다. 수신자 목록을 지정했지만 송신 클라이언트가 인식하는 원격 플레이어 ID가 하나도 없을 때도 메시지를 폐기합니다.

송신 클라이언트의 ID는 수신자 목록에서 제외하며, 수신자가 28명을 넘으면 목록을 나눠 같은 메시지를 여러 건으로 대기열에 넣습니다.

## 메시지 묶음과 전송 [#batching-and-flushing]

`FlushMessages`는 Unity 플레이어 루프의 `Initialization` 단계에서 각 VM의 전송 대기열을 다음 순서로 처리합니다.

1. 전송 바이트 카운터에서 초당 8192바이트를 뺍니다.
2. 직전 전송 처리 시점으로부터 `1 / MetaPort.SystemTickRate`초가 지날 때까지 기다립니다.
3. 클라이언트가 메시지를 보낼 수 없는 상태면 대기열 전체를 비웁니다.
4. 대기열에서 연달아 놓인 메시지의 신뢰 전송 여부와 수신자가 같으면 한 묶음으로 합칩니다. 이때 묶음 헤더 11바이트와 메시지당 4바이트를 포함해 8128바이트까지만 묶습니다.
5. 묶음을 보낼 때 카운터에 합산되는 바이트 수가 32768을 넘으면 전송을 보류하고 그 틱의 처리를 끝냅니다.

게임은 각 메시지 묶음에 VM의 `NetworkId`를 넣고, 다른 클라이언트에서는 같은 ID를 가진 VM에만 묶음을 전달합니다. 이 ID는 `ABI_RC.Systems.WasmScripting.WasmScriptingBridge`(`Assembly-CSharp.dll`)에서 콘텐츠 루트 오브젝트 이름을 해시해 구합니다. 월드와 프롭은 클라이언트가 달라도 루트 오브젝트 이름이 같아 각 복사본의 ID가 일치합니다.

현재 게임 빌드에서 아바타의 메시지 전달이 헷갈리기 쉬운 이유는 착용자 쪽 복사본만 ID가 다르기 때문입니다. 아바타는 자신이 속한 플레이어 오브젝트를 루트로 삼는데, 다른 클라이언트에서는 루트 이름이 착용자의 사용자 ID인 반면 착용자 클라이언트에서는 `_PLAYERLOCAL`입니다. 아바타가 로드될 때는 태그도 이미 `Player`에서 `LocalPlayer`로 바뀐 상태이므로, 착용자 쪽에서는 사용자 ID를 쓰는 코드가 실행되지 않습니다. 이 때문에 착용자 쪽 ID는 나머지 복사본의 ID와 모두 다릅니다. 착용자의 아바타가 보낸 메시지는 다른 클라이언트가 폐기하거나 수신자 본인의 아바타 스크립트가 있을 때 그쪽에 전달하며, 착용자 쪽 복사본을 대상으로 보낸 메시지는 도착하지 않습니다. 반면 같은 아바타를 보는 두 플레이어의 클라이언트에서는 복사본의 ID가 같아 서로 메시지를 주고받을 수 있습니다. 아바타에 네트워킹이 필요하면 [액세서리 토글](/wasm/examples/avatar/accessory-toggle/) 예제처럼 관련 로직을 아바타에 부착한 프롭에 둡니다.

## 메시지 수신 [#receiving]

메시지를 받은 클라이언트에서 게임은 `NetworkId`가 일치하는 VM과 송신자에 해당하는 `Player`를 찾은 뒤, 메시지마다 게스트 익스포트 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`를 한 번 호출합니다. 이 호출로 게스트의 `Networking.OnReceiveMessage` 이벤트가 발생합니다.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

송신자가 수신 클라이언트에 아직 알려지지 않은 플레이어라면 게임은 해당 메시지를 무시합니다.

## 전송 용량 한도 [#size-budget]

`WasmNetworkManager`는 아래 상수로 전송량과 메시지 크기를 제한합니다.

| 상수 | 값 | 의미 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM 하나가 지속적으로 보낼 수 있는 초당 바이트 수 |
| `MaxBytesSendSpike` | 32768 | 순간 전송 한도에 해당하는 전송 바이트 카운터의 상한 |
| `MaxBytesQueued` | 262144 | VM 하나의 전송 대기열에 담을 수 있는 최대 바이트 수 |
| `MaxBatchBytes` | 8128 | 메시지 묶음의 최대 크기이며, 단일 메시지의 페이로드는 최대 8113바이트입니다. |

`WillMessageBeDropped(size)`는 메시지를 대기열에 넣으면 용량 한도를 넘거나 `size + 15 > 8128`이면 true를 반환합니다. 이 함수는 순간 전송 한도에 쓰이는 카운터를 확인하지 않으므로, 해당 한도에 얼마나 가까운지는 `NetworkCloggedPercentage()`로 확인하고 값이 높은 동안에는 전송을 줄입니다. 이 값은 1로 제한되지 않아 1을 넘을 수 있습니다.

자주 보내는 메시지는 크기를 줄여 비신뢰 전송으로 보내고, 약 8 KB를 넘는 데이터는 조각마다 식별 정보를 붙여 수신 측에서 다시 조립할 수 있게 나눕니다. `NetworkCloggedPercentage()`가 오르는 동안에는 필수 갱신만 보냅니다.

## 수신자 지정 [#addressing]

수신자를 지정할 때는 `short` 타입의 네트워크 ID를 사용합니다. 각 플레이어의 ID는 `Player.GetNetworkId()`로 가져오며, 플레이어 목록은 `Player.GetAllPlayers()` 또는 `Player.GetRemotePlayers()`로 구합니다. ID 목록이 비어 있거나 null이면 인스턴스에 있는 다른 모든 플레이어에게 브로드캐스트하며, 송신자는 `loopback: true`를 넘긴 경우에만 자신이 보낸 메시지를 받습니다.

## 처리 권한을 정하는 방식 [#authority-patterns]

가장 간단한 방식은 한 플레이어에게만 공유 상태를 변경할 권한을 주고 나머지는 그 상태를 읽기만 하도록 하는 것입니다. 월드에서는 인스턴스 소유자가 이 역할에 적합하지만, 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 자리표시자입니다. `WasmScripting.NetworkingBindings`의 호스트 함수(`Assembly-CSharp.dll`)가 원시 핸들 `0`을 돌려주기 때문에 게스트가 받는 `Player` 래퍼는 실제 플레이어를 가리키지 않으며, 어느 클라이언트에서도 `GetInstanceOwner() == LocalPlayer.PlayerObject`가 true가 되지 않습니다. `OnInstanceOwnerChange`도 소유자가 바뀔 때만 발생하므로 그 전에는 스크립트에서 소유자를 알아낼 수 없습니다.

각 클라이언트가 같은 기준을 적용해 처리 권한을 맡을 플레이어를 직접 고를 수 있습니다. `Player.GetAllPlayers()`는 원격 플레이어와 로컬 플레이어를 모두 반환하며, 네트워크 ID는 서버가 할당하므로 모든 클라이언트에서 값이 같습니다. 네트워크 ID가 가장 작은 플레이어를 고르면 메시지를 한 건도 보내지 않고 모든 클라이언트에서 같은 결과를 얻습니다.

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

로컬에서 상태를 변경할 때마다 `IsAuthority()`로 처리 권한을 확인하고, 수신 측에서는 `sender == GetAuthority()`일 때만 받은 상태를 반영합니다. `OnPlayerJoined`에서는 처리 권한을 가진 플레이어가 새로 들어온 플레이어에게 현재 상태를 보냅니다. `OnPlayerLeft`가 실행될 때는 나가는 플레이어가 아직 `GetAllPlayers()`의 반환 목록에 남아 있을 수 있으므로, 해당 플레이어를 `ignore`로 넘겨 후보에서 제외합니다. 나간 플레이어에게 처리 권한이 있었다면 ID가 그다음으로 작은 플레이어가 즉시 검사를 통과해 자신이 가진 상태를 다시 브로드캐스트하므로 모두가 같은 상태를 유지할 수 있습니다. `GetAllPlayers()`가 반환하는 순서는 클라이언트마다 다르므로 팀이나 진행 순서는 목록 내 위치로 정하지 않고 네트워크 ID를 정렬하거나 비교해 정합니다. [네트워크 카운터](examples/06-networked-counter.md), [턴제 게임](examples/world/turn-based.md), [네트워크 RPG](examples/world/networked-rpg.md) 예제에서 이 방식을 적용한 전체 코드를 볼 수 있습니다.

프롭에서는 소환한 플레이어가 소유자이므로 별도로 처리 권한을 맡을 플레이어를 고를 필요가 없습니다. 송신 측에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`로 소유권을 확인하고, 수신 측에서는 송신자를 `Prop.GetCurrentProp().GetSpawner()`의 반환값과 비교합니다.

두 번째 방식에서는 플레이어마다 자신의 상태만 변경합니다. 비용은 적게 들지만 갱신 순서에 따라 결과가 달라질 수 있으므로 메시지에 타임스탬프나 시퀀스 번호를 넣습니다. 세 번째 방식에서는 개별 동작을 신뢰 전송으로 보내고, 각 클라이언트가 받은 동작을 직접 적용합니다.

어느 방식을 선택하든 프롭과 아바타의 스크립트는 해당 콘텐츠를 로드한 모든 클라이언트에서 실행됩니다. 프롭을 소환한 플레이어만 메시지를 보내야 한다면 `WasmUtils.GetOwnerContext()`의 반환값을 확인합니다. 현재 게임 빌드에서 아바타 스크립트로 이 함수를 호출하면 `None`이 반환되므로, 착용자 여부는 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 비교해 확인합니다.

## 프롭 [#props]

현재 게임 빌드에서 프롭 VM은 월드 VM과 같은 `WasmScripting.WasmNetworkManager` 코드와 상수를 사용합니다. 네트워킹 임포트에 접근 검사가 없으므로 프롭을 소환한 플레이어와 프롭을 보는 다른 플레이어의 클라이언트에서 모두 메시지를 보낼 수 있습니다.

| 항목 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| 전송 용량 한도 | 한도는 VM별로 적용되므로 로드된 프롭 인스턴스마다 초당 8192바이트까지 지속적으로 보낼 수 있습니다. 순간 전송 한도는 32768바이트, 대기열 용량은 262144바이트, 메시지당 최대 크기는 8113바이트입니다. |
| 수신 대상 | 메시지 묶음에는 콘텐츠 루트 이름을 해시한 VM의 `NetworkId`가 들어가며, 다른 클라이언트에서 같은 프롭 인스턴스의 복사본이 메시지를 받습니다. |
| 나중에 들어온 플레이어 | 호스트는 메시지 기록을 보관하거나 이전 메시지를 다시 보내지 않으므로, 나중에 로드된 복사본은 로드 이후에 보낸 메시지만 받습니다. 현재 상태는 `Start`에서 프롭을 소환한 플레이어에게 요청합니다. |
| 프롭 이동 | 게임 자체의 프롭 동기화는 별도 시스템이므로 `WasmNetworkManager`를 거치지 않으며 이 전송 한도도 적용되지 않습니다. 스크립트만으로 프롭 루트를 움직였을 때 게임이 그 움직임을 동기화하는지는 확인되지 않았습니다. 제작자들은 프롭을 소환한 플레이어의 클라이언트에서 프롭의 `CVRParameterStream`도 실행하면 동기화된다고 보고했으므로, 이 동작에 의존하기 전에 테스트합니다. |
| 알림 없는 메시지 폐기 | 클라이언트가 전송할 수 없거나, 메시지가 8113바이트를 넘거나, 메시지를 추가하면 대기열이 262144바이트를 넘거나, 수신자 목록에 송신자 본인의 ID나 알 수 없는 ID만 있으면 `SendMessage`는 오류 없이 반환합니다. 연결이 끊기면 게임은 대기열을 비웁니다. |

프롭의 어느 복사본에서든 메시지를 보낼 수 있으므로, 처리 권한이 필요한 메시지는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`일 때만 보냅니다. 수신 측에서는 송신자를 `Prop.GetCurrentProp().GetSpawner()`의 반환값과 비교합니다. [주사위 굴리기](examples/prop/dice-roller.md) 예제는 두 검사를 모두 사용합니다.

## 소스 [#source]

| 소스 | 내용 |
| --- | --- |
| `NetworkingBindings` | 호스트 임포트 |
| `WasmNetworkManager` | 전송 대기열, 메시지 묶음, 전송 용량 한도, 수신 처리 |
| `SendType` | 전송 모드 |
| `WasmScripting.Networking` | 게스트 API |

## 관련 문서 [#related]

[BufferWriter와 BufferReader](api/buffer-reader-writer.md)는 페이로드를 구성하는 방법을 설명합니다. 처리 권한을 인계할 때 쓰는 `OnPlayerJoined`와 `OnPlayerLeft`는 [이벤트](events.md)에 나오며, 각종 한도는 [제한](limits.md)에 모아 두었습니다.
