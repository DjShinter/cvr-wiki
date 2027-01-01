---
title: 문제 해결
description: "CVR WASM 스크립트가 작동하지 않을 때, 흔한 빌드 및 런타임 문제를 증상을 바탕으로 파악하고 해결하는 방법입니다."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

CVR WASM 스크립트를 작성하다 실제로 겪는 문제의 증상과 원인, 수정 방법을 정리했습니다. Unity에서 빌드하는 중에 발생하는 문제, 런타임에 로그가 남는 문제와 남지 않는 문제, 권한과 저장소, 네트워킹, UnityEvent 관련 문제로 나누어 설명합니다.

검증기의 전체 진단 ID, C# 컴파일러 오류가 ChilloutVR에서 발생하는 원인, 게임 로그의 위치와 검색할 문구는 [컴파일러 오류와 디버깅](errors-and-debugging.md)에 나와 있습니다.

## 빌드 단계 [#build-time]

### 첫 CCK 빌드가 "Installing..."에서 멈춥니까? [#first-cck-build-hangs-at-installing]

첫 빌드에서 진행률 표시줄에 "Installing .NET SDK" 또는 "Installing WASI SDK"가 몇 분 넘게 표시됩니다. 최초 빌드는 로컬 애플리케이션 데이터 폴더의 `ChilloutVR/CVRBuildTools/`에 .NET SDK, WASI SDK, CCK WASM 모듈을 다운로드하므로 시간이 걸리는 것이 정상입니다. 한 번 설치가 끝날 때까지 기다리면 이후 빌드에서는 받은 파일을 재사용합니다. 다운로드가 실제로 멈췄다면 다운로드가 완료되지 않은 `local-dotnet` 또는 `wasi-sdk` 폴더를 삭제하고 다시 빌드합니다. 다음 빌드에서 해당 파일을 다시 다운로드합니다.

### 이미 임포트한 타입에서 `error CS0103`이 발생합니까? [#error-cs0103-for-a-type-that-is-clearly-imported]

Unity 자체 컴파일에서는 스크립트가 통과했는데도 Console에 `The name 'Foo' does not exist in the current context`가 표시됩니다. CCK는 스크립트에서 사용할 수 있는 Unity 기능만 포함된 CCK WASM 모듈을 기준으로 스크립트를 다시 컴파일합니다. 따라서 `UnityEngine.Application`처럼 모듈에 없는 타입을 사용하면 이 단계에서 실패합니다. 해당 코드를 제거하거나 사용 가능한 API로 대체합니다. [노출되지 않은 API](api/not-exposed.md)에서 제공되지 않는 기능을 확인할 수 있습니다.

### `error CS0104`: 'Object' is an ambiguous reference 오류가 발생합니까? [#error-cs0104-object-is-an-ambiguous-reference]

CCK는 컴파일할 때 모든 스크립트에 `using System;`과 몇 가지 다른 네임스페이스를 추가하므로 `Object`만 쓰면 `System.Object`와 `UnityEngine.Object`를 구별할 수 없습니다. 전체 이름인 `UnityEngine.Object`를 씁니다.

### `error NETSDK1005`: No matching frameworks 오류가 발생합니까? [#error-netsdk1005-no-matching-frameworks]

설치된 .NET SDK 버전이 CCK에서 지정한 버전(현재 CCK에서는 `10.0.100-preview.5.25277.114`)과 일치하지 않습니다. `CVRBuildTools` 안의 `local-dotnet` 폴더를 삭제하고 다시 빌드해 지정된 버전을 설치합니다.

### `WasmCompilationException: Failed To Compile Wasm` 예외가 발생합니까? [#wasmcompilationexception-failed-to-compile-wasm]

CCK 빌드가 실패하면서 이 예외 바로 위에 `error`가 포함된 줄이 하나 이상 표시됩니다. 대개 `error CS`로 시작합니다. 예외 메시지에는 `dotnet publish`의 종료 코드와 경고를 제외한 모든 출력 줄도 표시됩니다. Unity Console에서 위로 스크롤해 오류가 발생한 부분을 수정합니다. 스크립트에서 사용할 수 없는 멤버, 기본적으로 리플렉션이 꺼져 있는데도 리플렉션이 필요한 코드, `WasmBehaviour`에 `partial`이 누락된 경우(`CS0260`)가 대표적인 원인입니다.

