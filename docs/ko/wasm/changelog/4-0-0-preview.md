---
title: 4.0.0 프리뷰 빌드
description: 4.0.0 Preview.11.WASM.1부터 Preview.27-WASM.27까지의 WASM CCK 빌드 변경 기록입니다.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

첫 WASM 빌드부터 마지막 `Preview.27` 빌드까지, 비공개 테스트용 프리뷰 빌드를 정리했습니다. 최신 항목은 아래쪽에 있습니다.

## 4.0.0-Preview.11.WASM.1

WASM 비공개 테스트 그룹에 처음 배포한 빌드입니다.

**개발자 공지**

`CVRDataStore` 컴포넌트를 추가했습니다. 아직 바인딩된 곳이 없어 모드 제작자만 쓸 수 있습니다. `TimeSinceAFK`는 `CVRParameterStream`에, `DisplayGroupDetailPage`는 `CVRInteractable`에 추가했습니다. 빌드 패널에 파노라마 미리보기를 추가하고, 깊이 정보가 들어간 새 포털 파노라마에 맞춰 포털 캡처를 수정했습니다. 월드는 VRAM 사용량의 유효성 검사를 건너뜁니다.

`CVRInteractable`의 네트워크 ID 충돌을 자동으로 고치는 기능을 수정했습니다. 업로드 절차를 개선해 서버에서 파일별 상태를 처리하고, 변수 갱신과 부분 업로드를 지원하는 새 업로드 엔드포인트를 추가했습니다. 테스트 모드에서 생명 주기 이벤트보다 콘텐츠를 먼저 처리하도록 구조를 바꿨습니다. 최신 LTCGI에서 발생하던 LTCGI 어댑터 오류를 수정했습니다.

**WASM**

