---
title: 이벤트
description: "ChilloutVR WASM의 모든 이벤트: 시그니처, 발생 시점과 범위, 발생하지 않는 Unity 이벤트, 실행 순서."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Unity가 `Update`를 `MonoBehaviour`에서 찾아 호출하는 것과 같이 스크립트에 이벤트와 이름 및 시그니처가 일치하는 메서드가 있으면 해당 이벤트를 받습니다. 게임에서 전달하는 모든 이벤트의 발생 시점과 적용 범위, 컴파일은 되지만 ChilloutVR에서 실행되지 않는 Unity 이벤트를 정리합니다.

## 스크립트의 이벤트 수신 방식 [#how-your-script-receives-events]

아래 표에 나온 이름과 매개변수가 정확히 일치하는 인스턴스 메서드를 작성합니다. `private`으로 선언해도 됩니다. `override`를 붙이면 컴파일에 실패하므로 사용하지 않습니다. 이름만 같고 매개변수 타입이 다른 메서드도 컴파일은 되지만 런타임에 호출이 실패하고 로그에 오류가 기록되므로 시그니처를 정확히 맞춥니다.

여러 스크립트가 공유하는 기본 클래스에 이벤트 메서드를 정의할 수도 있습니다. 이 경우 `protected`로 선언합니다. 기본 클래스에 있는 `private` 메서드를 호출할 수 없어 빌드가 `CS0122` 오류와 함께 실패하기 때문입니다.

