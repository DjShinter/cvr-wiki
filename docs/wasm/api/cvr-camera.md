---
title: CVR Cameras
description: "The CCK stubs for CVR's managed cameras (CVR.CVRCamera, CVRPlayerCamera and CVRPortableCamera), why they do nothing in the current build, and what to use instead."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
---

If you want the player's view, use `UnityEngine.Camera.main`, which is bound for props and worlds (see [below](#the-players-view-cameramain)). For cameras inside your own content, use the bound `UnityEngine.Camera` type.

The CCK still ships `CVR.CVRCamera` with `PlayerCamera` and `PortableCamera`, but CCK 4.0.3-Preview.2-WASM has no host bindings for them, and the game build (public-scripting 2026-11-28, build 27001621) registers none either. Scripts that use these types compile, yet nothing on the host side connects them to the real cameras, so don't build features on them until bindings return.

## What the stub declares

The CCK stubs in the `CVR` namespace (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` and the `CVR.CVRCameraRenderingMode` enum, in the CCK's `Assembly-CSharp.dll`) declare the following.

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

All of this sits inside `#if !CVR_CLIENT`, so it exists for editor compilation only. What your module actually calls comes from the CCK WASM module.

## Status in this build

Neither the CCK's nor the game's binder classes contain any `CVRCamera` functions, and the `CVR` module has no host functions for cameras. Earlier previews had hand-written camera links in the old binder layout, but those were not carried over when the binder was rewritten for Preview.3.

The game still has wrapper classes in the `CVR.Wrappers` namespace (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`), and `CVRWrappersHelper` assigns `CVRCamera.PlayerCamera` (desktop and VR cameras) and `CVRCamera.PortableCamera` when the local player is set up. The `LocalPlayer.CharacterController` bindings use wrappers from the same namespace. A future build could bind cameras against the camera wrappers, but nothing exposes them to WASM today.

If a module imports a camera function that the game does not define, `WasmVM.FillNonLinkedWithEmptyStubs` defines it as a stub that returns zeroes. In practice, treat `PlayerCamera` and `PortableCamera` as `null` and their setters as no-ops.

## What to use instead

For your own cameras, put a `Camera` inside your content and drive it through the bound `UnityEngine.Camera` members (clip planes, culling mask, clear flags, `targetTexture`, ...). Setters only work when the camera is in your own scope, and `Camera.Render`, `RenderWithShader`, the command-buffer methods and `RenderToCubemap` are world-only. See [Bindings Surface](bindings-surface.mdx).

:::note[Coming in public-nightly]
Since build 27217276 (2026-12-08), the first time a camera renders into a `targetTexture`, the game adds `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (in `Assembly-CSharp.dll`) to the camera's GameObject. When that GameObject is deactivated the guard sets the camera's `enabled` to `false` if it was `true`, and sets it back to `true` when the GameObject is activated, even if your script disabled the camera in between. Earlier public-nightly builds instead cleared such a camera's culling mask for its first render, so that frame drew no objects; this build drops that.
:::

To hide the local player's head from a camera you own, call `LocalPlayer.SetHeadHiddenCamera(camera, true)` (see [CVR Host Functions](cvr-bindings.md#localplayer)).

## The player's view: Camera.main

`UnityEngine.Camera.main` is bound in both linkers, so world and prop scripts can call it. It returns the game's main camera, which is the local player's view on desktop and in VR, and the game aims its own desktop pointer from it too (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). The binding checks owner `Any` against a static target, which passes in worlds and props. An avatar script fails it, like every checked call, because of the avatar owner caveat on [Permissions](../permissions.md).

The camera is not part of your content, so its handle has scope `ExternalContent`. From a prop you can read `transform.position`, `transform.forward` and `fieldOfView`, or call `ScreenPointToRay` and `ViewportPointToRay`, but every setter on it throws `WasmAccessDeniedException` because setters need scope `Self`. `Camera.main` returns `null` when no enabled camera is tagged as main, so check for that. It is also unconfirmed whether the main camera object is replaced when the player switches between desktop and VR, so refresh a cached reference every second or two rather than holding it forever.

The other option is `Player.GetViewPoint()` on `LocalPlayer.PlayerObject`. It follows the avatar's head bone rather than the camera, so prefer `Camera.main` when the aim must match the desktop crosshair and keep the view point as a fallback. See [Prop Scripting Guide](../prop-scripting.md#aim-from-the-players-view) and [CVR Host Functions](cvr-bindings.md#avatarpoint).

## Related

See [CVR Host Functions](cvr-bindings.md), [UnityEngine Surface](unity-surface.md) and [Not Exposed](not-exposed.md).
