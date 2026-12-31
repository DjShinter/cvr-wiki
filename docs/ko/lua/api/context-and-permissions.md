---
title: "컨텍스트와 권한"
description: "ChilloutVR Lua 스크립트를 실행하는 플레이어, 아바타, 프롭, 월드에서 읽거나 변경할 수 있는 대상, 허용되지 않은 호출에서 발생하는 오류를 설명합니다."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

모든 Lua 스크립트는 함께 업로드된 콘텐츠 안에서 실행됩니다. 게임은 호출할 때마다 스크립트가 속한 콘텐츠의 유형(아바타, 프롭, 월드), 로컬 플레이어의 해당 콘텐츠 소유 여부, 접근하려는 오브젝트가 스크립트와 같은 콘텐츠에 속하는지를 확인합니다. 거의 모든 대상에서 값을 읽을 수 있습니다. 변경할 수 있는 대상은 대부분 스크립트가 속한 콘텐츠로 제한되며 일부 호출에는 소유권이 필요합니다. 허용되지 않은 호출은 오류를 발생시켜 스크립트를 중단시키므로 이 페이지에서는 주로 그런 오류를 피하는 스크립트 작성 방법을 설명합니다.

## 스크립트를 실행하는 플레이어 [#which-players-run-your-script]

Lua에는 네트워킹 기능이 없으므로 스크립트를 실행하는 플레이어마다 각자의 컴퓨터에서 별도의 복사본을 실행합니다. 어느 플레이어가 스크립트를 실행할지는 콘텐츠 유형과 `CVR Lua ClientBehaviour` 컴포넌트의 토글 설정에 따라 결정됩니다.

| 콘텐츠 | 토글 켜짐(기본값) | 토글 꺼짐 |
| --- | --- | --- |
| 아바타 ("Run only for Avatar's Wearer") | 착용자의 클라이언트에서만 스크립트를 실행합니다. 다른 플레이어의 클라이언트에서는 스크립트가 시작되지 않습니다. | 해당 아바타를 로드한 모든 클라이언트가 각각 스크립트를 실행합니다. `IsWornByMe`는 착용자의 클라이언트에서만 `true`입니다. |
| 프롭 ("Run only for Prop's Spawner") | 프롭을 소환한 플레이어의 클라이언트에서만 스크립트를 실행합니다. 다른 클라이언트에서는 프롭을 로드할 때 컴포넌트를 제거합니다. | 해당 프롭을 로드한 모든 클라이언트가 각각 스크립트를 실행합니다. `IsSpawnedByMe`는 프롭을 소환한 플레이어의 클라이언트에서만 `true`입니다. |

월드 스크립트에는 토글이 없으며 월드에 있는 모든 플레이어가 각각 스크립트를 실행합니다.

아바타의 Animator로 구현할 수 없는 움직임을 각 클라이언트에서 표현하는 등 콘텐츠를 보는 모든 플레이어가 코드를 실행해야 하는 경우에만 토글을 끕니다. 아바타에서 토글을 끄면 CCK가 경고를 표시합니다.

