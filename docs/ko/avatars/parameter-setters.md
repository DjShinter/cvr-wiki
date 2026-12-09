---
title: "파라미터 설정 경로"
description: "런타임에 아바타의 Animator 파라미터 값을 바꾸는 모든 경로를 다룹니다. OSC, AAS 메뉴, 프로필, 파라미터 스트림, Animator 드라이버, 접촉, 센서, Lua, WASM의 변경 사항이 각각 동기화되는지 설명합니다."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

아바타 파라미터는 여러 경로로 바꿀 수 있으며, 변경한 값의 동기화 여부는 어느 경로로 썼는지에 따라 달라집니다. 대부분의 경로가 거치는 `AvatarAnimatorManager.SetParameter`는 핵심 파라미터와 애니메이션 커브로 제어되는 파라미터를 건너뛰며, 착용자의 클라이언트에서는 고급 아바타 설정(AAS)의 동기화 페이로드에도 변경 내용을 반영합니다. 로컬 아바타의 경우 `PlayerSetup.ChangeAnimatorParam`이 이 메서드를 호출한 뒤 메뉴까지 갱신합니다. 접촉, 센서, WASM처럼 Unity의 `Animator`를 직접 호출하는 경로는 해당 클라이언트의 Animator에만 영향을 줍니다.

## 경로별 동작 [#mechanisms]

| 설정 수단 | 게임 코드 | 값 적용 경로 | 동기화 여부 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`를 호출해 정수, 부동 소수점, 불리언 값을 적용하며, 메시지에 인수가 없으면 `1.0`을 씁니다. 부동 소수점 값은 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에도 전달됩니다. | 예 |
| AAS 메뉴 | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | 값을 바꾼 메뉴에 따라 `ChangeAnimatorParam(..., QuickMenu)` 또는 `ChangeAnimatorParam(..., MainMenu)`를 호출합니다. | 예 |
| 프로필 | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | 프로필을 불러오는 `ApplyAdvancedSettingsFileProfile`은 저장된 값마다 `SetParameter`를 호출합니다. | 예 |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | 대상이 `AvatarAnimator`이면 로컬 플레이어의 아바타에서만 `ChangeAnimatorParam`을 호출합니다. 그 밖에는 Unity의 `Animator`, `CVRVariableBuffer` 또는 소환 가능 오브젝트에 직접 값을 쓰며, 대상별 동작은 [파라미터 스트림](/avatars/parameter-streams/)에 나와 있습니다. | 대상이 `AvatarAnimator`일 때만 |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | 대상이 로컬 아바타의 Animator이면 `AvatarAnimatorManager.SetParameter`를, 그 밖의 Animator이면 `Animator.SetFloat`/`SetInteger`/`SetBool`을 직접 호출합니다. | 로컬 아바타에서만 |
| [Animator Driver 상태 비헤이비어](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | 로컬 아바타의 메인 Animator에서는 상태 진입 및 이탈 작업이 메뉴와 같은 경로인 `PlayerSetup.ChangeAnimatorParam`을 호출합니다. 원격 복사본과 프롭, 월드의 Animator에는 직접 값을 씁니다. | 로컬 아바타의 메인 Animator에서는 동기화되며, 그 외에는 각 클라이언트에만 적용됩니다. |
| 접촉(`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | 접촉 값은 타입에 따라 `Animator.SetFloat`, `SetInteger` 또는 `SetBool`로 적용합니다. | 아니요 |
| 센서(`Sensor`) | `Koneko.Sensors.Sensor` | `Animator.Set*`를 호출해 `Distance`, `BoxDistance`와 부호가 있는 거리 및 회전 성분, 대상별 값을 적용합니다. | 아니요 |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter`는 로컬 아바타에는 `ChangeAnimatorParam`을, 원격 아바타에는 `AvatarAnimatorManager.SetParameter`를 호출합니다. 원격 아바타의 변경 사항은 호출한 클라이언트에만 반영되며, 호출 방식은 [AvatarAPI](/lua/api/avatar-api#animator-parameters)에 나와 있습니다. | 로컬 아바타에서만 |
| WASM | 네임스페이스 `WasmScripting.Bindings.UnityEngine` | 스크립트는 접근 권한이 있는 Animator를 대상으로 Unity의 `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger`를 호출합니다. | 아니요 |

표에서 동기화 여부가 ‘아니요’인 경로는 AAS 페이로드를 거치지 않습니다. 접촉과 센서는 일반적으로 모든 클라이언트에서 실행되어 각 클라이언트가 값을 계산하므로 대부분 동기화 없이도 동작합니다.

## 파라미터 변경과 메뉴 알림 [#the-central-dispatcher]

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

`ParameterChangeSource`의 값인 `Default`, `QuickMenu`, `MainMenu`, `OSC`는 어느 메뉴에 변경 사항을 알릴지만 결정합니다. 이 값으로 변경을 요청한 메뉴에 같은 알림이 되돌아가는 것을 막으며, 실제 파라미터 값은 항상 `AvatarAnimatorManager.SetParameter`를 통해 씁니다.

## 파라미터 쓰기 조건 [#read-only-protection]

Animator 관리자의 `SetParameter(name, value)`는 파라미터가 존재하고 유효하며 쓰기가 허용된 경우에만 값을 적용합니다.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

애니메이션 커브로 제어되는 파라미터와 [핵심 파라미터](/avatars/animator-parameters/) 25개는 읽기 전용입니다. 핵심 목록에는 이제 `Swimming`, `AFK`, `IsAnimatorEnabled`도 포함되므로, 이전 빌드에서 값을 쓸 수 있던 항목에도 같은 제한이 적용됩니다. 게임은 `AvatarAnimatorManager`의 타입별 속성을 통해 핵심 파라미터에 직접 값을 쓰므로, `MovementX = 1f`처럼 값을 넣을 때는 이 검사를 거치지 않습니다.

## 값 변경 이벤트와 AAS 동기화 [#sync-side-effects]

`AvatarAnimatorManager`는 부동 소수점, 정수, 불리언 값을 쓰는 메서드를 재정의합니다. Animator에 값을 쓴 뒤 `OnParameterChangedFloat`/`Int`/`Bool` 이벤트를 발생시키며, OSC는 이 이벤트를 받아 값을 외부로 보냅니다. 착용자의 클라이언트에서는 AAS 페이로드의 해당 슬롯도 갱신하고 변경 사항을 표시합니다. 이름이 로컬 전용 접두사 `#`으로 시작하거나, 트리거 타입이거나, 동기화 비트 한도를 초과했거나, 아바타에서 Advanced Avatar Settings가 꺼져 있으면 동기화 슬롯이 없으므로 페이로드 갱신을 건너뜁니다. 트리거가 페이로드에 반영되는 경우는 없습니다. 페이로드를 구성하는 레이아웃은 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)에 나와 있습니다.

