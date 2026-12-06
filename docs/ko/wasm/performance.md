---
title: 성능
description: "VM 경계를 넘는 호출을 줄이고 가져온 값을 재사용하며, 프레임마다 일어나는 메모리 할당을 피하는 CVR WASM 스크립트 작성 방법입니다."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

게스트에서 Unity나 CVR을 호출할 때마다 바인더가 마샬링을 하므로, CVR WASM 스크립트의 성능 저하는 대부분 게스트와 호스트 사이를 오가는 호출에서 비롯됩니다. 이에 비해 게스트 안에서 처리하는 연산(`Mathf`, `Vector3`, 게스트 내부 컬렉션에 적용하는 LINQ)은 비용이 적게 듭니다. 호스트에서 읽은 값은 캐시에 두고, 일괄 처리 API가 있으면 활용하며, 매 프레임 실행되는 코드에서는 메모리 할당을 피합니다.

## 게스트와 호스트 간 호출 비용 [#the-interop-cost-model]

스크립트가 Unity나 CVR API를 호출할 때 대체로 아래와 같은 경로로 인수와 결과를 주고받습니다.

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

게스트와 호스트를 한 번 왕복하는 데 걸리는 시간은 모두 VM의 연산 한도에 반영됩니다. 프롭과 아바타의 한도는 호출당 50 ms, 초당 50 ms이며, 월드의 한도는 호출당 200 ms, 초당 200 ms입니다. 스크립트가 보충되는 속도보다 빠르게 연산 예산을 소모해 예산이 바닥나면, 그때부터는 호출당 최저 한도인 2 ms 또는 10 ms만 쓸 수 있습니다. 연산 예산이 보충되는 방식과 한도는 [제한](limits.md#compute-budget)에서 설명합니다.

## 호스트에서 가져온 값의 캐싱 [#cache-what-you-fetched]

속성값을 쓸 때마다 호스트에서 다시 읽으면 그만큼 왕복 호출이 늘어나므로, 한 번 읽은 값을 지역 변수에 담아 재사용합니다.

### 반복 조회 예제 [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 조회 결과 재사용 예제 [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

값을 재사용해도 되는 범위 안에서 최대한 오래 보관합니다.

| 보관 범위 | 캐싱 대상 |
|-------|---------------|
| Start에서 한 번 | 스크립트가 소유한 컴포넌트 참조(`Rigidbody`, `Animator`, `TextMeshProUGUI`), 스크립트가 속한 루트의 `transform`, 초기 위치 |
| 이벤트마다 한 번 | 해당 이벤트의 핸들러에서만 쓰는 임시 참조(콜라이더의 `gameObject`, 플레이어의 아바타 핸들) |
| Update에서 피할 조회 | `GameObject.Find`와 같은 검색은 프레임마다 반복하지 않습니다. |

## 일괄 처리 API 활용 [#use-batched-apis]

필요한 데이터를 한 번의 호출로 넘기면 스칼라 값마다 따로 호출할 때보다 VM 경계를 넘는 횟수가 줄어 비용이 적게 듭니다.

| 개별 호출 | 일괄 처리 방식 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `Material.SetFloat` / `SetColor` / `SetVector`를 여러 번 호출 | `MaterialPropertyBlock` 하나에 값을 모은 뒤 `Renderer.SetPropertyBlock`을 한 번 호출해 적용합니다. |
| 큰 배열을 요소 단위로 읽거나 쓰는 호출 | `Span<T>`를 전달해 `ReadBlock` / `WriteBlock` 한 번으로 처리합니다. |
| `a.position.x`, `a.position.y`, `a.position.z` | `a.position`을 한 번 읽어 `Vector3` 타입의 지역 변수에 저장합니다. |

스칼라 속성을 하나씩 읽기 전에 [API 레퍼런스](/wasm/api/)에서 같은 작업을 일괄 처리할 수 있는지 확인합니다.

## 게스트 내부 연산 [#push-computation-into-the-guest]

수학 연산, 문자열 조작, 정렬, 파싱, 게스트 내부 컬렉션에 적용하는 LINQ처럼 순수 C#으로 처리하는 작업은 호스트를 호출하지 않고 전부 WASM 모듈 안에서 실행되므로 AOT 컴파일된 .NET만큼 빠릅니다. 연산에 필요한 값만 한 번 읽어 게스트에서 처리한 뒤 결과도 한 번에 씁니다.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

아래 코드는 이와 달리 좌표 성분을 처리할 때마다 호스트를 호출합니다.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 프레임마다 발생하는 메모리 할당 [#watch-per-frame-allocations]

`new T[]`로 배열을 만들거나 `string`을 보간하거나 LINQ의 `.ToArray()`를 호출하면 매번 메모리를 할당합니다. 가비지 컬렉터가 게스트의 단일 스레드에서 실행되므로 한꺼번에 많은 메모리를 회수하면 실행 중인 호출이 에포크 시간 제한에 걸릴 수 있습니다.

### `Update` / `FixedUpdate`에서 피할 메모리 할당 [#allocation-offenders-to-avoid-in-update--fixedupdate]

| 코드 | 비용 |
|------|------|
| `$"{a} / {b}"` | 문자열을 보간할 때 메모리를 할당하므로, [04: 레이싱 시스템](examples/04-racing-system.md)처럼 HUD 갱신 빈도를 약 10 Hz로 제한합니다. |
| `list.ToArray()` / `list.ToList()` | 호출할 때마다 메모리를 할당합니다. |
| 참조 타입의 `new` | 인스턴스를 만들 때 메모리를 할당하므로 값 타입인 구조체를 우선 사용합니다. |
| 지역 변수를 캡처하는 클로저(`() => localVar`) | 클로저 인스턴스에 메모리를 할당합니다. |

프레임마다 쓸 임시 작업 공간은 버퍼를 한 번만 할당해 비헤이비어에 보관하고 재사용합니다.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 필요한 이벤트의 구독 [#dont-subscribe-what-you-dont-need]

빌드 과정에서 이벤트 메서드 이름을 찾으면 이벤트마다 해당 비트 플래그를 설정하고, 호스트는 플래그가 켜진 이벤트를 VM에 전달합니다. 트리거를 처리할 필요가 없는 비헤이비어라도 `OnPlayerTriggerEnter(Player)`를 정의해 두면 콘텐츠 루트 안의 어느 트리거에든 플레이어가 진입할 때마다 이벤트가 전달되어 비용이 듭니다. 본문을 비워 두거나 이전 코드에서 남은 메서드를 그대로 두어도 런타임 비용은 들기 때문에, 사용하지 않는 이벤트 메서드는 삭제합니다.

## 업데이트 단계별 용도 [#sample-at-the-right-phase]

| 단계 | 용도 |
|-------|---------|
| `PostLateUpdate` | Avatar IK와 Network IK가 모두 적용된 플레이어의 최종 자세를 읽는 단계입니다. 아직 최종 자세가 정해지지 않은 `Update`나 `LateUpdate`에서는 이 값을 읽지 않습니다. |
| `FixedUpdate` | 물리 시뮬레이션에 맞춰 작업을 실행하는 단계입니다. CVR에서는 `Time.fixedDeltaTime`이 디스플레이 주사율(30~144 Hz)에 따라 달라지므로 50 Hz를 전제로 하지 않습니다. |
| `Update` | 화면 표시나 입력을 처리하고, 물리 시뮬레이션과 무관한 변화에 반응하는 단계입니다. |

60 Hz에서 간단한 `Update` 비헤이비어 20개가 각각 호스트를 두 번씩 호출하면 초당 2,400회이므로 성능에 큰 부담이 없습니다. 같은 주기로 `Update` 비헤이비어 200개가 각각 20번씩 호출하면 초당 240,000회에 이르며, 이때는 성능에 미치는 영향을 측정할 수 있습니다.

## 프로파일링 [#profiling]

아직 게스트용 프로파일러가 없으므로 코드 실행 시간을 간접적으로 잽니다. 측정할 구간의 시작과 끝에서 `Time.realtimeSinceStartup`을 읽으면 읽을 때마다 호스트를 한 번 호출하지만, 측정 대상의 실행 시간에 비하면 그 비용은 거의 무시할 수 있습니다. `System.Diagnostics.Stopwatch`는 WASI 시계(`WasmStubs`에 정의된 `clock_time_get`)를 읽으므로 게스트 안에서 한 번의 호출이 실행되는 동안 경과 시간을 잴 수 있습니다. `Debug.Log`도 호스트를 호출하므로 프로파일링 중에는 로그를 자주 남기지 않습니다.

## CVR 팀의 권장 패턴 [#worked-example-official-pattern]

아래 예제는 CVR 팀이 권장하는 방식으로 호스트 호출을 줄입니다.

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

속성을 하나씩 읽고 쓰면 호스트를 여섯 번 이상 호출해야 하지만, 이 방식은 네 번으로 줄일 수 있으며 코드도 읽기 쉽습니다.

## 관련 문서 [#related]

[제한](limits.md)은 연산 한도와 한도에 도달하는 조건을 다루고, [런타임 생명 주기](runtime-lifecycle.md)는 이벤트 전달 지점을 설명합니다. 각 단계가 끝난 뒤의 이벤트와 실행 순서는 [이벤트](events.md)에 정리되어 있습니다.
