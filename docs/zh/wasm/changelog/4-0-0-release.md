---
title: 4.0.0 Release 构建版本
description: WASM CCK 4.0.0 的构建版本，从 Release-WASM.28 到 Release-WASM.34。
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

这里记录 CCK 4.0.0 的 `Release-WASM.N` 构建版本。其中改动最大的是 Release-WASM.32，这个版本重做了序列化器。

## 4.0.0-Release-WASM.28

这是首个以 `CCK_4.0.0_Release-WASM.28.unitypackage` 命名的构建版本，去掉了 `Preview.N` 前缀。公告没有公布分支或构建 ID。

**开发者公告**　异常信息现在更容易看懂了。所有异常都会封装成 `ScriptException`，其 `ToString` 输出更详细。输出现在会显示源文件路径、行号、出错的代码行，以及调用堆栈中各帧的信息。

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**［已核实］** 对比 `CCK_4.0.0_Preview.27-WASM.27.unitypackage` 和 `CCK_4.0.0_Release-WASM.28.unitypackage`，CCK 源码中实际影响行为的改动只有 `WasmBuildUtility` 里的这一处。

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK 只负责指定新的运行时模块版本。封装异常的逻辑在自动下载的 WASM 模块中（位于 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`），所以在 CCK 包的源码中找不到 `ScriptException`。

其余内容哈希的差异来自重新生成绑定代码（约 194 个 `*Links` 文件，另有 `RegisterLinks.TMPro`）。逐行比对的结果与 WASM.27 相同，变动只出现在文件元数据中。WASM.27 到 WASM.28 没有增删文件，两版都包含 1135 个条目。

**［公告未提及］** 包名从 `CCK_4.0.0_Preview.27-WASM.27.unitypackage` 改成了 `CCK_4.0.0_Release-WASM.28.unitypackage`。这是存档中首个去掉 `Preview.N` 前缀的构建版本。

## 4.0.0-Release-WASM.29

由 Exterrata 于 2026-05-12 发布，未公布分支或构建 ID。

**开发者公告**　修复了项目代码量太大时异常处理失效的问题。

这是对 WASM.28 引入的 `ScriptException` 的后续修复。较大的 WASM 模块会导致新的异常封装机制出错。

**［已核实］** 对比 `CCK_4.0.0_Release-WASM.28.unitypackage` 和 `CCK_4.0.0_Release-WASM.29.unitypackage`，唯一有改动的是 `WasmBuildUtility`。

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

这次**没有重新生成任何** `*Links` 文件。绑定代码与 WASM.28 逐字节一致，例如 `AnimatorLinks` 的哈希值没有变化。两版都包含 1135 个条目，无增删。修复全部在运行时模块 `0.0.67` 中，CCK 只负责指定该版本。

## 4.0.0-Release-WASM.30

由 Exterrata 于 2026-05-12 发布（比 WASM.29 晚约 3 小时），未公布分支或构建 ID。

**开发者公告**　修复了 Unity 数学类型的多项问题。

这次修复涉及 Preview.16-WASM.19 加入模块的 `Unity.Mathematics` 类型（如 `float3`、`quaternion`）。这些类型在 WASM 模块和宿主之间的数据封送出现了回归。

**［已核实］** 对比 `CCK_4.0.0_Release-WASM.29.unitypackage` 和 `CCK_4.0.0_Release-WASM.30.unitypackage`，改动与 .28 升到 .29 时一样，只有 `WasmBuildUtility` 发生变化。

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

没有重新生成绑定，也没有增删文件，仍为 1135 个条目。修复在运行时模块 `0.0.68` 中。

**［观察结果］** WASM.28、.29 和 .30 都只更新了运行时模块版本（从 `0.0.66` 到 `0.0.67`，再到 `0.0.68`）。三版的 CCK 包源码除了指定版本的那一行，行为都一样，所以标注为 WASM.28 的[绑定列表](/wasm/api/bindings-surface/)也适用于 .29 和 .30。下文的 WASM.31 是 .28 之后首个实际改变绑定范围的构建版本。

## 4.0.0-Release-WASM.31

分支为 `feature_wasm`，构建 ID 为 **23402374**。由 NotAKid 发布。

**开发者公告**　新增 `UnityEngine.JointSpring`、`UnityEngine.WheelFrictionCurve` 和 `UnityEngine.WheelCollider` 类型的绑定，以及对 `UnityEngine.RequireComponent` 特性的支持。重做了 Unity 事件重新绑定逻辑，现在能正确处理目标属性就在目标 `Behaviour` 上的情况。实际受影响的基本只有指向 `enabled` 的事件。几种不受支持的事件现在会直接跳过，避免产生无效的绑定。

**［已核实］** 对比 `CCK_4.0.0_Release-WASM.30.unitypackage` 和 `CCK_4.0.0_Release-WASM.31.unitypackage`，**新增了 3 个文件**。

| 文件 | 说明 |
| --- | --- |
| `JointSpringLinks` | 自动生成，在 `RegisterLinks.UnityEngine` 中通过 `JointSpringLink.BindFunctions` 注册。 |
| `WheelColliderLinksManual` | 手动编写。`WheelFrictionCurve` 也在这里绑定，因此没有单独的 `WheelFrictionCurve` 文件。 |
| `WheelHitLinksManual` | 手动编写。它处理 `WheelCollider.GetGroundHit` 返回的结构体。**公告没有提到它**，但它也随包发布了。 |

因此，实际新增了 **4 个**绑定类型（`JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`）。[绑定列表](/wasm/api/bindings-surface/)中的类型总数从 285 增至 289。

除重新生成的文件外，**源码中有实际影响的改动**涉及 `WasmBuildProcessor`（重做事件重新绑定逻辑）、`BindingManager`、`TypeMap` 和 `WasmAccessManager`（处理新类型及 `RequireComponent` 特性的注册与访问），以及 `RegisterLinks.UnityEngine` 和 `RegisterLinks.CVR`。`Assembly-CSharp.dll` 中还新增了使用 `WheelFrictionCurve` 的 CCK 组件 `ABI.CCK.Components.CVRWheelController`。

插入新类型后，类型 ID 会变化，因此绑定生成器重新生成了 126 个 `*Links` 文件。没有移除文件，总条目数从 1135 增至 1138。运行时模块的指定版本从 `0.0.68` 升到 **`0.0.71`**，跳过了内部迭代版本 `0.0.69` 和 `0.0.70`。

**［观察结果］** `WheelCollider` 和 `WheelHit` 与 `Debug`、`GameObject`、`GraphicsBuffer`、`Object` 一样，使用**手写**的适配层（`*LinksManual`）。源代码生成器无法自动绑定它们，例如 WheelCollider 有带 `out` 参数的方法和重载，如 `GetGroundHit(out WheelHit)`。`RequireComponent` 是特性，所以不会出现在可调用类型的列表中，但构建时的组件依赖验证已经能识别它。

## 4.0.0-Release-WASM.32

公告未公布 `Build ID`，开发者公告的原文也未保留。本节根据与 WASM.31 的包差异整理。

**观察到的改动**（完整内容来自 `CCK_4.0.0_Release-WASM.31.unitypackage` 与 `CCK_4.0.0_Release-WASM.32.unitypackage` 的对比）。

**CCK 基础版本从 `4.0.0` 升到 `4.0.1`。** 改动在 `CVRCommon` 中。

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

原来的静态属性 `CCK_UNITYPACKAGE_NAME` 改成了 `GetUnityPackageName(bool isWasm = false)` 方法。WASM 工具调用时会加上 `_WASM` 后缀，发布类型为 `Preview` 时会加上 `.<PreviewNumber>` 后缀。因此，**下一个带预览标记的构建版本**可能会用 `CCK_WASM_4.0.1_Preview.1.unitypackage` 这个包名，旧格式是 `CCK_4.0.0_Preview.N-WASM.M.unitypackage`。这一阶段的 `Release` 构建版本仍使用 `CCK_4.0.0_Release-WASM.<n>.unitypackage`，因为 `ReleaseType == Release` 时走的是不添加预览编号的分支。

**重写了 `WasmSerializer`**，以遵循 Unity 的空值比较规则。现在对象类型的字段按以下方式处理。

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

（注意这里的 `return`。下文的 WASM.33 将其改为 `continue`。）旧实现会直接转换为 `UnityEngine.Object`，再用 `obj == null` 判断，导致代表 Unity 对象已销毁却仍保有引用的哨兵值被直接写入序列化数据。

**调整了 `WasmSerializedObject` 的结构**（约 40 行有差异）。引用现在有了一层包装，见下文构建处理器的改动。

**`WasmBuildProcessor` 的引用重新绑定。** `serializedObject.references[i]` 现在是带有 `.Value` 属性的包装条目，改写引用的代码如下。

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

转换后的类型放宽为 `object`，实例 ID 从解析出来的 `WasmBehaviour b` 读取，赋值则通过 `.Value` 进行。后续加载序列化对象的运行时也需要通过 `.Value` 读取这个字段。

**修复 `CVRLineRendererHelper` 的菜单名称**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

这修复了早期版本从 `CVRLeg` 复制代码时误留的菜单名称。

**`WasmSourceGenerator.dll`** 已更新。它是二进制文件，无法逐行对比。这次更新很可能是为了配合新的 `.Value` 包装层和序列化改动。

重新生成后，`RegisterLinks.UnityEngine`、`RegisterLinks.CVR`、`TypeMap`、`WheelColliderLinksManual`、`WheelHitLinksManual`、`CVRParameterStream` 和 `CCK_CVRParameterStreamEditorEntries` 的哈希值变了，但内容仍然逐行一致。

运行时模块的指定版本从 `0.0.71` 升到 **`0.0.72`**，这次只增加了一个版本号。重新生成了 127 个 `*Links` 文件。没有增删文件，仍为 1138 个条目。

**［观察结果］** 绑定范围与 WASM.31 相同，`*Links` 文件没有增删。标注为 WASM.31 的[绑定列表](/wasm/api/bindings-surface/)仍然适用，包含 289 个类型。

## 4.0.0-Release-WASM.33

这是 WASM.32 的热修复。公告未公布 `Build ID`，开发者公告的原文也未保留。

**观察到的改动**（两个文件，按行比对）。

**修复 `WasmSerializer`，将 `return` 改为 `continue`。** WASM.32 在逐项序列化数组和列表时，会在循环内用 `return` 处理空值。

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

使用 `return` 时，遇到列表里的第一个空元素就会中止**整个**序列化过程，后续元素全都不会写入，也没有提示。只要数组中有空值，存档数据就会在该处截断。`continue` 只会跳过当前元素。**这是 .32 和 .33 中你最容易察觉的变化。** 如果升级到 .32 后发现存档少了条目，就是遇到了这个问题。

**`WasmBuildProcessor` 先将所有行为各序列化一次，再按需查表。** 之前的代码如下。

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

这段代码原先直接写在每个目标的处理流程中。现在改为以下写法。

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

每个行为只序列化一次，结果可以重复使用。这样能省去重复工作，也避免序列化器状态不确定时，不同目标拿到不一致的结果。

**［已核实］** 运行时模块的指定版本**仍为 `0.0.72`**，`WasmBuildUtility` 没有改动。WASM.33 只修复了 CCK 编辑器端，现有的运行时版本就能配合使用。

**［观察结果］** 绑定范围与 WASM.31 和 .32 相同，绑定列表快照仍然适用。

## 4.0.0-Release-WASM.34

由 Exterrata 于 2026-06-13 发布，未公布构建 ID。

**开发者公告**　这次修复了 `UnityEngine.AnimationCurve` 的序列化。这是破坏性变更，所有含 WASM 的内容都需要重新构建。

两个文件有改动。

**［已核实］** **`AnimationCurve` 和 `Gradient` 引用现在可以正确序列化。** `WasmSerializedObject.ReferenceEntry` 为 `AnimationCurve` 和 `Gradient` 各新增了专用的 `[SerializeField]` 存储槽，并加入两个新的 `ReferenceKind` 值。以前，这些值会被放到 `[SerializeReference]` 的托管对象存储槽中，但 Unity 无法通过这个槽保存这两种类型（源码注释称这是“Unity 又一处边界情况”）。如果你的 `WasmBehaviour` 里的曲线或渐变字段在运行时变成了空值，这次修复解决的就是这个问题。

运行时模块的指定版本从 `0.0.72` 升到 **`0.0.73`**。
