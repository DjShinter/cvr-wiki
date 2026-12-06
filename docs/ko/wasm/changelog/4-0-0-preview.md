---
title: 4.0.0 프리뷰 빌드
description: CCK 4.0.0의 WASM 프리뷰 빌드 Preview.11.WASM.1부터 Preview.27-WASM.27까지의 변경 사항입니다.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

비공개 테스트에 처음 WASM을 배포한 빌드부터 마지막 `Preview.27` 빌드까지, 변경 사항을 오래된 빌드부터 순서대로 정리했습니다.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

WASM 비공개 테스트 참가자에게 배포한 첫 빌드입니다.

**개발자 공지**

새 `CVRDataStore` 컴포넌트에는 바인딩이 없어 모드 제작자만 사용할 수 있습니다. `TimeSinceAFK`를 `CVRParameterStream`에 넣고 `DisplayGroupDetailPage`는 `CVRInteractable`에 추가했습니다. 빌드 패널에는 파노라마 미리보기를 넣었으며, 새 포털 파노라마에 깊이 정보가 포함되면서 포털 캡처 방식도 바꿨습니다. 월드를 빌드할 때는 VRAM 사용량 검사를 생략합니다.

`CVRInteractable`에서 네트워크 ID 충돌을 자동으로 해결하는 기능을 손봤습니다. 업로드 과정에서 서버가 파일별 상태를 다루도록 바꾸고, 변수 갱신과 부분 업로드를 지원하는 엔드포인트를 새로 추가했습니다. 테스트 모드는 콘텐츠를 먼저 처리한 뒤 생명 주기 이벤트를 실행하도록 구조를 바꿨으며, 최신 LTCGI에서 어댑터 오류가 발생하던 문제도 수정했습니다.

**WASM**

