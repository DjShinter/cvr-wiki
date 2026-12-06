---
title: 快速入门
description: '从编写到运行，完成第一个 CVR WASM 脚本，并在日志中查看「Hello, world!」。'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

本页以输出「Hello, world!」为例，介绍如何从零开始运行 CVR WASM 脚本。先安装 CCK Wasm 包并在内容根对象上添加 `CCKWasmProjectDescriptor`，再编写负责输出日志的 `WasmBehaviour`，最后构建并上传。有 Unity 脚本编写经验的创作者完成这些步骤用时不到五分钟。

## 准备工作 [#what-you-need]

使用与 CVR CCK 对应的 Unity 版本，并在项目中导入 `CVR.CCK.Wasm` 包。首次构建需要联网，因为 CCK 会将 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到本地应用数据目录下的 `ChilloutVR/CVRBuildTools/`。

## 可用状态 [#status]

WASM 脚本已可在跟随正式版的 public-scripting 分支和 public-nightly 分支上运行，但构建脚本所需的 WASM CCK 仍处于仅向受邀用户开放的封闭测试阶段。CVR 的长期计划是用这套系统取代 Lua 脚本机制。

## 第 1 步：脚本创建 [#step-1-create-the-script]

在 Unity 中通过 `Assets > Create > CVR Wasm Behavior (C#)` 创建脚本，将文件命名为 `HelloWorld.cs`，即可得到以下模板。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

下表说明模板中三处声明的作用。

| 声明 | 作用 |
| --- | --- |
| `using WasmScripting;` | 引入 `WasmBehaviour` 和序列化特性所在的命名空间。 |
| `: WasmBehaviour` | WASM 脚本都要继承此基类，不能直接继承 `MonoBehaviour`。 |
| `partial` | 必须保留此关键字，序列化代码生成器会在构建时补齐同一个类的另一部分定义。 |

## 第 2 步：日志输出 [#step-2-say-hello]

在 `Start()` 中加入日志调用，让脚本在启动时输出问候语。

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

`Debug.Log(string)` 接入了 CVR 的日志系统。传入的字符串在 Play Mode 下会写入 Unity 的 Console，在游戏中则会写入 CVR 日志。

## 第 3 步：GameObject 上的脚本组件 [#step-3-attach-to-a-gameobject]

1. 选择 `GameObject > 3D Object > Cube`，在场景中创建一个立方体作为基本几何体。
2. 选中刚创建的立方体。
3. 点击 Inspector 窗口中的 Add Component，搜索并添加 `HelloWorld` 组件。

## 第 4 步：项目描述符配置 [#step-4-wire-a-content-descriptor]

avatar、道具或世界的内容根对象都需要挂载 `CCKWasmProjectDescriptor`。首次测试请选用道具或世界，因为在当前客户端中，avatar 脚本调用任何需要访问检查的成员都会抛出异常，而几乎所有 Unity 调用都涉及这项检查。具体规则见[权限与访问控制](permissions.md#layer-2-the-script-context)。由于 `Debug.Log` 无需访问检查，此示例也能在 avatar 上运行，但换成其他调用就很可能失败。

1. 选中待构建内容的根对象。
2. 选择 Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor。
3. 保留各项默认设置，构建处理器会自动查找 `WasmBehaviour` 组件。

如果挂载 `HelloWorld` 的 GameObject 还不是内容根对象的子对象，将其移到内容根对象下。

## 第 5 步：内容构建 [#step-5-build]

按 CCK 的常规流程构建内容。构建道具时，选中 `CVRSpawnable` 并点击 Upload，构建 avatar 或世界时则点击相应的上传按钮。首次构建时，Unity 的 Console 会显示 `Installing .NET SDK` 和 `Installing WASI SDK` 的安装进度条。这项一次性的准备工作需要几分钟，后续构建会复用缓存，只需几秒。

构建会生成 `Assets/WasmModule.wasm`，并在内容根对象上添加指向该文件的 `WasmVMAnchor`。

## 第 6 步：日志确认 [#step-6-see-the-log]

加入包含已构建内容的实例后，CVR 会加载 WASM 模块并分发 `Start` 事件。客户端日志中应出现以下内容。在 Play Mode 下测试时，可在 Unity 的 Console 中查看同一条日志。

```text
Hello, world!
```

## 后续阅读 [#what-to-read-next]

[编写 WASM 脚本](authoring.md)介绍了完整的编写流程、序列化特性和项目描述符的各个字段。脚本还可响应 `Update`、`OnPlayerJoined` 和各类触发器事件，完整列表见[事件](events.md)。[权限与访问控制](permissions.md)解释了某些调用抛出异常的原因，以及在沙箱限制下组织代码的方法。

[示例](/wasm/examples/)从基础功能入手，逐步实现一套完整的竞速系统。[性能](performance.md)介绍脚本规模扩大后维持运行效率的方法。

## 故障排查 [#if-something-went-wrong]

[故障排查](troubleshooting.md)涵盖初次使用时的常见问题，包括首次构建时下载进度停滞、使用看似已导入的类型时出现 `error CS0103`、运行时抛出 `WasmAccessDeniedException`，以及脚本编译成功后运行时既无效果也不报错。
