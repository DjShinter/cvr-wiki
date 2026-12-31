---
title: 빌드
description: "WASM Build & Test와 Build & Upload 과정, 첫 빌드 설치 항목, 빌드 오류 확인, Debug 및 Release 빌드."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

CCK 제어판에서 Build & Test 또는 Build & Upload로 월드, 프롭, 아바타를 빌드할 때마다 스크립트도 컴파일됩니다. 빌드 시 스크립트를 처리하는 과정, 첫 빌드에서 설치하는 도구, 빌드 실패 시 오류 확인 방법과 CCK Wasm Project Descriptor의 설정을 설명합니다.

## 빌드 과정 [#what-happens-when-you-build]

CCK는 콘텐츠의 복사본으로 작업하므로 씬의 스크립트와 설정은 그대로 유지됩니다.

1. 콘텐츠의 활성 및 비활성 오브젝트에 있는 모든 스크립트 컴포넌트와 프로젝트 디스크립터의 Included Scripts에 등록된 스크립트를 수집합니다.
2. 각 스크립트의 Inspector 값을 저장하고([직렬화](serialization.md) 참조), 스크립트를 대상으로 하는 UnityEvent 호출을 다시 연결합니다([Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md) 참조).
3. 빌드 도구가 없거나 버전이 오래된 경우 설치합니다.
4. 수집한 모든 스크립트 파일을 하나의 모듈로 컴파일합니다. 진행 표시줄에 "Compiling Wasm"과 "Compiling Scripts"가 표시됩니다.
5. 결과물을 `Assets/WasmModule.wasm`으로 임포트하고("Importing Compiled Wasm Module") 콘텐츠에 포함합니다.

스크립트가 없는 콘텐츠는 컴파일을 건너뜁니다. 빌드에 성공하면 Build & Test는 콘텐츠를 로컬에서 실행한 상태로 ChilloutVR을 시작하고, Build & Upload는 업로드를 진행합니다.

## 최초 빌드 [#the-first-build]

컴퓨터에서 처음 빌드할 때 CVRBuildTools 폴더에 다음 세 가지 도구를 다운로드합니다. 이후 빌드에서는 설치된 도구를 재사용합니다.

| 폴더 | 내용 | 다운로드 출처 |
| --- | --- | --- |
| `local-dotnet` | 컴파일러인 .NET SDK 10.0.100-preview.5.25277.114 | `dot.net` |
| `wasi-sdk` | WebAssembly 빌드 도구 모음인 WASI SDK 25.0 | `github.com` |
| `CCKWasmModule` | 스크립트를 컴파일할 때 참조하는 Unity 및 CVR API가 들어 있는 CCK WASM 모듈 0.0.86 | `files.chilloutvr.net` |

Windows에서는 폴더 경로가 `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools`이며 Linux에서는 `~/.local/share/ChilloutVR/CVRBuildTools`입니다. 다운로드 중에는 진행 표시줄에 "Installing .NET SDK", "Installing WASI SDK", "Installing CCK Wasm Module"이 표시됩니다. 첫 컴파일 시 컴파일러 패키지도 다운로드합니다. WebAssembly 컴파일러는 Microsoft의 `dotnet-experimental` 피드(`pkgs.dev.azure.com`)에서, 나머지는 `nuget.org`에서 받습니다. 따라서 첫 빌드는 몇 분 정도 걸리며 두 사이트에 모두 접속할 수 있어야 합니다. CCK 업데이트로 지정 버전이 바뀌면 다음 빌드에서 다시 다운로드합니다. CCK는 Windows 및 Linux 에디터에서만 도구를 설치합니다.