Play Mode에서 WASM을 테스트할 수 있도록 수정했습니다. `CVRInteractable`에서 WASM 메서드를 호출할 때는 `WasmBehaviour`의 `TriggerScriptEvent`에 메서드 이름을 전달하며, 호출할 메서드에는 `[ExternallyVisible]` 특성을 붙여야 합니다. CCK는 이제 WASM 모듈을 자동으로 내려받아 `%APPDATA%`에 압축을 풀며, 이후 버전에서는 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`를 사용합니다.

**[확인됨]** Wasmtime 22.0.0(`Packages/Wasmtime.22.0.0/`)과 Windows, Linux, macOS-x64, macOS-arm64용 네이티브 라이브러리를 함께 배포했습니다.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**개발자 공지**

원본 씬이 언로드되어 월드를 로컬에서 또는 Play Mode로 테스트할 수 없던 문제를 수정했습니다. **WASM** `MenuItem`으로 등록한 메뉴 항목에서 기본 템플릿을 바탕으로 `WasmBehaviour`를 생성할 수 있습니다.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**개발자 공지**

**WASM** Interactable에서 WASM 메서드를 호출할 수 있도록 모듈을 갱신했습니다.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

WASM 브랜치의 빌드 ID는 **20022802**입니다.

**개발자 공지**

에디터가 시작되는 동안 빌드 대상을 바꾸면 에디터가 비정상 종료되는 문제를 막기 위해 `EnvConfig`의 실행 시점을 늦췄습니다. **WASM** 로컬 테스트와 일반 업로드에서 월드 빌드가 WASM을 제대로 초기화하지 못하던 문제에 수정 사항을 적용했으나, 해결 여부는 확실하지 않습니다.

**[확인됨]** 이후 버전의 이벤트 코드에서 참조하는 `WasmScriptingBridge`가 다시 초기화되도록 복구했습니다.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

WASM 브랜치의 빌드 ID는 **20023329**입니다.

**개발자 공지**

`OnBecameVisible`과 `OnBecameInvisible` 이벤트가 전달되도록 연결하고, `LocalPlayer.GetPosition()`과 `GetRotation()`을 추가했습니다.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**개발자 공지**

월드 빌드가 대상 씬의 라이트매핑 데이터를 손상시키던 문제를 바로잡았습니다. **WASM** 프로젝트 디스크립터 컴포넌트를 추가했습니다. Linux에서도 동작할 가능성이 있으나 테스트하지 않았습니다.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

아카이브에 따르면 빌드 7은 공개 배포되지 않아 이 기록에서 생략합니다.

**개발자 공지**

**WASM** `CCKWasmProjectDescriptor`를 수정했습니다. 콘텐츠 루트에 이 컴포넌트를 추가하면 디버깅을 켜고 끄거나, 스크립트를 강제로 포함하거나, 프로젝트 전처리기 기호를 설정하거나, 기본 프로젝트 폴더 대신 외부 프로젝트 폴더를 지정할 수 있습니다. Linux 지원과 관련된 문제를 더 수정했으며 ‘Verbose Wasm Build’ 옵션을 추가했습니다.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**개발자 공지**

**WASM** `WasmBinder`를 수정한 뒤 이 바인더로 링크를 다시 생성하고 모듈 버전을 갱신했습니다.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

임시 NAK 브랜치의 빌드 ID는 **20249206**입니다.

**개발자 공지**

`LocalPlayer.Get/SetVelocity`와 함께 위치, 회전, 속도를 읽고 설정하는 `LocalPlayer.Get/Set` 속성을 추가했습니다.

직렬화기의 소스 생성기를 손봐 네임스페이스 안에 선언한 `WasmBehaviour`도 동작하고 인스턴스의 자동 구현 속성도 올바르게 처리하도록 했습니다. 자동 생성한 섀도 클래스에 직렬화할 수 없는 타입이 들어가 AssetBundle 빌드가 실패하던 문제도 바로잡았습니다.

**[배경]** WASM 브랜치에서 이전에 동작하던 빌드 설정에 문제가 생겨 이 빌드는 임시로 `NAK` 브랜치에서 배포했습니다.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

이 기록에서는 빌드 11을 생략합니다.

**개발자 공지**

`OnPortalCreated(Portal portal)`과 `OnPortalDestroyed(Portal portal)` 이벤트를 추가했으며, `CustomRenderTexture`, `Texture2DArray`, `Texture3D` 타입도 바인딩했습니다.

WasmBehaviour의 초기화, 역직렬화, 메서드 호출 방식을 바꿔 **모듈에서 리플렉션 없이도 이 작업을 처리할 수 있습니다**. 필요한 경우 리플렉션을 켤 수 있도록 프로젝트 디스크립터에 `Enable Reflection` 토글을 추가했습니다.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

WASM 브랜치의 빌드 ID는 **20599241**입니다.

**개발자 공지**

`List<Object>`와 `List<WasmBehaviour>`가 올바르게 직렬화되도록 수정했습니다.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

브랜치는 WASM이며, 이전 빌드 ID **20599241**을 다시 사용했습니다.

**개발자 공지**

**권한 시스템 도입.** 프롭이나 아바타에서 `Instantiate`를 호출하는 동작 등 일부는 의도적으로 차단했으며, 나머지 문제는 대부분 기본 권한이 아직 모든 바인딩에 맞게 설정되지 않아 발생했습니다.

바인딩에서 예외가 발생해도 VM을 종료하지 않고 게스트에 예외를 전달해 게스트에서 다시 발생시킵니다. 빠져 있던 구조체 직렬화를 추가하고 `[SerializeField]` 특성이 제대로 적용되지 않던 문제도 수정했습니다.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**개발자 공지**

`sbyte` 값을 직렬화할 수 있도록 수정했습니다. Unity 에디터 전용 특성(`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`)은 `UNITY_EDITOR_ATTRIBUTES` 전처리기 기호를 정의한 경우에만 WASM 모듈에 포함됩니다.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

WASM 브랜치의 빌드 ID는 **20913710**입니다.

**개발자 공지**

`Instantiate`, `AddComponent`, `GetComponent`에서 `WasmBehaviour`를 다룰 수 있게 했으며, `GetComponent`가 반환한 오브젝트의 타입이 찾아낸 컴포넌트의 실제 타입과 일치하지 않던 문제를 수정했습니다.

**`CVRInput` API 추가.** WASM에 자체 입력 모듈이 생겨 월드 스크립트와 로컬 플레이어의 아바타에서 실행되는 스크립트가 입력을 설정할 수 있습니다. `FileStorage`가 작업 폴더를 생성하지 않던 문제도 수정했습니다.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

WASM 브랜치의 빌드 ID는 **20940079**입니다.

**개발자 공지**

WASM 입력 모듈에서 VR 입력을 처리하도록 수정했으며, `FileStorage`가 null 포인터를 담은 파일을 반환하던 문제도 해결했습니다.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

WASM 브랜치의 빌드 ID는 **21097861**입니다.

**개발자 공지**

컴퓨트 셰이더에 필요한 `GraphicsBuffer` 바인딩을 바로잡고, `GeometryUtility`와 `CVRCamera` 바인딩을 추가했습니다. 아바타, 프롭, 월드 컨텍스트에 맞춰 실행할 때는 새 전처리기 기호 `CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`를 사용할 수 있습니다.

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**개발자 공지**

CCK에 번들로 제공되는 `Newtonsoft.Json` 어셈블리가 다른 `Newtonsoft.Json` 어셈블리와 함께 사용될 때 충돌하지 않도록 수정했습니다.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**개발자 공지**

Unity 2022 계열에서 업로드할 수 없던 문제를 바로잡았습니다.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**개발자 공지**

WASM 모듈에 `Unity.Mathematics`를 추가했습니다. 직렬화할 수 있는 타입을 여러 부분 선언으로 나누면 모듈이 정상 동작하지 않던 문제를 바로잡았으며, 런타임의 여러 실행 경로에서 리플렉션을 켜야만 동작하던 제약도 없앴습니다.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**개발자 공지**

`WasmBehaviour`를 중간 타입을 거쳐 상속한 비헤이비어도 동작하도록 수정했습니다. `Object.Instantiate`에도 앞서 누락된 수정 사항을 적용해 리플렉션 없이 동작하도록 했습니다.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**개발자 공지**

게임 이벤트가 다시 동작하도록 수정했습니다.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**개발자 공지**

`WasmBehaviour`의 이벤트가 하나도 동작하지 않던 문제를 바로잡았습니다.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**개발자 공지**

직렬화 방식을 개편하고 기존 동작이 다시 깨지는 문제를 찾아낼 수 있도록 테스트 프레임워크를 마련했습니다. `UnityEvent`를 `WasmBehaviour`에서 직렬화하는 기능은 **직접 작성한 코드 안에서만** 사용할 수 있으며, WASM을 쓰지 않는 제작자도 드래그 앤 드롭으로 연결할 수 있는 프리팹을 제공하기 위해 추가했습니다. `GetComponent` 계열 메서드에도 누락된 수정 사항을 적용해 리플렉션 없이 동작하도록 했습니다.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

WASM 브랜치의 빌드 ID는 **22346714**입니다.

**개발자 공지**

`ISerializableCallbackReceiver`에 OnBeforeSerialize와 OnAfterDeserialize 이벤트를 추가했습니다.

**`WorldPermissions` API 추가.** 현재 권한을 조회할 수 있으며 권한 변경은 세션당 한 번 요청할 수 있습니다. WasmBehaviour에는 `OnWorldPermissionsChanged` 이벤트를 추가했습니다. **`UserId`와 `Username`을 읽으려면 User Identity 권한이 필요하며**, 파일 저장소에는 File Storage, Read Raw Files, File Storage Limit 권한이 적용됩니다. 월드 파일 저장소는 `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`로 옮겼습니다. 새로 추가된 World Permissions 화면은 World Details 메뉴에서 Permissions를 선택하면 열리며, 월드에서는 `WorldPermissions.RequestPermissions(...)`를 통해 세션당 한 번 권한 요청을 띄울 수 있습니다.

네트워크 플레이어를 식별할 때 플레이어 GUID의 해시 대신 DarkRift 클라이언트 ID를 사용하도록 바꿨으며, WASM 접근 관리자가 핸들을 관리하는 방식도 다시 구현했습니다. **VM 실행을 제한하는 데 쓰던 Wasmtime 연료 방식을 에포크 기반 중단으로 바꿔** 성능을 높였습니다. 직렬화 코드는 구조를 단순화하고 의미가 불분명한 숫자 상수를 없앴습니다.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

`feature_wasm` 브랜치의 빌드 ID는 **22724834**입니다.

**개발자 공지**

월드에서 사용할 수 있는 **프롭** API로 `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()`, `ResetCollisionExcludeLayers()`를 공개했습니다. 세 메서드 모두 아바타용으로도 구현했지만, 이 빌드에서는 아바타 바인딩이 제대로 연결되지 않았습니다.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

`feature_wasm` 브랜치의 빌드 ID는 **22727107**입니다.

**개발자 공지**

새 **`WasmUtils` API**는 아래 메서드를 제공합니다.

| 시그니처 |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

바인딩에서 예외가 발생하면 Unity 로그에 어느 바인딩 클래스에서 발생했는지 표시하므로 게스트의 호출을 하나씩 try/catch로 감쌀 필요가 없습니다.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

`feature_wasm` 브랜치의 빌드 ID는 **22791065**입니다.

**개발자 공지**

월드에서 사용할 수 있는 멤버를 **LocalPlayer**에 추가했습니다.

| 멤버 | 설명 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | 플레이어의 모든 콜라이더를 대상으로 `Physics.IgnoreCollision`을 호출합니다. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 인수로 넘긴 카메라에서 `OnPreCull`이 발생하면 머리 숨김 시스템이 로컬 플레이어의 머리를 숨깁니다. |
| `Respawn()` | 별도 설명 없음 |

월드 전용 **WorldSettings** API에 추가된 `SetPropVisibility(bool)`과 `SetPlayerVisibility(bool)`은 각각 `CVRWorld.SetPlayerPropVisibility`, `SetPlayerRemotePlayerVisibility`와 같은 효과를 냅니다. `FileStorage`에서는 쓰이지 않던 `CanUseFileStorage`와 `RequestUseFileStorage` 스텁을 제거했습니다.

**[확인됨]** 현재 CCK의 `FileStorage` 호환 코드는 `CanUseFileStorage`와 `RequestUseFileStorage` 보조 메서드를 제공하지 않습니다. 파일 저장소를 사용하려면 `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`를 호출해 권한을 요청한 뒤, `OnWorldPermissionsChanged`에서 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` 값으로 허용 여부를 확인합니다.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

