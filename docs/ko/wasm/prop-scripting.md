---
title: "프롭 스크립팅 가이드"
description: "CVR WASM 프롭 스크립트에서 호출할 수 있는 API를 알아보고, 플레이어 시점으로 조준하기, 클릭 읽기, 레이캐스트, 소유자 전용 로직, 동기화 방법을 살펴봅니다."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

프롭 스크립트는 프롭 링커를 통해 물리 쿼리, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput`, `Networking`을 사용합니다. 입력에서 막히기 쉽습니다. `UnityEngine.Input`으로 값을 읽으면 오류 없이 `0` 또는 `false`가 반환되고, 게임은 스크립트에 `OnMouse*` 이벤트를 보내지 않습니다. 기본 조준 방향은 `Camera.main`에서 얻고, 카메라가 없으면 `GetViewPoint()`를 사용하세요. 클릭은 `CVRInput.InteractRight`(데스크톱에서 마우스 왼쪽 버튼)와 `CVRInput.GripRight`(마우스 오른쪽 버튼)로 읽고, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`일 때만 입력을 처리하세요.

이 페이지의 내용은 현재 게임 빌드(public-scripting 2026-11-28 (build 27001621))와 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)에서 확인했습니다. 아바타 스크립트도 같은 프롭 링커에 연결되므로 아래 표의 월드 전용 열이 그대로 적용됩니다. 다만 프롭에서 동작한다고 표시된 항목도 아바타에서는 대부분 실행할 수 없습니다. 현재 게임 빌드는 아바타 스크립트에 소유자 컨텍스트를 부여하지 않아서 접근 검사가 있는 멤버는 모두 예외를 일으킵니다. `Debug.Log*`, `Object.ToString`, `Object.GetHashCode`를 제외한 모든 Unity 멤버가 여기에 해당합니다. 아바타에서는 접근 검사가 없는 CVR 접근자와 `Networking`, `WasmUtils.GetOwnerContext`만 동작합니다. 아바타 소유자 관련 제약은 [권한과 접근 제어](/wasm/permissions/)를 참고하세요.

## 호출해도 아무 동작이 없는 이유

`WasmScripting.BindingManager.BindProp`은 프롭에서 제공되는 API를 등록합니다. 모듈이 실행되기 전에 `WasmScripting.WasmVM`은 프롭 링커에 정의가 없는 임포트마다 빈 스텁을 채웁니다. 이 스텁은 `0`, `false`, 영벡터, 빈 문자열처럼 0으로 초기화한 결과를 돌려줍니다. 오브젝트를 반환하는 호출에서는 원시 핸들 `0`을 돌려줍니다. 게스트는 핸들이 `-1`일 때만 `null`로 처리하므로 스텁이 반환한 오브젝트는 `null`이 아니지만 처음 사용하는 순간 호출이 실패합니다. 스텁 자체는 예외를 일으키거나 로그를 남기지 않으므로 프롭에서 월드 전용 API를 호출하면 아무 일도 일어나지 않은 것처럼 보입니다.

바인딩된 멤버가 접근 검사에서 거부되면 스크립트에서 `WasmAccessDeniedException`이 발생하고 호스트는 `Player.log`에 오류를 남깁니다. 자세한 내용은 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)을 참고하세요.

## 프롭에서 사용할 수 있는 API

표에서 읽기는 접근자와 읽기 전용 메서드를 뜻합니다. 프리팹 에셋을 제외한 씬 내 오브젝트(범위가 `Self` 또는 `ExternalContent`)를 받을 수 있습니다. 쓰기는 설정자와 값을 변경하는 메서드를 뜻하며, 자신의 프롭 내부 오브젝트(범위가 `Self`)만 받습니다. 각 멤버의 배지는 [타입 레퍼런스](/wasm/api/types/)에서 해당 타입의 페이지를 열어 확인하세요.