Play Mode에서 테스트가 동작하도록 수정했습니다. `CVRInteractable`로 WASM 메서드를 호출할 수 있습니다. 호출할 메서드 이름을 넘겨 `WasmBehaviour`의 `TriggerScriptEvent`를 실행하세요. 호출 대상 메서드에는 `[ExternallyVisible]` 특성이 필요합니다. WASM 모듈은 이제 자동으로 다운로드되어 `%APPDATA%`에 압축이 풀립니다. 이후 버전에서는 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`를 사용합니다.

**[확인됨]** Wasmtime 22.0.0(`Packages/Wasmtime.22.0.0/`)이 포함됩니다. Windows, Linux, macOS-x64, macOS-arm64용 네이티브 라이브러리가 들어 있습니다.

## 4.0.0-Preview.11-WASM.2

**개발자 공지**

원본 씬을 언로드하면서 월드를 로컬이나 Play Mode에서 테스트할 수 없던 문제를 수정했습니다. **WASM** `MenuItem`으로 기본 템플릿에서 `WasmBehaviour`를 만들 수 있습니다.

## 4.0.0-Preview.11-WASM.3

**개발자 공지**

**WASM** Interactable을 통한 호출이 동작하도록 모듈을 갱신했습니다.

## 4.0.0-Preview.11-WASM.4

브랜치 WASM · 빌드 ID **20022802**.

**개발자 공지**

에디터가 시작되는 동안 빌드 대상을 바꿀 때 충돌하지 않도록 `EnvConfig` 처리를 늦췄습니다. **WASM** 로컬 테스트와 일반 업로드에서 월드 빌드가 WASM을 올바르게 초기화하지 못하던 문제를 수정했습니다. 수정 여부는 아직 확실하지 않습니다.

**[확인됨]** `WasmScriptingBridge`가 다시 초기화됩니다. 이후 이벤트 코드가 이를 참조합니다.

## 4.0.0-Preview.11-WASM.5

브랜치 WASM · 빌드 ID **20023329**.

**개발자 공지**

`OnBecameVisible`과 `OnBecameInvisible`을 연결했습니다. `LocalPlayer.GetPosition()`과 `GetRotation()`을 추가했습니다.

## 4.0.0-Preview.11-WASM.6

**개발자 공지**

월드를 빌드할 때 대상 씬의 라이트매핑 데이터가 손상되던 문제를 수정했습니다. **WASM** 프로젝트 디스크립터 컴포넌트를 추가했습니다. Linux에서도 동작할 수 있지만 테스트하지는 않았습니다.

## 4.0.0-Preview.12-WASM.8

아카이브에 따르면 7은 공개 배포되지 않아 건너뜁니다.

**개발자 공지**

**WASM** `CCKWasmProjectDescriptor`를 수정했습니다. 디버깅을 켜거나, 스크립트를 강제로 포함하거나, 프로젝트 전처리기 기호를 설정하거나, 외부 프로젝트 폴더를 지정하려면 이 컴포넌트를 콘텐츠 루트에 추가하세요. Linux 지원과 관련된 문제를 추가로 수정했습니다. "Verbose Wasm Build" 옵션을 추가했습니다.

## 4.0.0-Preview.12-WASM.9

**개발자 공지**

**WASM** 수정된 `WasmBinder`로 링크를 다시 생성하고 모듈 버전을 갱신했습니다.

## 4.0.0-Preview.12-WASM.10

브랜치 NAK(임시) · 빌드 ID **20249206**.

**개발자 공지**

`LocalPlayer.Get/SetVelocity`와 `LocalPlayer.Get/Set` 속성(위치, 회전, 속도)을 추가했습니다.

직렬화기의 소스 생성기를 수정했습니다. 네임스페이스 안에 선언한 `WasmBehaviour`가 동작하고, 인스턴스의 자동 구현 속성을 직렬화기가 올바르게 처리합니다. 생성된 섀도 클래스의 "unserializable types" 때문에 AssetBundle 빌드가 실패하던 문제도 수정했습니다.

**[배경]** WASM 브랜치의 빌드 설정에 문제가 생겨 임시로 `NAK` 브랜치에 배포했습니다.

## 4.0.0-Preview.12-WASM.12

11은 건너뜁니다.

**개발자 공지**

`OnPortalCreated(Portal portal)`과 `OnPortalDestroyed(Portal portal)` 이벤트를 추가했습니다. `CustomRenderTexture`, `Texture2DArray`, `Texture3D`를 바인딩했습니다.

WasmBehaviour의 초기화, 역직렬화, 메서드 호출 방식을 바꿨습니다. 이제 모듈 쪽에서는 이 작업에 **리플렉션이 필요 없습니다**. 필요한 경우 다시 켤 수 있도록 프로젝트 디스크립터에 `Enable Reflection` 토글을 추가했습니다.

## 4.0.0-Preview.12-WASM.13

브랜치 WASM · 빌드 ID **20599241**.

**개발자 공지**

`List<Object>`와 `List<WasmBehaviour>`의 직렬화를 수정했습니다.

## 4.0.0-Preview.12-WASM.14

브랜치 WASM · 빌드 ID **20599241**(재사용).

**개발자 공지**

**권한 시스템을 도입했습니다.** 프롭과 아바타의 `Instantiate`처럼 일부 동작은 의도적으로 막았습니다. 그 밖의 문제는 대부분 기본 권한이 아직 모든 바인딩에 맞게 설정되지 않아 발생했습니다.

바인딩에서 발생한 예외는 게스트로 전달되어 그곳에서 발생하므로 VM이 종료되지 않습니다. 빠져 있던 구조체 직렬화를 추가했습니다. `[SerializeField]` 특성이 제대로 동작하지 않던 문제를 수정했습니다.

## 4.0.0-Preview.12-WASM.15

**개발자 공지**

`sbyte` 직렬화가 실패하던 문제를 수정했습니다. Unity 에디터 전용 특성(`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`)은 기본적으로 빌드된 WASM 모듈에 포함되지 않습니다. 포함하려면 `UNITY_EDITOR_ATTRIBUTES` 전처리기 기호를 정의하세요.

## 4.0.0-Preview.13-WASM.16

브랜치 WASM · 빌드 ID **20913710**.

**개발자 공지**

`Instantiate`, `AddComponent`, `GetComponent`에서 `WasmBehaviour`를 처리하도록 했습니다. `GetComponent`가 찾은 컴포넌트의 실제 타입과 일치하는 오브젝트를 반환하지 않던 문제를 수정했습니다.

**`CVRInput` API를 추가했습니다.** WASM에 자체 입력 모듈이 생겼습니다. 월드 스크립트와 자신의 아바타에 있는 스크립트에서 입력을 설정할 수 있습니다. `FileStorage`가 작업 폴더를 만들지 않던 문제를 수정했습니다.

## 4.0.0-Preview.13-WASM.17

브랜치 WASM · 빌드 ID **20940079**.

**개발자 공지**

WASM 입력 모듈에서 VR 입력이 동작하지 않던 문제를 수정했습니다. `FileStorage`가 null 포인터를 가진 파일을 반환하던 문제도 수정했습니다.

## 4.0.0-Preview.13-WASM.18

브랜치 WASM · 빌드 ID **21097861**.

**개발자 공지**

컴퓨트 셰이더에 필요한 `GraphicsBuffer` 바인딩을 수정했습니다. `GeometryUtility`와 `CVRCamera` 바인딩을 추가했습니다. 아바타, 프롭, 월드 컨텍스트에 맞춰 실행할 수 있도록 전처리기 기호 `CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`를 추가했습니다.

## 4.0.0-Preview.13-WASM.18.1

**개발자 공지**

CCK에 포함된 `Newtonsoft.Json` 어셈블리가 다른 `Newtonsoft.Json` 어셈블리와 충돌하던 문제를 수정했습니다.

## 4.0.0-Preview.16-WASM.18.1

**개발자 공지**

Unity 2022 계열에서 업로드가 동작하도록 수정했습니다.

## 4.0.0-Preview.16-WASM.19

**개발자 공지**

WASM 모듈에 `Unity.Mathematics`를 추가했습니다. 여러 부분 선언으로 나뉜 직렬화 가능 타입 때문에 모듈이 고장 나던 문제를 수정했습니다. 여러 런타임 경로에서 리플렉션을 켜야만 동작하던 문제도 수정했습니다("reflection must be enabled").

## 4.0.0-Preview.16-WASM.20

**개발자 공지**

`WasmBehaviour`를 간접 상속한 비헤이비어가 동작하지 않던 문제를 수정했습니다. `Object.Instantiate`에도 리플렉션 없이 동작하도록 하는 수정을 적용했습니다.

## 4.0.0-Preview.16-WASM.20.1

**개발자 공지**

게임 이벤트가 동작하지 않던 문제를 수정했습니다.

## 4.0.0-Preview.16-WASM.20.2

**개발자 공지**

모든 `WasmBehaviour` 이벤트가 동작하지 않던 문제를 수정했습니다.

## 4.0.0-Preview.16-WASM.21

**개발자 공지**

직렬화 구조를 바꾸고, 이전에 동작하던 기능이 다시 깨지는지 확인할 테스트 프레임워크를 마련했습니다. `UnityEvent`를 `WasmBehaviour`에서 직렬화할 수 있게 했습니다. 이 기능은 **직접 작성한 코드 안에서만** 사용할 수 있으며, WASM을 쓰지 않는 제작자도 드래그 앤 드롭으로 연결할 수 있는 프리팹을 만들기 위한 것입니다. `GetComponent` 계열 메서드에도 리플렉션 없이 동작하도록 하는 수정을 적용했습니다.

## 4.0.0-Preview.22-WASM.22

브랜치 WASM · 빌드 ID **22346714**.

**개발자 공지**

`ISerializableCallbackReceiver`의 OnBeforeSerialize 및 OnAfterDeserialize 이벤트를 추가했습니다.

**`WorldPermissions` API를 추가했습니다.** 현재 권한을 조회하고 세션마다 한 번 권한 변경을 요청할 수 있습니다. WasmBehaviour에 `OnWorldPermissionsChanged` 이벤트를 추가했습니다. **`UserId`와 `Username`에 접근하려면 User Identity 권한이 필요합니다.** 파일 저장소는 File Storage, Read Raw Files, File Storage Limit 권한의 적용을 받습니다. 월드 파일 저장소 경로를 `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`로 옮겼습니다. World Permissions UI를 추가했습니다. World Details 메뉴에서 Permissions를 선택하면 열립니다. 월드는 `WorldPermissions.RequestPermissions(...)`로 세션마다 한 번 권한을 요청할 수 있습니다.

네트워크 플레이어는 이제 플레이어 GUID 해시 대신 DarkRift 클라이언트 ID로 식별합니다. WASM 접근 관리자의 핸들 관리 방식을 다시 구현했습니다. **VM 실행 제한을 Wasmtime의 연료 방식에서 에포크 기반 중단으로 바꿔** 성능을 개선했습니다. 직렬화 구조를 정리해 구현을 단순화하고 의미가 드러나지 않는 숫자 상수를 제거했습니다.

## 4.0.0-Preview.27-WASM.23

브랜치 `feature_wasm` · 빌드 ID **22724834**.

**개발자 공지**

월드에서 사용할 수 있는 **프롭** API 세 가지를 노출했습니다. `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()`, `ResetCollisionExcludeLayers()`입니다. 아바타용으로도 구현했지만 당시 아바타 바인딩은 아직 제대로 연결되지 않았습니다.

## 4.0.0-Preview.27-WASM.24

브랜치 `feature_wasm` · 빌드 ID **22727107**.

**개발자 공지**

**`WasmUtils` API**를 추가했습니다.

| 시그니처 |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

바인딩에서 예외가 발생하면 Unity 쪽 로그에 해당 바인딩 클래스가 표시됩니다. 게스트에서 호출할 때마다 try/catch로 감쌀 필요가 없습니다.

## 4.0.0-Preview.27-WASM.25

브랜치 `feature_wasm` · 빌드 ID **22791065**.

**개발자 공지**

**LocalPlayer**에 다음 멤버를 추가했습니다(월드 전용).

| 멤버 | 설명 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | 모든 플레이어 콜라이더에 대해 `Physics.IgnoreCollision`을 호출합니다. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 전달한 카메라의 `OnPreCull`이 실행되면 머리를 숨기는 시스템이 로컬 플레이어의 머리를 가립니다. |
| `Respawn()` | 없음 |

새 **WorldSettings** API(월드 전용)에 `SetPropVisibility(bool)`과 `SetPlayerVisibility(bool)`을 추가했습니다. 각각 `CVRWorld.SetPlayerPropVisibility`와 `SetPlayerRemotePlayerVisibility`와 같은 효과를 냅니다. `FileStorage`에서 동작하지 않던 `CanUseFileStorage`와 `RequestUseFileStorage` 스텁을 제거했습니다.

**[확인됨]** 현재 CCK의 `FileStorage` 호환 코드에는 `CanUseFileStorage`와 `RequestUseFileStorage` 헬퍼가 없습니다. `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`를 호출하고, `OnWorldPermissionsChanged`에서 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`로 사용 권한을 확인하세요.

