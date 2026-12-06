---
title: "01: 헬로 월드"
description: "Start와 OnDestroy에서 로그를 남기고 Update에서 프레임 수를 세는 간단한 WASM 스크립트입니다."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

본격적인 스크립트 작성에 앞서 이 예제를 빌드하면 빌드 도구 모음이 제대로 동작하는지 확인할 수 있습니다. 예제는 `WasmBehaviour`를 상속해 `Debug.Log`로 로그를 남기고 `Time.time`을 읽으며, 비공개 `int` 필드 하나를 직렬화합니다. 이 작업은 모두 월드와 프롭에서 권한 제한 없이 실행할 수 있습니다.

## 씬 설정 [#scene-setup]

콘텐츠 루트 아래에 게임 오브젝트를 하나 만들고 루트에 `CCKWasmProjectDescriptor`를 추가합니다. 그런 다음 게임 오브젝트에 `HelloWorld` 스크립트를 연결하거나 프로젝트 디스크립터의 `includedScripts`에 등록합니다.

## 코드 [#code]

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

소스 파일 경로는 `examples/01_HelloWorld.cs`입니다.

## 실행 결과 확인 [#what-to-look-for]

콘텐츠가 로드되면 콘솔에 `HelloWorld: script started.`가 먼저 표시되고, 그 뒤에는 `logEveryNFrames` 프레임마다 로그가 한 줄씩 남습니다. 기본값이 60이므로 60 fps에서는 약 1초에 한 번 기록되며, 반복 기록을 끄려면 이 값을 `0` 이하로 설정합니다. 다른 곳으로 텔레포트하거나 월드가 언로드되는 등 스크립트 인스턴스가 해제될 때는 `HelloWorld: script stopped.`가 표시됩니다.

## 코드 해설 [#walkthrough]

`public int logEveryNFrames = 60;`은 공개 필드이므로 기본적으로 직렬화되며 Unity Inspector에서 값을 바꿀 수 있습니다.

`[WasmSerialized] private int frames;`는 비공개 필드이므로 이 특성을 붙여야 직렬화됩니다. 빌드할 때 필드 값이 모듈에 저장되므로 콘텐츠를 다시 로드하면 그 값부터 프레임 수를 셉니다.

`Debug.Log`는 게임의 `DebugLinks`에 직접 구현한 바인딩으로, CVR 로그에 메시지를 남깁니다. 바인딩으로 제공되는 읽기 전용 속성인 `Time.time`은 씬을 로드한 뒤 흐른 시간을 초 단위로 반환합니다.

## 권한 모델 [#permission-model]

`Debug.Log`는 접근 검사를 거치지 않으며 `Time.time`은 소유자와 대상에 관계없이 검사를 통과하므로, `HelloWorld`는 월드와 프롭 모두에서 동작합니다. 현재 아바타 스크립트에 적용되는 접근 조건은 [아바타 컨텍스트](avatar/index.md)에 나와 있습니다.

## 추가 실습 [#things-to-try]

예제가 동작하면 Inspector에서 `logEveryNFrames` 값을 바꾼 뒤 다시 빌드해 변경 사항이 반영되는지 확인합니다. `void OnEnable() => Debug.Log("Enabled");`와 `void OnDisable() => Debug.Log("Disabled");`를 추가하면 스크립트가 활성화되고 비활성화되는 시점도 로그로 확인할 수 있습니다. 그다음 `logEveryNFrames`에 `[NonWasmSerialized]`를 붙이면 Inspector에서 값을 바꿔도 런타임에 반영되지 않습니다.

예제에 더할 수 있는 Unity 이벤트는 [이벤트](../events.md)에 나와 있으며, 직렬화 특성의 적용 규칙은 [직렬화](../serialization.md)에서 다룹니다.