### 리플렉션 관련 경고나 오류가 발생합니까? [#reflection-warnings-or-errors]

리플렉션 또는 "Using dynamic code" 관련 진단인 `IL2026`, `IL3050`, `IL3002`가 표시됩니다. 코드 일부에서 런타임 리플렉션이 필요한데 기본 빌드에서는 리플렉션이 꺼져 있습니다. 스크립트에서는 리플렉션이 필요한 경우가 거의 없으므로 리플렉션을 사용하는 코드를 제거하는 편이 좋습니다. `CCKWasmProjectDescriptor`에서 `enableReflection`을 켜는 방법도 있지만 모듈 크기가 크게 늘어납니다.

## 런타임 오류가 로그에 남는 경우 [#runtime-an-error-in-the-log]

게임에서 호출을 거부하면 로그에 호출 이름과 예외 타입이 기록되며 스크립트에도 같은 메시지의 예외가 전달됩니다([스크립트에서의 예외 처리](errors-and-debugging.md#exceptions-in-your-script) 참고).

### 특정 예외 타입을 처리하는 `catch`가 실행되지 않거나 컴파일되지 않습니까? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Release 빌드(Build & Test 및 업로드의 기본 설정)에서는 로그에 어떤 예외 타입이 기록되든 게임에서 스크립트로 발생시키는 모든 예외가 `WasmScripting.WasmRemoteException`으로 전달됩니다. Debug 빌드(CCK 테스트 모드 또는 `CCKWasmProjectDescriptor`의 Enable Debugging 설정)에서는 모든 예외가 래핑되어 `catch`에 전달됩니다. 해당 타입의 이름을 직접 지정해도 해결되지 않습니다. Unity가 스크립트를 컴파일할 때 사용하는 CCK 모듈에는 `WasmRemoteException`이 없고, `catch (WasmAccessDeniedException)`는 CCK 빌드에서 `CS0246` 오류를 일으킵니다. `Exception`을 처리하고 `e.GetBaseException().Message`를 읽습니다([스크립트에서의 예외 처리](errors-and-debugging.md#exceptions-in-your-script) 참고).

### `requires Self scope, the target object is ExternalContent.` 메시지가 표시됩니까? [#requires-self-scope-the-target-object-is-externalcontent]

다른 플레이어의 아바타나 프롭에서 접근한 월드 오브젝트처럼 스크립트가 속한 콘텐츠 바깥의 오브젝트에 값을 쓰려고 한 경우입니다. 다른 콘텐츠의 값도 읽을 수 있지만 값을 쓰려면 스크립트가 속한 월드, 프롭 또는 아바타 안의 오브젝트여야 합니다. 대상이 `None`으로 표시되면 프리팹 에셋을 참조하고 있는 것이므로 씬에 배치된 인스턴스를 사용합니다.

### `requires Self owner context, this script runs as Other.` 메시지가 표시됩니까? [#requires-self-owner-context-this-script-runs-as-other]

`Prop.Destroy` 같은 호출은 콘텐츠를 소유한 클라이언트에서만 동작하며, 프롭의 경우 프롭을 소환한 플레이어의 클라이언트가 이에 해당합니다. 호출 전에 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`인지 확인하거나 프롭을 소환한 플레이어에게 네트워크 메시지를 보내 해당 클라이언트에서 호출하도록 합니다.

### 아바타 스크립트에서 Unity API를 호출할 때마다 예외가 발생합니까? [#every-unity-call-throws-in-an-avatar-script]

같은 스크립트가 CCK 테스트 모드와 프롭에서는 동작하지만 아바타에서는 `transform.position`처럼 값을 읽기만 해도 "this script runs as None"이라는 메시지와 함께 예외가 발생합니다. 현재 게임 빌드에서는 아바타 스크립트에 소유자가 지정되지 않으므로 스크립트의 접근 권한을 검사하는 호출은 모두 거부됩니다. 스크립트에서 이 문제를 해결할 수 없습니다([권한](permissions.md#avatar-scripts) 참고). 아바타에서 사용할 수 있는 호출(CVR 읽기 접근자, `Networking`, `Debug.Log`)만 사용하거나 로직을 프롭이나 월드로 옮깁니다.

### 로그에 `TrapException`이 기록됩니까? [#trapexception-in-the-log]

호출이 연산 한도를 초과했거나 스크립트에서 치명적인 오류가 발생해 게임이 호출을 중단한 경우입니다. 콘텐츠의 비헤이비어를 생성하던 중에 호출이 중단되면 해당 콘텐츠의 스크립트가 비정상 종료 상태로 표시되어 이후에는 아무것도 실행되지 않습니다. 이후 이벤트에서 코드 실행 도중 연산 한도를 초과해 중단되어도 같은 상태가 됩니다. 게임은 계속 호출을 시도하지만 해당 콘텐츠에 대한 이후 호출은 모두 즉시 실패하므로 매 프레임 로그에 `TrapException`이 기록되며 콘텐츠를 다시 로드할 때까지 그 안의 스크립트가 하나도 실행되지 않습니다. `OnWorldPermissionsChanged`에서 처리되지 않은 예외가 발생해도 `TrapException`이 기록되지만 이 경우에는 스크립트가 계속 실행됩니다.

연산량이 많은 작업은 여러 프레임에 나누어 처리하고 플레이어나 씬 오브젝트를 순회하는 루프가 길어지지 않도록 합니다. 프롭과 아바타의 최대 연산 시간은 호출당 50 ms, 초당 약 50 ms이며, 월드는 호출당 200 ms, 초당 약 200 ms입니다([제한](limits.md#compute-budget) 참고).

### 텍스처, 셰이더 또는 물리 API를 호출할 때 예외가 발생합니까? [#an-exception-from-a-texture-shader-or-physics-call]

가드가 호출에 넘긴 인수를 거부한 경우입니다. 가드는 한 변이 16384픽셀을 넘거나 용량이 1 GiB를 넘는 텍스처, 초기화되지 않은 텍스처, 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 어느 접두사로도 시작하지 않는 전역 셰이더 속성, 1000을 넘는 중력, 유한한 숫자가 아닌 값을 허용하지 않습니다. [제한](limits.md#guards)에 명시된 범위 안에서 값을 사용합니다.

### 한 스크립트의 오류 때문에 다른 스크립트의 `Update`도 중단됩니까? [#one-scripts-error-stops-other-scripts-update]

게임은 콘텐츠 안의 활성화된 모든 비헤이비어에서 `Update`와 그 밖의 프레임별 이벤트를 한 차례에 하나씩 호출합니다. 이때 호출 순서를 제어할 수 없습니다(`[DefaultExecutionOrder]`는 적용되지 않습니다. [실행 순서](events.md#execution-order) 참고). 한 비헤이비어의 `Update`에서 처리되지 않은 예외가 발생하면 해당 프레임의 호출 과정이 중단됩니다. 아직 차례가 오지 않은 비헤이비어의 `Update`도 실행되지 않고 매 프레임 같은 예외가 로그에 기록됩니다. 예외의 원인을 수정하거나 문제가 발생한 `Update` 안에서 예외를 처리합니다.

## 런타임 오류가 로그에 남지 않는 경우 [#runtime-nothing-in-the-log]

### 로그에 아무것도 남지 않고 스크립트도 동작하지 않습니까? [#the-script-silently-does-nothing]

호출해도 아무 효과가 없고 로그도 남지 않는다면 다음 항목을 확인합니다.

| 원인 | 확인 방법 |
| --- | --- |
| 월드 전용 API를 프롭이나 아바타 스크립트에서 호출했습니다. 컴파일은 되지만 아무 동작도 하지 않습니다. | [타입 레퍼런스](api/types/)의 해당 멤버 배지 또는 [바인딩 목록](api/bindings-surface.mdx)을 확인합니다. |
| CCK 모듈에 API가 있어도 게임에서는 아무 동작도 하지 않는 경우입니다(`CVR.CVRClone`). | [노출되지 않은 API](api/not-exposed.md#in-the-module-but-not-callable)를 확인합니다. |
| 월드 전용 호출에서 오브젝트가 반환되었습니다. 반환값이 `null`이 아니므로 null 검사를 통과하지만, 해당 오브젝트에 다시 호출하면 실패하거나 무관한 오브젝트에 적용됩니다. | 호출 결과를 검사하는 대신 호출 전에 콘텐츠 유형을 확인합니다. |
| 이벤트 메서드 이름에 오타가 있어 게임에서 호출하지 않습니다. | [이벤트](events.md)와 이름을 대조합니다. 권한 이벤트의 이름은 `OnWorldPermissionsChanged`입니다. CCK 주석에는 이전 이름인 `OnPermissionsResult`가 여전히 나오지만 해당 이름으로는 호출되지 않습니다. |
| UnityEvent의 대상 메서드에 `[ExternallyVisible]`이 빠져 있습니다. | [UnityEvent 호출이 스크립트에 전달되지 않습니까?](#unityevent-calls-do-not-reach-the-script) 항목을 참고합니다. |
| 가드가 값을 제한했습니다. 예를 들어 `Light.cullingMask`에서는 레이어 13부터 15까지 제외되며 그림자 거리에도 제한이 적용됩니다. | [제한](limits.md#guards)을 확인합니다. |
| 소유자 확인 코드에서 현재 복사본의 실행을 일찍 종료합니다. | 각 클라이언트에서 `WasmUtils.GetOwnerContext()` 값을 로그로 확인합니다. |

월드에서만 의미가 있는 코드는 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감쌉니다. 그러면 프롭이나 아바타를 빌드할 때 아무 동작도 하지 않는 호출이 포함되지 않습니다.

### 프롭을 소환한 플레이어가 떠나면 프롭이 반응하지 않습니까? [#a-prop-stops-responding-after-its-spawner-leaves]

각 프롭 복사본을 로드할 때 소유자가 정해집니다. 프롭을 소환한 플레이어가 떠난 뒤에도 프롭이 남아 있으면 나머지 복사본은 모두 `Other`로 실행되므로 `Self`를 조건으로 하는 코드는 어디에서도 실행되지 않고 `Prop.GetCurrentProp().GetSpawner()`는 `null`과 같다고 판정됩니다. [프롭 스크립팅 가이드](prop-scripting.md#when-the-spawner-leaves)에 나온 것처럼 프롭을 소환한 플레이어의 `OnPlayerLeft` 이벤트를 처리해 프롭의 동작을 멈춥니다.

## 재빌드 후 직렬화 [#serialization-after-a-rebuild]

### 다시 빌드하면 공개 필드가 기본값으로 돌아갑니까? [#public-field-reset-after-rebuild]

Unity Inspector에서 설정한 값이 CCK 빌드 후 기본값으로 돌아갑니다. 필드가 `public`이지만 지원하지 않는 타입이거나 직접 정의한 클래스 또는 구조체의 필드 중 지원하지 않는 것이 있기 때문입니다(`[SerializeField]`가 없는 비공개 필드, 자동 구현 속성, 지원하지 않는 타입의 필드 중 하나라도 있으면 타입 전체가 직렬화에서 제외됩니다). 지원되는 타입으로 바꾸고 직접 정의한 타입에 `[Serializable]`과 `partial`을 지정한 뒤 필드를 수정합니다([직렬화](serialization.md#your-own-classes-and-structs) 참고).

### 비공개 필드에 설정한 Inspector 값이 사라집니까? [#private-field-loses-its-inspector-value]

게임에서 비공개 필드가 Inspector에서 지정한 값 대신 기본값으로 시작합니다. 일반 Unity 스크립트처럼 `[SerializeField]`를 지정하면 필드가 Inspector에 표시되고 설정값도 빌드에 포함됩니다. `[WasmSerialized]`만 지정하면 Inspector에 필드가 표시되지 않으며 빌드 시점에 에디터에서 필드가 가진 값만 전달됩니다. 두 특성 모두 스크립트가 실행 중에 변경한 값은 저장하지 않습니다. 콘텐츠를 로드할 때마다 빌드에 포함된 값으로 돌아가므로 재방문 시에도 유지할 데이터는 [파일 저장소](file-storage.md)에 저장합니다.

### 공개 필드의 값이 의도와 달리 유지됩니까? [#public-field-unexpectedly-keeps-a-value]

반대로 런타임 상태를 저장하려던 공개 필드에 에디터에서 설정한 값이 그대로 남는 경우입니다. 공개 필드는 기본적으로 직렬화되므로 이런 필드에는 `[NonWasmSerialized]`를 추가합니다.

## 월드 권한 [#world-permissions]

### 권한 요청 창이 나타나지 않습니까? [#the-permission-prompt-never-appears]

게임은 월드를 로드할 때마다 권한 요청 창을 최대 한 번 표시하며, 요청한 내용이 해당 월드에 대해 플레이어가 이미 저장한 설정과 일치하면 창을 표시하지 않습니다. 다음 순서대로 확인합니다.

1. 스크립트가 월드 스크립트인지 확인합니다. 프롭과 아바타에서 `WorldPermissions.Request`를 호출해도 아무 동작도 하지 않습니다.
2. `Start` 또는 그 이후에 요청하는지 확인합니다. `Awake`나 월드 로드 중에 전달되는 `OnWorldPermissionsChanged`에서 요청하면 무시될 수 있습니다.
3. 이번 방문에서 다른 요청을 먼저 하지 않았는지 확인합니다. 요청 창을 연 첫 번째 요청만 처리됩니다.
4. 이미 같은 내용으로 권한 요청에 응답하지 않았는지 확인합니다. 권한 요청 창을 다시 테스트하려면 월드 데이터 폴더의 `WasmPermissions.json`을 삭제합니다(위치는 [월드 권한](world-permissions.md#testing) 참고).
5. `Request`에서 예외가 발생하지 않았는지 확인합니다. `HttpAllowedDomains`에 `https://`로 시작하지 않는 도메인이 있으면 `only https protocol is allowed in http api`라는 메시지와 함께 예외가 발생합니다.

### 월드에 방문할 때마다 권한 요청 창이 나타납니까? [#the-prompt-appears-on-every-visit]

플레이어가 저장한 응답이 요청한 내용과 달라 방문할 때마다 권한을 다시 요청하는 경우입니다. 플레이어가 권한 일부를 끄거나 요청한 `FileStorageStorageLimit`가 슬라이더에서 선택할 수 있는 단계에 해당하지 않아 저장된 값이 요청값과 일치할 수 없는 경우에 발생합니다. 64 KB, 1 MB, 4 MB처럼 선택 가능한 단계에 맞춰 요청합니다. 한 번만 요청하려면 [월드 권한](world-permissions.md#asking)을 참고합니다.

### `OnWorldPermissionsChanged` 이벤트가 발생하지 않습니까? [#onworldpermissionschanged-never-fires]

메서드 이름(`OnWorldPermissionsChanged`)이 잘못되었거나 스크립트가 프롭 또는 다른 플레이어의 아바타 복사본에서 실행되고 있어 이벤트가 전달되지 않는 경우입니다(착용자 자신의 아바타 복사본에는 월드의 이벤트가 전달됩니다. [월드 권한](world-permissions.md#props-and-avatars) 참고). 플레이어가 권한 요청 창에서 Ignore를 눌러도 실행되지 않습니다. `void OnWorldPermissionsChanged()`와 `void OnWorldPermissionsChanged(WorldPermissions granted)` 모두 사용할 수 있으며 비공개, 공개 여부와 관계없이 동작합니다. 권한 요청을 하지 않아도 월드 로드 중에 한 번 실행됩니다. 매개변수는 생략하거나 정확히 하나의 `WorldPermissions` 타입으로 지정합니다. 다른 타입의 매개변수를 지정하면 빌드에는 성공하지만 이벤트가 전달될 때마다 잘못된 타입 변환으로 호출이 실패합니다.

### `Player.GetUserId()`가 `00000000-0000-0000-0000-000000000000`을 반환합니까? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

플레이어가 이 월드에서 User Identity 권한을 허용하지 않았거나 플레이어가 Apply를 누른 직후 호출되는 `OnWorldPermissionsChanged` 안에서 값을 읽은 경우입니다. 해당 호출 안에서는 아직 이전 선택에 따른 값이 반환됩니다. 한 프레임 뒤에 읽습니다.

## 파일 저장소 [#file-storage]

### `FileStorage`를 호출하면 예외가 발생하거나 아무 동작도 하지 않습니까? [#filestorage-calls-throw-or-do-nothing]

프롭과 아바타에서는 호출해도 아무 동작도 하지 않고 오류 없이 빈 값을 반환합니다. 월드에서는 플레이어가 File Storage를 허용할 때까지 "File Storage API is currently not permitted."라는 메시지와 함께 예외가 발생합니다.

저장 로직을 월드 스크립트로 옮겨 어느 클라이언트에서 저장할지 정합니다. 월드 스크립트의 `Start`에서 `WorldPermissions.Request(...)`를 호출하고 `OnWorldPermissionsChanged`를 통해 `FileStorageApiAllowed` 권한이 허용되었음을 확인한 뒤에만 `FileStorage`를 사용합니다.

### 처음 저장할 때 `ArgumentNullException`이 발생합니까? [#the-first-save-throws-argumentnullexception]

플레이어가 File Storage를 허용했는데도 아직 존재하지 않는 파일에 쓰려고 하면 `ArgumentNullException`이 발생하고, 존재하지 않는 파일 이름으로 `ReadFile`, `GetFileSize`, `DeleteFile`을 호출할 때도 같은 예외가 발생합니다. 현재 게임 빌드에서는 Read User Files(`FileStorageReadRawFiles`) 권한도 함께 허용받아야 이 문제가 발생하지 않습니다. 두 권한을 모두 요청하고 파일을 읽기 전에 `FileExists`를 호출합니다. CCK 4.0.3-Preview.2-WASM은 게임보다 최신 저장소 코드를 포함하므로 에디터의 CCK 테스트 모드에서는 이 문제가 나타나지 않습니다. 전체 차이는 [파일 저장소](file-storage.md#differences-in-the-current-game-build)에 나와 있습니다.

### 한동안 되던 저장이 실패합니까? [#saves-stop-working-after-a-while]

파일을 쓸 때 "The directory size limit was reach..." 또는 "The max file limit was reached..."라는 메시지와 함께 예외가 발생합니다. 월드에 저장한 파일과 각 파일의 헤더, 게임 자체의 인덱스 파일을 합친 용량이 플레이어가 선택한 할당량을 초과하게 되거나 월드에 이미 1000개의 파일이 있기 때문입니다. 더 이상 필요하지 않은 파일은 적은 양의 데이터로 덮어쓰고 새 파일을 만드는 대신 기존 이름을 재사용합니다(덮어쓸 때는 용량 차이만 계산하며 현재 게임 빌드의 `DeleteFile`은 저장된 파일을 제거할 수 없습니다). 데이터를 작게 유지하거나 `WorldPermissions.Request`로 더 큰 할당량을 요청할 수도 있습니다. 플레이어가 월드의 Permissions 페이지에서 할당량을 줄였을 수도 있습니다.

### 저장한 파일을 다시 찾을 수 없습니까? [#a-saved-file-cannot-be-found-again]

파일 이름에 ASCII 범위를 벗어나는 문자가 들어 있으면 현재 게임 빌드에서는 저장할 수 있어도 다시 찾을 수 없습니다. 두 이름의 차이가 Windows 파일 이름에 허용되지 않는 문자(`/` 등)뿐이라면 해당 문자가 제거되어 같은 파일 이름으로 처리됩니다. 파일 이름은 짧게 지정하고 ASCII 문자만 사용합니다.

## 네트워킹 [#networking]

### `Networking.SendMessage`를 호출해도 메시지가 전송되지 않고 오류도 표시되지 않습니까? [#networkingsendmessage-silently-fails]

메시지를 보내도 다른 클라이언트에서 수신하지 못합니다. 페이로드가 8113바이트를 넘거나 전송 대기열이 256 KB를 넘었을 수 있으며, 두 경우 모두 `Networking.WillMessageBeDropped(size)`가 true를 반환합니다(크기는 `BufferWriter.Position`으로 측정하며 `Length`는 사용하지 않습니다). 순간 전송 한도를 다 써서 메시지가 대기 중일 수도 있으며, 이는 `Networking.NetworkCloggedPercentage()`로 확인할 수 있습니다. `playerIds`에 이미 떠난 플레이어의 ID만 있거나 로컬 플레이어의 ID만 있을 수도 있습니다. 로컬 클라이언트에서 보낸 메시지를 같은 클라이언트에서 받으려면 `loopback: true`가 필요합니다. 메시지가 도착했을 때 수신 측 클라이언트의 콘텐츠 복사본이 아직 로드되지 않았을 수도 있습니다.

원인에 따라 페이로드를 여러 조각으로 나눠 보내거나 전송 빈도를 낮추거나 플레이어 목록을 갱신하거나 늦게 로드된 복사본이 상태를 요청하도록 합니다. 전체 규칙은 [네트워킹](networking.md)에 나와 있습니다.

### 아바타에서 보낸 메시지가 도착하지 않습니까? [#messages-from-an-avatar-never-arrive]

현재 게임 빌드에서는 착용자 자신의 아바타 복사본에 다른 복사본과는 네트워크 주소가 다르므로 메시지를 주고받을 수 없습니다. 네트워크 로직은 아바타가 소환하는 프롭에 작성합니다. 그 이유는 [네트워킹](networking.md#avatar-scripts)에서 설명합니다.

### 핸들러가 예상과 다른 클라이언트에서 실행됩니까? [#handlers-run-on-the-wrong-client]

한 클라이언트에서만 실행하려던 로직이 모든 클라이언트에서 실행되거나 어느 클라이언트에서도 실행되지 않습니다. 모든 클라이언트가 같은 스크립트를 실행하므로 어느 클라이언트가 처리 권한을 가질지는 코드에서 정해야 합니다. `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`를 실행 조건으로 쓰면 어느 클라이언트에서도 실행되지 않습니다. 현재 게임 빌드에서 `GetInstanceOwner()`가 실제 플레이어에 해당하지 않는 오브젝트를 반환하므로 모든 클라이언트에서 비교 결과가 false이기 때문입니다.

처리 권한을 직접 지정합니다. 각 클라이언트에서 `Player.GetAllPlayers()`로 가져온 플레이어 중 네트워크 ID가 가장 낮은 플레이어를 선택하면 모든 클라이언트에서 같은 플레이어를 선택하게 됩니다. 그 플레이어가 `LocalPlayer.PlayerObject`와 다르면 즉시 반환합니다. 상태를 수신할 때도 그 플레이어가 보낸 상태만 적용합니다. 처리 권한을 판별하는 헬퍼와 입장 및 퇴장 처리 방법은 [네트워킹](networking.md#authority-patterns)에 나와 있습니다. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 실행 조건으로 지정하면 프롭을 소환한 플레이어가 처리 권한을 갖습니다.

## Unity 이벤트 [#unityevents]

### UnityEvent 호출이 스크립트에 전달되지 않습니까? [#unityevent-calls-do-not-reach-the-script]

버튼에서 이벤트가 발생했는데도 스크립트의 메서드가 실행되지 않으면 대개 다음 중 하나가 원인입니다.

| 원인 | 해결 방법 |
| --- | --- |
| 메서드에 `[ExternallyVisible]`이 빠져 있습니다. | 해당 특성을 추가합니다. 특성이 없어도 빌드에서는 호출을 재연결하지만 스크립트가 메서드를 찾지 못합니다. |
| 메서드가 `public`으로 선언되어 있지 않습니다. | 공개 메서드로 변경합니다. |
| 메서드에 매개변수가 두 개 이상 있습니다. 영구 호출은 인수를 전달하지 않거나 하나만 전달합니다. | `int`, `float`, `string`, `bool`, `Object` 중 한 타입의 인수를 받거나 인수를 받지 않도록 변경합니다. |
| 빌드할 때 호출이 재연결되지 않았습니다. | CCK로 다시 빌드하고 Console의 `[RewireUnityEvents]` 로그 줄에서 대상 메서드를 찾습니다. |

재연결 방식과 Console에 표시되는 로그 줄의 의미는 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.

## 문제 보고 [#asking-for-help]

문제를 보고할 때는 CCK와 Unity 버전, `CCKWasmProjectDescriptor`에서 변경한 옵션, 정확한 오류 메시지를 포함합니다. 빌드 문제라면 Unity Console에서, 런타임 문제라면 `Player.log`에서 오류가 표시된 줄을 그대로 복사합니다(로그 위치는 [컴파일러 오류와 디버깅](errors-and-debugging.md#where-the-log-is) 참고). 문제를 재현하는 데 필요한 최소한의 스크립트를 첨부하면 원인을 찾는 데 큰 도움이 됩니다. 가능하면 [예제](/wasm/examples/) 가운데 하나와 비교합니다.

## 관련 문서 [#related]

[권한](permissions.md)에서는 스크립트의 접근 범위를, [월드 권한](world-permissions.md)에서는 권한 요청 창과 응답을, [파일 저장소](file-storage.md)에서는 저장소 사용 시 알아둘 동작을, [Unity 이벤트 재연결](unity-events-rewiring.md)에서는 영구 호출이 스크립트에 전달되는 방식을 설명합니다.