## 중복 값 쓰기 생략 [#repeated-values-are-skipped]

게임은 부동 소수점, 정수, 불리언 파라미터마다 마지막으로 쓴 값을 기억합니다. 클립 오버라이드 적용 후처럼 게임이 Animator를 직접 초기화하기 전까지는 Animator의 현재 값을 확인하지 않고, 기억해 둔 값과 같으면 쓰기를 건너뜁니다. 이때 변경 이벤트가 발생하지 않으며 AAS 페이로드도 갱신하지 않습니다. 그사이 접촉, 센서 또는 Lua의 `Animator` 설정 메서드가 값을 바꿨어도 `SetParameter`, `ChangeAnimatorParam`, Animator 드라이버를 통해 이전 값을 다시 쓰면 아무 동작도 하지 않습니다. 트리거는 예외로, 값을 쓸 때마다 발동합니다. 2026.4.0 이전에는 모든 쓰기가 Animator에 반영되었습니다.

## OSC 값 전달 [#osc-dispatch]

`OSCAvatarModule`은 값의 타입별로 큐를 하나씩 등록하며, 각 큐의 처리 함수는 이름 해시로 파라미터를 찾은 뒤 `ParameterChangeSource.OSC`를 지정해 `ChangeAnimatorParam`을 호출합니다.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

불리언 값은 `1` 또는 `0`으로 전송됩니다. 모드에서 수신한 OSC 메시지가 파라미터에 값을 쓰는 동작을 감시하려면 정적 콜백 `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter`, `OnIncomingAvatarNullOSCParameter`를 사용합니다.