`feature_wasm` 브랜치의 빌드 ID는 **22792582**입니다.

**개발자 공지**

| API | 멤버 | 설명 |
| --- | --- | --- |
| **LocalPlayer** (월드 전용) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | `SetPosition`과 `SetRotation`을 연달아 호출할 때보다 효율적이며 결과를 예측하기도 쉽습니다. 지면이나 발판에 붙어 있는 상태를 다시 계산하려면 `updateGround = true`로 설정합니다. |
| **LocalPlayer** (월드 전용) | `SignalDiscontinuity()` | 플레이어를 이동시킨 다음 호출합니다. 아바타 다이내믹스와 원격 플레이어 위치 보간에서 이동 중간 과정을 건너뛰므로 로컬과 원격 화면 모두에서 플레이어가 곧바로 새 위치에 나타납니다. |
| **Networking** | `long GetServerStartTime()` | 서버 시작 시각을 밀리초 단위의 Unix 타임스탬프로 반환합니다. |
| **Networking** | `long GetServerUptime()` | 서버가 시작된 뒤 흐른 시간을 밀리초 단위로 반환합니다. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

`feature_wasm` 브랜치의 빌드 ID는 **22810120**입니다.

> *"이번 빌드에는 기존 API와 호환되지 않는 변경 사항이 여럿 있습니다. 앞서 안내한 대로 아직 설계와 개발 초기 단계이므로 이런 변경이 자주 발생하며, API가 바뀔 때는 대개 코드를 손보고 다시 컴파일해야 합니다."*

