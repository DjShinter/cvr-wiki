---
title: 빠른 시작
description: '첫 CVR WASM 스크립트를 작성하고 빌드한 뒤 실행해서 "Hello, world!" 로그를 확인합니다.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

CCK Wasm 패키지를 설치하고 콘텐츠 루트에 `CCKWasmProjectDescriptor`를 추가합니다. 그런 다음 "Hello, world!"를 로그에 남기는 `WasmBehaviour`를 작성해 빌드하고 업로드합니다. Unity 스크립트를 작성해 본 적이 있다면 5분 안에 끝낼 수 있습니다.

## 준비물

CVR CCK에 맞는 Unity 버전을 사용하고 프로젝트에 `CVR.CCK.Wasm` 패키지를 임포트하세요. 첫 빌드에는 인터넷 연결도 필요합니다. 빌드 파이프라인이 .NET 10 프리뷰 SDK, WASI SDK 25, CCK WASM 모듈 0.0.86을 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/CVRBuildTools/`에 다운로드합니다.

## 현재 상태

안정 버전을 따라가는 public-scripting 브랜치와 public-nightly 브랜치에서는 이미 게임에서 WASM 스크립트를 실행할 수 있습니다. 스크립트 빌드에 필요한 WASM CCK는 아직 초대받은 사람만 테스트할 수 있습니다. 장기적으로는 WASM이 CVR의 Lua 스크립팅을 대체할 예정입니다.

## 1단계. 스크립트 만들기

Unity에서 `Assets > Create > CVR Wasm Behavior (C#)`를 선택하고 파일 이름을 `HelloWorld.cs`로 지정하세요. 다음 템플릿이 생성됩니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

템플릿에서 다음 세 부분을 확인하세요.

| 부분 | 역할 |
| --- | --- |
| `using WasmScripting;` | `WasmBehaviour`와 직렬화 특성이 들어 있는 네임스페이스를 가져옵니다. |
| `: WasmBehaviour` | WASM 스크립트는 모두 이 클래스를 상속합니다. `MonoBehaviour`를 직접 상속하면 WASM 스크립트로 빌드할 수 없습니다. |
| `partial` | 필수입니다. 빌드할 때 직렬화 코드 생성기가 같은 클래스의 나머지 부분을 생성합니다. |

## 2단계. 인사말 출력하기

`Start()`에 로그를 출력하는 호출을 추가하세요.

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

`Debug.Log(string)`은 CVR의 로깅 시스템에 바인딩되어 있습니다. Play Mode에서는 Unity 콘솔에, 게임에서는 CVR 로그에 문자열이 표시됩니다.

## 3단계. GameObject에 스크립트 붙이기

1. `GameObject > 3D Object > Cube`를 선택해 씬에 기본 도형을 추가하세요.
2. 추가한 Cube를 선택하세요.
3. Inspector에서 Add Component를 클릭하고 `HelloWorld`를 검색해 추가하세요.

## 4단계. 콘텐츠 디스크립터 연결하기

아바타든 프롭이든 월드든 루트 GameObject에는 `CCKWasmProjectDescriptor`가 필요합니다. 첫 테스트에는 프롭이나 월드를 사용하세요. 현재 클라이언트에서 아바타 스크립트는 접근 검사가 있는 호출마다 예외를 일으키며, 대부분의 Unity 호출에 접근 검사가 있습니다. [권한과 접근 제어](permissions.md#layer-2-the-script-context)를 참고하세요. `Debug.Log`에는 접근 검사가 없어 이 예제는 아바타에서도 실행되지만, 다른 기능을 붙이면 실행되지 않을 가능성이 큽니다.

1. 콘텐츠 루트를 선택하세요.
2. Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor를 선택하세요.
3. 모든 설정을 기본값으로 두세요. 빌드 프로세서가 `WasmBehaviour` 컴포넌트를 자동으로 찾습니다.

`HelloWorld`가 붙은 GameObject가 콘텐츠 루트의 자식이 아니라면, 콘텐츠 루트 아래로 옮기세요.

## 5단계. 빌드하기

평소처럼 CCK에서 빌드하세요. 프롭은 `CVRSpawnable`을 선택하고 Upload를 클릭합니다. 아바타나 월드는 각각의 업로드 버튼을 사용하세요. 첫 빌드에서는 Unity 콘솔에 `Installing .NET SDK`와 `Installing WASI SDK` 진행률 표시줄이 나타납니다. 이 초기 설정은 한 번만 진행되며 몇 분 정도 걸립니다. 이후에는 캐시를 재사용하므로 빌드가 몇 초 안에 끝납니다.

빌드 결과는 `Assets/WasmModule.wasm`에 저장되고, 이 파일을 참조하는 `WasmVMAnchor`가 콘텐츠 루트에 추가됩니다.

## 6단계. 로그 확인하기

빌드한 콘텐츠가 있는 인스턴스에 들어가면 CVR이 WASM 모듈을 로드하고 `Start` 이벤트를 전달합니다. 클라이언트 로그에서 다음 메시지를 확인하세요. Play Mode에서 테스트했다면 Unity 콘솔에 표시됩니다.

```text
Hello, world!
```

## 다음에 읽을 문서

[WASM 스크립트 작성하기](authoring.md)에서는 전체 작업 흐름과 직렬화 특성, 디스크립터 필드를 다룹니다. [이벤트](events.md)에서는 `Update`, `OnPlayerJoined`, 트리거 등 스크립트에서 받을 수 있는 이벤트를 확인할 수 있습니다. [권한과 접근 제어](permissions.md)에서는 특정 호출이 예외를 일으키는 이유와 샌드박스의 제약에 맞춰 코드를 구성하는 방법을 설명합니다.

[예제](/wasm/examples/)를 차례로 따라가면 레이싱 시스템을 완성할 수 있습니다. [성능](performance.md)에서는 스크립트가 커져도 빠르게 실행되도록 관리하는 방법을 다룹니다.

## 문제가 생겼을 때

[문제 해결](troubleshooting.md)에서는 처음에 겪기 쉬운 문제를 다룹니다. 첫 빌드에서 다운로드가 멈추거나, 임포트한 것처럼 보이는 타입에서 `error CS0103`이 발생하거나, `WasmAccessDeniedException`이 발생하거나, 스크립트가 컴파일되는데도 아무 동작을 하지 않을 때 참고하세요.
