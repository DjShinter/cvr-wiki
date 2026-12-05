---
title: 문제 해결
description: CVR WASM 스크립트를 작성할 때 자주 겪는 빌드 및 런타임 문제의 증상과 해결 방법을 설명합니다.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

CVR WASM 스크립트를 작성하다 문제가 생기면 아래에서 증상에 맞는 원인과 해결 방법을 확인하세요. Unity와 CCK의 게시 단계에서 생기는 빌드 문제, CVR에서 스크립트를 실행할 때 생기는 문제, 그리고 권한, 직렬화, 네트워킹, 저장소 로직을 점검할 때 볼 항목으로 나뉩니다.

검증기 ID 전체 목록, C# 컴파일러 오류가 ChilloutVR에서 발생하는 이유, 게임 로그의 위치와 검색할 문구는 [컴파일러 오류와 디버깅](errors-and-debugging.md)을 참고하세요.

## 빌드 단계

### 첫 CCK 빌드가 "Installing..."에서 멈춤

첫 빌드에서 진행 표시줄이 "Installing .NET SDK" 또는 "Installing WASI SDK"에 몇 분 넘게 머물 수 있습니다. 처음에는 .NET SDK, WASI SDK, CCK WASM 모듈을 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 내려받으므로 시간이 걸립니다. 한 번 완료되면 다음 빌드부터는 캐시를 사용합니다. 다운로드가 실제로 멈췄다면 일부만 받아진 `local-dotnet/` / `wasi-sdk/` 폴더를 삭제하고 다시 빌드하세요. `WasmBuildUtility.EnsureDotnetInstalled`가 다시 내려받습니다.

### WasmBehaviour 하위 클래스에서 `error CS0103` 발생

타입을 제대로 가져왔는데도 Unity Console에 `The name 'Foo' does not exist in the current context`가 표시됩니다. WASM 게시 단계에서는 `Microsoft.NET.Sdk`가 CCK WASM 모듈의 호환 어셈블리를 사용합니다. 따라서 Unity 에디터에서 전체 `UnityEngine` DLL을 대상으로 컴파일할 때는 통과하더라도, 호환 어셈블리에 없는 타입(예: `UnityEngine.Application`)은 dotnet 게시 단계에서 오류가 납니다. 해당 코드를 제거하거나 바인딩이 있는 API로 바꾸세요. 빠진 API는 [노출되지 않은 API](api/not-exposed.md)에서 확인할 수 있습니다.

### `error NETSDK1005`: 일치하는 프레임워크 없음

dotnet 게시 단계에서 대상 프레임워크 오류가 나면 설치된 dotnet 버전이 `WasmBuildUtility.DotnetVersion`에 지정된 버전과 다른 것입니다. 현재 CCK에서 지정한 버전은 `10.0.100-preview.5.25277.114`입니다. `CVRBuildTools` 안의 `local-dotnet` 폴더를 삭제하고 다시 빌드하면 지정된 버전이 설치됩니다.

### `WasmCompilationException: Failed To Compile Wasm`

CCK 빌드가 실패하고 이 예외 바로 위에 `error` 줄이 하나 이상 표시됩니다. 대개 `error CS*` 형식입니다. 예외 메시지에는 `dotnet publish`의 종료 코드와 경고를 제외한 출력 줄이 모두 들어 있습니다. WASM 쪽에서 스크립트를 컴파일하다 실패한 것이므로 Unity Console을 위로 스크롤해서 해당 오류부터 해결하세요. 흔한 원인은 위에서 설명한 바인딩 없는 API, `IlcDisableReflection=true` 설정에서 리플렉션 없이는 확인할 수 없는 제네릭 메서드, `Update`나 이벤트 핸들러의 유효 범위 밖으로 `Task`를 반환하는 `async void` 메서드입니다.

### ILC에서 리플렉션 오류가 발생함

