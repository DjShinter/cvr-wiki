---
title: CVR 카메라
description: "플레이어 시점은 Camera.main, 그 외는 Camera 컴포넌트를 씁니다. CCK의 CVR.CVRCamera 타입은 현재 사용 불가입니다."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

플레이어의 시점에서 조준하거나 바라보는 방향을 읽으려면 `UnityEngine.Camera.main`을 사용합니다. 감시 카메라나 거울 카메라처럼 직접 제어할 카메라는 스크립트와 같은 콘텐츠에 `Camera`를 추가하고 바인딩된 Unity 멤버로 제어합니다. CCK는 Unity에서 `CVR.CVRCamera` 클래스도 보여 줍니다. 여기에는 `PlayerCamera`와 `PortableCamera`가 있지만, 이를 사용하는 스크립트는 빌드에 실패합니다.

## 플레이어의 시점과 Camera.main [#the-players-view-cameramain]

`Camera.main`은 월드와 프롭 스크립트에서 동작하며, 플레이어가 화면을 보는 데 사용하는 게임의 메인 카메라를 반환합니다. 게임 자체에서도 이 카메라를 기준으로 화면의 레이를 계산합니다. 각 클라이언트에서는 해당 컴퓨터의 플레이어 카메라를 가져오므로 프롭의 각 스크립트 인스턴스는 로컬 플레이어의 시점을 따라갑니다. 현재 게임 빌드에서는 접근 검사를 거치는 다른 호출과 마찬가지로 아바타 스크립트에서 호출하면 예외가 발생합니다.

메인 카메라는 스크립트가 속한 콘텐츠 밖에 있으므로 읽을 수만 있고 변경할 수는 없습니다. 프롭에서 `transform.position`, `transform.forward`, `fieldOfView`를 읽거나 `ScreenPointToRay`와 `ViewportPointToRay`를 호출할 수 있습니다. 메인 카메라의 설정자를 호출하면 모두 `... requires Self scope, the target object is ExternalContent.`라는 메시지와 함께 예외가 발생합니다.

메인 카메라 태그가 지정된 활성 카메라가 없으면 `Camera.main`은 `null`을 반환합니다. 반환값을 확인하고 카메라 참조를 계속 유지하는 대신 1~2초마다 다시 가져옵니다.

아래 프롭 스크립트는 오브젝트를 로컬 플레이어의 시점에서 2m 앞에 띄우고 플레이어가 바라보는 방향으로 회전시킵니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LookPointer : WasmBehaviour
{
    Camera view;
    float refreshAt;

    void Update()
    {
        if (view == null || Time.time > refreshAt)
        {
            view = Camera.main;          // the local player's view, or null
            refreshAt = Time.time + 2f;
        }
        if (view == null) return;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        transform.SetPositionAndRotation(ray.origin + ray.direction * 2f, Quaternion.LookRotation(ray.direction));
    }
}
```

각 클라이언트는 프롭을 해당 컴퓨터의 플레이어 앞으로 이동시키므로 플레이어마다 프롭의 위치와 방향이 다르게 보입니다. 모두에게 프롭을 소환한 플레이어의 조준 방향을 보여 주려면 소환한 플레이어의 클라이언트에서 계산한 결과를 [네트워킹](../networking.md)으로 전송합니다.

플레이어가 바라보는 방향을 알아내는 또 다른 방법은 `Player.GetViewPoint()`를 사용하는 것입니다. 카메라 대신 아바타의 머리 본을 따라 움직이는 시점을 반환하며 원격 플레이어를 대상으로도 사용할 수 있습니다. 조준 방향이 데스크톱의 조준점과 일치해야 한다면 `Camera.main`을 우선 사용하고, 다른 플레이어에 대해서는 아바타의 시점을 사용합니다([AvatarPoint](cvr-bindings.md#avatarpoint) 및 [프롭 스크립팅 가이드](../prop-scripting.md) 참조).

## 스크립트가 속한 콘텐츠의 카메라 [#cameras-in-your-own-content]

월드나 프롭에 넣은 `Camera`가 스크립트와 같은 콘텐츠에 속하면 스크립트에서 클리핑 평면, 컬링 마스크, Clear Flags, 시야각, `targetTexture`를 설정할 수 있습니다. 프롭에서도 가능합니다. 직접 렌더링하는 기능은 월드 전용입니다. `Camera.Render`, `RenderWithShader`, `RenderToCubemap`과 커맨드 버퍼 메서드는 프롭에서 아무 동작도 하지 않습니다([월드 전용 멤버](unity-surface.md#world-only-members) 참조).

이런 카메라에서 로컬 아바타의 머리가 보이지 않게 하려면 `LocalPlayer.SetHeadHiddenCamera(camera, true)`를 호출합니다([LocalPlayer](cvr-bindings.md#localplayer) 참조). 카메라는 스크립트와 같은 콘텐츠에 속해야 하며 월드와 프롭 스크립트에서 사용할 수 있습니다.

## CCK의 CVR.CVRCamera [#cvrcvrcamera-in-the-cck]

CCK의 Unity용 API에는 다음 타입이 선언되어 있으므로 에디터의 자동 완성 목록에 나타납니다.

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

스크립트를 빌드할 때 사용하는 API인 CCK WASM 모듈 0.0.86에는 이 타입이 없으며 게임에서도 관련 기능을 제공하지 않습니다. 따라서 이 타입을 사용하는 스크립트는 Unity에서 컴파일되더라도 빌드에 실패합니다. `CVRCamera.PlayerCamera`를 사용하면 CS0103(`The name 'CVRCamera' does not exist in the current context`), 이 타입 중 하나로 변수를 선언하면 CS0246, 전체 이름인 `CVR.CVRCamera`를 사용하면 CS0234 오류가 발생합니다. 대신 `Camera.main`과 스크립트가 속한 콘텐츠의 카메라를 사용합니다.

## 관련 문서 [#related]

[CVR API](cvr-bindings.md), [UnityEngine 바인딩 목록](unity-surface.md), [노출되지 않은 API](not-exposed.md)를 참조합니다.
