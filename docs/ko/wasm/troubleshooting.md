---
title: 문제 해결
description: CVR WASM 스크립트의 빌드와 실행 중 자주 발생하는 문제를 증상별로 살펴보고 원인과 해결 방법을 설명합니다.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

CVR WASM 스크립트를 작성할 때 자주 겪는 문제를 증상별로 정리했습니다. Unity에서 빌드하거나 CCK로 게시할 때 생기는 문제, CVR에서 실행할 때 나타나는 문제, 권한이나 직렬화, 네트워킹, 저장소를 다루는 로직의 문제마다 원인과 해결 방법을 설명합니다.

검증기에서 사용하는 ID 전체 목록과 C# 컴파일러 오류의 ChilloutVR 관련 원인은 [컴파일러 오류와 디버깅](errors-and-debugging.md)에 나와 있습니다. 게임 로그의 위치와 로그에서 찾을 문구도 그 문서에서 확인할 수 있습니다.

## 빌드 단계 [#build-time]

### 첫 CCK 빌드가 "Installing..."에서 멈춥니까? [#first-cck-build-hangs-at-installing]

첫 빌드에서는 진행 표시줄에 "Installing .NET SDK" 또는 "Installing WASI SDK"가 몇 분 넘게 표시될 수 있습니다. 로컬 애플리케이션 데이터 폴더의 `ChilloutVR/CVRBuildTools/`에 .NET SDK와 WASI SDK, CCK WASM 모듈을 내려받는 데 시간이 걸리며, 설치를 한 번 마치면 이후 빌드에서는 캐시를 사용합니다. 다운로드가 실제로 멈췄다면 다운로드가 끝나지 않은 `local-dotnet/` 및 `wasi-sdk/` 폴더를 삭제하고 다시 빌드합니다. 그러면 `WasmBuildUtility.EnsureDotnetInstalled`가 다시 내려받습니다.

### WasmBehaviour 하위 클래스에서 `error CS0103`이 발생합니까? [#error-cs0103-inside-a-wasmbehaviour-subclass]

타입을 임포트했는데도 Unity Console에 `The name 'Foo' does not exist in the current context`가 표시됩니다. WASM을 게시할 때 `Microsoft.NET.Sdk`는 Unity의 전체 `UnityEngine` DLL 대신 CCK WASM 모듈의 호환 어셈블리를 사용합니다. 따라서 Unity 에디터에서 컴파일에 성공했더라도 `UnityEngine.Application`처럼 호환 어셈블리에 없는 타입을 쓰면 dotnet 게시 단계에서 오류가 발생합니다. 해당 코드를 제거하거나 바인딩이 제공되는 API로 바꿉니다. 바인딩이 없는 API는 [노출되지 않은 API](api/not-exposed.md)에 정리되어 있습니다.

### 일치하는 대상 프레임워크를 찾지 못해 `error NETSDK1005`가 발생합니까? [#error-netsdk1005-no-matching-frameworks]

dotnet 게시 단계에서 대상 프레임워크 오류가 발생하면 설치된 dotnet 버전이 `WasmBuildUtility.DotnetVersion`에 지정된 버전과 일치하지 않는 경우입니다. 현재 CCK에서 지정한 버전은 `10.0.100-preview.5.25277.114`입니다. `CVRBuildTools` 안의 `local-dotnet` 폴더를 삭제하고 다시 빌드하면 CCK가 지정된 버전을 설치합니다.

### `WasmCompilationException: Failed To Compile Wasm` 예외가 발생합니까? [#wasmcompilationexception-failed-to-compile-wasm]

CCK 빌드가 실패하면 이 예외 바로 위에 `error` 줄이 하나 이상 표시되며, 대개 `error CS*` 형식입니다. 예외 메시지는 `dotnet publish`의 종료 코드를 알려 주며, 출력 줄 가운데 경고를 제외한 나머지를 모두 보여 줍니다. WASM용으로 스크립트를 컴파일하는 단계에서 오류가 발생한 것이므로 Unity Console에서 위로 스크롤해 해당 오류를 수정합니다. 앞서 설명한 바인딩 없는 API, `IlcDisableReflection=true` 설정에서 리플렉션 없이는 확인할 수 없는 제네릭 메서드, `Update` 또는 이벤트 핸들러의 유효 범위 밖으로 `Task`를 반환하는 `async void` 메서드가 대표적인 원인입니다.

### ILC에서 리플렉션 관련 오류가 발생합니까? [#ilc-complains-about-reflection]

