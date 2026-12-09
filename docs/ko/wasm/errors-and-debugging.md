---
title: 컴파일러 오류와 디버깅
description: 검증기 진단 ID, Unity 빌드 오류, 게임 로그를 바탕으로 ChilloutVR WASM 스크립트의 문제를 단계별로 찾아 해결하는 방법입니다.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

WASM 스크립트 문제를 확인하는 곳은 세 군데입니다. cvr.wiki 검증기에는 C# 컴파일러 진단 ID(`CS`, `WASM`)와 ChilloutVR 진단 ID(`CVR`)가 표시되고, CCK가 모듈을 빌드하다 실패하면 Unity Console에 원인이 나타나며, 게임 실행 중에 일어난 일은 `Player.log`에 기록됩니다. 먼저 검증기에서 보고한 오류를 모두 해결한 다음 빌드 실패 원인을 Unity Console에서 확인합니다. 컴파일에 성공했는데도 스크립트가 동작하지 않으면 게임을 다시 시작하기 전에 `Player.log`를 확보합니다.

## 단계별 오류 확인 위치 [#where-errors-come-from]

스크립트는 게임에서 동작하기까지 세 단계에 걸쳐 검사되며, 문제가 발견되면 단계에 따라 표시되는 곳이 다릅니다.

| 단계 | 확인 위치 | 진단 ID 또는 검색어 | 확인할 수 있는 문제 |
| --- | --- | --- | --- |
| 1. 검증기 | [스크립트 검증기](validator.mdx), `POST https://cvr.wiki/api/validate` 또는 MCP의 `validate_script` 도구 | `CS####`, `WASM####`(출처 `roslyn`), `CVR####`(출처 `cvr`) | CCK WASM 모듈 0.0.86과 해당 모듈의 소스 생성기로 실제 컴파일을 수행해 C# 오류를 찾아냅니다. ChilloutVR 규칙에 따라 바인딩되지 않은 API 사용, 프롭과 아바타의 월드 전용 API 호출, 제거 대상 컴포넌트 사용, `partial` 또는 `[ExternallyVisible]` 누락도 확인합니다. |
| 2. Unity의 CCK 빌드 | Unity Console과 그 뒤에 열리는 "Script Compilation Failed" 대화 상자 | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | 빌드에 포함되는 모든 스크립트에서 검증기와 같은 컴파일러 오류를 찾아내며, 빌드 도구 모음의 다운로드 및 설치 문제도 보고합니다. |
| 3. 게임 런타임 | 게임 데이터 폴더에 있는 `Player.log` | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` 등 | 접근 검사와 가드에서 걸린 문제, 연산 한도 초과, 모듈 누락, 월드 권한 문제, 네트워크 오류와 스크립트의 `Debug.Log` 출력을 확인할 수 있습니다. |

검증기를 통과하지 못한 스크립트는 CCK에서도 빌드에 실패하므로 표의 순서대로 확인합니다. 빌드를 마친 스크립트도 게임에서는 아무 동작을 하지 않을 수 있으며, 앞의 두 단계에서 문제가 없었다면 원인을 확인할 곳은 게임 로그뿐입니다.

## ChilloutVR 검사와 CVR 진단 ID [#chilloutvr-checks-cvr-ids]

검증기는 ChilloutVR 진단에 `source: "cvr"`를 표시하며, 각 ID는 언제나 같은 문제를 가리킵니다. 자동 모드에서는 표에 나온 첫 번째 심각도를 적용하고, 콘텐츠 유형(`world`, `prop`, `avatar` 중 하나)을 직접 지정하면 콘텐츠 유형 검사(`CVR0101`~`CVR0104`)에 두 번째 심각도를 적용합니다.

| ID | 심각도 | 의미 | 해결 방법 |
| --- | --- | --- | --- |
| `CVR0001` | 오류 | `{` `(` `[`의 짝이 맞지 않거나 문자열, 보간 문자열, 문자 리터럴, 블록 주석 중 하나가 닫히지 않았습니다. | 진단 메시지에 표시된 괄호나 리터럴을 닫으면 뒤따르는 오류도 함께 사라지는 경우가 많습니다. |
| `CVR0002` | 오류 | 샌드박스에서 제공하지 않는 네임스페이스를 `using`으로 가져왔습니다. `System.IO`, `System.Net`, `System.Runtime.InteropServices`가 여기에 해당합니다. | 해당 `using`과 이를 필요로 하는 코드를 제거합니다. 대체 API는 [노출되지 않은 API](api/not-exposed.md)에서 확인할 수 있습니다. |
| `CVR0003` | 오류 | `UnityEngine.Application`이나 `System.IO.File` 등 샌드박스에서 제공하지 않는 타입을 사용했습니다. | 바인딩된 대안을 사용합니다. 예를 들어 월드에서는 `FileStorage`로 `File`을 대신할 수 있습니다. |
| `CVR0004` | 오류 | `[DllImport]`가 지정되어 있지만 모듈은 네이티브 라이브러리를 로드할 수 없습니다. | 네이티브 코드와의 상호 운용을 지원하지 않으므로 이 특성을 제거합니다. |
| `CVR0005` | 경고 | `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit`, `dynamic` 등 리플렉션을 사용합니다. 기본 빌드에는 `IlcDisableReflection`이 설정됩니다. | `switch`나 델리게이트 테이블로 대체합니다. 모듈 크기가 늘어도 괜찮다면 `CCKWasmProjectDescriptor`의 `enableReflection`을 켭니다. |
| `CVR0006` | 오류 | `MonoBehaviour`를 상속하는 클래스가 있습니다. | `WasmScripting.WasmBehaviour`를 상속하도록 바꿉니다. |
| `CVR0007` | 경고 | 파일에 `WasmBehaviour`를 상속한 클래스가 하나도 없어 빌드 과정에서 실행할 스크립트를 찾을 수 없습니다. | 헬퍼 파일은 그대로 두어도 되지만, 실행할 스크립트의 클래스는 `WasmBehaviour`를 상속하도록 바꿉니다. |
| `CVR0008` | 경고 | `WasmBehaviour` 클래스나 `[WasmSerialized]` 타입을 선언할 때 `partial`을 빠뜨렸습니다. | `public partial class`로 선언합니다. 그대로 두면 `WasmBehaviour`의 경우 `CS0260`으로 컴파일도 실패합니다. |
| `CVR0009` | 경고 | `OnGUI`나 `OnApplicationQuit` 같은 Unity 이벤트는 WASM에서 전달되지 않으며, `WasmBehaviour`에는 빈 스텁만 있습니다. | 로직을 실제로 전달되는 이벤트로 옮깁니다. 사용할 수 있는 이벤트는 [이벤트](events.md)에서 확인합니다. |
| `CVR0010` | 정보 | 스크립트에서 구현한 Unity 이벤트의 목록입니다. | 수정할 필요는 없으나, 사용하려는 이벤트가 모두 목록에 있는지 확인합니다. 이름을 잘못 입력한 이벤트는 표시되지 않습니다. |
| `CVR0011` | 정보 | 스크립트에서 구현한 게임 이벤트의 목록입니다. | 확인 방법은 `CVR0010`과 같습니다. |
| `CVR0012` | 오류 | CVR API 타입의 멤버를 호출했지만 CCK 스텁에 정의되어 있지 않습니다. 실제로 제공되는 메서드 목록과 이름이 가장 비슷한 후보가 표시됩니다. | 헬퍼가 있을 것으로 가정해 호출하지 말고 목록에 있는 메서드를 사용합니다. |
| `CVR0013` | 경고 | Unity 타입은 바인딩되어 있지만 사용한 멤버를 게임의 바인더가 노출하지 않습니다. 이름이 가장 비슷한 후보가 표시됩니다. | 이름의 오타를 수정하거나 [바인딩 목록](api/bindings-surface.mdx)에서 사용할 수 있는 멤버를 선택합니다. |
| `CVR0014` | 경고 | 로컬 변수에 지정한 타입이 바인딩되어 있지 않고 CCK와 스크립트 어디에도 선언되어 있지 않습니다. | 누락된 `using`을 추가하거나 모든 스크립트를 한꺼번에 검사해 타입을 확인합니다. 아래의 `CS0246` 항목도 참고합니다. |
| `CVR0015` | 경고 | 필드의 타입이 바인딩되어 있지 않고 CCK와 스크립트 어디에도 정의되어 있지 않습니다. | 해결 방법은 `CVR0014`와 같습니다. |
| `CVR0016` | 정보 | `[WasmSerialized]`가 없는 비공개 필드의 값은 직렬화 과정에서 보존되지 않습니다. | 값을 보존할 필드에는 `[WasmSerialized]`를 추가합니다. 보존할 필요가 없다면 이 진단을 무시해도 됩니다. 자세한 내용은 [직렬화](serialization.md)에 나와 있습니다. |
| `CVR0017` | 경고 | `UnityEngine.UI.Button`이나 `TMP_InputField` 등 해당 UI 타입에 별도의 바인더가 없습니다. | Inspector에서 영구 UnityEvent 호출을 설정해 UI를 스크립트에 연결하고, 스크립트에서 UI 메서드를 직접 호출하지 않습니다. |
| `CVR0018` | 정보 | 이벤트가 아닌 공개 인스턴스 메서드 중 반환 타입이 `void`이고 매개변수가 하나 이하인 경우입니다. UnityEvent에서 호출하려면 `[ExternallyVisible]`이 필요합니다. | 버튼이나 토글, `CVRInteractable`에서 호출하는 메서드에 모두 `[ExternallyVisible]`을 추가합니다. |
| `CVR0019` | 경고 | 메서드의 접근 수준이 공개가 아닌데 `[ExternallyVisible]`이 지정되어 있습니다. | 메서드의 접근 수준을 `public`으로 바꿉니다. |
| `CVR0020` | 경고 | 매개변수가 두 개 이상인 메서드에 `[ExternallyVisible]`을 지정했습니다. 영구 호출에서 전달할 수 있는 인수는 최대 하나입니다. | 매개변수를 하나만 두고 타입은 `int`, `float`, `string`, `bool`, `Object` 중에서 선택합니다. |
| `CVR0021` | 경고 | `TriggerScriptEvent("Name")` 또는 `SendCustomEvent("Name")`에 지정한 메서드에 `[ExternallyVisible]`이 빠져 있어 이름으로 호출할 대상을 찾을 수 없습니다. | 호출할 메서드에 `[ExternallyVisible]`을 지정합니다. |
| `CVR0101` | 경고, 오류 | 프롭이나 아바타에서 월드 전용 API를 호출합니다. 스크립트는 로드되지만 호출은 아무 동작 없이 기본값만 반환합니다. | 호출을 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감싸거나 해당 로직을 월드로 옮깁니다. |
| `CVR0102` | 경고, 오류 | 이 콘텐츠 유형에서는 해당 컴포넌트가 제거되므로 `GetComponent`로 조회해도 찾을 수 없습니다. | 해당 콘텐츠 유형의 허용 목록에 있는 컴포넌트로 바꿉니다. |
| `CVR0103` | 정보, 오류 | 이 콘텐츠 유형에서 호출하면 예외가 발생합니다. 현재 게임 빌드에서는 아바타 스크립트가 접근 검사를 거치는 멤버를 호출할 때마다 예외가 발생합니다. | 해당 콘텐츠 유형에서는 이 API를 호출하지 않습니다. 적용되는 접근 검사는 [권한](permissions.md)을 참고합니다. |
| `CVR0104` | 정보, 경고 | 로컬 아바타에서만 유지되는 컴포넌트입니다. | 다른 플레이어에게 보이는 아바타 복사본에는 이 컴포넌트가 없다는 점을 고려합니다. |
| `CVR0105` | 정보, 경고 | 프롭과 아바타에서 일부 오버로드만 바인딩된 멤버에 해당합니다. 현재 게임 빌드에는 그런 멤버가 없으므로 이 진단은 표시되지 않습니다. | 타입 레퍼런스에 명시된 오버로드를 사용하거나 해당 호출을 월드 스크립트로 옮깁니다. |

두 진단 출처 중 어느 쪽에서든 심각도가 오류인 진단이 하나라도 나오면 응답의 `success` 값은 false입니다. CVR 검사는 파일을 하나씩 읽으므로 스크립트가 다른 파일에 선언된 타입을 참조할 때는 모든 파일을 `files`에 담아 한꺼번에 보내야 `CVR0014`나 `CVR0015`가 표시되는 것을 피할 수 있습니다.

## C# 컴파일러 오류 [#c-compiler-errors]

검증기는 CCK WASM 모듈을 사용해 스크립트를 컴파일하므로 `roslyn` 진단에 Unity의 CCK 빌드와 같은 오류가 표시됩니다. 다음 표에는 제작자가 자주 겪는 오류의 검증기 메시지와 ChilloutVR에서 해당 오류가 발생하는 원인을 정리했습니다.

| ID | 메시지 발췌 | 발생 원인 | 해결 방법 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK 소스 생성기가 직렬화와 이벤트 전달에 필요한 코드를 만들면서 각 `WasmBehaviour`에 `partial` 선언을 하나 더 추가합니다. | 클래스 선언을 `public partial class Hello : WasmBehaviour`로 바꿉니다. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 멤버 이름에 오타가 있거나 호환 어셈블리에서 해당 멤버를 제공하지 않습니다. `CVR0013` 진단에는 대신 쓸 만한 멤버가 표시됩니다. | 제안된 멤버를 사용하거나 [바인딩 목록](api/bindings-surface.mdx)에서 사용할 수 있는 멤버를 확인합니다. |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API 타입에 정의되지 않은 정적 멤버를 사용했습니다. `CVR0012` 진단에서 실제로 제공되는 메서드를 확인할 수 있습니다. | 진단에 나온 목록에서 메서드를 선택합니다. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using`을 빠뜨렸거나 해당 타입을 선언한 다른 스크립트가 컴파일 대상에서 빠졌습니다. | 누락된 `using`을 추가합니다. 검증기에는 스크립트를 모두 `files`에 담아 보내고, Unity에서는 다른 스크립트가 Hierarchy의 `WasmBehaviour`에 연결되어 있거나 `CCKWasmProjectDescriptor`의 `includedScripts`에 등록되어 있는지 확인합니다. 비헤이비어로 실행되지 않는 헬퍼 클래스는 반드시 이 목록에 등록합니다. |
| `CS0103` | The name 'Application' does not exist in the current context | 선언하지 않은 변수를 참조했거나 호환 코드에서 제공하지 않는 Unity 타입을 사용했습니다. 호환 코드에 없는 타입은 Unity 에디터에서 컴파일되더라도 WASM 컴파일에서 실패하며, 샌드박스에서 제공하지 않는 타입이면 `CVR0003`도 표시됩니다. | 누락된 변수를 선언하거나 해당 타입을 바인딩된 타입으로 대체합니다. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 필요한 타입과 실제 값의 타입이 다릅니다. CVR 메서드의 반환 타입을 확인하지 않고 값을 사용할 때 흔히 발생합니다. | [CVR 호스트 함수](api/cvr-bindings.md)에서 메서드 시그니처를 확인한 뒤 타입을 명시적으로 변환합니다. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour`에서는 오버라이드 없이 메서드 이름으로 Unity 이벤트 핸들러를 찾습니다. | `override`를 제거해 `void Update()`로 선언합니다. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | 클래스가 `MonoBehaviour`를 상속하지만 해당 타입의 호환 코드에는 매개변수가 없는 생성자가 없어 `CVR0006`도 표시됩니다. 자동 생성 코드에서 `new T()`를 호출하므로 `[WasmSerialized]` 타입에 매개변수가 있는 생성자만 정의했을 때도 이 오류가 발생합니다. | `WasmBehaviour`를 상속하도록 바꾸거나 직렬화할 타입에 매개변수가 없는 공개 생성자를 추가합니다. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` 타입에 매개변수 없는 생성자를 비공개로 선언해 `WASM0001`도 함께 표시됩니다. | 생성자의 접근 수준을 공개로 바꿉니다. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` 또는 `[WasmSerialized]` 타입에 접근 가능한 매개변수 없는 생성자가 없으면 CCK 소스 생성기가 이 진단을 보고합니다. 게임은 비헤이비어를 생성할 때 `new T()`를 호출합니다. | 생성자를 없애거나 공개로 바꾸고, 생성자에서 하던 초기화는 `Awake` 또는 `Start`로 옮깁니다. |

사용하지 않는 필드를 알리는 `CS0169` 같은 경고가 있어도 빌드는 계속됩니다. CCK WASM 모듈 0.0.86의 소스 생성기가 정의하는 진단 ID는 `WASM0001`뿐입니다.

## Unity의 CCK 빌드 오류 [#build-errors-in-unity]

콘텐츠를 빌드하거나 업로드하면 CCK가 스크립트를 수집하고 필요에 따라 빌드 도구 모음을 설치한 다음 `dotnet publish`를 실행합니다. 빌드가 실패하면 아래와 같이 Unity에 오류가 표시되며, 각 빌드 단계와 CCK가 생성하는 프로젝트에 대한 설명은 [빌드 파이프라인](build-pipeline.md)에서 확인할 수 있습니다.

현재 빌드 단계는 진행률 표시줄에서 확인할 수 있습니다. "Installing .NET SDK", "Installing WASI SDK", "Installing CCK Wasm Module"은 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 각 도구를 처음 한 번 다운로드할 때 표시됩니다. "Compiling Wasm"과 "Compiling Scripts"가 함께 표시되는 동안에는 컴파일이 진행 중이며, "Importing Compiled Wasm Module"이 나타나면 컴파일을 마친 상태입니다.

`Assembly-CSharp-Editor.dll`의 `WasmBuildUtility`는 컴파일러의 표준 출력과 표준 오류를 한 줄씩 읽어 `: warning `이 포함된 줄은 경고로, `: error `가 포함된 줄은 진단 ID에 관계없이 오류로 기록합니다. 따라서 `error CS`, `error NETSDK`, 소스 생성기의 `error WASM0001`이 모두 오류로 처리됩니다. 오류가 한 줄이라도 있거나 `dotnet publish`가 0 이외의 종료 코드를 반환하면, CCK는 종료 코드와 함께 경고를 제외한 모든 출력 줄을 `WasmCompilationException`에 담아 예외를 발생시킨 뒤 "Script Compilation Failed" 대화 상자를 표시합니다. 대화 상자에는 "Check logs for more info."라는 안내만 나오므로 구체적인 원인은 Console에서 빨간색으로 표시된 오류 줄과 예외 메시지에서 확인합니다.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

오류 ID는 위 표에서 찾아볼 수 있으며, 스크립트를 검증기에 붙여 넣으면 같은 오류가 발생한 줄과 열 번호까지 확인할 수 있습니다.

경고와 오류를 제외한 출력은 CCK 제어판의 Settings 탭에서 "Verbose Wasm Build"를 켰을 때만 Console에 표시되지만, 빌드 실패 시에는 설정과 관계없이 예외 메시지에 포함됩니다. 컴파일에 성공했더라도 `Assets/WasmModule.wasm` 파일이 없거나 해당 파일을 임포트할 수 없으면 파일 이름이 포함된 `FileNotFoundException`과 함께 빌드가 중단됩니다.

CCK 4.0.3-Preview.2-WASM 이전 버전은 `error CS`와 `error NETSDK`가 있는 줄만 오류로 처리하고 종료 코드는 무시했습니다. `WASM0001` 오류가 나도 기존 `Assets/WasmModule.wasm`을 그대로 둔 채 빌드를 계속했으므로, 구버전 CCK로 빌드한 콘텐츠에는 오래된 모듈이 들어 있거나 모듈이 아예 빠져 있을 수 있습니다. 스크립트를 수정해도 게임에 반영되지 않거나 게임 로그에 `No WasmModuleAsset found`가 표시되면 현재 버전의 CCK로 다시 빌드합니다.

다운로드가 실패하면 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0`, `Failed to install latest CCK Wasm Module` 중 하나가 표시되고, 예외가 기록된 뒤 같은 대화 상자가 열립니다. 이때 기록되는 예외는 대개 다운로드 중에 발생한 네트워크 오류이므로 에디터에서 `dot.net`, `github.com`, `files.chilloutvr.net`에 연결할 수 있는지 확인한 뒤 다시 빌드합니다. CCK는 .NET 설치 스크립트와 WASI SDK의 압축을 푸는 `tar` 명령의 종료 코드를 각각 확인하며, 어느 쪽이든 실패하면 실행한 명령과 종료 코드, 출력 내용을 예외에 담습니다. 설치에 실패하고 손상된 폴더가 남았다면 `CVRBuildTools`의 `local-dotnet` 폴더를 삭제한 뒤 다시 빌드합니다. `wasi-sdk`나 `CCKWasmModule`이 손상된 경우에도 같은 방법으로 해당 폴더를 삭제한 뒤 다시 빌드합니다. CCK는 Windows 및 Linux용 Unity 에디터에서만 빌드 도구 모음을 설치합니다. 첫 빌드가 멈추거나 `NETSDK1005` 오류가 발생하는 경우는 [문제 해결의 빌드 단계](troubleshooting.md#build-time)에 설명되어 있습니다.

빌드할 때 CCK는 스크립트로 연결된 UnityEvent의 영구 호출마다 `[RewireUnityEvents]` 로그를 한 줄씩 남깁니다. `Door.Open() -> TriggerScriptEvent`가 그 예입니다. 버튼을 눌러도 동작하지 않으면 로그에서 해당 버튼이 호출하는 메서드를 찾습니다. 그 줄이 `-> no-op (disabled)`로 끝나거나 `Unhandled argument mode` 경고가 표시되면 호출이 실행되지 않은 이유를 알 수 있습니다. CCK가 호출을 바꾸는 방식은 [Unity 이벤트 재연결](unity-events-rewiring.md)에서 설명합니다.

CCK 테스트 모드에서는 모듈이 에디터에서 실행되고 `Debug.Log` 출력이 Unity Console에 표시되므로 동작을 빠르게 확인할 수 있습니다. 게임에서는 소유권과 접근 검사를 다르게 적용하며 특히 아바타 스크립트에서 차이가 크므로, 실제 동작은 게임에서도 확인합니다. 두 환경의 검사 방식이 다른 이유는 [권한](permissions.md)에 나와 있습니다.

## 게임 런타임 디버깅 [#runtime-debugging-in-the-game]

게임에서 콘텐츠를 불러오면 호스트와 스크립트가 출력하는 모든 메시지가 Unity의 플레이어 로그에 기록됩니다. 로그 전반은 [게임 로그](/logs/)에서 설명하며, 여기서는 WASM 스크립트와 관련된 기록을 다룹니다.

### 로그 저장 위치 [#where-the-log-is]

현재 게임 빌드에서 `Player.log`는 Unity의 영구 데이터 폴더에 저장됩니다. ChilloutVR의 경우 `ChilloutVR\ChilloutVR` 폴더가 `AppData\LocalLow` 아래에 있으며, 게임의 오류 메시지에는 로그 경로가 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`로 표시됩니다.

| 시스템 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux(Proton) | 게임을 설치한 Steam 라이브러리의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Unity는 게임을 시작할 때마다 새 `Player.log`를 만들고 직전 로그의 이름을 `Player-prev.log`로 바꾸므로, 게임을 다시 시작하기 전에 로그를 확보합니다. 문제 발생 후 이미 한 번 다시 시작했다면 해당 세션의 로그는 `Player-prev.log`에 있으며, 한 번 더 다시 시작하면 사라집니다.

### 로그 폴더 접근 방법 [#opening-the-logs-folder]

메인 메뉴에서 Settings를 열고 Support를 선택한 뒤 "Open Logs Folder"를 누르면, Windows에서는 파일 탐색기가 열리면서 `Player.log`가 선택됩니다. Proton에서는 이 버튼을 누를 때 Wine의 Explorer가 실행되며 데스크톱의 파일 관리자가 열리지 않을 수 있으므로, 위 표의 경로로 직접 이동하는 편이 편리합니다.

### 로그 기록 형식 [#what-the-log-looks-like]

게임 자체 로거의 메시지에는 `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`처럼 기록 시각과 메시지를 출력한 메서드가 표시됩니다. Unity의 `Debug` 클래스에서 출력한 메시지에는 시각이 표시되지 않으며, 메시지 뒤에 스택 트레이스가 몇 줄 이어지는 경우가 많습니다.

`Debug.Log`, `Debug.LogWarning`, `Debug.LogError`는 모든 콘텐츠 유형에 바인딩되어 있으며, 스크립트가 넘긴 문자열을 Unity의 `Debug.Log`, `LogWarning`, `LogError`에 각각 그대로 전달합니다. 로그 줄에는 어떤 스크립트가 메시지를 남겼는지 표시되지 않으므로, 모든 메시지 앞에 `[Door]`처럼 검색할 수 있는 태그를 붙입니다. 실행 지점과 함께 로직에서 사용하는 값도 기록하면 원인을 찾기 쉽습니다. 예를 들어 소유자 컨텍스트나 플레이어 ID, `WorldPermissions.CurrentPermissions`의 결과를 기록합니다.

바인딩에서 예외가 발생하면 호스트는 `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` 메시지와 함께 예외 전체를 기록한 뒤, 스크립트에서 처리할 수 있도록 예외를 전달합니다. `FileStorage_fn_FileExists_1` 같은 임포트 이름을 보면 어느 API 호출에서 문제가 났는지 알 수 있습니다. 스크립트에서 예외를 잡지 않으면 대개 바로 뒤에 같은 메시지가 한 번 더 출력되며, 메시지 앞에 16진수 주소가 붙습니다.

### 로그 검색어와 해결 방법 [#log-lines-to-search-for]

| 검색어 | 의미 | 해결 방법 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 호스트가 월드의 모듈을 설정하고 있습니다. | 스크립트가 있는 월드에서 이 로그가 보이지 않으면 월드에 `WasmVMAnchor`가 빠진 것이므로 다시 빌드합니다. |
| `Registering wasm for` | 호스트가 모듈이 포함된 프롭 또는 아바타를 설정하고 있습니다. | 이 로그가 없다면 프롭이나 아바타를 업로드할 때 모듈이 빠진 것입니다. |
| `No WasmModuleAsset found on` | 콘텐츠에 `WasmVMAnchor`만 있고 모듈이 빠져 있어 해당 콘텐츠의 스크립트가 하나도 실행되지 않습니다. | 현재 버전의 CCK로 다시 빌드하면서 CCK가 보고하는 오류를 모두 해결합니다. 위의 Unity 빌드 오류 항목에서 오류를 확인하는 방법을 참고합니다. |
| `World processing was done late, WASM will not be available for this world.` | 호스트가 해당 월드의 WASM 설정을 통째로 건너뛰었습니다. | 스크립트와 무관하게 발생하는 문제이므로 월드에 다시 입장합니다. |
| `requires Self scope, the target object is ExternalContent` | 스크립트가 해당 콘텐츠 루트 밖의 오브젝트에 값을 쓰려고 해 `WasmAccessDeniedException`이 발생했습니다. | 스크립트가 속한 콘텐츠 루트 아래의 오브젝트만 수정합니다. 적용되는 범위는 [권한](permissions.md)에 나와 있습니다. |
| `requires Self owner context, this script runs as Other` | 콘텐츠 소유자의 클라이언트에서만 이 호출이 동작합니다. 프롭의 경우 해당 프롭을 소환한 플레이어의 클라이언트가 이에 해당합니다. | 먼저 `WasmUtils.GetOwnerContext()`의 반환값을 확인하거나 소유자에게 네트워크 메시지를 보냅니다. |
| `this script runs as None` | 아바타 스크립트의 호출에 접근 검사가 적용됐습니다. 현재 게임 빌드에서는 아바타 스크립트가 접근 검사를 통과할 수 없습니다. | 아바타에서는 접근 검사가 없는 API만 호출하거나 해당 로직을 프롭이나 월드로 옮깁니다. |
| `File Storage API is currently not permitted.` | 월드가 사용자에게 권한을 승인받기 전에 `FileStorage`를 호출했습니다. | `WorldPermissions.Request`로 권한을 요청하고 `OnWorldPermissionsChanged` 이벤트가 올 때까지 기다립니다. 요청 절차는 [월드 권한](world-permissions.md)에 나와 있습니다. |
| `only https protocol is allowed in http api` | 월드가 권한을 요청하면서 HTTPS 이외의 주소를 지정했습니다. | 주소는 `https://`로 시작하는 것만 사용합니다. |
| `WasmVM threw a trap exception:` | 비헤이비어를 생성하거나 로드하는 중에 트랩이 발생해 VM이 비정상 종료 상태로 표시되며, 그 이후에는 이벤트를 받지 않습니다. | 로그 메시지에서 원인을 확인합니다. `Awake`, `Start`, 필드 초기화 코드는 짧게 유지하고, 그 안에서 발생하는 예외는 해당 코드에서 처리합니다. |
| `TrapException` | 이벤트를 처리하던 중 호출이 [연산 한도](limits.md#compute-budget)를 넘었거나 게스트에서 처리되지 않은 예외 또는 잘못된 메모리 접근이 발생해 트랩이 일어났습니다. VM은 계속 실행되므로 같은 문제가 반복됩니다. | 처리량이 많은 작업은 여러 프레임에 걸쳐 나누어 실행하고 예상할 수 있는 예외는 처리합니다. |
| `WasmInvalidHandleException`과 함께 표시되는 `is stale` | 스크립트가 이미 파괴된 오브젝트의 참조를 사용했습니다. | 저장해 둔 참조를 쓰기 전에 `obj.IsDestroyed()`를 호출해 오브젝트가 파괴됐는지 확인합니다. |
| `InvalidOperationException`과 함께 표시되는 `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` 또는 `Global shader properties must use an id` | 호출에 전달한 인수가 가드의 조건을 충족하지 못했습니다. | [가드](limits.md#guards)에서 허용하는 범위에 맞춰 인수를 전달합니다. |
| `NotImplementedException` | 바인딩에 선언되어 있지만 현재 게임 빌드에는 구현이 없습니다. | 다른 방법을 사용합니다. 호출할 수 있는 함수는 [CVR 호스트 함수](api/cvr-bindings.md)를 참고합니다. |
| `Purposely crashing the WasmVM.` | 스크립트에서 `WasmUtils.CrashVM()`을 호출한 결과입니다. | 의도적으로 호출했다면 예상된 동작입니다. |
| `No WasmBehaviour Exists With Id:` | 콘텐츠가 요청한 비헤이비어가 모듈에 없습니다. 대개 모듈이 씬보다 오래된 경우에 발생합니다. | 모듈이 현재 콘텐츠와 일치하도록 다시 빌드합니다. |
| `Destroying the wrapper.` | 스크립트가 연결된 오브젝트의 인스턴스를 생성하지 못해 호스트가 오브젝트를 제거했습니다. | 이 메시지에 이어 기록된 예외를 확인합니다. |
| `Failed to stub unresolved import` | 모듈이 임포트한 함수의 구현을 호스트가 제공하지 못했습니다. | 현재 버전의 CCK를 사용해 다시 빌드합니다. |
| `Failed to load cached Wasm module` 또는 `Failed to cache Wasm module for asset` | 모듈 캐시에서만 문제가 발생했으므로 모듈을 번들에서 직접 컴파일합니다. | 이 메시지만 표시됐다면 별도로 조치할 필요가 없습니다. |
| `[Outbound] Dropped` | 네트워크 메시지를 한꺼번에 전송하는 중 예외가 발생해 해당 메시지가 유실됐습니다. | 메시지 전송량을 줄입니다. 자세한 내용은 [네트워킹](networking.md)에 나와 있습니다. |

로그에 아무 기록도 남지 않는 경우도 있습니다. 프롭이나 아바타에서 월드 전용 API를 호출하면 아무 동작도 일어나지 않고, 8113바이트를 넘거나 256 KB 큐 한도를 초과하는 네트워크 메시지는 기록 없이 폐기되며, `[ExternallyVisible]`이 빠진 메서드는 UnityEvent에서 호출되지 않습니다. 이런 문제를 확인할 수 있는 수단은 검증기와 스크립트에 직접 추가한 태그가 붙은 `Debug.Log` 메시지뿐입니다.

## AI 도구의 스크립트 작성 및 디버깅 절차 [#for-ai-assistants]

AI 도구가 사용자를 대신해 ChilloutVR 스크립트를 작성할 때는 항상 다음 절차를 따릅니다.

1. 콘텐츠 유형에 따라 사용할 수 있는 API가 달라지므로, 스크립트를 실행할 콘텐츠가 월드, 프롭, 아바타 중 무엇인지 사용자에게 묻거나 제공된 정보에서 확인합니다.
2. 스크립트에는 문서에 명시된 API만 사용하며, CVR과 Unity의 멤버는 하나씩 [바인딩 목록](api/bindings-surface.mdx) 탐색기, [CVR 호스트 함수](api/cvr-bindings.md) 또는 검증기에서 확인합니다. 존재가 확인되지 않은 API, 오버로드, 헬퍼를 지어내지 않습니다.
3. cvr.wiki에 접속할 수 있다면 MCP 서버 `https://cvr.wiki/api/mcp`의 `validate_script` 도구를 호출하거나 `POST https://cvr.wiki/api/validate` 요청을 보내 스크립트를 검사합니다. POST 요청의 `User-Agent`에는 클라이언트 이름을 넣습니다. `target`에는 해당 콘텐츠 유형을 지정하고, 서로 참조하는 스크립트는 `files`에 담아 함께 보냅니다. 심각도가 오류인 진단을 모두 해결한 뒤 `success` 값이 true가 될 때까지 다시 검사합니다. `compiler` 값이 `unavailable`이면 C# 컴파일 성공 여부를 확인할 수 없었다고 알립니다.
4. cvr.wiki에 접속할 수 없다면 같은 요청을 반복하지 않습니다. 많은 AI 샌드박스는 미리 정해진 사이트에만 접속을 허용하므로, 요청이 실행 환경 밖으로 나가기 전에 실패합니다. 스크립트를 사용자에게 전달한 뒤 [스크립트 검증기](validator.mdx)에 붙여 넣고, 오류가 표시되면 그 내용을 보내 달라고 요청합니다. claude.ai 사용자는 설정의 허용 도메인에 `cvr.wiki`를 추가하거나 `https://cvr.wiki/api/mcp`를 커스텀 커넥터로 등록할 수도 있습니다.
5. 오류뿐 아니라 경고도 확인합니다. `CVR0101`, `CVR0102`, `CVR0103`은 컴파일에 성공해도 특정 콘텐츠 유형에서 스크립트가 동작하지 않거나 실행 중 실패한다는 뜻이며, `CVR0018`과 `CVR0021`은 `[ExternallyVisible]`이 누락된 메서드를 알려 줍니다.
6. `summary`의 내용을 바탕으로 스크립트가 동작하는 콘텐츠 유형과 Inspector에서 필요한 설정(UnityEvent 연결, `includedScripts`, 월드 권한)을 사용자에게 안내합니다.

컴파일은 되지만 게임에서 동작하지 않는다는 보고가 들어오면, 원인을 추측하지 않고 로그를 요청합니다.

1. 스크립트를 어느 콘텐츠 유형(월드, 프롭, 아바타)에서 실행했는지, 사용자가 해당 콘텐츠를 소유하는지(프롭을 직접 소환했는지, 월드를 직접 업로드했는지) 확인하고, 예상한 동작과 실제로 일어난 일을 묻습니다.
2. 아래 메시지로 로그를 확보하는 방법을 안내합니다.
3. [위 표](#log-lines-to-search-for)의 검색어와 스크립트에 추가한 `Debug.Log` 메시지의 태그, 클래스 및 메서드 이름을 로그에서 검색합니다.
4. 로그에서 단서를 찾지 못했다면 문제가 생긴 코드 앞뒤에 태그가 붙은 `Debug.Log` 호출을 추가하고, 스크립트를 다시 검증한 다음 새 로그를 요청합니다.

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

검증기는 씬 구성, Inspector에서 설정한 연결, 다른 플레이어의 상태를 확인할 수 없으므로 컴파일에 성공했다는 사실만으로 스크립트가 동작한다고 단정하지 않습니다. API는 바인딩 목록 탐색기나 검증기에서 확인한 것만 추천하고, 사용자에게는 로그에서 문제와 관련된 줄만 인용합니다.

## 관련 문서 [#related]

[스크립트 검증기](validator.mdx)에는 스크립트 편집기와 검증기 API 레퍼런스가 있으며, [문제 해결](troubleshooting.md)에서 자주 발생하는 문제를 증상별로 찾아볼 수 있습니다. CCK 빌드 과정은 [빌드 파이프라인](build-pipeline.md)에서 설명합니다. 로그 메시지와 관련된 런타임 규칙은 [제한](limits.md), [권한](permissions.md), [런타임 생명 주기](runtime-lifecycle.md), [네트워킹](networking.md)에서 확인할 수 있으며, AI 도구에 제공할 지침은 [AI를 활용한 WASM 스크립트 작성](ai-assisted-authoring.md)에 정리되어 있습니다.
