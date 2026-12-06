---
title: 4.0.0 릴리스 빌드
description: CCK 4.0.0의 WASM 빌드 Release-WASM.28부터 Release-WASM.34까지의 변경 사항입니다.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

CCK 4.0.0의 `Release-WASM.N` 빌드에서 달라진 내용을 정리합니다. 이 시기의 가장 큰 변경은 Release-WASM.32에서 이루어진 직렬화기 개편입니다.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

`CCK_4.0.0_Release-WASM.28.unitypackage`라는 새 형식의 이름으로 배포한 첫 빌드로, 파일명에서 `Preview.N` 접두사가 빠졌습니다. 공지에는 브랜치와 빌드 ID를 명시하지 않았습니다.

**개발자 공지** 예외가 어디서 발생했는지 파악하기 쉽도록 모든 예외를 `ToString` 출력이 개선된 `ScriptException`으로 감쌉니다. 아래처럼 소스 파일 경로와 줄 번호, 예외가 발생한 소스 줄을 출력하며 호출 스택은 프레임별로 표시합니다.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[확인됨]** `CCK_4.0.0_Preview.27-WASM.27.unitypackage`에서 `CCK_4.0.0_Release-WASM.28.unitypackage`로 넘어가면서 실질적으로 바뀐 CCK 소스는 `WasmBuildUtility`뿐입니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK가 지정하는 런타임 모듈 버전만 바뀌었습니다. 예외를 감싸는 코드는 자동으로 내려받는 WASM 모듈(`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`)에 들어 있으므로 CCK 패키지의 소스에서는 `ScriptException`을 찾을 수 없습니다.

콘텐츠 해시가 바뀐 나머지 항목(`*Links` 파일 약 194개와 `RegisterLinks.TMPro`)은 바인더가 다시 생성한 파일입니다. WASM.27과 줄 단위로 대조하면 내용은 모두 같고 파일 메타데이터만 달라졌습니다. 두 패키지 사이에 추가되거나 제거된 파일이 없어 항목 수는 모두 1135개입니다.

**[공지에 없음]** 패키지 이름 형식이 `CCK_4.0.0_Preview.27-WASM.27.unitypackage`에서 `CCK_4.0.0_Release-WASM.28.unitypackage`로 바뀌었습니다. 개발자 공지에서 이 변경을 따로 언급하지 않았으며, 아카이브에서 `Preview.N` 접두사가 빠진 첫 빌드에 해당합니다.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata가 2026-05-12에 게시했으며 브랜치와 빌드 ID는 공개하지 않았습니다.

**개발자 공지** 프로젝트에 코드가 많으면 예외 처리가 제대로 되지 않던 문제를 수정했습니다.

WASM.28에서 `ScriptException`을 도입한 뒤, 게스트 모듈이 크면 새 예외 래퍼가 제대로 동작하지 않는 문제가 있어 후속으로 수정했습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.28.unitypackage`와 `CCK_4.0.0_Release-WASM.29.unitypackage` 사이에 달라진 파일은 `WasmBuildUtility` 하나입니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

이번 빌드에서는 `*Links` 파일을 **하나도 다시 생성하지 않아** 바인딩 구성이 WASM.28과 바이트 단위까지 일치합니다. 예를 들어 `AnimatorLinks`의 해시도 달라지지 않았습니다. 파일을 추가하거나 제거하지 않아 두 패키지 모두 1135개 항목으로 구성되며, 수정 사항은 CCK에서 지정하는 런타임 모듈 `0.0.67`에 모두 들어 있습니다.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata가 2026-05-12에 게시한 빌드로, 같은 날 WASM.29를 올린 지 약 3시간 뒤였습니다. 브랜치와 빌드 ID는 공개하지 않았습니다.

**개발자 공지** Unity 수학 타입에서 발생하던 여러 동작 오류를 수정했습니다.

Preview.16-WASM.19에서 모듈에 추가한 `Unity.Mathematics` 타입(`float3`, `quaternion` 등)이 이후 게스트와 호스트 사이에서 올바르게 마샬링되지 않던 문제를 수정했습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.29.unitypackage`와 `CCK_4.0.0_Release-WASM.30.unitypackage`를 대조하면 .28에서 .29로 넘어갈 때와 마찬가지로 `WasmBuildUtility`만 달라졌습니다.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

