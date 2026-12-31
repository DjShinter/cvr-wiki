---
title: Unity 이벤트에서 스크립트 호출
description: "UI Button, Toggle, Slider, CVR Interactable 등 UnityEvent의 WASM 호출법, 인수 타입, 디버깅."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

월드나 프롭에서는 일반 Unity 스크립트와 마찬가지로 Inspector에서 UI `Button`, `Toggle`, `Slider`, `Dropdown`, 입력 필드, CVR Interactable 등 UnityEvent가 있는 컴포넌트를 스크립트의 메서드에 연결할 수 있습니다. 메서드는 `public`이어야 하고 `[ExternallyVisible]` 특성이 필요하며, 인수가 없거나 `int`, `float`, `string`, `bool`, `UnityEngine.Object` 중 한 타입의 인수를 받아야 합니다. 애니메이션 이벤트에서는 직접 호출할 수 없습니다([호출할 수 있는 이벤트](#where-the-call-can-come-from) 참고).

## 초기 설정 [#setting-it-up]

1. 매개변수가 없거나 지원하는 타입의 매개변수 하나를 받는 `public` 메서드를 작성하고 `[ExternallyVisible]`을 붙입니다.
2. `Button` 등 이벤트가 있는 컴포넌트를 선택하고 이벤트(On Click) 아래의 + 버튼을 누릅니다.
3. 스크립트가 연결된 게임 오브젝트를 오브젝트 필드에 끌어다 놓고 함수 목록에서 스크립트와 메서드를 선택합니다. 매개변수가 있는 메서드는 Dynamic 아래의 항목을 선택하면 컴포넌트의 값(슬라이더 값, 토글 상태, 텍스트)을 받고, Static 아래의 항목을 선택하면 고정값을 입력할 수 있습니다.
4. 빌드합니다. CCK는 빌드 중 각 호출이 스크립트로 전달되도록 재연결하며, Unity Console에 호출당 `[RewireUnityEvents]` 로그를 한 줄씩 남깁니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## 필수 특성 `[ExternallyVisible]` [#externallyvisible-is-required]

게임은 이름으로 메서드를 호출하며, `[ExternallyVisible]`이 붙은 메서드만 이 방식으로 찾을 수 있습니다. 특성이 빠져도 Inspector에 메서드가 표시되고 빌드도 성공하며 오류가 발생하지 않습니다. 그러나 런타임에 호출해도 아무 동작도 하지 않습니다. 이 특성은 private 메서드에도 적용되지만 Unity의 함수 목록에는 public 메서드만 표시되므로 `public`으로 선언합니다.

이 방식으로 호출할 메서드마다 서로 다른 이름을 지정합니다. 모듈은 이름별로 클래스에 처음 선언한 메서드 하나만 인식하므로 나머지 오버로드는 호출되지 않으며, 동적 값과 함께 오버로드된 이름을 연결하면 빌드에 실패할 수 있습니다.

`Update`나 `OnPlayerJoined`와 같은 Unity 및 게임 이벤트, `Networking.OnReceiveMessage`에 구독한 메서드, 스크립트끼리 직접 호출하는 메서드에는 이 특성이 필요 없습니다.

## 인수 타입 [#argument-types]

| 매개변수 타입 | Inspector에서 지정하는 정적 값 | 이벤트에서 받는 동적 값 |
| --- | --- | --- |
| 없음 | 가능 | 해당 없음 |
| `int` | 가능 | 가능, 예: `Dropdown.onValueChanged` |
| `float` | 가능 | 가능, 예: `Slider.onValueChanged` |
| `string` | 가능, 빈 문자열 제외 | 가능, 빈 문자열 제외 |
| `bool` | 가능 | 가능, 예: `Toggle.onValueChanged` |
| `UnityEngine.Object` 또는 `GameObject`, `Transform`, `Material` 등의 하위 클래스 | 가능, None 제외 | 가능, None 제외 |
| `Vector2`(`ScrollRect.onValueChanged`에서 받는 값) 등 그 외 타입 | Unity에서 선택할 수 없음 | 불가능 |

다음 세 가지 경우에는 런타임에 호출이 실패해 게임 로그에 오류가 남고 메서드는 실행되지 않습니다. 정적 값으로 입력했거나 입력 필드의 내용을 지워서 전달된 빈 문자열은 `ArgumentNullException`을 발생시킵니다. 오브젝트 인수가 None이면 `NullReferenceException`이 발생합니다. 지원하지 않는 타입의 동적 값은 빌드 중 제거되므로 게임이 인수 없이 메서드를 호출하려다 메서드 실행 전에 `IndexOutOfRangeException`이 발생합니다. 이런 이벤트에는 매개변수가 없는 메서드를 연결하고 컴포넌트에서 직접 값을 읽습니다.

메서드 호출 외에도 UnityEvent에서 `enabled` 체크박스를 통해 스크립트를 활성화하거나 비활성화할 수 있습니다. 상속받은 메서드 중 게임에서 의미가 없는 `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine`, `StopAllCoroutines` 호출은 빌드 중 비활성화됩니다.

## 호출할 수 있는 이벤트 [#where-the-call-can-come-from]

| 호출 소스 | 연결 방법 |
| --- | --- |
| 월드 및 프롭의 UI 컴포넌트(`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, 입력 필드) | 위와 같이 Inspector에서 해당 이벤트에 연결합니다. 게임이 아바타 로드 시 모든 UI 오브젝트를 제거하므로 아바타에서는 사용할 수 없습니다. |
| 월드 및 프롭의 CVR Interactable | Method Call 방식의 액션을 추가하고 해당 이벤트에 메서드를 연결합니다. |
| 월드 및 프롭의 애니메이션 이벤트 | 직접 호출할 수 없습니다. 콘텐츠 로드 시 게임은 허용하는 소수의 CVR 컴포넌트 함수 목록에 없는 함수를 지정한 애니메이션 이벤트를 모두 제거하므로 스크립트의 메서드 이름을 지정해도 이벤트가 전달되지 않습니다. CVR Interactable의 커스텀 트리거를 이용하는 방법만 가능합니다. 애니메이션 이벤트의 함수 이름을 `CustomTrigger`로 지정하고 `Animator`와 같은 게임 오브젝트에 CVR Interactable을 추가한 뒤 On Custom Trigger 액션에서 Method Call로 메서드를 호출하도록 설정합니다. |
| 콘텐츠 내 다른 컴포넌트 | 게임에서 해당 콘텐츠 유형에 허용하는 컴포넌트의 모든 UnityEvent를 사용할 수 있습니다. [허용 컴포넌트](/cck/allowed-components)에 콘텐츠 유형별로 유지되는 컴포넌트와 이벤트 호출이 나와 있습니다. |

## 메서드를 실행하는 클라이언트 [#which-client-runs-the-method]

UnityEvent는 이벤트가 발생한 클라이언트에서만 실행되며 다른 클라이언트로 아무 데이터도 전송하지 않습니다. UI를 클릭하면 클릭한 플레이어의 클라이언트에서만 메서드가 실행됩니다. 모든 플레이어에게 결과를 보여 주려면 다음과 같이 네트워크 메시지를 보내고 각 클라이언트에서 수신한 메시지를 처리합니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true`를 지정하면 송신자 자신의 스크립트 복사본에도 메시지가 전달되므로 클릭한 플레이어도 같은 코드를 거쳐 종소리를 듣습니다. 메시지 크기와 전송 속도 제한은 [네트워킹](networking.md)에 나와 있습니다.

반대로 스크립트에 선언한 `UnityEvent` 필드에서 코드로 이벤트를 발생시키는 방식은 [UnityEvent 필드](serialization.md#unityevent-fields)에 설명되어 있습니다. 현재 CCK에서는 이 필드에 연결된 리스너가 실행되지 않습니다.

## 호출해도 아무 동작도 하지 않습니까? [#when-the-call-does-nothing]

빌드 후 Unity Console을 확인하고 클릭 후 게임 로그를 확인합니다. 빌드 중 재연결된 호출마다 `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` 또는 `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger` 같은 로그가 한 줄씩 남습니다.

| 증상 | 원인 및 해결 방법 |
| --- | --- |
| 해당 호출의 `[RewireUnityEvents]` 로그 없음 | 이벤트가 해당 콘텐츠의 스크립트를 대상으로 하지 않거나 호출 대상이 누락되었습니다. 이벤트의 오브젝트 필드를 확인합니다. |
| 재연결 로그는 있지만 게임 로그에 아무것도 없음 | 메서드에 `[ExternallyVisible]`이 빠져 있거나 연결한 뒤 이름을 바꿨습니다(이 경우 Unity에 호출 대상이 누락된 것으로 표시됩니다). 특성을 추가하거나 메서드를 다시 선택합니다. |
| `-> no-op (disabled)` | 이벤트에서 `SendMessage` 등 비활성화된 상속 메서드를 호출합니다. |
| 매개변수가 있는 메서드에서 `(event-defined, fallback) -> TriggerScriptEvent` | 이벤트 값의 타입이 지원되지 않습니다. 게임 로그에 `IndexOutOfRangeException`이 남습니다. |
| `Unhandled argument mode` 경고 | CCK가 재연결하지 않는 인수 모드를 사용했습니다. 지원하는 타입으로 다시 연결합니다. |
| 게임 로그에 `ArgumentNullException` 또는 `NullReferenceException` | 빈 문자열이나 None 오브젝트가 전달되었습니다. |
| `... threw ..., dispatching to the wasm module to handle.` | 메서드는 실행되었지만 내부 호출이 거부되었습니다([스크립트의 접근 범위](permissions.md) 참고). |
| 클릭한 플레이어에게만 동작하고 다른 플레이어에게는 보이지 않음 | UI 이벤트의 정상 동작입니다. 위 예제와 같이 네트워크 메시지를 보냅니다. |

메서드 첫 줄에 태그를 포함한 `Debug.Log`를 추가하면 게임 로그에서 메서드가 실행되었는지 확인할 수 있습니다.

## 관련 문서 [#related]

[이벤트](events.md)에는 게임이 이름으로 호출하는 이벤트 목록이 있으며 [WASM 스크립트 작성](authoring.md)에서는 스크립트 클래스 작성 규칙을, [컴파일러 오류와 디버깅](errors-and-debugging.md)에서는 게임 로그 위치를 확인할 수 있습니다.