"Using dynamic code" 관련 경고인 `IL2026` / `IL3050` / `IL3002`가 오류로 처리됩니다. 코드 일부가 런타임 리플렉션을 필요로 하는데 기본 csproj에는 `<IlcDisableReflection>true</IlcDisableReflection>`가 설정되어 있습니다. Unity 바인딩을 쓰는 데는 리플렉션이 거의 필요 없으므로 해당 코드를 제거하는 편이 좋습니다. `CCKWasmProjectDescriptor.enableReflection = true`로 설정할 수도 있지만, 모듈 크기가 크게 늘어납니다.

## 런타임에서 CVR 로그에 표시되는 오류

바인딩이 스크립트로 전달하는 예외는 호스트가 `<import> threw <Type>, dispatching to the wasm module to handle.` 형식으로도 기록합니다. CVR 로그에서 `Transform_set_position_1` 같은 임포트 이름을 확인할 수 있습니다.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

다른 플레이어의 아바타처럼 콘텐츠 루트 바깥에 있는 오브젝트에 값을 쓰려고 했거나, 프롭에서 월드 오브젝트에 값을 쓰려고 한 경우입니다. 외부 오브젝트는 읽을 수 있지만, 쓰려면 자신의 콘텐츠 루트 아래에 있는 자식 오브젝트의 레퍼런스가 필요합니다. 대상 범위가 `None`이면 오브젝트가 프리팹 에셋에 속해 있으므로 씬에 배치된 인스턴스를 사용하세요.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

