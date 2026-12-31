---
title: "01: 헬로 월드"
description: "Start에서 로그를 남기고 Update에서 프레임 수를 센 뒤 OnDestroy에서 다시 로그를 남기는 간단한 WASM 스크립트입니다."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

본격적으로 스크립트를 작성하기 전에 이 예제를 먼저 빌드해 개발 환경이 제대로 동작하는지 확인합니다. 스크립트는 시작할 때와 이후 60프레임마다, 그리고 파괴될 때 게임 로그에 한 줄씩 남깁니다. 월드와 프롭에서 동작합니다.

## 씬 설정 [#scene-setup]

1. 월드나 프롭에 빈 게임 오브젝트를 만듭니다. 프롭에서는 `CVR Spawnable`이 붙은 오브젝트 아래에 배치합니다.
2. 만든 오브젝트에 `HelloWorld` 컴포넌트를 추가합니다.
3. `Log Every N Frames`를 `60`으로 두거나 원하는 값으로 변경합니다.

## 코드 [#code]

이 스크립트는 월드와 프롭에서 실행됩니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

[/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs) 파일로도 다운로드할 수 있습니다.

## 실행 결과 확인 [#what-you-should-see]

콘텐츠가 로드되면 게임 로그에 `HelloWorld: script started.`가 표시되고, 이후에는 `logEveryNFrames` 프레임마다 한 줄씩 기록됩니다. 60 fps에서는 약 1초에 한 번입니다. 필드 값을 `0` 이하로 설정하면 주기적인 로그 기록을 끌 수 있습니다. 월드가 언로드되거나 프롭을 삭제하는 등 오브젝트가 파괴되면 로그에 `HelloWorld: script stopped.`가 표시됩니다.

## 동작 테스트 [#test-it]

CCK 빌더에서 월드의 Build & Test를 실행하면 로컬 클라이언트의 ChilloutVR에 월드가 로드됩니다. 현재 게임 빌드에서는 Build & Test로 프롭을 소환할 수 없습니다. ChilloutVR에 "Loading local test prop"이 표시되지만 프롭이 나타나지 않으므로, 프롭에서 스크립트를 테스트하려면 업로드한 뒤 소환합니다. 그런 다음 [게임 로그](/logs/)에 설명된 방법으로 로그를 열고 `HelloWorld`를 검색합니다. WASM 로그 줄에는 별도 태그가 붙지 않으므로 메시지 앞에 스크립트 이름을 넣었습니다.

아무 메시지도 표시되지 않으면 스크립팅을 지원하는 게임 브랜치(public-scripting 또는 public-nightly)를 사용 중인지 확인하고, 콘텐츠가 로드된 시점 부근에 예외가 기록되어 있는지 로그를 살펴봅니다.

## 코드 해설 [#walkthrough]

`public int logEveryNFrames = 60;`은 공개 필드이므로 Inspector에서 설정한 값이 빌드할 때 저장되며 스크립트는 그 값으로 실행을 시작합니다.

`[WasmSerialized] private int frames;`는 비공개 필드이므로 이 특성을 붙여야 값이 저장됩니다. 콘텐츠를 로드할 때마다 빌드 시점의 값으로 시작하며 세션 사이에 값이 유지되지 않습니다.

`Debug.Log`는 게임 로그에 메시지를 기록합니다. `Time.time`은 Unity의 `Time.time`과 같이 게임이 시작된 뒤 경과한 시간을 초 단위로 나타내므로 콘텐츠가 로드되는 시점에 0이 아닙니다.

## 동작 범위 [#where-it-works]

월드와 프롭에서는 스크립트를 그대로 실행할 수 있습니다. 아바타에서는 `Debug.Log`가 동작하지만 현재 게임 빌드에서 `Time.time`은 예외를 발생시키므로 주기적인 로그 기록이 실패합니다. 이유는 [아바타 컨텍스트 예제](avatar/index.md)에서 설명합니다.

## 추가 실습 [#things-to-try]

Inspector에서 `logEveryNFrames`를 변경한 뒤 다시 빌드해 새 값이 사용되는지 확인합니다. `void OnEnable() => Debug.Log("Enabled");`와 `void OnDisable() => Debug.Log("Disabled");`를 추가하고 게임 오브젝트를 활성화하거나 비활성화해 실행 결과를 확인합니다. `logEveryNFrames`에 `[NonWasmSerialized]`를 붙이면 Inspector의 값이 저장되지 않고 코드에 지정한 기본값으로 실행됩니다.

추가할 수 있는 Unity 이벤트는 [이벤트](../events.md)에 정리되어 있으며 특성의 적용 규칙은 [직렬화](../serialization.md)에서 설명합니다.
