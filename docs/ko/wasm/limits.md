---
title: 제한
description: CVR WASM 스크립트가 사용할 수 있는 실행 시간, 메모리, 저장 용량, 대역폭과 함께 Unity 호출에 적용되는 제한과 비활성화된 WASM 기능을 설명합니다.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

스크립트를 호출할 때마다 해당 VM의 연산 예산에서 밀리초 단위로 실행 시간을 배정하며, 호출이 그 시간을 넘기면 트랩이 발생합니다. 월드 VM은 최대 10초인 예산에서 호출당 10~200 ms를 배정하고, 프롭과 아바타 VM은 최대 0.5초인 예산에서 호출당 2~50 ms를 배정합니다. 이와 별도로 위험성이 높은 Unity 호출에는 가드 클래스가 제한을 적용합니다. 파일 저장소의 기본 할당량은 월드당 4 MB이며, 네트워크의 지속 전송 한도는 VM당 8 KB/s입니다.

## 연산 한도 [#compute-budget]

호출당 실행 시간은 `WasmScripting.WasmVM`의 `StartEpochTimer`와 `StopEpochTimer`에서 관리합니다. 아래 표의 지역 변수 이름은 CCK에 포함된 클래스에서 확인할 수 있습니다.

각 `WasmVM`은 연산 예산을 밀리초 단위로 관리하며, 호출을 시작하기 전에 직전 호출 이후 실제로 흐른 시간에 비례해 최대 용량까지 보충합니다. 보충한 뒤의 잔량이 호출당 하한보다 적으면 하한을, 상한보다 많으면 상한을 배정하고, 그 사이에서는 잔량을 그대로 배정합니다. 호출에서 돌아오면 실제 실행 시간을 예산에서 뺍니다.

| 설정 | 월드 VM | 프롭 또는 아바타 VM |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 초당 200 ms | 초당 50 ms |
| `minEpochTime`(호출당 하한) | 10 ms | 2 ms |
| `maxEpochTime`(호출당 상한) | 200 ms | 50 ms |

실제 시간 1초를 기준으로 월드 스크립트는 평균 200 ms(20 %), 프롭이나 아바타 스크립트는 50 ms(5 %)를 연산에 쓸 수 있습니다. 보충되는 속도보다 빠르게 예산을 쓰면 잔량이 바닥나 이후 호출에는 하한만큼만 배정됩니다. 첫 프레임이 끝난 뒤에는 한 호출에 상한을 넘겨 배정하지 않으며, 예산이 바닥나도 하한만큼은 배정합니다.

첫 프레임에는 이 상한과 하한에 예외를 둡니다. 첫 `PostFixedUpdate` 이벤트 전달이 끝날 때까지는 남은 예산 전체를 배정하며, 새 VM은 예산이 가득 찬 상태에서 시작합니다. 따라서 초기 설정(`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`)과 첫 프레임의 이벤트 처리에는 월드에서 최대 10초, 프롭과 아바타에서 최대 0.5초를 쓸 수 있습니다. 게스트에 진입한 시점부터 호출이 반환될 때까지 실제로 흐른 시간을 재므로 호스트 바인딩에서 걸린 시간도 예산에서 차감됩니다.

`WasmManager`의 `WasmEpochTimer` 스레드는 배정된 시간만큼 대기한 뒤 `Engine.IncrementEpoch()`를 호출합니다. Store의 실행 기한은 1에포크이므로, 게스트는 다음 에포크 검사에서 트랩을 일으킵니다.

### 트랩 발생 시 동작 [#what-a-trap-does]

초기 설정(`CreateInstance` 또는 `DeserializeInstance`)에서 트랩이 발생하면 VM이 `TrapException`을 잡아 로그에 남기고 `IsCrashed = true`로 설정합니다. 이 상태가 된 VM에는 이후 이벤트가 전달되지 않습니다.

반면 현재 게임 빌드의 `WasmVM`은 이벤트(`Update`, 물리 이벤트, 게임 이벤트, 스크립트 이벤트)를 전달하는 중에 발생한 트랩을 잡지 않습니다. 예외는 Unity 로그에 기록되지만 VM은 이후 이벤트도 계속 받으므로, 스크립트가 매 프레임 한도를 초과하면 트랩도 매 프레임 발생합니다.

VM을 명시적으로 중단하려면 `WasmUtils.CrashVM()`(`WasmUtils_fn_CrashVM_1`)을 호출해 중단 상태로 표시합니다.

