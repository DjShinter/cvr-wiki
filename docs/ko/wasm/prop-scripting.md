---
title: "프롭 스크립팅 가이드"
description: "CVR WASM 프롭 스크립트에서 호출할 수 있는 API의 범위와 플레이어 시점에 맞춘 조준, 클릭 입력, 레이캐스트, 소유자 전용 처리, 상태 동기화 방법을 설명합니다."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

프롭 스크립트는 프롭 링커를 통해 물리 쿼리와 `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput`, `Networking`을 사용할 수 있습니다. 흔히 막히는 부분은 입력 처리입니다. `UnityEngine.Input`으로 입력을 읽으면 오류 없이 `0` 또는 `false`만 반환되며, 게임은 `OnMouse*` 이벤트도 전달하지 않습니다. 조준 방향은 `Camera.main`을 기준으로 잡되 메인 카메라가 없으면 `GetViewPoint()`로 구합니다. 클릭은 `CVRInput.InteractRight`(데스크톱에서 마우스 왼쪽 버튼)와 `CVRInput.GripRight`(마우스 오른쪽 버튼)로 읽으며, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`일 때만 입력을 처리합니다.

이 페이지의 내용은 현재 게임 빌드(public-scripting 2026-12-08, 빌드 27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)와 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)에서 확인했습니다. 아바타 스크립트도 같은 프롭 링커를 사용하므로 아래 표의 월드 전용 항목이 아바타에도 그대로 적용됩니다. 다만 현재 게임 빌드는 아바타 스크립트에 소유자 컨텍스트를 부여하지 않아 접근 검사를 거치는 멤버를 호출하면 모두 예외가 발생하므로, 프롭에서 동작하는 기능도 아바타에서는 거의 사용할 수 없습니다. `Debug.Log*`, `Object.ToString`, `Object.GetHashCode`를 제외한 모든 Unity 멤버가 접근 검사를 거칩니다. CVR API 중 아바타에서 동작하는 것은 접근 검사가 없는 CVR 읽기 접근자와 `Networking`, `WasmUtils.GetOwnerContext`뿐입니다. 아바타의 소유자 컨텍스트에 관한 제약은 [권한과 접근 제어](/wasm/permissions/)에 설명되어 있습니다.

## 스텁 호출과 접근 검사 실패 [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp`은 프롭에서 사용할 바인딩을 등록하고, `WasmScripting.WasmVM`은 모듈을 실행하기 전에 프롭 링커에 정의되지 않은 임포트를 모두 빈 스텁으로 채웁니다. 스텁은 반환 타입에 따라 `0`, `false`, 각 성분이 0인 벡터, 빈 문자열을 반환하며, 오브젝트를 반환하는 호출에는 원시 핸들 `0`을 돌려줍니다. 게스트는 핸들 `-1`만 `null`로 취급하므로 스텁이 반환한 오브젝트는 `null` 검사에서는 걸러지지 않지만 처음 사용하려는 순간 호출이 실패합니다. 스텁 자체는 예외를 일으키지도 로그를 남기지도 않으므로 프롭에서 월드 전용 API를 호출하면 겉으로는 아무 일도 일어나지 않습니다.

바인딩이 있는 멤버라도 접근 검사를 통과하지 못하면 스크립트에서 `WasmAccessDeniedException`이 발생하며, 호스트는 `Player.log`에 오류를 기록합니다. 이 예외는 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 다룹니다.

## 프롭의 API 지원 범위 [#capability-matrix-for-props]

표에서 읽기는 읽기 접근자와 읽기 전용 메서드를 뜻하며, 프리팹 에셋을 제외한 씬의 모든 오브젝트(범위가 `Self` 또는 `ExternalContent`)를 대상으로 할 수 있습니다. 쓰기는 설정자와 상태를 바꾸는 메서드를 뜻하며, 스크립트가 속한 프롭 안의 오브젝트(범위가 `Self`)만 대상으로 할 수 있습니다. 멤버별 배지는 [타입 레퍼런스](/wasm/api/types/)의 각 타입 페이지에 표시됩니다.

