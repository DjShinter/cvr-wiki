---
title: UdonChat 포팅 예제
description: UdonChat의 핵심 컨트롤러와 이벤트 핸들러를 CVR WASM으로 포팅한 예제입니다. EventReceiver가 문자열 이름을 바탕으로 이벤트를 전달하던 부분을 메서드 직접 호출과 네트워크 메시지 전송으로 구현합니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

`InputField`에서 글을 읽어 채팅 메시지를 브로드캐스트하고 로그에 표시하는 UdonChat의 핵심 기능은 CVR WASM으로 그대로 옮길 수 있습니다. WASM 스크립트끼리는 서로의 메서드를 직접 호출할 수 있으므로, 원본 패키지의 UdonStringEvent 이벤트 버스(`EventReceiver.SendEvent(name, payload)`)는 참조를 통해 메서드를 호출하는 방식으로 대체합니다. CVR의 기본 텍스트 입력 기능으로 충분하므로, 키 입력을 추적하는 스크립트 13개로 구성된 월드 내 키보드는 포팅하지 않았습니다.

## 스크립트별 포팅 결과 [#what-ports-and-what-doesnt]

| UdonChat 스크립트 | 포팅 결과 |
| --- | --- |
| `ChatController` | `ChatController.cs`로 포팅 |
| `ChatEventHandler` | `ChatEventHandler.cs`로 포팅했으며, 이벤트 버스 없이 메서드를 직접 호출합니다. |
| `UdonLogger` + `LoggerButtons` | 더 단순한 링 버퍼를 쓰는 `UdonChatLog.cs`로 통합했습니다. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | 이벤트 버스를 제거하고 직접 호출로 대체했습니다. |
| `InWorldKeyboardManager`와 키보드 스크립트 12개 | 포팅 대상에서 제외했으며 CVR의 기본 키보드를 사용합니다. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | 키보드 UI를 연결하는 전용 스크립트로, 포팅 대상에서 제외했습니다. |

## 포팅 방식 [#port-strategy]

### EventReceiver의 문자열 기반 호출과 WASM의 직접 호출 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp는 비헤이비어 간 호출에 쓸 수 있는 범용 함수 포인터나 델리게이트를 제공하지 않으므로, UdonChat은 문자열로 받은 이름에 따라 호출할 대상을 정합니다.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM에서는 호출 대상의 참조를 저장해 두었다가 그 참조로 메서드를 직접 호출합니다.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 네트워킹 [#networking]

`Networking.SendMessage`에 `loopback: true`를 넘겨 브로드캐스트하면, 송신 측도 보낸 메시지를 수신해 로그에 표시합니다. 메시지 형식은 `[byte tag, string text]`이며, `BufferWriter.Write(string)`이 문자열 앞에 null 여부와 길이를 기록하면 `BufferReader.Read(out string)`이 그 정보를 읽어 문자열을 복원합니다. 작성자 이름은 페이로드가 아니라 수신 콜백의 `sender` 인수에서 가져오므로 다른 사람의 이름으로 메시지를 보낼 수 없습니다. 메시지가 `maxMessageLength`보다 길면 수신 측에서 초과분을 잘라냅니다.

### 금칙어 필터 [#bad-word-filter]

포팅 예제에서도 금칙어 필터를 유지합니다. 브로드캐스트하기 전에 송신 측에서 흔히 쓰이는 리트 표기(`1→i`, `3→e` 등)를 원래 문자로 바꾸고 전체 텍스트를 소문자로 변환한 뒤, `IndexOf(..., OrdinalIgnoreCase)`로 금칙어가 들어 있는지 하나씩 검사합니다.

## 연결 [#wiring]

1. 월드 좌표계에 표시할 Canvas를 만들고 텍스트 입력용 `InputField`, 로그 표시용 `Text`, 전송용 `Button`을 배치합니다.
2. `ChatController`를 `InputField` 옆에 추가한 뒤 `input`에는 `InputField`를, `receiver`에는 아래에서 추가할 `ChatEventHandler`를 연결합니다. Inspector에서 `badWords` 배열에 금칙어를 입력합니다.
3. 전송 버튼의 OnClick이 `ChatController.OnSendClicked`를 호출하도록 연결합니다.
4. 같은 부모 아래에 있는 다른 게임 오브젝트에 `ChatEventHandler`를 추가하고, `logger` 필드에 `UdonChatLog`를 연결합니다.
5. `UdonChatLog`의 `output`에 로그를 표시할 `Text`를 연결합니다.

## 소스 [#source]

포팅 코드는 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs), [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)에 있습니다.
