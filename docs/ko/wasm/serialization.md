---
title: 직렬화
description: "WASM 스크립트 필드에 전달되는 Inspector 값: 지원 타입, 오브젝트 및 에셋 참조, UnityEvent 필드, 저장되지 않는 데이터."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Unity Inspector에서 스크립트에 설정한 값은 빌드할 때 저장되며, 콘텐츠가 로드되면 게임에서 `Awake`가 실행되기 전에 해당 필드에 값을 복원합니다. 직렬화의 역할은 에디터에서 설정한 값을 게임으로 전달하는 데 한정됩니다. 스크립트 실행 중 변경된 값은 저장되지 않으며 로드할 때마다 Inspector 값으로 다시 시작합니다. 다음 방문까지 데이터를 보존하려면 월드 스크립트에서 [파일 저장소](file-storage.md)를 사용해 기록해야 합니다.

## 직렬화 대상 필드 [#which-fields-are-included]

| 필드 | 직렬화 여부 |
| --- | --- |
| 지원 타입의 `public` 인스턴스 필드 | 포함됩니다. 단, `[NonWasmSerialized]` 또는 `[System.NonSerialized]`가 붙은 필드는 제외합니다. |
| `private`, `protected` 또는 `internal` 필드에 `[SerializeField]`를 붙인 경우 | 포함되며 Unity Inspector에도 표시됩니다. |
| `private` 필드에 `[WasmSerialized]`를 붙인 경우 | 포함되지만 Unity에서 필드를 표시하거나 저장하지 않으므로 빌드 시점에 에디터에서 필드에 들어 있는 값만 전달됩니다. |
| `static` 및 `const` 필드 | 제외 |
| 속성(자동 구현 속성 포함) | 제외 |
| `public readonly` 필드 | `CS0192` 오류로 빌드에 실패합니다. `[NonWasmSerialized]`를 추가하거나 `readonly`를 제거합니다. |

Inspector에서 편집할 비공개 필드에는 일반적인 Unity 스크립트와 마찬가지로 `[SerializeField]`를 사용합니다. `[WasmSerialized]`는 `OnBeforeSerialize` 등에서 에디터가 계산한 값을 전달할 때만 유용합니다.

직렬화 대상에서 제외된 필드도 게임에서 초기값을 갖습니다. 게임은 저장된 값을 적용하기 전에 `new`로 스크립트를 생성하므로 필드 초기화 코드나 생성자에서 지정한 값이 들어 있습니다.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## 지원 타입 [#supported-types]

