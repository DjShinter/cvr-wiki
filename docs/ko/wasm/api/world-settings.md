---
title: 월드 설정
description: "CVR.WorldSettings를 사용하면 월드 스크립트에서 로컬 사용자에게 프롭이나 원격 플레이어를 숨길 수 있습니다."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

연출 중에 프롭이나 다른 플레이어를 잠시 숨기려면 월드 스크립트에서 `CVR.WorldSettings`를 사용하세요. 이 API에서 동작하는 메서드는 `SetPropVisibility(bool)`과 `SetPlayerVisibility(bool)`이며, 둘 다 로컬 사용자에게 보이는 대상과 할 수 있는 행동을 바꿉니다. 월드 스크립트에만 바인딩되며, 프롭이나 아바타 스크립트에서는 임포트가 스텁으로 채워져 호출해도 아무 일도 일어나지 않습니다.

## API 선언

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

스텁에는 `SetPropUsability`, `SetPenVisibility`, `SetPenUsability`도 들어 있지만, 주석 처리되어 있고 호스트 바인딩도 없어 호출할 수 없습니다.

## 호스트 바인딩

| 임포트 (`CVR` 모듈) | 소유자 | 범위 | 게임에서 호출하는 메서드 |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`WorldSettingsBindings`는 `BindingManager.BindWorld`에서만 등록되고 `BindProp`에서는 등록되지 않으므로 월드 스크립트에서만 사용할 수 있습니다. [API 레퍼런스](index.md#world-linker-versus-prop-linker)를 참고하세요.

## 프롭 표시 여부

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

스텁 문서에 따르면 프롭 표시를 끄는 동안 로컬 사용자는 프롭을 소환할 수 없고 다른 사용자가 소환한 프롭도 볼 수 없습니다. 이미 소환된 프롭은 비활성화되지만 로드된 상태로 남으며, 프롭 다운로드와 인스턴스 생성은 일시 중지됩니다.

이 설정은 클라이언트별로 적용됩니다. 월드 스크립트는 모든 클라이언트에서 실행되므로, 조건 없이 호출하면 인스턴스에 있는 모든 사용자의 클라이언트에 각각 적용됩니다.

## 플레이어 표시 여부

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

스텁 문서에 따르면 플레이어 표시를 끄는 동안 로컬 사용자는 다른 사용자를 볼 수 없고 음성으로 대화할 수 없습니다. 다른 사용자에게는 로컬 사용자가 계속 보이며, 프롭과 펜에는 영향이 없습니다.

## 참고 사항

두 설정 모두 접근자나 변경 이벤트를 제공하지 않으므로, 설정한 값은 스크립트의 필드에 직접 기록해 두세요.

월드가 언로드될 때 `WorldLoader`가 두 설정을 다시 표시 상태로 돌리므로 다음 월드에는 영향을 주지 않습니다. 같은 월드에 머무는 동안에는 다음에 값을 바꿀 때까지 설정이 유지됩니다. 연출이 끝나면 표시 여부를 `true`로 되돌리세요.

## 소스

| 타입 | 역할 |
| --- | --- |
| `CVR.WorldSettings` | C# API와 주석 처리된 메서드입니다. |
| `WasmScripting.WorldSettingsBindings` | CCK의 호스트 바인딩입니다. |
| `WorldSettingsBindings` | 게임의 호스트 바인딩입니다. |

## 관련 문서

[CVR 호스트 함수](cvr-bindings.md)와 [권한](../permissions.md)을 참고하세요.