`Prop.Destroy` 같은 호출은 콘텐츠를 소유한 클라이언트에서만 작동합니다. 프롭의 소유자는 프롭을 소환한 플레이어입니다. 호출 전에 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`인지 확인하거나, 소유자에게 네트워크 메시지를 보내 소유자의 클라이언트에서 호출하도록 하세요.

### 아바타 스크립트에서 모든 Unity 호출이 예외를 일으킴

같은 스크립트가 CCK 테스트 모드와 프롭에서는 동작하지만, 아바타에서는 `transform.position` 같은 접근자에서도 "this script runs as None"이라는 `WasmAccessDeniedException`이 발생합니다. 클라이언트가 아바타 루트의 오브젝트 컨텍스트와 소유자 컨텍스트를 모두 `None`으로 판정하는데, 어떤 접근 마스크도 `None`을 허용하지 않습니다([권한과 접근 제어](permissions.md#layer-2-the-script-context) 참고). 현재 빌드에서는 스크립트로 이 문제를 해결할 수 없습니다. 아바타 로직에서는 접근 검사가 없는 호출만 쓰거나, 로직을 프롭이나 월드로 옮기세요.

### 스크립트가 오류 없이 아무 동작도 하지 않음

호출해도 아무 효과가 없고 로그에도 남지 않는다면 다음 원인을 확인하세요.

| 원인 | 확인할 사항 |
| --- | --- |
| 프롭이나 아바타에서 월드 전용 함수를 호출했습니다. 프롭 링커에 함수가 없어 해당 임포트가 빈 스텁으로 채워졌습니다. | [바인딩 목록](api/bindings-surface.mdx)과 [WASM 런타임 구조](architecture.md#what-only-the-world-linker-has)를 참고하세요. |
| 이 클라이언트에서 해당 함수에 바인딩이 없습니다. | 게임에서 해당 타입의 바인더(예: `WasmScripting.Bindings.UnityEngine.TransformLinks`)나 CVR 바인더 클래스(`PlayerBindings` 등)를 찾아보세요. |
| 프롭과 아바타에는 일부 오버로드의 바인딩만 있는데 다른 오버로드를 호출했습니다. 현재 게임 빌드에는 오버로드별로 바인딩이 다른 멤버가 없으므로, 이후 빌드에서 그런 멤버가 추가될 때만 해당합니다. | [타입 레퍼런스](api/types/)의 해당 멤버 배지에 사용할 수 있는 오버로드가 표시됩니다. |
| CCK 모듈에는 API가 선언되어 있지만 게임에서 바인딩을 제공하지 않습니다(`CVR.CVRClone`). | [노출되지 않은 API](api/not-exposed.md#in-the-module-but-not-callable)를 참고하세요. |
| 스텁을 호출했더니 오브젝트가 반환됐습니다. 스텁은 null이 아닌 핸들 `0`을 반환하므로 null 검사를 통과합니다. 그 오브젝트에 다음 호출을 하면 실패하거나 엉뚱한 오브젝트에 적용됩니다. | 호출 전에 콘텐츠 유형을 확인하세요. 호출 결과만으로는 판별할 수 없습니다. |
| 이벤트 메서드 이름이 `UnityEvents` 또는 `GameEvents`의 항목 이름과 정확히 일치하지 않습니다. | `OnWorldPermissionsChanged`를 사용하세요. `OnPermissionsResult`로는 이벤트가 전달되지 않습니다. |
| UnityEvent 영구 호출이 재연결되지 않았습니다. | 대상이 `WasmBehaviour` 하위 클래스인지 확인하고 다시 빌드하세요. |
| 가드가 값을 제한했습니다. 예를 들어 `Light.cullingMask`에서는 레이어 13~15가 빠지며 그림자 거리도 제한됩니다. | [제한](limits.md#guards)을 참고하세요. |

이벤트 이름은 `WasmScripting.Enums.UnityEvents`와 `GameEvents` 열거형을, 호출하는 API는 바인딩 목록을 기준으로 확인하세요. 월드 전용 코드는 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감싸세요.

### 로그에 `TrapException`이 표시됨

호출이 연산 한도를 초과했거나 게스트에서 트랩이 발생한 경우입니다. 메모리 범위를 벗어나거나, 실행되면 안 되는 명령에 도달하거나, 게스트 예외를 처리하지 않으면 트랩이 발생할 수 있습니다. 로드 중이나 비헤이비어를 생성하는 중에 트랩이 발생하면 VM이 비정상 종료 상태로 표시되고 이후 이벤트는 실행되지 않습니다. 그 뒤에 처리하는 이벤트에서 트랩이 발생하면 로그에 기록되고 VM은 계속 실행됩니다. 따라서 `Update`에서 연산 한도를 넘으면 프레임마다 같은 문제가 반복됩니다.

연산량이 많은 작업은 여러 프레임에 나누고, 플레이어나 씬 오브젝트를 순회하는 긴 루프는 피하세요. 예상할 수 있는 예외는 핸들러 안에서 처리하세요. 프롭과 아바타의 연산 한도는 호출당 50 ms, 초당 50 ms이며, 월드는 호출당 200 ms, 초당 200 ms입니다([제한](limits.md#compute-budget) 참고).

### 텍스처, 셰이더 또는 물리 관련 호출에서 `InvalidOperationException` 발생

가드가 인수를 거부했습니다. 크기가 16384픽셀 또는 1 GiB를 넘는 텍스처, 초기화되지 않은 텍스처, `_CCK`, `_AudioTexture`, `_Udon` 중 어느 접두사로도 시작하지 않는 전역 셰이더 속성, 1000을 넘는 중력, 유한하지 않은 값은 허용되지 않습니다. [제한](limits.md#guards)에 나오는 범위 안에서 값을 사용하세요.

### `OnWorldPermissionsChanged`가 발생하지 않음

사용자가 CVR UI에서 권한을 바꿔도 스크립트가 반응하지 않습니다. 메서드 이름이 열거형의 항목 이름과 정확히 일치하지 않거나, 메서드가 정적이거나, 파라미터가 있는 경우입니다. 메서드를 찾을 때 `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`를 사용하므로 비공개 메서드도 괜찮지만, 이 이벤트에는 파라미터가 없어야 합니다. 시그니처가 정확히 `void OnWorldPermissionsChanged()`인지 확인하세요.

## 다시 빌드한 뒤 오류 표시 없이 달라지는 런타임 동작

### 다시 빌드하면 공개 필드가 초기화됨

Unity Inspector에서 설정한 값이 CCK 빌드 후 기본값으로 돌아갑니다. 필드가 `public`이지만 지원되지 않는 타입이거나, 필드가 속한 클래스에 `[WasmSerialized]`가 빠진 경우입니다. 지원하는 타입으로 바꾸거나([직렬화](serialization.md) 참고), 커스텀 타입이라면 클래스에 `[WasmSerialized]`를 붙이세요.

### 로드할 때마다 비공개 필드가 초기화됨

스크립트를 다시 로드해도 유지되어야 할 비공개 카운터나 캐시가 0에서 다시 시작합니다. 비공개 필드는 기본적으로 직렬화되지 않으므로 해당 필드에 `[WasmSerialized]`를 붙이세요.

### 공개 필드 값이 초기화되지 않고 남음

UI 상태 값이나 디버그 카운터가 초기화되지 않는다면 공개 필드가 기본적으로 직렬화되기 때문입니다. 해당 필드에 `[NonWasmSerialized]`를 붙이세요.

## 네트워킹

### `Networking.SendMessage`가 오류 없이 실패함

`Networking.SendMessage(...)`를 호출했는데 어떤 원격 클라이언트도 메시지를 받지 못한다면 몇 가지 원인이 있을 수 있습니다. 페이로드가 8113바이트를 넘거나 전송 대기열이 256 KB를 넘으면 두 경우 모두 `Networking.WillMessageBeDropped(size)`가 true를 반환합니다. 순간 전송 한도에 닿았는지는 `Networking.NetworkCloggedPercentage()`로 확인할 수 있습니다. 값이 높을 때는 전송 빈도를 낮추세요. `playerIds`에 이미 나간 플레이어의 ID만 있거나 자신의 ID만 있을 수도 있습니다. 자신이 보낸 브로드캐스트를 받으려면 `loopback: true`가 필요합니다.

원인에 따라 페이로드를 나눠 보내거나, 전송 빈도를 낮추거나, 플레이어 목록을 갱신하세요. 메시지를 폐기하는 조건은 [네트워킹](networking.md)에 정리되어 있습니다.

### 의도한 클라이언트에서 핸들러가 실행되지 않음

한 클라이언트에서만 실행하려던 로직이 모든 클라이언트에서 실행되거나 어디에서도 실행되지 않습니다. 모든 클라이언트가 같은 스크립트를 실행하므로 어떤 플레이어에게 처리 권한을 줄지 코드에서 정해야 합니다. `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`를 실행 조건으로 쓰면 어디서도 실행되지 않습니다. 현재 게임 빌드의 `GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 자리표시자라서 모든 클라이언트에서 비교 결과가 false입니다.

