---
title: "프롭 스크립팅 가이드"
description: "WASM 프롭 스크립트의 기능, 프롭 소유자, 소환한 플레이어가 나갔을 때의 동작, 조준, 클릭, 레이캐스트, 동기화 구현법입니다."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

프롭 스크립트는 프롭을 소환한 플레이어뿐 아니라 프롭을 로드하고 스크립트 실행을 허용한 모든 클라이언트(기본적으로 소환한 플레이어와 그 친구들의 클라이언트)에서 실행됩니다. 물리 쿼리와 `Camera.main`, 플레이어의 시점, `CVRInput`, `Networking`을 사용할 수 있고, 해당 프롭 내부의 오브젝트를 변경할 수 있습니다. 흔히 막히는 부분은 입력 처리입니다. `UnityEngine.Input`으로 입력을 읽으면 오류 없이 `0` 또는 `false`가 반환되고, 게임은 `OnMouse*` 이벤트도 스크립트에 전달하지 않습니다. 조준 방향은 `Camera.main`을 기준으로 구하고, 메인 카메라가 없으면 `GetViewPoint()`를 사용합니다. 클릭은 `CVRInput.InteractRight`(데스크톱에서 마우스 왼쪽 버튼)와 `CVRInput.GripRight`(마우스 오른쪽 버튼)로 읽고, 프롭을 소환한 플레이어 쪽의 스크립트 복사본에서만 입력을 처리합니다.

이 페이지의 모든 내용은 현재 게임 빌드(public-scripting 2027-01-01, 빌드 27823568)와 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)에서 확인했습니다. 아바타 스크립트에서도 프롭과 같은 호출을 사용할 수 있지만, 현재 게임 빌드는 아바타 스크립트에 소유자를 부여하지 않습니다. 따라서 아바타에서는 거의 모든 Unity 호출에서 예외가 발생하고(`Debug.Log*`, `Object.ToString`, `Object.GetHashCode`만 동작합니다), CVR의 읽기 접근자와 `Networking`, `WasmUtils.GetOwnerContext`만 실행됩니다([스크립트의 접근 범위](/wasm/permissions/) 참조).

## 프롭의 소유권 [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()`를 호출하면 각 복사본이 어느 클라이언트에서 실행되는지 알 수 있습니다.

| 복사본 | `GetOwnerContext()` | 할 수 있는 작업 |
| --- | --- | --- |
| 소환한 플레이어의 클라이언트 | `CVRScriptOwnerContext.Self` | 아래의 모든 작업과 `Prop.Destroy()` 같은 소유자 전용 호출 |
| 그 밖의 모든 클라이언트 | `CVRScriptOwnerContext.Other` | 각 클라이언트에 있는 프롭 복사본에서 같은 읽기 및 쓰기 작업을 할 수 있습니다. 소유자 전용 호출은 `requires Self owner context, this script runs as Other` 예외를 일으킵니다. |

모든 복사본에서 `Start`, `Update` 등의 이벤트가 실행되고, 각 프롭 복사본에 포함된 오브젝트의 위치나 활성 상태를 바꿀 수 있습니다. 게임의 프롭 동기화 기능으로 전달하거나 `Networking`으로 전송하지 않으면 변경 내용은 해당 클라이언트에만 반영됩니다. 따라서 소환한 플레이어 쪽 복사본에서만 입력을 읽고 공유 상태를 변경하며 다른 복사본에 적용할 메시지를 전송합니다. 나머지 복사본은 수신한 메시지에 따라 동작하도록 합니다. `Prop.GetCurrentProp().GetSpawner()`는 프롭을 소환한 플레이어를 `Player`로 반환하므로 다른 복사본에서는 이를 메시지의 송신자와 비교합니다.

복사본이 로드될 때 소유자가 정해지며 실행 중에는 바뀌지 않습니다. 소환한 플레이어가 나갔을 때 이 점이 중요합니다.

## 소환한 플레이어가 나갔을 때의 동작 [#when-the-spawner-leaves]

게임은 서버에서 지시를 받으면 해당 플레이어의 프롭을 제거합니다. 소환한 플레이어가 나간 뒤에도 프롭이 남아 있으면 나머지 복사본은 `Other` 상태로 계속 실행됩니다. 어느 복사본도 소유자가 될 수 없어 소유자 전용 코드는 모든 클라이언트에서 실행되지 않으며, `GetSpawner()`가 반환하는 플레이어는 `null`과 같다고 판정됩니다. 남은 복사본에도 소환한 플레이어의 `OnPlayerLeft` 이벤트가 전달되므로 이때 프롭의 동작을 멈추거나 기능을 잃은 조작 요소를 숨길 수 있습니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## 프롭의 API 지원 범위 [#what-works-in-a-prop]

