---
title: API 규칙
description: "ChilloutVR WASM API: CVR 타입의 Get과 Set 메서드, Unity 타입의 속성, 임포트할 네임스페이스, 리스트 복사본."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

WASM API의 CVR 타입은 `Get`과 `Set` 메서드를 사용하고, Unity 타입은 기존 Unity의 속성을 그대로 사용합니다. 이 문서에서는 각 API의 사용 방식과 임포트할 네임스페이스, 일반 Unity 코드와 동작이 다른 부분, 최근 CCK 릴리스에서 변경된 이름을 설명합니다. 아직 비공개 테스트 중에 API가 바뀌므로 이전에 컴파일되던 호출에서 컴파일 오류가 발생하면 이 문서를 확인합니다.

## CVR 타입의 메서드 [#methods-on-cvr-types]

CVR 타입(`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` 등)에서 게임 데이터를 반환하는 멤버는 대부분 메서드입니다. 따라서 코드를 읽을 때 호출할 때마다 게임에 값을 요청한다는 사실을 쉽게 알 수 있습니다. 루프에서 같은 읽기 접근자를 반복 호출하지 말고 프레임마다 한 번 값을 읽어 지역 변수에 저장합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

이 스크립트는 월드와 프롭에서 동작합니다. 아바타 스크립트에서는 `GetUsername()`과 `root.position`에서 예외가 발생합니다([아바타 스크립트](permissions.md#avatar-scripts) 참조).

일부 속성도 남아 있습니다. `LocalPlayer.PlayerObject`와 `Networking.Ping`은 값을 읽을 때마다 게임에 요청하는 속성입니다. `Portal`에는 `Spawner`, `RootObject`, `RootTransform` 속성과 함께 `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()`, `IsAnchored()` 메서드가 있습니다. `World`에는 `World.GetCurrentWorld()`와 `Name`, `ContentId` 속성이 있지만 현재 게임 빌드에서는 월드 스크립트에서도 세 가지 모두 실패합니다. 게임에서 `NotImplementedException`이 발생하고 스크립트에는 `WasmRemoteException`으로 전달되며 메시지는 `The method or operation is not implemented.`입니다.

## Unity 타입의 속성 [#properties-on-unity-types]

바인딩된 Unity 타입은 기존 속성과 메서드를 그대로 제공합니다. 예를 들어 `transform.position`, `rigidbody.mass`, `light.color`, `text.text`(`TextMeshProUGUI`의 속성)를 사용할 수 있습니다. 접근할 때마다 게임을 호출하며, 설정자는 스크립트가 속한 콘텐츠 안의 오브젝트에서만 동작합니다([스크립트의 접근 범위](permissions.md#reading-and-changing) 참조). 모든 Unity 멤버가 바인딩되는 것은 아니므로 사용하기 전에 [타입 레퍼런스](/wasm/api/types/)를 확인합니다.

`Vector3`, `Quaternion`, `Color`, `Matrix4x4`, `Mathf`와 같은 값 타입은 모듈 내부에서만 처리되므로 수학 연산 중에 게임을 호출하는 비용이 발생하지 않습니다.

## 임포트할 네임스페이스 [#namespaces-to-import]

모든 스크립트는 `using CVR;`와 `using WasmScripting;`으로 시작하고 API 타입 이름에 네임스페이스 접두사를 붙이지 않습니다. `Networking`과 `SendType`처럼 Unity 에디터와 모듈에서 네임스페이스가 다른 타입이 있으므로, 한쪽에서 동작하는 정규 이름이 다른 쪽에서는 컴파일되지 않을 수 있습니다.

| 타입 | 용도 |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)`와 `Span<byte>`를 받는 동일한 오버로드, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` 및 `OnReceiveMessage` 델리게이트를 제공합니다. 현재 게임 빌드에서 `GetServerStartTime()`는 0을 반환하므로 `GetServerUptime()`은 현재 Unix 시간을 밀리초 단위로 반환하며, `GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. [네트워킹](networking.md)을 참조합니다. |
| `BufferWriter`, `BufferReader` | 네트워크 메시지를 패킹하고 언패킹합니다. [BufferReader와 BufferWriter](api/buffer-reader-writer.md)를 참조합니다. |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. 플레이어가 허용한 뒤 월드 스크립트에서만 사용할 수 있습니다. [파일 저장소](file-storage.md)를 참조합니다. |
| `WorldPermissions` | `Request(WorldPermissions)`와 `CurrentPermissions`. 월드 스크립트 전용입니다. [월드 권한](world-permissions.md)을 참조합니다. |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. 월드 스크립트 전용입니다. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)`, `GetObjectContext()`. 마지막 메서드는 게임에 요청하지 않고 빌드 대상 콘텐츠 유형을 반환합니다. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | 로컬 플레이어의 이동, 중력, 점프, 텔레포트, 속도. [LocalPlayer.CharacterController](api/character-controller.md)를 참조합니다. |
| `CVRInput` | 로컬 플레이어의 입력과 월드에서의 입력 오버라이드. [CVR 입력](api/cvr-input.md)을 참조합니다. |

`Avatar`는 `CVR.Avatar`와 `UnityEngine.Avatar`에 모두 존재하므로 두 네임스페이스를 임포트한 상태에서 `Avatar`만 쓰면 컴파일 오류(`CS0104`)가 발생합니다. 위 예제처럼 `using Avatar = CVR.Avatar;`를 추가합니다.

## 리스트와 배열의 복사본 [#lists-and-arrays-are-copies]

`Dropdown.options`, `Mesh.vertices`, `Renderer.materials`처럼 리스트나 배열을 반환하는 바인딩 멤버는 호출할 때마다 새 복사본을 반환합니다. `dropdown.options.Add(...)`나 `mesh.vertices[0] = ...`처럼 복사본을 수정해도 게임에는 변경이 반영되지 않습니다. 값을 변수에 담아 수정한 뒤 다시 대입하거나(`renderer.materials = mats;`), 해당 타입이 제공하는 메서드로 수정합니다(`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). 다만 리스트 안의 오브젝트는 다릅니다. `Dropdown.OptionData` 같은 요소는 실제 오브젝트를 가리키는 참조이므로 그 자리에서 수정해도 변경이 반영됩니다.

## 컴파일되지만 동작하지 않는 호출 [#calls-that-compile-but-do-nothing]

`Debug.DrawLine`과 `Debug.DrawRay`는 컴파일되지만 아무것도 그리지 않습니다. 월드 전용 호출은 프롭과 아바타 스크립트에서도 컴파일되지만 기본값을 반환합니다([WASM 스크립트 실행 방식](architecture.md#what-only-world-scripts-can-call) 참조). `CVR.CVRClone`의 모든 멤버처럼 CCK WASM 모듈에 선언되어 있어도 게임에 바인딩되지 않은 멤버가 있습니다. 해당 목록은 [노출되지 않은 API](api/not-exposed.md)에 나와 있습니다.

## 위치나 이름이 바뀐 API [#names-that-have-moved]

`BufferReaderWriter`가 제거되었으므로 쓰기에는 `BufferWriter`를, 읽기에는 `BufferReader`를 사용합니다. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` 등의 이동 관련 메서드는 `LocalPlayer.CharacterController`로 옮겨졌습니다. `player.Username`처럼 이전에 속성이었던 플레이어 데이터는 이제 `player.GetUsername()`과 같은 메서드로 읽습니다.

사용자 이름을 읽는 데에는 권한이 필요하지 않습니다. `GetUserId()`에만 월드 권한 `AccessUserIdentity`가 필요하며, 권한이 없으면 모든 자리가 0인 ID를 반환합니다.

이전에 컴파일되던 호출에서 `error CS1061: 'Player' does not contain a definition for 'Username'`과 같은 오류가 발생하면 우선 같은 이름의 메서드 형태(`GetUsername()`)를 찾아봅니다. 그다음 [타입 레퍼런스](/wasm/api/types/)의 해당 타입 페이지를 확인하거나 [스크립트 검증기](validator.mdx)에 스크립트를 붙여 넣으면 실제로 제공되는 멤버의 목록과 가장 비슷한 멤버의 제안을 확인할 수 있습니다.

## 관련 문서 [#related]

CVR의 모든 호출과 사용 규칙은 [CVR API](api/cvr-bindings.md)에, 스크립트 클래스의 작성 규칙은 [WASM 스크립트 작성](authoring.md)에, 호출에서 예외가 발생할 수 있는 이유는 [스크립트의 접근 범위](permissions.md)에 나와 있습니다.