"Using dynamic code" 관련 경고인 `IL2026` / `IL3050` / `IL3002`가 오류로 처리됩니다. 코드가 런타임 리플렉션을 필요로 하지만 기본 csproj에는 `<IlcDisableReflection>true</IlcDisableReflection>`가 설정되어 있기 때문입니다. Unity 바인딩을 쓸 때는 리플렉션이 필요한 경우가 거의 없으므로 리플렉션을 사용하는 코드를 제거하는 편이 좋습니다. `CCKWasmProjectDescriptor.enableReflection = true`로 설정할 수도 있지만 모듈 크기가 크게 늘어납니다.

## CVR 로그에 기록되는 런타임 오류 [#runtime-errors-visible-in-the-cvr-log]

바인딩이 스크립트에 전달하는 예외는 모두 호스트가 `<import> threw <Type>, dispatching to the wasm module to handle.` 형식으로도 기록하므로, CVR 로그에서 `Transform_set_position_1`과 같은 임포트 이름을 확인할 수 있습니다.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` 예외가 발생합니까? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

다른 플레이어의 아바타에 값을 쓰거나 프롭에서 월드 오브젝트에 값을 쓰는 등 스크립트의 콘텐츠 루트 바깥에 있는 오브젝트에 쓰기를 시도한 경우입니다. 외부 오브젝트의 값은 읽을 수 있지만, 값을 쓰려면 스크립트가 속한 콘텐츠 루트 아래의 자식 오브젝트를 가리키는 참조가 필요합니다. 대상 범위가 `None`이면 오브젝트가 프리팹 에셋에 속해 있으므로 씬에 있는 인스턴스를 사용합니다.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` 예외가 발생합니까? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

