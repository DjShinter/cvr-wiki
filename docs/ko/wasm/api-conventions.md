---
title: API 규칙
description: CVR 타입에서 Get과 Set 메서드를 쓰고 Unity 타입에서는 속성을 유지하는 이유와 WASM API에서 바뀐 부분을 설명합니다.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR API의 `Get*()`과 `Set*()` 메서드는 호출할 때마다 상호 운용을 위한 마샬링 비용이 든다는 점을 드러냅니다. UnityEngine과 라이브러리 API에서는 평소처럼 속성을 사용합니다. 비공개 테스트 중에는 제공하는 API가 계속 바뀌며, 때로는 기존 코드와 호환되지 않는 변경도 생깁니다. 속성으로 쓰던 API가 메서드로 바뀌었다면 이 페이지에서 확인하세요.

## CCK 4.0.3-Preview.2-WASM 기준 스크립트 API

### CVR 타입에서 메서드를 쓰는 경우

래핑된 호스트 오브젝트를 반환하거나 VM 경계를 넘는 API는 모두 메서드입니다.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

호출할 때마다 호스트와 게스트 사이에서 데이터를 마샬링하기 때문입니다. 속성을 읽는 코드와 달리 메서드 호출은 별도 작업이 일어난다는 점을 드러냅니다. 덕분에 `player.Username`을 반복문에서 빠르게 읽으면서 매번 호스트를 왕복한다는 사실을 놓치는 일을 줄일 수 있습니다.

### 남아 있는 레거시 속성

아직 옮겨지지 않은 CVR 타입도 있습니다. `CVR.Portal`에는 여전히 몇 가지 속성이 있습니다.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World`에도 `Name`과 `ContentId`가 속성으로 남아 있으며, 이후 프리뷰에서 `Get*()` 메서드로 바뀔 수 있습니다. 현재 public-scripting 2026-11-28 게임 빌드(빌드 27001621)에서는 `World`의 호스트 함수 세 개가 모두 `NotImplementedException`을 던집니다.

### 기존 방식을 유지하는 UnityEngine 및 TMPro

Unity 코드는 속성을 사용하며, 바인딩에서도 기존 속성을 그대로 제공합니다.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

범위를 검사하는 Unity 속성은 바인더에서 설정자 사용을 제한합니다. 값을 쓰려면 대개 `CVRScriptScopeContext.Self`가 필요합니다. 자세한 내용은 [권한의 기본 원칙](permissions.md#rules-of-thumb)을 참고하세요.

## `WasmScripting`의 정적 타입

각종 헬퍼는 `WasmScripting` 네임스페이스의 정적 클래스로 제공됩니다. CCK 스텁이며 `Assembly-CSharp.dll`로 컴파일됩니다.

| 타입 | 멤버 |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (현재 게임 빌드에서 실제 플레이어를 반환하지 않는 자리 표시자, [네트워킹](networking.md#authority-patterns) 참고), `Ping` (속성), `GetServerStartTime()`, `GetServerUptime()`, `OnReceiveMessage` 델리게이트. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. `CanUseFileStorage`와 `RequestUseFileStorage` 헬퍼는 제공하지 않으므로 `WorldPermissions.Request`를 직접 호출하세요. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, `CurrentPermissions` 정적 속성. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (호스트 임포트 없이 게스트 모듈에서 처리), `GetScopeContext(UnityEngine.Object)`와 `GetOwnerContext()` (둘 다 호스트에서 처리). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | 네트워크 메시지를 바이너리 형식으로 구성합니다. [BufferReader와 BufferWriter](api/buffer-reader-writer.md)를 참고하세요. |

`CVR` 네임스페이스에도 정적 타입이 있습니다.

| 타입 | 멤버 |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | 로컬 플레이어의 이동, 중력, 점프, 텔레포트, 속도를 제어합니다. `TeleportTo`, `SetPosition`, `SetVelocity` 같은 이동 메서드는 이제 여기에서 제공합니다. [LocalPlayer.CharacterController](api/character-controller.md)를 참고하세요. |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. 월드 전용입니다. |
| `CVR.CVRInput` | 입력값과 입력 오버라이드를 제공합니다. [CVRInput](api/cvr-input.md)을 참고하세요. |

## 리스트와 배열은 복사본으로 반환

`Dropdown.options`, `Mesh.vertices`, `Renderer.materials`처럼 리스트나 배열을 반환하는 바인딩 속성이나 메서드는 매번 새 복사본을 돌려줍니다. 평소 Unity 코드에서 하던 대로 복사본을 수정해도 (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) 게임에는 아무 변화가 없습니다. 값을 변수에 담아 수정한 뒤 다시 대입하거나 (`renderer.materials = mats;`), 타입이 제공하는 수정 메서드를 사용하세요 (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). 단, 리스트 안의 오브젝트는 다릅니다. 각 `Dropdown.OptionData`는 실제 오브젝트를 가리키는 핸들이어서 직접 수정할 수 있습니다.

## 제거되거나 옮겨진 API

`BufferReaderWriter`는 제거되었습니다. 쓸 때는 `BufferWriter`를, 읽을 때는 `BufferReader`를 사용하세요. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` 등 이동 관련 메서드는 `LocalPlayer.CharacterController`로 옮겨졌습니다.

사용자 이름을 읽는 데는 `AccessUserIdentity` 권한이 필요하지 않습니다. 이 월드 권한은 `GetUserId()`를 호출할 때만 필요합니다.

## API가 옮겨졌는지 확인하기

이전에 컴파일되던 호출에서 `error CS1061: 'Player' does not contain a definition for 'Username'` 오류가 나면 다음 순서로 확인하세요.

1. 이 페이지에서 변경된 이름을 확인하세요 (`GetUsername()`).
2. CCK 스텁을 확인하세요 (`CVR.Player`, `WasmScripting.Networking`과 `Assembly-CSharp.dll`에 있는 다른 스텁 클래스). 게스트에서 호출할 수 있는 API는 이 스텁을 기준으로 확인할 수 있습니다.
3. 그래도 확실하지 않으면 게임의 CVR 바인더 클래스 (`PlayerBindings`, `PropBindings` 등)에서 호스트 임포트를 찾아보세요. 임포트 이름은 게스트 API를 따르므로 `player.GetUsername()`에 해당하는 이름은 `Player_fn_GetUsername_1`입니다.

## 관련 문서

[CVR 호스트 함수](api/cvr-bindings.md)에는 WASM 모듈이 임포트하는 바인더 이름이 나와 있습니다. 전체 작업 흐름은 [WASM 스크립트 작성하기](authoring.md)에서, 속성을 읽을 때 예외가 발생하는 이유는 [권한](permissions.md)에서 확인하세요.
