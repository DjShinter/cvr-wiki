---
title: 아바타 컨텍스트 예제
description: "현재 게임 빌드에서 아바타의 WASM 스크립트로 할 수 있는 일과 할 수 없는 일, 그리고 제약이 있을 때 쓸 수 있는 방법을 설명합니다."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

아바타 스크립트는 착용자의 클라이언트를 포함해 아바타를 로드한 모든 클라이언트에서 실행됩니다. 아바타 모듈은 프롭과 같은 바인딩 목록을 사용하므로 `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 빈 스텁입니다. 현재 게임 빌드에서는 아바타 루트에 스크립트 컨텍스트 자체가 할당되지 않으므로 접근 검사를 거치는 호출은 모두 예외를 던집니다. 아바타에 스크립트를 넣기 전에 다음 절을 읽으세요.

## 4.0.3-Preview.2-WASM에서의 동작

현재 게임 빌드에서 `CVRScriptContext`는 `CVRSpawnable` 루트(프롭)와 `CVRWorld` 루트(월드)에만 컨텍스트를 할당합니다. 아바타 루트(`CVRAvatar`)는 오브젝트 컨텍스트와 소유자 컨텍스트 모두 `None`입니다. 따라서 접근 검사를 거치는 바인딩은 모두 `WasmAccessDeniedException`을 던집니다. `None`은 `Any`를 포함해 어떤 소유자 조건도 충족하지 못합니다.

`Debug.Log*`, `Object.ToString`, `Object.GetHashCode`를 제외한 모든 Unity 멤버가 접근 검사를 거칩니다. 따라서 `transform.position`, `Time.time`, `GetComponent`는 모두 예외를 던집니다. `Player.GetUsername`, `LocalPlayer.Respawn`, `Avatar.SetCollisionExcludeLayers`처럼 접근 검사가 있는 CVR 호출도 마찬가지입니다. 아바타 내부 오브젝트는 `Self` 범위로 인식되지 않으므로 아바타의 자식에 `GameObject.SetActive`를 호출하는 등의 쓰기 작업은 거부됩니다. `WasmUtils.GetOwnerContext()`는 `None`을 반환하며, `Self`나 `Other`로 구분할 수 없습니다.

접근 검사를 거치지 않는 호출은 실행할 수 있습니다. `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, 그리고 `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 나머지 접근자가 여기에 해당합니다. `LocalPlayer.PlayerObject`와 `LocalPlayer.CharacterController`의 접근자, `CVRInput` 읽기도 가능합니다. `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`는 둘 다 접근 검사를 거치지 않으므로 반환값을 비교해 착용자를 구분할 수 있습니다.

`Networking` 호출은 실행되지만 착용자와 다른 클라이언트를 연결할 수는 없습니다. 네트워크 ID는 루트 오브젝트 이름에서 정해집니다. 착용자의 클라이언트에서 플레이어 오브젝트 이름은 `_PLAYERLOCAL`이고, 다른 클라이언트에서는 착용자의 사용자 ID가 이름으로 쓰입니다. 그래서 착용자의 아바타 복사본만 다른 네트워크 ID를 갖습니다. 착용자가 보낸 메시지는 다른 복사본에 도달하지 않고, 착용자의 복사본으로 보낸 메시지도 도착하지 않습니다. ID가 어떻게 쓰이는지는 [네트워킹](/wasm/networking/#batching-and-flushing)에서 확인하세요.

[타입 레퍼런스](/wasm/api/types/)의 각 페이지에는 아바타에서 실행할 수 있는 멤버가 표시되어 있습니다. 아바타 스크립트에 의존하는 기능은 현재 클라이언트에서 먼저 시험해 보세요. 이 페이지의 나머지 내용과 예제에서는 아바타 컨텍스트가 연결되면 사용할 수 있도록 설계된 방식을 설명합니다.

## 아바타 스크립트가 지원하도록 설계된 기능

아래는 설계상 지원하는 기능입니다. 현재 게임 빌드에서는 아래 계층 구조 관련 호출이 예외를 던지며, `WasmUtils.GetOwnerContext()`는 모든 클라이언트에서 `None`을 반환합니다.

아바타 스크립트는 자기 계층 구조에 속한 `transform`과 자식 `GameObject`, 그리고 그 컴포넌트를 읽고 변경합니다. Unity 생명 주기 이벤트(`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`)와 자체 콜라이더의 트리거 및 충돌 이벤트에 반응합니다. `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange`(인스턴스 소유자가 바뀌면 발생하지만, 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다), `OnInputReady` 같은 CVR 게임 이벤트도 받을 수 있습니다.

착용자는 `WasmUtils.GetOwnerContext()`로 구분하도록 설계되어 있습니다. 착용자의 클라이언트에서는 `Self`를, 아바타를 보는 다른 클라이언트에서는 `Other`를 반환하는 방식입니다. 네트워크 메시지는 `WasmScripting.Networking`으로 주고받습니다. 현재 게임 빌드에서는 이 API로 착용자의 복사본과 다른 복사본을 연결할 수 없습니다. 입력을 읽는 데는 `CVR.CVRInput`을 쓰며, 값은 항상 로컬 사용자의 입력입니다. `CVRInput.Set*`로 입력을 써도 월드 VM에서만 적용됩니다.

## 아바타 스크립트로 할 수 없는 일

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 아바타에 바인딩되지 않으므로 호출해도 아무 작업도 하지 않습니다. 월드 전용 Unity 타입(`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`)도 사용할 수 없습니다.

아바타 루트 바깥의 오브젝트를 바꾸려 하면 범위 검사를 통과하지 못합니다. `OnWorldPermissionsChanged`는 월드 VM에서만 발생하므로 아바타 스크립트에서는 받을 수 없습니다.

## 제약에 맞춰 작업하기

현재 게임 빌드에서 아바타의 `WasmUtils.GetOwnerContext()`는 `None`이므로 `== Self` 조건은 항상 거짓입니다. 착용자를 구분하려면 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 `Start`에서 한 번 비교하고 결과를 캐시하세요.

외형을 바꾸거나 네트워크로 동기화하는 기능은 프롭에서 구현하는 편이 좋습니다. `CVR Attachment`로 아바타에 부착한 프롭은 자기 자식에 `SetActive`를 호출하고 클라이언트 간에 상태를 동기화할 수 있습니다. 단순히 표시 여부만 바꾸려면 아바타의 Advanced Settings를 사용하세요. 스크립트 없이 설정할 수 있습니다.

외형을 표시하는 코드는 모든 클라이언트에서 실행되고, 한 번만 실행해야 하는 로직은 착용자 쪽에서 처리하세요. 비용이 큰 코드나 상태를 결정하는 코드는 위의 착용자 확인을 통과할 때만 실행하세요. 입력도 마찬가지입니다. 아바타를 보는 다른 클라이언트의 `CVRInput`에는 그 클라이언트의 입력이 담기므로 착용자만 입력에 반응하도록 하세요.

영구 UnityEvent로 UI를 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 메서드에 연결하세요. 토글 상태나 액세서리 인덱스처럼 Inspector에서 설정하는 값을 담는 비공개 필드에는 `[WasmSerialized]`를 붙이세요.

## 자주 하는 실수

아바타 스크립트에서 월드 상태를 바꾸려 하면 범위 검사에서 실패합니다. 다른 콘텐츠의 트랜스폼 레퍼런스를 가지고 있어도 같은 이유로 값을 쓸 수 없습니다. 읽을 수 있는지도 각 바인딩의 범위 마스크에 따라 달라집니다.

아바타에는 저장소 API가 없으므로 상태는 아바타가 로드된 동안에만 유지됩니다. `OnApplicationQuit`, `OnGUI`, `OnApplicationFocus`도 전달되지 않습니다. 아바타에서 받을 수 있는 이벤트는 [이벤트](/wasm/events/)에서 확인하세요.

## 이 문서에 포함된 예제

[액세서리 토글](/wasm/examples/avatar/accessory-toggle/)에서는 현재 게임 빌드에서 액세서리를 전환하는 두 가지 방법을 보여 줍니다. Advanced Settings에서 스크립트 없이 토글을 만들거나, 스크립트를 넣은 프롭을 아바타에 부착해 모든 클라이언트에서 같은 상태를 보이게 할 수 있습니다.

## 관련 문서

접근 모델은 [권한](/wasm/permissions/)에서, 다른 클라이언트에 메시지를 보내는 방법은 [네트워킹](/wasm/networking/)에서, 입력 읽기와 쓰기 규칙은 [CVR 입력](/wasm/api/cvr-input/)에서 확인하세요.
