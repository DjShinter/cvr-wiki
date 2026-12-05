---
title: "파라미터 설정 경로"
description: "런타임에 아바타의 Animator 파라미터에 값을 쓰는 모든 경로(OSC, AAS 메뉴, 프로필, 파라미터 스트림, Animator 드라이버, 접촉, 센서, Lua, WASM)와 동기화 여부를 설명합니다."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

아바타 파라미터는 여러 곳에서 바꿀 수 있으며, 동기화 여부는 값을 쓰는 경로에 따라 달라집니다. 대부분의 경로는 `AvatarAnimatorManager.SetParameter`로 이어집니다. 이 메서드는 핵심 파라미터와 애니메이션 커브가 제어하는 파라미터를 건너뛰며, 아바타를 사용하는 플레이어의 클라이언트에서는 AAS 동기화 페이로드를 갱신합니다. 로컬 아바타에서는 `PlayerSetup.ChangeAnimatorParam`이 이 메서드를 호출하면서 메뉴도 갱신합니다. 접촉, 센서, WASM처럼 Unity의 `Animator`를 직접 호출하는 경로는 해당 클라이언트의 Animator만 변경합니다.

## 경로별 동작

| 설정 수단 | 게임 코드 | 값을 쓰는 경로 | 동기화 여부 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`를 호출합니다. int, float, bool 값을 받으며 인자가 없는 메시지는 `1.0`을 씁니다. float 값은 얼굴 추적에도 전달됩니다. [OSC 얼굴 추적](/avatars/osc-face-tracking/)을 참고하세요. | 예 |
| AAS 메뉴 | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` 또는 `ChangeAnimatorParam(..., MainMenu)`를 호출합니다. | 예 |
| 프로필 | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile`이 저장된 값마다 `SetParameter`를 호출합니다. | 예 |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | 대상이 `AvatarAnimator`이면 로컬 플레이어 본인의 아바타에서만 `ChangeAnimatorParam`을 호출합니다. 다른 대상이라면 Unity의 `Animator`, `CVRVariableBuffer` 또는 소환 가능 오브젝트의 값에 직접 씁니다. [파라미터 스트림](/avatars/parameter-streams/)을 참고하세요. | 대상이 `AvatarAnimator`일 때만 |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | 로컬 아바타의 Animator에서는 `AvatarAnimatorManager.SetParameter`를 호출합니다. 그 밖의 Animator에서는 `Animator.SetFloat`/`SetInteger`/`SetBool`을 직접 호출합니다. | 로컬 아바타에서만 |
| 접촉(`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | `Animator.SetFloat`, `SetInteger` 또는 `SetBool`로 접촉 값을 씁니다. | 아니요 |
| 센서(`Sensor`) | `Koneko.Sensors.Sensor` | `Animator.Set*`로 `Distance`, `BoxDistance`, 부호 있는 거리와 회전 성분, 대상별 값을 씁니다. | 아니요 |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter`는 로컬 아바타에서 `ChangeAnimatorParam`을 호출합니다. 원격 아바타에서는 `AvatarAnimatorManager.SetParameter`를 호출하며 변경 사항은 내 클라이언트에만 적용됩니다. [AvatarAPI](/lua/api/avatar-api#animator-parameters)를 참고하세요. | 로컬 아바타에서만 |
| WASM | 네임스페이스 `WasmScripting.Bindings.UnityEngine` | 스크립트가 접근할 수 있는 Animator에서 Unity의 `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger`를 호출합니다. | 아니요 |

동기화 여부가 '아니요'이면 변경 사항이 AAS 페이로드에 들어가지 않습니다. 접촉과 센서는 보통 모든 클라이언트에서 실행되고 각 클라이언트가 자체적으로 값을 계산하므로, 대개 동기화할 필요가 없습니다.

## 파라미터 변경과 메뉴 알림

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource`는 `Default`, `QuickMenu`, `MainMenu`, `OSC` 중 하나입니다. 이 값은 어느 메뉴에 변경 사항을 알릴지만 결정합니다. 값을 바꾼 메뉴에는 같은 변경을 다시 알리지 않습니다. 값을 쓰는 작업 자체는 항상 `AvatarAnimatorManager.SetParameter`를 거칩니다.

## 읽기 전용 파라미터 보호

Animator 관리자에서 `SetParameter(name, value)`는 파라미터가 존재하고 유효하며 읽기 전용이 아닐 때만 값을 씁니다.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

애니메이션 커브가 제어하는 파라미터와 [핵심 파라미터](/avatars/animator-parameters/) 25개는 읽기 전용입니다. 이전 게임 빌드와 달리 이제는 `Swimming`, `AFK`, `IsAnimatorEnabled`도 핵심 파라미터에 포함됩니다. 게임은 `AvatarAnimatorManager`에서 유형별로 정의된 속성을 통해 핵심 파라미터에 값을 쓰며(예를 들어 `MovementX = 1f`), 이때는 읽기 전용인지 검사하지 않습니다.

## 값을 쓴 뒤의 동기화 처리

`AvatarAnimatorManager`는 float, int, bool 값을 쓰는 메서드를 재정의합니다. Animator에 값을 쓴 뒤 `OnParameterChangedFloat`/`Int`/`Bool` 이벤트를 발생시키며, OSC는 이 이벤트를 통해 값을 외부로 보냅니다. 아바타를 사용하는 플레이어의 클라이언트에서는 AAS 페이로드의 해당 파라미터 슬롯도 갱신하고 변경 표시를 붙입니다. 동기화 슬롯이 없으면 페이로드 갱신을 건너뜁니다. 이름에 로컬 전용 접두사 `#`이 붙은 파라미터, 트리거, 비트 한도를 넘긴 파라미터, Advanced Avatar Settings를 켜지 않은 아바타의 모든 파라미터가 여기에 해당합니다. 트리거는 어떠한 경우에도 페이로드를 변경하지 않습니다. 레이아웃 자체는 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)에서 설명합니다.

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 게임은 각 float, int, bool 파라미터에 마지막으로 쓴 값을 기억합니다. 게임이 직접 Animator를 초기화할 때까지(예를 들어 클립 오버라이드를 적용한 후) Animator의 현재 값을 확인하지 않고 마지막으로 쓴 값과 같은 값은 다시 쓰지 않습니다. 그사이 접촉, 센서, Lua의 `Animator` 설정 메서드가 Animator의 값을 변경해도 `SetParameter`, `ChangeAnimatorParam`, Animator 드라이버를 통해 이전 값을 다시 쓰면 아무 변화도 없습니다. 트리거는 예외이며 호출할 때마다 발동합니다.
:::

## OSC 값 전달

`OSCAvatarModule`은 값의 유형마다 큐를 하나씩 등록합니다. 각 큐는 이름 해시로 파라미터를 찾고 `ParameterChangeSource.OSC`를 지정해 `ChangeAnimatorParam`을 호출합니다.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

bool 값은 `1` 또는 `0`으로 전송됩니다. 모드에서 수신한 OSC 값 쓰기를 감시하려면 정적 콜백 `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter`, `OnIncomingAvatarNullOSCParameter`를 사용하세요.
