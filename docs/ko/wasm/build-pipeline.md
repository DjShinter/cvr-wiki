---
title: 빌드 파이프라인
description: CCK가 .NET 10 프리뷰 NativeAOT, WASI SDK 25, CCK WASM 모듈 0.0.86을 사용해 C# 스크립트를 .wasm 모듈로 만드는 과정을 설명합니다.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

CCK에서 아바타, 프롭, 월드를 빌드할 때마다 `WasmBuildProcessor`가 각 `WasmBehaviour`와 `CCKWasmProjectDescriptor.includedScripts`에 들어 있는 스크립트를 모아 `WasmModule.csproj`를 생성하고, 이 프로젝트에서 `dotnet publish`를 실행합니다. 빌드 결과인 `Assets/WasmModule.wasm`은 루트의 `WasmVMAnchor`에 저장됩니다. 빌드 도구 모음(.NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86)은 처음 필요할 때 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 다운로드됩니다.

## 고정된 도구 버전

도구 버전은 `WasmBuildUtility`의 상수로 정해져 있습니다.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| 도구 | 역할 |
|------|------|
| .NET SDK 10.0.100-preview | WASI/WASM을 대상으로 하는 NativeAOT 컴파일러(ILC)입니다. |
| WASI SDK 25.0 | `clang`/`wasm-ld` 빌드 도구 모음입니다. |
| CCK WASM 모듈 0.0.86 (CCK 4.0.3-Preview.2-WASM) | 스크립트 컴파일에 필요한 `WasmModule.props`와 호환 어셈블리를 제공합니다. |

## 도구 설치 위치

도구는 `ChilloutVR/CVRBuildTools/`에 설치됩니다. 이 경로는 `Environment.SpecialFolder.LocalApplicationData`를 기준으로 하며, Windows에서는 그 기준 폴더가 `%LOCALAPPDATA%`입니다.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled`, `EnsureCCKWasmModuleInstalled`는 모두 `WasmBuildUtility`에 있습니다. 각 메서드는 설치된 버전을 확인하고 지정된 버전과 다르면 해당 버전을 다운로드합니다. .NET SDK는 공식 `dotnet-install.ps1` 또는 `dotnet-install.sh` 스크립트(x64)로 설치하고, WASI SDK는 `github.com/WebAssembly/wasi-sdk`의 릴리스에서 받습니다. CCK WASM 모듈은 `release-0.0.86.zip` 파일로 `files.chilloutvr.net/wasm_module/`에서 받습니다. 에디터 설정에서 `UseDevWasmModule`을 켜면 모듈을 다운로드하지 않고 csproj에서 `CCKWasmModule-dev`를 가져옵니다.

## 생성되는 csproj

일반 빌드에서는 `externalProjectPath`가 비어 있고, `WasmBuildUtility.GenerateCsproj`가 다음과 같은 프로젝트 파일을 작성합니다.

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

빌드 설정 대부분은 `WasmModule.props`에서 가져옵니다. 여기에는 WASI/WASM 대상 프레임워크와 RID, Unity 타입과 CVR API를 위한 호환 어셈블리, ILC 옵션, 출력 경로 `{WasmOutputPath}WasmModule.wasm`이 포함됩니다.

## 스크립트를 찾는 과정

`WasmBuildProcessor.BuildScripts`는 `OnPreProcess{Avatar|Spawnable|World}`에서 호출되며 다음 순서로 처리합니다.

1. 현재 계층의 모든 `WasmBehaviour` 컴포넌트를 확인합니다. 각 컴포넌트의 원본 `MonoScript` 경로를 컴파일 대상에 추가하고, 같은 자리에 `WasmRuntimeBehaviour`를 `CCKCommonTools.AddComponentInPlace`로 추가하면서 `enabled`와 직렬화된 필드 데이터를 복사합니다. 참조와 UnityEvents를 새 컴포넌트에 연결한 뒤 원본 컴포넌트를 제거합니다.
2. `CCKWasmProjectDescriptor.includedScripts`를 확인해 각 `MonoScript`의 파일 경로를 추가합니다. 추상 타입이나 `WasmBehaviour`를 상속하지 않는 타입은 건너뜁니다.
3. 수집한 모든 타입을 리플렉션으로 검사합니다. `ScanForUnityEvents`는 `UnityEvents` 열거형의 각 플래그와 이름이 같은 메서드를 찾아 해당 비트를 설정합니다. `ScanForGameEvents`도 `GameEvents`에 대해 같은 작업을 합니다. 결과는 `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`에 저장합니다.
4. 클래스를 `WasmBuildUtility.GetHash`(클래스 이름의 FNV-1a 해시) 값으로 정렬하고 0부터 번호를 매깁니다. 이 인덱스가 `behaviourId`입니다.
5. `UnityEventRegister.cs`를 `UnityEventSerializationContext`에서 생성해 csproj와 같은 폴더에 둡니다. 이 파일은 씬에서 발견한 모든 영구 이벤트 리스너를 등록합니다.
6. `dotnet publish -c Release`를 실행합니다. 디버깅 중이거나 Play Mode에서는 `-c Debug`를 사용합니다. 자동 생성 프로젝트에는 `--source https://api.nuget.org/v3/index.json`을 추가합니다. 표준 출력과 표준 오류를 한 줄씩 읽어 `Debug.LogWarning`(`: warning `이 포함된 줄)이나 `Debug.LogError`(`: error `가 포함된 줄)로 기록합니다. 자세한 빌드 로그를 켜면 나머지 줄도 `Debug.Log`로 기록합니다. 오류 줄이 있거나 종료 코드가 0이 아니면 `WasmCompilationException`이 발생해 빌드가 실패합니다.
7. 빌드 결과인 `Assets/WasmModule.wasm`을 가져옵니다. 파일이 없거나 가져오지 못하면 `FileNotFoundException`이 발생합니다. 루트에 `WasmVMAnchor`가 없으면 추가하고, `moduleAsset`, `behaviourInfos`, 모든 `definedGameEvents`의 합집합, `bindingVersion`(`WasmBuildProcessor.CurrentBindingInterfaceVersion`, 현재 `1`)을 설정합니다.

