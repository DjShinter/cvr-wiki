---
title: 컴파일러 오류와 디버깅
description: 검증기 진단 ID부터 Unity 빌드 실패와 게임 로그까지, ChilloutVR WASM 스크립트에서 발생하는 문제의 원인을 찾는 방법입니다.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM 스크립트 문제는 세 곳에서 확인할 수 있습니다. cvr.wiki 검증기는 C# 컴파일러의 진단 ID(`CS`와 `WASM`)와 ChilloutVR의 진단 ID(`CVR`)를 표시하고, Unity Console에는 CCK가 모듈을 빌드하다 실패한 원인이 나옵니다. 게임의 `Player.log`에는 런타임에 일어난 일이 기록됩니다. 먼저 검증기 오류를 모두 해결한 뒤 Unity Console에서 빌드 실패 원인을 확인하세요. 컴파일은 되는데 스크립트가 작동하지 않으면 게임을 다시 시작하기 전에 `Player.log`를 확보하세요.

## 오류가 발생하는 단계

스크립트가 게임에서 실행되기까지 세 단계의 검사를 거치며, 단계마다 문제를 확인하는 곳이 다릅니다.

| 단계 | 확인하는 곳 | ID 또는 검색어 | 잡아내는 문제 |
| --- | --- | --- | --- |
| 1. 검증기 | [스크립트 검증기](validator.mdx), `POST https://cvr.wiki/api/validate` 또는 MCP 도구 `validate_script` | `CS####`, `WASM####`(출처 `roslyn`), `CVR####`(출처 `cvr`) | CCK WASM 모듈 0.0.86과 그 소스 생성기를 사용해 실제로 컴파일할 때 발생하는 C# 오류를 찾습니다. 바인딩되지 않은 API, 프롭이나 아바타에서의 월드 전용 호출, 제거되는 컴포넌트, `partial`이나 `[ExternallyVisible]` 누락 등 ChilloutVR 규칙도 검사합니다. |
| 2. Unity에서 CCK 빌드 | Unity Console과 뒤이어 표시되는 "Script Compilation Failed" 대화 상자 | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | 빌드에 포함된 모든 스크립트에서 같은 종류의 컴파일러 오류를 확인할 수 있습니다. 빌드 도구 모음을 다운로드하거나 설치하다 발생한 문제도 표시됩니다. |
| 3. 게임 런타임 | 게임 데이터 폴더의 `Player.log` | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` 등 | 접근 검사, 연산 한도 초과, 가드, 모듈 누락, 월드 권한, 네트워크 실패와 스크립트에서 남긴 `Debug.Log` 출력이 기록됩니다. |

이 순서대로 확인하세요. 검증기에서 실패하는 스크립트는 CCK 빌드에서도 실패합니다. 빌드가 성공해도 런타임에 아무 동작도 하지 않을 수 있으므로, 앞의 두 단계에 문제가 없다면 게임 로그를 확인하세요.

## ChilloutVR 검사(CVR ID)

검증기는 이 ID를 `source: "cvr"`로 표시하며, 각 ID의 의미는 바뀌지 않습니다. 자동 모드에서는 표에서 각 검사에 처음 적힌 심각도를 적용합니다. 콘텐츠 유형(`world`, `prop` 또는 `avatar`)을 선택하면 콘텐츠 유형 검사(`CVR0101`부터 `CVR0104`까지)의 심각도가 두 번째 값으로 올라갑니다.

| ID | 심각도 | 의미 | 해결 방법 |
| --- | --- | --- | --- |
| `CVR0001` | 오류 | `{` `(` `[`의 짝이 맞지 않거나 문자열, 보간 문자열, 문자 리터럴 또는 블록 주석이 닫히지 않았습니다. | 메시지가 가리키는 괄호나 리터럴을 닫으세요. 뒤따르던 오류가 함께 사라지는 경우가 많습니다. |
| `CVR0002` | 오류 | 샌드박스에 없는 네임스페이스를 `using`으로 가져옵니다. 예를 들어 `System.IO`, `System.Net`, `System.Runtime.InteropServices`가 있습니다. | 해당 `using`과 그 네임스페이스를 사용하는 코드를 제거하세요. 대체 API는 [노출되지 않은 API](api/not-exposed.md)를 참고하세요. |
| `CVR0003` | 오류 | `UnityEngine.Application`이나 `System.IO.File`처럼 샌드박스에 없는 타입을 사용합니다. | 바인딩된 대체 타입을 사용하세요. 예를 들어 월드에서는 `FileStorage`를 `File` 대신 쓸 수 있습니다. |
| `CVR0004` | 오류 | `[DllImport]`가 있습니다. 모듈은 네이티브 라이브러리를 로드할 수 없습니다. | 이 특성을 제거하세요. 네이티브 코드와의 상호 운용은 지원되지 않습니다. |
| `CVR0005` | 경고 | 리플렉션을 사용합니다. `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit`, `dynamic`이 여기에 해당합니다. 기본 빌드에서는 `IlcDisableReflection`을 설정합니다. | `switch`나 델리게이트 테이블로 바꾸세요. 모듈 크기가 커져도 괜찮다면 `CCKWasmProjectDescriptor`에서 `enableReflection`을 켜세요. |
| `CVR0006` | 오류 | 클래스가 `MonoBehaviour`를 상속합니다. | `WasmScripting.WasmBehaviour`를 상속하세요. |
| `CVR0007` | 경고 | 파일에 `WasmBehaviour`를 상속하는 클래스가 없어 빌드 단계에서 실행할 클래스를 찾지 못합니다. | 헬퍼 파일이라면 그대로 두어도 됩니다. 실행할 스크립트라면 클래스가 `WasmBehaviour`를 상속하게 하세요. |
| `CVR0008` | 경고 | `WasmBehaviour` 클래스나 `[WasmSerialized]` 타입에 `partial`이 빠져 있습니다. | `public partial class`로 선언하세요. `WasmBehaviour`라면 컴파일도 `CS0260` 오류로 실패합니다. |
| `CVR0009` | 경고 | `OnGUI`나 `OnApplicationQuit`처럼 WASM이 전달하지 않는 Unity 이벤트입니다. `WasmBehaviour`에는 빈 스텁만 있습니다. | 실제로 전달되는 이벤트로 로직을 옮기세요. [이벤트](events.md)를 참고하세요. |
| `CVR0010` | 정보 | 스크립트가 구현한 Unity 이벤트를 나열합니다. | 수정할 사항은 없습니다. 사용하려는 이벤트가 모두 목록에 있는지 확인하세요. 이름에 오타가 있으면 목록에 나오지 않습니다. |
| `CVR0011` | 정보 | 스크립트가 구현한 게임 이벤트를 나열합니다. | `CVR0010`과 같습니다. |
| `CVR0012` | 오류 | CVR API 타입에서 CCK 스텁에 없는 멤버를 호출했습니다. 사용할 수 있는 메서드와 이름이 가장 비슷한 멤버가 함께 표시됩니다. | 목록에 있는 메서드를 사용하세요. 존재하지 않는 헬퍼를 지어내지 마세요. |
| `CVR0013` | 경고 | 바인딩된 Unity 타입의 멤버 중 게임의 바인더가 노출하지 않는 멤버입니다. 이름이 가장 비슷한 멤버가 함께 표시됩니다. | 오타를 고치거나 [바인딩 목록](api/bindings-surface.mdx)에서 바인딩된 멤버를 고르세요. |
| `CVR0014` | 경고 | 로컬 변수의 타입이 바인딩되지 않았고 CCK에도 없으며 스크립트에도 선언되어 있지 않습니다. | 빠진 `using`을 추가하거나 모든 스크립트를 함께 검사해 해당 타입을 확인하세요. 아래 `CS0246`을 참고하세요. |
| `CVR0015` | 경고 | 같은 문제가 필드에서 발견됐습니다. | `CVR0014`와 같습니다. |
| `CVR0016` | 정보 | `[WasmSerialized]`가 없는 비공개 필드입니다. 직렬화할 때 값이 보존되지 않습니다. | 값을 보존해야 한다면 `[WasmSerialized]`를 추가하세요. 그럴 필요가 없다면 무시해도 됩니다. [직렬화](serialization.md)를 참고하세요. |
| `CVR0017` | 경고 | `UnityEngine.UI.Button`이나 `TMP_InputField`처럼 자체 바인더가 없는 UI 타입입니다. | Inspector에서 영구 UnityEvent로 UI를 스크립트에 연결하세요. 스크립트에서는 해당 UI의 메서드를 호출하지 마세요. |
| `CVR0018` | 정보 | 이벤트 메서드가 아닌 공개 인스턴스 메서드로, 반환 타입은 `void`이고 인수를 최대 하나 받습니다. UnityEvent에서 호출하려면 `[ExternallyVisible]`이 필요합니다. | 버튼, 토글 또는 `CVRInteractable`이 호출하는 모든 메서드에 `[ExternallyVisible]`을 추가하세요. |
| `CVR0019` | 경고 | 공개 메서드가 아닌 곳에 `[ExternallyVisible]`이 붙어 있습니다. | 메서드를 `public`으로 선언하세요. |
| `CVR0020` | 경고 | 인수를 두 개 이상 받는 메서드에 `[ExternallyVisible]`이 붙어 있습니다. 영구 호출은 인수를 전달하지 않거나 하나만 전달합니다. | `int`, `float`, `string`, `bool`, `Object` 중 한 타입의 인수 하나를 받도록 바꾸세요. |
| `CVR0021` | 경고 | `TriggerScriptEvent("Name")` 또는 `SendCustomEvent("Name")`에 지정한 메서드에 `[ExternallyVisible]`이 없어 이름으로 찾아 호출할 수 없습니다. | `[ExternallyVisible]`을 추가하세요. |
| `CVR0101` | 경고, 오류 | 프롭이나 아바타에서 월드 전용 API를 사용합니다. 로드는 되지만 아무 동작도 하지 않고 기본값을 반환합니다. | `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감싸거나 로직을 월드로 옮기세요. |
| `CVR0102` | 경고, 오류 | 이 콘텐츠 유형에서 제거되는 컴포넌트 타입이므로 `GetComponent`로 찾을 수 없습니다. | 이 콘텐츠 유형의 허용 목록에 있는 컴포넌트를 사용하세요. |
| `CVR0103` | 정보, 오류 | 이 콘텐츠 유형에서 예외를 던지는 API입니다. 현재 게임 빌드에서는 아바타 스크립트에서 접근 검사를 거치는 모든 멤버가 해당합니다. | 이 콘텐츠 유형에서는 해당 호출을 피하세요. [권한](permissions.md)을 참고하세요. |
| `CVR0104` | 정보, 경고 | 자신의 아바타에만 남는 컴포넌트입니다. | 다른 플레이어 쪽의 아바타 복사본에는 이 컴포넌트가 없다는 점을 고려하세요. |
| `CVR0105` | 정보, 경고 | 프롭과 아바타에서 일부 오버로드만 바인딩된 멤버입니다. 현재 게임 빌드에는 이런 멤버가 없어 이 메시지가 표시될 일은 없습니다. | 타입 페이지에 나오는 오버로드를 사용하거나 호출을 월드 스크립트로 옮기세요. |

어느 쪽에서든 심각도가 오류인 진단이 하나라도 나오면 응답의 `success`는 false입니다. CVR 검사는 파일을 한 번에 하나씩 읽습니다. 다른 스크립트에 선언한 타입을 사용할 때는 모든 파일을 `files`에 함께 보내야 `CVR0014` 또는 `CVR0015`가 표시되지 않습니다.

## C# 컴파일러 오류

`roslyn` 진단은 CCK WASM 모듈을 사용해 스크립트를 컴파일할 때 나옵니다. Unity에서 CCK 빌드 중 표시하는 오류와 같습니다. 아래 표에는 제작자가 자주 만나는 오류의 실제 검증기 메시지와 ChilloutVR에서의 발생 원인을 정리했습니다.

| ID | 메시지(발췌) | ChilloutVR에서의 원인 | 해결 방법 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK 소스 생성기는 직렬화와 이벤트 전달을 위해 모든 `WasmBehaviour`에 두 번째 `partial` 선언을 추가합니다. | `public partial class Hello : WasmBehaviour`로 선언하세요. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 오타가 있거나 호환 어셈블리에 해당 멤버가 없습니다. `CVR0013`과 함께 추천 멤버가 표시됩니다. | 추천 멤버를 사용하거나 [바인딩 목록](api/bindings-surface.mdx)을 확인하세요. |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API 타입에 없는 정적 멤버를 사용했습니다. `CVR0012`와 함께 실제로 사용할 수 있는 메서드가 표시됩니다. | 목록에 있는 메서드를 고르세요. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using`이 빠졌거나, 타입을 선언한 다른 스크립트가 컴파일에 포함되지 않았습니다. | `using`을 추가하세요. 검증기에서는 모든 스크립트를 `files`에 담아 보내세요. Unity에서는 다른 스크립트가 Hierarchy의 `WasmBehaviour`에 붙어 있거나 `CCKWasmProjectDescriptor`의 `includedScripts`에 등록되어 있는지 확인하세요. 비헤이비어가 아닌 헬퍼 클래스는 반드시 이 목록에 등록하세요. |
| `CS0103` | The name 'Application' does not exist in the current context | 변수를 선언하지 않았거나 호환 코드에 없는 Unity 타입을 사용했습니다. 해당 타입을 사용하면 Unity 에디터 자체의 컴파일은 통과해도 WASM 컴파일은 실패합니다. 샌드박스에서 지원하지 않는 타입이면 `CVR0003`도 표시됩니다. | 변수를 선언하거나 바인딩된 타입으로 바꾸세요. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 타입이 맞지 않습니다. CVR 메서드의 반환 타입을 확인하지 않고 사용했을 때 자주 발생합니다. | [CVR 호스트 함수](api/cvr-bindings.md)에서 시그니처를 확인하고 명시적으로 변환하세요. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour`의 Unity 이벤트는 메서드 이름으로 찾으므로 오버라이드할 대상이 없습니다. | `override`를 빼고 `void Update()`로 작성하세요. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | 클래스가 `MonoBehaviour`를 상속하는데 호환 코드에는 매개변수 없는 생성자가 없습니다. `CVR0006`도 함께 표시됩니다. 생성된 코드가 `new T()`를 호출하므로, `[WasmSerialized]` 타입에 매개변수를 받는 생성자만 있을 때도 발생합니다. | `WasmBehaviour`를 상속하거나 직렬화 대상 타입에 매개변수 없는 공개 생성자를 추가하세요. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` 타입의 매개변수 없는 생성자가 비공개입니다. `WASM0001`도 함께 표시됩니다. | 생성자를 공개로 바꾸세요. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour`나 `[WasmSerialized]` 타입의 매개변수 없는 생성자에 접근할 수 없을 때 CCK 소스 생성기가 내보내는 진단입니다. 게임은 `new T()`로 비헤이비어를 생성합니다. | 생성자를 제거하거나 공개로 바꾸세요. 초기화 코드는 생성자에서 `Awake` 또는 `Start`로 옮기세요. |

`CS0169`처럼 사용하지 않는 필드를 알리는 경고는 빌드를 중단시키지 않습니다. CCK WASM 모듈 0.0.86에서 소스 생성기가 정의하는 진단 ID는 `WASM0001` 하나입니다.

## Unity 빌드 오류

콘텐츠를 빌드하거나 업로드하면 CCK가 스크립트를 모으고, 필요한 경우 빌드 도구 모음을 설치한 뒤 `dotnet publish`를 실행합니다. 빌드 단계와 생성되는 프로젝트는 [빌드 파이프라인](build-pipeline.md)에서 다룹니다. 여기서는 실패했을 때 Unity에 무엇이 표시되는지 설명합니다.

진행률 표시줄에는 현재 단계의 이름이 나옵니다. "Installing .NET SDK", "Installing WASI SDK", "Installing CCK Wasm Module"은 처음 한 번 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 필요한 도구를 다운로드하는 단계입니다. "Compiling Wasm"과 "Compiling Scripts"가 함께 표시되면 컴파일 중이며, "Importing Compiled Wasm Module"이 표시되면 컴파일이 끝난 상태입니다.

`Assembly-CSharp-Editor.dll`의 `WasmBuildUtility`는 컴파일러의 표준 출력과 표준 오류를 한 줄씩 읽습니다. `: warning `이 들어 있는 줄은 경고로 기록합니다. `: error `가 들어 있는 줄은 ID와 관계없이 오류로 기록하므로 `error CS`, `error NETSDK`, 소스 생성기의 `error WASM0001`이 모두 오류에 해당합니다. 오류 줄이 있거나 `dotnet publish`의 종료 코드가 0이 아니면 빌드에 실패합니다. 이때 종료 코드와 경고를 제외한 모든 출력 줄을 담은 `WasmCompilationException`이 발생하고, 이어서 "Script Compilation Failed" 대화 상자에 "Check logs for more info."가 표시됩니다. 구체적인 원인은 Console의 빨간 오류 줄과 예외 메시지에서 확인하세요.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

위 표에서 ID를 찾아보세요. 스크립트를 검증기에 붙여넣으면 같은 오류를 줄 번호와 열 번호까지 확인할 수 있습니다.

경고나 오류에 해당하지 않는 출력은 CCK 제어판의 Settings 탭에서 "Verbose Wasm Build"를 켜야 Console에 표시됩니다. 빌드가 실패하면 이 설정과 관계없이 예외 메시지에 포함됩니다. 컴파일에 성공해도 `Assets/WasmModule.wasm`이 없거나 임포트에 실패하면, 해당 파일 이름을 담은 `FileNotFoundException`이 발생하고 빌드가 중단됩니다.

CCK 4.0.3-Preview.2-WASM 이전에는 CCK가 `error CS`와 `error NETSDK` 줄만 오류로 처리하고 종료 코드를 무시했습니다. 그래서 `WASM0001` 오류가 발생해도 기존 `Assets/WasmModule.wasm`을 그대로 둔 채 빌드를 계속했습니다. 이전 CCK로 빌드한 콘텐츠에는 오래된 모듈이 포함되거나 모듈이 아예 빠질 수 있습니다. 스크립트 변경 사항이 게임에 반영되지 않거나 게임 로그에 `No WasmModuleAsset found`가 나오면 현재 CCK로 다시 빌드하세요.

다운로드에 문제가 생기면 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0`, `Failed to install latest CCK Wasm Module` 중 하나가 표시됩니다. 뒤이어 예외가 기록되고 같은 대화 상자가 열립니다. 예외는 대개 다운로드 중 발생한 네트워크 오류입니다. 에디터에서 `dot.net`, `github.com`, `files.chilloutvr.net`에 접속할 수 있는지 확인한 뒤 다시 빌드하세요. CCK는 .NET 설치 스크립트와 WASI SDK 압축을 푸는 `tar` 호출의 종료 코드를 확인합니다. 둘 중 하나라도 실패하면 명령, 종료 코드, 출력을 담은 예외가 발생합니다. 설치에 실패한 뒤 손상된 폴더가 남아 있으면 `CVRBuildTools` 안의 `local-dotnet` 폴더를 삭제하고 다시 빌드하세요. `wasi-sdk`나 `CCKWasmModule`이 손상됐다면 해당 폴더를 삭제한 뒤 다시 빌드하세요. CCK는 Windows와 Linux 에디터에서만 빌드 도구 모음을 설치합니다. 첫 빌드가 멈추거나 `NETSDK1005`가 표시되면 [문제 해결의 빌드 단계 항목](troubleshooting.md#build-time)을 참고하세요.

빌드 중에는 스크립트를 대상으로 하는 영구 UnityEvent 호출마다 CCK가 `[RewireUnityEvents]` 줄을 하나씩 남깁니다. 예를 들면 `Door.Open() -> TriggerScriptEvent`가 있습니다. 버튼이 작동하지 않으면 로그에서 해당 버튼의 호출 대상을 찾으세요. 줄 끝에 `-> no-op (disabled)`가 있거나 `Unhandled argument mode` 경고가 나오면 호출이 실행되지 않은 이유를 확인할 수 있습니다. 재연결 방식은 [Unity 이벤트 재연결](unity-events-rewiring.md)에서 다룹니다.

CCK의 테스트 모드에서는 모듈이 에디터 안에서 실행되며 `Debug.Log` 출력은 Unity Console에 표시됩니다. 빠르게 확인할 때 쓰고, 실제 동작은 게임에서도 확인하세요. 게임에서는 소유권과 접근 검사가 다르게 적용되며, 아바타 스크립트에서 특히 차이가 큽니다. 자세한 이유는 [권한](permissions.md)을 참고하세요.

## 게임에서 런타임 디버깅

콘텐츠가 게임에 들어가면 호스트와 스크립트가 보고하는 내용은 모두 Unity의 플레이어 로그에 기록됩니다. 로그 전반은 [게임 로그](/logs/)에서 다룹니다. 여기서는 WASM 스크립트가 로그에 남기는 내용을 살펴봅니다.

### 로그 위치

현재 게임 빌드는 Unity의 영구 데이터 경로에 `Player.log`를 씁니다. ChilloutVR에서는 `ChilloutVR\ChilloutVR` 폴더가 `AppData\LocalLow` 아래에 있습니다. 게임 자체의 오류 메시지에는 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`로 표시됩니다.

| 시스템 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Proton을 사용하는 Linux | 게임이 설치된 Steam 라이브러리 안의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

게임을 실행할 때마다 Unity는 새 `Player.log`를 만들고, 기존 로그의 이름을 `Player-prev.log`로 바꿉니다. 게임을 다시 시작하기 전에 로그를 확보하세요. 이미 한 번 다시 시작했다면 문제가 발생한 세션의 로그는 `Player-prev.log`에 있습니다. 두 번째로 다시 시작하면 해당 로그는 사라집니다.

### 로그 폴더 열기

메인 메뉴에서 Settings를 열고 Support를 선택한 뒤 "Open Logs Folder"를 누르세요. Windows에서는 파일 탐색기가 열리고 `Player.log`가 선택됩니다. Proton에서는 이 버튼이 Wine 자체의 Explorer를 실행합니다. 데스크톱의 파일 관리자가 열리지 않을 수 있으므로 위 경로로 직접 이동하는 편이 편합니다.

### 로그 형식

게임 자체 로거가 남긴 줄에는 기록 시각과 메시지를 남긴 메서드가 표시됩니다. 예를 들면 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`처럼 나옵니다. Unity의 `Debug` 클래스가 남긴 줄에는 시각이 표시되지 않으며, 뒤에 스택 트레이스가 몇 줄 붙는 경우가 많습니다.

`Debug.Log`, `Debug.LogWarning`, `Debug.LogError`는 모든 콘텐츠 유형에서 바인딩되며, 작성한 텍스트를 각각 Unity의 `Debug.Log`, `LogWarning`, `LogError`에 그대로 전달합니다. 로그 줄만으로는 어느 스크립트가 메시지를 남겼는지 알 수 없으므로, 메시지 앞에 `[Door]`처럼 검색할 수 있는 태그를 붙이세요. 실행 지점만 표시하기보다 로직이 참조하는 값도 기록해 두면 원인을 찾기 쉽습니다. 소유자 컨텍스트, 플레이어 ID, `WorldPermissions.CurrentPermissions`의 결과 등이 그 예입니다.

바인딩에서 예외가 발생하면 호스트는 `<import> threw <ExceptionType>, dispatching to the wasm module to handle.`과 함께 예외 전체를 로그에 남깁니다. 이후 예외를 스크립트에 전달하므로 스크립트에서 처리할 수 있습니다. 임포트 이름(예를 들어 `FileStorage_fn_FileExists_1`)을 보면 어느 API에서 실패했는지 알 수 있습니다. 스크립트가 예외를 처리하지 않으면 대개 바로 다음 줄에 같은 메시지가 16진수 주소와 함께 다시 나옵니다. 주소는 메시지 맨 앞에 붙습니다.

### 검색할 로그 메시지

| 검색어 | 의미 | 해결 방법 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 월드 모듈을 설정하는 중입니다. | 스크립트가 있는 월드에서 이 줄이 보이지 않으면 월드에 `WasmVMAnchor`가 없는 상태입니다. 다시 빌드하세요. |
| `Registering wasm for` | 모듈이 있는 프롭이나 아바타를 설정하는 중입니다. | 이 줄이 보이지 않으면 프롭이나 아바타에 모듈이 빠진 채로 업로드된 것입니다. |
| `No WasmModuleAsset found on` | 콘텐츠에 `WasmVMAnchor`는 있지만 모듈이 없습니다. 해당 콘텐츠의 스크립트는 하나도 실행되지 않습니다. | 현재 CCK로 다시 빌드하고 표시되는 오류를 모두 해결하세요. 위의 빌드 오류 항목을 참고하세요. |
| `World processing was done late, WASM will not be available for this world.` | 호스트가 월드 전체의 WASM 설정을 건너뛰었습니다. | 스크립트 외부에서 발생한 문제입니다. 월드에 다시 입장하세요. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`입니다. 스크립트가 자기 콘텐츠 루트 밖의 오브젝트에 값을 쓰려고 했습니다. | 자신의 루트 아래에 있는 오브젝트만 수정하세요. [권한](permissions.md)을 참고하세요. |
| `requires Self owner context, this script runs as Other` | 프롭을 소환한 플레이어처럼 콘텐츠를 소유한 클라이언트에서만 호출할 수 있습니다. | 먼저 `WasmUtils.GetOwnerContext()`를 확인하거나 소유자에게 네트워크 메시지를 보내세요. |
| `this script runs as None` | 아바타 스크립트에서 접근 검사가 실행됐습니다. 현재 게임 빌드에서는 이런 접근 검사가 모두 실패합니다. | 아바타에서는 접근 검사가 없는 호출만 사용하거나 로직을 프롭이나 월드로 옮기세요. |
| `File Storage API is currently not permitted.` | 사용자가 승인하기 전에 월드가 `FileStorage`를 호출했습니다. | `WorldPermissions.Request`로 권한을 요청한 뒤 `OnWorldPermissionsChanged`를 기다리세요. [월드 권한](world-permissions.md)을 참고하세요. |
| `only https protocol is allowed in http api` | 월드 권한 요청에 HTTPS가 아닌 주소가 들어 있습니다. | `https://` 주소만 사용하세요. |
| `WasmVM threw a trap exception:` | 비헤이비어를 생성하거나 로드하다 트랩이 발생했습니다. VM은 충돌 상태로 표시되며 이후 이벤트를 받지 않습니다. | 메시지를 확인하세요. `Awake`, `Start` 및 필드 초기화 코드는 짧게 작성하고 그 안에서 예외를 처리하세요. |
| `TrapException` | 이벤트 처리 중 트랩이 발생했습니다. 호출이 [연산 한도](limits.md#compute-budget)를 넘었거나 게스트에서 처리되지 않은 예외 또는 잘못된 메모리 접근이 발생했습니다. VM은 계속 실행되므로 문제가 반복됩니다. | 무거운 작업을 여러 프레임에 나누고 예상 가능한 예외를 처리하세요. |
| `WasmInvalidHandleException`과 함께 나오는 `is stale` | 스크립트가 이미 파괴된 오브젝트를 사용했습니다. | 저장해 둔 참조를 사용하기 전에 `obj.IsDestroyed()`로 확인하세요. |
| `InvalidOperationException`과 함께 나오는 `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` 또는 `Global shader properties must use an id` | 가드가 인수를 거부했습니다. | [가드](limits.md#guards)에서 허용하는 인수를 사용하세요. |
| `NotImplementedException` | 바인딩은 있지만 현재 빌드에는 구현되어 있지 않습니다. | 다른 방법을 사용하세요. [CVR 호스트 함수](api/cvr-bindings.md)를 참고하세요. |
| `Purposely crashing the WasmVM.` | 스크립트가 `WasmUtils.CrashVM()`을 호출했습니다. | 의도한 호출이라면 정상입니다. |
| `No WasmBehaviour Exists With Id:` | 콘텐츠가 모듈에 없는 비헤이비어를 요청했습니다. 대개 모듈이 씬보다 오래됐을 때 발생합니다. | 모듈과 콘텐츠가 서로 맞도록 다시 빌드하세요. |
| `Destroying the wrapper.` | 스크립트가 붙은 오브젝트의 인스턴스 생성에 실패해 호스트가 해당 오브젝트를 제거했습니다. | 뒤에 나오는 예외를 확인하세요. |
| `Failed to stub unresolved import` | 모듈이 임포트한 함수에 대응하는 구현을 호스트가 제공하지 못했습니다. | 현재 CCK로 다시 빌드하세요. |
| `Failed to load cached Wasm module` 또는 `Failed to cache Wasm module for asset` | 모듈 캐시에서만 실패했습니다. 모듈은 번들에서 직접 컴파일됩니다. | 이 메시지만 나왔다면 그대로 두어도 됩니다. |
| `[Outbound] Dropped` | 네트워크 메시지를 묶어서 보내는 중 예외가 발생해 해당 메시지가 유실됐습니다. | 전송량을 줄이고 [네트워킹](networking.md)을 참고하세요. |

어떤 문제는 로그에 아무 흔적도 남기지 않습니다. 프롭이나 아바타에서 월드 전용 API를 호출해도 아무 동작을 하지 않습니다. 8113바이트를 넘거나 256 KB 큐 한도를 초과하는 네트워크 메시지는 로그 없이 버려지며, `[ExternallyVisible]`이 없는 UnityEvent 대상 메서드는 호출되지 않습니다. 이런 문제는 검증기와 직접 태그를 붙여 남긴 `Debug.Log` 메시지로 확인하세요.

## AI 도구가 스크립트를 작성할 때

AI 도구로서 사용자를 위해 ChilloutVR 스크립트를 작성할 때는 다음 순서를 따르세요.

1. 스크립트를 사용할 콘텐츠가 월드, 프롭, 아바타 중 무엇인지 사용자에게 묻거나 주어진 정보에서 확인하세요. 콘텐츠 유형에 따라 쓸 수 있는 API가 달라집니다.
2. 문서에서 확인할 수 있는 API만 사용해 스크립트를 작성하세요. 사용하는 모든 CVR 및 Unity 멤버를 [바인딩 목록](api/bindings-surface.mdx) 탐색기, [CVR 호스트 함수](api/cvr-bindings.md) 또는 검증기에서 확인하세요. API, 오버로드, 헬퍼를 지어내지 마세요.
3. cvr.wiki에 접속할 수 있다면 스크립트를 검사하세요. MCP 서버 `https://cvr.wiki/api/mcp`의 `validate_script` 도구를 호출하거나, `POST https://cvr.wiki/api/validate` 요청에 클라이언트 이름을 담은 `User-Agent`를 넣으세요. `target`에는 해당 콘텐츠 유형을 지정하세요. 서로 참조하는 스크립트는 `files`에 담아 함께 보내세요. 심각도가 오류인 진단을 모두 해결하고 `success`가 true가 될 때까지 다시 검사하세요. `compiler`가 `unavailable`이면 C# 컴파일을 확인할 수 없었다고 알리세요.
4. cvr.wiki에 접속할 수 없다면 같은 요청을 계속 시도하지 마세요. 많은 AI 샌드박스는 정해진 사이트만 허용하므로 요청이 실행 환경을 벗어나기도 전에 실패합니다. 스크립트를 사용자에게 전달하고 [스크립트 검증기](validator.mdx)에 붙여넣은 뒤 표시된 오류를 보내 달라고 하세요. claude.ai에서는 사용자가 설정의 허용 도메인에 `cvr.wiki`를 추가하거나, 커스텀 커넥터로 `https://cvr.wiki/api/mcp`를 추가할 수도 있습니다.
5. 경고도 읽으세요. `CVR0101`, `CVR0102`, `CVR0103`은 스크립트가 컴파일되더라도 특정 콘텐츠 유형에서 동작하지 않거나 실패한다는 뜻입니다. `CVR0018`과 `CVR0021`은 `[ExternallyVisible]`이 빠진 곳을 가리킵니다.
6. `summary`를 바탕으로 스크립트가 동작하는 콘텐츠 유형과 Inspector에서 설정해야 할 항목(UnityEvent 연결, `includedScripts`, 월드 권한)을 사용자에게 알려 주세요.

사용자가 컴파일은 되지만 게임에서 작동하지 않는다고 하면 로그를 요청해 확인하세요.

1. 어느 콘텐츠 유형(월드, 프롭, 아바타)에서 실행했는지, 해당 콘텐츠의 소유자인지(프롭을 직접 소환했는지, 월드를 직접 업로드했는지), 어떤 동작을 예상했고 실제로는 어떻게 동작했는지 물어보세요.
2. 아래 메시지를 사용해 로그를 확보하는 절차를 안내하세요.
3. 로그에서 [위 표](#log-lines-to-search-for)의 검색어, 직접 추가한 `Debug.Log` 메시지의 태그, 클래스와 메서드 이름을 검색하세요.
4. 로그에 단서가 없으면 문제가 생기는 코드 앞뒤에 태그를 붙인 `Debug.Log`를 추가하세요. 스크립트를 다시 검증한 뒤 새 로그를 요청하세요.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

검증기는 씬 구성이나 Inspector에서 연결한 항목, 다른 플레이어의 상태까지 확인할 수 없습니다. 컴파일에 성공했다는 이유만으로 스크립트가 작동한다고 말하지 마세요. 바인딩 목록 탐색기나 검증기에서 확인하지 못한 API는 추천하지 마세요. 사용자에게 로그를 보여 줄 때는 관련된 줄만 인용하세요.

## 관련 문서

[스크립트 검증기](validator.mdx) 페이지에서 스크립트 편집기와 검증기 API 레퍼런스를 볼 수 있습니다. [문제 해결](troubleshooting.md)은 자주 발생하는 문제를 증상별로 정리하며, [빌드 파이프라인](build-pipeline.md)은 빌드 과정을 설명합니다. 로그 메시지에 관련된 런타임 규칙은 [제한](limits.md), [권한](permissions.md), [런타임 생명 주기](runtime-lifecycle.md), [네트워킹](networking.md)에서 확인할 수 있습니다. AI 도구에 전달할 지침은 [AI로 WASM 스크립트 작성하기](ai-assisted-authoring.md)에 있습니다.
