---
title: 프롭 컨텍스트와 예제
description: "프롭의 WASM 스크립트에서 사용할 수 있는 기능과 제약, 적합한 구현 방식을 설명합니다."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

프롭 스크립트는 소환한 플레이어의 클라이언트를 비롯해 해당 프롭을 로드하고 스크립트 실행을 허용한 모든 클라이언트에서 실행됩니다(기본적으로 소환한 플레이어와 그 친구들). 스크립트가 속한 프롭 내부의 오브젝트만 변경할 수 있으며, 소환한 플레이어의 클라이언트에서 실행 중인지 확인할 수 있습니다. 프롭이 삭제되면 스크립트의 상태도 모두 사라집니다.

## 프롭 스크립트의 지원 기능 [#what-prop-scripts-can-do]

프롭 스크립트는 자신의 프롭 루트 아래에 있는 오브젝트의 상태를 읽고 변경할 수 있습니다. Unity 생명 주기 및 물리 이벤트, `OnPlayerJoined`, `OnPropSpawned`, `OnPropDespawned` 등의 게임 이벤트와 프롭 자체 콜라이더에서 발생하는 `OnPlayerTriggerEnter(Player)` 및 그 밖의 플레이어 트리거, 충돌 이벤트를 받습니다.

프롭을 소환한 플레이어를 찾으려면 `Prop.GetCurrentProp().GetSpawner()`를 호출합니다. 현재 실행 중인 스크립트가 소환한 플레이어의 클라이언트에 있는지 확인하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 검사합니다. 소환한 플레이어의 클라이언트에서는 `Self`, 다른 모든 클라이언트에서는 `Other`입니다. 소환한 플레이어의 클라이언트에서는 `Prop.Destroy()`로 해당 프롭을 삭제할 수 있습니다.

프롭에서도 `LocalPlayer`와 `LocalPlayer.CharacterController`를 사용할 수 있어 점프대 같은 프롭으로 로컬 플레이어를 공중에 띄울 수 있습니다. `Networking`으로 네트워크 메시지를 주고받을 수 있으며, 소환된 동일 프롭의 각 클라이언트가 다른 클라이언트에서 보낸 메시지를 받습니다. `CVR.CVRInput`을 읽으면 항상 현재 클라이언트의 플레이어 입력값을 얻습니다. [프롭 스크립팅 가이드](../../prop-scripting.md)에서는 각 기능과 조준, 클릭 입력 읽기, 레이캐스트 방법을 다룹니다.

## 프롭 스크립트의 제약 [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 월드 전용입니다. 프롭에서도 호출 코드는 컴파일되지만 오류 없이 아무 동작도 하지 않고 기본값을 반환합니다. 오브젝트 생성도 월드 전용입니다. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()`와 대부분의 `Texture2D` 생성자는 프롭에서 아무 동작도 하지 않습니다. 오브젝트를 반환해야 하는 호출은 `null`이 아닌 값을 반환하지만 요청한 오브젝트는 아닙니다. 프롭에 필요한 요소를 모두 Unity에서 미리 구성하고 `SetActive`로 각 부분을 활성화하거나 비활성화합니다. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`과 `Graphics` 호출도 월드 전용이므로 플레이어 입력은 `CVRInput`으로 읽으며 `Input`을 사용하지 않습니다. 프롭에서도 실행되는 예외는 `new PhysicMaterial(...)`, 인수 8개를 받는 `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` 그리고 인수 12개를 받는 `Graphics.DrawMeshInstanced`(마지막 인수는 `LightProbeProxyVolume`)입니다. [타입 레퍼런스](/wasm/api/types/)의 각 페이지에서 프롭에서 실행 가능한 멤버를 확인할 수 있습니다.

`Prop.Destroy()`는 소환한 플레이어의 클라이언트에서만 동작합니다. 다른 클라이언트에서는 소유자 컨텍스트가 `Self`여야 한다는 메시지와 함께 예외가 발생합니다. 프롭 스크립트는 자체 프롭 밖에 있는 오브젝트(월드, 아바타, 다른 프롭)를 변경할 수 없습니다. 플레이어 입력을 변경하는 것은 월드 스크립트에서만 가능하므로 `CVRInput.Set*`도 프롭에서는 효과가 없습니다.

