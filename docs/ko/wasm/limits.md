---
title: 제한
description: CVR WASM 스크립트의 실행 시간, 메모리, 저장 용량, 대역폭 한도와 Unity 호출에 적용되는 제한, 비활성화된 WASM 기능을 설명합니다.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

스크립트를 호출할 때마다 해당 VM의 연산 예산에서 밀리초 단위로 실행 시간을 배정합니다. 월드는 총 10초의 연산 예산에서 호출당 10~200 ms를, 프롭과 아바타는 총 0.5초의 예산에서 호출당 2~50 ms를 배정받습니다. 배정된 시간을 넘기면 트랩이 발생합니다. 이와 별도로 가드 클래스가 위험성이 높은 Unity 호출을 제한합니다. 파일 저장소의 기본 할당량은 월드당 4 MB이고, 네트워크 전송 한도는 VM당 8 KB/s입니다.

## 연산 한도

이 제한은 `WasmScripting.WasmVM`의 `StartEpochTimer`, `StopEpochTimer`에서 처리합니다. CCK에 포함된 클래스는 아래와 같은 이름의 지역 변수를 사용합니다.

각 `WasmVM`은 밀리초 단위로 연산 예산을 관리합니다. 호출에 들어가기 전에 직전 호출 이후 실제로 흐른 시간에 비례해 예산 잔량을 최대 용량까지 채웁니다. 이 잔량을 최솟값과 최댓값 사이로 제한한 값이 해당 호출의 연산 한도입니다. 호출이 반환되면 실제로 걸린 시간을 잔량에서 뺍니다.

| 설정 | 월드 VM | 프롭 또는 아바타 VM |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 초당 200 ms | 초당 50 ms |
| `minEpochTime`(호출당 하한) | 10 ms | 2 ms |
| `maxEpochTime`(호출당 상한) | 200 ms | 50 ms |

월드 스크립트는 실제 시간 1초당 평균 200 ms(20 %), 프롭이나 아바타 스크립트는 50 ms(5 %)를 연산에 쓸 수 있습니다. 이 속도보다 빠르게 소모하면 예산이 바닥나고 이후 호출은 하한만큼만 시간을 받습니다. 첫 프레임이 끝나면 호출에 배정되는 시간은 상한을 넘지 않으며, 예산이 비어 있어도 하한만큼은 배정됩니다.

첫 프레임은 예외입니다. 첫 `PostFixedUpdate` 이벤트 전달이 끝날 때까지는 상한과 하한을 적용하지 않고 예산 잔량을 통째로 배정합니다. 새 VM은 예산이 가득 찬 상태로 시작하므로 초기 설정(`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`)과 첫 프레임의 이벤트 처리에 월드에서는 최대 10초, 프롭이나 아바타에서는 최대 0.5초를 쓸 수 있습니다. 게스트 호출에 진입한 때부터 반환될 때까지 실제로 흐른 시간을 재므로, 호스트 바인딩에서 보낸 시간도 예산에서 차감됩니다.

`WasmManager`의 `WasmEpochTimer` 스레드가 배정된 시간만큼 기다린 뒤 `Engine.IncrementEpoch()`를 호출합니다. Store의 실행 기한은 1에포크이므로 게스트는 다음 에포크 검사에서 트랩을 일으킵니다.

### 트랩이 발생하면

트랩이 발생하는 시점에 따라 동작이 달라집니다. 초기 설정(`CreateInstance` 또는 `DeserializeInstance`) 중에는 VM이 `TrapException`을 잡아 로그에 남기고 `IsCrashed = true`로 설정합니다. 이 상태의 VM에는 이후 이벤트가 전달되지 않습니다.

현재 게임 빌드의 `WasmVM`은 이벤트(`Update`, 물리 이벤트, 게임 이벤트, 스크립트 이벤트)를 전달하는 도중에 발생한 트랩을 잡지 않습니다. 예외는 Unity 로그에 남고 VM은 이후 이벤트도 계속 받습니다. 따라서 스크립트가 매 프레임 한도를 넘으면 트랩도 매 프레임 발생합니다.