바인더가 다시 생성한 파일도, 추가되거나 제거된 파일도 없어 총 1135개 항목을 유지합니다. 실제 수정 사항은 런타임 모듈 `0.0.68`에 반영했습니다.

**[분석 결과]** WASM.28부터 .30까지는 런타임 모듈 버전만 올렸습니다(`0.0.66`, `0.0.67`, `0.0.68` 순서). 세 빌드에서 동작에 영향을 주는 CCK 소스 변경이 버전을 지정하는 한 줄뿐이므로 WASM.28 기준의 [바인딩 목록](/wasm/api/bindings-surface/)은 .29와 .30에도 적용됩니다. .28 이후 바인딩 목록이 실제로 바뀐 첫 빌드는 아래의 WASM.31입니다.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid가 게시한 `feature_wasm` 브랜치의 빌드로, 빌드 ID는 **23402374**입니다.

**개발자 공지** `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve`, `UnityEngine.WheelCollider` 타입과 `UnityEngine.RequireComponent` 특성에 바인딩을 추가했습니다. Unity 이벤트를 재연결할 때 대상 속성이 `Behaviour` 자체에 정의되어 있는 경우도 올바르게 처리하도록 수정했습니다. 이 변경은 주로 `enabled`를 대상으로 할 때 영향을 주며, 지원되지 않는 이벤트 중 일부는 이제 잘못 재연결되지 않도록 아무 동작도 하지 않습니다.

**[확인됨]** `CCK_4.0.0_Release-WASM.30.unitypackage`에서 `CCK_4.0.0_Release-WASM.31.unitypackage`로 바뀌면서 아래 **파일 3개**가 추가됐습니다.

| 파일 | 설명 |
| --- | --- |
| `JointSpringLinks` | 자동 생성 파일이며 `JointSpringLink.BindFunctions`를 통해 `RegisterLinks.UnityEngine`에 등록됩니다. |
| `WheelColliderLinksManual` | 직접 작성한 파일로, `WheelFrictionCurve`도 함께 바인딩하므로 별도의 `WheelFrictionCurve` 파일을 두지 않습니다. |
| `WheelHitLinksManual` | `WheelCollider.GetGroundHit`가 반환하는 구조체를 바인딩하기 위해 직접 작성한 파일입니다. 개발자 공지에는 이 구조체의 이름을 **언급하지 않았지만** 빌드에는 포함했습니다. |

이 세 파일에서 바인딩을 추가한 타입은 `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`까지 **4개**이며, [바인딩 목록](/wasm/api/bindings-surface/)은 285개 타입에서 289개로 늘었습니다.

**재생성 외의 주요 소스 변경**으로는 `WasmBuildProcessor`의 이벤트 재연결 개편과, 새 타입 및 `RequireComponent` 특성의 등록과 접근을 처리하는 `BindingManager`, `TypeMap`, `WasmAccessManager`의 수정이 있습니다. `RegisterLinks.UnityEngine`과 `RegisterLinks.CVR`도 수정했습니다. `Assembly-CSharp.dll`에는 `WheelFrictionCurve`를 사용하는 새 CCK 컴포넌트 `ABI.CCK.Components.CVRWheelController`가 들어갔습니다.

새 타입이 추가되면서 기존 타입 ID가 밀려 바인더가 `*Links` 파일 126개를 다시 생성했습니다. 제거된 파일 없이 항목 수는 1135개에서 1138개로 늘었습니다. CCK가 지정하는 런타임 모듈 버전은 `0.0.68`에서 **`0.0.71`**로 올랐으며, 그 사이의 `0.0.69`와 `0.0.70`은 내부 버전입니다.