읽기는 읽기 접근자와 읽기 전용 메서드를 뜻하며 프리팹 에셋을 제외한 씬의 모든 오브젝트를 대상으로 할 수 있습니다. 쓰기는 설정자와 상태를 바꾸는 메서드를 뜻하며 스크립트가 속한 프롭 내부의 오브젝트에서만 동작합니다. 그 밖의 오브젝트를 대상으로 하면 예외가 발생합니다. 월드 전용 호출도 프롭에서 컴파일하고 로드할 수 있지만 아무 동작도 하지 않습니다. 예외나 로그 없이 `0`, `false`, 빈 값 또는 `null`은 아니지만 처음 사용할 때 실패하는 오브젝트를 반환합니다. 멤버별 배지는 [타입 레퍼런스](/wasm/api/types/)의 각 타입 페이지에서 확인할 수 있습니다.

| 타입 | 프롭 지원 | 월드 전용(프롭에서 동작하지 않음) | 사용 불가 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 모든 쿼리(`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision`을 호출하려면 두 콜라이더 모두 해당 프롭 안에 있어야 합니다. `gravity` 및 기타 설정값 읽기 | `Physics.gravity` 값 설정 | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms`(CCK 모듈에 없으므로 컴파일에 실패합니다) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. 멤버마다 게임을 따로 호출합니다. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, 모든 읽기 접근자, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` 및 기타 변환 메서드. 설정자는 해당 프롭 안의 카메라에서만 사용 가능합니다. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, 커맨드 버퍼 | `CVR.CVRCamera`([CVR 카메라](/wasm/api/cvr-camera/) 참조) |
| `UnityEngine.Transform`, `GameObject` | 씬의 모든 오브젝트에서 읽기(`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). 해당 프롭 안의 오브젝트에 쓰기(`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| 생성자 | 값 및 헬퍼 오브젝트인 `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` 외에 `new PhysicMaterial(...)`, 텍스처 생성자 중 `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)`(게임에서 초기화되지 않은 텍스처를 허용하지 않으므로 `false`를 `createUninitialized`에 전달합니다) | `new Material(...)`, `new Mesh()`, 나머지 모든 `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. 반환되는 오브젝트는 `null`은 아니지만 실제 오브젝트도 아닙니다. | |
| `UnityEngine.Rigidbody` | 씬의 모든 리지드바디에서 읽기가 가능합니다. `velocity`, `drag`, `angularDrag`도 포함되며 게임은 각각 Unity 6의 `linearVelocity`, `linearDamping`, `angularDamping`에 연결합니다. 쓰기 및 `AddForce`는 해당 프롭 안의 리지드바디에서만 가능합니다. | | `linearVelocity`, `linearDamping` 등 Unity 6의 멤버 이름(CCK 모듈에 없으므로 컴파일에 실패합니다) |
| `UnityEngine.Animator` | 씬의 모든 Animator에서 `GetFloat`, `GetBool`, `GetInteger`를 사용할 수 있습니다. `SetFloat`, `SetBool`, `SetTrigger`는 해당 프롭 안의 Animator에서만 사용할 수 있습니다. | | |
| `UnityEngine.AudioSource` | 해당 프롭 안의 AudioSource에서 `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, 모든 읽기 접근자와 `volume`, `pitch`, `spatialBlend`, `spread` 등의 설정자를 사용할 수 있습니다. | `priority`와 `spatialize` 값 설정. 둘 다 읽기는 가능합니다. | `SetSpatializerFloat`(어디서나 `false`를 반환합니다) |
| `UnityEngine.Input` | | 모든 멤버. `0`, `false` 또는 빈 문자열을 반환합니다. | |
| `CVR.CVRInput` | 모든 읽기 멤버(`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). 사용 시 주의 사항은 [CVR 입력](/wasm/api/cvr-input/)에 나와 있습니다. | `Set*` 메서드는 호출한 스크립트의 복사본만 변경합니다. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition`과 `SetOriginRotation`은 `NotImplementedException`을 일으킵니다. |
| `CVR.AvatarPoint` | 읽기 접근자 10개 모두([CVR API](/wasm/api/cvr-bindings/#avatarpoint) 참조) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy`는 소환한 플레이어의 클라이언트에서만 동작합니다. | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity 이벤트 | `Start`, `Update`, `FixedUpdate`, 트리거와 충돌, `OnInputReady`, 플레이어 및 프롭 이벤트 | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` 등 `OnMouse*` 이벤트는 전달되지 않습니다([이벤트](/wasm/events/#mouse-events) 참조). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | 모든 멤버([월드 권한](world-permissions.md#props-and-avatars) 참조) | |

레이를 받는 오버로드도 동작합니다. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`과 시작점과 방향을 따로 받는 형태를 모두 사용할 수 있습니다. Unity에서 `QueryTriggerInteraction`을 받는 모든 쿼리는 WASM에서도 이 인수를 받아 그대로 전달합니다.

`Player.GetUserId()`는 현재 월드에 부여된 권한에 따라 결과가 달라지므로 표에서 제외했습니다. 현재 월드에 사용자 ID 접근 권한이 부여된 뒤에만 실제 ID를 반환하고, 그 외에는 모든 자리가 0인 ID를 반환합니다.

## 플레이어 시점 기준 조준 [#aim-from-the-players-view]

`Camera.main`은 프롭에서도 동작하며 로컬 플레이어의 시점인 게임의 메인 카메라를 반환합니다. 게임에서도 데스크톱 포인터를 조준할 때 이 카메라를 사용하고, 데스크톱 모드에서 카메라의 전방 벡터는 화면의 조준점을 통과합니다. 카메라는 해당 프롭 안에 없으므로 `transform.position`과 `transform.forward`를 읽을 수 있지만 값을 설정하면 예외가 발생합니다.

메인 카메라가 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`를 사용합니다. 이 지점은 아바타의 머리 본에 있는 시점 위치이므로 전방 벡터도 머리 본과 함께 회전합니다. 휴머노이드 아바타가 없으면 플레이어 루트에서 1.6 m 위 지점을 시점으로 사용하고, 상하 기울기 없이 루트의 정면을 향합니다. 조준 방향을 화면의 조준점과 맞춰야 하면 `Camera.main`을 사용합니다.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## 데스크톱 및 VR의 클릭 입력 [#read-clicks-on-desktop-and-in-vr]

데스크톱에서 게임의 기본 입력 설정은 마우스 왼쪽 버튼을 Interact에, 오른쪽 버튼을 Grab에 연결합니다. 이 입력은 `CVRInput.InteractRight`와 `CVRInput.GripRight`, 그리고 `CVRButton.InteractRight`와 `CVRButton.GripRight` 비트에 반영됩니다. VR에서는 오른쪽 컨트롤러의 트리거와 그립 입력이 같은 필드에 반영됩니다. 프롭을 비롯한 모든 스크립트는 입력 프레임마다 한 번씩 갱신된 `CVRInput` 값을 받습니다.

버튼을 누른 순간을 감지하려면 현재 프레임의 상태를 직전 프레임과 직접 비교합니다. 현재 CCK 모듈에서는 상태가 바뀔 때마다 `WasPressedThisFrame`과 `WasReleasedThisFrame`이 모두 true를 반환하므로 버튼을 눌렀는지 뗐는지 구분할 수 없습니다([CVR 입력](/wasm/api/cvr-input/#caveats-in-module-0086) 참조).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput`에는 메뉴가 열려 있는지, 사용자가 텍스트를 입력 중인지 알려 주는 플래그가 없습니다. 메뉴 조작을 위한 클릭을 무시하려면 프롭 안에 `CVRParameterStream`을 두고 `IsAnyMenuOpen`, `ChatBoxIsTyping`, `GrippedObjectRight`를 Animator에 쓰도록 설정한 뒤 스크립트에서 `Animator.GetFloat`로 읽습니다. 같은 파라미터 스트림을 통해 `TriggerRightValue`와 `GripRightValue`도 쓸 수 있으며, 두 값은 `CVRInput.InteractRight`와 `CVRInput.GripRight`와 같은 입력에서 가져옵니다. 게임은 메뉴가 열린 상태에서도 이 입력을 초기화하지 않으므로 메뉴를 클릭하는 입력도 `CVRInput.InteractRight`에 전달됩니다.

프롭에서 `UnityEngine.Input.GetMouseButton`은 아무 동작도 하지 않고 항상 `false`를 반환합니다.

## 프롭의 레이캐스트 처리 [#raycasting-from-a-prop]

다음은 앞서 설명한 내용을 하나로 합친 예제입니다. 소환한 플레이어 쪽 복사본에서만 입력을 처리하고 플레이어 시점을 기준으로 조준하며, 레이캐스트에 맞은 오브젝트마다 접근 가능 여부를 확인한 뒤 계층 구조를 탐색합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

위 예제처럼 `UnityEngine.Object`를 전체 이름으로 작성합니다. CCK 빌드는 모든 스크립트에 `using System;`과 몇 가지 다른 네임스페이스를 추가하므로 `Object`만 쓰면 어느 타입을 가리키는지 모호해져 컴파일에 실패합니다.

범위 검사는 예외적인 상황에 대비한 절차입니다. 현재 게임 빌드에서 플레이어와 게임 자체 오브젝트를 포함해 씬에 존재하는 모든 오브젝트는 `ExternalContent`로 판정되므로 트랜스폼을 읽을 수 있습니다. 프리팹 에셋은 `None`으로 판정되며 모든 읽기 호출에서 예외가 발생합니다. 레이캐스트에 맞은 뒤 콜라이더가 파괴된 경우에도 `GetScopeContext`는 이전 범위를 반환하며 다음 호출에서 예외가 발생합니다(로그에 `NullReferenceException`이 표시됩니다). 파괴된 오브젝트는 `o == null`이 참이 되므로 `Readable`에서 먼저 검사합니다. 검사에는 한 번의 호출 비용이 들며, 레이캐스트가 예상 밖의 오브젝트에 맞아 입력 처리 도중 예외가 발생하는 일을 방지합니다. 쓰기에는 여전히 `Self`가 필요하므로 레이캐스트에 맞은 오브젝트를 움직이거나 활성 상태를 전환하기 전에 해당 비트를 확인합니다.

일부 프롭 제작자는 레이캐스트에 맞은 플레이어나 게임 오브젝트의 트랜스폼에 접근할 때 오류가 발생한다고 보고했습니다. 현재 게임 빌드에서는 읽기 호출로 그 오류가 발생하지 않으므로 오류가 나면 쓰기 호출이었는지 확인합니다. 레이캐스트에 맞은 뒤 오브젝트가 파괴된 경우에는 `NullReferenceException`이 발생합니다.

## 상태 동기화와 나중에 들어온 플레이어 [#syncing-state-and-late-joiners]

게임의 프롭 동기화는 스크립트 네트워킹과 별도로 동작하며 스크립트에는 비용이 들지 않습니다. 스크립트에서 프롭을 움직일 때 게임의 동기화 기능으로 그 움직임을 전달하려면 먼저 두 클라이언트에서 확인합니다. 다른 플레이어도 프롭의 위치를 확인할 수 있어야 한다면 `Networking`으로 위치를 직접 전송할 수도 있습니다.

선택 결과, 점수, 순서 등 스크립트가 정하는 다른 상태는 `Networking.SendMessage`로 전송하기 전까지 해당 클라이언트에만 남습니다. 소환된 프롭마다 지속 전송 한도는 8 KB/s, 순간 전송 한도는 32 KB이고 전송 대기열의 용량은 256 KB입니다. 메시지는 해당 프롭의 복사본에만 전달됩니다. 이미 전송한 메시지는 다시 전달되지 않으므로 프롭을 나중에 로드한 클라이언트는 이전 메시지를 받을 수 없습니다. 나중에 로드한 복사본이 `Start`에서 소환한 플레이어에게 현재 상태를 요청하고, 소환한 플레이어 쪽 복사본이 요청을 받아 송신자에게 응답하도록 구성합니다. [네트워킹](networking.md#late-joiners)에 완전한 프롭 예제가 있으며, [주사위 굴리기](/wasm/examples/prop/dice-roller/)에서도 같은 방식을 더 큰 스크립트에 적용합니다.

## 호출해도 아무 반응이 없습니까? [#why-a-call-silently-does-nothing]

다음 순서대로 가능성이 높은 원인부터 확인합니다.

1. 월드 전용 호출이라 프롭에서 아무 동작도 하지 않는지(`Input`, `Physics.gravity` 설정자, `AudioSource.priority`와 `spatialize` 설정자, `Instantiate`, `new Material(...)`, `FileStorage`), 또는 게임에서 해당 호출 자체를 제공하지 않는지(`AudioSource.SetSpatializerFloat`) 확인합니다.
2. 이벤트가 전달되지 않는지 확인합니다(`OnMouse*`).
3. 설정자의 대상이 해당 프롭 밖의 오브젝트인지 확인합니다. 이 경우에는 예외가 발생하므로 `Player.log`를 확인합니다.
4. 네트워크 한도로 인해 메시지가 폐기되었는지 확인합니다(`Networking.WillMessageBeDropped`로 미리 알 수 있습니다).
5. 스크립트의 소유자 검사에서 즉시 반환되는 복사본에서 실행 중인지, 또는 소환한 플레이어가 나가 어느 복사본도 소유자가 아닌 상태인지 확인합니다.

빌드 단계에서 발생하는 문제는 [문제 해결](/wasm/troubleshooting/)에 나와 있습니다.

## 프레임당 비용 [#cost-per-frame]

프롭 스크립트에는 초당 50 ms씩 보충되는 500 ms의 연산 예산이 주어지며 한 번의 호출에는 2~50 ms를 사용할 수 있습니다([제한](/wasm/limits/) 참조). `RaycastHit`의 읽기 접근자를 비롯한 모든 Unity 멤버는 사용할 때마다 게임을 호출하므로 `hit.point`를 한 번만 읽어 지역 변수에 저장합니다. `Physics.OverlapSphere`, `OverlapBox`, `OverlapCapsule`은 호출할 때마다 새 배열을 할당하며 여기서는 NonAlloc 버전을 사용할 수 없으므로 가능하면 매 프레임 대신 타이머로 일정한 간격을 두고 호출합니다. 한 프레임에 여러 충돌 결과가 필요하면 `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc`, `CapsuleCastNonAlloc`을 사용할 수 있습니다.

`Camera.main`, `LocalPlayer.PlayerObject`, 시점은 캐시하되 플레이어가 데스크톱과 VR 사이를 전환할 때 메인 카메라가 바뀔 수 있으므로 1~2초마다 갱신합니다. 자세한 내용은 [성능](/wasm/performance/)에서 설명합니다.

## 프롭 스크립트 테스트 [#testing-a-prop-script]

에디터의 CCK 테스트 모드에서는 모든 스크립트가 소유자로 실행됩니다. `GetOwnerContext()`가 항상 `Self`이므로 다른 복사본을 위한 코드는 실행되지 않습니다. 해당 코드는 게임에 프롭을 업로드한 뒤 다른 계정으로 실행한 두 번째 클라이언트를 같은 인스턴스에 접속시켜 테스트합니다. 기본 필터에서는 친구가 아닌 플레이어의 클라이언트에 해당 프롭의 스크립트 복사본이 없으므로 두 번째 계정은 친구로 등록되어 있거나 프롭의 Scripts 필터가 Show로 설정되어 있어야 합니다.

1. 첫 번째 클라이언트에서 프롭을 소환하고 두 번째 클라이언트의 복사본이 소환한 플레이어 쪽 상태를 따르는지 확인합니다.
2. 두 번째 클라이언트가 들어오기 전에 프롭을 소환하고, 나중에 로드한 복사본이 상태를 요청하고 받아 오는지 확인합니다.
3. 프롭을 소환한 플레이어가 나갔을 때를 처리하는 프롭이라면 두 번째 클라이언트에 프롭이 남아 있는 상태에서 소환한 플레이어를 인스턴스에서 나가게 합니다.

`WasmUtils.GetOwnerContext()`의 결과를 `Start`에서 태그와 함께 로그에 기록하면 각 클라이언트의 `Player.log`에서 어느 복사본인지 알 수 있습니다.

## 관련 문서 [#related]

[프롭 컨텍스트 예제](/wasm/examples/prop/)에는 권장하는 방식과 피해야 할 방식이 예제와 함께 정리되어 있습니다. [바인딩 목록](/wasm/api/bindings-surface/)에서 모든 멤버를 검색할 수 있고, [네트워킹](networking.md)에서는 복사본 사이의 메시지 전달을 설명하며, [AI를 활용한 WASM 스크립트 작성](/wasm/ai-assisted-authoring/)에는 코딩 도우미에 전달할 안내가 있습니다.
