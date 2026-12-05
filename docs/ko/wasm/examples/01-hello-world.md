---
title: "01: 헬로 월드"
description: "Start에서 로그를 남기고 Update에서 프레임 수를 센 뒤 OnDestroy에서 다시 로그를 남기는 최소 WASM 스크립트입니다."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

본격적으로 스크립트를 작성하기 전에 이 예제를 먼저 빌드해서 빌드 도구 모음이 제대로 동작하는지 확인하세요. 이 스크립트는 `WasmBehaviour`를 상속하고, `Debug.Log`로 로그를 남기고, `Time.time`을 읽고, 비공개 `int` 필드 하나를 직렬화합니다. 월드와 프롭 스크립트에서 모두 할 수 있는 작업입니다.

## 씬 설정

콘텐츠 루트 안에 GameObject 하나를 만들고, 루트에는 `CCKWasmProjectDescriptor`를 추가하세요. GameObject에 `HelloWorld` 스크립트를 붙이거나 디스크립터의 `includedScripts`에 스크립트를 추가하세요.

## 코드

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

소스 파일은 `examples/01_HelloWorld.cs`입니다.

## 실행 결과 확인

콘텐츠가 로드되면 콘솔에 `HelloWorld: script started.`가 표시되고, 이후 `logEveryNFrames` 프레임마다 로그가 한 줄씩 표시됩니다. 기본값은 60이므로 60 fps에서는 약 1초에 한 번씩 표시됩니다. 반복 로그를 끄려면 값을 `0` 이하로 설정하세요. 다른 곳으로 텔레포트하거나 월드가 언로드되어 인스턴스가 해제되면 `HelloWorld: script stopped.`가 표시됩니다.

## 코드 살펴보기

`public int logEveryNFrames = 60;`은 공개 필드라서 기본적으로 직렬화되며 Unity Inspector에서 편집할 수 있습니다.

`[WasmSerialized] private int frames;`는 비공개 필드이므로 이 특성이 있어야 직렬화됩니다. 빌드 시점의 값이 모듈에 저장되고, 콘텐츠를 다시 로드하면 그 값부터 시작합니다.

`Debug.Log`는 CVR 로그에 기록하는 게임 바인딩으로, `DebugLinks`에 직접 구현되어 있습니다. `Time.time`은 씬을 로드한 뒤 경과한 시간을 초 단위로 반환하는 읽기 전용 바인딩 속성입니다.

## 권한 모델

`Debug.Log`는 접근 검사를 하지 않고, `Time.time`의 접근 검사는 소유자나 대상에 관계없이 통과하므로 `HelloWorld`는 월드와 프롭에서 동작합니다. 현재 아바타 스크립트에 적용되는 조건은 [아바타 컨텍스트](avatar/index.md)에서 확인하세요.

## 더 해보기

실행에 성공하면 Inspector에서 `logEveryNFrames`를 바꾸고 다시 빌드해 새 값이 반영되는지 확인하세요. `void OnEnable() => Debug.Log("Enabled");`와 `void OnDisable() => Debug.Log("Disabled");`를 추가하면 활성화와 비활성화 시점을 확인할 수 있습니다. 이후 `logEveryNFrames`에 `[NonWasmSerialized]`를 붙이면 Inspector에서 바꾼 값이 런타임에 반영되지 않습니다.

추가할 수 있는 다른 Unity 이벤트는 [이벤트](../events.md)에서, 특성 사용 규칙은 [직렬화](../serialization.md)에서 확인할 수 있습니다.
