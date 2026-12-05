---
title: CVR 摄像机
description: "介绍由 CVR 管理的摄像机的 CCK 存根（CVR.CVRCamera、CVRPlayerCamera 和 CVRPortableCamera）、它们在当前版本中不生效的原因，以及可用的替代接口。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

要获取玩家视角，请用 `UnityEngine.Camera.main`。道具和世界都能使用这个绑定（见[下文](#the-players-view-cameramain)）。如果要控制你自己内容中的摄像机，请用已绑定的 `UnityEngine.Camera` 类型。

CCK 仍提供 `CVR.CVRCamera`，其中包含 `PlayerCamera` 和 `PortableCamera`，但 CCK 4.0.3-Preview.2-WASM 没有为它们提供宿主绑定，游戏版本（public-scripting 2026-11-28，构建 ID 27001621）也没有注册这些绑定。使用这些类型的脚本可以编译，但宿主没有把它们接到实际的摄像机上。等绑定恢复后再用这些接口实现功能。

## 存根声明

CCK 的 `Assembly-CSharp.dll` 在 `CVR` 命名空间中提供以下存根声明，涉及 `CVR.CVRCamera`、`CVR.CVRPlayerCamera`、`CVR.CVRPortableCamera` 和枚举 `CVR.CVRCameraRenderingMode`。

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

这些声明都在 `#if !CVR_CLIENT` 条件内，只供编辑器编译使用。你的模块实际调用的接口由 CCK WASM 模块提供。

## 当前版本的状态

CCK 和游戏的绑定类中都没有 `CVRCamera` 函数，`CVR` 模块也没有摄像机宿主函数。早期预览版曾在旧的绑定结构中手动接入摄像机，到了 Preview.3，重写的绑定机制没有沿用这些连接。

游戏的 `CVR.Wrappers` 命名空间仍有摄像机包装类和枚举（`CVR.Wrappers.CVRCamera`、`CVR.Wrappers.CVRPlayerCamera`、`CVR.Wrappers.CVRPortableCamera`、`CVR.Wrappers.CVRCameraRenderingMode`）。初始化本地玩家时，`CVRWrappersHelper` 会为 `CVRCamera.PlayerCamera`（桌面和 VR 摄像机）和 `CVRCamera.PortableCamera` 赋值。`LocalPlayer.CharacterController` 的绑定使用同一命名空间中的包装类。未来的版本可以通过这些摄像机包装类添加绑定，目前 WASM 还无法访问它们。

如果模块导入了游戏没有定义的摄像机函数，`WasmVM.FillNonLinkedWithEmptyStubs` 会为它提供一个返回零值的空存根。实际使用时，可以把 `PlayerCamera` 和 `PortableCamera` 都视为 `null`，写入方法也不会产生效果。

## 可用的替代接口

要控制你自己的摄像机，请在你的内容中添加一个 `Camera`，再通过已绑定的 `UnityEngine.Camera` 成员设置裁剪平面、Culling Mask、Clear Flags、`targetTexture` 等。只有摄像机处于你自己的作用域内，写入方法才会生效。`Camera.Render`、`RenderWithShader`、命令缓冲区方法和 `RenderToCubemap` 仅供世界脚本使用。参阅[绑定列表](bindings-surface.mdx)。

如果你希望自己的摄像机不渲染本地玩家的头部，请调用 `LocalPlayer.SetHeadHiddenCamera(camera, true)`（见 [CVR 宿主函数](cvr-bindings.md#localplayer)）。

## 玩家视角：Camera.main [#the-players-view-cameramain]

两个链接器都绑定了 `UnityEngine.Camera.main`，世界脚本和道具脚本均可调用。它返回游戏的主摄像机，也就是本地玩家在桌面模式和 VR 模式下看到的视角。游戏也用这台摄像机确定桌面指针的指向（`Assembly-CSharp.dll` 中的 `ABI_RC.Core.InteractionSystem.ControllerRay`）。该绑定对静态目标执行所有者 `Any` 检查，世界脚本和道具脚本可以通过。角色脚本的这次调用和其他需要访问检查的调用一样，都会因为角色的所有者上下文而被拒绝，详见[权限](../permissions.md)。

主摄像机位于你的内容之外，所以它的句柄作用域为 `ExternalContent`。在道具脚本中，你可以读取 `transform.position`、`transform.forward` 和 `fieldOfView`，也可以调用 `ScreenPointToRay` 和 `ViewportPointToRay`。所有写入方法都要求 `Self` 作用域，因此调用时会抛出 `WasmAccessDeniedException`。如果没有启用的摄像机带有主摄像机标签，`Camera.main` 会返回 `null`，请先检查返回值。目前还未确认玩家在桌面模式和 VR 模式之间切换时是否会替换主摄像机对象，因此，如果你缓存了引用，请每隔一两秒刷新一次。

你也可以对 `LocalPlayer.PlayerObject` 调用 `Player.GetViewPoint()`，取得跟随角色头部骨骼的视点。需要精确对齐桌面准星时，优先用 `Camera.main`，把视点作为备用。参阅[道具脚本指南](../prop-scripting.md#aim-from-the-players-view)和 [CVR 宿主函数](cvr-bindings.md#avatarpoint)。

## 相关页面

参阅 [CVR 宿主函数](cvr-bindings.md)、[UnityEngine 绑定范围](unity-surface.md)和[未开放的 API](not-exposed.md)。
