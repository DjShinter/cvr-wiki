---
title: 제한
description: "ChilloutVR WASM의 실행 시간, 메모리, 저장 용량, 대역폭 한도와 초과 시 동작, 값이 제한되거나 거부되는 Unity 호출입니다."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

모든 스크립트에는 코드 호출마다 쓸 수 있는 실행 시간이 정해져 있으며, 위험성이 비교적 높은 Unity 호출에는 가드가 적용됩니다. 저장 용량은 월드별로, 네트워크 전송량은 콘텐츠별로 제한됩니다. 각 한도의 수치와 초과 시 나타나는 현상, 한도를 지키는 방법을 알아봅니다.

## 연산 한도 [#compute-budget]

로드된 콘텐츠의 각 복사본(월드, 소환된 각 프롭, 각 아바타)에 실행 시간 예산이 주어지며, 해당 콘텐츠의 모든 비헤이비어가 이를 공유합니다. `Update`, 물리 콜백, 플레이어 이벤트, 메시지 수신 등 스크립트를 호출할 때마다 예산을 사용합니다. 호출에서 시간을 계산할 때는 코드에 진입한 시점부터 반환할 때까지 실제로 흐른 시간을 재며, 스크립트가 Unity와 CVR을 호출하는 데 걸린 시간도 포함합니다.

| 설정 | 월드 | 프롭 또는 아바타 |
| --- | --- | --- |
| 예산 최대 용량 | 10000 ms | 500 ms |
| 보충 속도 | 초당 200 ms | 초당 50 ms |
| 호출당 최소 실행 시간 | 10 ms | 2 ms |
| 호출당 최대 실행 시간 | 200 ms | 50 ms |

호출할 때마다 직전 호출 이후 경과한 시간에 비례해 최대 용량까지 예산을 보충합니다. 잔량만큼 실행할 수 있지만 호출당 최소 시간은 보장되며 최대 시간을 넘길 수는 없습니다. 호출이 끝나면 사용한 시간을 예산에서 차감합니다. 실제로 월드 스크립트는 현실 시간 1초당 약 200 ms(20 %), 프롭이나 아바타 스크립트는 약 50 ms(5 %)를 연산에 쓸 수 있습니다. 그보다 많이 쓰면 예산이 바닥나 이후 호출에는 최소 시간만 배정됩니다.

첫 프레임에는 예외가 적용됩니다. 콘텐츠의 첫 물리 프레임이 실행되기 전까지 호출당 상한 없이 예산 전체를 사용할 수 있으므로, 비헤이비어 생성과 필드 값 복원, 처음 발생하는 이벤트 처리에는 월드에서 최대 10초, 프롭이나 아바타에서 최대 0.5초를 쓸 수 있습니다.

### 실행 시간 초과 시 동작 [#what-a-call-that-runs-over-does]

게임은 진행 중인 호출을 즉시 중단하고 로그에 `TrapException`을 남깁니다. 이후 동작은 중단된 시점에 따라 다릅니다.

| 시점 | 동작 |
| --- | --- |
| 비헤이비어를 생성하고 저장된 필드 값을 복원하는 중 | 로그에 `WasmVM threw a trap exception:`과 원인이 표시됩니다. 콘텐츠의 스크립트가 중단 상태로 표시되고 해당 콘텐츠의 모든 비헤이비어에 이벤트 전달이 중지됩니다. |
| 이후 발생하는 이벤트 중 | 로그에 `TrapException`이 표시됩니다. 게임은 계속 콘텐츠를 호출하지만 코드 실행 도중 중단된 모듈은 복구되지 않습니다. 이후 해당 콘텐츠를 호출할 때마다 즉시 다시 `TrapException`이 발생하므로 콘텐츠를 다시 로드하기 전까지 모든 스크립트가 실행되지 않습니다. 중단된 호출에서 갱신하던 내용은 미완성 상태로 남습니다. |

