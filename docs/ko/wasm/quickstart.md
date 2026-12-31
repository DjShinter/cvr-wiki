---
title: 빠른 시작
description: '첫 ChilloutVR WASM 스크립트를 작성하고 빌드해 실행한 뒤 게임 로그에서 "Hello, world!" 메시지를 확인합니다.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

빈 스크립트에서 시작해 게임 로그에 메시지 한 줄을 남기는 절차입니다. `WasmBehaviour`를 작성해 월드의 오브젝트에 추가한 뒤 Build & Test로 빌드하고 로그에서 메시지를 확인합니다. Unity 스크립트를 작성해 본 적이 있다면 최초 도구 다운로드 시간을 제외하고 몇 분이면 됩니다.

## 사전 준비 [#what-you-need]

ChilloutVR의 public-scripting 베타 브랜치가 필요합니다(public-nightly도 사용할 수 있습니다). 기본 브랜치에서는 로드하는 모든 월드, 프롭, 아바타에서 WASM 스크립트를 제거하므로 스크립트가 실행되지 않습니다. Windows 또는 Linux에서 Unity 2021.3.19f1부터 2022.3.61f1까지의 에디터를 사용하고, 프로젝트에 ChilloutVR CCK와 WASM 스크립팅 패키지를 설치한 뒤 빌드 대상을 Windows로 설정합니다. 이 범위를 벗어나는 에디터 버전에서는 CCK가 "Unity version '...' is not supported." 메시지를 표시하고 빌드를 거부합니다. Linux에서는 [Linux](/linux) 문서에 따라 Windows Build Support를 추가합니다. WASM CCK는 아직 비공개 테스트 중이며 릴리스마다 API도 바뀝니다.

첫 빌드에서는 컴파일러 도구를 다운로드하므로 인터넷 연결이 필요하고 몇 분 정도 걸립니다. 이후 빌드는 몇 초면 끝납니다.

## 1단계. 스크립트 생성 [#step-1-create-the-script]

Project 창에서 Create > CVR Wasm Behavior (C#)를 선택하고 파일 이름을 `HelloWorld`로 지정합니다. 파일을 열고 `Start`에 로그를 남기는 코드를 추가합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

템플릿에서 중요한 부분은 세 가지입니다. `using WasmScripting;`으로 `WasmBehaviour`와 관련 특성을 사용할 수 있습니다. `: WasmBehaviour`는 WASM 스크립트에서 사용할 수 없는 `MonoBehaviour`를 대신합니다. 빌드 과정에서 클래스의 나머지 부분을 생성하므로 `partial`이 필요합니다. 로그에는 어느 스크립트에서 메시지를 남겼는지 표시되지 않으므로 메시지 앞에 `[HelloWorld]` 태그를 붙이면 찾기 쉽습니다.

## 2단계. 콘텐츠에 스크립트 추가 [#step-2-put-it-in-your-content]

첫 테스트에는 월드를 사용합니다. 현재 게임 빌드에서는 Build & Test로 프롭을 소환할 수 없으며(ChilloutVR에 "Loading local test prop"이 표시되지만 아무것도 나타나지 않습니다), 아바타 스크립트에서는 거의 모든 호출에 예외가 발생합니다([아바타 스크립트](permissions.md#avatar-scripts) 참고). 프롭 스크립트를 테스트하려면 프롭을 업로드한 뒤 소환합니다.

1. 월드 씬에서 오브젝트를 선택합니다. 빈 오브젝트도 사용할 수 있습니다.
2. Inspector에서 Add Component를 선택하고 `HelloWorld`를 검색해 추가합니다.

별도의 설정은 필요하지 않습니다. 빌드할 때 CCK가 스크립트를 찾습니다.

## 3단계. 빌드 및 테스트 [#step-3-build-and-test]

1. CCK 제어판을 열고 월드를 선택합니다.
2. 빌드 모드를 Local Test로 변경하고 Build & Test를 누릅니다.
3. 첫 빌드에서는 진행 표시줄에 "Installing .NET SDK", "Installing WASI SDK", "Installing CCK Wasm Module"이 표시되는 동안 기다립니다. 이어 "Compiling Wasm" 단계가 진행되고 ChilloutVR이 콘텐츠를 불러옵니다.

빌드에 실패하면 Unity Console의 빨간색 메시지에서 원인을 확인할 수 있습니다. 메시지를 읽는 방법은 [빌드](build-pipeline.md#where-build-errors-appear)에 나와 있습니다.

## 4단계. 로그 메시지 확인 [#step-4-find-your-message]

별도로 인스턴스에 입장할 필요는 없습니다. ChilloutVR은 현재 인스턴스에서 나와 "Loading local test world"를 표시하고 혼자 있는 로컬 테스트 인스턴스에 월드를 로드합니다. 월드 로드가 끝나면 스크립트에서 바로 `Start`가 실행됩니다. 게임 로그를 열고 `[HelloWorld]`를 검색합니다.

```text
[HelloWorld] Hello, world!
```

Windows의 로그 파일은 `Player.log`이며 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` 폴더에 있습니다. Proton에서는 게임의 Proton 프리픽스 내 동일한 위치인 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` 폴더에 있습니다. 게임 내 Settings > Support > Open Logs Folder를 선택하면 로그 폴더가 열립니다. 게임을 실행할 때마다 새 로그가 생기므로 다시 실행하기 전에 확인합니다. 자세한 로그 확인 방법은 [컴파일러 오류와 디버깅](errors-and-debugging.md)에 나와 있습니다.

## 다음에 읽을 문서 [#what-to-read-next]

[WASM 스크립트 작성](authoring.md)에서는 스크립트 클래스의 작성 규칙과 스크립트 간 연동 방법을 설명합니다. [이벤트](events.md)에서는 `Update`, `OnPlayerJoined`, 트리거 등 스크립트에서 처리할 수 있는 모든 이벤트를 확인할 수 있으며, [스크립트의 접근 범위](permissions.md)에서는 일부 호출에 예외가 발생하는 이유를 설명합니다. [스크립트 생명 주기](runtime-lifecycle.md)에서는 어떤 코드가 언제 어느 클라이언트에서 실행되는지 다룹니다.

[예제](/wasm/examples/)는 이 단계에서 시작해 완전한 레이싱 시스템까지 단계별로 구현합니다. [문제 해결](troubleshooting.md)에서는 첫 빌드가 멈춘 것처럼 보이거나, Unity에서는 컴파일되는 타입이 WASM 빌드에서는 컴파일되지 않거나, 컴파일된 스크립트가 아무 동작도 하지 않는 등 처음에 흔히 겪는 문제를 다룹니다.
