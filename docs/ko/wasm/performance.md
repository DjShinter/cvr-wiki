---
title: 성능
description: "VM 경계를 넘는 호출을 줄이고, 읽은 값을 캐싱하고, 매 프레임 메모리를 할당하지 않도록 CVR WASM 스크립트를 작성하세요."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR WASM 스크립트에서 시간이 가장 많이 드는 부분은 게스트와 호스트 사이를 오가는 호출입니다. Unity나 CVR을 호출할 때마다 바인더에서 마샬링을 하기 때문입니다. 게스트에서 하는 연산(`Mathf`, `Vector3`, 게스트 내부 컬렉션에 대한 LINQ)은 그보다 비용이 적게 듭니다. 호스트에서 가져온 값은 캐싱하고, 여러 값을 한꺼번에 처리하는 API가 있으면 사용하세요. 매 프레임 실행되는 코드에서는 메모리 할당을 피하세요.

## 게스트와 호스트 사이의 호출 비용

스크립트에서 Unity나 CVR API를 호출하면 대략 다음 과정을 거칩니다.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

호스트를 한 번 오갈 때마다 이 비용이 들며, 소요 시간은 전부 VM의 연산 한도에 포함됩니다. 프롭과 아바타는 호출당 최대 50 ms, 초당 50 ms입니다. 월드는 호출당 최대 200 ms, 초당 200 ms입니다. 스크립트가 예산이 충전되는 속도보다 빨리 사용하면 연산 예산이 바닥나고, 이후에는 호출당 최소 연산 시간인 2 ms 또는 10 ms만 쓸 수 있습니다. 자세한 내용은 [제한](limits.md#compute-budget)을 보세요.

## 가져온 값 캐싱하기

속성값이 필요할 때마다 호스트에서 읽으면 매번 호스트를 왕복해야 합니다. 한 번 읽어 지역 변수에 담고 다시 사용하세요.

### 매번 조회하는 코드

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 조회 결과를 재사용하는 코드

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

값이 유효한 동안은 가능한 한 오래 캐시에 보관하세요.

| 범위 | 캐싱할 대상 |
|-------|---------------|
| Start에서 한 번 | 스크립트가 소유한 컴포넌트 레퍼런스(`Rigidbody`, `Animator`, `TextMeshProUGUI`), 스크립트가 속한 루트의 `transform`, 초기 위치. |
| 이벤트마다 한 번 | 그 이벤트의 핸들러에서만 쓰는 임시 참조(콜라이더의 `gameObject`, 플레이어의 아바타 핸들). |
| Update에서 피할 조회 | `GameObject.Find` 같은 검색을 매 프레임 실행하는 경우. |

## 일괄 처리 API 사용하기

필요한 데이터를 한 호출에 담으면 스칼라 값마다 VM 경계를 넘는 것보다 비용이 적게 듭니다.

| 개별 호출 | 일괄 처리 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `Material.SetFloat` / `SetColor` / `SetVector` 반복 호출 | `MaterialPropertyBlock`을 한 번 만들고 `Renderer.SetPropertyBlock`으로 한 번에 적용합니다. |
| 큰 배열의 요소를 하나씩 읽거나 쓰기 | `Span<T>`를 넘겨 `ReadBlock` / `WriteBlock`을 한 번 호출합니다. |
| `a.position.x`, `a.position.y`, `a.position.z` | `a.position`을 한 번 읽어 지역 변수 `Vector3`에 담습니다. |

스칼라 속성을 하나씩 읽기 전에 [API 레퍼런스](/wasm/api/)에서 일괄 처리 API가 있는지 확인하세요.

## 연산을 게스트에서 처리하기

수학 연산, 문자열 조작, 정렬, 파싱, 게스트 내부 컬렉션에 대한 LINQ 등 순수 C#으로 수행하는 작업은 호스트 호출 없이 WASM 모듈 안에서 처리되며, AOT 컴파일된 .NET만큼 빠릅니다. 필요한 값은 한 번만 읽고 게스트에서 처리한 뒤 결과를 한 번에 쓰세요.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

좌표 성분마다 호스트를 호출하는 아래 코드와 비교해 보세요.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 프레임마다 발생하는 메모리 할당 줄이기

`new T[]`, `string` 보간, LINQ의 `.ToArray()`는 실행할 때마다 메모리를 할당합니다. 가비지 컬렉터는 게스트의 단일 스레드에서 실행됩니다. 회수할 메모리가 많으면 호출 중에 에포크 시간 제한에 걸릴 수 있습니다.

### `Update` / `FixedUpdate`에서 피할 메모리 할당

| 코드 | 비용 |
|------|------|
| `$"{a} / {b}"` | 문자열 보간 시 메모리를 할당합니다. HUD는 약 10 Hz로 갱신하세요. [04: 레이싱 시스템](examples/04-racing-system.md)을 참고하세요. |
| `list.ToArray()` / `list.ToList()` | 메모리를 할당합니다. |
| 참조 타입의 `new` | 메모리를 할당합니다. 값 타입인 구조체를 우선 사용하세요. |
| 지역 변수를 캡처하는 클로저(`() => localVar`) | 클로저 인스턴스를 할당합니다. |

매 프레임 임시 작업 공간이 필요하면 버퍼를 한 번 할당해 비헤이비어에 보관하세요.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 필요한 이벤트만 구독하기

빌드 과정에서 이벤트 메서드 이름을 찾아 각각의 비트 플래그를 설정합니다. 비트가 켜져 있으면 호스트가 해당 이벤트를 VM에 전달합니다. 트리거와 무관한 비헤이비어에 `OnPlayerTriggerEnter(Player)`를 정의해 두면 콘텐츠 루트 안의 어느 트리거든 플레이어가 진입할 때마다 이벤트 전달 비용이 듭니다. 본문이 비어 있거나 예전 코드에서 남은 이벤트 메서드도 실행 중에는 비용이 드니, 사용하지 않는 메서드는 삭제하세요.

## 알맞은 단계에서 값 읽기

| 단계 | 용도 |
|-------|---------|
| `PostLateUpdate` | Avatar IK와 Network IK가 적용된 뒤 플레이어의 최종 자세를 읽습니다. `Update`나 `LateUpdate`에서 읽으면 아직 최종 자세가 아닙니다. |
| `FixedUpdate` | 물리 시뮬레이션에 맞춰 실행할 작업에 사용합니다. CVR에서는 `Time.fixedDeltaTime`이 디스플레이 주사율(30 Hz에서 144 Hz)에 따라 달라지므로 50 Hz로 가정하지 마세요. |
| `Update` | 화면 표시 갱신, 입력 처리, 물리와 관계없는 반응 처리에 사용합니다. |

예를 들어 60 Hz에서 간단한 `Update` 비헤이비어 20개가 각각 호스트를 두 번 호출하면 초당 2400회로, 충분히 감당할 수 있습니다. `Update` 비헤이비어 200개가 각각 20번씩 호출하면 초당 240 000회가 되어 성능 차이를 측정할 수 있습니다.

## 프로파일링

아직 게스트용 프로파일러가 없으므로 다른 방법으로 시간을 재야 합니다. 코드 블록의 시작과 끝에서 `Time.realtimeSinceStartup`을 읽으면 읽기마다 호스트를 한 번 호출합니다. 측정 대상에 비하면 호출 비용은 거의 무시할 수 있습니다. `System.Diagnostics.Stopwatch`는 WASI 시계(`WasmStubs`에 정의된 `clock_time_get`)를 읽으므로 게스트 안에서도 한 번의 호출 내에서 경과 시간을 잴 수 있습니다. `Debug.Log`도 호스트 호출이므로 프로파일링 중에는 로그를 많이 남기지 마세요.

## CVR 팀이 권장하는 예제

CVR 팀은 다음과 같은 호출 방식을 권장합니다.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

속성을 개별적으로 읽고 쓰면 호스트를 여섯 번 이상 호출할 작업을 네 번으로 줄일 수 있고, 코드도 읽기 쉬워집니다.

## 관련 문서

[제한](limits.md)에서는 연산 한도와 한도에 걸리는 조건을 설명합니다. [런타임 생명 주기](runtime-lifecycle.md)에서는 이벤트가 어디서 전달되는지, [이벤트](events.md)에서는 단계 후속 이벤트와 실행 순서를 확인할 수 있습니다.
