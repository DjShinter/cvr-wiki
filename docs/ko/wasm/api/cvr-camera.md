---
title: CVR 카메라
description: "CVR이 관리하는 카메라(CVR.CVRCamera, CVRPlayerCamera, CVRPortableCamera)의 CCK 스텁이 현재 빌드에서 동작하지 않는 이유와 대체 API를 설명합니다."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

프롭이나 월드 스크립트에서 [플레이어의 시점](#the-players-view-cameramain)을 얻으려면 두 콘텐츠 유형에 모두 바인딩된 `UnityEngine.Camera.main`을 사용합니다. 스크립트와 같은 콘텐츠에 넣은 카메라를 제어할 때는 바인딩된 `UnityEngine.Camera` 타입을 사용합니다.

CCK에서 `PlayerCamera`와 `PortableCamera`를 제공하는 `CVR.CVRCamera` 선언은 여전히 남아 있지만, CCK 4.0.3-Preview.2-WASM과 게임의 public-scripting 브랜치 빌드(2026-12-08, 빌드 27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)에는 이 타입의 호스트 바인딩이 없습니다. 이 타입을 사용하는 스크립트는 컴파일되더라도 호스트에서 실제 카메라에 연결되지 않으므로, 바인딩이 다시 제공될 때까지 이 타입에 의존하는 기능은 구현하지 않습니다.

## 카메라 스텁의 선언 [#what-the-stub-declares]

CCK의 `Assembly-CSharp.dll`에 있는 `CVR` 네임스페이스는 카메라 스텁 `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera`와 열거형 `CVR.CVRCameraRenderingMode`를 다음과 같이 선언합니다.

```csharp
public abstract class CVRCamera
{
    public static CVRPlayerCamera   PlayerCamera   { get; internal set; }
    public static CVRPortableCamera PortableCamera { get; internal set; }
    public Camera GetCamera();

    public virtual float GetNearClipPlane();   public virtual void SetNearClipPlane(float v);
    public virtual float GetFarClipPlane();    public virtual void SetFarClipPlane(float v);
    public virtual bool GetAllowHDR();         public virtual void SetAllowHDR(bool v);
    public virtual DepthTextureMode GetDepthTextureMode(); public virtual void SetDepthTextureMode(DepthTextureMode v);
    public virtual bool GetUseOcclusionCulling(); public virtual void SetUseOcclusionCulling(bool v);
    public virtual bool GetAllowMSAA();        public virtual void SetAllowMSAA(bool v);
    public virtual LayerMask GetCullingMask(); public virtual void SetCullingMask(LayerMask v);
    public virtual CameraClearFlags GetClearFlags(); public virtual void SetClearFlags(CameraClearFlags v);
    public virtual Color GetBackgroundColor(); public virtual void SetBackgroundColor(Color v);
    public virtual bool GetLayerCullSpherical(); public virtual void SetLayerCullSpherical(bool v);
    public virtual float[] GetLayerCullDistances(); public virtual void SetLayerCullDistances(float[] arr);
    public virtual void CopyFrom(Camera source);
    public virtual void ResetToDefault();
    public virtual void CopyPostProcessing(Camera sourceCamera);
    public virtual void ClearPostProcessing();
    public Vector3 GetEyePosition(Camera.StereoscopicEye eye);
    public Quaternion GetEyeRotation(Camera.StereoscopicEye eye);
}

public sealed class CVRPlayerCamera : CVRCamera { public CVRCameraRenderingMode GetRenderingMode(); }
public sealed class CVRPortableCamera : CVRCamera { public bool IsActive(); }
public enum CVRCameraRenderingMode { Normal, FakeMultiPass, MockHMD }
```

이 선언은 모두 `#if !CVR_CLIENT` 조건부에 들어 있어 에디터에서 컴파일할 때만 쓰이며, 스크립트 모듈이 실제로 호출하는 코드는 CCK WASM 모듈에서 가져옵니다.

## 현재 빌드의 바인딩 상태 [#status-in-this-build]

CCK와 게임의 바인더 클래스에는 모두 `CVRCamera` 함수가 없으며, `CVR` 모듈도 카메라용 호스트 함수를 제공하지 않습니다. 이전 프리뷰에서는 기존 바인더 구조에 카메라 연결 코드를 직접 작성해 두었지만, Preview.3에서 바인더를 다시 작성하면서 그 코드는 옮겨지지 않았습니다.

게임에는 `CVR.Wrappers` 네임스페이스의 래퍼 타입(`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`)이 여전히 남아 있습니다. 로컬 플레이어를 초기화할 때 `CVRWrappersHelper`가 `CVRCamera.PlayerCamera`와 `CVRCamera.PortableCamera`에 각각 플레이어 카메라(데스크톱과 VR)와 휴대용 카메라를 할당하며, `LocalPlayer.CharacterController` 바인딩도 같은 네임스페이스의 래퍼를 사용합니다. 이후 빌드에서 이 래퍼를 통해 카메라를 바인딩할 수는 있지만, 현재 WASM에서 카메라 래퍼에 접근할 방법은 없습니다.

모듈이 게임에 정의되지 않은 카메라 함수를 임포트하면 `WasmVM.FillNonLinkedWithEmptyStubs`가 해당 함수를 반환값이 0인 스텁으로 채웁니다. 스크립트에서는 `PlayerCamera`와 `PortableCamera`를 `null`로 보고, 두 카메라의 설정자를 호출해도 아무 동작도 하지 않는 것으로 간주합니다.

## 대체 카메라 API [#what-to-use-instead]

카메라를 직접 제어하려면 스크립트와 같은 콘텐츠에 `Camera`를 넣고, 바인딩된 `UnityEngine.Camera` 멤버를 통해 클리핑 평면, 컬링 마스크, Clear Flags, `targetTexture` 등을 다룹니다. 설정자는 카메라가 스크립트의 콘텐츠 범위 안에 있을 때만 동작하며, `Camera.Render`, `RenderWithShader`, 커맨드 버퍼 메서드, `RenderToCubemap`은 월드에서만 사용할 수 있습니다. 멤버별 지원 범위는 [바인딩 목록](bindings-surface.mdx)에 나와 있습니다.

스크립트가 속한 콘텐츠의 카메라에서 로컬 플레이어의 머리를 숨기려면 `LocalPlayer.SetHeadHiddenCamera(camera, true)`를 호출합니다. 이 함수는 [CVR 호스트 함수](cvr-bindings.md#localplayer)에 설명되어 있습니다.

## 플레이어 시점과 Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main`은 두 링커에 모두 바인딩되어 있으므로 월드와 프롭 스크립트에서 읽을 수 있습니다. 반환값은 데스크톱과 VR에서 로컬 플레이어의 시점에 해당하는 게임의 메인 카메라이며, 데스크톱 포인터의 조준 방향도 게임이 이 카메라를 기준으로 계산합니다(`Assembly-CSharp.dll`의 `ABI_RC.Core.InteractionSystem.ControllerRay`). 이 바인딩은 정적 대상에 소유자 마스크 `Any`를 적용해 접근을 검사합니다. 월드와 프롭 스크립트는 이 검사를 통과하지만, 아바타 스크립트는 [권한](../permissions.md)에 설명된 소유자 컨텍스트 제약으로 인해 접근 검사가 있는 다른 호출과 마찬가지로 이 검사를 통과하지 못합니다.

메인 카메라는 스크립트가 속한 콘텐츠 밖에 있으므로 핸들의 범위는 `ExternalContent`입니다. 프롭 스크립트에서 `transform.position`, `transform.forward`, `fieldOfView`를 읽거나 `ScreenPointToRay`와 `ViewportPointToRay`를 호출할 수 있지만, 설정자는 모두 `Self` 범위를 요구하므로 호출하면 `WasmAccessDeniedException`이 발생합니다. 메인 카메라 태그가 지정된 활성 카메라가 없으면 `Camera.main`은 `null`을 반환하므로 사용 전에 반환값을 확인합니다. 플레이어가 데스크톱과 VR을 오갈 때 메인 카메라 오브젝트가 교체되는지는 확인되지 않았으므로, 카메라 참조를 캐시할 때는 1~2초마다 갱신합니다.

`LocalPlayer.PlayerObject`에서 `Player.GetViewPoint()`를 호출해 얻는 시점은 카메라 대신 아바타의 머리 본을 따라갑니다. 조준 방향이 데스크톱의 조준점과 정확히 일치해야 한다면 `Camera.main`을 우선 사용하고, 카메라를 가져올 수 없을 때는 머리 본을 따르는 시점을 대안으로 사용합니다. 시점을 활용하는 예는 [프롭 스크립팅 가이드](../prop-scripting.md#aim-from-the-players-view)에, 관련 API 설명은 [CVR 호스트 함수](cvr-bindings.md#avatarpoint)에 나와 있습니다.

## 관련 문서 [#related]

카메라와 함께 쓸 수 있는 함수와 타입은 [CVR 호스트 함수](cvr-bindings.md)와 [UnityEngine 바인딩 목록](unity-surface.md)에서 확인할 수 있으며, 샌드박스에서 빠진 기능은 [노출되지 않은 API](not-exposed.md)에 정리되어 있습니다.