### 클라이언트별 FixedUpdate 주기 [#variable-fixedupdate-rate]

CVR의 `Time.fixedDeltaTime`은 사용자 디스플레이의 주사율에 맞춰 정해지므로 클라이언트마다 다를 수 있습니다. 실제 주기는 `Time.fixedDeltaTime`을 읽어 확인하며, Unity 기본값인 `0.02`로 가정하지 않습니다.

## WASM 기능 플래그 [#wasm-feature-flags]

각 WASM 기능의 활성화 여부는 `WasmManager.Awake()`에서 다음과 같이 설정합니다.

| 기능 | 설정 |
| --- | --- |
| 에포크 기반 실행 중단 | 활성화 |
| 참조 타입 | 활성화 |
| 다중 값 | 활성화 |
| 일괄 메모리 연산 | 활성화 |
| 디버그 정보 | 활성화 |
| SIMD | 활성화 |
| WASM 예외 | 활성화(`WithWasmExceptions(true)`를 `CVR.Wasmtime` 구성에 적용) |
| 스레드 | 비활성화 |

## 메모리 [#memory]

메모리 한도나 Store 리미터를 별도로 설정하지 않으므로 Wasmtime의 기본값을 사용합니다. `memory.grow` 호출로 메모리 사용량이 계속 늘어나면 Wasmtime 자체의 한도와 호스트 프로세스가 사용할 수 있는 메모리 범위에서만 증가가 제한됩니다.

## 가드 [#guards]

자동으로 생성된 바인딩은 일부 Unity 멤버를 `WasmScripting` 네임스페이스의 가드 클래스를 거쳐 호출하며, CCK에도 이 클래스들이 포함되어 있습니다. 가드가 정한 제한을 위반하면 `InvalidOperationException`이 발생하고, 스크립트에서는 이를 일반 예외로 처리할 수 있습니다.

