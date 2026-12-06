---
title: 월드 설정
description: "CVR.WorldSettings로 프롭이나 원격 플레이어가 로컬 사용자에게 보이지 않도록 설정하는 방법을 설명합니다."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

월드 연출 중에 프롭이나 다른 플레이어가 로컬 사용자에게 잠시 보이지 않게 하려면 월드 스크립트에서 `CVR.WorldSettings`를 사용합니다. 실제로 동작하는 메서드는 `SetPropVisibility(bool)`과 `SetPlayerVisibility(bool)` 두 가지로, 표시 여부를 바꾸면 로컬 사용자에게 보이는 대상과 해당 사용자가 할 수 있는 행동이 함께 달라집니다. 두 메서드는 월드 스크립트에만 바인딩되므로 프롭이나 아바타 스크립트에서 호출하면 스텁이 실행되어 아무 동작도 하지 않습니다.

## API 선언 [#shape]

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

스텁에 있는 `SetPropUsability`, `SetPenVisibility`, `SetPenUsability`는 모두 주석 처리되어 있으며, 호스트 바인딩도 없어 호출할 수 없습니다.

## 호스트 바인딩 [#host-bindings]

| 임포트 (`CVR` 모듈) | 소유자 | 범위 | 게임이 호출하는 메서드 |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`WorldSettingsBindings`는 `BindingManager.BindWorld`에서만 등록하고 `BindProp`에서는 등록하지 않기 때문에 두 메서드는 월드 스크립트에서만 사용할 수 있습니다. 링커별 차이는 [API 레퍼런스](index.md#world-linker-versus-prop-linker)에 나와 있습니다.

## 프롭 표시 여부 [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

스텁 문서에 따르면 프롭 표시를 끈 동안에는 로컬 사용자가 프롭을 소환할 수 없으며, 다른 사용자가 소환한 프롭도 보이지 않습니다. 이미 소환된 프롭은 로드된 채 비활성화되고, 프롭 다운로드와 인스턴스 생성은 일시 중지됩니다.

이 설정은 호출한 클라이언트에만 적용되지만 월드 스크립트 자체는 모든 클라이언트에서 실행되므로, 조건 없이 호출하면 인스턴스에 있는 모든 사용자의 클라이언트에 각각 적용됩니다.

## 플레이어 표시 여부 [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

스텁 문서에 따르면 플레이어 표시를 끈 동안에는 로컬 사용자에게 다른 플레이어가 보이지 않으며 음성 대화도 할 수 없습니다. 다른 플레이어에게는 로컬 사용자가 계속 보이고, 프롭과 펜은 이전과 같이 동작합니다.

## 설정값 관리 [#notes]

두 설정 모두 현재 값을 읽는 접근자나 값이 바뀔 때 발생하는 이벤트를 제공하지 않으므로, 설정한 값은 스크립트의 필드에 따로 기록해 둡니다.

월드가 언로드되면 `WorldLoader`가 두 설정을 표시 상태로 되돌리므로 다음 월드에 설정이 넘어가지 않습니다. 같은 월드에서는 값을 다시 바꿀 때까지 설정이 유지되므로 연출이 끝나는 시점에 표시 여부를 `true`로 되돌립니다.

## 소스 [#source]

| 타입 | 역할 |
| --- | --- |
| `CVR.WorldSettings` | C# API 선언과 주석 처리된 메서드 |
| `WasmScripting.WorldSettingsBindings` | CCK 호스트 바인딩 |
| `WorldSettingsBindings` | 게임 호스트 바인딩 |

## 관련 문서 [#related]

CVR 임포트 목록은 [CVR 호스트 함수](cvr-bindings.md)에, 스크립트의 접근 규칙은 [권한](../permissions.md)에 나와 있습니다.