| 분류 | 타입 |
| --- | --- |
| C# 값 | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` 및 모든 `enum` |
| Unity 값 | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity 오브젝트 | `GameObject`, 직접 작성한 다른 스크립트를 포함한 모든 컴포넌트, `Material`, `Mesh`, `Texture2D`, `AudioClip` 등의 에셋 |
| 커브 | `AnimationCurve`, `Gradient` |
| 이벤트 | `UnityEvent`는 컴파일되고 Inspector에서 리스너도 유지되지만 현재 CCK에서는 실행되지 않습니다([UnityEvent 필드](#unityevent-fields) 참고). |
| 커스텀 타입 | `[Serializable]`과 `partial`을 지정한 클래스 및 구조체(아래 설명 참고) |
| 컬렉션 | 위 타입으로 구성된 모든 `T[]` 및 `List<T>` |

다음 타입은 지원하지 않으며 해당 타입의 필드는 경고 없이 건너뜁니다. `decimal`, `Dictionary`와 그 밖의 컬렉션 타입, 배열이나 리스트를 요소로 갖는 배열 또는 리스트(`int[][]`, `List<int[]>`), 직접 작성한 제네릭 클래스, 인터페이스 타입의 필드가 이에 해당합니다. `UnityEvent<T>`는 컴파일 자체가 되지 않습니다.

## 커스텀 클래스 및 구조체 [#your-own-classes-and-structs]

클래스나 구조체에 `[System.Serializable]`과 `partial`을 지정합니다. Unity에서 해당 타입을 Inspector에 표시하려면 `[Serializable]`이 필요하며, 빌드 과정에서 저장에 필요한 코드를 `partial` 클래스 또는 구조체의 나머지 부분에 생성합니다. 클래스에 `[WasmSerialized]`를 붙여도 빌드에서 사용할 수 있지만 이 경우 Unity에서 필드를 표시하거나 저장하지 않으며, 구조체에는 이 특성을 붙일 수 없습니다.

해당 타입의 모든 인스턴스 필드가 앞에서 설명한 직렬화 조건을 충족해야 합니다. 지원 타입의 공개 필드거나 `[SerializeField]`가 붙어 있어야 합니다. 비공개 보조 필드, `[NonSerialized]` 또는 `[NonWasmSerialized]`가 붙은 필드, 자동 구현 속성이 하나라도 있으면 타입 전체가 지원 대상에서 제외되며 이 타입을 사용하는 모든 필드는 경고 없이 건너뜁니다. 보조 상태는 스크립트 자체에 보관하거나 직렬화하지 않을 별도 타입에 보관합니다. 메서드, `static` 필드, `const` 필드는 있어도 됩니다.

## 오브젝트 및 에셋 참조 [#references-to-objects-and-assets]

참조 필드는 게임 내 오브젝트의 핸들을 보관합니다([WASM 스크립트 실행 방식](architecture.md#object-references-are-handles) 참고). 참조 대상에 따라 할 수 있는 작업이 달라집니다.

| 필드의 참조 대상 | 게임 내 동작 |
| --- | --- |
| 스크립트가 속한 콘텐츠 안의 오브젝트 또는 컴포넌트 | 실제 오브젝트를 가리키는 참조로, 값을 읽고 변경할 수 있습니다. |
| 직접 작성한 다른 스크립트 | 해당 스크립트 오브젝트 자체를 참조하며 필드와 메서드를 사용할 수 있습니다. |
| 머티리얼, 메시, 텍스처, 오디오 클립 등의 에셋 | 값을 읽고 변경할 수 있는 참조입니다. |
| 프로젝트의 프리팹 에셋 | 사용할 수 없습니다. `Instantiate`를 포함해 접근 검사를 거치는 모든 호출이 실패합니다. 대신 씬이나 프롭에 배치한 복제본을 참조합니다. |
| 직접 작성한 ScriptableObject | 지원하지 않습니다. 모듈에 해당 에셋의 클래스나 데이터가 포함되지 않으므로 공유 데이터는 스크립트에 보관합니다. |

`AnimationCurve`와 `Gradient` 필드는 게임에 존재하는 복제본을 직접 참조하므로 `speedCurve.Evaluate(t)`는 게임으로 전달되는 호출입니다. 자주 계산한다면 결과를 캐시에 저장합니다.

## UnityEvent 필드 [#unityevent-fields]

`public UnityEvent` 필드는 컴파일되고 Inspector에 일반적인 이벤트 목록도 표시되지만 현재 CCK에서는 빌드할 때 여기에 추가한 리스너를 연결하지 않습니다. 어떤 리스너를 등록했든 필드에서 `Invoke()`를 호출해도 아무 동작도 하지 않으며 빌드와 게임 모두 경고를 표시하지 않습니다. 다른 스크립트를 참조하는 필드 등을 이용해 필요한 메서드를 스크립트에서 직접 호출합니다.

반대로 UI 버튼이나 CVR Interactable에서 스크립트를 호출하는 경우에는 인수를 전달할 수 있습니다. 자세한 방법은 [Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md)에 나와 있습니다.

## 직렬화 전후의 코드 실행 [#running-code-around-serialization]

직렬화 전후에 코드를 실행할 수 있는 이벤트가 두 가지 있습니다. `OnBeforeSerialize`는 빌드 중 Unity 에디터에서 값을 읽기 직전에 실행되므로 빌드 결과에 포함할 데이터를 계산할 수 있습니다. `OnAfterDeserialize`는 게임에서 값이 적용된 직후, `Awake` 전에 실행됩니다. `OnAfterDeserialize`에서 예외가 발생하면 모듈 전체가 중단되므로 코드를 단순하게 유지합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspector 특성 [#inspector-attributes]

모듈에서 인식하는 Unity 특성은 필드에 붙일 수 있는 `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]`와 클래스에 붙일 수 있는 `[RequireComponent]`, `[DefaultExecutionOrder]`입니다(마지막 특성은 컴파일되지만 효과가 없습니다. [실행 순서](events.md#execution-order) 참고). `[TextArea]`, `[Min]`, `[ContextMenu]`, `[FormerlySerializedAs]` 같은 다른 Unity 특성은 Unity에서는 컴파일되지만 WASM 빌드에서는 `CS0246` 오류가 발생합니다. 에디터에서 사용해야 한다면 `#if !CVR_SCRIPTING_ENVIRONMENT` 조건 안에 넣습니다([WASM 스크립트 작성](authoring.md#compile-defines) 참고).

## 저장되지 않는 데이터 [#what-is-not-saved]

| 데이터 | 동작 |
| --- | --- |
| 스크립트 실행 중 변경한 값 | 콘텐츠가 언로드되면 사라집니다. 월드 데이터는 [파일 저장소](file-storage.md)에 저장합니다. |
| 다른 클라이언트의 상태 | 나중에 들어온 플레이어를 포함해 모든 클라이언트가 Inspector 값으로 시작합니다. 상태는 [네트워킹](networking.md)으로 전송합니다. |
| `Instantiate` 호출 시 원본의 필드 값 | 복제본의 스크립트에는 빌드할 때 저장한 Inspector 값이 적용됩니다. `Instantiate` 호출 후 복제본에 필요한 값을 설정합니다. |
| `static` 필드 | 하나의 콘텐츠에 속한 모든 스크립트에서 공유하며 콘텐츠를 로드할 때마다 초기화됩니다. |
| 지원하지 않는 타입의 필드 | 필드 초기화 코드에서 지정한 값이 들어 있습니다. |

## 관련 문서 [#related]

[WASM 스크립트 작성](authoring.md)에는 스크립트를 작성할 때 이러한 특성을 어떻게 사용하는지, [스크립트 생명 주기](runtime-lifecycle.md)에는 값이 적용되는 시점, [이벤트](events.md)에는 전체 이벤트 목록이 나와 있습니다.
