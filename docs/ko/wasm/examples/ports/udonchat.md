---
title: UdonChat 포팅
description: UdonChat의 핵심 컨트롤러와 이벤트 핸들러를 CVR WASM으로 옮긴 예제입니다. 문자열로 이벤트를 전달하는 EventReceiver 대신 메서드를 직접 호출하고 네트워크 메시지를 직접 보냅니다.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChat의 핵심 기능은 `InputField`에서 입력을 읽고, 채팅 메시지를 브로드캐스트해 로그에 표시하는 것입니다. CVR WASM에서도 이 흐름은 그대로 구현할 수 있습니다. WASM 스크립트끼리는 서로의 메서드를 직접 호출할 수 있으므로 UdonStringEvent 이벤트 버스(`EventReceiver.SendEvent(name, payload)`) 대신 레퍼런스를 두고 메서드를 호출합니다. CVR에 기본 텍스트 입력 기능이 있으므로 키 입력을 추적하는 스크립트 13개로 구성된 월드 내 키보드는 옮기지 않았습니다.

## 포팅한 기능과 빠진 기능

| UdonChat 스크립트 | 포팅 결과 |
| --- | --- |
| `ChatController` | `ChatController.cs`로 포팅했습니다. |
| `ChatEventHandler` | `ChatEventHandler.cs`로 포팅했습니다. 이벤트 버스 대신 메서드를 직접 호출합니다. |
| `UdonLogger` + `LoggerButtons` | 더 단순한 링 버퍼를 사용하는 `UdonChatLog.cs`로 옮겼습니다. |
| `EventEmitter` / `EventReceiver`(UdonStringEvent) | 이벤트 버스를 없애고 메서드를 직접 호출합니다. |
| `InWorldKeyboardManager`와 키보드 스크립트 12개 | 포팅하지 않았습니다. 기본 키보드를 사용하세요. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | 포팅하지 않았습니다. 키보드 전용 UI 연결용 스크립트입니다. |

## 포팅 방식

### EventReceiver의 문자열 기반 호출을 직접 호출로 바꾸기

UdonSharp는 비헤이비어 간 호출에 쓸 수 있는 범용 함수 포인터나 델리게이트를 제공하지 않습니다. 그래서 UdonChat은 문자열 이름으로 호출할 대상을 찾습니다.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM에서는 레퍼런스를 보관해 두고 메서드를 직접 호출합니다.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 네트워킹

브로드캐스트할 때는 `Networking.SendMessage`에 `loopback: true`를 넘깁니다. 이렇게 하면 보낸 쪽도 자기 메시지를 받아 로그에 표시합니다. 메시지 형식은 `[byte tag, string text]`입니다. `BufferWriter.Write(string)`은 null 여부와 문자열 길이를 앞에 붙이고, `BufferReader.Read(out string)`은 이 정보로 문자열을 읽습니다. 작성자 이름은 수신 콜백의 `sender` 인수에서 가져오므로 다른 사람의 이름으로 메시지를 보낼 수 없습니다. 수신 측에서는 텍스트를 `maxMessageLength`까지만 남깁니다.

### 금칙어 필터

금칙어 필터는 그대로 사용합니다. 메시지를 보내기 전에 송신 측에서 흔한 리트 표기(`1→i`, `3→e` 등)를 원래 글자로 바꾸고 텍스트를 소문자로 변환한 뒤, `IndexOf(..., OrdinalIgnoreCase)`로 금칙어를 하나씩 확인합니다.

## 연결하기

1. Canvas를 만들고 월드 좌표계에서 글을 입력할 `InputField`, 로그를 표시할 `Text`, 전송용 `Button`을 배치하세요.
2. `ChatController`를 `InputField` 옆에 추가하세요. `input`은 `InputField`에, `receiver`는 아래에서 추가할 `ChatEventHandler`에 연결하고, Inspector의 `badWords` 배열에 금칙어를 넣으세요.
3. 전송 버튼의 OnClick에 `ChatController.OnSendClicked`를 연결하세요.
4. 같은 부모 아래의 다른 GameObject에 `ChatEventHandler`를 붙이고 `logger` 필드에 `UdonChatLog`를 연결하세요.
5. `UdonChatLog`의 `output`에 로그를 표시할 `Text`를 연결하세요.

## 소스

포팅한 파일은 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs), [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)입니다.
