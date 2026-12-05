---
title: 4.0.0 릴리스 빌드
description: 4.0.0 Release-WASM.28부터 Release-WASM.34까지의 WASM CCK 빌드 변경 기록입니다.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

CCK 4.0.0의 `Release-WASM.N` 빌드를 정리했습니다. 이 기간의 가장 큰 변경은 직렬화기를 개편한 Release-WASM.32입니다.

## 4.0.0-Release-WASM.28

`CCK_4.0.0_Release-WASM.28.unitypackage`라는 이름으로 배포된 첫 빌드입니다. 파일명에 `Preview.N` 접두사가 빠졌습니다. 공지에는 브랜치와 빌드 ID가 없었습니다.

**개발자 공지** 예외 출력이 한결 읽기 쉬워졌습니다. 이제 모든 예외를 `ToString` 출력을 개선한 `ScriptException`으로 감쌉니다. 출력에는 소스 파일 경로, 줄 번호, 예외가 발생한 소스 줄, 각 프레임이 표시된 호출 스택이 포함됩니다.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[확인됨]** `CCK_4.0.0_Preview.27-WASM.27.unitypackage`와 `CCK_4.0.0_Release-WASM.28.unitypackage`를 비교하면 CCK 소스에서 실제로 달라진 부분은 `WasmBuildUtility`뿐입니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK는 사용할 런타임 모듈 버전만 바꿨습니다. 예외를 감싸는 로직은 자동으로 다운로드되는 WASM 모듈(`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`)에 있습니다. 따라서 CCK 패키지 소스에서는 `ScriptException`을 찾을 수 없습니다.

해시가 달라진 나머지 항목(`*Links` 파일 약 194개와 `RegisterLinks.TMPro`)은 바인더가 다시 생성한 결과물입니다. 줄 단위로 비교하면 WASM.27과 같고 파일 메타데이터만 바뀌었습니다. WASM.27과 WASM.28 사이에 추가되거나 제거된 파일은 없으며 두 버전 모두 1135개 항목을 담고 있습니다.

**[미공지]** 패키지 이름이 `CCK_4.0.0_Preview.27-WASM.27.unitypackage`에서 `CCK_4.0.0_Release-WASM.28.unitypackage`로 바뀌었습니다. 개발자 공지에는 언급되지 않았지만 아카이브에서 `Preview.N` 접두사가 빠진 첫 빌드입니다.

## 4.0.0-Release-WASM.29

Exterrata가 2026-05-12에 게시했습니다. 브랜치와 빌드 ID는 공개되지 않았습니다.

**개발자 공지** 프로젝트의 코드가 많을 때 예외 처리가 제대로 동작하지 않던 문제를 수정했습니다.

WASM.28에 도입된 `ScriptException`의 후속 수정입니다. 게스트 모듈이 크면 예외를 감싸는 새 코드가 제대로 동작하지 않았습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.28.unitypackage`와 `CCK_4.0.0_Release-WASM.29.unitypackage`를 비교하면 바뀐 파일은 `WasmBuildUtility`뿐입니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

이번에는 `*Links`를 다시 생성한 파일이 **하나도 없습니다**. WASM.28과 바인딩 목록이 바이트 단위로 같습니다. 예를 들어 `AnimatorLinks`의 해시도 그대로입니다. 추가와 제거는 각각 0개이며 두 버전 모두 1135개 항목을 담고 있습니다. 수정 사항은 모두 CCK가 지정한 런타임 모듈 `0.0.67`에 들어 있습니다.

## 4.0.0-Release-WASM.30

Exterrata가 2026-05-12에 게시했습니다. WASM.29가 게시된 지 약 3시간 뒤였으며, 브랜치와 빌드 ID는 공개되지 않았습니다.

**개발자 공지** Unity 수학 타입이 제대로 동작하지 않던 여러 문제를 수정했습니다.

대상은 Preview.16-WASM.19에서 모듈에 추가된 `Unity.Mathematics` 타입(`float3`, `quaternion` 등)입니다. 이 타입을 게스트와 호스트 사이에서 마샬링할 때 문제가 생겼습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.29.unitypackage`와 `CCK_4.0.0_Release-WASM.30.unitypackage`를 비교하면 .28에서 .29로 넘어갈 때와 패턴이 같습니다. `WasmBuildUtility`만 바뀌었습니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

