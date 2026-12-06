---
title: API 규칙
description: CVR API에서 Get과 Set 메서드를 쓰는 이유, Unity API의 속성 접근 규칙, WASM API에서 이전되거나 제거된 항목을 설명합니다.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR API는 호출할 때마다 상호 운용을 위한 마샬링 비용이 든다는 점이 드러나도록 `Get*()`과 `Set*()` 메서드를 명시적으로 제공하며, UnityEngine과 라이브러리 API는 기존 방식대로 속성을 사용합니다. 비공개 테스트 중에는 제공되는 API가 계속 달라지고 기존 코드와 호환되지 않는 변경도 때때로 들어가므로, 속성으로 쓰던 API가 메서드로 바뀌었다면 이 문서에서 변경된 이름을 확인할 수 있습니다.

## CCK 4.0.3-Preview.2-WASM 기준 스크립트 API [#author-facing-surface-as-of-cck-403-preview2-wasm]

### CVR 타입의 메서드 사용 기준 [#methods-not-properties-on-cvr-types]

호스트 오브젝트를 래핑해 반환하거나 VM 경계를 넘어 호출하는 API는 모두 메서드로 제공합니다.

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

호출할 때마다 호스트와 게스트 사이에서 데이터를 마샬링하므로, 메서드 형식을 사용해 단순히 속성 값을 읽을 때와 달리 별도 작업이 수반된다는 점을 코드에 드러냅니다. 가령 짧은 루프에서 `player.Username`을 연달아 읽을 때는 매번 호스트를 왕복한다는 사실을 놓치기 쉽습니다.

### 기존 속성이 남아 있는 CVR 타입 [#legacy-properties-that-remain]

메서드로의 전환은 일부 CVR 타입에 아직 적용되지 않아 `CVR.Portal`에는 속성이 몇 가지 남아 있습니다.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World`의 `Name`과 `ContentId`도 아직 속성이지만 이후 프리뷰에서 `Get*()` 메서드로 바뀔 수 있습니다. 현재 public-scripting 2026-11-28 빌드(27001621)에서는 `World`의 호스트 함수 세 개가 모두 `NotImplementedException`을 발생시킵니다.

### UnityEngine 및 TMPro의 속성 접근 [#unityengine--tmpro-unchanged]

Unity 코드에서 쓰던 속성은 바인딩에서도 같은 방식으로 읽고 씁니다.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Unity 속성 중 쓰기 권한이 대상의 범위에 따라 달라지는 속성은 바인더가 설정자 호출을 제한하며, 값을 쓰려면 대개 `CVRScriptScopeContext.Self`가 필요합니다. 구체적인 범위 규칙은 [권한의 기본 원칙](permissions.md#rules-of-thumb)에 나와 있습니다.

## `WasmScripting`의 정적 타입 [#static-types-in-wasmscripting]

헬퍼 기능은 `WasmScripting` 네임스페이스의 정적 클래스로 제공되며, 이 클래스들은 CCK 스텁에 속해 `Assembly-CSharp.dll`로 컴파일됩니다.

| 타입 | 멤버 |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (현재 게임 빌드에서는 실제 플레이어를 반환하지 않는 자리표시자. [네트워킹](networking.md#authority-patterns) 참조), `Ping` 속성, `GetServerStartTime()`, `GetServerUptime()`, `OnReceiveMessage` 델리게이트 |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. `CanUseFileStorage`와 `RequestUseFileStorage` 헬퍼는 제공하지 않으므로 권한을 요청할 때는 `WorldPermissions.Request`를 직접 호출합니다. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` 및 정적 속성 `CurrentPermissions` |
| `WasmScripting.WasmUtils` | `GetObjectContext()`는 호스트 임포트 없이 게스트 모듈에서 직접 처리하며, `GetScopeContext(UnityEngine.Object)`와 `GetOwnerContext()`는 모두 호스트를 호출합니다. |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | 네트워크 메시지를 바이너리 형식으로 다룹니다. 사용법은 [BufferReader와 BufferWriter](api/buffer-reader-writer.md)에 나와 있습니다. |

`CVR` 네임스페이스는 다음 정적 타입을 별도로 제공합니다.

| 타입 | 멤버 |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()` |
| `CVR.LocalPlayer.CharacterController` | 로컬 플레이어의 이동과 중력, 점프, 텔레포트, 속도를 제어하며, `TeleportTo`, `SetPosition`, `SetVelocity` 같은 이동 메서드도 이제 이 타입에서 제공합니다. 세부 동작은 [LocalPlayer.CharacterController](api/character-controller.md)에 나와 있습니다. |
| `CVR.WorldSettings` | 월드 전용 메서드 `SetPropVisibility(bool)`와 `SetPlayerVisibility(bool)` |
| `CVR.CVRInput` | 입력값을 읽고 입력을 오버라이드하는 기능을 제공하며, 세부 동작은 [CVRInput](api/cvr-input.md)에 나와 있습니다. |

## 리스트와 배열의 복사본 [#lists-and-arrays-are-copies]

`Dropdown.options`, `Mesh.vertices`, `Renderer.materials`처럼 리스트나 배열을 반환하는 바인딩 속성이나 메서드는 호출할 때마다 새 복사본을 반환합니다. 일반 Unity 코드에서처럼 반환값을 바로 수정하면(`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) 게임에는 변경이 반영되지 않아 놓치기 쉽습니다. 반환값을 변수에 담아 수정한 뒤 속성에 다시 대입하거나(`renderer.materials = mats;`), 해당 타입이 제공하는 메서드로 수정합니다(`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). 다만 리스트 안의 각 `Dropdown.OptionData`는 실제 오브젝트를 가리키는 핸들이므로 그 자리에서 수정해도 변경이 반영됩니다.

## 제거되거나 옮겨진 API [#known-removed-surface]

`BufferReaderWriter`가 제거되었으므로 이제 쓰기에는 `BufferWriter`를, 읽기에는 `BufferReader`를 사용합니다. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` 등 이동 관련 메서드는 `LocalPlayer.CharacterController`로 옮겨졌습니다.

사용자 이름은 `AccessUserIdentity` 없이도 읽을 수 있으며, 이 월드 권한은 `GetUserId()` 호출에만 필요합니다.

## API 변경 여부 확인 절차 [#how-to-tell-if-a-surface-has-moved]

이전에 컴파일되던 호출이 `error CS1061: 'Player' does not contain a definition for 'Username'` 오류로 실패하면 다음 순서로 변경 여부를 확인합니다.

1. 이 문서에서 변경된 이름을 확인합니다. 이 오류에 해당하는 메서드는 `GetUsername()`입니다.
2. CCK 스텁의 선언을 확인합니다. 게스트에서 사용할 수 있는 API의 기준은 `CVR.Player`, `WasmScripting.Networking` 등 `Assembly-CSharp.dll`에 포함된 스텁 클래스입니다.
3. 스텁에서도 확인하기 어려우면 게임의 CVR 바인더 클래스(`PlayerBindings`, `PropBindings` 등)에서 호스트 임포트를 찾습니다. 임포트 이름은 게스트 API를 따르므로 `player.GetUsername()`에 대응하는 이름은 `Player_fn_GetUsername_1`입니다.

## 관련 문서 [#related]

WASM 모듈이 임포트하는 바인더 이름은 [CVR 호스트 함수](api/cvr-bindings.md)에, 스크립트 작성 절차는 [WASM 스크립트 작성](authoring.md)에 나와 있습니다. 속성을 읽을 때 예외가 발생하는 이유는 [권한](permissions.md)에서 설명합니다.
