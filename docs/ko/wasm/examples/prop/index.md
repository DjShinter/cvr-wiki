---
title: 프롭 컨텍스트 예제
description: "프롭의 WASM 스크립트로 할 수 있는 일과 할 수 없는 일, 프롭에 적합한 구현 방식을 설명합니다."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

프롭 스크립트는 프롭을 로드한 모든 클라이언트에서 실행됩니다. 프롭 자신의 계층 구조에 대한 쓰기는 범위 검사를 통과하지만, 월드나 아바타 또는 다른 프롭에 대한 쓰기는 통과하지 못합니다. 프롭을 소환한 플레이어의 클라이언트는 소유자 컨텍스트가 `Self`이며 프롭을 제거할 수 있습니다. 프롭이 사라지면 스크립트 상태는 모두 초기화됩니다.

## 프롭 스크립트로 할 수 있는 일

프롭 스크립트는 자신의 계층 구조를 읽고 변경할 수 있습니다. Unity 생명 주기 및 물리 이벤트와 `OnPlayerJoined`, `OnPropSpawned`, `OnPropDespawned` 같은 게임 이벤트를 받습니다. 프롭 자체의 콜라이더에서 발생하는 `OnPlayerTriggerEnter(Player)`와 그 밖의 플레이어 트리거 및 충돌 이벤트도 받습니다.

프롭을 소환한 플레이어를 찾으려면 `Prop.GetCurrentProp().GetSpawner()`를 호출하세요. 현재 클라이언트가 프롭을 소환했는지만 확인하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 검사하세요. 프롭을 소환한 클라이언트의 스크립트는 자기 프롭에 `Prop.Destroy()`를 호출할 수 있습니다.

`LocalPlayer`와 `LocalPlayer.CharacterController`는 프롭과 월드에서 공통으로 바인딩됩니다. 따라서 점프대 같은 프롭으로 로컬 플레이어를 공중에 띄울 수 있습니다. 프롭은 `WasmScripting.Networking`으로 네트워크 메시지를 주고받고 `CVR.CVRInput`으로 현재 클라이언트의 사용자 입력을 읽을 수 있습니다. [프롭 스크립팅 가이드](../../prop-scripting.md)에서 프롭이 사용할 수 있는 기능을 멤버별로 확인하고, 조준과 클릭 입력 처리, 레이캐스트 방법을 살펴보세요.

## 프롭 스크립트로 할 수 없는 일

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 월드에만 바인딩됩니다. 프롭 모듈에서는 호출해도 아무 작업도 하지 않는 빈 스텁입니다. 월드 전용 Unity 타입(`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`)도 사용할 수 없습니다. 오브젝트 생성도 지원하지 않습니다. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()`와 모든 텍스처 생성자는 프롭에서 스텁으로 동작합니다.

`Prop.Destroy()` 바인딩에는 소유자 컨텍스트 `Self`가 필요합니다. 프롭을 소환한 플레이어의 VM과 월드 스크립트만 이 메서드를 호출할 수 있습니다. 프롭 스크립트는 프롭 루트 바깥의 트랜스폼을 바꿀 수 없으며, 입력을 변경하는 `CVRInput.Set*`도 월드 VM에서만 적용됩니다.

## 프롭에 적합한 구현 방식

`WasmUtils.GetOwnerContext()`로 프롭을 소환한 클라이언트인지 알 수 있습니다. 프롭을 소환한 플레이어의 클라이언트에서는 `Self`를, 나머지 클라이언트에서는 `Other`를 반환합니다. Inspector에서 프롭마다 설정하고 런타임으로 넘길 상태에는 `[WasmSerialized]`를 붙이세요. `prop.GetRootTransform()`과 `prop.GetRootObject()`는 호스트 호출이므로 `Start`에서 반환값을 캐시하세요.

네트워크 상태의 처리 권한은 프롭을 소환한 플레이어에게 주세요. 다른 클라이언트는 송신자가 이 플레이어인지 확인한 뒤에만 받은 메시지를 적용하게 하세요. 다른 클라이언트는 소환한 쪽보다 한참 늦게 프롭을 로드할 수 있으므로 `Start`에서 소환한 플레이어에게 현재 상태를 요청하세요.

## 자주 하는 실수

프롭이 사라지면 상태도 사라집니다. 다시 소환한 프롭에는 새 VM이 생기며 프롭에는 저장소 API가 없습니다.

`OnPropSpawned`는 이 클라이언트에 프롭이 소환될 때마다 발생합니다. 스크립트가 붙은 프롭이 시작될 때만 처리할 일은 `Start`에 넣으세요.

프롭에서 월드 전용 API를 호출하면 예외 없이 기본값이 반환되므로 버그를 놓치기 쉽습니다. 월드 코드를 옮기기 전에 [월드 컨텍스트](../world/index.md)의 목록을 확인하세요. `[DefaultExecutionOrder]`는 같은 VM의 WASM 비헤이비어끼리만 실행 순서를 정하므로 Unity와의 실행 순서는 조정할 수 없습니다.

## 이 문서에 포함된 예제

[주사위 굴리기](/wasm/examples/prop/dice-roller/)에서는 프롭을 소환한 플레이어가 주사위를 굴리고 모두가 같은 결과를 봅니다. 프롭을 나중에 로드한 플레이어는 현재 나온 눈을 요청합니다.

## 관련 문서

접근 모델은 [권한](/wasm/permissions/)에서, 프롭 이벤트의 시그니처는 [이벤트](/wasm/events/#prop-events)에서 확인하세요. 소유자에게 처리 권한을 주는 방식은 [네트워킹](/wasm/networking/)에서, 정확한 바인딩 이름은 [CVR 호스트 함수](/wasm/api/cvr-bindings/#prop)에서 확인할 수 있습니다.
