---
title: 未开放的 API
description: CCK 4.0.3-Preview.2-WASM 中未向 CVR WASM 脚本开放的 API、调用结果及替代方案。
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM 脚本只能访问有绑定类的 Unity 类型、`CVR` 宿主函数和少量 WASI 存根。超出这一范围的调用要么无法用模块运行时编译，要么会链接到只返回零值的空存根。下文列出最常遇到的限制及其替代方案。

## 未绑定接口的调用行为 [#how-a-missing-api-behaves]

接口按白名单开放，只有当前内容所用的链接器定义了相应导入项，调用才可能生效。这些导入项由 `WasmScripting.Bindings.*` 中自动生成的 Unity 绑定类（见[绑定列表](bindings-surface.mdx)）、`CVR` 宿主函数（见 [CVR 宿主函数](cvr-bindings.md)）以及 `WasmStubs` 中的 WASI 和运行时存根提供。

如果链接器未定义模块所需的导入项，`WasmVM.FillNonLinkedWithEmptyStubs` 会在模块实例化前为该导入项补上空存根。存根将结果清零，因此调用只会返回 `0`、`false`、各字段均为零的结构体或空字符串，且不会抛出异常。如果调用应当返回对象，模块收到的是句柄 `0`。由于只有 `-1` 表示空句柄，模块会将该句柄包装成非空对象，判空检查无法识别这种情况。道具链接器没有定义仅限世界的函数，因此 avatar 或道具脚本调用这类函数时也会出现同样的结果。详见 UnityEngine 绑定范围中的[两个链接器](unity-surface.md#two-linkers)。

## UnityEngine.Application [#unityengineapplication]

此类型没有 WASM 绑定。

| 成员 | 替代方案 |
| --- | --- |
| `Application.platform`、`version`、`productName` | 这些成员不可用。改用 `CVR_SCRIPTING_CONTEXT_AVATAR`、`_PROP` 和 `_WORLD` 预处理符号，在编译时选择代码分支。 |
| `Application.Quit`、`OpenURL` | 这两个方法不可用，游戏进程由 CVR 管理。 |
| `Application.persistentDataPath`、`streamingAssetsPath` | 这两个属性不可用，改用[文件存储](../file-storage.md)。 |

## UnityEngine.Input（avatar 与道具） [#unityengineinput-avatars-and-props]

`Input` 仅为世界脚本提供绑定，可调用的成员包括 `GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` 等。CVR 屏蔽输入期间，这些成员都只会返回 `0`、`false` 或空字符串，菜单获得焦点时就是如此。

avatar 和道具脚本没有 `Input` 绑定，可改用 [CVR 输入](cvr-input.md) API，或使用在 UnityEvent 中配置了持久化监听器的交互组件，详见 [Unity 事件重新绑定](../unity-events-rewiring.md)。`Input` 难以有效反映 VR 手柄的按键状态，因此即使在世界脚本中，读取这些输入也更适合用 CVR 输入 API。

## UnityEngine.Screen、PlayerPrefs、Resources、AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

以下类型均未绑定。

| 类型 | 说明 |
| --- | --- |
| `Screen` | CVR 管理游戏窗口。 |
| `PlayerPrefs` | 世界脚本可改用[文件存储](../file-storage.md)，avatar 和道具没有持久化存储。 |
| `Resources.Load`、`AssetBundle` | 内容只能加载随自身一同上传的资源，使用序列化字段引用这些资源。 |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

CVR 自行加载世界场景。此命名空间中的类型均未绑定，旧版游戏曾开放的 `Scene` 结构体也在其中。

## 音频混音器与 AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`、`AudioMixerSnapshot` 和 `AudioListener` 已不再绑定。`AudioMixerGroup` 仅作为 `AudioSource.outputAudioMixerGroup` 的属性值提供，只有音源和混音器组都属于脚本所在的内容时，才能设置该属性。运行时添加的 `AudioSource` 和通过 `AudioSource.PlayClipAtPoint` 播放的声音都会自动路由到世界的混音器组。

## 协程与挂起指令 [#coroutines-and-yield-instructions]

`Coroutine`、`MonoBehaviour.StartCoroutine` 和 `WaitFor*` 类型均无绑定类，因此定时任务需要在 `Update` 中由脚本自行计时，或交由脚本主动推进的小型状态机执行。

## UnityEngine.Rendering 的绑定范围 [#most-of-unityenginerendering]

此命名空间仅绑定了 9 个类型，分别是 `CommandBuffer`、`RenderTargetIdentifier`、`RenderTargetBinding`、`ShaderTagId`、`GlobalKeyword`、`LocalKeyword`、`LocalKeywordSpace`、`SortingGroup` 和 `SphericalHarmonicsL2`。早期版本曾提供的 `AsyncGPUReadbackRequest`、`GraphicsFence`、`RendererList`、`ScriptableCullingParameters` 及 `UnityEngine.Experimental.Rendering` 中的光线追踪类型等现已移除。只有世界脚本可以为摄像机添加命令缓冲区。

## 仅限世界的 API [#world-only-apis]

以下 API 仅在世界链接器中有绑定，因此 avatar 和道具脚本调用这些接口时，实际执行的都是空存根。

| 类别 | API |
| --- | --- |
| 对象创建 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()`、`new Material()`、`new Mesh()`、纹理和渲染纹理的构造函数、`Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` |
| 全局状态写入 | `RenderSettings.*`、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` 中的阴影设置、导航网格数据与连接 |
| GPU 和直接渲染 | `Graphics.Blit` 和 `Graphics.DrawMeshInstanced` 的所有重载、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` 的构造函数、`Camera.Render*`、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels` |
| 输入与 avatar | `Input`、`AvatarBuilder` |
| CVR 世界 API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` |

所有成员见 UnityEngine 绑定范围中的[仅限世界的成员](unity-surface.md#world-only-members)。

## 模块中已声明但不可用的 API [#in-the-module-but-not-callable]

CCK WASM 模块与游戏版本对部分接口的定义不一致，因此有些调用即便能通过编译，在任何内容类型中也无法生效。

| API | 此游戏版本中的行为 |
| --- | --- |
| `CVR.CVRClone`（`Create`、`GetCloneRoot`、`SetPosition` 等） | 模块声明了该类型，但两个链接器都未定义 `CVRClone_*` 导入项，因此世界、道具和 avatar 脚本调用这些成员时只会执行存根。`Create` 返回的克隆对象包装的是句柄 `0`，实际未创建任何克隆。 |
| `UnityEngine.PhysicsMaterial` 和 `PhysicMaterial` | 游戏绑定的是 `PhysicsMaterial`，模块却只提供 Unity 2022 的名称 `PhysicMaterial`，所以引用 `PhysicsMaterial` 的代码无法通过编译。此游戏版本已经移除了 `PhysicMaterial` 的绑定，调用 `PhysicMaterial` 的任一成员都只会执行存根。脚本无法创建或修改物理材质，需在编辑器中为碰撞体设置材质。 |
| `Player.SetOriginPosition`、`Player.SetOriginRotation` | 两个方法均有绑定，调用时始终抛出 `NotImplementedException`。改用 `LocalPlayer.CharacterController.SetPosition` 和 `SetRotation`。 |
| `World.GetCurrentWorld`、`World.Name`、`World.ContentId` | 世界脚本可以调用这些绑定，但每次调用都会抛出 `NotImplementedException`。道具和 avatar 脚本只能调用存根。 |

## 不再绑定的 Unity 2022 接口 [#unity-2022-names-the-game-no-longer-binds]

CCK WASM 模块基于游戏早期的 Unity 2022 绑定生成，仍保留这些名称，但此游戏版本已移除这套绑定，两个链接器中均缺少其中 125 个宿主函数。调用这些函数的脚本仍可编译和加载，但无论在世界、道具还是 avatar 脚本中，实际执行的都是空存根。这些调用不会执行实际操作或报错，只会返回 `0`、`false`、零向量或句柄为 `0` 的对象。Unity 6 中用于替代部分旧名称的接口（`linearVelocity`、`linearDamping`、`angularDamping`、`textWrappingMode`）同样未绑定。[类型参考](/wasm/api/types/)会在相应成员的页面标明哪些调用无效果，[验证器](../validator.mdx)也会标记这些调用。

| 已移除 | 替代方案 |
| --- | --- |
| `Rigidbody.velocity` | 用 `rb.GetPointVelocity(rb.worldCenterOfMass)` 读取速度，用 `rb.AddForce(target - current, ForceMode.VelocityChange)` 修改速度。`angularVelocity` 仍可用。 |
| `Rigidbody.drag`、`angularDrag`、`SetDensity` | 在 Inspector 中设置阻尼和质量。质量也可通过仍有绑定的 `mass` 设置。 |
| `Rigidbody2D.velocity`、`drag`、`angularDrag`、`isKinematic` | 改用 `AddForce` 和 `bodyType`，并在 Inspector 中设置阻尼。 |
| `ArticulationBody.velocity` | 无已绑定的替代接口。 |
| `Object.GetInstanceID`、`ColliderHit.instanceID`、`RaycastHit.colliderInstanceID` | 可直接比较对象、调用 `GetHashCode()` 或读取 `RaycastHit.collider`。 |
| `PhysicMaterial`（所有成员） | 在编辑器中为碰撞体指定材质。 |
| `Physics.BakeMesh`、`Physics.autoSyncTransforms`、`Physics2D.autoSyncTransforms`、`Physics2D.velocityThreshold` | 无已绑定的替代接口。 |
| `Physics2D` 的 `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc`，以及 `RaycastNonAlloc` 和 `GetRayIntersectionNonAlloc` 的部分重载 | 改用会分配内存的检测方法，例如 `Physics2D.Raycast` 和 `Physics2D.BoxCast`。 |
| `Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`，以及 `AreaEffector2D` 和 `PointEffector2D` 的 `drag` 和 `angularDrag` | 无已绑定的替代接口。 |
| `Light.shape`、`Light.cookieSize` | 在 Inspector 中设置相应属性。 |
| `ParticleSystem.SetTrails`、`RenderParams.lightProbeProxyVolume`、`Sprite.GetPhysicsShapeCount`、`GetPhysicsShapePointCount` | 无已绑定的替代接口。 |
| `OffMeshLink`（所有成员）、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner`、`valid` | 改用 `Unity.AI.Navigation` 中的 `NavMeshLink`。 |
| `TMP_Text.enableWordWrapping`、`enableKerning`、`SetText(string, bool)` | 在 Inspector 中设置自动换行和字偶间距，仍可使用 `SetText(string)` 和 `text`。 |
| `TMP_Asset` 的 `hashCode`、`instanceID` 和 `materialHashCode`，`TMP_FontAsset.version`，`TMP_SpriteAsset.version`，`TMP_CharacterInfo` 的 `spriteAsset` 和 `spriteIndex`，以及 `TMP_TextInfo.Clear` 和 `ClearLineInfo` | 无已绑定的替代接口。 |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`、`TMP_Dropdown.OptionData(string, Sprite)`、`Graphics.DrawMeshInstanced` 中带 `LightProbeProxyVolume` 参数的重载、`BaseMeshEffect.ModifyMesh(Mesh)` | 改用相应成员的其他重载。 |

## 受作用域限制的绑定 [#things-that-exist-but-are-restricted]

下列接口均有绑定，脚本可执行的操作取决于作用域检查的结果。

各类内容的脚本都可以通过 `GameObject.Find` 查找其他内容中的对象。对于返回的这类对象，作用域为 `ExternalContent`，脚本只能读取。`Object.Destroy` 和 `DestroyImmediate` 则要求目标对象属于脚本所在的内容。

预制件资源的作用域为 `None`，通过预制件资源句柄发起的调用一律会被拒绝，读取也不例外。使用预制件的唯一方式是在世界脚本中调用 `Instantiate`。

## ScriptableObject [#scriptableobject]

WASM 不支持 `ScriptableObject`，该类型只作为其他类型引用的基类型出现，没有绑定类。存放 `ScriptableObject` 的字段也不会传入模块。可在 `WasmBehaviour` 上使用带 `[WasmSerialized]` 特性的类保存共享数据，也可将数据放入专用于配置的脚本行为的普通字段。详见[序列化](../serialization.md)。

## System.IO [#systemio]

脚本无法访问文件系统。`WasmStubs` 为 WASI 导入项提供存根，各项的行为见下表。

| 导入项 | 调用行为 |
| --- | --- |
| `fd_read`、`fd_write`、`fd_seek`、`fd_close`、`fd_filestat_get`、`fd_fdstat_get`、`fd_prestat_get` 等 | 返回 `8`（`EBADF`） |
| `path_open`、`path_filestat_get`、`path_readlink`、`path_unlink_file` | 返回 `0`，但不生成数据 |
| `environ_get`、`environ_sizes_get` | 返回 `0` 并给出空输出 |
| `clock_time_get` | 从真实时钟取值 |
| `random_get`、`mono_wasm_browser_entropy` | 将 `System.Random` 生成的数据写满缓冲区 |
| `sched_yield`、`poll_oneoff` | 返回 `0` |

世界脚本可使用[文件存储](../file-storage.md)持久化数据。`random_get` 从 `System.Random` 获取随机数据，因此这些数据不具备密码学安全性。

## System.Net 与套接字 [#systemnet-and-sockets]

脚本无法直接使用 TCP、UDP 或 HTTP，与同一实例中的其他玩家交换数据时，可使用[网络通信](../networking.md) API。`HttpApiAllowed` 和 `HttpAllowedDomains` 虽已列入世界权限，此游戏版本尚无配套的 HTTP 宿主函数。详见[世界权限](../world-permissions.md)。

## 进程、P/Invoke 与 Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | 状态 |
| --- | --- |
| `System.Diagnostics.Process` | 脚本无法启动子进程。 |
| `[DllImport]` | 模块仅能导入 CVR 链接器定义的函数，其余导入项均由空存根补齐。 |
| `System.Reflection.Emit` | 与 NativeAOT 工具链不兼容。生成的项目默认设置 `IlcDisableReflection`，可在 `CCKWasmProjectDescriptor` 中启用反射以取消该设置，但生成的模块会大很多。 |

## 线程与异步执行 [#threads-and-async]

Wasmtime 未启用 WASM 线程，因此无法通过 `System.Threading.Thread` 启动实际的线程。使用 `Task` 和 `async` 的代码可以编译，但所有工作都由 VM 的单一线程在发起异步操作的那次事件调用期间执行。在主线程以外调用任何 Unity 或 CVR 绑定，都会抛出 `InvalidOperationException`。

## 宿主不分发的事件 [#disallowed-events]

`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized` 和 `OnConnectedToServer` 均不在宿主的分发范围内。详见[事件](../events.md)。

## 各项任务的替代方案 [#summary]

| 任务 | 可用方案 |
| --- | --- |
| 文件读写 | 使用[文件存储](../file-storage.md)，仅限具备相应权限的世界脚本 |
| 向其他玩家发送数据 | 使用[网络通信](../networking.md) API |
| 读取键盘或鼠标输入 | 世界脚本可调用 `Input`，所有内容类型的脚本均可使用 [CVR 输入](cvr-input.md) |
| 运行时生成对象 | 世界脚本可调用 `Instantiate`，avatar 和道具脚本无法生成对象 |
| 读取用户标识 | 调用 `Player.GetUserId()`，须有 `AccessUserIdentity` 世界权限 |
| 运行时加载资源 | 在构建时建立对所需资源的引用 |
| 在其他线程执行任务 | 不支持 |

## 相关页面 [#related]

[绑定列表](bindings-surface.mdx)收录了所有已绑定的接口。[UnityEngine 绑定范围](unity-surface.md)介绍仅限世界的成员及其保护机制，[权限](../permissions.md)说明调用已有绑定时哪些情况会引发异常。