## 프롭 스크립트의 구현 방식 [#patterns-that-work]

로컬 플레이어가 프롭을 소환했는지 확인하려면 `WasmUtils.GetOwnerContext()`를 `Start`에서 한 번 호출합니다. Inspector에서 설정할 비공개 필드에는 `[SerializeField]`를 붙입니다. `[WasmSerialized]`만 붙이면 Unity에서 필드가 표시되지 않고 저장도 하지 않으므로 코드에서 지정한 값이 유지됩니다. `prop.GetRootTransform()`과 `prop.GetRootObject()`는 매 프레임 호출할 필요 없이 `Start`에서 반환값을 캐시합니다.

모두에게 같은 상태를 표시해야 한다면 소환한 플레이어에게 처리 권한을 부여하고 다른 클라이언트에서는 송신자를 검사한 뒤에만 수신한 메시지를 적용합니다. 다른 플레이어의 클라이언트에서는 프롭이 소환한 쪽보다 한참 늦게 로드될 수 있으므로 해당 클라이언트의 `Start`에서 소환한 플레이어에게 현재 상태를 요청합니다.

## 자주 발생하는 구현 실수 [#common-mistakes]

프롭을 삭제하면 상태가 사라집니다. 프롭을 다시 소환하면 초기 상태부터 시작하며 프롭에는 저장소 API가 없습니다.

`OnPropSpawned`는 스크립트가 속한 프롭의 소환만을 의미하지 않습니다. 스크립트가 실행되는 동안 소환되는 모든 프롭에 대해 발생하므로 자신의 프롭이 처음 실행될 때 처리할 동작에는 `Start`를 사용합니다.

프롭에서 월드 전용 기능을 호출하면 예외가 발생하지 않고 기본값이 반환되어 버그를 알아차리기 어려울 수 있습니다. 월드 코드를 포팅하기 전에 [월드 컨텍스트](../world/index.md)의 목록을 확인합니다. `[DefaultExecutionOrder]`도 빌드는 되지만 현재 CCK에서는 효과가 없으므로 실행 순서가 중요하다면 한 스크립트에서 다른 스크립트를 호출합니다.

## 동작 테스트 [#test-it]

현재 게임 빌드에서는 Build & Test로 프롭을 소환할 수 없습니다. ChilloutVR에는 "Loading local test prop"이 표시되지만 아무것도 나타나지 않습니다. 프롭을 업로드하고 소환합니다. 소환한 플레이어에게만 보이는 동작은 로컬 클라이언트에서 확인할 수 있습니다. 동기화되는 기능을 확인하려면 다른 클라이언트로 같은 인스턴스에 입장해 한쪽에서 프롭을 소환하고 다른 쪽에 무엇이 표시되는지 확인합니다. 다른 클라이언트가 다시 입장했을 때도 확인합니다. 친구인 계정을 사용하거나 두 번째 클라이언트의 프롭 Scripts 필터를 Show로 설정해야 해당 클라이언트에서 프롭 스크립트가 실행됩니다.

## 프롭 예제 [#examples-in-this-section]

[주사위 굴리기](/wasm/examples/prop/dice-roller/)에서는 프롭을 소환한 플레이어가 주사위를 굴리면 모두에게 같은 결과가 표시되며, 나중에 프롭을 로드한 플레이어는 현재 주사위 눈을 요청합니다.

## 관련 문서 [#related]

[권한](/wasm/permissions/)에서 접근 모델을, [이벤트](/wasm/events/#prop-events)에서 프롭 이벤트의 시그니처를 다룹니다. 소환한 플레이어에게 처리 권한을 두는 방식은 [네트워킹](/wasm/networking/), `Prop` 멤버는 [CVR API](/wasm/api/cvr-bindings/#prop)에 나와 있습니다.