수집한 스크립트 경로가 없으면 컴파일 전에 처리를 끝냅니다. 이때 콘텐츠에는 모듈이 포함되지 않습니다.

## 프로젝트 폴더

외부 프로젝트를 지정하지 않으면 Unity 프로젝트 안의 `Library/CCKWasmBuilds/{localEditorIdentifier}/`에 프로젝트를 생성합니다. csproj와 `UnityEventRegister.cs`는 내용이 바뀔 때만 다시 작성하므로, 변경 사항이 없으면 증분 빌드에서 이전 결과를 재사용할 수 있습니다.

## 프롭과 아바타 모듈

`CVR_SCRIPTING_CONTEXT_*` 전처리기 기호를 제외하면 빌드 과정은 모든 콘텐츠 유형에서 같습니다. 모듈을 로드할 때 월드 모듈은 월드 링커에 연결하고, 프롭과 아바타 모듈은 프롭 링커에 연결합니다. 프롭이나 아바타에서 월드 전용 API를 호출해도 모듈은 빌드되고 로드되지만 해당 호출은 아무 동작도 하지 않습니다. 이유는 [WASM 런타임 구조의 두 링커 설명](architecture.md#two-linkers-world-and-prop)을 참고하세요.

## 외부 프로젝트 경로

`CCKWasmProjectDescriptor.externalProjectPath`를 지정하면 csproj 생성 단계를 건너뛰고 직접 만든 프로젝트에서 `dotnet publish`를 실행합니다. NuGet 패키지를 쓰거나(`<PackageReference>` 항목을 직접 추가하세요), 폴더 구조를 직접 정하거나, Unity 외부 도구에서도 WASM 모듈 프로젝트를 사용하려면 이 방식을 선택하세요. 외부 프로젝트를 게시할 때는 `--source` 인수를 넘기지 않아 NuGet 설정에 지정된 패키지 소스에서 종속성을 복원합니다. 자동 생성 프로젝트는 항상 nuget.org에서 복원합니다.

`dotnet`을 실행하기 전에 CCK는 에디터에서 프로세스로 전달되는 환경 변수 중 `MSBuildSDKsPath`를 제거합니다. 따라서 컴퓨터의 다른 곳에 설정한 SDK 경로는 빌드에 영향을 주지 않습니다.

## Debug와 Release

| 구성 | 사용 조건 | 명령 | 결과 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`이고 Play Mode가 아닐 때 | `dotnet publish -c Release` | 디버그 정보가 없어 크기가 작고 실행이 빠른 `.wasm` 파일입니다. |
| Debug | `enableDebugging == true`이거나 Play Mode일 때 | `dotnet publish -c Debug` | DWARF 섹션이 들어 있어 크기가 큰 `.wasm` 파일입니다. Wasmtime의 `WithDebugInfo(true)`를 `WasmManager` 설정에 적용하면 스택 트레이스를 읽을 수 있습니다. |

`CCKEditorPrefs.WasmVerboseBuild`를 설정하면 게시 명령에 `-bl`(바이너리 로그)을 추가하고, 모든 출력 줄을 `Debug.Log`로 기록합니다.

## 리플렉션

기본 csproj에는 `<IlcDisableReflection>true</IlcDisableReflection>`이 설정되어 있어 ILC가 리플렉션 메타데이터 테이블을 제거합니다. 모듈 크기는 작게 유지되지만 리플렉션으로 타입을 검사하는 코드는 동작하지 않습니다. `CCKWasmProjectDescriptor.enableReflection`을 켜면 이 속성을 제거해 리플렉션을 모두 지원하는 모듈을 게시합니다. 그만큼 파일 크기는 크게 늘어납니다.

## Unity 이벤트 재연결

`BuildScripts`는 모든 `SerializedProperty`를 훑어 `PersistentCall` 타입인 항목도 검사합니다. 이 타입은 Unity에서 직렬화한 이벤트 핸들러 데이터를 담습니다. `WasmBehaviour` 인스턴스를 대상으로 하는 항목은 그 자리에 추가된 `WasmRuntimeBehaviour`를 가리키도록 바꾸고, 메서드 이름은 문자열로 지정합니다. 자세한 내용은 [Unity 이벤트 재연결](unity-events-rewiring.md)을 참고하세요.

## 빌드 결과물

| 결과물 | 설명 |
|--------|-------------|
| `Assets/WasmModule.wasm` | 모듈 바이너리입니다. 빌드할 때마다 다시 생성되므로 커밋하거나 직접 수정하지 마세요. |
| 루트 GameObject의 `WasmVMAnchor` | 런타임에서 모듈을 가리키며 비헤이비어 메타데이터를 보관합니다. |
| `{projectDirectory}/UnityEventRegister.cs` | 내용이 바뀌면 다시 작성합니다. 영구 UnityEvent 리스너를 등록합니다. |
| `{projectDirectory}/WasmModule.csproj` | 내용이 바뀌면 다시 작성합니다. |

## 자주 발생하는 문제

빌드 진행률이 50%에 머물러 있다면 대개 .NET SDK나 WASI SDK를 처음 설치하는 중입니다. 진행 표시줄에 "Installing .NET SDK"라고 표시되면 아직 다운로드 중입니다.

`error CS0103`이 `WasmModule` 클래스에서 발생하는 이유는 csproj가 Unity 컴파일러 대신 `Microsoft.NET.Sdk`로 빌드하고, `UnityEngine.Object` 같은 타입은 `WasmModule.props`에서 가져온 호환 어셈블리가 제공하기 때문입니다. 코드의 네임스페이스가 호환 어셈블리에서 노출하는 네임스페이스와 다르면 Unity 에디터에서 컴파일에 성공했더라도 이 단계에서 실패합니다.

일부 바인딩은 여전히 `NotImplementedException`을 던집니다. 예를 들어 `Player.SetOriginPosition`이 있으며, 전체 목록은 [CVR 호스트 함수](api/cvr-bindings.md)에서 확인할 수 있습니다. 호출이 컴파일되는데 프롭이나 아바타에서 아무 일도 일어나지 않으면 월드 전용 API입니다. [바인딩 목록](api/bindings-surface.mdx)에서 확인하세요.

## 관련 문서

[WASM 스크립트 작성하기](authoring.md)에서는 스크립트 작성법을, [런타임 생명 주기](runtime-lifecycle.md)에서는 빌드한 모듈의 동작을, [제한](limits.md)에서는 호출이 너무 오래 걸릴 때 어떤 일이 일어나는지 설명합니다.
