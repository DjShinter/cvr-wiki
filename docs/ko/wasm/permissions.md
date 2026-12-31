---
title: 스크립트의 접근 범위
description: "ChilloutVR WASM 스크립트가 월드, 프롭, 아바타에서 읽고 변경할 수 있는 오브젝트, 소유자 전용 호출, 거부 시 예외입니다."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

스크립트는 참조를 얻을 수 있는 대부분의 오브젝트에서 값을 읽을 수 있지만, 변경은 스크립트가 속한 콘텐츠 안의 오브젝트로 제한됩니다. `Prop.Destroy()` 호출은 콘텐츠를 소유한 클라이언트에서만 동작합니다. 월드, 프롭, 아바타에서 스크립트가 속한 콘텐츠의 범위와 호출이 거부되었을 때의 동작, 접근 규칙을 지키는 코드 작성 방법을 설명합니다.

이 규칙은 플레이어가 월드에 파일 저장소, 사용자 ID, 웹 요청의 사용을 허용하는 [월드 권한](world-permissions.md) 요청과 별개입니다.

## 접근 규칙 개요 [#the-rules-at-a-glance]

| | 월드 스크립트 | 프롭 스크립트 | 아바타 스크립트(현재 게임 빌드) |
| --- | --- | --- | --- |
| 사용 가능한 API | 전체 | 오브젝트 생성, 전역 설정, 입력, 월드 서비스 제외([월드 스크립트 전용 호출](architecture.md#what-only-world-scripts-can-call) 참조) | 프롭과 동일 |
| 변경할 수 있는 오브젝트 | 월드 씬의 모든 오브젝트 | 해당 프롭 내부의 오브젝트 | 없음 |
| 읽을 수 있는 오브젝트 | 프리팹 에셋을 제외한 접근 가능한 모든 오브젝트 | 월드와 동일 | 접근 검사가 없는 CVR 읽기 접근자로만 가능 |
| 유일한 소유자 전용 호출 `Prop.Destroy()` | 모든 클라이언트에서 허용 | 소환한 플레이어의 클라이언트에서만 허용 | 불가 |
| `WasmUtils.GetOwnerContext()` | `Any` | 소환한 플레이어는 `Self`, 다른 클라이언트는 `Other` | `None` |

## 스크립트가 속한 콘텐츠의 범위 [#what-counts-as-your-own-content]

월드 스크립트가 속한 콘텐츠는 월드 씬의 모든 오브젝트입니다. 월드 안에 있더라도 플레이어와 그 아바타, 프롭, 포털, 게임에서 메뉴와 시스템을 위해 추가한 오브젝트는 월드 씬에 속하지 않으므로 월드 스크립트에서 읽을 수만 있고 변경할 수는 없습니다.

프롭 스크립트가 속한 콘텐츠는 CVR Spawnable이 있는 오브젝트와 그 아래의 모든 오브젝트입니다. 월드와 다른 프롭, 플레이어, 아바타는 범위 밖에 있습니다.

Inspector의 필드에 할당한 머티리얼, 메시, 텍스처, 오디오 클립 등의 에셋도 스크립트가 속한 콘텐츠에 포함됩니다. 프로젝트의 프리팹 에셋은 어느 콘텐츠에도 속하지 않습니다. 접근 검사를 거치는 모든 호출이 실패하므로 값을 읽거나 `Instantiate`로 생성할 수 없습니다. 복제하려는 오브젝트를 씬이나 프롭 안에 배치하고(비활성 상태여도 됩니다) 그 오브젝트를 참조합니다. `Instantiate`로 만든 복사본은 원본과 같은 콘텐츠에 속합니다.

게임은 스크립트가 처음 오브젝트의 참조를 얻었을 때 콘텐츠의 소속 여부를 판단하며, 나중에 오브젝트를 다른 부모 아래로 옮겨도 결과는 바뀌지 않습니다. `WasmUtils.GetScopeContext(obj)`는 스크립트가 속한 콘텐츠의 오브젝트에 대해 `CVRScriptScopeContext.Self`를, 접근 가능한 그 밖의 오브젝트에 대해 `ExternalContent`를, 프리팹 에셋에 대해 `None`을 반환합니다.

## 읽기와 변경 [#reading-and-changing]

`transform.position`, `renderer.enabled`, `light.color`와 같은 Unity 오브젝트의 읽기 접근자는 대부분 스크립트가 속한 콘텐츠의 오브젝트와 접근 가능한 다른 모든 오브젝트에서 동작합니다. `transform.position`의 값 설정, `SetActive`, `Destroy`, `AudioSource.Play`처럼 상태를 바꾸는 설정자와 메서드는 스크립트가 속한 콘텐츠의 오브젝트에서만 동작합니다. 일부 멤버에는 다른 규칙이 적용되며, 각 규칙은 [타입 레퍼런스](/wasm/api/types/)의 해당 페이지에 나와 있습니다.

대부분의 CVR 읽기 접근자(`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `LocalPlayer.CharacterController`의 읽기 접근자)와 `Networking` 호출에는 접근 검사가 없습니다. 일부 CVR 호출은 대상이 어느 콘텐츠에 속하는지와 관계없이 동작합니다. `LocalPlayer.Respawn()`, `LocalPlayer.CharacterController`의 이동 관련 호출, `Portal.SetPosition`과 `SetRotation`, `Avatar`와 `Prop`의 충돌 레이어 관련 호출은 모든 클라이언트의 월드 및 프롭 스크립트에서 동작합니다. 프롭을 로드하고 스크립트 실행을 허용한 모든 클라이언트(기본적으로 소환한 플레이어와 그 친구들의 클라이언트)에서 프롭 스크립트가 실행된다는 점에 유의합니다. 프롭에서 별도의 조건 없이 `LocalPlayer.CharacterController.MoveTo(...)`를 호출하면 각 클라이언트의 로컬 플레이어가 이동합니다. 이런 호출은 버튼을 누른 플레이어에게만 실행되는 버튼 입력 처리를 이용하거나 `WasmUtils.GetOwnerContext()`로 검사한 뒤 동작해야 할 클라이언트에서만 실행합니다.

## 호출이 거부될 때의 동작 [#when-a-call-is-refused]

호출이 거부되면 예외가 발생합니다. 게임은 먼저 다음 로그를 기록합니다.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

그런 다음 스크립트에 예외를 발생시킵니다. 현재 게임 빌드에서 예외의 타입은 `WasmScripting.WasmRemoteException`이며(`WasmAccessDeniedException`이 아닙니다), `Exception`으로 잡아서 메시지를 읽으면 됩니다. 메시지에는 호출 이름과 위반한 규칙이 표시됩니다.

| 메시지 | 의미 |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | 스크립트가 속한 콘텐츠 밖의 오브젝트를 변경하려 했습니다. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | 대상은 접근할 수 없는 프리팹 에셋입니다. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | 소유자(여기서는 프롭을 소환한 플레이어)의 클라이언트에서만 동작하는 호출입니다. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | 아바타 스크립트가 접근 검사를 만났습니다(아래 참조). |

메시지 첫 단어는 호출한 멤버를 게임에서 사용하는 이름으로 나타낸 것이며, 끝의 숫자는 오버로드를 구별합니다. `Transform_set_position_1`은 `transform.position`의 설정자, `Transform_get_position_1`은 해당 읽기 접근자, `Prop_fn_Destroy_1`은 `Prop.Destroy()`를 뜻합니다.

예외를 잡지 않으면 해당 이벤트의 나머지 코드가 실행되지 않고 모듈이 예외를 오류로 다시 기록합니다([WASM 스크립트 실행 방식](architecture.md#when-your-script-throws) 참조). 플레이어에게는 아무 메시지도 표시되지 않습니다.

프롭에서 `FileStorage.WriteFile`을 호출하거나 `RenderSettings.fog` 값을 설정하는 것처럼 해당 콘텐츠 유형에서 제공하지 않는 호출은 예외를 일으키거나 로그를 남기지 않고 아무 동작도 하지 않습니다. 반환값이 있는 호출은 기본값을 반환합니다. 이런 호출은 실행 후 결과를 검사하는 대신 실행 전에 콘텐츠 유형을 확인합니다.

## 아바타 스크립트 [#avatar-scripts]

현재 게임 빌드에서 아바타 스크립트는 착용자의 클라이언트를 포함한 모든 클라이언트에서 소유자 없이 실행됩니다. 이 상태는 어떤 접근 검사도 통과할 수 없으므로 접근 검사가 있는 모든 멤버에서 예외가 발생합니다. `transform.position`, `Time.deltaTime`과 같은 읽기 접근자를 비롯한 거의 모든 Unity 멤버와 `Player.GetUsername()`도 해당합니다. 읽기 접근자는 `... requires Any owner context, this script runs as None.` 오류를 일으키고, 아바타의 오브젝트도 스크립트가 속한 콘텐츠로 간주되지 않으므로 해당 오브젝트를 변경하면 `... requires Self scope, the target object is ExternalContent.` 오류가 발생합니다. 에디터의 CCK 테스트 모드에서는 이 문제가 재현되지 않기 때문에 에디터에서 동작하는 아바타 스크립트가 게임에서는 실패할 수 있습니다.

사용 가능한 기능은 `Debug.Log`와 관련 메서드, `Object.ToString`과 `Object.GetHashCode`, 접근 검사가 없는 CVR 읽기 접근자(`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 읽기 접근자, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, `Networking` 호출, `Vector3`, `Quaternion`, `Mathf`를 사용하는 순수 C# 연산입니다. 화면에 나타나거나 네트워크를 통해 전달되는 동작은 착용자가 소환하거나 부착하는 프롭에 로직을 넣어 구현합니다([액세서리 토글](/wasm/examples/avatar/accessory-toggle/) 참조).

다음 아바타 스크립트는 동작하는 호출만 사용합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## 적용 예제 [#worked-examples]

### 프롭 내부 오브젝트 이동 [#a-prop-moving-its-own-parts]

프롭은 자식 오브젝트를 움직이고 다른 모든 오브젝트에서 값을 읽을 수 있습니다. 다음 프롭 스크립트는 값을 쓰기 전에 대상이 해당 프롭에 속하는지 확인하고, 검사 결과가 틀렸을 경우에 대비해 예외도 잡습니다.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### 소유자 전용 호출 [#owner-only-calls]

`Prop.Destroy()`는 유일한 소유자 전용 호출로, 프롭을 소환한 플레이어의 스크립트 복사본이나 월드 스크립트만 호출할 수 있습니다. 소환한 플레이어의 클라이언트에서 호출하면 모든 플레이어에게서 프롭이 삭제됩니다. 한 플레이어의 버튼 입력에 반응하는 월드 스크립트처럼 다른 클라이언트에서 호출하면 해당 클라이언트에서만 프롭을 숨깁니다. 다른 클라이언트에서 예외가 발생하지 않도록 먼저 소유자를 확인합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### 월드에서 플레이어 정보 읽기 및 월드 오브젝트 이동 [#a-world-reading-players-and-moving-its-own-objects]

월드 스크립트는 모든 플레이어의 정보를 읽을 수 있지만 움직일 수 있는 오브젝트는 월드에 속한 것으로 제한됩니다. 다음 스크립트는 가장 높은 곳에 있는 플레이어를 화살표로 가리킵니다.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## 문제 해결 요령 [#rules-of-thumb]

| 증상 | 원인과 해결 방법 |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | 스크립트가 속한 콘텐츠 밖의 오브젝트를 변경했습니다. 해당 월드나 프롭의 자식 오브젝트를 참조하거나 네트워크를 통해 소유자에게 요청합니다. |
| `the target object is None` | 참조가 프리팹 에셋을 가리킵니다. 씬이나 프롭 안의 오브젝트를 참조합니다. |
| `requires Self owner context, this script runs as Other` | 프롭을 소환한 플레이어의 클라이언트에서만 동작하는 호출입니다. 먼저 `WasmUtils.GetOwnerContext()`로 확인하거나 소환한 플레이어에게 메시지를 보냅니다. |
| `this script runs as None` | 아바타 스크립트가 접근 검사를 만났습니다. [아바타 스크립트](#avatar-scripts)에 나열된 호출만 사용하거나 로직을 프롭으로 옮깁니다. |
| 예외도 없고 아무 동작도 하지 않음 | 월드 전용 호출을 프롭이나 아바타 스크립트에서 사용했습니다. `#if CVR_SCRIPTING_CONTEXT_WORLD`를 사용합니다([WASM 스크립트 작성](authoring.md#compile-defines) 참조). |
| 에디터에서는 동작하지만 게임에서는 실패함 | 에디터 테스트 모드는 모든 스크립트를 모든 접근 권한을 가진 소유자로 실행합니다. 게임에서 테스트하고, Build & Test 콘텐츠는 로컬 클라이언트에만 존재하므로 소유자 전용 코드는 업로드한 빌드와 두 번째 클라이언트를 사용해 테스트합니다. |

## 관련 문서 [#related]

[WASM 스크립트 실행 방식](architecture.md)에서는 콘텐츠 유형과 오브젝트 참조를, [월드 권한](world-permissions.md)에서는 플레이어의 허가가 필요한 기능을, [CVR API](api/cvr-bindings.md)에서는 각 CVR 호출에 적용되는 규칙을 설명합니다.
