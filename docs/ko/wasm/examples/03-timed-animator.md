---
title: "03: 시간 기반 애니메이션"
description: 설정한 축을 따라 트랜스폼을 왕복시키고, 공개 메서드로 런타임에 움직임을 제어합니다.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

이 스크립트는 `Transform`을 시작 위치 기준으로 사인파를 따라 왕복시킵니다. 공중에 떠 있는 픽업이나 위아래로 움직이는 발판처럼 반복 동작을 만들 때 쓰세요. 진폭, 주파수, 축은 공개 필드이며, `Play`, `Stop`, `SetAmplitude`, `SetFrequency`는 `[ExternallyVisible]` 메서드입니다. UI 버튼이나 트리거에 연결하거나 다른 스크립트에서 호출할 수 있습니다. 위치를 바꾸려면 대상이 스크립트와 같은 콘텐츠(범위 `Self`) 안에 있어야 합니다.

## 씬 설정

GameObject에 `TimedAnimator` 스크립트를 붙이고 콘텐츠 루트에 `CCKWasmProjectDescriptor`를 추가하세요. `Target` 필드를 비워 두면 스크립트가 붙은 GameObject의 트랜스폼을 사용합니다. 다른 오브젝트를 움직이려면 콘텐츠 루트 아래에 있는 자식 오브젝트의 Transform을 연결하세요.

## 코드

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

`cachedAxis` 필드에 정규화된 축을 저장하면 매 프레임 `sqrt`를 계산하는 `axis.normalized` 호출을 피할 수 있습니다. `axis`는 Inspector에서 조정할 수 있도록 공개 필드로 두며, 변경 사항은 다음 `Play()` 호출 때 적용됩니다.

소스 파일은 `examples/03_TimedAnimator.cs`입니다.

## 권한 모델

| 호출 | 소유자 | 범위 |
| --- | --- | --- |
| `Transform.localPosition`(읽기) | 제한 없음 | `Self` 또는 외부 콘텐츠 |
| `Transform.localPosition`(쓰기) | 제한 없음 | `Self`만 가능 |
| `Time.time` | 제한 없음 | 제한 없음 |

`Mathf.Sin`과 `Vector3.normalized`는 게스트의 C# 코드에서 실행되며 호스트를 호출하지 않습니다. 다른 프롭이나 플레이어처럼 외부 콘텐츠의 트랜스폼을 `Target`에 끌어다 놓으면 처음 위치 값을 대입할 때 `WasmAccessDeniedException`이 발생합니다. 쓰기에 `Self` 범위가 필요한 이유는 [권한](../permissions.md)에서 확인할 수 있습니다.

## `originLocalPosition`을 저장하는 이유

시작 위치를 저장하지 않으면 오브젝트는 로컬 좌표계의 `(0,0,0)`을 중심으로 왕복합니다. 처음 `Start`가 실행될 때 위치를 저장해 두면 에디터에서 배치한 위치를 중심으로 움직입니다. `[WasmSerialized]`는 비공개 필드도 직렬화된 상태에 포함시킵니다. 비공개 필드에 이 특성이 필요한 이유는 [직렬화](../serialization.md)에서 확인할 수 있습니다.

## 더 해보기

대각선으로 움직이게 하려면 `axis`를 `new Vector3(1f, 0f, 1f)`로 설정하세요. `target.localPosition`에 쓰는 코드를 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`로 바꾸면 왕복 회전시킬 수 있습니다. `[Range(0.1f, 5f)]`를 `frequencyHz`에 붙이면 Inspector에 슬라이더가 표시됩니다. 이 특성은 에디터에서만 적용됩니다. 실행 중 움직임을 조정하려면 `SetAmplitude(float)`를 UI 슬라이더에 연결하세요.
