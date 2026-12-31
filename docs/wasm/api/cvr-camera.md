---
title: CVR Cameras
description: "Use Camera.main for the player's view and Camera components in your own content for everything else. The CVR.CVRCamera types the CCK shows in Unity cannot be used in this build."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
---

To aim from the player's view or read where they look, use `UnityEngine.Camera.main`. For cameras of your own, such as a security monitor or a mirror camera, put a `Camera` in your content and drive it with the bound Unity members. The CCK also shows a `CVR.CVRCamera` class with `PlayerCamera` and `PortableCamera` in Unity, but a script that uses it fails to build.

## The player's view: Camera.main

`Camera.main` works in world and prop scripts and returns the game's main camera, the one the player looks through; the game casts its own screen rays from it. Each client gets its own player's camera, so in a prop every copy follows the view of the player at that computer. In avatar scripts the call throws, like every call with an access check in the current game build.

The camera is not your content, so you can read it but not change it. Reading `transform.position`, `transform.forward` and `fieldOfView`, or calling `ScreenPointToRay` and `ViewportPointToRay`, works from a prop. Every setter on it throws `... requires Self scope, the target object is ExternalContent.`

`Camera.main` returns `null` when no enabled camera is tagged as main. Check for that, and look the camera up again every second or two rather than keeping one reference forever.

This prop script floats its object two meters in front of the local player's view, pointing where they look:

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

Every client moves the prop in front of its own player, so each player sees it differently. Send the result over [Networking](../networking.md) from the spawner's copy if everyone should see the spawner's aim.

The other way to find where a player looks is `Player.GetViewPoint()`, which follows the avatar's head bone rather than the camera and works for remote players too. Prefer `Camera.main` when the aim must match the desktop crosshair, and use the view point for other players (see [AvatarPoint](cvr-bindings.md#avatarpoint) and the [Prop Scripting Guide](../prop-scripting.md)).

## Cameras in your own content

A `Camera` inside your world or prop is your own content, so you can set its clip planes, culling mask, clear flags, field of view and `targetTexture` from a script. Props can do this too. Rendering by hand is world-only: `Camera.Render`, `RenderWithShader`, `RenderToCubemap` and the command buffer methods do nothing in props (see [World-only members](unity-surface.md#world-only-members)).

To keep your own avatar's head out of what such a camera shows, call `LocalPlayer.SetHeadHiddenCamera(camera, true)` (see [LocalPlayer](cvr-bindings.md#localplayer)). The camera must be your own content, and the call works in world and prop scripts.

## CVR.CVRCamera in the CCK

The CCK's Unity copy of the API declares these types, so they show up in your editor's autocomplete:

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

The API your script is built against, CCK WASM module 0.0.86, has none of them, and the game offers nothing behind them. A script that names them compiles in Unity and then fails when you build: `CVRCamera.PlayerCamera` gives CS0103 (`The name 'CVRCamera' does not exist in the current context`), a variable of one of these types gives CS0246, and the full name `CVR.CVRCamera` gives CS0234. Use `Camera.main` and your own cameras instead.

## Related

See [CVR API](cvr-bindings.md), [UnityEngine Surface](unity-surface.md) and [Not Exposed](not-exposed.md).