VM을 직접 멈추려면 `WasmUtils.CrashVM()`(`WasmUtils_fn_CrashVM_1`)을 호출해 중단 상태로 표시하세요.

### 클라이언트마다 다른 FixedUpdate 주기

CVR의 `Time.fixedDeltaTime`은 사용자 디스플레이의 주사율을 따르므로 클라이언트마다 다를 수 있습니다. `Time.fixedDeltaTime`을 읽어서 실제 값을 확인하세요. Unity 기본값인 `0.02`로 고정되어 있지 않습니다.

## WASM 기능 플래그

`WasmManager.Awake()`에서 다음 기능을 설정합니다.

| 기능 | 설정 |
| --- | --- |
| 에포크에 의한 실행 중단 | 활성화 |
| 참조 타입 | 활성화 |
| 다중 값 | 활성화 |
| 일괄 메모리 연산 | 활성화 |
| 디버그 정보 | 활성화 |
| SIMD | 활성화 |
| WASM 예외 | 활성화(`WithWasmExceptions(true)`로 `CVR.Wasmtime` 설정) |
| 스레드 | 비활성화 |

## 메모리

별도의 메모리 한도나 Store 리미터를 설정하지 않으므로 Wasmtime의 기본값이 적용됩니다. `memory.grow`를 반복해 메모리 사용량이 계속 늘어나면 Wasmtime 자체의 한도와 호스트 프로세스가 쓸 수 있는 메모리만이 이를 제한합니다.

## 가드

생성된 바인딩은 일부 Unity 멤버를 `WasmScripting` 네임스페이스의 가드 클래스를 거쳐 호출합니다. CCK에도 이 클래스들이 포함되어 있습니다. 제한을 위반하면 `InvalidOperationException`이 발생하며, 스크립트에서는 일반 예외로 처리할 수 있습니다.

