---
title: 빌드 파이프라인
description: CCK가 .NET 10 프리뷰의 NativeAOT, WASI SDK 25, CCK WASM 모듈 0.0.86으로 C# 스크립트를 .wasm 모듈로 빌드하는 과정입니다.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

CCK로 아바타, 프롭 또는 월드를 빌드할 때마다 `WasmBuildProcessor`는 각 `WasmBehaviour`와 `CCKWasmProjectDescriptor.includedScripts`에 등록된 스크립트를 모두 모아 `WasmModule.csproj`를 만든 뒤 `dotnet publish`로 빌드합니다. 이렇게 생성한 `Assets/WasmModule.wasm`은 콘텐츠 루트의 `WasmVMAnchor`에 저장합니다. 빌드에 필요한 .NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86은 처음 사용할 때 로컬 애플리케이션 데이터 폴더의 `ChilloutVR/CVRBuildTools/`에 내려받습니다.

## 도구별 지정 버전 [#pinned-tool-versions]

빌드에 사용할 도구의 버전은 `WasmBuildUtility`에서 상수로 지정합니다.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| 도구 | 역할 |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT 컴파일러(ILC)로 WASI/WASM용 코드를 컴파일합니다. |
| WASI SDK 25.0 | 빌드에 쓰는 `clang`과 `wasm-ld`를 제공합니다. |
| CCK WASM 모듈 0.0.86 (CCK 4.0.3-Preview.2-WASM) | 스크립트를 컴파일할 때 참조하는 `WasmModule.props`와 호환 어셈블리가 들어 있습니다. |

## 도구 설치 위치 [#tool-install-location]

도구 설치 경로는 `ChilloutVR/CVRBuildTools/`이며, 기준이 되는 `Environment.SpecialFolder.LocalApplicationData` 폴더는 Windows에서 `%LOCALAPPDATA%`에 해당합니다.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled`, `EnsureCCKWasmModuleInstalled`는 `WasmBuildUtility`의 메서드로, 각각 설치된 도구의 버전을 확인해 지정 버전과 다르면 지정 버전을 내려받습니다. .NET SDK는 공식 `dotnet-install.ps1` 또는 `dotnet-install.sh` 스크립트로 x64 버전을 설치하고, WASI SDK는 `github.com/WebAssembly/wasi-sdk`의 릴리스에서 받습니다. CCK WASM 모듈은 `release-0.0.86.zip` 형태로 `files.chilloutvr.net/wasm_module/`에서 받습니다. 에디터 설정에서 `UseDevWasmModule`을 켜 두면 이 모듈은 내려받지 않고 csproj에서 `CCKWasmModule-dev`를 가져옵니다.

## 자동 생성 csproj [#generated-csproj]

일반 빌드처럼 `externalProjectPath`가 비어 있으면 `WasmBuildUtility.GenerateCsproj`가 아래 형식으로 프로젝트 파일을 생성합니다.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

`WasmModule.props`를 불러오면 WASI/WASM 대상 프레임워크와 RID, Unity 타입과 CVR API를 제공하는 호환 어셈블리, ILC 옵션, 출력 경로 `{WasmOutputPath}WasmModule.wasm` 등 실제 빌드 설정 대부분이 적용됩니다.

## 스크립트 수집과 컴파일 [#script-discovery]

`WasmBuildProcessor.BuildScripts`는 `OnPreProcess{Avatar|Spawnable|World}`에서 호출되며, 스크립트 수집부터 모듈 등록까지 다음 순서로 진행합니다.

1. 현재 계층 구조를 순회하며 모든 `WasmBehaviour` 컴포넌트의 원본 `MonoScript` 경로를 컴파일 대상에 넣습니다. 원본과 같은 자리에 `WasmRuntimeBehaviour`를 `CCKCommonTools.AddComponentInPlace`로 추가하면서 `enabled`와 직렬화된 필드 데이터를 복사한 뒤, 참조 대상을 새 컴포넌트로 바꾸고 Unity 이벤트도 다시 연결한 다음 원본을 제거합니다.
2. `CCKWasmProjectDescriptor.includedScripts`에 등록된 각 `MonoScript`의 파일 경로도 컴파일 대상에 추가하되, 추상 타입과 `WasmBehaviour`를 상속하지 않는 타입은 제외합니다.
3. 수집한 타입마다 리플렉션으로 정의된 이벤트를 확인합니다. `ScanForUnityEvents`는 `UnityEvents` 열거형의 각 플래그와 이름이 같은 메서드가 있으면 해당 비트를 설정하고, `ScanForGameEvents`는 `GameEvents`에 같은 방식을 적용합니다. 검사 결과는 `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`에 저장합니다.
4. `WasmBuildUtility.GetHash`로 클래스 이름의 FNV-1a 해시를 구해 그 값으로 클래스를 정렬하고, 0부터 매긴 인덱스를 `behaviourId`로 사용합니다.
5. 씬에서 찾은 영구 이벤트 리스너를 모두 등록할 수 있도록 `UnityEventRegister.cs`를 `UnityEventSerializationContext`의 데이터로 생성해 csproj와 같은 폴더에 둡니다.
6. 기본적으로 `dotnet publish -c Release`를 실행하되 디버깅 중이거나 Play Mode일 때는 `-c Debug`를 사용하고, 자동 생성 프로젝트에는 `--source https://api.nuget.org/v3/index.json`을 추가합니다. 표준 출력과 표준 오류를 한 줄씩 읽어 `Debug.LogWarning`(`: warning ` 포함) 또는 `Debug.LogError`(`: error ` 포함)로 기록하며, 상세 빌드 로그를 켠 경우 나머지 줄도 `Debug.Log`에 남깁니다. 출력에 오류 줄이 있거나 종료 코드가 0이 아니면 `WasmCompilationException`이 발생해 빌드가 실패합니다.
7. 빌드에서 생성한 `Assets/WasmModule.wasm`을 임포트하며, 파일이 없거나 임포트에 실패하면 `FileNotFoundException`을 발생시킵니다. 콘텐츠 루트에 `WasmVMAnchor`가 없으면 추가한 뒤 `moduleAsset`과 `behaviourInfos`, 모든 `definedGameEvents`의 합집합, `bindingVersion`(`WasmBuildProcessor.CurrentBindingInterfaceVersion`, 현재 `1`)을 설정합니다.