플레이어는 스크립트를 차단할 수도 있습니다. 게임 설정의 콘텐츠 필터에는 아바타와 프롭 각각에 Scripts 필터가 있으며, 기본적으로 두 필터 모두 친구가 착용하거나 소환한 콘텐츠의 스크립트만 실행하도록 설정되어 있습니다. 로컬 플레이어의 아바타와 프롭도 친구의 콘텐츠로 취급합니다. 플레이어가 개인 차단 설정(퀵 메뉴의 플레이어 목록에서 Avatar Visibility 아래의 Force Show)으로 아바타를 강제 표시하면 필터에서 차단하는 스크립트도 실행됩니다. 프롭을 강제 표시해도 이와 같은 동작은 하지 않습니다. 월드 스크립트는 이러한 필터의 영향을 받지 않습니다. 필터 설정값은 [콘텐츠 필터링](/cck/content-filtering#filter-settings)에 정리되어 있습니다.

스크립트가 차단되면 플레이어에게 아무 메시지도 표시되지 않고 스크립트가 시작되지 않습니다. 또한 Steam에서 별도로 선택해야 하는 public-scripting 및 public-nightly 브랜치에서만 스크립트가 실행됩니다. 기본 public 브랜치에서는 모든 콘텐츠에서 Lua 컴포넌트를 제거합니다. 스크립트가 실행되지 않아도 아바타나 프롭의 외관과 동작에 큰 문제가 없도록 제작합니다.

Lua에서는 플레이어끼리 메시지를 주고받을 수 없지만 모든 플레이어에게 동일한 결과를 보여 줄 수는 있습니다. 토글을 켜 두어 소유자의 스크립트에서만 동작을 결정하고, 게임에 이미 동기화 기능이 마련된 대상을 변경합니다. 프롭에서는 루트(`CVR Spawnable`이 붙은 오브젝트)나 하위 동기화가 설정된 자식 오브젝트를 움직이면 모든 플레이어에게 움직임이 전달됩니다. `SetValue(index, value)`를 프롭의 `CVR Spawnable`에서 호출하면 동기화 값 하나가 변경되고(인덱스 `0`은 Inspector의 첫 번째 항목에 해당하며 컴포넌트를 검색하기 전에 `CVR.CCK` 모듈을 불러와야 합니다), 이 값으로 제어하는 Animator 파라미터도 모든 플레이어에게서 변경됩니다. 아바타에서는 착용자 자신의 아바타에 `SetParameter`를 호출하면 메뉴에서 값을 변경할 때와 마찬가지로 동기화되는 파라미터가 모든 플레이어에게서 변경됩니다([AvatarAPI](./avatar-api#animator-parameters)).

## 오브젝트 읽기와 변경 [#reading-and-changing-objects]

스크립트는 다른 플레이어의 아바타, 다른 사람이 소환한 프롭, 월드의 오브젝트, 레이캐스트 충돌 결과 등 접근 가능한 거의 모든 대상에서 값을 읽을 수 있습니다. 표 아래에 설명하는 일부 메서드를 제외하면 스크립트가 속한 콘텐츠 안의 오브젝트만 변경할 수 있습니다.

| 스크립트가 속한 콘텐츠 | 변경할 수 있는 오브젝트 |
| --- | --- |
| 아바타 | 아바타 루트 아래의 모든 오브젝트 |
| 프롭 | 프롭 루트(`CVR Spawnable`이 붙은 오브젝트) 아래의 모든 오브젝트 |
| 월드 | 월드 씬의 오브젝트 |

스크립트가 속한 콘텐츠 밖의 오브젝트는 어떤 속성에 값을 써도 오류가 발생합니다. `SetActive`, `Transform`의 메서드, `Animator`의 설정자처럼 상태를 변경하는 메서드도 대부분 오류가 발생합니다. 일부 메서드는 이 검사를 거치지 않으므로 스크립트가 접근할 수 있는 모든 오브젝트에서 동작합니다. 예를 들어 `Rigidbody.AddForce`와 그 밖의 힘을 가하는 메서드, `AudioSource.Play`와 `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, TextMeshPro 텍스트의 `SetText`, 모든 아바타에 대한 `SetParameter`([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, 대부분의 `CVRPickupObject` 메서드, `CVRAttachment.DeAttach`, `CallGlobalFunction`, `Crash`, `Destroy`(다른 스크립트의 `CVR Lua ClientBehaviour`에서 호출하는 메서드)([Lua 스크립트 컴포넌트](./lua-behaviour))가 있습니다. 다른 콘텐츠의 스크립트도 제작한 오브젝트에 이러한 메서드를 호출할 수 있으므로 그때도 콘텐츠의 동작에 문제가 생기지 않도록 제작합니다. 코드에서 `UnityEngine.GameObject("name")`으로 생성한 오브젝트는 스크립트가 속한 콘텐츠와 함께 제거됩니다. 다만 콘텐츠 루트 아래가 아닌 씬 최상위에 생성되므로 아바타나 프롭 스크립트에서는 이 오브젝트도 외부 콘텐츠로 취급합니다.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

[Bound Objects](./globals#bound-objects)에도 같은 규칙이 적용됩니다. 스크립트와 다른 콘텐츠의 오브젝트를 가리키는 항목은 `nil`로 전달되며 스크립트 로그에 그 이유가 기록됩니다. 프리팹은 월드 스크립트에만 바인딩할 수 있습니다.

## 소유자만 사용할 수 있는 호출 [#calls-that-need-the-owner]

아바타의 소유자는 착용자이고 프롭의 소유자는 해당 프롭을 소환한 플레이어입니다. 월드 스크립트는 언제나 소유자가 실행하는 것으로 취급합니다. 실행 토글이 켜져 있으면 소유자만 스크립트를 실행하므로 토글을 끈 경우 다음 호출에 주의해야 합니다.

| 호출 | 호출할 수 있는 플레이어 |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | 소유자. [PlayerAPI](./player-api#who-can-call-what) 참조. |
| `Player.SetBodyControlHeadWeight(...)`와 그 밖의 `SetBodyControl*` 가중치 설정 메서드 | 소유자 |
| `Storage.Private`, 두 저장소의 `Set*` 및 `Clear()` | 소유자. `Storage.Public`의 읽기는 모든 플레이어에게 허용됩니다. [저장소](./storage) 참조. |

`TeleportPlayerTo`, `AddForce`, `SetPosition` 같은 이동 관련 호출에는 소유권이 필요하지 않지만 플레이어 자신의 이동 설정과 월드가 모두 허용하는 경우에만 게임에서 적용합니다. 자세한 규칙은 [호출 권한](./player-api#who-can-call-what)에 나와 있습니다.

## 특정 콘텐츠 유형에서만 사용할 수 있는 호출 [#calls-that-only-work-on-one-content-type]

대부분의 API는 아바타, 프롭, 월드 스크립트에서 모두 사용할 수 있습니다. 다음 항목은 특정 콘텐츠 유형에서만 사용할 수 있습니다.

| 사용 가능한 범위 | 멤버 |
| --- | --- |
| 월드 스크립트 | 메시 생성(`UnityEngine.Mesh()` 또는 `UnityEngine.NewMesh()`) 및 `Mesh`와 `MeshFilter`의 모든 멤버, `CharacterController`, `RenderSettings`, `GameObject.Instantiate`, `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, 재생 목록을 포함한 CCK의 `CVRVideoPlayer`, `CVRVariableBuffer`, `RCC` 통합 인터페이스 |
| 아바타 스크립트 | `AvatarAPI.CurrentAvatar`, `UnityEngine.AudioRenderer`(착용자만) |

허용되지 않는 콘텐츠 유형에서 호출하면 `Access to property CurrentAvatar (get) denied in a PROP object context.`처럼 현재 콘텐츠 유형을 명시하는 오류가 발생합니다.

## 호출이 거부됐을 때의 동작 [#when-a-call-is-denied]

호출이 거부되면 Lua 오류가 발생하고 메시지에 어느 검사에서 실패했는지 표시됩니다.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

오류가 발생하면 해당 호출이 이루어진 이벤트가 종료되고 스크립트는 완전히 중단됩니다. 게임은 `Script Runtime Exception (Deferred): ...` 뒤에 오류 메시지와 오류가 발생한 줄을 로그에 기록하고 컴포넌트를 비활성화합니다. 콘텐츠를 다시 로드할 때까지 스크립트는 중단된 상태로 유지됩니다. `pcall`과 `xpcall`을 사용할 수 없으므로 스크립트에서 오류를 처리할 수 없습니다. 따라서 호출하기 전에 조건을 확인해야 합니다. 오류가 발생하기 직전 게임은 `<CVRLuaContext`로 시작하는 줄도 로그에 남겨 스크립트가 실행된 콘텐츠 유형과 소유자 정보를 표시합니다.

| 오류 메시지 | 의미 | 해결 방법 |
| --- | --- | --- |
| `AVATAR`, `PROP` 또는 `WORLD object context` | 이 콘텐츠 유형에서는 해당 멤버를 사용할 수 없습니다. | 위 표를 확인하거나 올바른 유형의 콘텐츠로 코드를 옮깁니다. 여러 콘텐츠 유형에서 스크립트를 공유한다면 먼저 `RunningInAvatar`, `RunningInProp`, `RunningInWorld`를 확인합니다. |
| `OTHER owner context` | 이 클라이언트의 플레이어는 착용자나 프롭을 소환한 플레이어가 아닙니다. | `IsWornByMe` 또는 `IsSpawnedByMe`가 참인 경우에만 실행을 계속하도록 하거나 실행 토글을 켜 둡니다. |
| `EXTERNAL_CONTENT scope context` | 다른 아바타, 프롭 또는 월드에 속한 오브젝트입니다. | 값만 읽습니다. 변경할 때는 스크립트와 같은 콘텐츠 안의 오브젝트를 사용합니다. |
| `INTERNAL scope context` | 플레이어 리그나 메뉴처럼 게임 자체에 속한 오브젝트입니다. | 오브젝트에 직접 접근하는 대신 게임 API(`PlayerAPI`, `AvatarAPI`)를 사용합니다. |
| `NONE scope context` | 씬에 있는 오브젝트가 아닌 프리팹 에셋입니다. | Lua에서는 프리팹 에셋을 읽거나 변경할 수 없으며 모든 멤버에서 이 오류가 발생합니다. 월드 스크립트에서는 프리팹을 바인딩한 뒤 `GameObject.Instantiate`에 전달하고 생성된 복사본을 사용할 수 있습니다. |

## 공유 코드의 호출 조건 검사 [#guarding-shared-code]

콘텐츠를 보는 플레이어의 클라이언트에서도 실행되거나 여러 콘텐츠 유형에서 재사용되는 스크립트는 소유자 전용 멤버나 특정 콘텐츠 유형에서만 사용할 수 있는 멤버를 호출하기 전에 조건을 확인하도록 작성합니다.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

`UnityEngine`을 불러와야 게임이 `OnTriggerEnter`에 콜라이더를 전달할 수 있습니다([이벤트](./events#how-the-game-finds-your-functions)). 레이어를 검사하면 다른 플레이어의 콜라이더나 프롭 때문에 로컬 플레이어가 리스폰하는 일을 막을 수 있습니다.

이러한 검사는 각 플레이어의 컴퓨터에서 실행됩니다. 각 클라이언트에서 스크립트의 동작을 결정하는 검사이므로 인스턴스 전체에서 플레이어의 행동 권한을 제어할 수는 없습니다. 중요한 동작을 구현할 때 이 점을 어떻게 고려해야 하는지는 [보안](../security)에 나와 있습니다.

## 관련 문서 [#related]

[전역 항목](./globals)에는 컨텍스트 플래그가, [이벤트](./events)에는 게임이 호출하는 함수가, [바인딩 목록](./bindings)에는 Lua에서 접근할 수 있는 타입이 정리되어 있습니다. WASM 스크립트도 비슷한 모델을 사용하며 자세한 내용은 WASM의 [권한](/wasm/permissions) 페이지에 나와 있습니다.