| 타입 | 프롭 지원 | 월드 전용(프롭에서는 스텁) | 바인딩 없음 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 모든 쿼리(`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision`을 호출하려면 두 콜라이더가 모두 스크립트가 속한 프롭 안에 있어야 합니다. `gravity` 및 기타 설정값 읽기 | `Physics.gravity` 값 변경 | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms`(CCK 모듈에 없으므로 사용하면 컴파일에 실패합니다) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. 값을 읽을 때마다 호스트를 한 번 호출합니다. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, 모든 읽기 접근자, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` 등 변환 메서드. 설정자는 스크립트가 속한 프롭 안의 카메라에만 사용할 수 있습니다. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, 커맨드 버퍼 | `CVR.CVRCamera`([CVR 카메라](/wasm/api/cvr-camera/) 참조) |
| `UnityEngine.Transform`, `GameObject` | 씬의 모든 오브젝트가 읽기 대상입니다(`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). 쓰기 대상은 스크립트가 속한 프롭 안의 오브젝트로 제한됩니다(`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| 생성자 | 값이나 헬퍼 오브젝트를 만드는 생성자(`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`)와 게임의 Unity 2022 호환 임포트가 제공하는 `new PhysicMaterial(...)`, 인수 8개를 받는 `new Texture2D(...)` 오버로드 | `new Material(...)`, `new Mesh()`, 나머지 `new Texture2D(...)` 오버로드, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. 스텁으로 대체된 생성자는 핸들이 `0`인 오브젝트를 반환하므로 null 검사로는 걸러지지 않지만, 이 핸들은 실제 오브젝트를 가리키지 않습니다. | |
| `UnityEngine.Rigidbody` | 씬의 모든 리지드바디에서 값을 읽을 수 있습니다. `velocity`, `drag`, `angularDrag`는 각각 게임이 Unity 6의 `linearVelocity`, `linearDamping`, `angularDamping`에 연결합니다. 값 변경과 `AddForce` 호출은 스크립트가 속한 프롭 내부의 리지드바디에만 가능합니다. | | `linearVelocity`, `linearDamping` 등 Unity 6 이름은 CCK 모듈에 없으므로 컴파일에 실패합니다. |
| `UnityEngine.Animator` | 씬의 모든 Animator에서 `GetFloat`, `GetBool`, `GetInteger`를 사용할 수 있습니다. `SetFloat`, `SetBool`, `SetTrigger`는 스크립트가 속한 프롭 안의 Animator에서만 사용할 수 있습니다. | | |
| `UnityEngine.Input` | | 모든 멤버가 스텁으로 대체되며 `0`, `false` 또는 빈 문자열을 반환합니다. | |
| `CVR.CVRInput` | 모든 읽기 멤버(`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). 사용 시 주의 사항은 [CVR 입력](/wasm/api/cvr-input/)에 나와 있습니다. | `Set*` 메서드는 호출한 VM이 가진 복사본만 바꿉니다. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition`과 `SetOriginRotation`은 바인딩되어 있지만 호출하면 `NotImplementedException`이 발생합니다. |
| `CVR.AvatarPoint` | 읽기 접근자 10개 모두([CVR 호스트 함수](/wasm/api/cvr-bindings/#avatarpoint) 참조) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy`는 프롭을 소환한 플레이어의 클라이언트에서만 호출할 수 있습니다. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity 이벤트 | `Start`, `Update`, `FixedUpdate`, 트리거와 충돌, `OnInputReady`, 플레이어와 프롭 관련 이벤트 | | 게임은 `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` 등 `OnMouse*` 이벤트를 스크립트에 전달하지 않습니다([이벤트](/wasm/events/#mouse-events) 참조). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | 모든 멤버 | |

레이를 넘기는 `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` 오버로드와 시작점과 방향을 따로 넘기는 오버로드를 모두 사용할 수 있습니다. `Ray`와 `RaycastHit`는 일반 구조체이며 선형 메모리를 통해 복사됩니다. Unity에서 `QueryTriggerInteraction`을 받는 모든 쿼리는 WASM에서도 이 인수를 받아 값을 바꾸지 않고 전달합니다.

## 플레이어 시점 기준 조준 [#aim-from-the-players-view]

프롭에 바인딩된 `Camera.main`은 로컬 플레이어의 시점을 렌더링하는 메인 카메라를 반환합니다. 게임도 데스크톱 포인터의 조준 방향을 정할 때 `Camera.main`을 사용하며(`ABI_RC.Core.InteractionSystem.ControllerRay`), 데스크톱에서는 카메라의 전방 벡터가 화면의 조준점을 통과합니다. 이 카메라는 스크립트가 속한 프롭 밖에 있어 범위가 `ExternalContent`이므로 `transform.position`과 `transform.forward`를 읽을 수는 있지만 카메라에 쓰기를 시도하면 예외가 발생합니다.

메인 카메라를 가져올 수 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`로 시점을 구합니다. 아바타의 시점 위치에 놓인 이 트랜스폼은 머리 본의 자식이므로 전방 벡터도 머리 본과 함께 회전합니다. 머리 본의 피치가 데스크톱 카메라의 피치와 정확히 일치하는지는 아바타와 IK에 따라 달라지며, 정확한 일치 여부는 확인되지 않았습니다. 휴머노이드 아바타가 없으면 플레이어 루트에서 1.6 m 위 지점을 시점으로 삼고, 상하로 기울이지 않은 채 루트의 정면을 향합니다. 화면의 조준점과 방향을 정확히 맞춰야 하면 `Camera.main`을 사용합니다.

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

데스크톱의 기본 입력 설정에서는 마우스 왼쪽 버튼이 Interact에, 오른쪽 버튼이 Grab에 연결됩니다(`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`에서 `DesktopControls`의 액션을 사용합니다). 두 버튼의 상태는 각각 `CVRInput.InteractRight`와 `CVRInput.GripRight` 필드에 반영되며, `CVRButton.InteractRight`와 `CVRButton.GripRight` 비트로도 확인할 수 있습니다. VR에서는 오른쪽 컨트롤러의 트리거와 그립 입력이 같은 필드에 반영됩니다. 게임은 입력 프레임마다 프롭 VM을 비롯한 모든 VM에 `CVRInput`을 한 번씩 기록합니다.

버튼을 누른 순간을 감지하려면 현재 프레임의 버튼 상태를 직전 프레임과 비교합니다. 현재 CCK 모듈에서는 상태가 바뀔 때마다 `WasPressedThisFrame`과 `WasReleasedThisFrame`이 모두 true를 반환하므로, 두 메서드로는 버튼을 눌렀는지 뗐는지 구분할 수 없습니다([CVR 입력](/wasm/api/cvr-input/#caveats-in-module-0086) 참조).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput`에는 메뉴가 열려 있는지, 사용자가 텍스트를 입력 중인지 알려 주는 플래그가 없습니다. 메뉴를 조작하는 클릭을 프롭에서 무시하려면 프롭 안의 `CVRParameterStream`이 `IsAnyMenuOpen`, `ChatBoxIsTyping`, `GrippedObjectRight` 값을 Animator에 쓰도록 설정한 뒤 스크립트에서 `Animator.GetFloat`로 읽습니다. 같은 파라미터 스트림으로 `TriggerRightValue`와 `GripRightValue`도 Animator에 전달할 수 있으며, 게임은 이 두 값을 `CVRInput.InteractRight`, `CVRInput.GripRight`에 사용하는 것과 같은 입력 관리자 필드에서 읽습니다. 메뉴에 포커스가 있을 때 게임 자체에서 이 입력값을 0으로 처리하는지는 확인되지 않았습니다.

프롭에서 `UnityEngine.Input.GetMouseButton`을 호출하면 언제나 `false`가 반환됩니다. 프롭 링커에는 `Input` 멤버의 바인딩이 없어 실제 버튼 상태를 읽을 수 없습니다.

## 프롭의 레이캐스트 처리 [#raycasting-from-a-prop]

다음 예제에서는 프롭을 소환한 플레이어의 클라이언트에서만 입력을 처리하고, 플레이어 시점을 기준으로 레이캐스트합니다. 레이가 오브젝트에 닿으면 해당 오브젝트에 접근할 수 있는지 먼저 확인한 뒤 계층 구조를 탐색합니다.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

범위 검사는 레이캐스트가 예상 밖의 오브젝트에 닿았을 때를 대비한 절차입니다. 현재 게임 빌드는 플레이어와 `ABI_INTERNAL_OBJECT` 태그가 붙은 게임 자체 오브젝트를 포함해 씬에 존재하는 모든 오브젝트에 `ExternalContent` 범위를 부여하므로 트랜스폼을 읽을 수 있습니다(`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). 프리팹 에셋처럼 범위가 `None`인 핸들을 사용하면 모든 읽기 호출이 거부됩니다. 레이캐스트에 맞은 뒤 콜라이더가 파괴되면 해당 콜라이더를 대상으로 한 다음 호출에서 `WasmInvalidHandleException`이 발생하며, 이때 `GetScopeContext`는 해당 콜라이더의 범위로 `None`을 반환합니다. 호스트를 한 번 호출해 범위를 미리 검사하면 예상 밖의 오브젝트에 닿더라도 입력 처리 중에 예외가 발생하는 일을 막을 수 있습니다. 쓰기에는 여전히 `Self` 범위가 필요하므로 레이캐스트로 찾은 오브젝트를 움직이거나 활성 상태를 토글하기 전에 해당 비트를 확인합니다.

게임의 범위 열거형에는 `GameInternal`(값 4)도 정의되어 있지만, 현재 게임 빌드에서 이 값을 할당하는 코드 경로는 없으며 CCK 모듈의 열거형에도 이 이름이 없습니다. 일부 프롭 제작자는 레이캐스트에 맞은 플레이어나 게임 오브젝트의 트랜스폼에 접근할 때 오류가 발생한다고 보고했습니다. 현재 게임 빌드에서는 읽기 호출로는 그 오류가 발생하지 않으므로, 오류가 나면 쓰기 호출이었는지 또는 오브젝트가 이미 파괴되었는지 확인합니다.

## 소유자 전용 로직 [#owner-only-logic]

프롭 스크립트는 프롭이 로드된 모든 클라이언트에서 실행되지만, `WasmUtils.GetOwnerContext()`는 프롭을 소환한 플레이어의 클라이언트에서만 `CVRScriptOwnerContext.Self`를 반환하고 나머지에서는 `Other`를 반환합니다. 반환값이 `Self`일 때만 입력을 읽고 프롭을 움직이며, 다른 클라이언트가 적용할 상태를 메시지로 보냅니다. 소유자 컨텍스트가 `Other`인 클라이언트는 `Prop.Destroy()`를 호출해도 접근 검사에서 거부됩니다. 적용되는 검사 전체는 [권한과 접근 제어](/wasm/permissions/)에 나와 있습니다.

## 상태 동기화와 나중에 들어온 플레이어 [#syncing-state-and-late-joiners]

게임에 내장된 프롭 동기화는 스크립트 네트워킹과 별도로 이루어지며 스크립트에는 비용이 들지 않습니다. 스크립트만 프롭의 루트를 움직일 때도 게임이 그 움직임을 동기화하는지는 코드에서 확인되지 않았습니다. 프롭을 소환한 플레이어의 클라이언트에서 `CVRParameterStream`도 실행하면 동기화된다는 제작자 보고가 있으므로, 이 동작에 의존하기 전에 인스턴스에서 직접 확인합니다.

선택 결과, 점수, 순서처럼 스크립트가 정한 그 밖의 상태는 `Networking.SendMessage`로 전송하기 전까지 해당 클라이언트에만 남습니다. 프롭 VM마다 지속 전송 한도는 8 KB/s, 순간 전송 한도는 32 KB이고 전송 대기열의 용량은 256 KB입니다. 호스트가 이미 보낸 메시지를 보관하지 않아 프롭을 뒤늦게 로드한 클라이언트는 이전 메시지를 받을 수 없으므로, [주사위 굴리기](/wasm/examples/prop/dice-roller/) 예제처럼 나중에 로드된 스크립트가 `Start`에서 프롭을 소환한 플레이어에게 현재 상태를 요청하도록 구성합니다. 전송 한도와 로그 없이 메시지가 폐기되는 조건은 [네트워킹](/wasm/networking/#props)에 설명되어 있습니다.

## 호출해도 아무 반응이 없고 오류도 기록되지 않습니까? [#why-a-call-silently-does-nothing]

다음 순서대로 가능성이 높은 원인부터 확인합니다.

1. 월드 전용 호출이라 프롭에서 스텁으로 대체되는지 확인합니다(`Input`, `Physics.gravity` 설정자, `Instantiate`, `new Material(...)`, `FileStorage`).
2. 게임에서 전달하지 않는 이벤트에 의존하는지 확인합니다(`OnMouse*`).
3. 설정자의 대상이 스크립트가 속한 프롭 밖에 있는지 확인합니다. 이 경우에는 예외가 발생하므로 `Player.log`에서 오류를 확인합니다.
4. 네트워크 한도를 초과해 메시지가 폐기되었는지 확인합니다(`Networking.WillMessageBeDropped`로 전송 전에 알 수 있습니다).
5. 프롭을 소환하지 않은 플레이어의 클라이언트에서 실행되어 소유자 검사 직후에 반환되는지 확인합니다.

빌드 단계에서 발생하는 문제와 해결 방법은 [문제 해결](/wasm/troubleshooting/)에 나와 있습니다.

## 프레임당 비용 [#cost-per-frame]

프롭 VM의 연산 예산은 최대 500 ms이며 초당 50 ms씩 보충됩니다. 한 번의 호출에 쓸 수 있는 시간은 이 예산 중 2~50 ms입니다([제한](/wasm/limits/) 참조). `RaycastHit`의 읽기 접근자를 비롯한 모든 Unity 멤버는 사용할 때마다 호스트를 호출하므로, `hit.point`는 한 번만 읽어 지역 변수에 저장합니다. `Physics.OverlapSphere`, `OverlapBox`, `OverlapCapsule`은 호출할 때마다 새 배열을 할당하고 겹침 쿼리에는 NonAlloc 버전이 없으므로, 가능하면 타이머를 이용해 매 프레임 대신 일정한 간격으로 호출합니다. 한 프레임에 여러 충돌 결과를 처리해야 한다면 바인딩되어 있는 `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc`, `CapsuleCastNonAlloc`을 사용할 수 있습니다.

`Camera.main`, `LocalPlayer.PlayerObject`, 시점은 캐시해 두되, 플레이어가 데스크톱과 VR 사이를 전환할 때 메인 카메라가 바뀔 수 있으므로 1~2초마다 갱신합니다. 전체 비용 계산 방식은 [성능](/wasm/performance/)에 나와 있습니다.

## 관련 문서 [#related]

[프롭 컨텍스트 예제](/wasm/examples/prop/)에는 권장하는 방식과 피해야 할 방식이 코드 예제와 함께 정리되어 있습니다. 모든 멤버는 [바인딩 목록](/wasm/api/bindings-surface/)에서 검색할 수 있으며, 코딩 도우미에 전달할 안내는 [AI를 활용한 WASM 스크립트 작성](/wasm/ai-assisted-authoring/)에 나와 있습니다.