## 4.0.0-Preview.27-WASM.26

브랜치 `feature_wasm` · 빌드 ID **22792582**.

**개발자 공지**

| API | 멤버 | 설명 |
| --- | --- | --- |
| **LocalPlayer** (월드 전용) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | `SetPosition`과 `SetRotation`을 연달아 호출하는 것보다 효율적이고 결과를 예측하기 쉽습니다. 지면이나 발판과의 연결을 다시 계산하려면 `updateGround = true`로 설정하세요. |
| **LocalPlayer** (월드 전용) | `SignalDiscontinuity()` | 플레이어를 이동시킨 뒤 호출하세요. 아바타의 다이내믹스와 원격 플레이어 보간이 중간 이동을 건너뛰므로 로컬과 원격 화면 모두에서 새 위치로 즉시 이동한 것처럼 보입니다. |
| **Networking** | `long GetServerStartTime()` | 서버가 시작된 시각을 Unix 타임스탬프(ms)로 반환합니다. |
| **Networking** | `long GetServerUptime()` | 서버가 시작된 뒤 경과한 시간(ms)을 반환합니다. |

## 4.0.0-Preview.27-WASM.27

브랜치 `feature_wasm` · 빌드 ID **22810120**.

> *"이번 빌드에는 기존 API의 호환성에 영향을 주는 변경 사항이 여럿 있습니다. 앞서 말씀드렸듯 아직 설계와 개발 초기 단계라 이런 변경이 자주 일어날 수 있습니다. API가 바뀌면 보통 코드를 손보고 다시 컴파일해야 합니다."*

