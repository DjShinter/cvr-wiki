---
title: CVR 카메라
description: "CVR이 관리하는 카메라(CVR.CVRCamera, CVRPlayerCamera, CVRPortableCamera)의 CCK 스텁이 현재 빌드에서 동작하지 않는 이유와 대신 쓸 API를 설명합니다."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

플레이어의 시점이 필요하면 프롭과 월드에 바인딩된 `UnityEngine.Camera.main`을 사용하세요. 자세한 내용은 [아래](#the-players-view-cameramain)를 참고하세요. 내 콘텐츠에 넣은 카메라에는 바인딩된 `UnityEngine.Camera` 타입을 사용하세요.

CCK에는 여전히 `PlayerCamera`와 `PortableCamera`가 포함된 `CVR.CVRCamera`가 있습니다. CCK 4.0.3-Preview.2-WASM에는 이 멤버의 호스트 바인딩이 없고, 게임 빌드(public-scripting 2026-11-28, 빌드 27001621)에도 등록돼 있지 않습니다. 이 타입을 사용하는 스크립트는 컴파일되지만 호스트에서 실제 카메라와 연결되지 않으므로, 바인딩이 다시 제공될 때까지 이 타입에 의존하는 기능을 만들지 마세요.

## 스텁에 선언된 멤버

CCK의 `Assembly-CSharp.dll`에서 `CVR` 네임스페이스에 속한 스텁인 `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera`와 `CVR.CVRCameraRenderingMode` 열거형에는 다음과 같은 선언이 있습니다.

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

이 선언은 모두 `#if !CVR_CLIENT` 안에 있어 에디터에서 컴파일할 때만 사용됩니다. 모듈이 실제로 호출하는 코드는 CCK WASM 모듈에서 가져옵니다.

## 현재 빌드에서의 동작

CCK와 게임 양쪽의 바인더 클래스에 `CVRCamera` 함수가 없으며, `CVR` 모듈에도 카메라용 호스트 함수가 없습니다. 이전 프리뷰는 옛 바인더 구조에서 직접 작성한 코드로 카메라를 연결했습니다. Preview.3에서 바인더를 다시 작성하면서 이 연결은 빠졌습니다.

게임의 `CVR.Wrappers` 네임스페이스에는 여전히 래퍼 타입(`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`)이 있습니다. 로컬 플레이어를 초기화할 때 `CVRWrappersHelper`는 `CVRCamera.PlayerCamera`(데스크톱 및 VR 카메라)와 `CVRCamera.PortableCamera`에 값을 할당합니다. `LocalPlayer.CharacterController` 바인딩도 같은 네임스페이스의 래퍼를 사용합니다. 이후 빌드에서 카메라 래퍼를 바인딩할 수 있지만 현재는 WASM에 노출돼 있지 않습니다.

모듈이 게임에 정의되지 않은 카메라 함수를 임포트하면 `WasmVM.FillNonLinkedWithEmptyStubs`가 해당 함수를 0을 반환하는 스텁으로 정의합니다. 따라서 `PlayerCamera`와 `PortableCamera`는 `null`로, 두 카메라의 설정자는 아무 효과가 없는 것으로 간주하세요.

## 사용할 수 있는 카메라 API

직접 제어할 카메라가 필요하면 콘텐츠에 `Camera`를 넣고 바인딩된 `UnityEngine.Camera` 멤버로 제어하세요. 클리핑 평면, 컬링 마스크, 클리어 플래그, `targetTexture` 등을 사용할 수 있습니다. 설정자는 카메라가 내 범위에 있을 때만 동작합니다. `Camera.Render`, `RenderWithShader`, 커맨드 버퍼 메서드, `RenderToCubemap`은 월드 전용입니다. [바인딩 목록](bindings-surface.mdx)을 참고하세요.

내 카메라에 로컬 플레이어의 머리가 보이지 않도록 하려면 `LocalPlayer.SetHeadHiddenCamera(camera, true)`를 호출하세요. [CVR 호스트 함수](cvr-bindings.md#localplayer)를 참고하세요.

## Camera.main으로 얻는 플레이어 시점 [#the-players-view-cameramain]

`UnityEngine.Camera.main`은 두 링커에 모두 바인딩되어 월드와 프롭 스크립트에서 호출할 수 있습니다. 이 속성은 데스크톱과 VR에서 로컬 플레이어의 시점을 담당하는 게임의 메인 카메라를 반환합니다. 게임도 이 카메라를 기준으로 데스크톱 포인터의 조준 방향을 계산합니다(`Assembly-CSharp.dll`의 `ABI_RC.Core.InteractionSystem.ControllerRay`). 이 바인딩은 정적 대상을 기준으로 소유자 마스크 `Any`를 검사하며 월드와 프롭에서는 통과합니다. 아바타 스크립트는 [권한](../permissions.md)에서 설명하는 소유자 컨텍스트 제약 때문에 접근 검사가 있는 다른 호출과 마찬가지로 이 검사에 실패합니다.

게임이 관리하는 카메라이므로 핸들의 범위는 `ExternalContent`입니다. 프롭에서 `transform.position`, `transform.forward`, `fieldOfView`를 읽거나 `ScreenPointToRay`와 `ViewportPointToRay`를 호출할 수 있습니다. 설정자에는 `Self` 범위가 필요하므로 어느 설정자를 호출해도 `WasmAccessDeniedException`이 발생합니다. 메인 카메라 태그가 붙은 활성 카메라가 없으면 `Camera.main`은 `null`을 반환하므로 사용 전에 확인하세요. 플레이어가 데스크톱과 VR 사이를 전환할 때 메인 카메라 오브젝트가 교체되는지는 확인되지 않았습니다. 참조를 캐시한다면 1~2초마다 갱신하세요.

`LocalPlayer.PlayerObject`에서 `Player.GetViewPoint()`를 호출해 시점을 얻을 수도 있습니다. 이 시점은 아바타의 머리 본을 따라갑니다. 데스크톱 조준점과 정확히 일치해야 한다면 `Camera.main`을 사용하고, 카메라를 가져올 수 없을 때 시점을 사용하세요. [프롭 스크립팅 가이드](../prop-scripting.md#aim-from-the-players-view)와 [CVR 호스트 함수](cvr-bindings.md#avatarpoint)를 참고하세요.

## 관련 문서

[CVR 호스트 함수](cvr-bindings.md), [UnityEngine 바인딩 목록](unity-surface.md), [노출되지 않은 API](not-exposed.md)를 참고하세요.
