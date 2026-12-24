---
title: CVR 摄像机
description: "由 CVR 管理的摄像机在 CCK 中的存根（CVR.CVRCamera、CVRPlayerCamera 和 CVRPortableCamera）、这些接口在当前版本中不生效的原因及可用的替代接口。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

道具和世界脚本可以通过 `UnityEngine.Camera.main` 获取玩家视角（见[玩家视角](#the-players-view-cameramain)）。操作脚本所在内容中的摄像机时，则使用已绑定的 `UnityEngine.Camera` 类型。

CCK 仍提供 `CVR.CVRCamera`，其中包含 `PlayerCamera` 和 `PortableCamera`，但 CCK 4.0.3-Preview.2-WASM 未提供相应的宿主绑定，游戏端的 public-scripting 版本（2026-12-08，构建 ID 27217775，即支持脚本的 2026.4.0 稳定版）也未注册这些绑定。因此，引用这些类型的脚本虽然能编译通过，宿主却无法把调用转给实际的摄像机。等绑定恢复后，再使用这些接口实现功能。

## 存根声明 [#what-the-stub-declares]

CCK 的 `Assembly-CSharp.dll` 在 `CVR` 命名空间中声明了以下存根，涵盖 `CVR.CVRCamera`、`CVR.CVRPlayerCamera`、`CVR.CVRPortableCamera` 和 `CVR.CVRCameraRenderingMode` 枚举。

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

这些声明都置于 `#if !CVR_CLIENT` 条件内，仅供编辑器编译使用。脚本模块实际调用的接口由 CCK WASM 模块提供。

## 当前版本的绑定状态 [#status-in-this-build]

CCK 和游戏的绑定类均未定义 `CVRCamera` 函数，`CVR` 模块也未提供操作摄像机的宿主函数。较早的预览版曾在旧绑定结构中手动实现摄像机绑定，但 Preview.3 重写绑定层时未移植这部分实现。

游戏在 `CVR.Wrappers` 命名空间中仍保留摄像机包装类和枚举（`CVR.Wrappers.CVRCamera`、`CVR.Wrappers.CVRPlayerCamera`、`CVR.Wrappers.CVRPortableCamera`、`CVR.Wrappers.CVRCameraRenderingMode`）。初始化本地玩家时，`CVRWrappersHelper` 会给 `CVRCamera.PlayerCamera`（桌面和 VR 摄像机）及 `CVRCamera.PortableCamera` 赋值，`LocalPlayer.CharacterController` 的绑定也使用这个命名空间中的包装类。未来的游戏版本可以基于摄像机包装类实现绑定，但目前 WASM 还无法访问这些类。

模块导入游戏未定义的摄像机函数时，`WasmVM.FillNonLinkedWithEmptyStubs` 会补上一个返回零值的空存根。因此，实际使用时应将 `PlayerCamera` 和 `PortableCamera` 视为 `null`，相关的写入方法也不会产生效果。

## 可用的替代接口 [#what-to-use-instead]

要控制脚本所在内容中的摄像机，在内容中添加 `Camera`，再用 `UnityEngine.Camera` 已绑定的成员设置裁剪平面、Culling Mask、Clear Flags、`targetTexture` 等。写入方法只对处于脚本自身作用域内的摄像机生效，而 `Camera.Render`、`RenderWithShader`、命令缓冲区方法和 `RenderToCubemap` 仅供世界脚本调用。完整的成员范围见[绑定列表](bindings-surface.mdx)。

如需在脚本自身作用域内的摄像机画面中隐藏本地玩家的头部，调用 `LocalPlayer.SetHeadHiddenCamera(camera, true)`，详见 [CVR 宿主函数](cvr-bindings.md#localplayer)。

## 玩家视角（Camera.main） [#the-players-view-cameramain]

两个链接器均提供 `UnityEngine.Camera.main` 的绑定，因此世界脚本和道具脚本都能调用它。它返回游戏的主摄像机，也就是本地玩家在桌面模式和 VR 下所用的摄像机，游戏也以该摄像机作为桌面指针的瞄准基准（`Assembly-CSharp.dll` 中的 `ABI_RC.Core.InteractionSystem.ControllerRay`）。此绑定以 `Any` 为所有者掩码检查静态目标，世界脚本和道具脚本均能通过检查。avatar 脚本则受所有者上下文限制，这项调用和其他需要检查权限的调用都会被拒绝。详见[权限](../permissions.md)。

由于主摄像机位于脚本所在内容之外，返回的句柄具有 `ExternalContent` 作用域。道具脚本可以读取 `transform.position`、`transform.forward` 和 `fieldOfView`，也可以调用 `ScreenPointToRay` 和 `ViewportPointToRay`，但所有写入方法都要求 `Self` 作用域，调用时均会抛出 `WasmAccessDeniedException`。如果没有任何已启用的摄像机带有主摄像机标签，`Camera.main` 会返回 `null`，使用前应先检查返回值。玩家在桌面模式与 VR 之间切换时，主摄像机对象是否会被替换尚未确认，因此缓存的引用应每隔一两秒刷新一次。

也可以在 `LocalPlayer.PlayerObject` 上调用 `Player.GetViewPoint()`，取得随 avatar 头部骨骼移动的视点，这个视点独立于摄像机。瞄准方向必须与桌面准星一致时，优先使用 `Camera.main`，将头部视点留作备用。具体用法见[道具脚本指南](../prop-scripting.md#aim-from-the-players-view)和 [CVR 宿主函数](cvr-bindings.md#avatarpoint)。

## 相关资料 [#related]

另见 [CVR 宿主函数](cvr-bindings.md)、[UnityEngine 绑定范围](unity-surface.md)和[未向脚本开放的接口](not-exposed.md)。
