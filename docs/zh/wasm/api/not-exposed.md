---
title: 未开放的 API
description: 介绍 CCK 4.0.3-Preview.2-WASM 中 CVR WASM 脚本无法访问的 API、调用它们时的结果，以及可用的替代方案。
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM 脚本只能访问有绑定类的 Unity 类型、`CVR` 宿主函数和少量 WASI 存根。调用超出这个范围的接口时，代码要么无法基于模块运行时编译，要么会链接到返回零值的空存根。下面列出你最可能遇到的限制和可用的替代方案。

## 缺少 API 时的行为

可用接口由白名单决定。只有你的内容所用的链接器定义了对应的导入项，调用才会生效。这些定义包括 `WasmScripting.Bindings.*` 下自动生成的 Unity 绑定类（见[绑定列表](bindings-surface.mdx)）、`CVR` 宿主函数（见 [CVR 宿主函数](cvr-bindings.md)），以及 `WasmStubs` 中的 WASI 和运行时存根。

如果模块需要某个导入项而链接器没有定义它，`WasmVM.FillNonLinkedWithEmptyStubs` 会在实例化前补上一个空存根。存根会将返回结果清零，所以调用会返回 `0`、`false`、各字段为零的结构体或空字符串，且不会抛出异常。返回对象时，模块收到的是句柄 `0`。由于只有 `-1` 表示空句柄，模块会把它包装成非空对象，判空检查也就发现不了问题。角色或道具脚本调用仅限世界的函数时也是如此，因为道具链接器没有定义这些函数。详见 [UnityEngine 绑定范围中的两个链接器](unity-surface.md#two-linkers)。

## UnityEngine.Application

此类型没有绑定。

| 成员 | 替代方案 |
| --- | --- |
| `Application.platform`、`version`、`productName` | 不可用。请用 `CVR_SCRIPTING_CONTEXT_AVATAR`、`_PROP` 和 `_WORLD` 预处理符号在编译时选择分支。 |
| `Application.Quit`、`OpenURL` | 不可用。游戏进程由 CVR 管理。 |
| `Application.persistentDataPath`、`streamingAssetsPath` | 不可用。请用[文件存储](../file-storage.md)。 |

## UnityEngine.Input（角色和道具）

`Input` 只为世界脚本绑定。世界脚本可以调用 `GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` 等成员。CVR 屏蔽输入时，例如菜单获得焦点时，这些成员都只会返回 `0`、`false` 或空字符串。

角色和道具脚本没有 `Input` 绑定。请改用 CVR 输入 API（见 [CVR 输入](cvr-input.md)），或使用通过 UnityEvent 配置了持久化监听器的交互组件（见 [Unity 事件重新绑定](../unity-events-rewiring.md)）。`Input` 也无法有效反映 VR 手柄的按键状态，所以即使在世界中，也更适合用 CVR 输入 API 读取这类输入。

## UnityEngine.Screen、PlayerPrefs、Resources、AssetBundle

这些类型都没有绑定。

| 类型 | 说明 |
| --- | --- |
| `Screen` | 窗口由 CVR 管理。 |
| `PlayerPrefs` | 在世界中请用[文件存储](../file-storage.md)。角色和道具没有持久化存储。 |
| `Resources.Load`、`AssetBundle` | 内容只能加载上传时包含的资源。请通过序列化字段引用资源。 |

## UnityEngine.SceneManagement

这个命名空间没有绑定，包括旧版本曾开放的 `Scene` 结构体。世界场景由 CVR 加载。

## 音频混音器和 AudioListener

`AudioMixer`、`AudioMixerSnapshot` 和 `AudioListener` 已不再绑定。`AudioMixerGroup` 只会作为 `AudioSource.outputAudioMixerGroup` 的值出现。要设置该属性，音源和混音器组都必须位于你自己的内容中。在运行时添加的 `AudioSource`，或通过 `AudioSource.PlayClipAtPoint` 播放的声音，都会自动路由到世界的混音器组。

## 协程和挂起指令

`Coroutine`、`MonoBehaviour.StartCoroutine` 和 `WaitFor*` 类型都没有绑定类。要定时执行任务，可以在 `Update` 中自行计时，或用一个由你逐步推进的小型状态机。

## UnityEngine.Rendering 中的大部分类型

Rendering 中只有 9 个类型有绑定，分别是 `CommandBuffer`、`RenderTargetIdentifier`、`RenderTargetBinding`、`ShaderTagId`、`GlobalKeyword`、`LocalKeyword`、`LocalKeywordSpace`、`SortingGroup` 和 `SphericalHarmonicsL2`。与旧版本相比，`AsyncGPUReadbackRequest`、`GraphicsFence`、`RendererList`、`ScriptableCullingParameters` 以及 `UnityEngine.Experimental.Rendering` 中的光线追踪类型等接口已不再绑定。只有世界脚本可以给摄像机添加命令缓冲区。

## 仅限世界的 API

这些 API 只在世界链接器中有绑定，因此角色或道具脚本调用它们时只会解析到空存根。

| 类别 | API |
| --- | --- |
| 对象创建 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()`、`new Material()`、`new Mesh()`、纹理和渲染纹理的构造函数、`Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` |
| 全局状态写入方法 | `RenderSettings.*`、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` 的阴影设置、NavMesh 数据和连接 |
| GPU 和直接渲染 | `Graphics.Blit` 和 `Graphics.DrawMeshInstanced` 的所有重载、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` 的构造函数、`Camera.Render*`、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels` |
| 输入和角色 | `Input`、`AvatarBuilder` |
| CVR 世界 API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` |

完整清单见 UnityEngine 绑定范围页面的[仅限世界的成员](unity-surface.md#world-only-members)。

## 模块中有声明但无法调用的 API [#in-the-module-but-not-callable]

CCK WASM 模块和游戏版本对部分接口的定义有出入，所以使用这些名称的代码能通过编译，实际调用却无法生效。

| API | 当前游戏版本中的行为 |
| --- | --- |
| `CVR.CVRClone`（`Create`、`GetCloneRoot`、`SetPosition` 等） | 模块声明了这个类型，但两个链接器都没有定义任何 `CVRClone_*` 导入项。世界、道具和角色中的所有调用都会落到存根上。`Create` 返回一个句柄为 `0` 的克隆对象，实际没有克隆任何内容。 |
| `UnityEngine.PhysicsMaterial` 和 `PhysicMaterial` | 游戏绑定的是 `PhysicsMaterial`，但模块只有 Unity 2022 使用的名称 `PhysicMaterial`，所以写有 `PhysicsMaterial` 的代码无法编译。当前游戏版本已不再绑定 `PhysicMaterial`，因此对 `PhysicMaterial` 的所有调用都只会执行存根。请在编辑器里给碰撞体设置物理材质，脚本无法创建或修改它。 |
| `Player.SetOriginPosition`、`Player.SetOriginRotation` | 有绑定，但总会抛出 `NotImplementedException`。请用 `LocalPlayer.CharacterController.SetPosition` 和 `SetRotation`。 |
| `World.GetCurrentWorld`、`World.Name`、`World.ContentId` | 在世界脚本中有绑定，但总会抛出 `NotImplementedException`。在道具和角色脚本中只有存根。 |

## 游戏已不再绑定的 Unity 2022 名称 [#unity-2022-names-the-game-no-longer-binds]

CCK WASM 模块根据游戏早期的 Unity 2022 绑定生成，仍保留这些名称。当前游戏版本已移除这套绑定，其中 125 个宿主函数在两个链接器中都已消失。使用这些函数的脚本仍能编译和加载。世界、道具和角色中的调用都会落到空存根上，返回 `0`、`false`、零向量或句柄为 `0` 的对象，不执行任何操作，也不会报错。Unity 6 用来替换其中部分名称的接口（`linearVelocity`、`linearDamping`、`angularDamping`、`textWrappingMode`）也没有绑定。[类型参考](/wasm/api/types/)会在各成员页面标明调用不会生效，[验证器](../validator.mdx)也会提示。

| 已移除 | 替代方案 |
| --- | --- |
| `Rigidbody.velocity` | 用 `rb.GetPointVelocity(rb.worldCenterOfMass)` 读取速度。用 `rb.AddForce(target - current, ForceMode.VelocityChange)` 修改速度。`angularVelocity` 仍可用。 |
| `Rigidbody.drag`、`angularDrag`、`SetDensity` | 在 Inspector 中设置阻尼和质量，也可以用仍有绑定的 `mass` 设置质量。 |
| `Rigidbody2D.velocity`、`drag`、`angularDrag`、`isKinematic` | 用 `AddForce` 和 `bodyType`。阻尼在 Inspector 中设置。 |
| `ArticulationBody.velocity` | 没有已绑定的替代接口。 |
| `Object.GetInstanceID`、`ColliderHit.instanceID`、`RaycastHit.colliderInstanceID` | 直接比较对象，使用 `GetHashCode()`，或读取 `RaycastHit.collider`。 |
| `PhysicMaterial`（所有成员） | 在编辑器中给碰撞体设置材质。 |
| `Physics.BakeMesh`、`Physics.autoSyncTransforms`、`Physics2D.autoSyncTransforms`、`Physics2D.velocityThreshold` | 没有已绑定的替代接口。 |
| `Physics2D` 的 `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc`，以及 `RaycastNonAlloc` 和 `GetRayIntersectionNonAlloc` 的部分重载 | 使用会分配内存的投射方法，例如 `Physics2D.Raycast` 和 `Physics2D.BoxCast`。 |
| `Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`，以及 `AreaEffector2D` 和 `PointEffector2D` 的 `drag` 和 `angularDrag` | 没有已绑定的替代接口。 |
| `Light.shape`、`Light.cookieSize` | 在 Inspector 中设置。 |
| `ParticleSystem.SetTrails`、`RenderParams.lightProbeProxyVolume`、`Sprite.GetPhysicsShapeCount`、`GetPhysicsShapePointCount` | 没有已绑定的替代接口。 |
| `OffMeshLink`（所有成员）、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner`、`valid` | 用 `Unity.AI.Navigation` 中的 `NavMeshLink`。 |
| `TMP_Text.enableWordWrapping`、`enableKerning`、`SetText(string, bool)` | 在 Inspector 中设置自动换行和字偶间距。`SetText(string)` 和 `text` 仍可用。 |
| `TMP_Asset` 的 `hashCode`、`instanceID` 和 `materialHashCode`，`TMP_FontAsset.version`，`TMP_SpriteAsset.version`，`TMP_CharacterInfo` 的 `spriteAsset` 和 `spriteIndex`，以及 `TMP_TextInfo.Clear` 和 `ClearLineInfo` | 没有已绑定的替代接口。 |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`、`TMP_Dropdown.OptionData(string, Sprite)`、`Graphics.DrawMeshInstanced` 中带 `LightProbeProxyVolume` 参数的重载、`BaseMeshEffect.ModifyMesh(Mesh)` | 用同一成员的其他重载。 |

## 有绑定但受限制的接口

这些接口有绑定，但作用域检查会限制你可以执行的操作。

`GameObject.Find` 对所有内容类型都有绑定，可以返回其他内容中的对象。这些对象的作用域为 `ExternalContent`，你只能读取它们。`Object.Destroy` 和 `DestroyImmediate` 要求目标对象属于你自己的内容。

预制件资源的作用域是 `None`。通过其句柄发起的所有调用都会被拒绝，包括读取。要使用预制件，只能在世界脚本中调用 `Instantiate`。

## ScriptableObject

WASM 不支持 `ScriptableObject`。它只作为被引用的基类型出现，没有绑定类。保存 `ScriptableObject` 的字段也不会传进模块。要保存共享数据，请在 `WasmBehaviour` 上使用带 `[WasmSerialized]` 特性的类，或把数据放到专门用于配置的行为的普通字段中。详见[序列化](../serialization.md)。

## System.IO

脚本无法访问文件系统。WASI 导入项在 `WasmStubs` 中由以下存根实现：

| 导入项 | 行为 |
| --- | --- |
| `fd_read`、`fd_write`、`fd_seek`、`fd_close`、`fd_filestat_get`、`fd_fdstat_get`、`fd_prestat_get` 等 | 返回 `8`（`EBADF`） |
| `path_open`、`path_filestat_get`、`path_readlink`、`path_unlink_file` | 返回 `0`，不产生数据 |
| `environ_get`、`environ_sizes_get` | 返回 `0`，输出为空 |
| `clock_time_get` | 读取真实时钟 |
| `random_get`、`mono_wasm_browser_entropy` | 用 `System.Random` 生成的值填充缓冲区 |
| `sched_yield`、`poll_oneoff` | 返回 `0` |

要在世界中持久化数据，请用[文件存储](../file-storage.md)。`random_get` 使用 `System.Random`，生成的随机数据达不到密码学安全要求。

## System.Net 和套接字

脚本无法直接使用 TCP、UDP 或 HTTP。要与同一实例中的其他玩家通信，请用[网络通信](../networking.md)。世界权限中有 `HttpApiAllowed` 和 `HttpAllowedDomains`，但这个版本没有对应的 HTTP 宿主函数。详见[世界权限](../world-permissions.md)。

## 进程、P/Invoke 和 Reflection.Emit

| API | 状态 |
| --- | --- |
| `System.Diagnostics.Process` | 无法启动子进程。 |
| `[DllImport]` | 模块只能导入 CVR 链接器定义的函数。其他导入项都会变成空存根。 |
| `System.Reflection.Emit` | 与 NativeAOT 工具链不兼容。生成的项目还会设置 `IlcDisableReflection`。你可以在 `CCKWasmProjectDescriptor` 中启用反射来关闭此设置，但模块会大得多。 |

## 线程和异步

Wasmtime 的配置没有启用 WASM 线程，`System.Threading.Thread` 无法启动真正的线程。`Task` 和 `async` 能编译，但所有工作都会在启动它的那次事件调用期间，在 VM 的单一线程上执行。从主线程之外调用任何 Unity 或 CVR 绑定都会抛出 `InvalidOperationException`。

## 不会分发的事件

宿主不会分发 `OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized` 或 `OnConnectedToServer`。详见[事件](../events.md)。

## 按任务查找替代方案

| 你要做的事 | 用法 |
| --- | --- |
| 读写文件 | [文件存储](../file-storage.md)（限世界，需权限） |
| 向其他玩家发送数据 | [网络通信](../networking.md) |
| 读取键盘或鼠标输入 | 世界脚本可用 `Input`，各类脚本均可用 [CVR 输入](cvr-input.md) |
| 在运行时生成对象 | 世界脚本可用 `Instantiate`，角色和道具脚本无法生成 |
| 读取用户标识 | 用 `Player.GetUserId()`，需要 `AccessUserIdentity` 世界权限 |
| 在运行时加载资源 | 在构建时引用该资源 |
| 在其他线程执行任务 | 无法实现 |

## 相关页面

[绑定列表](bindings-surface.mdx)列出了所有已绑定的接口。[UnityEngine 绑定范围](unity-surface.md)介绍仅限世界的成员和访问检查，[权限](../permissions.md)说明已绑定的接口在什么情况下仍会抛出异常。
