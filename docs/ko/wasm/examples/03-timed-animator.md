---
title: "03: 시간 기반 애니메이션"
description: 트랜스폼을 지정한 축을 따라 왕복시키고, 실행 중에 공개 메서드로 움직임을 조절하는 예제입니다.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

이 스크립트는 시작 위치를 중심으로 `Transform`의 위치를 사인파에 따라 바꾸므로, 공중에 떠 있는 픽업이나 위아래로 움직이는 발판처럼 제자리에서 반복하는 움직임에 적합합니다. 진폭, 주파수, 축은 공개 필드이며, `Play`, `Stop`, `SetAmplitude`, `SetFrequency`는 `[ExternallyVisible]` 메서드여서 UI 버튼이나 트리거에 연결하거나 다른 스크립트에서 호출할 수 있습니다. 위치 값을 바꾸려면 대상이 스크립트와 같은 콘텐츠(범위 `Self`)에 속해야 합니다.

## 씬 설정 [#scene-setup]

게임 오브젝트에 `TimedAnimator` 스크립트를 연결하고 콘텐츠 루트에 `CCKWasmProjectDescriptor`를 추가합니다. `Target` 필드를 비워 두면 스크립트가 붙은 오브젝트의 트랜스폼이 기본 대상으로 사용되며, 대상을 직접 지정할 때는 콘텐츠 루트 아래에 있는 자식 오브젝트의 Transform을 연결합니다.

## 코드 [#code]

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

`cachedAxis` 필드에 정규화한 축을 보관하면 매 프레임 `sqrt` 계산이 필요한 `axis.normalized`를 다시 평가할 필요가 없습니다. `axis`는 Inspector에서 조정할 수 있도록 공개 필드로 두지만, 바꾼 값은 다음 `Play()` 호출 때 비로소 반영됩니다.

소스는 `examples/03_TimedAnimator.cs` 파일에 있습니다.

## 권한 모델 [#permission-model]

| 호출 | 소유자 | 범위 |
| --- | --- | --- |
| `Transform.localPosition`(읽기) | 제한 없음 | `Self` 및 외부 콘텐츠 허용 |
| `Transform.localPosition`(쓰기) | 제한 없음 | `Self`에 한정 |
| `Time.time` | 제한 없음 | 제한 없음 |

`Mathf.Sin`과 `Vector3.normalized`는 게스트에서 일반 C# 코드로 실행되므로 호스트를 호출하지 않습니다. 다른 프롭이나 플레이어처럼 외부 콘텐츠에 속한 트랜스폼을 `Target`으로 끌어다 놓으면 스크립트가 처음으로 위치 값을 대입할 때 `WasmAccessDeniedException`이 발생합니다. 위치를 바꿀 때 `Self` 범위가 필요한 이유는 [권한](../permissions.md)에 나와 있습니다.

## `originLocalPosition`의 역할 [#why-store-originlocalposition]

시작 위치를 따로 저장하지 않으면 오브젝트는 로컬 좌표계의 `(0,0,0)`을 중심으로 왕복합니다. 첫 `Start` 호출에서 시작 위치를 기록해 두면 에디터에서 배치한 위치를 움직임의 중심으로 유지할 수 있으며, `[WasmSerialized]`를 붙이면 비공개 필드에 담긴 위치도 직렬화된 상태에 포함됩니다. 비공개 필드에 이 특성이 필요한 이유는 [직렬화](../serialization.md)에서 설명합니다.

## 추가 실습 [#things-to-try]

대각선으로 움직이게 하려면 `axis`에 `new Vector3(1f, 0f, 1f)`를 지정하고, 위치 이동 대신 왕복 회전을 적용하려면 `target.localPosition`에 값을 쓰는 부분을 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`로 바꿉니다. `[Range(0.1f, 5f)]`를 `frequencyHz`에 붙이면 Inspector에 슬라이더가 나타납니다. 이 특성은 에디터 전용이므로 런타임 동작에는 영향을 주지 않으며, 실행 중 진폭을 조정하려면 `SetAmplitude(float)`를 UI 슬라이더에 연결합니다.
