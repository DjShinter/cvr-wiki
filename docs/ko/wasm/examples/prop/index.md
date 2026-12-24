---
title: 프롭 컨텍스트와 예제
description: "프롭에서 WASM 스크립트가 사용할 수 있는 기능과 제약, 프롭에 적합한 구현 방법을 설명합니다."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

프롭을 로드한 모든 클라이언트에서 해당 프롭의 스크립트가 실행됩니다. 범위 검사를 통과하는 변경은 프롭 자체의 계층 구조에 한정되며, 월드나 아바타, 다른 프롭은 수정할 수 없습니다. 프롭을 소환한 플레이어의 클라이언트는 소유자 컨텍스트가 `Self`이므로 해당 프롭을 제거할 수 있습니다. 프롭이 사라질 때는 스크립트의 상태도 전부 초기화됩니다.

## 프롭 스크립트의 지원 기능 [#what-prop-scripts-can-do]

프롭 스크립트는 프롭 자체의 계층 구조를 읽고 변경할 수 있으며, Unity 생명 주기 및 물리 이벤트와 `OnPlayerJoined`, `OnPropSpawned`, `OnPropDespawned` 등의 게임 이벤트를 받습니다. 프롭의 콜라이더에서 발생하는 `OnPlayerTriggerEnter(Player)`와 그 밖의 플레이어 트리거 및 충돌 이벤트도 전달됩니다.

프롭을 소환한 플레이어는 `Prop.GetCurrentProp().GetSpawner()`로 찾고, 로컬 플레이어가 소환했는지만 확인하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 검사합니다. 프롭을 소환한 플레이어의 클라이언트에서는 스크립트가 해당 프롭에 `Prop.Destroy()`를 호출할 수 있습니다.

`LocalPlayer`와 `LocalPlayer.CharacterController`는 프롭과 월드에 공통으로 바인딩되므로, 점프대 같은 프롭으로 로컬 플레이어를 공중에 띄울 수 있습니다. 프롭 스크립트는 `WasmScripting.Networking`으로 네트워크 메시지를 주고받을 수 있고, `CVR.CVRInput`을 읽으면 현재 클라이언트의 사용자 입력을 확인할 수 있습니다. [프롭 스크립팅 가이드](../../prop-scripting.md)에는 프롭이 지원하는 기능 전체가 멤버별로 정리되어 있으며, 조준과 클릭 입력, 레이캐스트를 처리하는 방법도 나와 있습니다.

## 프롭 스크립트의 제약 [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 월드에만 바인딩되므로 프롭 모듈에서는 호출해도 아무 동작도 하지 않는 빈 스텁입니다. 월드 전용 Unity 타입(`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`)도 프롭에서는 사용할 수 없지만, `Graphics.DrawMeshInstanced` 오버로드 하나와 `RenderParams.lightProbeProxyVolume`은 예외입니다. 오브젝트 생성에 쓰이는 `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()`와 텍스처 생성자도 프롭에서는 스텁으로 동작합니다. 단, 게임의 Unity 2022 호환 임포트가 프롭에도 바인딩하는 `new PhysicMaterial(...)`과 인수 8개를 받는 `new Texture2D(...)` 오버로드는 사용할 수 있습니다.

`Prop.Destroy()` 바인딩에는 소유자 컨텍스트가 `Self`여야 한다는 조건이 있으므로, 프롭을 소환한 플레이어의 VM과 월드 스크립트만 호출할 수 있습니다. 프롭 스크립트는 프롭 루트 밖의 트랜스폼을 바꿀 수 없으며, 입력을 변경하는 `CVRInput.Set*`는 월드 VM에서만 적용됩니다.

## 프롭 스크립트의 구현 방식 [#patterns-that-work]

`WasmUtils.GetOwnerContext()`는 프롭을 소환한 플레이어의 클라이언트에서 `Self`를, 나머지 클라이언트에서 `Other`를 반환하므로 어느 쪽에서 실행 중인지 확인할 수 있습니다. Inspector에서 프롭별로 설정한 상태를 런타임에도 사용하려면 해당 필드에 `[WasmSerialized]`를 붙입니다. `prop.GetRootTransform()`과 `prop.GetRootObject()`는 호스트 호출이므로 `Start`에서 반환값을 캐시합니다.

네트워크 상태의 처리 권한은 프롭을 소환한 플레이어에게 맡기고, 다른 클라이언트에서는 송신자가 해당 플레이어인지 확인한 뒤에만 받은 메시지를 적용합니다. 다른 클라이언트에서는 프롭이 한참 뒤에 로드될 수도 있으므로, `Start`에서 프롭을 소환한 플레이어에게 현재 상태를 요청하도록 구성합니다.

## 자주 발생하는 구현 실수 [#common-mistakes]

프롭이 사라지면 기존 상태도 사라집니다. 프롭을 다시 소환하면 새 VM이 만들어지며, 프롭에는 상태를 보존할 저장소 API가 없습니다.

`OnPropSpawned`는 스크립트가 속한 프롭뿐 아니라 현재 클라이언트에 소환되는 모든 프롭에 대해 발생합니다. 스크립트가 속한 프롭의 시작 시점에 처리할 동작은 `Start`에 둡니다.

프롭에서 월드 전용 API를 호출하면 예외 없이 기본값이 반환되어 버그를 알아차리기 어려우므로 월드 코드를 포팅하기 전에 [월드 컨텍스트](../world/index.md)의 목록을 확인합니다. `[DefaultExecutionOrder]`는 같은 VM 안에서 WASM 비헤이비어의 실행 순서만 정하며, Unity와의 상대적인 실행 순서는 바꿀 수 없습니다.

## 프롭 예제 [#included-in-this-book]

[주사위 굴리기](/wasm/examples/prop/dice-roller/)에서는 프롭을 소환한 플레이어가 주사위를 굴리면 모두에게 같은 눈이 표시되며, 프롭을 나중에 로드한 플레이어는 현재 눈을 요청합니다.

## 관련 문서 [#related]

프롭의 접근 모델은 [권한](/wasm/permissions/), 프롭 이벤트의 시그니처는 [이벤트](/wasm/events/#prop-events)에서 다룹니다. 소유자에게 처리 권한을 두는 방식은 [네트워킹](/wasm/networking/)에, 정확한 바인딩 이름은 [CVR 호스트 함수](/wasm/api/cvr-bindings/#prop)에 나와 있습니다.
