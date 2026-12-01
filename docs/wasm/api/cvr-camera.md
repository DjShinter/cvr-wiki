---
title: CVR Cameras
description: "CVR.CVRCamera, CVRPlayerCamera and CVRPortableCamera: the CCK stubs for CVR's managed cameras, and why they do nothing in the current build."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
---

TL;DR: For the player's view, use `UnityEngine.Camera.main`, which is bound for props and worlds (see [below](#the-players-view-cameramain)). The CCK still ships `CVR.CVRCamera` with `PlayerCamera` and `PortableCamera`, but CCK 4.0.2 Preview.3-Wasm.44 has no host bindings for them and the game build (public-scripting 2026-11-28 (build 27001621)) registers none. Scripts that use these types compile, but there is nothing on the host side to reach the real cameras. Don't build features on them until bindings return. For your own cameras, use the bound `UnityEngine.Camera` type.

## What the stub declares

Source: `CVR.CVRCameraRenderingMode`.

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

The whole file sits inside `#if !CVR_CLIENT`, so it exists for editor compilation only. What your module actually calls comes from the CCK WASM module.

## Status in this build

No `CVRCamera` functions exist in the CCK's or the game's binder classes, and the `CVR` module's host functions include none for cameras. Earlier previews had hand-written camera links in the old binder layout. Those were not carried over when the binder was rewritten for Preview.3.

The game still has wrapper classes in the `CVR.Wrappers` namespace (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). `CVRWrappersHelper` assigns `CVRCamera.PlayerCamera` (desktop and VR cameras) and `CVRCamera.PortableCamera` when the local player is set up. The `LocalPlayer.CharacterController` bindings use the same wrapper folder. A future build could bind cameras against these wrappers, but nothing exposes them to WASM today.

If a module imports a camera function that the game does not define, `WasmVM.FillNonLinkedWithEmptyStubs` defines it as a stub that returns zeroes. In practice, `PlayerCamera` and `PortableCamera` should be treated as `null`, and setters as no-ops.

## What to use instead

For your own cameras, put a `Camera` inside your content and drive it through the bound `UnityEngine.Camera` members (clip planes, culling mask, clear flags, `targetTexture`, ...). Setters need the camera to be in your own scope. `Camera.Render`, `RenderWithShader`, the command-buffer methods and `RenderToCubemap` are world-only. See [Bindings Surface](bindings-surface.mdx).

To hide the local head for a camera you own, call `LocalPlayer.SetHeadHiddenCamera(camera, true)`. See [CVR Host Functions](cvr-bindings.md#localplayer).

## The player's view: Camera.main

`UnityEngine.Camera.main` is bound in both linkers, so world and prop scripts can call it. It returns the game's main camera, which is the local player's view in desktop and in VR. The game aims its own desktop pointer from `Camera.main` too (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). The binding checks owner `Any` against a static target, so it passes in worlds and props (an avatar script fails it, like every checked call, because of the avatar owner caveat on [Permissions](../permissions.md)).

The camera is not part of your content, so its handle has scope `ExternalContent`. Reading `transform.position`, `transform.forward`, `fieldOfView` or calling `ScreenPointToRay` and `ViewportPointToRay` works from a prop. Every setter on it throws `WasmAccessDeniedException`, because setters need scope `Self`. `Camera.main` returns `null` when no enabled camera is tagged as main, so check for `null`. Whether the main camera object is replaced when the player switches between desktop and VR is unconfirmed, so refresh a cached reference every second or two rather than caching it forever.

`Player.GetViewPoint()` on `LocalPlayer.PlayerObject` is the other option. It follows the avatar's head bone rather than the camera, so prefer `Camera.main` when the aim must match the desktop crosshair, and keep the view point as a fallback. See [Prop Scripting Guide](../prop-scripting.md#aim-from-the-players-view) and [CVR Host Functions](cvr-bindings.md#avatarpoint).

## Related

See [CVR Host Functions](cvr-bindings.md), [UnityEngine Surface](unity-surface.md) and [Not Exposed](not-exposed.md).
