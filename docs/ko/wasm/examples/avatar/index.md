---
title: 아바타 컨텍스트 예제
description: "현재 게임 빌드에서 아바타 WASM 스크립트가 지원하는 기능과 제약, 그에 맞는 구현 방식을 설명합니다."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

아바타 스크립트는 착용자의 클라이언트는 물론, 해당 아바타를 로드한 다른 모든 클라이언트에서도 실행됩니다. 아바타 모듈은 프롭과 같은 바인딩 목록을 쓰므로 `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 아무 작업도 하지 않는 스텁으로 제공됩니다. 특히 현재 게임 빌드에서는 아바타 루트에 스크립트 컨텍스트를 전혀 할당하지 않아 접근 검사를 거치는 모든 호출에서 예외가 발생합니다. 아바타에 스크립트를 적용하기 전에 아래에서 현재 동작을 확인합니다.

## 4.0.3-Preview.2-WASM에서의 동작 [#current-state-on-403-preview2-wasm]

현재 게임 빌드(public-scripting 2026-12-08, 빌드 27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)에서 `CVRScriptContext`는 `CVRSpawnable` 루트(프롭)와 `CVRWorld` 루트(월드)에만 컨텍스트를 할당하므로 아바타 루트(`CVRAvatar`)의 오브젝트 컨텍스트와 소유자 컨텍스트는 모두 `None`입니다. 따라서 접근 검사를 거치는 모든 바인딩에서 `WasmAccessDeniedException`이 발생합니다. `None`은 `Any`를 포함해 어떤 소유자 조건도 충족하지 못하기 때문입니다.

Unity 멤버 중 접근 검사를 건너뛰는 것은 `Debug.Log*`, `Object.ToString`, `Object.GetHashCode`뿐입니다. `transform.position`, `Time.time`, `GetComponent` 같은 Unity 멤버뿐 아니라 `Player.GetUsername`, `LocalPlayer.Respawn`, `Avatar.SetCollisionExcludeLayers`처럼 검사를 거치는 CVR API를 호출해도 예외가 발생합니다. 아바타 내부 오브젝트를 `Self` 범위로 인식하지 않으므로 아바타의 자식 오브젝트에 `GameObject.SetActive`를 호출하는 등 쓰기 작업을 시도하면 거부되며, `WasmUtils.GetOwnerContext()`가 반환하는 값은 `None`이므로 `Self`와 `Other`를 구분할 수 없습니다.

접근 검사를 거치지 않는 `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`는 실행할 수 있으며, `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 다른 읽기 접근자도 사용할 수 있습니다. `LocalPlayer.PlayerObject`, `LocalPlayer.CharacterController`의 읽기 접근자, `CVRInput`의 입력값도 읽을 수 있습니다. `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`에 모두 접근할 수 있으므로 두 값이 같은지 비교하면 착용자를 구분할 수 있습니다.