`Prop.Destroy`와 같은 호출은 콘텐츠를 소유한 클라이언트에서만 동작하며, 프롭의 경우에는 프롭을 소환한 플레이어의 클라이언트가 이에 해당합니다. 호출하기 전에 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`인지 확인하거나 소유자에게 네트워크 메시지를 보내 소유자의 클라이언트에서 호출하도록 합니다.

### 아바타 스크립트에서 Unity API를 호출할 때마다 예외가 발생합니까? [#every-unity-call-throws-in-an-avatar-script]

같은 스크립트가 CCK 테스트 모드와 프롭에서는 동작하지만 아바타에서는 `transform.position`처럼 값을 읽기만 해도 "this script runs as None"이라는 메시지와 함께 `WasmAccessDeniedException`이 발생합니다. 클라이언트가 아바타 루트의 오브젝트 컨텍스트와 소유자 컨텍스트를 모두 `None`으로 판정하며, 어떤 접근 마스크도 `None`을 허용하지 않기 때문입니다([권한과 접근 제어](permissions.md#layer-2-the-script-context) 참고). 현재 게임 빌드에서는 스크립트로 이 문제를 해결할 수 없으므로 아바타에서는 접근 검사를 하지 않는 호출만 사용하거나 로직을 프롭이나 월드로 옮깁니다.

### 로그에 아무것도 남지 않고 스크립트도 동작하지 않습니까? [#the-script-silently-does-nothing]

호출해도 아무 효과가 없고 로그도 남지 않는다면 다음 항목을 확인합니다.

| 원인 | 확인 방법 |
| --- | --- |
| 월드 전용 함수를 프롭이나 아바타에서 호출했습니다. 프롭 링커에는 해당 함수가 없어 임포트를 빈 스텁으로 채웁니다. | 월드 전용 함수는 [바인딩 목록](api/bindings-surface.mdx)과 [WASM 런타임 구조](architecture.md#what-only-the-world-linker-has)에서 확인할 수 있습니다. |
| 현재 클라이언트에 해당 함수의 바인딩이 없습니다. | 게임에서 `WasmScripting.Bindings.UnityEngine.TransformLinks`처럼 해당 타입의 바인더를 확인합니다. 호환 바인더 `WasmScripting.Bindings.Legacy2022.Legacy2022Links`나 `PlayerBindings` 등의 CVR 바인더 클래스에도 정의되어 있는지 확인합니다. |
| 프롭이나 아바타에 바인딩된 일부 오버로드 가운데 해당 호출에 맞는 오버로드가 없습니다. 현재 게임 빌드에서 이에 해당하는 멤버는 `new Texture2D(...)`와 `Graphics.DrawMeshInstanced`입니다. 프롭에는 Unity 2022 호환 임포트가 추가하는 오버로드만 바인딩됩니다. | [타입 레퍼런스](api/types/)의 해당 멤버 배지에 호출할 수 있는 오버로드가 표시됩니다. |
| CCK 모듈에 API가 선언되어 있어도 게임에서 바인딩하지 않는 경우가 있습니다(`CVR.CVRClone`). | 해당 API는 [노출되지 않은 API](api/not-exposed.md#in-the-module-but-not-callable)에 나와 있습니다. |
| 호출한 함수가 스텁에 연결되어 있고 반환 타입이 오브젝트인 경우입니다. 스텁이 반환하는 핸들 `0`은 null이 아니므로 null 검사를 통과하지만, 반환된 오브젝트에 다시 메서드를 호출하면 실패하거나 무관한 오브젝트에 호출이 적용됩니다. | 호출 결과를 검사하는 대신 호출 전에 콘텐츠 유형을 확인합니다. |
| 이벤트 메서드의 이름이 `UnityEvents` 또는 `GameEvents`의 항목 이름과 정확히 일치하지 않습니다. | `OnWorldPermissionsChanged`를 사용합니다. `OnPermissionsResult`로는 이벤트가 전달되지 않습니다. |
| 빌드에서 UnityEvent의 영구 호출이 재연결되지 않았습니다. | 호출 대상이 `WasmBehaviour` 하위 클래스인지 확인한 뒤 다시 빌드합니다. |
| 가드가 값을 제한했습니다. 예를 들어 `Light.cullingMask`에서는 레이어 13~15가 제외되고 그림자 거리에도 제한이 적용됩니다. | 가드별 제한은 [제한](limits.md#guards)에 나와 있습니다. |

이벤트 이름은 `WasmScripting.Enums.UnityEvents`와 `GameEvents` 열거형의 항목과 대조하고, 호출할 API는 바인딩 목록에서 확인합니다. 월드 전용 코드는 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감쌉니다.

### 로그에 `TrapException`이 기록됩니까? [#trapexception-in-the-log]

호출이 연산 한도를 넘었거나 게스트에서 트랩이 발생한 경우입니다. 게스트에서 메모리 범위를 벗어나거나, 도달할 수 없어야 하는 명령이 실행되거나, 예외가 처리되지 않으면 트랩이 발생할 수 있습니다. 이후 동작은 트랩이 발생한 시점에 따라 다릅니다. 로드하거나 비헤이비어를 생성하던 중이면 VM이 비정상 종료 상태로 표시되어 이후 이벤트가 실행되지 않습니다. 그 이후에 이벤트를 처리하다 트랩이 발생하면 VM은 로그를 남기고 계속 실행되므로, `Update`에서 연산 한도를 넘으면 매 프레임 같은 문제가 반복됩니다.

연산량이 많은 작업은 여러 프레임에 나누어 처리하고, 플레이어나 씬 오브젝트를 순회하는 루프가 길어지지 않도록 합니다. 예상할 수 있는 예외는 핸들러 안에서 처리합니다. 프롭과 아바타의 최대 연산 시간은 호출당 50 ms, 초당 50 ms이며, 월드는 호출당 200 ms, 초당 200 ms입니다([제한](limits.md#compute-budget) 참고).

### 텍스처, 셰이더 또는 물리 API를 호출할 때 `InvalidOperationException`이 발생합니까? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

호출에 넘긴 인수가 가드의 검사에서 거부된 경우입니다. 가드는 크기가 16384픽셀 또는 1 GiB를 넘거나 초기화되지 않은 텍스처, 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 어느 접두사로도 시작하지 않는 전역 셰이더 속성, 1000을 넘는 중력, 유한하지 않은 값을 허용하지 않습니다. 값은 [제한](limits.md#guards)에 명시된 범위 안에서 사용합니다.

### `OnWorldPermissionsChanged` 이벤트가 발생하지 않습니까? [#onworldpermissionschanged-never-fires]

사용자가 CVR UI에서 권한을 바꿔도 스크립트가 반응하지 않는다면 메서드 이름이 열거형의 항목과 정확히 일치하는지, 정적 메서드로 선언했거나 매개변수를 추가하지는 않았는지 확인합니다. 메서드를 검색할 때 `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`를 사용하므로 비공개 메서드도 사용할 수 있지만, 이 이벤트를 처리하는 메서드에는 매개변수가 없어야 합니다. 시그니처가 정확히 `void OnWorldPermissionsChanged()`인지 확인합니다.

## 재빌드 후 오류 메시지 없이 달라지는 런타임 동작 [#runtime-silent-behaviour-changes-after-rebuild]

### 다시 빌드하면 공개 필드가 기본값으로 돌아갑니까? [#public-field-reset-after-rebuild]

CCK로 빌드한 뒤 Unity Inspector에서 설정한 값이 기본값으로 돌아간다면, 필드가 `public`이어도 지원하지 않는 타입이거나 필드가 속한 클래스에 `[WasmSerialized]`가 빠졌을 수 있습니다. 타입이 원인이면 지원되는 타입으로 바꾸고([직렬화](serialization.md) 참고), 커스텀 타입에 특성이 빠졌다면 해당 클래스에 `[WasmSerialized]`를 붙입니다.

### 다시 로드할 때마다 비공개 필드가 초기화됩니까? [#private-field-resets-on-every-load]

스크립트를 다시 로드해도 값이 유지되어야 할 비공개 카운터나 캐시가 0에서 다시 시작한다면, 비공개 필드가 기본적으로 직렬화되지 않기 때문입니다. 값을 유지하려면 해당 필드에 `[WasmSerialized]`를 붙입니다.

### 공개 필드의 값이 초기화되지 않고 남습니까? [#public-field-unexpectedly-persists]

반대로 UI 상태 값이나 디버그 카운터가 초기화되지 않는 경우는 공개 필드가 기본적으로 직렬화되기 때문입니다. 값을 초기화하려면 해당 필드에 `[NonWasmSerialized]`를 붙입니다.

## 네트워킹 [#networking]

### `Networking.SendMessage`를 호출해도 메시지가 전송되지 않고 오류도 표시되지 않습니까? [#networkingsendmessage-silently-fails]

`Networking.SendMessage(...)`를 호출해도 메시지를 받는 원격 클라이언트가 없다면 메시지 크기와 전송량, 수신 대상을 확인합니다. 페이로드가 8113바이트를 넘거나 전송 대기열이 256 KB를 넘으면 두 경우 모두 `Networking.WillMessageBeDropped(size)`가 true를 반환합니다. 순간 전송 한도를 다 썼는지는 `Networking.NetworkCloggedPercentage()`로 확인할 수 있으며, 값이 높은 동안에는 전송 빈도를 낮춥니다. `playerIds`에 이미 나간 플레이어의 ID만 들어 있거나 로컬 플레이어의 ID만 들어 있을 수도 있습니다. 로컬 클라이언트에서 보낸 브로드캐스트를 같은 클라이언트에서도 받으려면 `loopback: true`가 필요합니다.

원인에 따라 페이로드를 여러 조각으로 나눠 보내거나, 전송 빈도를 낮추거나, 플레이어 목록을 갱신합니다. 메시지가 폐기되는 조건은 [네트워킹](networking.md)에 모두 정리되어 있습니다.

### 핸들러가 실행되는 클라이언트가 예상과 다릅니까? [#handlers-fire-on-the-wrong-client]

한 클라이언트에서만 실행하려던 로직이 모든 클라이언트에서 실행되거나 어느 클라이언트에서도 실행되지 않는 경우입니다. 모든 클라이언트가 같은 스크립트를 실행하므로 처리 권한은 스크립트에서 정해야 합니다. `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`를 실행 조건으로 쓰면 어느 클라이언트에서도 로직이 실행되지 않습니다. 현재 게임 빌드의 `GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 자리표시자라서 어느 클라이언트에서 비교해도 false가 나오기 때문입니다.