이벤트는 네트워크로 동기화되지 않습니다. 각 클라이언트에서 콘텐츠의 로컬 사본에 대해 이벤트가 발생하며, 대상 클라이언트는 각 표에 나와 있습니다. 별도 설명이 없으면 모든 이벤트는 월드, 프롭, 아바타 스크립트에서 발생합니다. 다만 아바타 스크립트는 이벤트 안에서도 대부분의 API를 호출할 수 없습니다([아바타 스크립트](permissions.md#avatar-scripts) 참고). 콘텐츠의 어느 스크립트에도 정의되어 있지 않은 이벤트는 게임이 건너뜁니다. 예외적으로 콘텐츠에 활성화된 스크립트가 하나라도 있으면 해당 이벤트를 정의한 스크립트가 없어도 `Update`, `LateUpdate`, `FixedUpdate`와 세 가지 `Post` 이벤트에 대해 모듈을 호출합니다.

## 생명 주기 이벤트 [#lifecycle-events]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `Awake` | `void Awake()` | 오브젝트가 처음 활성화될 때 한 번 발생합니다. 이 시점에는 콘텐츠의 모든 스크립트에 Inspector에서 설정한 값이 적용되어 있습니다. |
| `OnEnable` | `void OnEnable()` | 활성 오브젝트의 컴포넌트가 활성화될 때마다 발생합니다. |
| `Start` | `void Start()` | 활성화된 스크립트의 첫 `Update` 전에 한 번 발생합니다. |
| `OnDisable` | `void OnDisable()` | 컴포넌트나 해당 오브젝트가 비활성화될 때마다, 그리고 `OnDestroy` 전에 발생합니다. |
| `OnDestroy` | `void OnDestroy()` | 오브젝트가 파괴되거나 콘텐츠가 제거될 때 발생합니다. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 게임에서 로드할 때 Inspector 값이 적용된 직후, `Awake` 전에 한 번 발생합니다. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Unity 에디터에서 빌드하는 중 Inspector 값을 저장하기 직전에 발생합니다. 게임에서는 발생하지 않습니다. |

[스크립트 생명 주기](runtime-lifecycle.md)에서 전체 실행 순서와 콘텐츠가 제거될 때의 동작을 확인할 수 있습니다. 두 직렬화 이벤트의 예제는 [직렬화](serialization.md#running-code-around-serialization)에 나와 있습니다.

## 프레임 이벤트 [#frame-events]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `Update` | `void Update()` | 프레임마다 한 번 발생합니다. |
| `LateUpdate` | `void LateUpdate()` | 프레임마다 애니메이션 처리 후 한 번 발생합니다. |
| `FixedUpdate` | `void FixedUpdate()` | 물리 스텝마다 발생하며 프레임당 0회 이상 발생할 수 있습니다. 스텝의 시간 간격은 플레이어의 프레임 레이트 설정이나 헤드셋 주사율에 따라 달라지므로 `Time.fixedDeltaTime`을 읽습니다. |
| `PostUpdate` | `void PostUpdate()` | 게임과 다른 모든 스크립트가 `Update`를 마친 뒤 발생합니다. |
| `PostLateUpdate` | `void PostLateUpdate()` | `LateUpdate`가 끝나고 게임이 해당 프레임에서 모든 플레이어의 자세를 적용한 뒤 발생합니다. 최종 본 위치와 시점 위치를 읽는 데 사용합니다. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 각 물리 스텝에서 모든 `FixedUpdate`가 실행된 뒤 발생합니다. |
| `OnInputReady` | `void OnInputReady()` | 게임이 입력을 수집한 뒤 프레임마다 한 번 발생합니다. 여기서 `CVRInput`을 읽습니다. 이 이벤트에서 입력을 재정의해도 월드 스크립트에서 설정한 값만 적용됩니다([CVR 입력](api/cvr-input.md) 참고). |

프레임 이벤트는 모든 클라이언트에서 활성 오브젝트에 붙은 활성화된 모든 스크립트에 전달됩니다.

## 물리 이벤트 [#physics-events]

Unity는 콜라이더가 붙은 게임 오브젝트 또는 해당 콜라이더가 속한 `Rigidbody`가 붙은 게임 오브젝트의 스크립트에 이 이벤트를 전달합니다. Unity에서와 마찬가지로 비활성화된 스크립트에도 전달됩니다.

| 이벤트 | 시그니처 | 현재 게임 빌드에서의 발생 여부 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 발생합니다. 플레이어나 프롭에 속하지 않은 콜라이더에 해당합니다. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 발생합니다. 같은 종류의 콜라이더가 트리거 내부에 머무는 동안 물리 스텝마다 호출됩니다. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | 발생합니다. 같은 종류의 콜라이더에 해당합니다. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | 발생합니다. 플레이어나 프롭에 속하지 않은 콜라이더에 해당합니다. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | 발생합니다. 같은 종류의 콜라이더에 해당합니다. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | 발생합니다. 같은 종류의 콜라이더에 해당합니다. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` 및 나머지 이벤트도 동일한 형식 | 발생하지 않습니다. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` 및 나머지 이벤트도 동일한 형식 | 발생하지 않습니다. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | 발생하지 않습니다. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | 발생하지 않습니다. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | 발생하지 않습니다. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | 발생하지 않습니다. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | 발생하지 않습니다. |

플레이어의 콜라이더나 프롭 내부의 콜라이더가 스크립트 측 콜라이더에 닿으면 게임은 아래의 [플레이어 이벤트](#player-events) 또는 [프롭 이벤트](#prop-events)를 전달하며, 이 접촉에 대해서는 `OnTriggerEnter`나 `OnCollisionEnter`가 발생하지 않습니다.

## 렌더링 이벤트 [#rendering-events]

| 이벤트 | 시그니처 | 현재 게임 빌드에서의 발생 여부 |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | 발생합니다. 카메라에서 오브젝트가 보이기 시작할 때 렌더러가 붙은 오브젝트에서 호출됩니다. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | 발생합니다. 어느 카메라에서도 오브젝트가 보이지 않게 될 때 호출됩니다. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | 발생합니다. 오브젝트를 렌더링하려는 카메라마다 호출됩니다. |
| `OnRenderObject` | `void OnRenderObject()` | 발생합니다. 카메라가 씬을 렌더링한 뒤 호출됩니다. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` 및 나머지 이벤트도 동일한 형식 | 발생하지 않습니다. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | 발생하지 않습니다. |

렌더링 이벤트는 카메라마다 한 번씩 실행됩니다. 한 프레임에 여러 카메라(거울, 휴대용 카메라 등)가 렌더링할 수 있으므로 이벤트 안에서 처리할 작업을 최소화합니다.

## 애니메이션, 오디오 및 트랜스폼 이벤트 [#animation-audio-and-transform-events]

| 이벤트 | 시그니처 | 현재 게임 빌드에서의 발생 여부 |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | 발생합니다. `Animator`가 붙은 오브젝트에서 호출됩니다. Unity에서와 마찬가지로 이 경우 Animator는 루트 모션을 자동으로 적용하지 않습니다. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | 발생하지 않습니다. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | 발생하지 않습니다. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | 발생하지 않습니다. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | 발생하지 않습니다. |

## 마우스 이벤트 [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton`, `OnMouseDrag`는 컴파일되지만 데스크톱과 VR 모두에서 콘텐츠 유형에 관계없이 발생하지 않습니다. 클릭에 반응하려면 UI `Button`이나 CVR Interactable에서 스크립트의 메서드를 호출하도록 연결하거나([Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md) 참고), `CVRInput`을 읽고 직접 레이캐스트합니다([프롭 스크립팅 가이드](prop-scripting.md#raycasting-from-a-prop) 참고).

## 플레이어 이벤트 [#player-events]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | 플레이어가 인스턴스에 들어올 때 모든 클라이언트에서 발생합니다. 클라이언트가 인스턴스에 접속하기 전에 월드를 로드하므로 월드 스크립트는 로컬 플레이어와 인스턴스에 이미 있던 모든 플레이어에 대해서도 이 이벤트를 받습니다. 프롭이나 아바타 스크립트는 콘텐츠가 로드된 이후에 들어온 플레이어에 대해서만 받습니다. 다른 플레이어는 `Player.GetAllPlayers()`를 `Start`에서 호출해 조회하고 이미 등록된 플레이어는 건너뜁니다. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | 플레이어가 나갈 때 모든 클라이언트에서 발생하며, 클라이언트가 인스턴스와의 연결을 끊을 때 로컬 플레이어에 대해서도 발생합니다. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | 어느 플레이어든 재소환될 때 모든 클라이언트에서 발생합니다. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | 플레이어의 콜라이더가 스크립트와 같은 게임 오브젝트에 있는 트리거에 들어갈 때 Unity가 이를 감지한 각 클라이언트에서 발생합니다. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | 플레이어가 내부에 머무는 동안 물리 스텝마다 발생합니다. 스크립트에 `OnTriggerStay(Collider)`도 정의해야 하며 빈 메서드여도 됩니다. 정의하지 않으면 이 이벤트가 발생하지 않습니다. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | 플레이어가 트리거에서 나갈 때 발생합니다. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | 플레이어의 콜라이더가 스크립트가 붙은 게임 오브젝트의 콜라이더와 충돌할 때 발생합니다. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | 접촉이 유지되는 동안 발생합니다. 스크립트에 `OnCollisionStay(Collision)`도 정의해야 합니다. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | 접촉이 끝날 때 발생합니다. |

처음 세 이벤트는 해당 이벤트를 정의한 활성화된 모든 스크립트에 전달됩니다. 트리거 및 충돌 이벤트는 접촉한 게임 오브젝트에 붙은 스크립트에만 전달되며, 해당 오브젝트의 콜라이더 중 어느 것에 닿았는지는 알려 주지 않습니다. 영역을 구분해야 한다면 각각 별도의 게임 오브젝트에 배치합니다. 전달받은 `Player`를 사용하는 시점에 해당 플레이어가 이미 나갔을 수도 있으므로 핸들러의 시작 부분에 `if (player == null) return;`을 넣습니다.

## 프롭 이벤트 [#prop-events]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | 인스턴스에서 프롭 소환이 완료될 때 모든 클라이언트에서 발생합니다. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | 프롭이 제거될 때 모든 클라이언트에서 발생합니다. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | 프롭 내부 콜라이더가 스크립트가 붙은 게임 오브젝트의 트리거에 들어갈 때 발생합니다. `other`는 프롭의 콜라이더입니다. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | 내부에 머무는 동안 발생합니다. 스크립트에 `OnTriggerStay(Collider)`도 정의해야 합니다. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | 트리거에서 나갈 때 발생합니다. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | 프롭 내부 콜라이더가 스크립트가 붙은 게임 오브젝트의 콜라이더와 충돌할 때 발생합니다. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | 접촉이 유지되는 동안 발생합니다. 스크립트에 `OnCollisionStay(Collision)`도 정의해야 합니다. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | 접촉이 끝날 때 발생합니다. |

다음은 월드나 프롭에서 플레이어, 프롭 및 그 밖의 모든 콜라이더를 처리하는 트리거 스크립트입니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## 포털 이벤트 [#portal-events]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | 인스턴스에 포털이 나타날 때 모든 클라이언트에서 발생합니다. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | 포털이 닫힐 때 모든 클라이언트에서 발생합니다. |

## 인스턴스 소유자 및 네트워크 메시지 [#instance-owner-and-network-messages]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 게임 서버에서 인스턴스 소유자가 변경되었다고 알릴 때 모든 클라이언트에서 발생합니다. |

처리 권한을 부여할 클라이언트를 정하는 데 `OnInstanceOwnerChange`나 `Networking.GetInstanceOwner()`를 사용하지 않습니다. 현재 게임 빌드에서 `GetInstanceOwner()`는 실제 플레이어를 반환하지 않으며, 게임 서버가 알리는 변경 사항에 대해서만 이벤트가 발생하므로 스크립트가 소유자를 끝까지 알아내지 못할 수도 있습니다. 실제로 사용할 수 있는 방식은 [네트워킹](networking.md#authority-patterns)에서 설명합니다.

네트워크 메시지용 이벤트 메서드는 없습니다. `Networking.OnReceiveMessage`를 직접 구독하고 스크립트가 제거될 때 구독을 해제합니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

구독한 스크립트의 활성화 여부와 관계없이 콘텐츠가 메시지를 받을 때마다 델리게이트가 호출됩니다. 전송 방법, 제한 및 나중에 들어온 플레이어의 처리 방법은 [네트워킹](networking.md)에서 다룹니다.

## 월드 권한 이벤트 [#world-permissions-event]

| 이벤트 | 시그니처 | 발생 시점 |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` 또는 `void OnWorldPermissionsChanged(WorldPermissions permissions)` | 월드 스크립트에서 발생합니다. 플레이어가 저장한 설정으로 월드를 로드할 때 한 번, 이후 플레이어가 새 설정을 적용할 때마다 발생합니다. 현재 게임 빌드에서는 착용자 자신의 클라이언트에 있는 아바타 사본도 이 이벤트를 받습니다. 프롭과 다른 플레이어의 클라이언트에 있는 아바타 사본에는 전달되지 않습니다([월드 권한](world-permissions.md#props-and-avatars) 참고). |

`OnWorldPermissionsChanged`는 활성화 여부와 관계없이 월드의 모든 스크립트에 전달됩니다. 모듈은 이 이벤트에서 발생하는 예외를 처리하지 않습니다. 예외가 발생하면 호출이 종료되고 로그에 `TrapException`이 남으므로 이벤트 안에서 예외를 처리합니다. 권한 요청과 관련 필드는 [월드 권한](world-permissions.md)에서 설명합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## 실행되지 않는 이벤트 [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)`, `OnApplicationPause(bool)`는 `WasmBehaviour`에서 아무 동작도 하지 않으므로 정의해도 효과가 없습니다. `OnValidate`, `Reset`, `OnDrawGizmos` 등의 에디터 콜백은 스크립트가 일반 컴포넌트로 동작하는 Unity 에디터에서 실행되지만 게임에서는 실행되지 않습니다.

## 실행 순서 [#execution-order]

`[DefaultExecutionOrder]`는 컴파일되지만 현재 CCK에서는 효과가 없습니다. 빌드 시 모든 스크립트에 같은 실행 순서가 지정되므로 같은 이벤트 안에서 스크립트의 실행 순서를 보장할 수 없습니다. 프레임 이벤트, `Post` 이벤트, `OnInputReady`, `OnInstanceOwnerChange`와 모든 스크립트에 전달되는 플레이어, 프롭 및 포털 이벤트가 이에 해당합니다. Unity가 오브젝트별로 호출하는 `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy`와 트리거 및 충돌 이벤트도 마찬가지입니다. 게임 자체 시스템이나 다른 콘텐츠와의 실행 순서도 정해져 있지 않습니다. 한 스크립트가 다른 스크립트보다 먼저 실행되어야 한다면 먼저 실행되는 스크립트에서 나머지 스크립트를 호출하거나, 모든 스크립트가 해당 단계를 마친 뒤 실행되는 `Post` 이벤트에서 두 번째 작업을 처리합니다. 다음 월드 또는 프롭 예제에서는 관리자 스크립트가 후속 스크립트를 직접 실행합니다.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

여러 스크립트에 전달되는 이벤트에서 한 스크립트가 예외를 발생시키고 이를 처리하지 않으면 아직 실행 차례가 오지 않은 스크립트는 해당 프레임에 그 이벤트를 받지 못합니다([WASM 스크립트 실행 방식](architecture.md#when-your-script-throws) 참고).

## Unity 이벤트에서 메서드 호출 [#calling-your-methods-from-unity-events]

월드나 프롭에서 UI `Button`, `Toggle`, `Slider` 또는 CVR Interactable을 Inspector에서 연결하면 스크립트의 메서드를 호출할 수 있습니다. 메서드는 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다. 인수를 받지 않거나 `int`, `float`, `string`, `bool`, `UnityEngine.Object` 타입의 인수를 하나 받을 수 있습니다. 애니메이션 이벤트에서는 직접 호출할 수 없습니다. 연결 방법과 호출해도 아무 동작도 하지 않을 때 확인할 사항은 [Unity 이벤트에서 스크립트 호출](unity-events-rewiring.md)에서 설명합니다.

## 관련 문서 [#related]

[스크립트 생명 주기](runtime-lifecycle.md)에서는 로드부터 제거까지 이벤트 실행 순서를 정리합니다. [스크립트의 접근 범위](permissions.md)에서는 이벤트 안에서 API를 호출할 때 예외가 발생하는 이유를 설명하며, [성능](performance.md)에서는 프레임 이벤트의 연산 부담을 줄이는 방법을 다룹니다.