스크립트 경로를 하나도 수집하지 못하면 빌드 프로세서는 컴파일에 들어가기 전에 처리를 끝내므로 콘텐츠에 모듈이 포함되지 않습니다.

## 프로젝트 폴더 [#project-directory]

외부 프로젝트를 지정하지 않으면 CCK는 Unity 프로젝트의 `Library/CCKWasmBuilds/{localEditorIdentifier}/`에 빌드용 프로젝트를 만듭니다. csproj와 `UnityEventRegister.cs`는 내용이 바뀌었을 때만 다시 쓰므로, 변경 사항이 없는 증분 빌드에서는 이전 결과를 재사용할 수 있습니다.

## 프롭과 아바타 모듈 [#prop-and-avatar-modules]

`CVR_SCRIPTING_CONTEXT_*` 전처리기 기호만 다를 뿐 빌드 과정은 콘텐츠 유형에 관계없이 같습니다. 차이는 로드할 때 생깁니다. 이때 월드 모듈은 월드 링커에, 프롭과 아바타 모듈은 프롭 링커에 연결됩니다. 프롭이나 아바타에서 월드 전용 API를 호출해도 모듈을 빌드하고 로드할 수 있지만, 해당 호출은 아무 동작도 하지 않습니다. 그 이유는 [WASM 런타임 구조의 두 링커 설명](architecture.md#two-linkers-world-and-prop)에 나와 있습니다.

## 외부 프로젝트 경로 [#external-project-path]

`CCKWasmProjectDescriptor.externalProjectPath`를 지정하면 CCK는 csproj를 생성하는 대신 지정한 프로젝트에 `dotnet publish`를 실행합니다. NuGet 패키지를 사용할 때는 외부 프로젝트에 `<PackageReference>` 항목을 직접 추가합니다. 폴더 구조를 직접 정하거나 Unity 외부 도구에서 같은 WASM 모듈 프로젝트를 사용하려는 경우에도 이 방식을 사용합니다. 외부 프로젝트를 게시할 때 CCK는 `--source` 인수를 전달하지 않으므로 종속성을 복원할 때 프로젝트의 NuGet 설정에 지정된 패키지 소스를 사용합니다. 자동 생성 프로젝트는 항상 nuget.org에서 복원합니다.

`dotnet`을 시작하기 전에 CCK가 에디터에서 물려받을 환경 변수에서 `MSBuildSDKsPath`를 제거하므로, 시스템의 다른 곳에 SDK 경로를 설정했더라도 빌드가 그 경로를 사용하지 않습니다.

## Debug 및 Release 빌드 구성 [#debug-vs-release]

| 구성 | 사용 조건 | 명령 | 결과 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`이며 Play Mode가 아닌 경우 | `dotnet publish -c Release` | 디버그 정보를 제외한 `.wasm` 파일로, 크기가 작고 실행 속도가 빠릅니다. |
| Debug | `enableDebugging == true`이거나 Play Mode인 경우 | `dotnet publish -c Debug` | DWARF 섹션이 포함되어 `.wasm` 파일 크기가 커집니다. Wasmtime의 `WithDebugInfo(true)`를 `WasmManager` 설정에 적용하면 스택 트레이스에서 호출 경로를 확인할 수 있습니다. |

`CCKEditorPrefs.WasmVerboseBuild`를 켜면 CCK는 게시 명령에 `-bl`을 붙여 바이너리 로그를 남기고, 출력도 한 줄씩 모두 `Debug.Log`에 기록합니다.

## 리플렉션 [#reflection]

csproj는 기본적으로 `<IlcDisableReflection>true</IlcDisableReflection>`을 설정해 ILC가 리플렉션 메타데이터 테이블을 제거하도록 합니다. 이 설정으로 모듈 크기를 줄일 수 있지만, 리플렉션으로 타입을 검사하는 코드는 실행에 실패합니다. `CCKWasmProjectDescriptor.enableReflection`을 켜면 CCK가 이 속성을 빼고 리플렉션을 완전히 지원하는 모듈을 게시하므로 파일 크기가 훨씬 커집니다.

## Unity 이벤트 재연결 [#unity-event-rewiring]

`BuildScripts`는 Unity가 직렬화한 이벤트 핸들러 데이터를 찾기 위해 `SerializedProperty` 중 `PersistentCall` 타입인 항목을 모두 검사합니다. 그중 `WasmBehaviour` 인스턴스를 가리키는 항목은 교체된 `WasmRuntimeBehaviour`를 가리키도록 바꾸고, 호출할 메서드의 이름은 문자열로 지정합니다. 재연결 방식은 [Unity 이벤트 재연결](unity-events-rewiring.md)에 나와 있습니다.

## 빌드 결과물 [#output]

| 결과물 | 설명 |
|--------|-------------|
| `Assets/WasmModule.wasm` | 빌드할 때마다 다시 생성하는 모듈 바이너리이므로 커밋하거나 직접 수정하지 않습니다. |
| 루트 게임 오브젝트의 `WasmVMAnchor` | 런타임에 모듈을 참조하며 비헤이비어 메타데이터를 담습니다. |
| `{projectDirectory}/UnityEventRegister.cs` | UnityEvent의 영구 리스너를 등록하며 내용이 달라졌을 때만 다시 작성합니다. |
| `{projectDirectory}/WasmModule.csproj` | 파일 내용이 달라졌을 때만 다시 작성합니다. |

## 자주 겪는 빌드 문제 [#common-issues]

빌드가 50%에서 더 진행되지 않는 것처럼 보일 때는 대개 .NET SDK나 WASI SDK를 처음 설치하는 중입니다. 진행 표시줄의 문구가 ‘Installing .NET SDK’라면 아직 다운로드 중입니다.

`error CS0103`이 `WasmModule`의 클래스에서 발생하는 것은 csproj를 Unity 컴파일러 대신 `Microsoft.NET.Sdk`로 빌드하며, `UnityEngine.Object` 같은 타입을 `WasmModule.props`에 지정된 호환 어셈블리에서 가져오기 때문입니다. 코드에서 사용하는 네임스페이스가 호환 어셈블리에서 제공하는 네임스페이스와 다르면 Unity 에디터에서 컴파일되더라도 WASM 빌드에서는 실패합니다.

일부 바인딩은 호출하면 여전히 `NotImplementedException`을 발생시킵니다. `Player.SetOriginPosition`이 대표적인 예이며, 해당 바인딩은 [CVR 호스트 함수](api/cvr-bindings.md)에 정리되어 있습니다. 컴파일에 성공한 호출이 프롭이나 아바타에서 아무 동작도 하지 않는다면 월드 전용 API에 해당하며, 적용 범위는 [바인딩 목록](api/bindings-surface.mdx)에서 확인할 수 있습니다.

## 관련 문서 [#related]

스크립트를 작성하는 방법은 [WASM 스크립트 작성](authoring.md)에, 빌드 이후 모듈이 동작하는 방식은 [런타임 생명 주기](runtime-lifecycle.md)에 나와 있습니다. 호출에 시간이 너무 오래 걸릴 때의 동작은 [제한](limits.md)에서 설명합니다.
