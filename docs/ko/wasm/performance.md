---
title: 성능
description: "ChilloutVR WASM 성능 향상법: 게임 호출 비용, 캐싱과 일괄 처리, 프레임별 메모리 할당 방지 및 성능 측정."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

스크립트 내부의 순수 C# 코드는 빠르게 실행됩니다. Unity나 CVR을 호출할 때마다 스크립트 외부로 나가는 데 시간이 걸리므로, 성능을 높이려면 가져온 값을 캐시하고 여러 작업을 한 번에 처리하는 호출을 사용하며 매 프레임 실행되는 코드에서 메모리 할당을 피하는 습관을 들이는 것이 좋습니다. 이 모든 실행 시간은 [제한](limits.md#compute-budget)에서 설명하는 연산 한도에 포함됩니다.

## 게임 호출 비용 [#what-a-call-into-the-game-costs]

스크립트는 독립된 샌드박스에서 실행됩니다. Unity나 CVR의 멤버에 접근할 때마다 샌드박스 외부로 나갑니다. `transform.position`과 같은 속성을 읽을 때도 인수를 외부로 복사하고, 게임이 스크립트의 오브젝트 접근 권한을 검사한 뒤 실제 Unity 호출을 실행하고 결과를 다시 복사합니다. `Vector3`, `Quaternion`, `Mathf`를 이용한 연산과 문자열, 자체 데이터의 컬렉션 및 LINQ 처리는 스크립트 내부에서 실행되므로 외부 호출이 필요 없습니다.

프롭과 아바타 스크립트에는 호출당 최대 50 ms, 초당 약 50 ms가 주어지며, 월드 스크립트에는 호출당 최대 200 ms, 초당 약 200 ms가 주어집니다. 스크립트가 보충되는 속도보다 빠르게 연산 예산을 소모하면 예산이 바닥나고, 예산이 다시 보충될 때까지 호출당 2 ms(월드에서는 10 ms)로 제한됩니다.

## 가져온 값의 캐싱 [#cache-what-you-fetched]

게임에서 속성을 사용할 때마다 읽어 오면 매번 호출 비용이 발생합니다. 한 번 읽어서 지역 변수에 저장한 뒤 재사용합니다.

### 반복 조회 예제 [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 조회 결과 재사용 예제 [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

값이 유효한 범위에서 최대한 오래 보관합니다.

| 보관 범위 | 캐싱 대상 |
|-------|---------------|
| `Start`에서 한 번 | 스크립트에서 사용하는 컴포넌트(`Rigidbody`, `Animator`, `TextMeshProUGUI`), 스크립트가 있는 오브젝트의 `transform`, 변하지 않는 값 |
| 이벤트마다 한 번 | 콜라이더의 `gameObject`나 플레이어의 아바타처럼 해당 핸들러에서 여러 번 필요한 값 |
| 프레임마다 피할 조회 | `GameObject.Find`와 `GetComponent` 조회는 한 번만 실행하고 결과를 보관합니다. |

캐시한 Unity 오브젝트는 보관 중에도 파괴될 수 있습니다. 사용하기 전에 `== null`(또는 `IsDestroyed()`)로 검사하고, 플레이어가 데스크톱과 VR 사이를 전환할 때의 `Camera.main`처럼 바뀔 수 있는 값은 갱신합니다.

## 일괄 처리 호출 활용 [#use-calls-that-do-more-at-once]

필요한 데이터를 한 번에 전달하면 여러 차례 따로 호출할 때보다 비용이 적게 듭니다.

| 개별 호출 | 일괄 처리 방식 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | `a.position`을 한 번 읽어 `Vector3` 타입의 지역 변수에 저장합니다. |
| 루프에서 `mesh.vertices[i]` 변경(`mesh.vertices`를 읽을 때마다 배열 전체가 복사됨) | 자체 `Vector3[]` 또는 `List<Vector3>`를 보관하고 스크립트에서 수정한 뒤 `mesh.SetVertices(...)`에 한 번만 전달합니다. |
| 여러 렌더러에서 `renderer.material.SetFloat(...)` 호출(`.material`에 접근할 때마다 머티리얼이 복사됨) | `MaterialPropertyBlock`을 보관하고 값을 설정한 뒤 `renderer.SetPropertyBlock(block)`으로 적용합니다. |

## 스크립트 내부에서의 연산 [#push-the-work-into-your-script]

수학 연산, 문자열 처리, 정렬, 파싱, 자체 컬렉션에 적용하는 LINQ는 모두 스크립트 내부에서 실행됩니다. 필요한 값을 한 번만 읽고 연산을 마친 뒤 결과도 한 번만 씁니다.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

