---
title: UdonChat 포팅 예제
description: "UdonChat 컨트롤러와 이벤트 핸들러의 WASM 포팅: 문자열 호출 분기를 메서드 직접 호출과 명시적 네트워킹으로 대체합니다."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

UdonChat의 핵심 기능인 `InputField`에서 텍스트를 읽어 채팅 메시지를 브로드캐스트하고 로그에 표시하는 동작은 CVR WASM으로 그대로 옮길 수 있습니다. WASM 스크립트는 서로의 메서드를 직접 호출할 수 있으므로 UdonStringEvent 이벤트 버스(`EventReceiver.SendEvent(name, payload)`)를 제거하고 참조를 통해 메서드를 호출하도록 바꿨습니다. CVR에는 자체 텍스트 입력 기능이 있어 키 입력을 추적하는 스크립트 13개를 따로 구현할 필요가 없으므로 월드 내 키보드 기능은 포팅에서 제외했습니다.

## 스크립트별 포팅 결과 [#what-ports-and-what-doesnt]

| UdonChat 스크립트 | 포팅 결과 |
| --- | --- |
| `ChatController` | 포팅 완료 (`ChatController.cs`) |
| `ChatEventHandler` | 포팅 완료 (`ChatEventHandler.cs`), 이벤트 버스 없이 직접 호출 |
| `UdonLogger` + `LoggerButtons` | 간단한 링 버퍼를 사용하는 `UdonChatLog.cs`로 포팅 |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | 제거, 이벤트 버스 대신 직접 호출 |
| `InWorldKeyboardManager` + 키보드 스크립트 12개 | 포팅 대상에서 제외, 기본 키보드 사용 |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | 포팅 대상에서 제외, 키보드 전용 UI 연결 코드 |

## 포팅 방식 [#port-strategy]

### EventReceiver의 문자열 기반 호출을 직접 호출로 변경 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp는 비헤이비어 간 호출에 사용할 범용 함수 포인터나 델리게이트를 제공하지 않으므로 UdonChat은 문자열 이름으로 호출할 대상을 구분합니다.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM에서는 참조를 보관하고 그 참조를 통해 메서드를 호출합니다.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 네트워킹 [#networking]

브로드캐스트할 때 `Networking.SendMessage`를 직접 호출하고 `loopback: true`를 지정하면 송신 측에서도 메시지를 받아 로그에 표시합니다. 메시지에는 `[byte tag, string text]`가 들어갑니다. `BufferWriter.Write(string)`은 문자열 앞에 null 여부와 길이를 기록하고 `BufferReader.Read(out string)`은 이를 읽어 문자열을 복원합니다. 작성자 이름은 페이로드 대신 수신 콜백의 `sender` 인수에서 가져오므로 다른 플레이어의 이름으로 메시지를 게시할 수 없습니다. 수신 측에서 텍스트를 `maxMessageLength`에 맞게 잘라냅니다.

### 금칙어 필터 [#bad-word-filter]

금칙어 필터는 그대로 유지됩니다. 송신 측에서 브로드캐스트하기 전에 흔히 쓰이는 리트 표기(`1→i`, `3→e` 등)를 원래 문자로 변환하고 텍스트를 소문자로 바꾼 뒤 `IndexOf(..., OrdinalIgnoreCase)`로 금칙어를 하나씩 검사합니다. 이 과정은 모두 로컬에서 처리합니다.

## 연결 [#wiring]

1. Canvas를 만들고 월드 좌표계에서 사용할 입력용 `InputField`, 로그 표시용 `Text`, 전송용 `Button`을 추가합니다.
2. `ChatController`를 `InputField` 옆에 추가합니다. `input`에 `InputField`를, `receiver`에 아래에서 추가할 `ChatEventHandler`를 연결하고 Inspector에서 `badWords` 배열을 설정합니다.
3. 전송 버튼의 OnClick을 `ChatController.OnSendClicked`에 연결합니다.
4. 같은 부모 아래의 다른 GameObject에 `ChatEventHandler`를 추가하고 `logger` 필드에 `UdonChatLog`를 연결합니다.
5. `UdonChatLog`의 `output`에 로그를 표시할 `Text`를 연결합니다.

## 동작 테스트 [#test-it]

채팅 기능은 월드 스크립트입니다. 월드를 업로드하고 두 클라이언트에서 같은 월드에 입장합니다. 한쪽에서 메시지를 입력하고 전송 버튼을 누르면 양쪽 클라이언트의 로그에 송신자의 사용자 이름과 함께 메시지가 나타납니다. `badWords`에 있는 단어를 입력해 다른 클라이언트에 전달되지 않는지도 확인합니다.

## 소스 [#source]

포팅 코드는 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs), [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)에 있습니다.