| 타입 | 프롭에서 동작 | 월드 전용(프롭에서는 스텁) | 어디에도 바인딩되지 않음 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 모든 쿼리(`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision`은 두 콜라이더가 모두 자신의 프롭 안에 있어야 합니다. `gravity` 및 기타 설정 읽기 | `Physics.gravity` 설정 | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms`(CCK 모듈에 없어 컴파일에 실패합니다) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. 각각 호스트를 한 번 호출합니다. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, 모든 접근자, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` 및 기타 변환 메서드. 설정자는 자신의 프롭 안에 있는 카메라에만 사용할 수 있습니다. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, 커맨드 버퍼 | `CVR.CVRCamera`([CVR 카메라](/wasm/api/cvr-camera/) 참고) |
| `UnityEngine.Transform`, `GameObject` | 씬의 모든 오브젝트에서 읽기(`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). 자신의 프롭 안에서 쓰기(`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| 생성자 | 값과 헬퍼 오브젝트를 만드는 생성자(`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, 모든 `new Texture2D(...)`, `new PhysicMaterial(...)`(이제 어디에도 바인딩되지 않음), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. 스텁으로 대체된 생성자는 핸들이 `0`인 오브젝트를 반환합니다. null 검사를 통과하지만 실제 오브젝트는 아닙니다. | |
| `UnityEngine.Animator` | 씬의 모든 Animator에서 `GetFloat`, `GetBool`, `GetInteger`. 자신의 프롭 안에 있는 Animator에서 `SetFloat`, `SetBool`, `SetTrigger` | | |
| `UnityEngine.Input` | | 모든 멤버. `0`, `false` 또는 빈 문자열을 반환합니다. | |
| `CVR.CVRInput` | 모든 읽기(`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). [CVR 입력](/wasm/api/cvr-input/)의 주의 사항을 참고하세요. | `Set*` 메서드는 현재 VM의 복사본만 변경합니다. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition`과 `SetOriginRotation`은 바인딩되어 있지만 `NotImplementedException`을 일으킵니다. |
| `CVR.AvatarPoint` | 접근자 10개 모두([CVR 호스트 함수](/wasm/api/cvr-bindings/#avatarpoint) 참고) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy`는 소환한 플레이어의 클라이언트에서만 동작합니다. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity 이벤트 | `Start`, `Update`, `FixedUpdate`, 트리거, 충돌, `OnInputReady`, 플레이어 및 프롭 이벤트 | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` 등 `OnMouse*` 이벤트는 전달되지 않습니다([이벤트](/wasm/events/#mouse-events) 참고). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | 모든 멤버 | |

레이를 인수로 받는 오버로드도 동작합니다. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` 형태와 시작점과 방향을 따로 받는 형태를 모두 사용할 수 있습니다. `Ray`와 `RaycastHit`는 선형 메모리를 통해 복사되는 일반 구조체입니다. Unity에서 `QueryTriggerInteraction`을 받는 모든 쿼리는 여기서도 같은 값을 받아 변경 없이 전달합니다.

## 플레이어 시점으로 조준하기

프롭에 바인딩된 `Camera.main`은 로컬 플레이어의 시점을 보여 주는 게임의 메인 카메라를 반환합니다. 게임에서 데스크톱 포인터를 조준할 때도 `Camera.main`을 사용합니다(`ABI_RC.Core.InteractionSystem.ControllerRay`). 데스크톱에서는 카메라의 전방 벡터가 화면의 조준점 방향을 향합니다. 카메라가 자신의 프롭 밖에 있어 범위는 `ExternalContent`입니다. `transform.position`과 `transform.forward`를 읽을 수 있지만 값을 설정하면 예외가 발생합니다.

메인 카메라가 없으면 `LocalPlayer.PlayerObject.GetViewPoint()`를 사용하세요. 이 호출은 아바타의 시점 위치에 놓여 있고 머리 본을 부모로 둔 트랜스폼을 반환합니다. 전방 벡터도 머리 본을 따라 회전합니다. 머리 본의 피치가 데스크톱 카메라의 피치와 정확히 일치하는지는 아바타와 IK에 따라 달라지며, 확인되지 않았습니다. 휴머노이드 아바타가 없으면 플레이어 루트에서 1.6 m 위로 시점이 옮겨지고, 시점의 피치는 0이고 방향은 루트의 정면과 같습니다. 조준 방향이 조준점과 정확히 일치해야 하면 `Camera.main`을 사용하세요.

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

## 데스크톱과 VR에서 클릭 읽기

데스크톱에서 게임의 기본 입력 바인딩은 왼쪽 마우스 버튼을 Interact에, 오른쪽 마우스 버튼을 Grab에 할당합니다(`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`에서 `DesktopControls`의 액션을 사용). 이 입력은 `CVRInput.InteractRight`와 `CVRInput.GripRight`에 반영되며, `CVRButton.InteractRight`와 `CVRButton.GripRight` 비트에도 반영됩니다. VR에서는 오른쪽 컨트롤러의 트리거와 그립이 같은 필드의 값을 결정합니다. 게임은 입력 프레임마다 프롭을 포함한 모든 VM에 `CVRInput`을 한 번 기록합니다.

버튼을 막 눌렀는지 확인하려면 현재 프레임과 이전 프레임을 비교하세요. 현재 CCK 모듈에서 `WasPressedThisFrame`과 `WasReleasedThisFrame`은 상태가 바뀔 때마다 둘 다 true를 반환하므로 버튼을 누른 것과 뗀 것을 구분하지 못합니다([CVR 입력](/wasm/api/cvr-input/#caveats-in-module-0086) 참고).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput`에는 메뉴가 열려 있거나 사용자가 입력 중임을 나타내는 플래그가 없습니다. 메뉴로 향하는 클릭을 무시해야 한다면 프롭 안에 `CVRParameterStream`을 두고 `IsAnyMenuOpen`, `ChatBoxIsTyping`, `GrippedObjectRight` 값을 Animator에 쓰도록 설정하세요. 스크립트에서는 `Animator.GetFloat`로 이 값을 읽으세요. 같은 파라미터 스트림에서 `TriggerRightValue`와 `GripRightValue`도 쓸 수 있습니다. 게임은 이 값을 `CVRInput.InteractRight`, `CVRInput.GripRight`와 동일한 입력 관리자 필드에서 읽습니다. 메뉴에 포커스가 있을 때 게임이 이미 이 입력을 0으로 만드는지는 확인되지 않았습니다.

프롭에서는 `UnityEngine.Input.GetMouseButton`이 항상 `false`를 반환합니다. 프롭 링커가 `Input` 멤버를 하나도 바인딩하지 않기 때문입니다.

## 프롭에서 레이캐스트하기

프롭을 소환한 플레이어 쪽의 스크립트만 입력을 처리하고, 플레이어 시점을 기준으로 조준합니다. 레이캐스트에 맞은 오브젝트의 계층을 탐색하기 전에 접근할 수 있는지 확인합니다.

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

범위 검사는 예외가 생길 수 있는 경우를 처리하기 위해 넣습니다. 현재 게임 빌드는 플레이어와 `ABI_INTERNAL_OBJECT` 태그가 붙은 게임 자체 오브젝트를 포함해 씬에 살아 있는 모든 오브젝트에 `ExternalContent` 범위를 부여합니다(`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). 따라서 트랜스폼을 읽을 수 있습니다. 프리팹 에셋처럼 범위가 `None`인 핸들은 모든 읽기 호출에서 거부됩니다. 레이캐스트에 맞은 콜라이더가 이후 파괴되면 그 콜라이더에 대한 다음 호출은 `WasmInvalidHandleException`을 일으키고, `GetScopeContext`는 그런 콜라이더에 대해 `None`을 반환합니다. 이 검사에는 호스트 호출이 한 번 필요하고, 예상치 못한 오브젝트에 맞더라도 입력 처리 도중 예외가 발생하는 것을 막아 줍니다. 쓰기에는 `Self` 범위가 필요하므로 맞은 대상을 움직이거나 토글하기 전에 해당 비트를 확인하세요.

게임의 범위 열거형에는 `GameInternal`(값 4)도 있지만 현재 게임 빌드에서 이 값을 할당하는 코드 경로는 없고, CCK 모듈 쪽 열거형에도 이 이름이 없습니다. 일부 프롭 제작자는 레이캐스트에 맞은 플레이어나 게임 오브젝트의 트랜스폼에 접근할 때 오류가 발생한다고 보고했습니다. 현재 게임 빌드에서는 읽기 호출로 그 오류가 발생하지 않으므로, 오류가 보이면 쓰기 호출이었는지 또는 오브젝트가 이미 파괴되었는지 확인하세요.

## 소유자 전용 로직

프롭 스크립트는 프롭이 로드된 모든 클라이언트에서 실행됩니다. `WasmUtils.GetOwnerContext()`는 소환한 플레이어의 클라이언트에서는 `CVRScriptOwnerContext.Self`를, 나머지 클라이언트에서는 `Other`를 반환합니다. `Self`일 때만 입력을 읽고 프롭을 움직이며, 다른 클라이언트가 적용할 상태를 메시지로 보내세요. `Other`인 클라이언트에서 `Prop.Destroy()`를 호출하면 거부됩니다. 접근 검사 전체 목록은 [권한과 접근 제어](/wasm/permissions/)에서 확인하세요.

## 상태 동기화와 나중에 들어온 플레이어

게임 자체의 프롭 동기화는 스크립트 네트워킹과 별개로 동작하며 스크립트에 추가 비용이 들지 않습니다. 스크립트만 루트를 움직일 때 그 움직임이 동기화되는지는 코드에서 확인되지 않았습니다. 프롭을 소환한 클라이언트에서 `CVRParameterStream`도 실행하면 동기화된다는 제작자 보고가 있으니, 이 동작에 의존하기 전에 인스턴스에서 직접 테스트하세요.

선택, 점수, 순서처럼 스크립트에서 결정한 나머지 상태는 `Networking.SendMessage`로 보내기 전까지 로컬에만 남습니다. 프롭 VM마다 지속 전송 한도는 8 KB/s, 순간 전송 한도는 32 KB, 전송 대기열은 256 KB입니다. 호스트가 전송 기록을 보관하지 않으므로 프롭을 나중에 로드한 클라이언트는 이전 메시지를 받지 못합니다. [주사위 굴리기](/wasm/examples/prop/dice-roller/) 예제처럼 뒤늦게 로드된 스크립트가 `Start`에서 소환한 플레이어에게 현재 상태를 요청하도록 만드세요. 세부 사항과 로그 없이 메시지가 폐기되는 조건은 [네트워킹](/wasm/networking/#props)을 참고하세요.

## 오류 없이 동작하지 않는 호출 확인하기

가능성이 높은 원인부터 순서대로 확인하세요.

1. 월드 전용 호출이라 프롭 링커가 스텁으로 대체합니다(`Input`, `Physics.gravity` 설정자, `Instantiate`, `new Material(...)`, `FileStorage`).
2. 게임이 해당 이벤트(`OnMouse*`)를 보내지 않습니다.
3. 설정자가 프롭 밖의 오브젝트를 대상으로 합니다. 이때는 예외가 발생하므로 `Player.log`를 확인하세요.
4. 네트워크 한도를 넘어 메시지가 폐기되었습니다(`Networking.WillMessageBeDropped`로 미리 확인할 수 있습니다).
5. 다른 플레이어 쪽의 스크립트가 실행되어 소유자 검사에서 바로 반환됩니다.

빌드 단계에서 생기는 문제는 [문제 해결](/wasm/troubleshooting/)을 참고하세요.

## 프레임당 비용

프롭 VM에는 500 ms의 연산 예산이 있으며 초당 50 ms가 충전됩니다. 호출 한 번에는 이 예산에서 2~50 ms를 쓸 수 있습니다([제한](/wasm/limits/) 참고). `RaycastHit`의 접근자를 포함한 Unity 멤버를 사용할 때마다 호스트를 호출하므로, `hit.point`는 한 번만 읽고 지역 변수에 저장하세요. `Physics.OverlapSphere`, `OverlapBox`, `OverlapCapsule`은 호출할 때마다 새 배열을 할당하며, 겹침 쿼리에는 NonAlloc 버전이 없습니다. 가능하면 매 프레임 호출하지 말고 타이머를 사용해 일정 간격으로 실행하세요. 한 프레임에 여러 히트를 처리해야 할 때는 바인딩된 `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc`, `CapsuleCastNonAlloc`을 사용하세요.

`Camera.main`, `LocalPlayer.PlayerObject`, 시점은 캐시하고 1~2초마다 갱신하세요. 플레이어가 데스크톱과 VR 사이를 전환할 때 메인 카메라가 바뀔 수 있습니다. 비용이 어떻게 계산되는지는 [성능](/wasm/performance/)에서 확인할 수 있습니다.

## 관련 문서

[프롭 컨텍스트 예제](/wasm/examples/prop/)에서 권장하는 패턴과 피해야 할 패턴을 예제로 확인할 수 있습니다. [바인딩 목록](/wasm/api/bindings-surface/)에서는 모든 멤버를 검색할 수 있고, [AI로 WASM 스크립트 작성하기](/wasm/ai-assisted-authoring/)에는 코딩 도우미에 전달할 설명이 있습니다.
