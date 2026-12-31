---
title: 아바타 컨텍스트 예제
description: "현재 게임 빌드에서 아바타의 WASM 스크립트로 할 수 있는 작업과 제약, 대체 구현 방식을 설명합니다."
tags: [wasm, examples, avatar]
sourceHash: "59af78422ee4"
---

아바타 스크립트는 착용자의 클라이언트뿐 아니라 해당 아바타를 로드하고 스크립트 실행을 허용한 모든 클라이언트에서 실행됩니다. 다른 플레이어가 아바타를 강제로 표시하지 않는 한, 기본 Scripts 콘텐츠 필터는 착용자가 그 플레이어 본인이거나 친구일 때만 스크립트 실행을 허용합니다([스크립트가 실행되는 클라이언트](/wasm/runtime-lifecycle#who-runs-your-code) 참고). 현재 게임 빌드에서 아바타 스크립트로 할 수 있는 일은 매우 제한적입니다. 아바타 자신의 자식 오브젝트를 포함해 Unity 오브젝트에 접근하는 거의 모든 호출이 실패합니다. 대개 아바타에 부착한 프롭에 스크립트를 배치하는 편이 좋으므로, 아바타에 스크립트를 적용하기 전에 아래 내용을 확인합니다.

## 현재 아바타에서 사용할 수 있는 기능 [#what-runs-on-an-avatar-today]

현재 게임 빌드(public-scripting 27800895)에서는 아바타 스크립트에 소유자가 없으며, 아바타 자신의 자식 오브젝트마저 다른 플레이어의 콘텐츠로 취급합니다. 따라서 Unity 오브젝트를 읽거나 변경하는 모든 호출에서 예외가 발생합니다. `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive`를 비롯해 거의 모든 Unity 멤버가 해당하며, `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController`의 설정자 같은 CVR 호출도 마찬가지입니다. 예외 메시지에는 멤버 이름과 이유가 표시됩니다. 예를 들어 읽기 작업에서는 `requires Any owner context, this script runs as None.`, 쓰기 작업에서는 `requires Self scope, the target object is ExternalContent.`가 표시되며 게임 로그에도 같은 문구가 남습니다.

다음 호출은 여전히 동작합니다.

| 아바타에서 동작하는 API | 참고 |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | 게임 로그에 기록됩니다. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` 및 `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 다른 읽기 접근자 | `Player.GetAllPlayers`, `GetRemotePlayers`, `GetNetworkId`를 포함합니다. `GetUsername`과 `GetUserId`는 사용할 수 없습니다. |
| `LocalPlayer.PlayerObject` 및 `LocalPlayer.CharacterController`의 읽기 접근자 | 설정자에서는 예외가 발생합니다. |
| `CVRInput` 읽기 | 항상 해당 클라이언트의 플레이어 입력입니다. |
| `Networking.SendMessage` 및 `Networking.OnReceiveMessage` | 동작하지만 아래의 주의 사항을 확인해야 합니다. |
| `WasmUtils.GetObjectContext()` | `Avatar`를 반환합니다. CCK가 스크립트를 빌드할 때 값이 정해집니다. |
| `WasmUtils.GetOwnerContext()` | 모든 클라이언트에서 `None`을 반환하므로 착용자와 아바타를 보는 다른 플레이어를 구분할 수 없습니다. |

착용자를 확인하려면 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 비교합니다. 두 호출 모두 아바타에서 동작합니다.

네트워킹 기능도 제약이 큽니다. 착용자와 다른 플레이어의 클라이언트에 로드된 아바타 복사본은 서로를 같은 오브젝트로 인식하지 않습니다. 이 때문에 착용자의 복사본에서 보낸 메시지는 다른 복사본에 전달되지 않으며, 착용자의 복사본으로 보낸 메시지도 도착하지 않습니다. 아바타를 보는 두 플레이어의 클라이언트끼리는 메시지를 주고받을 수 있습니다. 복사본을 서로 대응시키는 방식은 [네트워킹](/wasm/networking/#batching-and-flushing)에서 설명합니다.

[타입 레퍼런스](/wasm/api/types/)의 각 페이지에는 아바타에서 동작하는 멤버가 표시되어 있습니다. 에디터뿐 아니라 실제 게임에서도 아바타 스크립트를 테스트합니다.

## 아바타 스크립트의 설계상 동작 [#what-avatar-scripts-are-meant-to-do]

CCK 모듈의 정의에 따르면 아바타 스크립트는 착용자(`Self`)와 아바타를 보는 다른 플레이어(`Other`)를 구분하고 자신이 속한 아바타의 내부 오브젝트를 변경할 수 있습니다. 현재 게임 빌드에서는 아직 아바타 스크립트에 이 컨텍스트를 제공하지 않으므로, 다른 플레이어에게 보여 주거나 네트워크로 동기화할 기능은 프롭으로 구현하고 아바타 스크립트에서는 위 표의 호출만 사용합니다.

## 아바타 스크립트의 제약 [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings`, `World`는 월드 전용입니다. 아바타에서 호출하면 컴파일은 되지만 아무 동작도 하지 않고 기본값을 반환합니다. `OnWorldPermissionsChanged`는 다른 플레이어의 클라이언트에 로드된 아바타 복사본에서 실행되지 않습니다. 현재 게임 빌드에서는 착용자의 복사본에 월드 권한 선택 결과가 전달되지만 여전히 권한을 요청하거나 `FileStorage`를 사용할 수 없습니다([월드 권한](/wasm/world-permissions/#props-and-avatars) 참고). 오브젝트 생성(`Instantiate`, `AddComponent`, `new GameObject()` 등)과 `Graphics`, `ComputeShader`, `Input` 같은 월드 전용 Unity 타입도 마찬가지입니다. 앞에서 설명했듯 그 외에 Unity 오브젝트에 접근하는 모든 호출에서는 예외가 발생하므로 표의 호출만 사용합니다.

아바타 전용 저장소 API가 없으므로 상태는 아바타가 로드된 동안에만 유지됩니다. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnGUI`는 어떤 스크립트에서도 호출되지 않습니다(사용 가능한 이벤트는 [이벤트](/wasm/events/) 참고).

## 제약에 맞춘 구현 방식 [#working-with-these-limits]

표시 여부만 전환할 때는 스크립트가 필요 없습니다. 아바타의 Advanced Settings에서 오브젝트를 표시하거나 숨길 수 있고 게임이 모든 플레이어에게 상태를 동기화합니다.

눈에 보이거나 네트워크 동기화가 필요한 기능은 `CVR Attachment`로 아바타에 부착한 프롭에서 구현하는 편이 좋습니다. 프롭에서는 스크립트를 실행하는 모든 클라이언트가 프롭 자신의 자식 오브젝트에 `SetActive`를 사용할 수 있으며, `WasmUtils.GetOwnerContext()`로 소환한 플레이어를 구분할 수 있고 모든 스크립트 복사본에 메시지가 전달됩니다. [액세서리 토글](/wasm/examples/avatar/accessory-toggle/) 예제에서 이 방식을 사용합니다.

아바타에 스크립트를 배치한다면 스크립트 실행을 허용한 모든 클라이언트에서 실행된다는 점에 유의합니다. 한 번만 실행해야 하는 동작은 위에서 설명한 착용자 확인을 통과한 경우에만 실행합니다. `CVRInput`도 착용자의 클라이언트에서만 처리합니다. 다른 플레이어의 클라이언트에서는 그 플레이어의 입력을 읽기 때문입니다.

## 동작 테스트 [#test-it]

아바타를 업로드하거나 CCK에서 Build & Test로 로드한 뒤(로컬 클라이언트에서만 로드됨) 착용하고 [게임 로그](/logs/)에 설명된 방법으로 로그를 엽니다. 실패한 호출은 모두 로그에 예외를 남깁니다. 각 클라이언트에서 스크립트를 별도로 실행하므로 다른 플레이어에게 어떻게 보이는지 확인하려면 두 번째 클라이언트로 같은 인스턴스에 들어갑니다. 친구의 클라이언트에서는 다른 플레이어가 보는 스크립트 복사본을 확인할 수 있습니다. 친구가 아닌 클라이언트에서는 기본 Scripts 필터 설정을 사용하는 대부분의 플레이어에게 어떻게 보이는지 확인할 수 있으며, 이 경우 스크립트 복사본이 아예 로드되지 않습니다.

## 이 섹션의 예제 [#example-in-this-section]

[액세서리 토글](/wasm/examples/avatar/accessory-toggle/)에서는 현재 게임 빌드에서 액세서리를 전환하는 방법을 설명합니다. 스크립트가 필요 없는 Advanced Settings 토글과, 아바타에 부착한 프롭의 스크립트를 실행하는 다른 플레이어에게도 같은 액세서리를 표시하는 방법을 다룹니다.

## 관련 문서 [#related]

[권한과 접근 제어](/wasm/permissions/)에서는 접근 모델을, [네트워킹](/wasm/networking/)에서는 다른 클라이언트와 통신하는 방법을, [CVR 입력](/wasm/api/cvr-input/)에서는 입력 읽기 및 쓰기 규칙을 설명합니다.