설치에 실패하면 Console에 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` 또는 `Failed to install latest CCK Wasm Module`과 실패 원인이 표시됩니다. 에디터에서 위 호스트에 접속할 수 있는지 확인하고 CVRBuildTools 내부의 설치에 실패한 폴더를 삭제한 뒤 다시 빌드합니다. 첫 컴파일에서 패키지를 복원하다 실패하면 에디터에서 `pkgs.dev.azure.com`과 `nuget.org`에도 접속할 수 있는지 확인합니다.

## 빌드 오류 표시 위치 [#where-build-errors-appear]

컴파일러 오류는 Unity Console에 문제마다 한 줄씩 다음과 같은 형식의 빨간색 로그로 표시됩니다.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

`: error` 앞에는 파일 경로와 줄 번호, 열 번호가 나오고 그 뒤에는 오류 ID와 메시지가 나옵니다. 빌드는 컴파일러 출력을 다시 담은 `WasmCompilationException`과 함께 중단되며, 제목이 "Script Compilation Failed"인 대화 상자에는 "Check logs for more info"라고만 표시됩니다. 따라서 위로 스크롤하여 빨간색 오류 줄을 확인합니다. 노란색 경고 줄은 빌드를 중단시키지 않습니다.

Unity도 스크립트를 컴파일하지만 전체 Unity API를 참조합니다. WASM 컴파일에서는 그보다 범위가 좁은 CCK WASM 모듈을 참조하므로 Unity에서 컴파일되는 코드도 여기서는 실패할 수 있습니다. 주로 샌드박스에 없는 타입이나 멤버에 대한 `CS0103` 또는 `CS0246` 오류가 발생합니다. `Door.WasmBehaviour.g.cs` 같은 자동 생성 파일에서 발생하는 오류도 있습니다. 이는 `public readonly` 필드(`CS0192`)나 기본 클래스의 `private` 이벤트 메서드(`CS0122`)처럼 직접 작성한 선언에서 비롯된 오류입니다. [컴파일러 오류와 디버깅](errors-and-debugging.md)에서 자주 발생하는 오류 ID를 설명하며, [스크립트 검증기](validator.mdx)에서도 Unity 빌드 없이 같은 오류를 확인할 수 있습니다.

컴파일에 성공해도 모듈을 임포트할 수 없으면 `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.` 오류와 함께 빌드가 중단됩니다.

## Debug 및 Release 빌드 [#debug-and-release-builds]

| 빌드 | 사용 조건 | 결과 |
| --- | --- | --- |
| Release | Enable Debugging을 켜지 않은 상태에서 Build & Test 또는 Build & Upload를 실행할 때 | 크기가 작고 실행 속도가 빠른 모듈을 생성합니다. 예외 메시지에 스택 트레이스가 포함되지 않습니다. |
| Debug | 프로젝트 디스크립터에서 Enable Debugging을 켰을 때, 또는 에디터 내 CCK 테스트 모드를 사용할 때 | 크기가 크고 실행 속도가 느린 모듈을 생성합니다. 스크립트에서 기록하는 예외에 거쳐 온 메서드마다 파일 이름과 줄 번호, 해당 위치에서 실행 중이던 구문이 표시됩니다. |

Debug 빌드에서는 한 가지 동작이 달라집니다. `try` 블록 내부에서 발생한 모든 예외는 다른 예외로 감싸져 `catch` 절에 전달되며, 원래 예외는 `InnerException`에 들어 있습니다. 따라서 Debug 빌드에서는 `catch (FormatException)`처럼 타입을 지정한 절이 예외와 일치하는 경우가 없고, 래퍼의 `Message`에는 원래 메시지가 담기지 않습니다. `Exception`을 처리하고 두 빌드에서 같은 예외를 반환하는 `e.GetBaseException()`을 읽습니다([WASM 스크립트 실행 방식](architecture.md#when-your-script-throws) 참조).

예외의 원인을 찾을 때는 Enable Debugging을 켜고 업로드하기 전에 다시 끕니다.

## 리플렉션 [#reflection]

모듈 크기를 줄이기 위해 빌드 시 리플렉션 메타데이터를 제거하므로 `Type.GetType`, `GetMethod`, `Activator.CreateInstance`와 같은 호출은 동작하지 않습니다. 프로젝트 디스크립터에서 Enable Reflection을 켜면 메타데이터가 유지되지만 모듈 크기가 훨씬 커집니다.

## 프로젝트 디스크립터 [#project-descriptor]

CCK Wasm Project Descriptor는 선택 사항입니다. 설정이 필요한 경우 CVR World, CVR Spawnable 또는 CVR Avatar가 있는 콘텐츠 루트에 Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor로 추가합니다. 이 컴포넌트는 에디터에만 남으며 업로드되지 않습니다.

| 필드 | 동작 |
| --- | --- |
| Enable Debugging | Debug 모듈을 빌드합니다(위 설명 참조). |
| Enable Reflection | 모듈에 리플렉션 메타데이터를 유지합니다. |
| Included Scripts | 콘텐츠의 어느 오브젝트에도 추가되지 않았더라도 모듈에 함께 컴파일할 스크립트 파일입니다. 항목마다 체크박스로 제외할 수 있습니다. |
| Project Defines | `#if`에 사용할 추가 전처리기 기호입니다. 항목마다 체크박스가 있습니다. |
| External Project Path | 자동으로 생성하는 프로젝트 대신 빌드할 C# 프로젝트가 들어 있는 폴더입니다(아래 설명 참조). |

