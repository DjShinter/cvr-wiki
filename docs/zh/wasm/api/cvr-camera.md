---
title: CVR 摄像机
description: "使用 Camera.main 获取玩家视角，其他用途则使用脚本所在内容中的 Camera 组件。当前版本无法使用 CCK 在 Unity 中提供的 CVR.CVRCamera 相关类型。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "db0a4525473f"
---

从玩家视角瞄准或读取玩家的注视方向时，使用 `UnityEngine.Camera.main`。监控画面或镜面摄像机等自定义功能则可以在内容中添加 `Camera`，通过已绑定的 Unity 成员进行控制。CCK 在 Unity 中还提供 `CVR.CVRCamera` 类，其中包含 `PlayerCamera` 和 `PortableCamera`，但引用该类的脚本无法完成构建。

## 玩家视角（Camera.main） [#the-players-view-cameramain]

`Camera.main` 在世界和道具脚本中可用，返回游戏的主摄像机，即玩家用于观察场景的摄像机。游戏本身也是从该摄像机发出屏幕射线。每个客户端都会获取本地玩家的摄像机，因此道具在各客户端上的副本分别跟随各自玩家的视角。当前游戏版本中，avatar 脚本调用此成员会抛出异常，和其他所有带访问检查的调用一样。

主摄像机位于脚本所在内容之外，因此只能读取，无法修改。道具脚本可以读取 `transform.position`、`transform.forward` 和 `fieldOfView`，也可以调用 `ScreenPointToRay` 和 `ViewportPointToRay`。所有写入方法都会抛出异常，消息为 `... requires Self scope, the target object is ExternalContent.`

没有任何已启用的摄像机带有主摄像机标签时，`Camera.main` 会返回 `null`。使用前先检查，并每隔一两秒重新获取摄像机，避免永久缓存同一个引用。

以下道具脚本使道具悬浮在本地玩家视角前方两米处，并朝向玩家注视的方向。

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

各客户端都会将道具移到本地玩家的前方，因此不同玩家看到的效果各不相同。如果希望所有玩家都看到生成者的瞄准方向，就通过[网络通信](../networking.md)从生成者客户端上的副本发送计算结果。

另一种获取玩家注视方向的方式是 `Player.GetViewPoint()`。该视点随 avatar 的头部骨骼移动，与摄像机独立，也适用于远端玩家。瞄准方向必须与桌面模式下的准星一致时，优先使用 `Camera.main`，获取其他玩家的注视方向时则使用视点（见 [AvatarPoint](cvr-bindings.md#avatarpoint) 和[道具脚本指南](../prop-scripting.md)）。

## 脚本所在内容中的摄像机 [#cameras-in-your-own-content]

世界或道具内的 `Camera` 属于脚本所在的内容，因此可以通过脚本设置其裁剪平面、剔除遮罩、清除标志、视场角和 `targetTexture`。道具脚本也能修改这些设置。手动渲染则仅限世界脚本使用，`Camera.Render`、`RenderWithShader`、`RenderToCubemap` 和命令缓冲区相关方法在道具脚本中均无效果（见[仅限世界的成员](unity-surface.md#world-only-members)）。

如果需要在此类摄像机的画面中隐藏本地 avatar 的头部，调用 `LocalPlayer.SetHeadHiddenCamera(camera, true)`（见 [LocalPlayer](cvr-bindings.md#localplayer)）。摄像机必须位于脚本所在的内容中，世界和道具脚本均可调用此方法。

## CCK 中的 CVR.CVRCamera [#cvrcvrcamera-in-the-cck]

CCK 在 Unity 中提供的 API 声明了以下类型，因此编辑器的代码自动补全中会出现这些类型。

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

实际用于构建脚本的 API（CCK WASM 模块 0.0.86）没有这些类型，游戏也没有提供对应的功能。引用这些类型的脚本能在 Unity 中编译，但构建时会失败。`CVRCamera.PlayerCamera` 会报错 CS0103（`The name 'CVRCamera' does not exist in the current context`），使用其中任意类型声明变量会报错 CS0246，使用完整名称 `CVR.CVRCamera` 会报错 CS0234。改用 `Camera.main` 和脚本所在内容中的摄像机。

## 相关页面 [#related]

另见 [CVR API](cvr-bindings.md)、[UnityEngine 绑定范围](unity-surface.md)和[未开放的 API](not-exposed.md)。
