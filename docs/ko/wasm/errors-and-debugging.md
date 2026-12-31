---
title: 컴파일러 오류와 디버깅
description: "ChilloutVR WASM 스크립트 오류와 추적 방법을 검증기 ID, Unity 빌드 오류, 게임 로그 줄까지 설명합니다."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

WASM 스크립트에는 문제가 발생할 수 있는 단계가 세 가지 있습니다. cvr.wiki 검증기는 C# 컴파일러 진단 ID(`CS`, `WASM`)와 ChilloutVR 진단 ID(`CVR`)를 표시합니다. CCK에서 모듈을 빌드하는 중에 발생한 오류는 Unity Console에 표시되고, 런타임의 동작은 게임의 `Player.log`에 기록됩니다. 먼저 검증기의 오류를 모두 해결한 뒤 Unity Console에서 빌드 실패 원인을 확인합니다. 컴파일되는데도 스크립트가 동작하지 않으면 게임을 재시작하기 전에 `Player.log`를 확보합니다.

## 단계별 오류 확인 위치 [#where-errors-come-from]

스크립트는 게임에 들어가기까지 세 단계의 검사를 거치며 단계마다 문제를 확인하는 위치가 다릅니다.

| 단계 | 확인 위치 | 진단 ID 또는 검색어 | 검사 대상 |
| --- | --- | --- | --- |
| 1. 검증기 | [스크립트 검증기](validator.mdx), `POST https://cvr.wiki/api/validate` 또는 MCP의 `validate_script` 도구 | `CS####`, `WASM####`(출처 `roslyn`), `CVR####`(출처 `cvr`) | CCK WASM 모듈 0.0.86과 소스 생성기로 실제 컴파일해 C# 오류를 찾아냅니다. ChilloutVR 규칙에 따라 바인딩되지 않은 API, 프롭과 아바타에서의 월드 전용 API 호출, 제거 대상 컴포넌트, `partial` 또는 `[ExternallyVisible]` 누락도 검사합니다. |
| 2. Unity의 CCK 빌드 | Unity Console 및 뒤이어 표시되는 "Script Compilation Failed" 대화 상자 | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | 빌드에 수집된 모든 스크립트에서 검증기와 같은 컴파일러 오류를 찾아내며, 빌드 도구 모음의 다운로드와 설치 문제도 확인합니다. |
| 3. 게임 런타임 | 게임 데이터 폴더의 `Player.log` | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` 등 | 게임에서 거부한 호출, 연산 한도 초과, 가드, 모듈 누락, 월드 권한, 네트워크 오류, 스크립트의 `Debug.Log` 출력을 확인할 수 있습니다. |

표의 순서대로 문제를 해결합니다. 검증기의 `CS` 또는 `WASM` 오류는 CCK 빌드에서도 발생합니다. 두 곳에서 같은 방식으로 컴파일하기 때문입니다(다른 스크립트가 참조하는 파일을 검증할 때 빠뜨린 경우는 아래의 `CS0246` 항목을 참고합니다). `CVR` 검사는 빌드보다 엄격합니다. 프롭에서 월드 전용 API를 호출하면 빌드는 성공해도 아무 동작도 일어나지 않으며, `System.IO.Path`도 빌드할 수 있지만 `CVR0003` 오류가 표시됩니다. 스크립트가 빌드되어도 런타임에 동작하지 않을 수 있으므로 앞의 두 단계에서 문제가 없다면 게임 로그에서 원인을 찾아야 합니다.

## ChilloutVR 검사와 CVR 진단 ID [#chilloutvr-checks-cvr-ids]

검증기는 이 진단에 `source: "cvr"`를 지정하며, 각 ID가 가리키는 의미는 달라지지 않습니다. 자동 모드에서는 표에 나온 첫 번째 심각도를 적용합니다. 콘텐츠 유형(`world`, `prop`, `avatar`)을 직접 선택하면 콘텐츠 유형 검사(`CVR0101`에서 `CVR0104`까지)의 심각도가 두 번째 값으로 높아집니다.

| ID | 심각도 | 의미 | 해결 방법 |
| --- | --- | --- | --- |
| `CVR0001` | 오류 | `{` `(` `[`의 짝이 맞지 않거나 문자열, 보간 문자열, 문자 리터럴 또는 블록 주석을 닫지 않았습니다. | 메시지가 가리키는 괄호나 리터럴을 닫으면 뒤따르는 오류까지 사라지는 경우가 많습니다. |
| `CVR0002` | 오류 | 샌드박스에 없는 네임스페이스를 `using`으로 가져왔습니다. 예를 들면 `System.IO`, `System.Net`, `System.Runtime.InteropServices`가 있습니다. | 해당 `using`과 이를 필요로 하는 코드를 제거합니다. 대체 API는 [노출되지 않은 API](api/not-exposed.md)에서 확인합니다. |
| `CVR0003` | 오류 | `UnityEngine.Application`이나 `System.IO.File`처럼 샌드박스에서 제공하지 않는 타입을 사용했습니다. | 바인딩된 대체 API를 사용합니다. 예를 들어 월드에서는 `FileStorage`로 `File`을 대체할 수 있습니다. |
| `CVR0004` | 오류 | `[DllImport]`를 지정했습니다. 모듈은 네이티브 라이브러리를 로드할 수 없습니다. | 네이티브 코드와의 상호 운용을 지원하지 않으므로 해당 특성을 제거합니다. |
| `CVR0005` | 경고 | `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit`, `dynamic` 등 리플렉션을 사용합니다. 기본 빌드에서는 `IlcDisableReflection`이 설정됩니다. | `switch`나 델리게이트 테이블로 대체합니다. 모듈 크기가 커져도 된다면 `CCKWasmProjectDescriptor`의 `enableReflection`을 켭니다. |
| `CVR0006` | 오류 | 클래스가 `MonoBehaviour`를 상속합니다. | `WasmScripting.WasmBehaviour`를 상속하도록 변경합니다. |
| `CVR0007` | 경고 | 파일에 `WasmBehaviour`를 상속하는 클래스가 없어 빌드 과정에서 실행할 스크립트를 찾지 못합니다. | 헬퍼 파일이라면 문제없습니다. 실행할 스크립트라면 클래스를 `WasmBehaviour`로 만듭니다. |
| `CVR0008` | 경고 | `WasmBehaviour` 클래스 또는 `[WasmSerialized]` 타입에 `partial`이 빠졌습니다. | `public partial class`로 선언합니다. `WasmBehaviour`의 경우 `CS0260` 오류로 컴파일도 실패합니다. |
| `CVR0009` | 경고 | `OnGUI`, `OnApplicationQuit` 등 WASM에서 전달되지 않는 Unity 이벤트를 사용합니다. `WasmBehaviour`에는 해당 이벤트의 빈 스텁만 있습니다. | 실제로 전달되는 이벤트로 로직을 옮깁니다. [이벤트](events.md)를 참고합니다. |
| `CVR0010` | 정보 | 스크립트에 구현된 Unity 이벤트 목록입니다. | 수정할 사항은 없습니다. 필요한 이벤트가 모두 목록에 있는지 확인합니다. 이름에 오타가 있으면 목록에 나타나지 않습니다. |
| `CVR0011` | 정보 | 스크립트에 구현된 게임 이벤트 목록입니다. | `CVR0010`과 같은 방법으로 확인합니다. |
| `CVR0012` | 오류 | CVR API 타입의 멤버를 호출했지만 CCK 스텁에 해당 멤버가 없습니다. 실제로 제공되는 메서드와 이름이 가장 비슷한 후보가 표시됩니다. | 목록에 나온 메서드를 사용합니다. 존재하지 않는 헬퍼를 임의로 만들어 호출하지 않습니다. |
| `CVR0013` | 경고 | 스크립트에서 사용할 수 있는 Unity 타입이지만 게임에서 해당 멤버를 제공하지 않습니다. 이름이 가장 비슷한 후보가 표시됩니다. | 오타를 수정하거나 [바인딩 목록](api/bindings-surface.mdx)에서 바인딩된 멤버를 선택합니다. |
| `CVR0014` | 경고 | 지역 변수의 타입이 바인딩되어 있지 않으며 CCK에도 없고 스크립트에도 선언되지 않았습니다. | 누락된 `using`을 추가하거나 관련 스크립트를 모두 함께 검사해 타입을 확인합니다(아래 `CS0246` 항목 참고). |
| `CVR0015` | 경고 | 필드에서 같은 문제가 발생했습니다. | 해결 방법은 `CVR0014`와 같습니다. |
| `CVR0016` | 정보 | 비공개 필드에 `[SerializeField]`나 `[WasmSerialized]`가 없으면 에디터에서 지정한 값이 전달되지 않습니다. 게임에서는 필드 초기화 코드로 설정한 값으로 시작합니다. | Inspector에서 값을 설정하려면 `[SerializeField]`를 추가합니다. 런타임 상태를 저장하는 필드라면 별도로 지정할 필요가 없습니다. [직렬화](serialization.md)를 참고합니다. |
| `CVR0017` | 경고 | 스크립트에서 `UnityEngine.UI.Button`을 사용합니다. CCK WASM 모듈에는 `Button` 타입이 없으므로 `Button` 타입의 필드나 변수가 있으면 `CS0246` 오류로 CCK 빌드도 실패합니다. | Inspector에서 버튼의 On Click을 `[ExternallyVisible]` 메서드에 연결합니다. 스크립트에서 `interactable` 값을 변경하려면 필드를 `Selectable`로 선언한 뒤 버튼을 해당 필드에 끌어다 놓습니다. |
| `CVR0018` | 정보 | 이벤트에 해당하지 않는 공개 인스턴스 메서드로, 반환 타입이 `void`이고 매개변수가 하나 이하입니다. UnityEvent에서 호출하려면 `[ExternallyVisible]`이 필요합니다. | 버튼, 토글 또는 `CVRInteractable`에서 호출하는 모든 메서드에 `[ExternallyVisible]`을 추가합니다. |
| `CVR0019` | 경고 | 공개 메서드가 아닌데 `[ExternallyVisible]`을 지정했습니다. | 접근 수준을 `public`으로 변경합니다. |
| `CVR0020` | 경고 | 매개변수가 두 개 이상인 메서드에 `[ExternallyVisible]`을 지정했습니다. 영구 호출에서 전달하는 인수는 최대 하나입니다. | `int`, `float`, `string`, `bool`, `Object` 중 한 타입의 매개변수만 받도록 변경합니다. |
| `CVR0021` | 경고 | `TriggerScriptEvent("Name")` 또는 `SendCustomEvent("Name")`에 지정한 메서드에 `[ExternallyVisible]`이 빠져 이름으로 호출할 대상을 찾지 못합니다. | `[ExternallyVisible]`을 추가합니다. |
| `CVR0101` | 경고, 오류 | 프롭이나 아바타에서 월드 전용 API를 사용합니다. 스크립트는 로드되지만 호출은 아무 동작도 하지 않고 기본값을 반환합니다. | `#if CVR_SCRIPTING_CONTEXT_WORLD`로 호출을 감싸거나 로직을 월드로 옮깁니다. |
| `CVR0102` | 경고, 오류 | 해당 콘텐츠 유형에서는 제거되는 컴포넌트이므로 `GetComponent`로 찾을 수 없습니다. | 해당 콘텐츠 유형의 허용 목록에 있는 컴포넌트를 사용합니다. |
| `CVR0103` | 정보, 오류 | 이 콘텐츠 유형에서 호출하면 예외가 발생하는 API입니다. 현재 게임 빌드에서는 아바타 스크립트에서 접근 검사를 거치는 모든 멤버가 이에 해당합니다. | 해당 콘텐츠 유형에서는 호출을 피합니다. [권한](permissions.md)을 참고합니다. |
| `CVR0104` | 정보, 경고 | 해당 콘텐츠 유형에서 API의 일부만 동작합니다. 로컬 아바타에서만 유지되는 컴포넌트이거나, 프롭과 아바타에서 일부 오버로드만 사용할 수 있는 멤버입니다(프롭에서는 인수를 여덟 개 받는 `new Texture2D(...)` 생성자만 동작합니다). | 메시지에 나온 오버로드를 사용하거나 다른 플레이어의 복사본에는 해당 컴포넌트가 없다는 점을 고려합니다. |

두 출처 중 어느 쪽에서든 심각도가 오류인 진단이 하나라도 나오면 응답의 `success` 값은 false입니다. CVR 검사는 파일을 하나씩 읽으므로 다른 스크립트에 선언된 타입을 사용한다면 모든 파일을 `files`에 담아 함께 보내야 `CVR0014`나 `CVR0015`가 표시되지 않습니다.

## C# 컴파일러 오류 [#c-compiler-errors]

`roslyn` 진단은 CCK WASM 모듈로 스크립트를 컴파일할 때 발생하므로 Unity에서 CCK로 빌드할 때도 같은 오류가 출력됩니다. 다음 표에는 제작자가 자주 겪는 오류의 실제 검증기 메시지와 ChilloutVR에서 각 오류가 발생하는 원인을 정리했습니다.

| ID | 메시지 발췌 | ChilloutVR에서의 발생 원인 | 해결 방법 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK 소스 생성기는 직렬화와 이벤트 전달을 위해 모든 `WasmBehaviour`에 `partial` 선언을 하나 더 추가합니다. | `public partial class Hello : WasmBehaviour`로 작성합니다. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 이름에 오타가 있거나 CCK WASM 모듈에 없는 멤버를 사용했습니다. `CVR0013` 진단과 함께 대체할 멤버가 표시됩니다. | 제안된 멤버를 사용하거나 [바인딩 목록](api/bindings-surface.mdx)을 확인합니다. |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API 타입에 없는 정적 멤버를 사용했습니다. `CVR0012` 진단에 실제 메서드 목록이 표시됩니다. | 목록에 있는 메서드를 선택합니다. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using`이 누락되었거나 컴파일에 포함되지 않은 다른 스크립트에 선언된 타입입니다. | `using`을 추가합니다. 검증기에서는 모든 스크립트를 `files`에 담아 보냅니다. Unity에서는 다른 스크립트가 계층 구조의 `WasmBehaviour`에 연결되어 있거나 `CCKWasmProjectDescriptor`의 `includedScripts`에 등록되어 있는지 확인합니다. 비헤이비어가 아닌 헬퍼 클래스는 반드시 이 목록에 등록해야 합니다. |
| `CS0103` | The name 'Application' does not exist in the current context | 선언하지 않은 변수이거나 호환 코드에 없는 Unity 타입입니다. Unity 에디터 자체 컴파일에서는 통과하지만 WASM 컴파일에서는 실패합니다. 샌드박스에서 제공하지 않는 타입이면 `CVR0003`도 표시됩니다. | 변수를 선언하거나 타입을 바인딩된 타입으로 바꿉니다. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 일반적인 타입 오류입니다. CVR 메서드의 반환 타입을 추측해서 사용했을 때 흔히 발생합니다. | [CVR API](api/cvr-bindings.md)에서 시그니처를 확인하고 명시적으로 변환합니다. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour`는 Unity 이벤트를 오버라이드하는 방식이 아니라 이름으로 찾습니다. | `override`를 제거하고 `void Update()`로 작성합니다. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | 클래스가 `MonoBehaviour`를 상속하지만 호환 코드에 매개변수 없는 생성자가 없습니다. `CVR0006`도 표시됩니다. `[WasmSerialized]` 타입에 매개변수를 받는 생성자만 있을 때도 발생합니다. 자동 생성된 코드에서 `new T()`를 호출하기 때문입니다. | `WasmBehaviour`를 상속하거나 직렬화할 타입에 공개된 매개변수 없는 생성자를 추가합니다. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` 타입의 매개변수 없는 생성자가 비공개입니다. `WASM0001`도 함께 표시됩니다. | 생성자의 접근 수준을 공개로 변경합니다. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | 접근할 수 있는 매개변수 없는 생성자가 `WasmBehaviour` 또는 `[WasmSerialized]` 타입에 없으면 CCK 소스 생성기가 이 오류를 보고합니다. 게임은 `new T()`로 비헤이비어를 생성합니다. | 생성자를 제거하거나 공개로 변경합니다. 초기 설정 코드는 생성자 대신 `Awake` 또는 `Start`에 작성합니다. |

`CS0169`(사용되지 않는 필드) 같은 경고는 빌드를 중단시키지 않습니다. CCK WASM 모듈 0.0.86에서 정의하는 소스 생성기 진단 ID는 `WASM0001`뿐입니다.

## Unity 빌드 오류 [#build-errors-in-unity]

콘텐츠를 빌드하거나 업로드하면 CCK가 스크립트를 수집하고 필요한 경우 빌드 도구 모음을 설치한 뒤 `dotnet publish`를 실행합니다. 각 단계와 생성되는 프로젝트는 [빌드 파이프라인](build-pipeline.md)에서 설명하며, 여기서는 문제가 생겼을 때 화면에 나타나는 내용을 다룹니다.

진행률 표시줄에서 현재 단계를 확인할 수 있습니다. "Installing .NET SDK", "Installing WASI SDK", "Installing CCK Wasm Module"은 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 최초 한 번만 다운로드하는 단계입니다. "Compiling Wasm"과 함께 "Compiling Scripts"가 표시되면 컴파일 중이며, "Importing Compiled Wasm Module"이 나타나면 컴파일이 끝난 것입니다.

CCK는 컴파일러의 표준 출력과 표준 오류를 한 줄씩 읽습니다. `: warning `이 포함된 줄은 경고로 기록하고, `: error `가 포함된 줄은 ID에 관계없이 오류로 기록합니다. 따라서 `error CS`, `error NETSDK`, 소스 생성기의 `error WASM0001`이 모두 오류에 해당합니다. 오류가 한 줄이라도 나오거나 `dotnet publish`가 0 이외의 종료 코드를 반환하면 빌드에 실패합니다. 이때 종료 코드와 경고를 제외한 모든 출력 줄을 담은 `WasmCompilationException`이 발생한 뒤 "Script Compilation Failed"라는 제목의 대화 상자에 "Check logs for more info."가 표시됩니다. 구체적인 원인은 대화 상자에 나오지 않으므로 빨간색 오류 줄과 예외 메시지에서 확인합니다.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

위 표에서 ID를 찾거나 스크립트를 검증기에 붙여 넣습니다. 검증기는 같은 오류와 함께 발생한 줄과 열 번호를 표시합니다.

경고와 오류 이외의 출력은 CCK 제어판의 Settings 탭에서 "Verbose Wasm Build"를 켜야 Console에 표시되지만, 빌드가 실패하면 이 설정과 관계없이 예외 메시지에 포함됩니다. 컴파일에 성공했는데도 `Assets/WasmModule.wasm`이 없거나 임포트에 실패하면 해당 파일 이름을 포함한 `FileNotFoundException`이 발생하며 빌드가 중단됩니다.

CCK 4.0.3-Preview.2-WASM 이전 버전은 `error CS`와 `error NETSDK`가 들어 있는 줄만 오류로 처리하고 종료 코드는 무시했습니다. 따라서 `WASM0001` 오류가 발생해도 기존 `Assets/WasmModule.wasm`을 그대로 사용해 빌드를 계속했으므로, 이전 버전의 CCK로 빌드한 콘텐츠에는 오래된 모듈이 포함되거나 모듈이 아예 없을 수 있습니다. 스크립트 변경 사항이 게임에 반영되지 않거나 게임 로그에 `No WasmModuleAsset found`가 남으면 현재 버전의 CCK로 다시 빌드합니다.

다운로드에 문제가 생기면 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0`, `Failed to install latest CCK Wasm Module` 중 하나가 표시됩니다. 이어서 예외(대개 다운로드 중 발생한 네트워크 오류)가 기록되고 같은 대화 상자가 열립니다. 에디터에서 `dot.net`, `github.com`, `files.chilloutvr.net`에 접속할 수 있는지 확인하고 다시 빌드합니다. CCK는 .NET 설치 스크립트와 WASI SDK 압축을 해제하는 `tar` 명령의 종료 코드를 확인하며, 실패하면 명령과 종료 코드, 출력 내용을 포함한 예외를 발생시킵니다. 설치 후에도 손상된 폴더가 남아 있으면 `CVRBuildTools` 안의 `local-dotnet` 폴더를 삭제하고 다시 빌드합니다. `wasi-sdk`나 `CCKWasmModule`이 손상된 경우에도 해당 폴더를 같은 방식으로 처리합니다. CCK는 Windows용과 Linux용 에디터에서만 빌드 도구 모음을 설치합니다. 첫 빌드가 멈추거나 `NETSDK1005` 오류가 발생하면 [문제 해결의 빌드 단계](troubleshooting.md#build-time)를 참고합니다.

CCK는 빌드할 때 스크립트를 대상으로 하는 영구 UnityEvent 호출마다 `[RewireUnityEvents]` 로그를 한 줄씩 기록합니다. 예를 들면 `Door.Open() -> TriggerScriptEvent`와 같습니다. 버튼을 눌러도 동작하지 않으면 이 로그에서 버튼의 호출 대상을 찾습니다. `-> no-op (disabled)`로 끝나는 줄이나 `Unhandled argument mode` 경고를 통해 원인을 확인할 수 있습니다. 재연결 방식은 [Unity 이벤트 재연결](unity-events-rewiring.md)에서 설명합니다.

CCK 테스트 모드에서는 에디터 안에서 모듈이 실행되고 `Debug.Log` 출력이 Unity Console에 표시됩니다. 간단한 확인에는 편리하지만 게임에서도 동작을 확인해야 합니다. 게임에서는 소유권과 접근 검사 방식이 다르며 특히 아바타 스크립트에서 차이가 큽니다(이유는 [권한](permissions.md) 참고). 파일 저장소도 게임보다 최신 코드로 실행됩니다([파일 저장소](file-storage.md#differences-in-the-current-game-build) 참고).

## 게임 런타임 디버깅 [#runtime-debugging-in-the-game]

게임에서 콘텐츠를 불러온 뒤 게임과 스크립트가 출력하는 메시지는 모두 Unity의 플레이어 로그에 기록됩니다. 로그 전반은 [게임 로그](/logs/)에서 설명하며, 여기서는 WASM 스크립트가 남기는 기록을 다룹니다.

### 로그 저장 위치 [#where-the-log-is]

현재 게임 빌드는 Unity의 영구 데이터 경로에 `Player.log`를 기록합니다. ChilloutVR에서는 `AppData\LocalLow` 아래의 `ChilloutVR\ChilloutVR` 폴더입니다. 게임 오류 메시지에서는 로그 경로를 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`로 표기합니다.

| 시스템 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux(Proton) | 게임이 설치된 Steam 라이브러리의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Unity는 게임을 실행할 때마다 새로운 `Player.log`를 기록하고 이전 로그의 이름을 `Player-prev.log`로 바꾸므로 게임을 다시 시작하기 전에 로그를 확보합니다. 이미 한 번 재시작했다면 문제가 발생한 세션의 로그는 `Player-prev.log`에 남아 있습니다. 한 번 더 재시작하면 해당 로그가 사라집니다.

### 로그 폴더 열기 [#opening-the-logs-folder]

메인 메뉴에서 Settings를 열고 Support 항목의 "Open Logs Folder"를 누릅니다. Windows에서는 파일 탐색기가 열리며 `Player.log`가 선택됩니다. Proton에서는 이 버튼을 누르면 Wine 자체의 Explorer가 실행되어 데스크톱 파일 관리자가 열리지 않을 수 있으므로 위 경로로 직접 이동하는 편이 편리합니다.

### 로그 기록 형식 [#what-the-log-looks-like]

게임 자체 로거가 남기는 줄에는 기록 시각과 메시지를 출력한 메서드가 표시됩니다. 예를 들면 `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`와 같습니다. Unity의 `Debug` 클래스가 남기는 줄에는 시각이 표시되지 않으며, 뒤에 스택 트레이스가 몇 줄 이어지는 경우가 많습니다.

`Debug.Log`, `Debug.LogWarning`, `Debug.LogError`는 모든 콘텐츠 유형에서 사용할 수 있으며 전달받은 텍스트를 Unity의 `Debug.Log`, `LogWarning`, `LogError`에 각각 그대로 넘깁니다. 어느 스크립트가 기록한 메시지인지 줄에 표시되지 않으므로 모든 메시지 앞에 `[Door]`처럼 검색할 수 있는 태그를 붙입니다. 단순히 실행 지점만 기록하기보다 로직에 사용되는 값(소유자 컨텍스트, 플레이어 ID, `WorldPermissions.CurrentPermissions`의 결과)도 함께 기록하면 좋습니다.

게임에서 호출을 거부하거나 호출에 실패하면 `threw ... dispatching to the wasm module to handle.`이라는 로그를 남기고 예외를 스크립트에 전달합니다. 로그 예시와 예외를 처리하는 방법은 [스크립트에서의 예외 처리](#exceptions-in-your-script)에 나와 있습니다.

### 스크립트에서의 예외 처리 [#exceptions-in-your-script]

게임에서 Unity 또는 CVR API 호출을 거부하거나 호출에 실패하면 로그에 해당 호출과 예외 타입이 표시된 줄이 기록되고, 이어서 예외 자체가 기록됩니다. 여기에 표시되는 이름은 게임 내부에서 사용하는 호출 이름입니다. `FileStorage_fn_FileExists_1`은 `FileStorage.FileExists`, `Transform_set_position_1`은 `transform.position` 설정자입니다.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

이후 스크립트의 호출 지점에서 예외가 발생합니다. CCK의 모듈 빌드 방식에 따라 `catch`가 받는 내용이 달라집니다.

| 빌드 | `catch`가 받는 내용 |
| --- | --- |
| Release: Enable Debugging을 켜지 않은 상태의 Build & Test 및 업로드 | 게임에서 발생한 예외는 로그에 표시된 타입과 관계없이 게임의 메시지를 담은 `WasmScripting.WasmRemoteException`으로 전달됩니다. 스크립트 자체에서 발생시킨 예외는 원래 타입을 유지합니다. |
| Debug: Unity의 CCK 테스트 모드 또는 `CCKWasmProjectDescriptor`에서 Enable Debugging을 켠 상태 | 코드 안에서 발생한 모든 예외는 래퍼로 감싸지며 실제 예외는 `InnerException`에 들어 있습니다. 래퍼 자체의 `Message`에는 원인을 파악할 만한 정보가 없으며 특정 예외 타입에 대한 `catch`는 일치하지 않습니다. |

따라서 `Exception`을 잡고 `e.GetBaseException()`을 읽습니다. 두 빌드 방식 모두 실제 예외를 반환합니다.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

`catch`에 `WasmRemoteException`이나 `WasmAccessDeniedException`을 직접 지정하지 않습니다. Unity도 CCK에 포함된 API를 사용해 스크립트를 컴파일하는데, 여기에 `WasmRemoteException`이 없으므로 Unity의 컴파일이 실패합니다. WASM 빌드에서는 `WasmAccessDeniedException`이 `WasmScripting` 네임스페이스에 없으므로 CCK 빌드가 `CS0246` 오류로 실패합니다.

디버그 빌드는 처리되지 않은 예외의 원인을 찾을 때도 유용합니다. 오류 로그에 원래 예외와 예외가 전파된 코드의 각 구문이 파일 이름 및 줄 번호와 함께 표시됩니다. 버그를 조사하는 동안 Enable Debugging을 켜고 업로드하기 전에 다시 끕니다. 디버그 빌드는 최적화되지 않으며 모든 구문을 실행할 때마다 추가 작업을 하기 때문입니다.

코드에서 예외를 잡지 않으면 이벤트가 끝날 때 스크립트 런타임이 예외를 잡아 오류로 기록하고 콘텐츠는 계속 실행됩니다. 다만 매 프레임 실행되는 이벤트에서는 한 비헤이비어의 호출만 영향을 받는 것이 아닙니다. 활성화된 모든 비헤이비어에 한 번의 순회로 `Update`(그리고 `LateUpdate`, `FixedUpdate`, 단계 후속 이벤트도 마찬가지)를 전달하며, 이때 각 비헤이비어의 실행 순서를 제어할 수 없습니다([실행 순서](events.md#execution-order) 참고). 따라서 하나에서 예외가 발생하면 순회가 중단되고 아직 실행 차례가 오지 않은 비헤이비어는 해당 프레임의 이벤트를 받지 못합니다. 매 프레임 게임 API를 호출하는 코드에서는 예외를 처리합니다. 두 가지 경우에는 동작이 다릅니다. `OnWorldPermissionsChanged`에서 발생한 예외는 런타임이 잡아 주지 않으므로 예외를 발생시킨 스크립트에서 이벤트 전달이 중단되고 로그에는 원래 예외 대신 `TrapException`이 표시됩니다([월드 권한](world-permissions.md#when-your-script-learns-the-answer) 참고). `OnAfterDeserialize`, 생성자 또는 필드 초기화 코드에서 발생한 예외는 모듈 전체를 중단시킵니다([WASM 스크립트 실행 방식](architecture.md#when-your-script-throws) 참고).

### 로그 검색어와 해결 방법 [#log-lines-to-search-for]

| 검색어 | 의미 | 해결 방법 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 모든 월드에서 로드할 때 스크립트 실행을 시작하기 전에 기록됩니다. | 대신 `World processing was done late`가 표시되면 해당 행을 참고합니다. |
| `Registering wasm for` | 스크립트가 포함된 프롭이나 아바타를 설정하는 중입니다. | 이 로그가 없다면 프롭이나 아바타를 스크립트 없이 업로드한 것입니다. |
| `No WasmModuleAsset found on` | 콘텐츠는 스크립트를 포함해 빌드되었지만 컴파일된 모듈이 없으므로 스크립트가 하나도 실행되지 않습니다. | 현재 버전의 CCK로 다시 빌드하고 표시되는 오류를 모두 해결합니다(위 내용 참고). |
| `World processing was done late, WASM will not be available for this world.` | 게임이 해당 월드 전체의 스크립트 설정을 건너뛰었습니다. | 스크립트로 인한 문제가 아니므로 월드에 다시 입장합니다. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: 스크립트가 속한 월드, 프롭 또는 아바타 밖에 있는 오브젝트에 값을 쓰려고 했습니다. | 스크립트가 속한 콘텐츠 내부의 오브젝트만 변경합니다. [권한](permissions.md)을 참고합니다. |
| `requires Self owner context, this script runs as Other` | 해당 프롭을 소환한 플레이어처럼 콘텐츠 소유자의 클라이언트에서만 호출이 동작합니다. | 먼저 `WasmUtils.GetOwnerContext()`를 확인하거나 소유자에게 네트워크 메시지를 보냅니다. |
| `this script runs as None` | 아바타 스크립트가 접근 검사를 거쳤습니다. 현재 게임 빌드에서는 이러한 접근 검사가 모두 실패합니다. | 아바타의 로직에서는 접근 검사가 없는 호출만 사용하거나 로직을 프롭 또는 월드로 옮깁니다. |
| `File Storage API is currently not permitted.` | 월드에서 사용자 승인을 받기 전에 `FileStorage`를 호출했습니다. | `WorldPermissions.Request`로 권한을 요청한 뒤 `OnWorldPermissionsChanged`를 기다립니다. [월드 권한](world-permissions.md)을 참고합니다. |
| `only https protocol is allowed in http api` | 월드 권한을 요청할 때 HTTPS가 아닌 주소를 지정했습니다. | `https://`로 시작하는 주소만 사용합니다. |
| `WasmVM threw a trap exception:` | 콘텐츠의 비헤이비어를 생성하고 필드 값을 복원하는 도중 호출이 중단되었습니다. 콘텐츠의 스크립트는 비정상 종료 상태로 표시되며 이후 이벤트를 받지 못합니다. | 메시지를 확인합니다. 생성자와 필드 초기화 코드는 짧게 유지합니다. |
| `TrapException` | [연산 한도](limits.md#compute-budget) 초과, 스크립트의 치명적인 오류 또는 `OnWorldPermissionsChanged`에서 처리되지 않은 예외로 호출이 중단되었습니다. 코드 실행 중 연산 한도를 초과해 중단되면 복구되지 않습니다. 콘텐츠를 다시 로드할 때까지 해당 콘텐츠의 후속 호출마다 같은 로그가 남습니다. | 처리량이 많은 작업을 여러 프레임에 나누고 `OnWorldPermissionsChanged`에서 예외를 처리합니다. |
| `threw NullReferenceException` | 스크립트가 이미 파괴된 오브젝트의 멤버를 호출했습니다. | 저장해 둔 참조를 사용하기 전에 `obj == null`(또는 `obj.IsDestroyed()`)로 확인합니다. |
| `InvalidOperationException`과 함께 표시되는 `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` 또는 `Global shader properties must use an id` | 호출 인수가 가드의 조건을 충족하지 못했습니다. | [가드](limits.md#guards)에서 허용하는 범위를 지킵니다. |
| `NotImplementedException` | 예를 들어 `World.Name`이나 `Player.SetOriginPosition`처럼 호출할 수는 있지만 현재 빌드에 구현되어 있지 않습니다. | 다른 방식을 사용합니다. [CVR API](api/cvr-bindings.md)를 참고합니다. |
| `Purposely crashing the WasmVM.` | 스크립트가 `CVRUtils.CrashVM()`을 호출하여 해당 콘텐츠의 스크립트가 중단되었습니다. | 의도한 호출이라면 정상적인 동작입니다. |
| `No WasmBehaviour Exists With Id:` | 콘텐츠가 요청한 비헤이비어가 모듈에 없습니다. 대개 모듈이 씬보다 오래된 경우입니다. | 모듈과 콘텐츠가 일치하도록 다시 빌드합니다. |
| `Destroying the wrapper.` | 스크립트가 포함된 오브젝트의 인스턴스 생성에 실패해 게임이 해당 오브젝트를 제거했습니다. | 뒤이어 기록되는 예외를 확인합니다. |
| `Failed to stub unresolved import` | 모듈에서 사용하는 호출 중 하나를 게임에서 준비하지 못했습니다. | 현재 버전의 CCK로 다시 빌드합니다. |
| `Failed to load cached Wasm module` 또는 `Failed to cache Wasm module for asset` | 모듈 캐시에서만 오류가 발생했으며 모듈은 번들에서 직접 컴파일됩니다. | 이 메시지만 있다면 별도 조치가 필요하지 않습니다. |
| `[Outbound] Dropped` | 네트워크 메시지 묶음을 전송하는 도중 예외가 발생해 메시지가 유실되었습니다. | 전송량을 줄입니다. [네트워킹](networking.md)을 참고합니다. |

실패해도 로그에 기록되지 않는 경우가 있습니다. 프롭이나 아바타에서 월드 전용 API를 호출하면 아무 동작도 일어나지 않습니다. 8113바이트를 넘거나 256 KB 대기열 한도를 초과하는 네트워크 메시지는 로그 없이 폐기되며, `[ExternallyVisible]`이 없는 UnityEvent 대상은 호출되지 않습니다. 플레이어가 권한 요청을 무시한 경우에도 어디에도 기록이 남지 않습니다. 이런 문제를 확인할 수 있는 수단은 검증기와 스크립트에 직접 추가한 태그가 붙은 `Debug.Log` 메시지뿐입니다.

## AI 도구의 스크립트 작성 및 디버깅 절차 [#for-ai-assistants]

AI 도구가 사용자를 대신해 ChilloutVR 스크립트를 작성할 때는 항상 다음 절차를 따릅니다.

1. 스크립트가 월드, 프롭, 아바타 중 어디에 쓰이는지 사용자에게 묻거나 제공된 정보로 파악합니다. 콘텐츠 유형에 따라 동작하는 API가 다릅니다.
2. 문서에 명시된 API만 사용해 스크립트를 작성합니다. CVR과 Unity의 모든 멤버를 [바인딩 목록](api/bindings-surface.mdx) 탐색기, [CVR API](api/cvr-bindings.md) 또는 검증기에서 확인합니다. 확인되지 않은 API, 오버로드, 헬퍼를 지어내지 않습니다.
3. cvr.wiki에 접속할 수 있다면 스크립트를 검사합니다. MCP 서버 `https://cvr.wiki/api/mcp`의 `validate_script` 도구를 호출하거나 클라이언트 이름을 명시한 `User-Agent`를 포함해 `POST https://cvr.wiki/api/validate` 요청을 보냅니다. `target`에는 해당 콘텐츠 유형을 지정합니다. 서로 참조하는 스크립트는 `files`에 담아 함께 보냅니다. 심각도가 오류인 진단을 모두 해결하고 `success` 값이 true가 될 때까지 다시 검사합니다. `compiler` 값이 `unavailable`이면 C# 컴파일 여부를 확인할 수 없었다고 알립니다.
4. cvr.wiki에 접속할 수 없다면 계속 재시도하지 않습니다. 많은 AI 샌드박스에서는 정해진 사이트 목록에만 접속할 수 있어 요청이 실행 환경 밖으로 나가기 전에 실패합니다. 스크립트를 사용자에게 전달해 [스크립트 검증기](validator.mdx)에 붙여 넣고 진단된 오류가 있다면 보내 달라고 요청합니다. claude.ai 사용자는 설정의 허용 도메인에 `cvr.wiki`를 추가하거나 `https://cvr.wiki/api/mcp`를 커스텀 커넥터로 추가할 수도 있습니다.
5. 경고도 확인합니다. `CVR0101`, `CVR0102`, `CVR0103`은 컴파일은 되지만 특정 콘텐츠 유형에서는 동작하지 않거나 실행에 실패한다는 뜻입니다. `CVR0018`, `CVR0021`은 `[ExternallyVisible]`이 누락된 메서드를 알려 줍니다.
6. `summary`를 바탕으로 스크립트가 동작하는 콘텐츠 유형과 Inspector에서 필요한 설정(UnityEvent 연결, `includedScripts`, 월드 권한)을 사용자에게 안내합니다.

컴파일은 되지만 게임에서는 스크립트가 동작하지 않는다는 보고를 받으면 원인을 추측하지 말고 로그를 요청합니다.

1. 스크립트가 사용된 콘텐츠 유형(월드, 프롭, 아바타), 사용자가 해당 콘텐츠의 소유자인지(프롭을 직접 소환했는지, 월드를 직접 업로드했는지), 기대한 동작과 실제로 나타난 동작을 묻습니다.
2. 아래 메시지를 사용해 로그 확보 절차를 안내합니다.
3. [위 표](#log-lines-to-search-for)의 검색어, 스크립트에 추가한 `Debug.Log` 메시지의 태그, 클래스 및 메서드 이름을 로그에서 검색합니다.
4. 로그에서 아무 단서도 찾지 못하면 문제가 발생하는 부분의 앞뒤에 태그가 붙은 `Debug.Log` 호출을 추가하고 스크립트를 검증한 뒤 새 로그를 요청합니다.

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

검증기는 씬 구성, Inspector에서의 연결 상태, 다른 플레이어를 확인할 수 없으므로 컴파일에 성공했다는 이유만으로 스크립트가 동작한다고 단정하지 않습니다. 바인딩 목록 탐색기나 검증기에서 확인하지 못한 API는 추천하지 않으며 사용자에게 로그 전체를 돌려보내지 않고 관련된 줄만 인용합니다.

## 관련 문서 [#related]

[스크립트 검증기](validator.mdx)에는 편집기와 검증기 API 레퍼런스가 있으며, [문제 해결](troubleshooting.md)에서는 자주 발생하는 오류를 증상별로 찾아볼 수 있습니다. 빌드 과정은 [빌드 파이프라인](build-pipeline.md)에서 설명합니다. 로그와 관련된 런타임 규칙은 [제한](limits.md), [권한](permissions.md), [런타임 생명 주기](runtime-lifecycle.md), [네트워킹](networking.md)에 나와 있으며, AI 도구에 제공할 지침은 [AI를 활용한 WASM 스크립트 작성](ai-assisted-authoring.md)에 정리되어 있습니다.