**호환성 변경으로 속성이 `Get*()` 메서드로 바뀌었습니다.** 개발팀은 마샬링 비용이 드러나도록 하기 위해 바꿨다고 밝혔습니다. 이 규칙은 CVR이 제공하는 API에만 적용되며 UnityEngine이나 라이브러리 API는 그대로입니다. `UnityEngine.Avatar`나 `CVRAvatar` 컴포넌트와 이름이 겹치지 않도록 모든 CVR API 이름 뒤에 `Api`를 붙이는 방안도 논의 중입니다. 예로 `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`가 있습니다.

**Prop 변경 사항**

| 이전 | 변경 후 |
| --- | --- |
| `Spawner` 속성 | `GetSpawner()` |
| `RootObject` 속성 | `GetRootObject()` |
| `RootTransform` 속성 | `GetRootTransform()` |
| `Name` 속성 | `GetName()` |
| `ContentId` 속성 | `GetContentId()` |

**Player 변경 사항**

| 이전 | 변경 후 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar 변경 사항**

| 이전 | 변경 후 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar**에는 `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()`, `ResetCollisionExcludeLayers()`도 추가했습니다.

그 밖에도 `CVR.Avatar` API와 바인딩을 연결했습니다. 호출 예시는 `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`입니다. 접근 관리자의 핸들 처리 방식을 바꾼 뒤 생명 주기 검사가 제대로 동작하지 않던 문제를 수정했습니다. **`Username`을 User Identity 월드 권한 검사 대상에서 제외했습니다.** `GetUsername()`에는 이제 `AccessUserIdentity`가 필요 없으며, `GetUserId()`에는 계속 필요합니다. Avatar, Prop, Player 바인딩에 누락된 예외 전달 처리를 추가하고, 바인딩 예외 로그에 해당 바인딩 클래스가 표시되도록 수정했습니다.