**기존 소스 수정 필요.** 개발팀은 값을 읽을 때 마샬링 비용이 든다는 점을 드러내기 위해 속성을 `Get*()` 메서드로 교체했다고 밝혔습니다. 적용 범위는 CVR에서 제공하는 API로 한정되며 UnityEngine과 라이브러리 API는 기존 규칙을 따릅니다. `UnityEngine.Avatar`나 `CVRAvatar` 컴포넌트와 이름이 겹치지 않도록 모든 CVR API 이름 뒤에 `Api`를 붙이는 방안도 논의 중입니다. 이 경우 이름은 `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`와 같은 형태가 됩니다.

**Prop API 개편**

| 이전 | 변경 후 |
| --- | --- |
| `Spawner` 속성 | `GetSpawner()` |
| `RootObject` 속성 | `GetRootObject()` |
| `RootTransform` 속성 | `GetRootTransform()` |
| `Name` 속성 | `GetName()` |
| `ContentId` 속성 | `GetContentId()` |

**Player API 개편**

| 이전 | 변경 후 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar API 개편**

| 이전 | 변경 후 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** API에는 `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()`, `ResetCollisionExcludeLayers()`도 새로 추가했습니다.

`CVR.Avatar` API를 바인딩에 연결해 `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`와 같이 호출할 수 있게 했습니다. 접근 관리자의 핸들 처리 방식을 개편한 뒤 생명 주기 검사가 제대로 동작하지 않던 문제도 해결했습니다. **`Username`은 User Identity 월드 권한 검사 대상에서 제외했습니다.** 이제 `GetUsername()`은 `AccessUserIdentity` 없이 호출할 수 있지만 `GetUserId()`에는 여전히 이 권한이 필요합니다. Avatar, Prop, Player 바인딩에 빠져 있던 호스트와 게스트 간의 예외 전달 처리를 추가하고, 바인딩에서 예외가 발생하면 오류 로그에 해당 바인딩 클래스가 표시되도록 조정했습니다.
