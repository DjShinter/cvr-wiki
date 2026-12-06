---
title: 빠른 시작
description: '첫 CVR WASM 스크립트를 작성해 빌드하고, 실행 결과로 로그에 남는 "Hello, world!"를 확인합니다.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

첫 CVR WASM 스크립트를 작성해 게임에서 실행하는 절차입니다. CCK Wasm 패키지를 설치하고 콘텐츠 루트에 `CCKWasmProjectDescriptor`를 추가한 뒤, "Hello, world!"를 로그에 남기는 `WasmBehaviour`를 작성해 빌드하고 업로드합니다. Unity 스크립트를 작성해 본 적이 있다면 5분이 채 걸리지 않습니다.

## 사전 준비 [#what-you-need]

CVR CCK에 맞는 버전의 Unity에서 프로젝트에 `CVR.CCK.Wasm` 패키지를 임포트합니다. 첫 빌드에서는 빌드 파이프라인이 .NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86을 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 다운로드하므로 인터넷에 연결되어 있어야 합니다.

## WASM 스크립팅 지원 현황 [#status]

안정 릴리스를 따르는 public-scripting 브랜치와 public-nightly 브랜치에서는 이미 게임에서 WASM 스크립트를 실행할 수 있지만, 스크립트를 빌드하는 데 필요한 WASM CCK는 아직 초대받은 사용자만 참여할 수 있는 비공개 테스트 단계에 있습니다. 장기적으로는 WASM 스크립팅이 CVR의 Lua 스크립팅을 대체할 예정입니다.

## 1단계. 스크립트 생성 [#step-1-create-the-script]

Unity에서 `Assets > Create > CVR Wasm Behavior (C#)`를 선택한 뒤 파일 이름을 `HelloWorld.cs`로 지정하면 다음 코드가 생성됩니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

이 템플릿에서는 다음 세 부분이 중요합니다.

| 코드 | 역할 |
| --- | --- |
| `using WasmScripting;` | `WasmBehaviour`와 직렬화 특성을 정의한 네임스페이스를 가져옵니다. |
| `: WasmBehaviour` | WASM 스크립트는 모두 이 클래스를 상속해야 하므로 `MonoBehaviour`를 직접 상속할 수 없습니다. |
| `partial` | 빌드할 때 직렬화 코드 생성기가 같은 클래스의 나머지 코드를 별도로 생성하므로 이 키워드가 필요합니다. |

## 2단계. 인사말 로그 출력 [#step-2-say-hello]

`Start()`에 인사말을 로그에 남기는 호출을 추가합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)`은 CVR의 로그 시스템에 연결되어 있어 Play Mode에서는 Unity Console에, 게임에서는 CVR 로그에 문자열을 남깁니다.

## 3단계. 게임 오브젝트에 스크립트 연결 [#step-3-attach-to-a-gameobject]

1. `GameObject > 3D Object > Cube`를 선택해 씬에 기본 도형을 배치합니다.
2. 씬에 추가한 Cube를 선택합니다.
3. Inspector에서 Add Component를 클릭한 뒤 `HelloWorld`를 검색해 추가합니다.

## 4단계. 콘텐츠 디스크립터 연결 [#step-4-wire-a-content-descriptor]

아바타, 프롭, 월드 모두 콘텐츠의 루트 게임 오브젝트에 `CCKWasmProjectDescriptor`가 필요합니다. 현재 클라이언트에서 아바타 스크립트가 접근 검사를 거치는 API를 호출하면 예외가 발생하며, 거의 모든 Unity 호출이 여기에 해당하므로 첫 테스트에는 프롭이나 월드를 사용합니다. 이 제약은 [권한과 접근 제어](permissions.md#layer-2-the-script-context)에 나와 있습니다. `Debug.Log`는 접근 검사를 거치지 않아 이 예제는 아바타에서도 실행되지만, 다른 기능을 추가하면 동작하지 않을 가능성이 큽니다.

1. 콘텐츠 루트의 게임 오브젝트를 선택합니다.
2. Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor를 선택합니다.
3. 빌드 프로세서가 `WasmBehaviour` 컴포넌트를 자동으로 찾으므로 모든 설정을 기본값으로 둡니다.

`HelloWorld`를 추가한 게임 오브젝트가 아직 콘텐츠 루트 아래에 없으면 콘텐츠 루트의 자식으로 옮깁니다.

## 5단계. 콘텐츠 빌드 [#step-5-build]

CCK의 일반 빌드 절차를 따릅니다. 프롭은 `CVRSpawnable`을 선택한 뒤 Upload를 클릭하고, 아바타나 월드는 각각에 해당하는 업로드 버튼을 클릭합니다. 첫 빌드에서는 Unity Console에 `Installing .NET SDK`와 `Installing WASI SDK` 진행률 표시줄이 나타나며, 이때만 진행하는 초기 설정에 몇 분이 걸립니다. 이후에는 캐시를 재사용하므로 빌드가 몇 초 안에 끝납니다.

빌드가 끝나면 모듈이 `Assets/WasmModule.wasm`에 저장되며, 콘텐츠 루트에는 이 파일을 참조하는 `WasmVMAnchor`가 추가됩니다.

## 6단계. 실행 로그 확인 [#step-6-see-the-log]

빌드한 콘텐츠가 있는 인스턴스에 접속하면 CVR이 WASM 모듈을 로드한 뒤 `Start` 이벤트를 전달합니다. 정상적으로 실행되면 클라이언트 로그에 다음 메시지가 표시되며, Play Mode에서 테스트한 경우에는 Unity Console에서 확인할 수 있습니다.

```text
Hello, world!
```

## 후속 학습 자료 [#what-to-read-next]

[WASM 스크립트 작성](authoring.md)에는 스크립트 작성부터 빌드까지의 전체 절차와 직렬화 특성, 디스크립터 필드가 나와 있습니다. [이벤트](events.md)에는 `Update`, `OnPlayerJoined`, 트리거 등 스크립트에서 처리할 수 있는 이벤트가 정리되어 있으며, [권한과 접근 제어](permissions.md)에서는 일부 호출에서 예외가 발생하는 이유와 샌드박스 제약에 맞춰 코드를 구성하는 방법을 설명합니다.

[예제](/wasm/examples/)를 순서대로 따라가며 레이싱 시스템을 완성할 수 있고, [성능](performance.md)에서는 스크립트 규모가 커져도 실행 속도를 유지하는 방법을 다룹니다.

## 첫 빌드 및 실행 문제 해결 [#if-something-went-wrong]

[문제 해결](troubleshooting.md)에서는 첫 빌드에서 다운로드가 멈추는 현상, 임포트된 것으로 보이는 타입에 대한 `error CS0103`, `WasmAccessDeniedException`, 컴파일한 스크립트가 로그를 남기지 않고 아무 동작도 하지 않는 현상 등 처음에 겪기 쉬운 문제를 다룹니다.