스크립트에서 처리하지 않은 예외는 동작이 다릅니다. 게임은 이벤트가 끝날 때 예외를 잡아 로그에 남기고 계속 실행합니다([컴파일러 오류와 디버깅](errors-and-debugging.md#exceptions-in-your-script) 참고). 콘텐츠의 스크립트를 의도적으로 중단하려면 `CVRUtils.CrashVM()`을 호출합니다. 이 메서드가 속한 타입은 `CVR` 네임스페이스에 있습니다. 로그에 `Purposely crashing the WasmVM.`이 표시되고 해당 콘텐츠의 비헤이비어에는 더 이상 이벤트가 전달되지 않습니다. `CVRUtils`는 WASM 빌드에만 있고 Unity가 스크립트를 컴파일할 때 참조하는 CCK의 API에는 없으므로, 호출을 `#if CVR_SCRIPTING_ENVIRONMENT` 안에 둡니다.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### 물리 처리 주기 [#physics-rate]

`FixedUpdate`는 Unity의 일반적인 초당 50회 물리 스텝 주기로 실행되지 않습니다. 게임은 VR에서는 헤드셋 주사율, 데스크톱에서는 프레임 레이트 제한(제한이 없으면 144)에 맞춰 `Time.fixedDeltaTime`을 설정합니다. 물리 스텝은 초당 30회에서 144회 사이이며 프레임 처리 시간이 길어지면 실행 빈도를 단계적으로 낮춥니다. 플레이어마다 값이 다르고 게임 실행 중에도 바뀔 수 있으므로, 특정 값을 가정하지 않고 `Time.fixedDeltaTime`을 읽습니다.

## 스레드와 메모리 [#threads-and-memory]

스크립트는 단일 스레드에서 실행됩니다. 작업용 스레드가 없고 `async` 코드도 같은 스레드에서 계속 실행되므로 `await`를 사용해도 작업을 병렬로 처리할 수 없습니다.

게임 자체에서 스크립트의 메모리 한도를 별도로 정하지는 않습니다. 스크립트에서 한 번 할당한 메모리는 가비지 컬렉터가 스크립트 내부에서 해제하더라도 콘텐츠가 로드된 동안에는 반환되지 않습니다. 따라서 큰 배열을 한 번 할당하면 해당 세션 내내 그만큼의 메모리를 차지합니다.

## 가드 [#guards]

게임은 게임 자체나 다른 콘텐츠에 악영향을 줄 수 있는 일부 Unity 호출의 인수를 검사합니다. 호출이 거부되면 스크립트에서 아래 메시지와 함께 예외가 발생합니다. 로그에는 `InvalidOperationException`으로 표시되며, 예외를 처리하는 방법은 [스크립트의 예외](errors-and-debugging.md#exceptions-in-your-script)에 나와 있습니다. 값을 일정 범위로 제한하는 경우에는 오류 없이 값이 바뀝니다. 이 호출들은 대부분 월드에서만 사용할 수 있습니다.

| 호출 | 제한 | 거부 시 메시지 |
| --- | --- | --- |
| 텍스처와 렌더 텍스처 생성 | 가로와 세로 각각 최대 16384픽셀, 텍스처당 최대 1 GiB | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` 또는 `RenderTexture size is too large: ...` |
| `createUninitialized: true`로 텍스처 생성 | 거부 | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | `Shader.PropertyToID`가 반환한 ID 중 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 하나로 시작하는 경우만 허용 | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| `Physics.gravity` 또는 `Physics2D.gravity` 설정 | 크기가 1000 이하인 유한한 값 | `Physics.gravity magnitude is capped at 1000.`(또는 `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, NavMesh 영역 비용, `NavMesh.avoidancePredictionTime` | 유한한 값이어야 합니다. 그림자 거리는 0~10000, 분할 값은 0~1, 예측 시간은 0~60 범위로 제한합니다. | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | 레이어 또는 영역 인덱스 0~31 | `Layer index must be 0..31.` 또는 `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | 해당 월드의 스크립트에서 생성한 에이전트 설정만 허용 | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | 마스크에서 13~15번 레이어를 항상 제거 | 메시지 없이 값을 변경합니다. |
| `AudioClip.Create` | 채널 1~8개, 샘플 레이트 1000~192000 Hz, 최소 샘플 1개, 샘플 수와 채널 수의 곱은 최대 48,000,000 | `AudioClip.Create: invalid length/channels/frequency.` 또는 `AudioClip.Create: clip is too large to be created at runtime.` |

스크립트에서 `AddComponent`로 추가한 AudioSource의 출력은 게임의 월드 효과음 믹서를 거칩니다. `AudioSource.PlayClipAtPoint`는 월드 스크립트에서 호출하면 월드 오디오로, 그 외에서는 프롭 오디오로 처리됩니다.

월드를 언로드하면 게임은 월드 스크립트가 변경한 전역 설정을 복구합니다. `Time.timeScale`은 1로, 중력은 `(0, -9.81, 0)`으로, 2D 레이어 충돌 마스크와 그림자 설정은 기본값으로 되돌립니다. 스크립트에서 설정한 전역 셰이더 속성은 초기화하고, 유지하고 있던 임시 렌더 텍스처를 해제하며, 생성한 NavMesh 데이터, 링크, 에이전트 설정을 제거합니다.

## 파일 저장소 [#file-storage]

전체 API는 [파일 저장소](file-storage.md)에 나와 있습니다.

| 제한 항목 | 값 |
| --- | --- |
| 할당량 | 플레이어가 권한 페이지에서 선택한 용량입니다. 요청의 기본값을 받아들였다면 4 MB, 응답하지 않았다면 0입니다. 저장된 파일마다 데이터 용량에 129바이트와 파일 이름의 용량을 더해 계산합니다. 쓰기 작업이 할당량을 초과하면 예외가 발생하고 아무것도 기록되지 않습니다. |
| 파일 개수 | 게임 자체의 인덱스 파일을 포함해 월드당 1000개 |
| 파일 이름 | 최대 100자이며, Windows 파일 이름에 사용할 수 없는 문자를 제외한 ASCII 문자만 허용 |
| 사용 범위 | 플레이어가 File Storage를 허용한 뒤 월드 스크립트에서만 사용할 수 있습니다. 현재 게임 빌드에서는 파일을 만들 때 Read User Files 권한도 필요합니다. |

## 네트워킹 [#networking]

[네트워킹](networking.md)에서는 전송 대기열과 메시지 일괄 처리에 이 수치가 어떻게 적용되는지 설명합니다. 로드된 콘텐츠의 각 복사본에 별도의 전송 한도가 적용됩니다.

| 제한 항목 | 값 | 초과 시 동작 |
| --- | --- | --- |
| 메시지 크기 | 페이로드 8113바이트 | `SendMessage` 호출 시 오류 없이 메시지가 폐기됩니다. |
| 지속 전송 속도 | 초당 8 KB | 메시지가 대기열에서 대기합니다. |
| 순간 전송 한도 | 32 KB | 전송 가능 용량이 보충될 때까지 메시지가 대기합니다. |
| 대기열 용량 | 256 KB | 새 메시지가 오류 없이 폐기됩니다. |

## 초기 실행 비용 [#startup-cost]

컴퓨터에서 CCK로 처음 빌드할 때 .NET SDK, WASI SDK, CCK WASM 모듈을 CVR 빌드 도구 폴더에 다운로드하여 이후 빌드에서 재사용합니다. 게임도 콘텐츠를 처음 로드할 때 모듈을 컴파일하고 결과를 캐시에 저장합니다. 이후 캐시를 사용해 훨씬 빠르게 로드합니다.

## 한도 내에서 실행하는 방법 [#staying-inside-the-limits]

| 피해야 할 작업 | 이유와 대응 방법 |
| --- | --- |
| 한 이벤트에서 긴 루프 실행 | 프롭과 아바타에서 호출당 절대 상한은 50 ms이며, 예산이 바닥나면 2 ms만 배정됩니다. 작업을 여러 프레임에 나눠 처리합니다. |
| 매 프레임 큰 배열 할당 | 메모리 사용량이 늘어나면 다시 반환되지 않습니다. 한 번만 할당하고 재사용합니다. |
| 비헤이비어마다 매 프레임 여러 차례 Unity 또는 CVR 호출 | 호출할 때마다 게임으로 실행이 넘어가며 비용이 발생합니다. 값은 캐시에 보관하고 작업은 묶어서 처리합니다([성능](performance.md) 참고). |
| 매 프레임 모든 플레이어 폴링 | `OnPlayerJoined`와 `OnPlayerLeft`를 통해 별도의 플레이어 목록을 유지합니다. |
| 매 프레임 상태 전송 | 상태가 바뀔 때만 전송하고, 자주 보내는 메시지는 크기를 줄입니다. |

## 관련 문서 [#related]

[성능](performance.md)에서는 연산 한도 내에서 실행하는 방법을, [런타임 생명 주기](runtime-lifecycle.md)에서는 연산 예산을 사용하는 호출을, [컴파일러 오류와 디버깅](errors-and-debugging.md)에서는 한도에 걸렸을 때 나타나는 로그 줄을 확인할 수 있습니다.
