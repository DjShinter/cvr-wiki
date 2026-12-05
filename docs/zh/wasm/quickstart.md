---
title: 快速入门
description: '编写、构建并运行你的第一个 CVR WASM 脚本，让它输出「Hello, world!」日志。'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

这篇指南带你从零开始运行一个 CVR WASM 脚本。先安装 CCK Wasm 包，把 `CCKWasmProjectDescriptor` 加到内容根对象上，再编写一个输出「Hello, world!」日志的 `WasmBehaviour`，最后构建并上传。如果你写过 Unity 脚本，整个过程不到五分钟。

## 准备工作

使用与 CVR CCK 匹配的 Unity 版本，并将 `CVR.CCK.Wasm` 包导入项目。首次构建需要联网，构建流程会把 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到本地应用数据文件夹下的 `ChilloutVR/CVRBuildTools/`。

## 当前状态

跟随稳定版的 public-scripting 分支和 public-nightly 分支均已支持在游戏中运行 WASM 脚本。构建脚本所需的 WASM CCK 仍处于仅限受邀用户参与的封闭测试阶段。CVR 长期计划用这套系统替代 Lua 脚本。

## 第 1 步：创建脚本

在 Unity 中选择 `Assets > Create > CVR Wasm Behavior (C#)`，将文件命名为 `HelloWorld.cs`。Unity 会生成以下模板。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

模板里有三处需要留意。

| 写法 | 用途 |
| --- | --- |
| `using WasmScripting;` | 引入包含 `WasmBehaviour` 和序列化特性的命名空间。 |
| `: WasmBehaviour` | 编写 WASM 脚本时，统一继承这个类，不要直接继承 `MonoBehaviour`。 |
| `partial` | 必须保留。序列化生成器会在构建时生成同一个类的另一部分。 |

## 第 2 步：输出问候语

在 `Start()` 中添加一条日志调用。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` 已绑定到 CVR 的日志系统。在 Play Mode 下，字符串会写入 Unity 控制台。在游戏中，它会写入 CVR 日志。

## 第 3 步：把脚本挂到 GameObject 上

1. 在场景中创建一个基本几何体，选择 `GameObject > 3D Object > Cube`。
2. 选中创建的立方体。
3. 在 Inspector 中点击 Add Component，搜索并添加 `HelloWorld`。

## 第 4 步：添加项目描述符

角色、道具或世界的根 GameObject 上需要有一个 `CCKWasmProjectDescriptor`。第一次测试时，选用道具或世界。当前客户端中，角色脚本只要调用需要访问检查的成员，就会抛出异常，几乎所有 Unity 调用都在此列，详见[权限与访问控制](permissions.md#layer-2-the-script-context)。`Debug.Log` 无需访问检查，所以这个示例也能在角色上运行，但换成其他调用就很可能失败。

1. 选中内容根对象。
2. 选择 Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor。
3. 保留所有默认设置。构建处理器会自动找到你的 `WasmBehaviour` 组件。

确保挂有 `HelloWorld` 的 GameObject 是内容根对象的子对象。

## 第 5 步：构建

按常规 CCK 流程构建。对于道具，选中 `CVRSpawnable` 并点击 Upload。对于角色或世界，点击对应的上传按钮。第一次构建时，Unity 控制台会显示 `Installing .NET SDK` 和 `Installing WASI SDK` 进度条。这次初始化需要几分钟，之后构建流程会复用缓存，几秒钟就能完成构建。

构建产物位于 `Assets/WasmModule.wasm`。内容根对象上会添加一个指向该文件的 `WasmVMAnchor`。

## 第 6 步：查看日志

加入已加载构建产物的实例后，CVR 会加载 WASM 模块并分发 `Start` 事件。客户端日志中应出现以下内容。如果你在 Play Mode 下测试，就到 Unity 控制台查看。

```text
Hello, world!
```

## 接下来读什么

[编写 WASM 脚本](authoring.md)介绍完整流程、序列化特性和项目描述符的字段。[事件](events.md)列出了其他可以响应的事件，包括 `Update`、`OnPlayerJoined` 和触发器事件。[权限与访问控制](permissions.md)说明哪些调用会抛出异常，以及如何让代码在沙箱限制内运行。

[示例](/wasm/examples/)带你逐步实现一套完整的竞速系统。[性能](performance.md)介绍如何在脚本逐渐复杂时保持良好的运行速度。

## 遇到问题时

[故障排查](troubleshooting.md)介绍了初次使用时常见的问题，包括首次构建卡在下载阶段、看似已导入的类型却报 `error CS0103`、遇到 `WasmAccessDeniedException`，以及脚本能编译却没有任何反应。