바인더가 다시 생성한 파일은 없고 추가·제거된 파일도 0개입니다. 항목은 1135개입니다. 수정 사항은 런타임 모듈 `0.0.68`에 들어 있습니다.

**[관찰됨]** WASM.28, .29, .30은 모두 런타임 모듈 버전만 올렸습니다(`0.0.66`에서 `0.0.67`, 이어서 `0.0.68`). CCK 패키지 소스에서 동작에 영향을 주는 변경은 버전을 지정하는 한 줄뿐입니다. 따라서 WASM.28 기준의 [바인딩 목록](/wasm/api/bindings-surface/)은 .29와 .30에도 그대로 적용됩니다. 아래의 WASM.31에서 .28 이후 처음으로 바인딩 목록이 달라졌습니다.

## 4.0.0-Release-WASM.31

브랜치는 `feature_wasm`이며 빌드 ID는 **23402374**입니다. NotAKid가 게시했습니다.

**개발자 공지** `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve`, `UnityEngine.WheelCollider` 타입과 `UnityEngine.RequireComponent` 특성을 바인딩했습니다. 대상 속성이 대상 `Behaviour` 자체에 있을 때도 올바르게 처리하도록 Unity 이벤트 재연결 방식을 바꿨습니다. 이 수정은 주로 `enabled`를 대상으로 할 때 영향을 줍니다. 일부 지원되지 않는 이벤트는 잘못 재연결되는 대신 아무 동작도 하지 않습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.30.unitypackage`와 `CCK_4.0.0_Release-WASM.31.unitypackage`를 비교하면 **파일 3개**가 추가됐습니다.

| 파일 | 설명 |
| --- | --- |
| `JointSpringLinks` | 자동으로 생성됩니다. `JointSpringLink.BindFunctions`를 통해 `RegisterLinks.UnityEngine`에 등록됩니다. |
| `WheelColliderLinksManual` | 직접 작성한 코드입니다. `WheelFrictionCurve`도 여기서 바인딩하므로 별도의 `WheelFrictionCurve` 파일은 없습니다. |
| `WheelHitLinksManual` | 직접 작성한 코드입니다. `WheelCollider.GetGroundHit`가 반환하는 구조체를 바인딩합니다. 개발자 공지에는 이름이 **빠졌지만** 같은 빌드에 포함됐습니다. |

따라서 바인딩된 타입은 `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`까지 **4개** 늘었습니다. [바인딩 목록](/wasm/api/bindings-surface/)의 타입 수는 285개에서 289개로 늘었습니다.

**동작에 영향을 주는 소스 변경**은 이벤트 재연결을 수정한 `WasmBuildProcessor`, 새 타입과 `RequireComponent` 특성의 등록 및 접근을 처리하는 `BindingManager`, `TypeMap`, `WasmAccessManager`, 그리고 `RegisterLinks.UnityEngine`과 `RegisterLinks.CVR`에 있습니다. `Assembly-CSharp.dll`에는 `WheelFrictionCurve`를 사용하는 새 CCK 컴포넌트 `ABI.CCK.Components.CVRWheelController`가 추가됐습니다.

새 타입이 들어가면 기존 타입 ID가 바뀌므로 바인더가 `*Links` 파일 126개를 다시 생성했습니다. 제거된 파일은 0개이고 항목은 1135개에서 1138개로 늘었습니다. 런타임 모듈 버전은 `0.0.68`에서 **`0.0.71`**로 올랐습니다. `0.0.69`와 `0.0.70`은 내부 버전입니다.

**[관찰됨]** `WheelCollider`와 `WheelHit`는 `Debug`, `GameObject`, `GraphicsBuffer`, `Object`처럼 **직접 작성한** 호환 코드(`*LinksManual`)로 바인딩합니다. 소스 생성기로는 자동 바인딩할 수 없습니다. 예를 들어 WheelCollider에는 `out` 파라미터를 받는 오버로드인 `GetGroundHit(out WheelHit)`가 있습니다. `RequireComponent`는 호출 가능한 타입이 아닌 특성이므로 타입 목록에는 나오지 않지만, 빌드에서 컴포넌트 요구 사항을 검사할 때는 인식합니다.

## 4.0.0-Release-WASM.32

공지에 `Build ID`가 없었습니다. 개발자 공지 원문이 남아 있지 않아 WASM.31과 패키지를 비교해 이 절을 작성했습니다.

**확인한 변경 사항**은 `CCK_4.0.0_Release-WASM.31.unitypackage`와 `CCK_4.0.0_Release-WASM.32.unitypackage`를 비교한 전체 결과입니다.

**CCK 기본 버전이 `4.0.0`에서 `4.0.1`로 바뀌었습니다.** `CVRCommon`의 변경 사항입니다.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

기존 정적 속성 `CCK_UNITYPACKAGE_NAME`을 `GetUnityPackageName(bool isWasm = false)` 메서드로 바꿨습니다. WASM 도구에서 호출하면 `_WASM` 접미사를, 릴리스 유형이 `Preview`이면 `.<PreviewNumber>` 접미사를 붙입니다. 그래서 **다음 프리뷰 빌드**의 파일명은 `CCK_WASM_4.0.1_Preview.1.unitypackage`가 될 수 있습니다. 이전에는 `CCK_4.0.0_Preview.N-WASM.M.unitypackage` 형식을 사용했습니다. 이 시기의 `Release` 빌드는 `CCK_4.0.0_Release-WASM.<n>.unitypackage` 파일명을 유지합니다. `ReleaseType == Release`일 때는 프리뷰 번호를 붙이지 않는 분기로 들어가기 때문입니다.

**`WasmSerializer`는 Unity의 null 비교 동작에 맞게 다시 작성했습니다.** 오브젝트 타입 필드는 이제 다음과 같이 처리합니다.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

여기 있는 `return`은 아래의 WASM.33에서 `continue`로 바뀝니다. 이전 구현은 직접 `UnityEngine.Object`로 캐스팅하고 `obj == null`로 검사했습니다. 이 때문에 Unity에서 이미 제거됐지만 실제 참조는 null이 아닌 오브젝트가 별다른 표시 없이 직렬화를 통과했습니다.

**`WasmSerializedObject`의 구조가 바뀌었습니다.** 약 40줄 분량의 변경입니다. 이제 참조는 래퍼로 감쌉니다. 아래의 빌드 프로세서 변경에서 확인할 수 있습니다.

**`WasmBuildProcessor`의 참조 재연결** `serializedObject.references[i]` 배열의 항목은 이제 `.Value` 속성을 제공하는 래퍼입니다. 참조를 바꾸는 코드는 다음과 같습니다.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

참조를 받는 타입은 `object`로 넓어졌습니다. 확인한 `WasmBehaviour b`에서 인스턴스 ID를 읽고 새 참조를 `.Value`에 대입합니다. 직렬화된 오브젝트를 로드하는 런타임도 이 필드를 읽을 때 `.Value`를 거쳐야 합니다.

**`CVRLineRendererHelper` 메뉴 이름 수정**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

이전 릴리스에서 `CVRLeg`의 메뉴 이름을 복사하면서 생긴 오타를 수정했습니다.

**`WasmSourceGenerator.dll`**이 갱신됐습니다. 바이너리라 텍스트로 비교할 수는 없습니다. 새 `.Value` 래퍼와 직렬화기의 변경에 맞춰 갱신한 것으로 보입니다.

다음 파일은 다시 생성되면서 해시가 달라졌지만 줄 단위로는 동일합니다. `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`입니다.

런타임 모듈 버전은 `0.0.71`에서 **`0.0.72`**로 한 단계 올랐습니다. `*Links` 파일 127개가 다시 생성됐습니다. 추가와 제거는 각각 0개이며 항목은 1138개입니다.

**[관찰됨]** WASM.31과 바인딩 목록이 같습니다. 추가되거나 제거된 `*Links` 파일이 없으므로 WASM.31 기준의 [바인딩 목록](/wasm/api/bindings-surface/)(289개 타입)을 그대로 참고할 수 있습니다.

## 4.0.0-Release-WASM.33

WASM.32의 긴급 수정 빌드입니다. `Build ID`는 공개되지 않았고 개발자 공지 원문은 남아 있지 않습니다.

**확인한 변경 사항**은 두 파일을 줄 단위로 비교한 결과입니다.

**`WasmSerializer`에서 `return`을 `continue`로 바꿨습니다.** WASM.32의 null 처리 코드는 배열과 리스트를 직렬화할 때 각 요소를 처리하는 루프 안에서 `return`을 사용했습니다.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

`return`을 쓰면 리스트에서 처음으로 null인 요소를 만났을 때 직렬화 *전체*가 중단되어 이후 요소는 아무 표시 없이 누락됐습니다. 배열에 null이 있으면 저장 데이터가 해당 위치에서 잘렸습니다. `continue`는 그 요소만 건너뜁니다. **.32와 .33에서 사용자에게 가장 직접적으로 영향을 준 변경입니다.** .32로 올린 뒤 저장 데이터에서 항목이 사라졌다면 이 버그가 원인입니다.

**`WasmBuildProcessor`는 모든 비헤이비어를 한 번씩 미리 직렬화하고 결과를 조회합니다.** 이전에는 다음 코드를 각 대상에서 직접 실행했습니다.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

이제 다음과 같이 처리합니다.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

비헤이비어마다 정확히 한 번 직렬화하고 그 결과를 재사용합니다. 같은 작업을 반복할 필요가 없고, 직렬화기 상태에 따라 결과가 달라지더라도 대상마다 다른 데이터가 들어가는 일을 막을 수 있습니다.

**[확인됨]** 런타임 모듈 버전은 **`0.0.72`**로 유지됩니다. `WasmBuildUtility`는 바뀌지 않았습니다. WASM.33은 CCK 에디터만 수정했으므로 수정 사항을 쓰기 위해 런타임을 새로 빌드할 필요가 없습니다.

**[관찰됨]** WASM.31과 .32에 비해 바인딩 목록이 달라지지 않았습니다. 기존 바인딩 목록 페이지를 그대로 참고할 수 있습니다.

## 4.0.0-Release-WASM.34

Exterrata가 2026-06-13에 게시했습니다. 빌드 ID는 공개되지 않았습니다.

**개발자 공지** 이번에는 `UnityEngine.AnimationCurve`가 올바르게 직렬화되도록 수정했습니다. 호환성에 영향을 주는 변경 사항이므로 모든 WASM 콘텐츠를 다시 빌드해야 합니다.

파일 두 개가 바뀌었습니다.

**[확인됨]** **`AnimationCurve`와 `Gradient` 참조가 올바르게 직렬화됩니다.** `WasmSerializedObject.ReferenceEntry`에 `AnimationCurve`와 `Gradient` 전용 `[SerializeField]` 슬롯과 새 `ReferenceKind` 값 두 개를 추가했습니다. 이전에는 이 값이 `[SerializeReference]`가 붙은 관리형 오브젝트 슬롯에 들어갔지만 Unity는 이 타입을 해당 슬롯에 저장하지 않습니다. 소스 주석에서는 이를 "yet more unity edge cases"라고 부릅니다. 런타임에서 `WasmBehaviour`의 커브나 그라데이션 필드가 비어 있었다면 이 수정으로 해결됩니다.

런타임 모듈 버전은 `0.0.72`에서 **`0.0.73`**으로 올랐습니다.