다음 코드는 좌표 성분마다 게임을 다시 호출하므로 비용이 더 듭니다.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 프레임마다 발생하는 메모리 할당 방지 [#keep-allocations-out-of-per-frame-code]

`new T[]`, 문자열 연결이나 보간, LINQ의 `.ToArray()`는 모두 메모리를 할당합니다. 가비지 컬렉터는 스크립트와 같은 단일 스레드에서 실행되므로 한꺼번에 많은 메모리를 회수하면 호출의 시간 제한을 초과할 수 있습니다. 스크립트에서 늘어난 메모리는 콘텐츠가 로드된 상태로 있는 동안 반환되지 않습니다.

| `Update` 또는 `FixedUpdate`의 코드 | 비용 |
|------|------|
| `$"{a} / {b}"` | 문자열을 할당합니다. 텍스트는 매 프레임 대신 초당 몇 차례만 갱신합니다([04: 레이싱 시스템](examples/04-racing-system.md) 참조). |
| `list.ToArray()`, `list.ToList()` | 새 컬렉션을 할당합니다. |
| 클래스의 `new` | 메모리를 할당합니다. 잠깐 사용하는 값은 구조체를 우선 사용합니다. |
| 지역 변수를 캡처하는 람다식(`() => localVar`) | 매번 클로저를 할당합니다. |

매 프레임 필요한 임시 작업 공간은 버퍼를 한 번만 할당해 비헤이비어에 보관합니다. 런타임에 사용하는 상태이므로 `[WasmSerialized]`는 필요 없습니다.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 매 프레임 실행되는 이벤트 [#what-runs-every-frame-anyway]

콘텐츠에 활성화된 비헤이비어가 하나라도 있으면 게임은 매 프레임 `Update`, `PostUpdate`, `LateUpdate`, `PostLateUpdate`를 호출하고 물리 단계마다 `FixedUpdate`, `PostFixedUpdate`를 호출합니다. 각 호출은 해당 메서드의 정의 여부와 관계없이 콘텐츠에 있는 모든 활성 비헤이비어를 거칩니다. 비헤이비어 하나에 드는 비용은 적지만 수백 개가 모이면 비용이 커지므로 할 일이 없는 비헤이비어나 오브젝트는 비활성화하고, 매 프레임 실행할 로직은 소수의 비헤이비어에 모아 둡니다.

다른 이벤트는 이를 정의한 비헤이비어에서만 실행됩니다. 충돌 및 트리거 이벤트(Stay 계열은 접촉 중인 물리 단계마다), 오브젝트를 렌더링하는 카메라마다 실행되는 `OnWillRenderObject`와 `OnRenderObject`, 플레이어 및 프롭 이벤트가 여기에 해당합니다. 내용이 비어 있는 `OnTriggerStay`나 `OnCollisionStay`도 물리 단계마다 호출되므로 사용하지 않는 이벤트 메서드는 삭제합니다.

## 업데이트 단계별 용도 [#sample-at-the-right-phase]

| 단계 | 용도 |
|-------|---------|
| `PostLateUpdate` | 아바타 IK와 네트워크 IK가 적용된 플레이어의 최종 자세를 읽습니다. `Update`와 `LateUpdate`에서는 IK가 적용되기 전의 자세를 읽게 됩니다. |
| `FixedUpdate` | 물리 처리에 사용합니다. 물리 단계의 빈도는 각 플레이어의 주사율에 따라 초당 30~144회로 달라지므로 50 Hz로 가정하지 말고 `Time.fixedDeltaTime`을 사용합니다. |
| `Update` | 화면에 표시되는 요소, 입력 등 물리 이외의 처리에 사용합니다. |

비용의 규모를 가늠해 보면, 간단한 `Update` 비헤이비어 20개가 60 Hz로 실행되면서 각각 게임을 두 번 호출해도 초당 2,400회 호출에 그쳐 충분히 감당할 수 있습니다. `Update` 비헤이비어 200개가 각각 20번씩 호출하면 초당 240,000회에 달하므로 측정할 수 있을 정도로 성능에 영향을 줍니다.

## 성능 측정 [#measuring]

스크립트용 프로파일러가 없으므로 타이머를 사용해 시간을 측정합니다. 코드 블록의 시작과 끝에서 `Time.realtimeSinceStartup`을 읽으면 읽을 때마다 한 번씩 호출 비용이 들지만 측정 대상의 비용에 비하면 미미합니다. `System.Diagnostics.Stopwatch`도 스크립트 내부에서 동작하며 Unity 호출이 필요 없습니다. 측정 중에는 `Debug.Log`를 자주 사용하지 않습니다. 로그 한 줄마다 호출이 발생하고 게임이 이를 `Player.log`에 기록해야 하기 때문입니다.

`CCKWasmProjectDescriptor`에서 Enable Debugging을 끈 상태로 Build & Test를 실행하고 게임에서 측정합니다. Unity의 CCK 테스트 모드와 Enable Debugging을 켠 빌드는 항상 Debug 모듈을 생성합니다. Debug 모듈은 최적화되지 않고 오류를 보고하기 위해 문장마다 추가 처리를 하므로 실제 업로드하는 모듈보다 느립니다.

## 적용 예제 [#worked-example]

다음은 CVR 개발팀이 직접 안내한 패턴입니다.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

이 방식은 `transform.position = Camera.current.transform.position;`을 실행한 뒤 `rotation`에도 같은 방식으로 값을 대입하는 단순한 코드의 호출 10회를 6회로 줄여 주고, 로직도 읽기 쉬워집니다.

## 관련 문서 [#related]

[제한](limits.md)에서는 연산 한도와 호출이 제한 시간을 초과했을 때의 동작을, [런타임 생명 주기](runtime-lifecycle.md)에서는 각 이벤트가 실행되는 시점을, [이벤트](events.md)에서는 단계 후속 이벤트와 실행 순서를 설명합니다.