| 가드 | 적용되는 제한 |
| --- | --- |
| `WasmTextureGuards` | 텍스처의 축별 크기는 최대 16384이며, 텍스처와 렌더 텍스처의 용량은 각각 하나당 최대 1 GiB입니다. 초기화 없이 텍스처를 생성하는 호출(`createUninitialized: true`)은 거부하고, `RenderTexture.GetTemporary`가 반환한 렌더 텍스처는 추적해 월드를 언로드할 때 해제합니다. |
| `WasmShaderGuards` | `Shader.SetGlobal*`은 `Shader.PropertyToID`로 얻은 속성 ID 가운데 속성 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 하나로 시작하는 ID만 받습니다. 스크립트가 쓴 전역 값은 월드를 언로드할 때 초기화합니다. |
| `WasmGlobalStateGuards` | `Physics.gravity`와 `Physics2D.gravity`의 크기는 최대 1000으로, 그림자 거리는 0~10000으로, 캐스케이드 분할 값은 0~1로 제한합니다. 각 값은 유한해야 하며, 스크립트가 생성한 NavMesh 데이터, 링크, 에이전트 설정은 별도로 추적합니다. |
| `WasmEngineGuards` | `Light.cullingMask`에서는 13~15번 레이어에 해당하는 비트를 항상 지웁니다(마스크 `57344`). `AudioClip.Create`에 지정할 수 있는 채널 수는 1~8개, 샘플 레이트는 1000~192000 Hz이며, 샘플 수와 채널 수의 곱은 48,000,000 이하여야 합니다. `AddComponent<AudioSource>`는 생성한 오디오 소스의 출력을 월드 SFX 믹서 그룹으로 보내며, `Destroy`는 해당 오브젝트를 콘텐츠 정리 목록에서 제거합니다. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` 등의 함수는 `WasmInputGate.BlockInput`으로 입력을 막아 둔 동안 기본값을 반환합니다. |

월드를 언로드하면 `WorldManager`가 `WasmGlobalStateGuards.RestoreAll()`을 호출해 `Time.timeScale`을 1로, 중력을 `(0, -9.81, 0)`으로 되돌립니다. 이때 2D 레이어 충돌 마스크와 그림자 설정도 복구하며, 스크립트가 생성한 NavMesh 데이터, 링크, 에이전트 설정을 제거합니다.

가드를 거치는 멤버는 대부분 월드 전용이며, 해당 목록은 [WASM 런타임 구조](architecture.md#what-only-the-world-linker-has)에 나와 있습니다.

## 파일 저장소 [#file-storage]

전체 API는 [파일 저장소](file-storage.md)에 나와 있으며, 사용할 때는 다음 제한이 적용됩니다.

| 제한 항목 | 적용 기준 |
| --- | --- |
| 기본 할당량 | 월드당 `4194304`바이트(4 MB, `WorldPermissions.FileStorageStorageLimit`)가 기본값이며, 사용자는 월드 권한 페이지에서 할당량을 조정할 수 있습니다. |
| 권한 | API는 월드 링커에만 있으며, 사용하려면 월드 권한 `FileStorageApiAllowed`가 필요합니다. 현재 게임 빌드에서는 파일을 만들 때 `FileStorageReadRawFiles`도 필요합니다. |
| 파일 이름 길이와 파일 개수 | 파일 이름은 `MaxFileNameCharacterLimit`에 따라 100자, 파일 개수는 `MaxFileLimit`에 따라 1,000개까지 허용됩니다(`FileStorageManager`). 파일 이름의 길이를 검사하기 전에 `Path.GetInvalidFileNameChars()`가 반환한 문자를 이름에서 제거합니다. |

## 네트워킹 [#networking]

아래 표는 `WasmNetworkManager`의 상수를 정리한 것입니다. 전송 대기열과 메시지 일괄 처리에 이 상수들이 적용되는 방식은 [네트워킹](networking.md)에서 다룹니다.

| 상수 | 값 | 적용 기준 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM당 지속 전송 속도이며, 전송 바이트 카운터는 이 속도로 줄어듭니다. |
| `MaxBytesSendSpike` | 32768 | 메시지 묶음을 보내면 전송 바이트 카운터가 이 값을 넘는 동안에는 해당 묶음의 전송을 보류합니다. |
| `MaxBytesQueued` | 262144 | 메시지를 추가할 때 VM의 전송 대기열 크기가 이 값을 넘게 되면 해당 메시지를 버립니다. |
| `MaxBatchBytes` | 8128 | 메시지 묶음의 최대 크기입니다. 메시지 하나가 헤더 15바이트와 함께 이 크기 안에 들어가야 하므로, 페이로드가 8113바이트를 넘으면 메시지를 버립니다. |

## 초기 실행 비용 [#startup-cost]

한 컴퓨터에서 CCK로 처음 빌드할 때는 .NET SDK, WASI SDK, CCK WASM 모듈을 CVR 빌드 도구 폴더에 내려받고 이후 빌드에서 재사용합니다. 클라이언트도 모듈을 처음 불러올 때는 직접 컴파일한 뒤 직렬화한 사본을 캐시에 저장합니다. 다음부터는 그 사본을 역직렬화해 훨씬 빠르게 로드합니다.

## 피해야 할 작업 [#things-to-avoid]

| 피해야 할 작업 | 이유와 대응 방법 |
| --- | --- |
| 이벤트 한 번에 긴 루프 실행 | 프롭과 아바타는 호출당 최대 50 ms까지 쓸 수 있으며, 연산 예산이 바닥나면 2 ms만 배정됩니다. |
| 매 프레임 큰 배열 할당 | 게스트 메모리는 한 번 늘어나면 다시 줄어들지 않습니다. |
| 비헤이비어마다 매 프레임 여러 차례 호스트 호출 | 호출할 때마다 게스트에서 호스트로 실행이 넘어가므로, 값은 캐시에 보관하고 작업은 묶어서 처리합니다. |
| 매 프레임 모든 플레이어 폴링 | `OnPlayerJoined`와 `OnPlayerLeft`를 처리해 플레이어 목록을 따로 유지합니다. |

## 소스 [#source]

| 타입 | 역할 |
| --- | --- |
| `WasmVM` | 연산 예산 관리와 트랩 처리 |
| `WasmManager` | 기능 플래그 설정과 에포크 타이머 스레드 |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | 가드 적용 |
| `WasmNetworkManager` | 네트워킹에 적용하는 상수 |
| `FileStorageManager` | 파일 개수와 이름 길이 제한 |

## 관련 문서 [#related]

타이머와 링커의 위치는 [WASM 런타임 구조](architecture.md)에서 다룹니다. 어떤 호출에 연산 예산이 쓰이는지는 [런타임 생명 주기](runtime-lifecycle.md), 한도 안에 실행을 마치는 방법은 [성능](performance.md)에서 확인할 수 있습니다.