**[분석 결과]** `WheelCollider`와 `WheelHit`는 `Debug`, `GameObject`, `GraphicsBuffer`, `Object`와 마찬가지로 **직접 작성한** 호환 코드(`*LinksManual`)로 바인딩합니다. WheelCollider에 `out` 매개변수를 받는 `GetGroundHit(out WheelHit)` 같은 오버로드가 있는 등 소스 생성기로 자동 바인딩할 수 없는 경우입니다. `RequireComponent`는 특성이므로 호출 가능한 타입 목록에는 나타나지 않으며, 빌드에서는 이 특성을 인식해 필수 컴포넌트를 검사합니다.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

공지에 `Build ID`는 기재하지 않았으며, 개발자 공지의 정확한 문구가 남아 있지 않아 WASM.31과 패키지를 대조해 이 절을 작성했습니다.

`CCK_4.0.0_Release-WASM.31.unitypackage`와 `CCK_4.0.0_Release-WASM.32.unitypackage`를 대조해 확인한 변경 사항을 모두 정리했습니다.

**CCK 기본 버전 `4.0.0`에서 `4.0.1`로 변경.** `CVRCommon`의 상수가 아래와 같이 바뀌었습니다.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

기존 정적 속성 `CCK_UNITYPACKAGE_NAME`을 `GetUnityPackageName(bool isWasm = false)` 메서드로 교체했습니다. 이 메서드는 WASM 도구에서 호출하면 `_WASM` 접미사를, 릴리스 유형이 `Preview`이면 `.<PreviewNumber>` 접미사를 붙입니다. 따라서 **다음 프리뷰 빌드**는 `CCK_WASM_4.0.1_Preview.1.unitypackage`라는 이름으로 배포할 수 있습니다. 지금까지 프리뷰 빌드에 쓰던 이름은 `CCK_4.0.0_Preview.N-WASM.M.unitypackage` 형식이었습니다. 이 시기의 `Release` 빌드에서는 `CCK_4.0.0_Release-WASM.<n>.unitypackage` 형식을 계속 사용합니다. `ReleaseType == Release`일 때는 프리뷰 번호를 붙이지 않는 분기를 타기 때문입니다.

**`WasmSerializer` 개편.** Unity의 null 비교 규칙에 맞춰 직렬화기를 다시 작성했으며, 오브젝트 타입 필드는 아래와 같이 처리합니다.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

이 코드의 `return`은 아래의 WASM.33에서 `continue`로 바뀝니다. 이전 구현에서는 값을 곧바로 `UnityEngine.Object`로 캐스팅하고 `obj == null`로 검사했기 때문에, Unity가 이미 파괴했지만 실제 참조는 null이 아닌 오브젝트도 별다른 표시 없이 직렬화 단계로 넘어갔습니다.

**`WasmSerializedObject` 구조 개편.** 약 40줄이 바뀌었으며, 이제 각 참조를 래퍼로 감쌉니다. 래퍼를 사용하는 방식은 아래의 빌드 프로세서 변경에서 확인할 수 있습니다.

**`WasmBuildProcessor`의 참조 재지정.** 이제 배열에서 `serializedObject.references[i]`로 읽은 항목은 `.Value` 속성을 제공하는 래퍼이므로, 참조를 재지정할 때도 아래와 같이 이 속성을 거칩니다.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

참조를 받는 변수의 타입을 `object`로 넓혔으며, 확인한 `WasmBehaviour b`에서 인스턴스 ID를 읽어 새 참조를 `.Value`에 대입합니다. 이 필드를 읽는 런타임도 직렬화된 오브젝트를 로드할 때 `.Value`를 거쳐야 합니다.

**`CVRLineRendererHelper` 메뉴 이름 정정**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

이전 릴리스에서 `CVRLeg`의 메뉴 이름을 잘못 복사해 생긴 오타를 바로잡았습니다.

**`WasmSourceGenerator.dll`**도 갱신했습니다. 바이너리 파일이라 텍스트로 대조할 수 없지만 새 `.Value` 래퍼와 직렬화기 변경에 맞춘 갱신으로 보입니다.

`RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`는 다시 생성하는 과정에서 해시만 달라졌으며, 줄 단위로 비교하면 코드는 같습니다.