| 가드 | 적용하는 제한 |
| --- | --- |
| `WasmTextureGuards` | 텍스처의 각 축 크기는 최대 16384이며, 텍스처나 렌더 텍스처 하나의 용량은 최대 1 GiB입니다. 초기화하지 않은 텍스처를 생성하는 호출(`createUninitialized: true`)은 거부합니다. `RenderTexture.GetTemporary`의 반환값을 추적했다가 월드를 언로드할 때 해제합니다. |
| `WasmShaderGuards` | `Shader.SetGlobal*`은 `Shader.PropertyToID`로 얻은 속성 ID 중에서 이름이 `_CCK`, `_AudioTexture`, `_Udon` 중 하나로 시작하는 것만 받습니다. 쓰기 작업으로 바뀐 전역 항목은 월드를 언로드할 때 초기화됩니다. |
| `WasmGlobalStateGuards` | `Physics.gravity`와 `Physics2D.gravity`의 크기는 최대 1000입니다. 그림자 거리는 0~10000, 캐스케이드 분할 값은 0~1로 제한합니다. 값은 유한해야 합니다. 스크립트가 생성한 NavMesh 데이터, 링크와 에이전트 설정을 추적합니다. |
| `WasmEngineGuards` | `Light.cullingMask`는 항상 13~15번 레이어에 해당하는 비트를 끕니다(마스크 `57344`). `AudioClip.Create`에는 채널 1~8개와 1000~192000 Hz가 필요하며, 샘플 수에 채널 수를 곱한 값은 최대 48,000,000입니다. `AddComponent<AudioSource>`는 오디오 소스를 월드 SFX 믹서 그룹에 연결합니다. `Destroy`는 콘텐츠 정리 목록에서 해당 오브젝트를 제거합니다. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` 등의 함수는 `WasmInputGate.BlockInput`이 설정된 동안 기본값을 반환합니다. |

월드를 언로드할 때 `WorldManager`가 `WasmGlobalStateGuards.RestoreAll()`을 호출합니다. 이 호출은 `Time.timeScale`을 1로, 중력을 `(0, -9.81, 0)`으로 되돌립니다. 2D 레이어 충돌 마스크와 그림자 설정을 복구하고, 스크립트가 생성한 NavMesh 데이터, 링크, 에이전트 설정을 제거합니다.

가드가 적용되는 멤버는 대부분 월드 전용입니다. [WASM 런타임 구조](architecture.md#what-only-the-world-linker-has)에서 목록을 볼 수 있습니다.

## 파일 저장소

전체 API는 [파일 저장소](file-storage.md)에 나와 있습니다. 다음 제한이 적용됩니다.

| 제한 항목 | 값 |
| --- | --- |
| 기본 할당량 | 월드당 `4194304`바이트(4 MB, `WorldPermissions.FileStorageStorageLimit`). 사용자는 월드 권한 페이지에서 할당량을 바꿀 수 있습니다. |
| 권한 | 월드 권한 `FileStorageApiAllowed`가 필요하며, API는 월드 링커에만 있습니다. 현재 게임 빌드에서 파일을 만들려면 `FileStorageReadRawFiles`도 필요합니다. |
| 파일 이름과 개수 | `MaxFileNameCharacterLimit`는 100자이고 `MaxFileLimit`는 파일 1,000개입니다(`FileStorageManager`). 길이를 검사하기 전에 `Path.GetInvalidFileNameChars()`로 얻은 문자를 이름에서 제거합니다. |

## 네트워킹

다음은 `WasmNetworkManager`의 상수입니다. 전송 대기열과 일괄 처리에 이 상수들이 어떻게 쓰이는지는 [네트워킹](networking.md)을 참고하세요.

| 상수 | 값 | 의미 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM당 지속 전송 속도입니다. 전송한 바이트의 누적값이 이 속도로 줄어듭니다. |
| `MaxBytesSendSpike` | 32768 | 묶음을 보내면 전송 누적값이 이 한도를 넘는 동안 해당 묶음의 전송을 보류합니다. |
| `MaxBytesQueued` | 262144 | 메시지를 추가하면 VM의 대기열이 이 한도를 넘는 경우 해당 메시지를 버립니다. |
| `MaxBatchBytes` | 8128 | 묶음의 최대 크기입니다. 메시지 하나와 15바이트의 헤더가 이 안에 들어가야 하므로 페이로드가 8113바이트를 넘으면 메시지를 버립니다. |

## 초기 실행 비용

한 컴퓨터에서 CCK로 처음 빌드하면 .NET SDK, WASI SDK, CCK WASM 모듈을 CVR 빌드 도구 폴더에 다운로드합니다. 이후 빌드에서는 받은 도구를 재사용합니다. 클라이언트도 모듈을 처음 불러올 때는 직접 컴파일하고 직렬화한 사본을 캐시에 기록합니다. 이후에는 이 사본을 역직렬화하므로 훨씬 빠르게 불러올 수 있습니다.

## 피해야 할 작업

| 피해야 할 작업 | 이유와 대처 방법 |
| --- | --- |
| 한 이벤트에서 긴 루프 실행 | 프롭과 아바타에서는 호출당 최대 50 ms까지만 쓸 수 있고, 예산이 바닥나면 2 ms만 배정됩니다. |
| 매 프레임 큰 배열 할당 | 게스트 메모리가 커진 뒤에는 다시 줄어들지 않습니다. |
| 비헤이비어마다 매 프레임 호스트를 여러 번 호출 | 호출할 때마다 게스트에서 호스트로 넘어갑니다. 값을 캐시에 보관하고 작업을 묶어서 처리하세요. |
| 매 프레임 모든 플레이어를 폴링 | `OnPlayerJoined`와 `OnPlayerLeft`로 플레이어 목록을 직접 관리하세요. |

## 소스

| 타입 | 다루는 내용 |
| --- | --- |
| `WasmVM` | 연산 예산과 트랩 처리. |
| `WasmManager` | 기능 플래그와 에포크 타이머 스레드. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | 가드. |
| `WasmNetworkManager` | 네트워킹 상수. |
| `FileStorageManager` | 파일 개수와 이름 길이 제한. |

## 관련 문서

[WASM 런타임 구조](architecture.md)에서는 타이머와 링커가 어디에 있는지 설명합니다. [런타임 생명 주기](runtime-lifecycle.md)에서는 어떤 호출이 연산 예산을 사용하는지 확인할 수 있고, [성능](performance.md)에서는 예산 안에서 스크립트를 실행하는 방법을 다룹니다.