`Networking` 호출 자체는 실행되지만 착용자의 아바타 복사본과 다른 클라이언트의 복사본 사이에서는 메시지를 주고받을 수 없습니다. 네트워크 ID는 루트 오브젝트 이름에서 정해지는데, 착용자 쪽 플레이어 오브젝트는 `_PLAYERLOCAL`이라는 이름을 쓰고 다른 클라이언트에서는 그 오브젝트에 착용자의 사용자 ID를 쓰므로 착용자 쪽 복사본만 네트워크 ID가 다릅니다. 이 때문에 착용자가 보낸 메시지는 다른 복사본에 도달하지 않으며, 착용자 쪽 복사본으로 보낸 메시지도 도착하지 않습니다. 네트워크 ID의 용도는 [네트워킹](/wasm/networking/#batching-and-flushing)에 나와 있습니다.

[타입 레퍼런스](/wasm/api/types/)의 각 페이지에는 아바타에서 사용할 수 있는 멤버가 표시되어 있습니다. 아바타 스크립트를 기능에 적용하기 전에 현재 클라이언트에서 동작을 확인합니다. 이 페이지의 나머지 내용과 예제는 아바타 컨텍스트가 연결된 이후의 동작을 전제로 합니다.

## 아바타 스크립트의 기능 설계 [#what-avatar-scripts-are-meant-to-do]

다음은 설계상의 동작입니다. 현재 게임 빌드에서 아래에 나오는 계층 구조 관련 호출을 하면 예외가 발생하며, `WasmUtils.GetOwnerContext()`는 모든 클라이언트에서 `None`을 반환합니다.

아바타 스크립트는 해당 아바타의 계층 구조 안에서 `transform`, 자식 `GameObject` 및 자식 오브젝트의 컴포넌트를 읽고 변경할 수 있습니다. Unity 생명 주기 이벤트(`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`)와 아바타 콜라이더의 트리거 및 충돌 이벤트에 반응하며, `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange`(인스턴스 소유자가 바뀌면 발생하지만 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다), `OnInputReady` 같은 CVR 게임 이벤트도 받을 수 있습니다.

설계상 `WasmUtils.GetOwnerContext()`는 착용자 쪽에서 `Self`를, 아바타를 보는 다른 클라이언트에서 `Other`를 반환해 착용자를 구분합니다. `WasmScripting.Networking`으로 네트워크 메시지를 주고받지만, 현재 게임 빌드에서는 이 API로 착용자 쪽 복사본과 다른 복사본 사이에 메시지를 전달할 수 없습니다. `CVR.CVRInput`으로 읽는 값은 항상 로컬 사용자의 입력이며, `CVRInput.Set*`를 통해 쓴 값은 월드 VM에서만 반영됩니다.

## 아바타 스크립트의 제약 [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 아바타에 바인딩되지 않으므로 호출해도 아무 동작 없이 끝납니다. 월드 전용 Unity 타입(`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`)도 아바타 스크립트에서는 사용할 수 없습니다. 프롭 링커에 있는 `Graphics.DrawMeshInstanced` 오버로드 하나와 `RenderParams.lightProbeProxyVolume`도 접근 검사를 거칩니다. 따라서 프롭에서 이제 사용할 수 있는 `Rigidbody.velocity`, `PhysicMaterial` 등의 Unity 2022 이름과 마찬가지로 아바타에서 호출하면 예외가 발생합니다.

범위 검사에서 거부되므로 스크립트가 속한 아바타 루트 밖의 오브젝트는 변경할 수 없습니다. `OnWorldPermissionsChanged`는 월드 VM에서만 발생하는 이벤트이므로 아바타 스크립트에는 전달되지 않습니다.

## 제약에 맞춘 구현 방식 [#working-with-these-limits]

현재 게임 빌드에서 아바타 스크립트가 `WasmUtils.GetOwnerContext()`를 호출하면 `None`을 반환하므로 `== Self` 조건은 항상 거짓입니다. 착용자를 구분할 때는 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 `Start`에서 한 번 비교해 결과를 캐시합니다.

눈에 보이는 기능이나 네트워크로 동기화할 기능은 프롭에서 구현하는 편이 좋습니다. `CVR Attachment`로 아바타에 부착한 프롭에서는 프롭의 자식 오브젝트에 `SetActive`를 호출할 수 있고 클라이언트 간에 상태를 동기화할 수도 있습니다. 표시 여부만 바꾸는 토글은 스크립트 없이 아바타의 Advanced Settings에서 설정할 수 있습니다.

외형을 처리하는 코드는 모든 클라이언트에서 실행되지만 한 번만 실행할 로직은 착용자 쪽에서 처리합니다. 따라서 실행 비용이 큰 코드나 상태를 결정하는 코드는 앞의 착용자 확인을 통과했을 때만 실행합니다. 다른 클라이언트의 `CVRInput`에는 아바타를 보는 사용자의 입력이 들어 있으므로 입력 처리 역시 착용자의 클라이언트에서만 실행합니다.

UI는 UnityEvent의 영구 리스너를 통해 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 메서드에 연결합니다. 토글 상태나 액세서리 인덱스처럼 Inspector에서 설정하는 값을 저장할 비공개 필드에는 `[WasmSerialized]`를 붙입니다.

## 흔한 구현 실수 [#common-mistakes]

아바타 스크립트에서 월드 상태를 변경하거나 다른 콘텐츠의 트랜스폼 참조에 값을 쓰려 하면 범위 검사에서 거부됩니다. 다른 콘텐츠의 트랜스폼을 읽을 수 있는지도 바인딩별 범위 마스크에 따라 달라집니다.

아바타용 저장소 API가 없으므로 스크립트 상태는 아바타가 로드되어 있는 동안에만 유지됩니다. `OnApplicationQuit`, `OnGUI`, `OnApplicationFocus`도 아바타 스크립트에 전달되지 않으며, 받을 수 있는 이벤트는 [이벤트](/wasm/events/)에 정리되어 있습니다.

## 수록 예제 [#included-in-this-book]

[액세서리 토글](/wasm/examples/avatar/accessory-toggle/)에서는 현재 게임 빌드에서 쓸 수 있는 두 가지 방식을 다룹니다. Advanced Settings에서는 스크립트 없이 토글을 만들 수 있으며, 스크립트를 넣은 프롭을 아바타에 부착하는 방식으로도 액세서리를 전환해 모든 클라이언트에 같은 상태를 표시할 수 있습니다.

## 관련 문서 [#related]

접근 모델은 [권한과 접근 제어](/wasm/permissions/)에, 다른 클라이언트에 메시지를 보내는 방법은 [네트워킹](/wasm/networking/)에, 입력을 읽고 쓰는 규칙은 [CVR 입력](/wasm/api/cvr-input/)에 나와 있습니다.