이번에는 CCK가 지정하는 런타임 모듈 버전이 `0.0.71`에서 **`0.0.72`**로 한 단계 올랐습니다. `*Links` 파일 127개를 다시 생성했으며, 파일을 추가하거나 제거하지 않아 항목 수는 1138개로 유지됩니다.

**[분석 결과]** `*Links` 파일의 추가나 제거가 없어 바인딩 목록은 WASM.31과 같습니다. WASM.31 기준으로 289개 타입을 수록한 [바인딩 목록](/wasm/api/bindings-surface/)이 이 빌드에도 적용됩니다.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

WASM.32에서 생긴 문제를 바로잡는 긴급 수정 빌드입니다. `Build ID`는 공개하지 않았으며 개발자 공지의 정확한 문구도 남아 있지 않습니다.

**확인한 변경 사항**은 두 파일을 줄 단위로 대조한 결과입니다.

**`WasmSerializer`의 `return`을 `continue`로 교체.** WASM.32에서는 배열과 리스트를 직렬화할 때 요소를 하나씩 순회하는 루프 안에서 `return`으로 null을 처리했습니다.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

`return`으로 처리하면 리스트에서 첫 null 요소를 만나는 순간 직렬화가 *통째로* 중단되어 뒤에 오는 요소가 아무 표시 없이 누락됐습니다. 배열에 null이 있을 때도 저장 데이터가 그 위치에서 잘렸습니다. `continue`를 쓰면 null인 요소만 건너뛰고 뒤의 요소는 계속 처리합니다. **.32와 .33의 변경 가운데 사용자가 가장 직접적으로 체감하는 부분입니다.** .32로 업데이트한 뒤 저장 데이터의 일부 항목이 사라진 것처럼 보였다면 이 버그가 원인입니다.

**`WasmBuildProcessor`의 비헤이비어 사전 직렬화.** 이전에는 각 대상을 처리할 때 아래 코드를 직접 실행했습니다.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

이제 모든 비헤이비어를 미리 한 번씩 직렬화하고 대상마다 해당 결과를 조회합니다.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

비헤이비어마다 정확히 한 번만 직렬화한 결과를 재사용하므로 중복 작업이 줄어듭니다. 직렬화기 상태에 따라 결과가 달라질 수 있더라도 대상마다 다른 데이터가 들어가는 문제를 막습니다.

**[확인됨]** 런타임 모듈 버전은 **`0.0.72`**로, 버전을 지정하는 `WasmBuildUtility`는 수정하지 않았습니다. WASM.33의 변경은 CCK 에디터에만 적용되므로 수정 사항을 사용하기 위해 런타임을 새로 빌드할 필요가 없습니다.

**[분석 결과]** WASM.31과 .32의 바인딩 목록이 이 빌드에도 적용되므로 기존 바인딩 목록 페이지에서 해당 타입을 확인할 수 있습니다.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata가 2026-06-13에 게시했으며 빌드 ID는 공개하지 않았습니다.

**개발자 공지** 이번 수정으로 `UnityEngine.AnimationCurve`가 제대로 직렬화됩니다. 기존 빌드와 호환되지 않는 변경이므로 WASM이 들어 있는 콘텐츠는 모두 다시 빌드해야 합니다.

패키지에서 달라진 파일은 두 개입니다.

**[확인됨]** **`AnimationCurve` 및 `Gradient` 참조 직렬화 수정.** `WasmSerializedObject.ReferenceEntry`에 `AnimationCurve`와 `Gradient`를 각각 저장할 `[SerializeField]` 슬롯과 새 `ReferenceKind` 값 두 개를 추가했습니다. 이전에는 두 타입의 값이 `[SerializeReference]`가 붙은 관리 오브젝트 슬롯으로 들어갔지만 Unity는 이 슬롯에 두 타입을 저장하지 않습니다. 소스 주석에서는 이를 ‘Unity에서 예외적으로 처리해야 할 사례가 또 늘었다’고 표현합니다. 런타임에 `WasmBehaviour`의 애니메이션 커브나 그라데이션 필드가 비어 있던 문제는 이 빌드에서 해결됩니다.

CCK가 지정하는 런타임 모듈 버전은 `0.0.72`에서 **`0.0.73`**으로 올랐습니다.