각 클라이언트에서 `Player.GetAllPlayers()`로 가져온 플레이어 중 네트워크 ID가 가장 낮은 플레이어를 고르면 모두 같은 결과를 얻습니다. 그 플레이어가 `LocalPlayer.PlayerObject`인 경우에만 로직을 실행하고, 그 외에는 바로 반환하세요. 수신할 때도 그 플레이어가 보낸 상태만 적용하세요. 헬퍼와 입장 및 퇴장 처리 방법은 [네트워킹](networking.md#authority-patterns)을 참고하세요. 프롭에서는 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 조건으로 사용하면 프롭을 소환한 플레이어가 처리 권한을 갖습니다.

## 파일 저장소

### `FileStorage` 호출에 예외가 발생하거나 아무 동작도 하지 않음

프롭이나 아바타의 경우 파일 저장소 함수가 빈 스텁이라 호출해도 예외 없이 아무 동작도 하지 않습니다. 월드에서는 사용자가 `FileStorageApiAllowed`를 승인할 때까지 "File Storage API is currently not permitted."라는 예외가 발생합니다.

아바타나 프롭 스크립트에서 파일을 저장하려면 저장 로직을 월드 스크립트로 옮기고, 어느 클라이언트가 저장할지도 그 스크립트에서 정하세요. 월드 스크립트의 `Start`에서 `WorldPermissions.Request(...)`를 한 번 호출하고, `CurrentPermissions.FileStorageApiAllowed`가 허용된 경우에만 `FileStorage`를 호출하세요.

### 처음 저장할 때 `ArgumentNullException`이 발생함

사용자가 파일 저장소를 허용했는데도 아직 없는 파일에 쓰려고 하면 `ArgumentNullException`이 발생합니다. 존재하지 않는 파일 이름으로 `ReadFile`, `GetFileSize`, `DeleteFile`을 호출해도 같은 예외가 발생합니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles`도 허용되어 있지 않으면, 파일이 없는 이름을 조회했을 때 빈 결과가 돌아옵니다. `FileStorageReadRawFiles = true`를 `FileStorageApiAllowed`와 함께 요청하고, 읽기 전에는 `FileExists`를 확인하세요. CCK 4.0.3-Preview.2-WASM에는 게임 빌드보다 최신 저장소 코드가 들어 있어 에디터의 CCK 테스트 모드에서는 이 문제가 나타나지 않습니다. 전체 차이는 [파일 저장소](file-storage.md#differences-in-the-current-game-build)를 참고하세요.

### 할당량 초과

월드가 할당량에 가까워지면 쓰기가 실패하기 시작합니다. 새로 쓰면 월드의 `LocalStorage` 폴더에 있는 파일의 총 바이트 수가 `FileStorageStorageLimit`를 초과하거나, 월드에 이미 파일이 1000개 있는 경우입니다. 쓰기 전에 파일을 삭제하거나, `FileStorageStorageLimit`를 더 큰 값으로 지정해 `WorldPermissions.Request`를 다시 호출해 더 큰 할당량을 요청하세요.

## UnityEvent 재연결

### 영구 호출이 스크립트에 전달되지 않음

Unity 버튼을 눌러 이벤트가 발생해도 WASM에서 메서드가 실행되지 않는다면 다음 원인을 확인하세요.

| 원인 | 해결 방법 |
| --- | --- |
| 영구 호출 대상이 런타임 타입으로 교체되지 않고 여전히 `WasmBehaviour`입니다. 빌드 후 Inspector에서 대상이 `WasmRuntimeBehaviour`인지 확인하세요. | CCK로 다시 빌드해 재연결을 다시 실행하세요. |
| 스크립트의 메서드에 `public`이 지정되어 있지 않습니다. 재연결은 메서드가 공개되어 있다고 가정합니다. | 메서드를 공개로 바꾸세요. |
| 메서드에 파라미터가 여러 개 있습니다. 인수가 하나이거나 없는 메서드만 재연결할 수 있습니다. | 여러 인수를 구조체 하나로 묶어서 문자열 또는 바이트 인수 하나로 전달하세요. |

## 도움 요청하기

문제를 보고할 때는 CCK와 Unity 버전, `CCKWasmProjectDescriptor`에서 켜거나 끈 옵션을 적어 주세요. 빌드 문제라면 Unity Console, 런타임 문제라면 `Player.log`에서 오류 줄을 그대로 복사해 첨부하세요. 로그 위치는 [컴파일러 오류와 디버깅](errors-and-debugging.md#where-the-log-is)에서 확인할 수 있습니다. 문제를 재현하는 최소 스크립트를 첨부하면 원인을 찾기 쉽습니다. 가능하면 [예제](/wasm/examples/) 하나를 기준으로 바꾼 부분을 보여 주세요.

## 관련 문서

링커가 나뉘는 방식과 접근 검사는 [권한과 접근 제어](permissions.md), 권한 요청과 승인 과정은 [월드 권한](world-permissions.md), 영구 호출이 재연결되는 방식은 [Unity 이벤트 재연결](unity-events-rewiring.md)을 참고하세요.
