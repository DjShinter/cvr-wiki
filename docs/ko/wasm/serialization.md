---
title: 직렬화
description: "Inspector에서 설정한 값이 런타임까지 유지되는 WasmBehaviour 필드와, 특성으로 직렬화 대상을 지정하는 방법을 설명합니다."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Unity Inspector에서 설정한 `WasmBehaviour`의 필드 값은 빌드할 때 초기값으로 직렬화되며, 런타임에 비헤이비어 인스턴스를 생성할 때 WASM 게스트가 그 값을 역직렬화합니다. 지원 타입의 공개 필드는 기본으로 직렬화되며, 비공개 필드나 커스텀 클래스는 `[WasmSerialized]`로 포함하고 공개 필드는 `[NonWasmSerialized]`로 제외할 수 있습니다.

## 기본 직렬화 조건 [#default-behavior]

특성을 붙이지 않은 필드가 직렬화되려면 공개 인스턴스 필드이면서 타입이 아래 표의 지원 목록에 있어야 합니다. 공개 인스턴스 필드는 `WasmBehaviour`의 하위 클래스에 직접 선언되어 있거나, 해당 필드에 이르는 참조 경로의 클래스가 모두 직렬화 대상이어야 합니다. 지원 타입은 `WasmSerializedAttribute`의 문서 주석을 기준으로 정리했습니다.

| 분류 | 지원 타입 |
| --- | --- |
| C# 기본 타입 | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity 오브젝트 | `UnityEngine.Object`를 상속하는 타입(`GameObject`, `Component`, `ScriptableObject`, 에셋) |
| 컨테이너 | `T[]`, `IList<T>`, `IDictionary<K,V>`의 타입 인수인 `T`, `K`, `V`도 각각 직렬화할 수 있어야 합니다. |

Unity 구조체(`Vector3`, `Quaternion`, `Color`, `Bounds` 등)는 WASM에 바인딩되어 있으면 다른 Unity 타입과 같은 경로로 직렬화할 수 있으며, 일반적으로 쓰는 구조체는 이미 바인딩되어 있습니다.

## 직렬화 특성 [#the-attributes]

두 특성은 `WasmScripting` 네임스페이스에 정의되어 있으며, 정규화된 이름은 각각 `WasmScripting.WasmSerializedAttribute`와 `WasmScripting.NonWasmSerializedAttribute`입니다.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### 필드의 `[WasmSerialized]` 특성 [#wasmserialized-on-a-field]

이 특성을 붙인 비공개 필드도 직렬화에 포함됩니다.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### 클래스의 `[WasmSerialized]` 특성 [#wasmserialized-on-a-class]

Unity 타입이 아닌 커스텀 클래스의 필드까지 직렬화하려면 클래스 선언에 이 특성을 붙입니다. 특성이 없으면 직렬화기는 그 인스턴스를 가리키는 참조까지만 확인하고 내부 필드는 건너뜁니다.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### 공개 필드의 `[NonWasmSerialized]` 특성 [#nonwasmserialized-on-a-public-field]

임시 UI 상태나 디버그 상태를 직렬화하지 않으려면 해당 공개 필드에 이 특성을 붙입니다.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## 직렬화 시점 [#when-serialization-happens]

1. 빌드할 때는 `WasmBuildProcessor.BuildScripts`에서 씬에 있는 각 `WasmBehaviour`에 대해 `WasmSerializer.SerializeBehaviour(component, eventContext)`를 호출합니다. Inspector에 설정한 값을 `WasmSerializedObject`에 `references[]`와 바이너리 데이터로 담아 교체 컴포넌트의 `WasmRuntimeBehaviour.serializationData`에 저장합니다.
2. 런타임에 VM을 초기화할 때는 `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)`를 호출해 비헤이비어마다 WASM 핸들을 부여합니다. 이어서 `MarshalSerializedObject(vmData)`로 직렬화된 바이너리 데이터를 게스트 메모리에 복사해 포인터를 얻고, `_deserializeInstance(handle, ptr)`를 호출해 게스트에 그 데이터로 필드 상태를 복원하도록 요청합니다.

직렬화 데이터에는 Unity 오브젝트를 가리키는 참조 배열인 `references[]`도 들어 있으므로, GameObject와 Component 필드는 빌드할 때 참조한 오브젝트를 런타임에도 계속 가리킵니다.

## 직렬화로 보존되지 않는 데이터 [#what-does-not-survive-serialization]

| 데이터 | 직렬화 결과와 이유 |
| --- | --- |
| 지원 목록에 없는 타입이면서 `[WasmSerialized]`도 붙이지 않은 필드 | 역직렬화한 뒤에는 값이 항상 null입니다. |
| 메서드 안의 지역 변수 | 런타임에만 존재하므로 빌드할 때 저장할 값이 없습니다. |
| 정적 필드 | 인스턴스별 값으로 저장하지 않습니다. 게스트의 전역 상태이므로 여러 비헤이비어에서 같은 값을 쓰지만 VM을 다시 시작하면 그 값은 유지되지 않습니다. |
| 델리게이트, 함수 포인터, 원시 네이티브 포인터 | 직렬화를 거쳐 런타임으로 옮겨지지 않습니다. |

## Unity 이벤트 재연결 [#unityevents]

빌드 과정에서는 Unity Inspector에서 등록한 영구 호출의 대상만 다시 연결합니다. `Button.onClick`에 등록한 호출 등이 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`를 가리키도록 바뀌며, 처음 직렬화한 `m_Arguments`와 `m_Mode`의 상태는 유지됩니다. 연결 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.

## 직렬화 마커 인터페이스 [#interface]

직렬화기는 마커 인터페이스 `IWasmSerialized`의 구현 여부로 직렬화 대상을 판별하며, `WasmScripting.IWasmSerialized`와 `IWasmSerialized` 두 형태를 모두 지원합니다. `WasmBehaviour`는 이 인터페이스를 암시적으로 구현합니다.

## 데이터별 설정 방법 [#practical-guidance]

| 데이터 | 설정 방법 |
| --- | --- |
| Inspector에 표시할 데이터 | 값을 보존하면서 Inspector에서도 쉽게 편집할 수 있도록 공개 필드로 선언합니다. |
| 플레이 세션이 바뀌어도 값을 보존해야 하는 비공개 보조 필드 | `[WasmSerialized]`를 붙여 직렬화합니다. |
| `Start` 또는 `OnEnable`에서 다시 구성하는 캐시나 UI 상태 | 공개 필드에는 `[NonWasmSerialized]`를 붙여 제외하고, 비공개 필드는 `[WasmSerialized]`를 붙이지 않은 상태로 둡니다. |
| 커스텀 데이터 타입 | 클래스 선언에 `[WasmSerialized]`를 붙입니다. 클래스 안의 각 필드는 공개 여부와 특성에 따라 기본 규칙대로 처리됩니다. |

## 관련 문서 [#related]

[WASM 스크립트 작성](authoring.md)에서는 일반적인 스크립트 작성 과정에서 이 특성을 어디에 쓰는지 설명하며, [런타임 생명 주기](runtime-lifecycle.md)에는 `_deserializeInstance`가 호출되는 경로가 나와 있습니다. 직렬화 전이나 역직렬화 후에 상태를 변환하는 방법은 [이벤트](events.md)의 `OnBeforeSerialize`와 `OnAfterDeserialize` 훅 설명에 나와 있습니다.