각 클라이언트에서 `Player.GetAllPlayers()`로 플레이어 목록을 가져와 네트워크 ID가 가장 낮은 플레이어를 고르면 모든 클라이언트가 같은 플레이어를 선택합니다. 그 플레이어가 `LocalPlayer.PlayerObject`와 다르면 즉시 반환하고, 상태를 수신할 때도 그 플레이어가 보낸 상태만 적용합니다. 처리 권한을 판별하는 헬퍼와 입장 및 퇴장 처리 방법은 [네트워킹](networking.md#authority-patterns)에 나와 있습니다. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 실행 조건으로 쓰면 프롭을 소환한 플레이어가 처리 권한을 갖습니다.

## 파일 저장소 [#file-storage]

### `FileStorage`를 호출하면 예외가 발생하거나 아무 동작도 하지 않습니까? [#filestorage-calls-throw-or-do-nothing]

프롭과 아바타에는 파일 저장소 함수가 제공되지 않아 빈 스텁을 호출하게 되므로 예외도 발생하지 않고 아무 동작도 하지 않습니다. 월드에서는 사용자가 `FileStorageApiAllowed`를 승인할 때까지 "File Storage API is currently not permitted."라는 메시지와 함께 예외가 발생합니다.

아바타나 프롭에서 파일을 저장해야 한다면 저장 로직을 월드 스크립트로 옮겨 어느 클라이언트가 저장할지 정합니다. 월드 스크립트의 `Start`에서 `WorldPermissions.Request(...)`를 한 번 호출하고, `CurrentPermissions.FileStorageApiAllowed` 값으로 권한을 확인한 뒤 허용된 경우에만 `FileStorage`를 호출합니다.

### 처음 저장할 때 `ArgumentNullException`이 발생합니까? [#the-first-save-throws-argumentnullexception]

사용자가 파일 저장소 사용을 승인했는데도 아직 존재하지 않는 파일에 쓰려고 하면 `ArgumentNullException`이 발생합니다. 존재하지 않는 파일 이름으로 `ReadFile`, `GetFileSize`, `DeleteFile`을 호출할 때도 같은 예외가 발생합니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한까지 승인받지 않은 상태에서 존재하지 않는 파일 이름을 조회하면 빈 결과가 돌아오기 때문입니다. `FileStorageReadRawFiles = true`를 `FileStorageApiAllowed`와 함께 요청하고, 파일을 읽기 전에는 `FileExists`로 파일이 있는지 확인합니다. CCK 4.0.3-Preview.2-WASM은 게임 빌드보다 최신 저장소 코드를 사용하므로 에디터의 CCK 테스트 모드에서는 이 문제가 나타나지 않습니다. 저장소 동작의 전체 차이는 [파일 저장소](file-storage.md#differences-in-the-current-game-build)에 정리되어 있습니다.

### 할당량을 초과해 파일을 쓸 수 없습니까? [#quota-exceeded]

월드에 저장한 데이터가 할당량에 가까워지면 파일 쓰기가 실패할 수 있습니다. 파일을 썼을 때 월드의 `LocalStorage` 폴더에 있는 파일의 총 바이트 수가 `FileStorageStorageLimit`를 넘거나, 월드에 이미 파일이 1000개 있을 때 발생합니다. 쓰기 전에 파일을 삭제해 공간을 확보하거나 `FileStorageStorageLimit`에 더 큰 값을 지정한 뒤 `WorldPermissions.Request`를 다시 호출해 할당량을 늘려 달라고 요청합니다.

## Unity 이벤트 재연결 [#unityevent-rewiring]

### 영구 호출이 스크립트에 전달되지 않습니까? [#persistent-call-doesnt-reach-the-script]

Unity 버튼의 이벤트가 발생했는데도 WASM 스크립트의 메서드가 실행되지 않는다면 다음 항목을 확인합니다.

| 원인 | 해결 방법 |
| --- | --- |
| 영구 호출 대상이 런타임 타입으로 교체되지 않아 여전히 `WasmBehaviour`를 가리킵니다. 빌드가 끝나면 Inspector에서 호출 대상이 `WasmRuntimeBehaviour`로 표시되는지 확인합니다. | CCK로 다시 빌드하면 재연결이 다시 실행됩니다. |
| 스크립트의 메서드에 `public`이 지정되어 있지 않아 공개 메서드를 전제로 하는 재연결 코드가 처리하지 못합니다. | 메서드를 공개로 선언합니다. |
| 메서드에 매개변수가 여러 개 있습니다. 인수를 하나만 받거나 받지 않는 메서드만 재연결할 수 있습니다. | 여러 인수를 구조체 하나로 묶고 문자열이나 바이트 인수 하나로 전달합니다. |

## 문제 보고 [#asking-for-help]

문제를 보고할 때는 CCK와 Unity의 버전, `CCKWasmProjectDescriptor`에서 사용한 옵션 설정, 오류가 표시된 줄의 원문을 포함합니다. 빌드 문제의 오류는 Unity Console에서, 런타임 문제의 오류는 `Player.log`에서 복사합니다. 로그 위치는 [컴파일러 오류와 디버깅](errors-and-debugging.md#where-the-log-is)에 나와 있습니다. 문제를 재현하는 최소 스크립트를 첨부하면 원인을 찾는 데 도움이 되며, 가능하면 [예제](/wasm/examples/) 하나와 비교해 바뀐 부분을 표시합니다.

## 관련 문서 [#related]

링커 구성과 접근 검사 방식은 [권한과 접근 제어](permissions.md), 권한 요청과 승인 절차는 [월드 권한](world-permissions.md), 영구 호출이 재연결되는 과정은 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.
