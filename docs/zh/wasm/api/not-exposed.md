---
title: 未开放的 API
description: "ChilloutVR WASM 脚本无法使用的接口、调用时的表现（构建错误、调用无效果或抛出异常）及替代方案。"
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

WASM 脚本只能使用已绑定的 Unity 类型、ChilloutVR API 和普通 C# 代码。本页列出了最常见的缺失接口、尝试使用时的表现及替代方案。

## API 缺失时的表现 [#how-a-missing-api-behaves]

Unity 使用完整的 Unity API 来编译脚本，因此编辑器可以接受游戏中不存在的接口。后续表现取决于接口缺失的具体情况。

| 情况 | 表现 |
| --- | --- |
| 构建使用的 API 中没有该类型或成员（`Application`、`StartCoroutine`、`FindObjectOfType` 等本页所列接口） | 即使 Unity 已编译成功，构建仍会失败，出现 CS0103、CS0117、CS0246 或 CS1061 |
| 成员存在，但仅限世界，而脚本位于道具或 avatar 中 | 可以通过编译，但调用无效果。返回 0、`false`、各字段均为零的结构体、`null`（包括 Unity 成员返回的字符串和数组），或一个不代表实际对象的返回值 |
| 成员存在，但游戏不支持 | 在所有内容类型中均抛出异常或无效果，见[模块中存在但无法调用的接口](#in-the-module-but-not-callable) |

[API 参考](index.md#when-a-call-does-not-work-where-you-are)介绍了各类表现及相应的错误消息。

## Application、Screen、PlayerPrefs 和资源加载 [#application-screen-playerprefs-and-loading]

以下接口均未绑定，代码中使用这些名称会导致构建失败。

| API | 替代方案 |
| --- | --- |
| `Application.platform`、`version`、`productName` | 使用 `#if CVR_SCRIPTING_CONTEXT_WORLD`、`_PROP` 或 `_AVATAR` 在构建时按内容类型区分代码，或调用 `WasmUtils.GetObjectContext()` |
| `Application.Quit`、`OpenURL` | 无法使用，进程由游戏控制 |
| `Application.persistentDataPath`、`streamingAssetsPath`、`PlayerPrefs` | 世界中可使用[文件存储](../file-storage.md)。道具和 avatar 没有存储功能 |
| `Screen`、`Cursor` | 不可用，窗口由游戏控制 |
| `Resources.Load`、`AssetBundle` | 在脚本字段中引用所需资源。内容无法加载上传时未包含的资源 |
| `SceneManager`、`Scene` | 不可用，世界场景由游戏自行加载 |

## 对象查找 [#finding-objects]

`GameObject.Find(string)` 可在世界和道具中使用，会搜索所有已加载场景中的活动对象，因此可能返回其他内容中的对象。这些对象可以读取，但无法修改。`GameObject.FindWithTag`、`FindGameObjectsWithTag`、`Object.FindObjectOfType`、`FindObjectsOfType`、`FindFirstObjectByType`、`FindObjectsByType` 和 `DontDestroyOnLoad` 在构建使用的 API 中均不存在。通过字段引用所需对象，或用 `Transform.Find` 和 `GetComponentsInChildren<T>()` 在脚本所在内容的根对象下查找。

## 道具和 avatar 中的输入 [#input-in-props-and-avatars]

`UnityEngine.Input` 仅供世界脚本使用。在道具和 avatar 中，所有读取操作都能通过编译，但返回 `0` 或 `false`，其中 `Input.inputString` 返回 `null`。可使用适用于所有内容类型的 [CVR 输入](cvr-input.md)读取玩家操作，也可使用带 UnityEvent 的交互组件（见 [Unity 事件重新绑定](../unity-events-rewiring.md)）。

## 音频混音器和 AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`、`AudioMixerSnapshot` 和 `AudioListener` 均未绑定。`AudioMixerGroup` 仅作为 `AudioSource.outputAudioMixerGroup` 的值出现，设置该属性时要求音源和混音器组都属于脚本所在的内容。世界脚本在运行时添加的 `AudioSource`，以及 `AudioSource.PlayClipAtPoint` 使用的音源，均经由世界的音效输出播放。

## 协程和 Invoke [#coroutines-and-invoke]

`StartCoroutine`、`Invoke`、`InvokeRepeating`、`Coroutine` 和 `WaitFor*` 系列类型均不在构建使用的 API 中。可在 `Update` 中自行使用计时器处理定时任务，或在其中更新一个小型状态机。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## UnityEngine.Rendering 中的大部分接口 [#most-of-unityenginerendering]

`UnityEngine.Rendering` 中有九种类型已绑定，分别为 `CommandBuffer`、`RenderTargetIdentifier`、`RenderTargetBinding`、`ShaderTagId`、`GlobalKeyword`、`LocalKeyword`、`LocalKeywordSpace`、`SortingGroup` 和 `SphericalHarmonicsL2`。`AsyncGPUReadbackRequest`、`GraphicsFence`、`RendererList`、`ScriptableCullingParameters` 及光线追踪相关类型均未绑定。只有世界脚本可以向摄像机添加命令缓冲区。

## 仅限世界的 API [#world-only-apis]

这些接口已经存在，但仅供世界脚本使用。在 avatar 和道具中可以通过编译，但调用无效果。

| 类别 | API |
| --- | --- |
| 对象创建 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()`、`new Material()`、`new Mesh()`、渲染纹理的构造函数、除八参数 `Texture2D` 构造函数外的所有纹理构造函数、`Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` |
| 共享状态 | `RenderSettings` 的写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` 中用于写入阴影设置的方法、导航网格数据和连接 |
| GPU 和直接渲染 | `Graphics`（其中一个 `DrawMeshInstanced` 重载除外）、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` 的构造函数、`Camera.Render*`、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels` |
| 音源设置 | `AudioSource.priority` 和 `AudioSource.spatialize` 的写入方法（在道具中可以读取这两个属性） |
| 输入和 avatar | `Input`、`AvatarBuilder` |
| ChilloutVR | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` |

完整列表见[仅限世界的成员](unity-surface.md#world-only-members)。

## 模块中存在但无法调用的接口 [#in-the-module-but-not-callable]

这些名称可能只存在于脚本两次编译所使用的 API 之一中，也可能两边都存在，但在游戏中无法正常使用。

| API | 当前游戏版本中的表现 |
| --- | --- |
| `CVR.CVRClone`（`Create`、`GetCloneRoot`、`SetPosition` 及其他成员） | 构建使用的 API 中存在，Unity 中不存在，因此使用它的脚本无法在 Unity 中通过编译。即使构建成功，游戏也没有实际实现。所有调用均无效果，`Create` 返回的副本对象并非实际对象 |
| `CVR.CVRCamera`、`CVRPlayerCamera`、`CVRPortableCamera` | 在 Unity 中存在，构建使用的 API 中不存在，因此构建会失败。见 [CVR 摄像机](cvr-camera.md) |
| `CVR.WasmVM`（`GetThisVM`、`SendMessage`、`SubscribeToMessage` 及其他成员） | 构建使用的 API 中存在，Unity 中不存在。所有成员均为空实现，返回 `null` 或 `0`，无实际效果 |
| `CVR.CVRUtils.CrashVM()` | 构建使用的 API 中存在，Unity 中不存在，因此将调用放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内。在游戏中有效，会停止当前客户端上该世界的所有脚本，或该道具或 avatar 副本的所有脚本，直到内容重新加载（见[限制](../limits.md#what-a-call-that-runs-over-does)） |
| `catch (WasmAccessDeniedException)` | Unity 中存在该类，但构建使用的 API 中无此名称，因此构建会失败。捕获 `Exception` 即可 |
| `UnityEngine.PhysicsMaterial` | 构建会失败。使用 Unity 2022 中的名称 `PhysicMaterial`，世界和道具脚本均可使用（见 [Unity 2022 名称](#unity-2022-names)） |
| `Player.SetOriginPosition`、`Player.SetOriginRotation` | 始终抛出异常。游戏日志中记录 `NotImplementedException`，但脚本收到的异常消息为 `The method or operation is not implemented.`（avatar 脚本中为访问异常），因此应捕获 `Exception`。使用 `LocalPlayer.CharacterController.SetPosition` 和 `SetRotation` |
| `World.GetCurrentWorld`、`World.Name`、`World.ContentId` | 仅限世界脚本使用，且始终抛出相同的未实现异常，因此应捕获 `Exception`。在道具或 avatar 中，`GetCurrentWorld` 返回不代表实际对象的对象，`Name` 和 `ContentId` 则抛出 `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | 返回的玩家对象不对应实际玩家，见[网络通信](../networking.md) |
| `AudioSource.SetSpatializerFloat` | 在所有内容类型中均无效果，返回 `false`。`GetSpatializerFloat` 仍可读取。可使用 `spatialBlend`、`spread`、`minDistance` 和 `maxDistance` 调整 3D 音效 |
| `GameObject.AddComponent<T>()` 用于自行定义的 `WasmBehaviour` 类 | 在世界和道具中抛出异常。在 Unity 的 Play Mode 中可以正常执行，因此只有在游戏中测试才能发现这个问题。先在 Unity 中将脚本行为添加到对象上，需要时通过 `enabled` 启用 |
| `[DefaultExecutionOrder]`、`[WasmRuntimeInitializeOnLoadMethod]` | 见[可用特性](available-attributes.md) |

## Unity 2022 名称 [#unity-2022-names]

CCK WASM 模块基于 Unity 2022 制作，因此提供的是旧版名称，例如 `Rigidbody.velocity`、`drag`、`angularDrag`、`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial`、`OffMeshLink` 等，而游戏使用 Unity 6。游戏会将这些名称映射到 Unity 6 成员，因此 `velocity`、`drag` 和 `angularDrag` 分别对应 `linearVelocity`、`linearDamping` 和 `angularDamping`。这些成员可在世界和道具中使用，遵循通常的自身内容访问规则。UnityEngine 绑定范围页面中的 [Unity 2022 名称](unity-surface.md#unity-2022-names)列出了完整的名称列表。

| 情况 | 表现 |
| --- | --- |
| 使用 Unity 6 的名称，例如 `Rigidbody.linearVelocity`、`linearDamping`、`angularDamping`、`TMP_Text.textWrappingMode` 或 `PhysicsMaterial` | 构建失败。使用 Unity 2022 中的名称 |
| `TMP_TextInfo.Clear` 或 `ClearLineInfo` | 可以执行，但不会清除任何内容 |
| 对其他内容中的对象调用 `Object.GetInstanceID` | 抛出异常，因为该成员要求对象属于脚本所在的内容。用 `==` 比较对象，或使用 `GetHashCode()` |
| 在 avatar 脚本中使用上述任意名称 | 抛出异常，与其他任何带访问检查的成员一样 |
| 在道具中使用 `Rigidbody2D`、`ArticulationBody`、`AreaEffector2D` 或 `PointEffector2D` | 成员存在，但游戏仅在世界中保留这些组件，因此道具中没有相应的组件可供调用 |

## 已绑定但使用受限的接口 [#bound-but-restricted]

这些接口在满足相应限制时可用。`Object.Destroy` 和 `DestroyImmediate` 要求对象属于脚本所在的内容。对于其他内容中的对象，可以读取但无法修改。不属于任何场景的预制件资源不允许用于任何调用，包括读取和 `Instantiate`。如需在世界中生成副本，先在世界场景中放置一个已停用的模板对象，再以它为模板实例化。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject 和 Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` 可以通过编译，但没有已绑定的成员，因此脚本无法读取 ScriptableObject 资源中的数据。可将共享设置保存在 `[Serializable]` `partial` 类或专门保存设置的脚本行为中（见[序列化](../serialization.md#your-own-classes-and-structs)）。`Gizmos` 的存在是为了让 `OnDrawGizmos` 中的代码能够通过构建，但游戏中所有 `Gizmos` 调用均无效果。

## 文件、网络和系统访问 [#files-network-and-system-access]

脚本无法访问文件系统。`System.IO` 可以通过编译，但不会实际访问磁盘。世界脚本可使用[文件存储](../file-storage.md)保存数据。除了脚本副本之间通过[网络通信](../networking.md)交换消息，也无法访问网络，包括套接字和 HTTP。`HttpApiAllowed` 和 `HttpAllowedDomains` 世界权限已经存在，但当前游戏版本尚无对应的 HTTP API。

`DateTime.UtcNow` 和 `Stopwatch` 读取实际时钟。运行时向系统请求的随机数据，例如 `Guid.NewGuid()`、`RandomNumberGenerator` 和默认随机种子，均来自不具备密码学安全性的随机数生成器，因此不要将其用于生成秘密数据。用 `Debug.Log` 输出信息，内容会写入游戏日志。

| API | 状态 |
| --- | --- |
| `System.Diagnostics.Process` | 无法使用进程功能 |
| `[DllImport]` | 可以通过编译，但调用方法会抛出 `PlatformNotSupportedException`（`Lazy PInvoke resolution is not supported when targeting WebAssembly.`），没有可调用的原生代码 |
| `System.Reflection.Emit` | CCK 使用的编译器不支持。普通反射默认关闭，可在 `CCKWasmProjectDescriptor` 中启用，但模块体积会大幅增加 |
| `System.Threading.Thread`、`Task`、`async` | 可以通过编译，但脚本只有一个线程，无法并行执行。所有 Unity 和 CVR 调用都必须在主线程中执行 |

## 不会触发的事件 [#events-that-never-run]

游戏始终不会在 `WasmBehaviour` 上调用 `OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized` 或 `OnConnectedToServer`。游戏实际支持的事件见[事件](../events.md)。

## 各项任务的替代方案 [#summary]

| 用途 | 使用方式 |
| --- | --- |
| 读取或写入文件 | [文件存储](../file-storage.md)（仅限世界，需要玩家授权） |
| 向其他玩家发送数据 | [网络通信](../networking.md) |
| 读取键盘、鼠标或手柄输入 | 所有内容类型均可使用 [CVR 输入](cvr-input.md)，世界中还可使用 `Input` |
| 在运行时生成对象 | 在世界中使用 `Instantiate` 实例化场景模板对象。道具和 avatar 无法生成对象 |
| 先等待一段时间再执行操作 | 在 `Update` 中使用计时器 |
| 读取玩家身份 | 在具有 `AccessUserIdentity` 世界权限时调用 `Player.GetUserId()` |
| 在运行时加载资源 | 构建前在字段中引用所需资源 |
| 在其他线程中执行任务 | 无法实现 |

## 相关页面 [#related]

[绑定列表](bindings-surface.mdx)收录了所有已绑定的接口。[UnityEngine 绑定范围](unity-surface.md)介绍仅限世界的成员及相关限制，[权限](../permissions.md)说明调用已绑定的成员时为何仍可能抛出异常。
