---
title: "03: 시간 기반 애니메이션"
description: 트랜스폼을 설정한 축을 따라 왕복시키고 실행 중에 공개 메서드로 움직임을 제어하는 예제입니다.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

이 스크립트는 시작 위치를 중심으로 `Transform`을 사인파에 따라 움직입니다. 공중에 떠 있는 픽업이나 위아래로 움직이는 발판처럼 제자리에서 반복하는 움직임에 사용할 수 있습니다. 진폭, 주파수, 축을 Inspector 필드에서 설정하며, `Play`, `Stop`, `SetAmplitude`, `SetFrequency`는 `[ExternallyVisible]` 메서드이므로 UI 버튼이나 `CVR Interactable`, 다른 스크립트에서 호출할 수 있습니다. 월드와 프롭에서 동작합니다.

## 씬 설정 [#scene-setup]

1. 월드나 프롭의 게임 오브젝트에 `TimedAnimator` 컴포넌트를 추가합니다.
2. 해당 게임 오브젝트를 움직이려면 `Target`을 비워 두고, 다른 대상을 움직이려면 같은 월드나 프롭에 속한 트랜스폼을 끌어다 놓습니다.
3. `Axis`, `Amplitude`(미터), `Frequency Hz`를 설정하고 버튼으로 움직임을 시작하려면 `Auto Start`의 체크를 해제합니다.
4. 필요하면 [02: 클릭 카운터](02-click-counter.md)와 같은 방법으로 버튼의 On Click () 목록에 `Play`와 `Stop`을 연결합니다.

## 코드 [#code]

이 스크립트는 월드와 프롭에서 실행됩니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

[/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs) 파일로도 다운로드할 수 있습니다.

`cachedAxis` 필드에 정규화한 축을 저장하면 매 프레임 축을 다시 정규화할 필요가 없습니다. Inspector에서 조정할 수 있도록 `axis`는 공개 필드로 두지만 변경한 값은 다음 `Play()` 호출 때 반영됩니다.

## `originLocalPosition`의 역할 [#why-store-originlocalposition]

이 필드가 없으면 에디터에서 오브젝트를 배치한 위치가 아닌 로컬 좌표계의 `(0,0,0)`을 중심으로 왕복합니다. `Start`에서 시작 위치를 기록하면 배치한 위치를 중심으로 움직입니다. `[WasmSerialized]`은 빌드 시점의 필드 값이 저장된다는 뜻일 뿐이며, 콘텐츠를 로드할 때마다 스크립트는 새로 시작합니다. 자세한 규칙은 [직렬화](../serialization.md)에서 설명합니다.

## 동작 범위 [#where-it-works]

모든 오브젝트에서 트랜스폼을 읽을 수 있지만 `localPosition`에 값을 쓰려면 오브젝트가 스크립트가 속한 콘텐츠 내부에 있어야 합니다. 월드 스크립트에서는 월드 씬의 오브젝트, 프롭 스크립트에서는 프롭 아래의 오브젝트가 해당합니다. 다른 플레이어의 프롭이나 아바타처럼 다른 콘텐츠에 속한 트랜스폼을 `Target`에 끌어다 놓으면 처음으로 위치 값을 쓸 때 대상이 스크립트가 속한 콘텐츠에 없다는 예외가 발생하고 게임 로그에 오류가 기록됩니다. `Mathf.Sin`과 벡터 연산은 스크립트 내부에서 실행되므로 모든 콘텐츠에서 동작하며 `Time.time`은 월드와 프롭에서 동작합니다. 현재 게임 빌드에서는 아바타에서 `Time.time`과 트랜스폼 호출이 예외를 발생시킵니다([아바타 컨텍스트 예제](avatar/index.md)).

각 클라이언트에서 별도의 스크립트가 실행되므로 플레이어 사이에서 움직임이 동기화되지 않습니다. 각 클라이언트에 콘텐츠가 로드된 시점부터 왕복 운동이 시작되므로 두 플레이어에게 오브젝트의 위치가 서로 다르게 보일 수 있습니다. 월드에서는 대개 문제가 없지만 위치를 일치시켜야 한다면 [네트워킹](../networking.md)으로 공유 값을 보내 사인파의 위상을 제어합니다.

## 동작 테스트 [#test-it]

CCK 빌더에서 Build & Test를 실행하고 오브젝트가 움직이는지 확인합니다. 버튼을 연결했다면 Stop을 눌러 시작 위치로 되돌린 뒤 Play를 눌러 다시 움직이게 합니다.

## 추가 실습 [#things-to-try]

대각선으로 움직이게 하려면 `axis`에 `new Vector3(1f, 0f, 1f)`를 지정하고, 회전하게 하려면 `target.localPosition`에 값을 쓰는 부분을 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`로 바꿉니다. `[Range(0.1f, 5f)]`를 `frequencyHz`에 붙이면 Inspector에 슬라이더가 나타납니다. 이 특성은 에디터에만 영향을 미칩니다. `[Header]`와 `[Tooltip]`도 사용할 수 있지만 현재 CCK 모듈에서는 `[Min]`과 `[TextArea]`를 사용하면 빌드가 실패합니다. `SetAmplitude(float)`를 UI 슬라이더에 연결하면 실행 중에 움직임을 조절할 수 있습니다.