컴포넌트가 아닌 보조 클래스는 Included Scripts에 등록합니다. 현재 게임 빌드에서는 직접 작성한 스크립트 클래스를 런타임에 `AddComponent<T>()`로 추가하면 예외가 발생하므로 이러한 스크립트는 미리 오브젝트에 추가합니다. 스크립트를 빠르게 등록하려면 Project 창에서 선택하고 Assets > ChilloutVR > Add To Wasm Project Descriptor를 실행한 뒤 콘텐츠를 지정합니다. 디스크립터가 없으면 CCK가 추가합니다.

Project Defines에 입력한 기호에서는 영문자, 숫자, 밑줄을 제외한 문자가 제거됩니다. 각 기호는 영문자나 밑줄로 시작하도록 지정합니다. 현재 CCK에서는 기호 앞부분의 문자를 제거할 때 끝부분에서도 같은 수의 문자를 잘라냅니다. 빌드 시 자동으로 추가되는 콘텐츠 유형 기호는 [전처리기 기호](authoring.md#compile-defines)에 정리되어 있습니다.

## 외부 프로젝트 경로 [#external-project-path]

NuGet 패키지를 사용하거나 프로젝트 구조를 직접 구성하려면 External Project Path를 설정합니다. CCK는 프로젝트를 생성하는 대신 해당 폴더에서 `dotnet publish`를 실행합니다. 씬의 스크립트를 해당 프로젝트에 자동으로 추가하지는 않습니다. 패키지를 복원할 때는 프로젝트의 NuGet 설정과 `WasmModule.props`에서 추가하는 두 피드인 `nuget.org` 및 `dotnet-experimental`(`pkgs.dev.azure.com`)을 사용합니다. 빌드할 때마다 해당 폴더에 `UnityEventRegister.cs`를 작성하며, 빌드된 모듈은 Unity 프로젝트의 `Assets/WasmModule.wasm`에 있어야 합니다.

따라서 프로젝트에서 CCK WASM 모듈의 `WasmModule.props`를 임포트하고, 어셈블리 이름을 `WasmModule`로 유지하고, `WasmOutputPath`를 Unity 프로젝트의 `Assets` 폴더로 지정해야 합니다. 또한 콘텐츠 유형에 해당하는 기호를 직접 정의하고 `UnityEventRegister.cs`를 해당 콘텐츠에서 사용하는 스크립트 클래스와 함께 컴파일해야 합니다. 빌드 시 스크립트 클래스 이름으로 번호를 매기므로 콘텐츠에서 사용하지 않는 `WasmBehaviour` 클래스가 프로젝트에 더 있으면 게임에서 잘못된 스크립트를 생성합니다.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Generate Project 버튼을 누르면 폴더를 선택할 수 있으며 해당 위치에 초기 `WasmModule.csproj`가 생성됩니다. 출력 경로와 임포트 항목은 미리 설정되고 리플렉션은 활성화되어 있으며, 콘텐츠 유형 기호와 스크립트 목록은 포함되지 않습니다. 스크립트 목록이 없는 프로젝트는 해당 폴더의 모든 `.cs` 파일을 컴파일하므로 `UnityEventRegister.cs`도 포함됩니다.

## Verbose Wasm Build [#verbose-wasm-build]

CCK 제어판의 Settings 탭에 Verbose Wasm Build 토글이 있습니다. 켜면 컴파일러 출력의 모든 줄이 Console에 표시되며, 컴파일러가 프로젝트 폴더에 바이너리 빌드 로그(`msbuild.binlog`)를 작성합니다. 자동 생성 프로젝트는 Unity 프로젝트 내부의 `Library/CCKWasmBuilds/`에 있으며, CCK가 콘텐츠마다 부여하는 ID가 폴더 이름으로 사용됩니다.

## 빌드 결과물 [#build-output]

| 결과물 | 설명 |
| --- | --- |
| `Assets/WasmModule.wasm` | 마지막으로 빌드한 콘텐츠의 모듈입니다. 빌드할 때마다 덮어쓰므로 직접 수정하거나 버전 관리에 포함하지 않습니다. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | 자동 생성 프로젝트입니다. 내용이 변경된 경우에만 다시 작성합니다. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | 스크립트의 UnityEvent 필드에서 생성합니다. 내용이 변경된 경우에만 다시 작성합니다. |

## 관련 문서 [#related]

[WASM 스크립트 작성](authoring.md)에서는 스크립트 작성법을, [컴파일러 오류와 디버깅](errors-and-debugging.md)에서는 각 오류 ID와 게임 로그를, [문제 해결](troubleshooting.md)에서는 첫 빌드에서 흔히 겪는 문제를 설명합니다.
