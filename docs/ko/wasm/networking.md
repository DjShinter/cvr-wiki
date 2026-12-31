---
title: 네트워킹
description: "ChilloutVR WASM 스크립트의 클라이언트 간 바이트 메시지 전송: 신뢰 및 비신뢰 전송, 제한, 처리 권한, 나중에 들어온 플레이어."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

인스턴스의 각 플레이어는 스크립트의 복사본을 따로 실행하므로 스크립트에서 변경한 내용은 자동으로 공유되지 않습니다. `Networking.SendMessage`는 로컬 복사본에서 다른 플레이어의 클라이언트에 있는 같은 스크립트로 바이트를 보내고, `Networking.OnReceiveMessage`는 다른 복사본이 보낸 데이터를 로컬 복사본에 전달합니다. 어떤 데이터를 보낼지, 각 상태의 변경 권한을 누구에게 줄지, 나중에 들어온 플레이어에게 어떻게 현재 상태를 전달할지는 직접 정합니다. 월드, 프롭, 아바타에서 같은 방식으로 사용할 수 있고 별도 권한도 필요 없지만, 아바타에는 [아바타 스크립트](#avatar-scripts)에 설명된 예외 사항이 있습니다.

## API [#the-api]

게임에서는 `CVR.Networking`의 정적 멤버로 제공하며 `SendType`도 `CVR` 네임스페이스에 있습니다. Unity가 스크립트를 컴파일할 때 참조하는 CCK의 API에서는 둘 다 `WasmScripting`에 속하므로 네트워킹을 사용하는 스크립트의 맨 위에 `using CVR;`와 `using WasmScripting;`를 넣고, 코드에서 멤버나 타입 이름 앞에 네임스페이스를 직접 명시하지 않습니다.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| 멤버 | 동작 |
| --- | --- |
| `SendMessage` | 다른 복사본에 보낼 바이트를 대기열에 넣습니다. `BufferWriter` 오버로드는 현재까지 작성한 내용을 전송합니다. 반환값이 없으며 메시지가 폐기되어도 예외가 발생하지 않습니다. |
| `OnReceiveMessage` | 메시지를 받을 때마다 송신 플레이어와 함께 한 번 호출됩니다. |
| `WillMessageBeDropped(size)` | 반환값이 `true`이면 `size`바이트인 메시지가 너무 크거나 지금 추가할 경우 대기열 용량을 초과한다는 뜻입니다. |
| `NetworkCloggedPercentage()` | 순간 전송 한도를 사용한 비율로, 0에서 1 사이의 값을 반환합니다. |
| `Ping` | 로컬 클라이언트에서 게임 서버까지의 핑(ms) |
| `GetServerStartTime()` | 현재 게임 빌드에서는 0을 반환합니다. |
| `GetServerUptime()` | 현재 게임 빌드에서는 각 플레이어의 로컬 시계를 기준으로 현재 Unix 시간을 밀리초 단위로 반환하므로 공통 시각으로 사용할 수 없습니다. |
| `GetInstanceOwner()` | 현재 게임 빌드에서는 자리표시자이며 실제 플레이어를 가리키지 않는 오브젝트를 반환합니다. [처리 권한을 정하는 방식](#authority-patterns)을 참고합니다. |

페이로드를 구성하고 읽을 때는 [BufferWriter와 BufferReader](api/buffer-reader-writer.md)를 사용합니다. `BufferWriter.Position`은 작성한 바이트 수이며, `Length`는 내부 버퍼의 크기로 보통 그보다 큽니다. 메시지 크기는 `Position`으로 확인합니다.

## 메시지 송수신 [#sending-and-receiving]

`Start`에서 이벤트를 구독하고 `OnDestroy`에서 구독을 해제합니다. 수신 측에서 뒤따르는 데이터의 종류를 알아볼 수 있도록 모든 메시지의 첫 바이트에 태그를 넣습니다.

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage`는 콘텐츠 전체에서 공유하는 하나의 채널입니다. 월드에서 이벤트를 구독한 모든 비헤이비어는 해당 월드에 도착하는 모든 메시지를 받으므로 태그 바이트로 메시지를 구분해야 합니다. 프롭과 아바타는 월드와 별개로 각자의 채널을 사용합니다.

`message` 스팬은 핸들러가 반환할 때 내부 메모리가 해제되므로 핸들러가 실행되는 동안에만 유효합니다. 필요한 데이터를 바로 읽거나 `message.ToArray()`로 복사본을 보관합니다. 핸들러에서 예외가 발생하면 게임은 예외를 잡아 로그에 남기고 해당 메시지를 받을 나머지 핸들러를 건너뜁니다. 로컬 클라이언트가 아직 인식하지 못한 플레이어의 메시지는 스크립트로 전달되기 전에 폐기됩니다.

## 메시지 수신 대상 [#who-receives-a-message]

메시지는 인스턴스에 있는 다른 클라이언트의 같은 콘텐츠로 전달됩니다. 월드라면 월드 스크립트로, 프롭이라면 해당 소환 인스턴스의 복사본으로 전달됩니다. 같은 프롭을 두 번 소환해도 각각 별개의 인스턴스이므로 서로의 메시지를 받지 않습니다.

| `playerIds` | 수신 대상 |
| --- | --- |
| `null` 또는 빈 배열 | 인스턴스에서 콘텐츠를 로드하고 해당 스크립트를 실행 중인 다른 모든 플레이어 |
| `Player.GetNetworkId()`로 얻은 네트워크 ID | 지정한 플레이어만 받습니다. 먼저 송신자 본인의 ID와 인스턴스에 없는 플레이어의 ID를 제외하고, 남은 ID가 없으면 메시지를 폐기합니다. ID가 28개를 넘으면 메시지를 여러 건으로 나눠 보내며 각 메시지가 전송 한도에 포함됩니다. |

Scripts 콘텐츠 필터로 아바타 또는 프롭 스크립트가 제거된 클라이언트에는 메시지를 전달할 복사본이 없으므로 아무것도 수신하지 않습니다([스크립트 실행 대상](runtime-lifecycle.md#who-runs-your-code) 참고). 스크립트 없이도 프롭이나 아바타의 외형과 기능에 큰 문제가 없도록 제작합니다.

`loopback: true`를 전달해야 로컬 복사본도 메시지를 받습니다. 루프백은 `SendMessage` 내부에서 `LocalPlayer.PlayerObject`를 송신자로 지정해 즉시 핸들러를 호출합니다. 다른 모든 수신자에게 보낼 메시지가 폐기되는 경우에도 루프백은 실행됩니다.

## 신뢰 전송과 비신뢰 전송 [#reliable-or-unreliable]

| `SendType` | 현재 게임 빌드의 전송 방식 |
| --- | --- |
| `Reliable` | 게임의 신뢰 전송 방식입니다. 버튼 입력, 라운드 결과, 새로 들어온 플레이어에게 전달할 상태처럼 반드시 도착해야 하는 이벤트나 상태에 사용합니다. |
| `Unreliable` | 비신뢰 전송으로 메시지가 유실될 수 있습니다. 초당 여러 번 전송하는 위치 정보처럼 새 값이 이전 값을 대체하는 잦은 갱신에 사용합니다. |
| `UnreliableSequenced` | `Unreliable`과 완전히 같은 방식으로 전송하며 게임에서 순서를 관리하지 않습니다. |

비신뢰 전송에서 데이터 순서가 중요하다면 각 메시지에 카운터를 넣고, 이미 받은 값보다 오래된 메시지는 무시합니다.

## 크기와 전송 속도 제한 [#size-and-rate-limits]

로드된 콘텐츠의 각 복사본에 전송 한도가 적용되므로 월드, 소환된 각 프롭, 각 아바타가 별도의 한도를 갖습니다.

| 제한 항목 | 값 | 초과 시 동작 |
| --- | --- | --- |
| 메시지 크기 | 페이로드 8113바이트 | `SendMessage` 호출 시 메시지가 폐기되며 오류나 로그 줄이 나타나지 않습니다. |
| 지속 전송 속도 | 초당 8 KB | 다시 전송할 여유가 생길 때까지 메시지가 대기열에서 대기합니다. |
| 순간 전송 한도 | 32 KB | 마찬가지로 전송 가능 용량이 보충될 때까지 전송을 멈춥니다. |
| 대기열 용량 | 256 KB | `SendMessage` 호출 시 새 메시지가 별도 알림 없이 폐기됩니다. |

대기 중인 메시지는 순서대로 전송되므로 잦은 갱신 메시지가 밀려 있으면 그 뒤에 대기열에 추가한 신뢰 전송 이벤트도 지연됩니다. `WillMessageBeDropped(size)`로 표의 첫 번째와 마지막 항목에 해당하는 제한을 미리 확인할 수 있습니다. 순간 전송 한도는 이 검사에 포함되지 않으므로 `NetworkCloggedPercentage()`로 확인하고 값이 높은 동안에는 필수적이지 않은 갱신을 건너뜁니다. 연결이 끊기거나 콘텐츠가 언로드될 때도 대기열이 비워집니다.

자주 보내는 메시지는 크기를 줄여 비신뢰 전송으로 보내고, 상태는 매 프레임 보내지 않고 바뀔 때만 보냅니다. 약 8 KB를 넘는 데이터는 번호를 붙인 조각으로 나눠 수신 측에서 다시 조립합니다.

## 메시지 묶음과 전송 [#batching-and-flushing]

`SendMessage`는 메시지를 대기열에 넣기만 합니다. 게임은 네트워크 틱마다(인스턴스에서 다른 틱 레이트를 사용하지 않는 한 초당 40회) 대기 중인 메시지를 전송합니다. 전송 방식과 수신 대상이 같은 메시지가 연달아 있으면 최대 약 8 KB의 묶음으로 합칩니다. 메시지당 4바이트, 묶음당 11바이트의 부가 데이터가 추가되며 이 용량도 전송 한도에 포함됩니다.

각 묶음은 콘텐츠의 루트 오브젝트 이름이 일치하는 다른 클라이언트의 콘텐츠로 전달됩니다. 월드와 프롭은 모든 클라이언트에서 루트 오브젝트 이름이 같으므로 서로의 복사본에 메시지를 전달할 수 있습니다.

### 아바타 스크립트 [#avatar-scripts]

현재 게임 빌드에서는 아바타의 복사본이 이 방식으로 서로를 찾지 못하는 경우가 있습니다. 아바타는 착용자의 플레이어 오브젝트 아래에 있으며, 다른 클라이언트에서는 이 오브젝트의 이름으로 착용자의 사용자 ID를 사용하지만 착용자 본인의 클라이언트에서는 `_PLAYERLOCAL`을 사용합니다. 따라서 착용자 쪽 복사본의 주소는 다른 모든 복사본의 주소와 다릅니다. 착용자의 아바타가 보내는 메시지는 다른 복사본에 도착하지 않으며, 착용자 쪽 복사본을 대상으로 보내는 메시지도 도착하지 않습니다. 같은 아바타를 보는 두 플레이어의 클라이언트에서는 복사본의 주소가 일치하므로 서로 메시지를 주고받을 수 있습니다.

모든 클라이언트는 자신의 플레이어 오브젝트에 같은 이름을 붙이므로 착용자 쪽 복사본이 보낸 메시지는 다른 곳에 도착합니다. 다른 클라이언트마다 해당 플레이어가 착용한 아바타에 스크립트가 있으면 그쪽으로 전달되며, 전혀 다른 아바타를 착용한 경우에도 마찬가지입니다. 따라서 `OnReceiveMessage`를 구독하는 아바타 스크립트는 다른 사람의 아바타에서 보낸 메시지를 받을 수 있습니다. 모든 아바타 메시지의 처음에 해당 아바타에서만 사용하는 태그를 붙이고 길이를 검사한 뒤 인식할 수 없는 메시지는 무시합니다. 아바타에 네트워크를 통한 처리가 필요하면 [액세서리 토글](/wasm/examples/avatar/accessory-toggle/) 예제처럼 아바타에서 소환하는 프롭에 관련 로직을 둡니다.

## 처리 권한을 정하는 방식 [#authority-patterns]

공유 상태는 한 플레이어에게만 변경 권한을 주고 나머지는 읽기만 하도록 하면 관리하기 쉽습니다. 월드에서는 인스턴스 소유자가 적합하지만, 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 가리키지 않는 오브젝트를 반환하므로 어느 클라이언트에서든 `GetInstanceOwner() == LocalPlayer.PlayerObject`는 false입니다. `OnInstanceOwnerChange`도 소유자가 바뀔 때만 발생하며 그 전에는 스크립트에서 소유자를 알아낼 수 없어 이 용도로 쓸 수 없습니다.

각 클라이언트가 같은 기준으로 처리 권한을 맡을 플레이어를 직접 고르는 방법을 사용할 수 있습니다. `Player.GetAllPlayers()`는 원격 플레이어와 로컬 플레이어 모두를 반환하고, 네트워크 ID는 서버가 할당하므로 모든 클라이언트에서 값이 같습니다. 네트워크 ID가 가장 작은 플레이어를 고르면 메시지를 한 건도 보내지 않고 모든 클라이언트에서 같은 결과를 얻습니다.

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

상태를 변경할 때마다 `IsAuthority()`로 처리 권한을 확인하고, 수신 측에서는 `sender == GetAuthority()`일 때만 상태를 반영합니다. `OnPlayerLeft`가 실행될 때는 나가는 플레이어가 아직 목록에 남아 있을 수 있으므로 해당 플레이어를 `ignore`로 전달합니다. 나간 플레이어에게 처리 권한이 있었다면 ID가 그다음으로 작은 플레이어가 즉시 검사를 통과해 자신이 가진 상태를 전송하므로 모든 플레이어가 같은 상태를 유지할 수 있습니다. `GetAllPlayers()`의 반환 순서는 클라이언트마다 다르므로 팀 배정이나 턴 순서를 목록 내 위치로 정하지 않습니다. 네트워크 ID를 정렬하거나 비교해 정합니다.

| 콘텐츠 | 처리 권한을 맡을 플레이어 | 확인 방법 |
| --- | --- | --- |
| 월드 | 네트워크 ID가 가장 작은 플레이어 | 위의 헬퍼를 사용합니다. |
| 프롭 | 소환한 플레이어 | 소환한 플레이어의 클라이언트에서 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 검사합니다. 수신할 때는 `sender`를 `Prop.GetCurrentProp().GetSpawner()`의 반환값과 비교합니다. |
| 아바타 | 착용자(앞서 설명한 아바타의 예외 사항 참고) | 현재 게임 빌드에서 아바타의 `WasmUtils.GetOwnerContext()`는 `None`을 반환하므로 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 비교합니다. |

상태의 성격에 따라 더 적합한 두 가지 방식도 있습니다. 플레이어마다 자신의 항목(점수, 좌석)만 변경하는 경우에는 별도로 처리 권한을 맡을 플레이어가 필요 없습니다. 각 플레이어는 자신의 값을 보내고 수신 측은 해당 항목에 속한 플레이어가 보낸 값만 반영합니다. 플레이어가 개별 동작("점수 1점 추가")을 보낼 때는 처리 권한을 가진 플레이어에게 신뢰 전송으로 보내고, 그 플레이어가 수신한 순서대로 동작을 처리해 결과를 돌려보내도록 합니다. 페이지 끝의 예제에서 이 방식을 사용합니다.

## 나중에 들어온 플레이어 [#late-joiners]

이전 메시지는 다시 전송되지 않습니다. 나중에 인스턴스에 들어온 클라이언트나 뒤늦게 로드된 프롭의 복사본은 로드 이후 전송된 메시지만 받으며, 아직 콘텐츠를 로드하지 않은 클라이언트에 해당 콘텐츠의 메시지가 도착하면 폐기됩니다. 따라서 새 플레이어가 들어올 때 누군가 현재 상태를 보내야 합니다.

월드에서는 위의 헬퍼처럼 처리 권한을 가진 플레이어가 `OnPlayerJoined`에서 현재 상태를 전송합니다. 이 이벤트는 새 플레이어가 들어오면 이미 인스턴스에 있던 모든 클라이언트에서 실행됩니다. 새 플레이어의 클라이언트에서는 프롭의 복사본이 입장 직후 조금 늦게 로드되는 경우가 많아 이 시점에 보낸 메시지를 받지 못할 수 있습니다. 늦게 로드된 복사본이 `Start`에서 소환한 플레이어에게 요청을 보내고, 소환한 플레이어는 요청을 보낸 플레이어에게 응답하도록 합니다. 아래의 프롭 예제에서 이 방식을 사용합니다.

## 수신 데이터 검사 [#checking-what-you-receive]

인스턴스에서 해당 콘텐츠를 로드한 플레이어는 누구나 임의의 바이트를 보낼 수 있으므로 모든 메시지를 검사해야 할 입력으로 취급합니다.

| 검사 항목 | 이유 |
| --- | --- |
| 송신자 | 공유 상태는 처리 권한을 가진 플레이어 또는 프롭을 소환한 플레이어가 보낸 경우에만 반영합니다. 플레이어 개인의 항목은 해당 플레이어가 보낸 값만 반영합니다. |
| 길이와 태그 | 메시지가 예상보다 짧으면 `BufferReader`에서 `IndexOutOfRangeException`("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.")이 발생합니다. 읽기 전에 `Remaining`을 확인하거나 읽기 코드를 `try`/`catch (Exception)`으로 감쌉니다. |
| 모든 값 | 숫자는 사용할 범위 안으로 제한하고 배열의 범위를 벗어난 인덱스는 거부합니다. 메시지에 포함된 개수를 바탕으로 배열이나 문자열을 할당할 때는 상한을 둡니다. |
| 메시지에 허용할 동작 | 송신자에게 허용하지 않을 권한이나 혜택을 메시지로 얻을 수 없도록 합니다. |

## 테스트 [#testing]

Build & Test로 실행한 월드는 오프라인에서 동작합니다. 게임은 월드를 로드하기 전에 연결을 끊고 로컬 테스트 인스턴스로 이동시킵니다(인스턴스 상세 정보에 "You are currently in a local test instance."라고 표시됩니다). 다른 플레이어는 입장할 수 없으며 메시지를 보내도 로컬 클라이언트 밖으로 전달되지 않습니다. 네트워킹은 업로드한 월드에서 테스트합니다.

두 클라이언트를 같은 인스턴스에 접속시키되 두 번째 클라이언트는 다른 계정을 사용합니다. 모든 송수신 기록에 송신자의 네트워크 ID(`sender.GetNetworkId()`)를 함께 남기고, 네트워크를 이용하는 스크립트에서 문제가 생기기 쉬운 상황을 테스트합니다. 상태가 바뀐 뒤 새 플레이어가 들어오는 경우, 처리 권한을 가진 플레이어가 나가는 경우, 두 번째 클라이언트가 들어오기 전에 프롭을 소환한 경우를 확인합니다. 아바타 스크립트에서는 착용자 쪽 복사본이 메시지 교환에 참여하는지도 확인합니다.

## 예제 [#examples]

이 월드 스크립트는 하나의 공유 점수를 관리합니다. 모든 플레이어가 버튼을 누를 수 있으며 처리 권한을 가진 플레이어가 변경 사항을 적용해 새 점수를 모두에게 전송합니다. 새 플레이어에게는 현재 점수를 전달하고, 인스턴스를 나갈 때는 처리 권한을 인계합니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

이 프롭 스크립트에서는 소환한 플레이어가 표시할 자식 오브젝트를 전환할 수 있습니다. 소환한 플레이어의 복사본에서만 상태를 변경하며, 나중에 로드된 복사본은 소환한 플레이어에게 현재 상태를 요청합니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

[네트워크 카운터](examples/06-networked-counter.md), [턴제 게임](examples/world/turn-based.md), [네트워크 RPG](examples/world/networked-rpg.md), [주사위 굴리기](examples/prop/dice-roller.md)에서는 같은 방식을 더 큰 스크립트에 적용합니다.

## 관련 문서 [#related]

[BufferWriter와 BufferReader](api/buffer-reader-writer.md)에서는 페이로드를 구성하는 방법을, [이벤트](events.md)에서는 `OnPlayerJoined`와 `OnPlayerLeft`를, [프롭 스크립팅 가이드](prop-scripting.md)에서는 프롭을 소환한 플레이어와 다른 복사본을 다룹니다. 각종 한도는 [제한](limits.md)에 모아 두었습니다.
