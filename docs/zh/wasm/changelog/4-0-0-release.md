---
title: 4.0.0 Release 构建记录
description: WASM CCK 4.0.0 从 Release-WASM.28 到 Release-WASM.34 的变更记录。
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

本页记录 CCK 4.0.0 的 `Release-WASM.N` 构建版本，其中改动最大的是重写序列化器的 Release-WASM.32。

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

这是第一个以 `CCK_4.0.0_Release-WASM.28.unitypackage` 为包名发布的版本，包名省去了 `Preview.N` 前缀。公告未注明分支和构建 ID。

**开发者公告**　异常信息现在更易于解读。所有异常都会封装为 `ScriptException`，其 `ToString` 会输出更完整的诊断信息，包括源文件路径、行号、出错的源码行，以及调用堆栈中各帧的细节。

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**［已核实］** 比对 `CCK_4.0.0_Preview.27-WASM.27.unitypackage` 和 `CCK_4.0.0_Release-WASM.28.unitypackage` 后，发现 CCK 源码中唯一影响行为的改动位于 `WasmBuildUtility`。

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK 只指定新的运行时模块版本，实际封装异常的是自动下载到 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` 的 WASM 模块，因此 CCK 包的源码里没有 `ScriptException` 的实现。

其余内容哈希的差异均由重新生成绑定代码引起，涉及约 194 个 `*Links` 文件及 `RegisterLinks.TMPro`。与 WASM.27 逐行比对后可见，源码完全一致，变动仅限文件的元数据。两版均有 1135 个条目，文件没有增删。

**［未公告］** 包名由 `CCK_4.0.0_Preview.27-WASM.27.unitypackage` 改为 `CCK_4.0.0_Release-WASM.28.unitypackage`。开发者公告未提及此次更名，而这是存档中首次省去 `Preview.N` 前缀的构建版本。

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata 于 2026-05-12 发布了该版本，公告未注明分支和构建 ID。

**开发者公告**　修复项目代码量过大时异常处理失效的问题。

此次修复承接 WASM.28 引入的 `ScriptException`：当 WASM 模块过大时，新引入的异常封装逻辑会出错。

**［已核实］** 比对 `CCK_4.0.0_Release-WASM.28.unitypackage` 和 `CCK_4.0.0_Release-WASM.29.unitypackage` 可见，本次只有 `WasmBuildUtility` 一个文件发生变化。

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

本次**未重新生成任何** `*Links` 文件，绑定代码与 WASM.28 逐字节一致，例如 `AnimatorLinks` 的哈希值仍然相同。文件没有增删，两版均有 1135 个条目。修复全部包含在 CCK 指定的运行时模块 `0.0.67` 中。

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata 于 2026-05-12 发布了该版本，距 WASM.29 发布约 3 小时。公告未注明分支和构建 ID。

**开发者公告**　修复多项导致 Unity 数学类型无法正常使用的问题。

此次修复涉及 Preview.16-WASM.19 中加入 WASM 模块的 `Unity.Mathematics` 类型，包括 `float3`、`quaternion` 等。此前，这些类型在 WASM 模块与宿主之间的数据封送出现了回归问题。

**［已核实］** 比对 `CCK_4.0.0_Release-WASM.29.unitypackage` 和 `CCK_4.0.0_Release-WASM.30.unitypackage` 可见，这次与从 .28 升到 .29 时一样，只有 `WasmBuildUtility` 发生了变化。

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

此次既未重新生成绑定，也未增删文件，条目数仍为 1135。修复随运行时模块 `0.0.68` 提供。

**［比对结果］** WASM.28、.29 和 .30 只更新了运行时模块，版本依次为 `0.0.66`、`0.0.67` 和 `0.0.68`。三版 CCK 包源码中影响行为的改动仅限指定版本的那一行，所以标注为 WASM.28 的[绑定列表](/wasm/api/bindings-surface/)仍适用于 .29 和 .30。直到下文的 WASM.31，绑定范围才首次在 .28 的基础上发生变化。

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid 发布了该版本，分支为 `feature_wasm`，构建 ID 为 **23402374**。

**开发者公告**　新增 `UnityEngine.JointSpring`、`UnityEngine.WheelFrictionCurve` 和 `UnityEngine.WheelCollider` 类型的绑定，以及对 `UnityEngine.RequireComponent` 特性的支持。Unity 事件重新绑定逻辑也经过调整，现在可以正确处理目标属性直接定义在目标 `Behaviour` 上的情况，实际影响主要限于以 `enabled` 为目标的事件。若干不受支持的事件现在不会执行任何操作，避免重新绑定后处于失效状态。

**［已核实］** 比对 `CCK_4.0.0_Release-WASM.30.unitypackage` 和 `CCK_4.0.0_Release-WASM.31.unitypackage`，可见以下 **3 个新增文件**。

| 文件 | 说明 |
| --- | --- |
| `JointSpringLinks` | 自动生成，由 `RegisterLinks.UnityEngine` 通过 `JointSpringLink.BindFunctions` 注册。 |
| `WheelColliderLinksManual` | 手写绑定。由于 `WheelFrictionCurve` 也在此处绑定，所以没有单独的 `WheelFrictionCurve` 文件。 |
| `WheelHitLinksManual` | 手写绑定，对应 `WheelCollider.GetGroundHit` 返回的结构体。该绑定随包一同发布，**开发者公告未提及**。 |

这 3 个文件共新增 **4 种**绑定类型（`JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`），[绑定列表](/wasm/api/bindings-surface/)中的类型由 285 种增至 289 种。

除重新生成的绑定外，**影响行为的源码改动**包括负责改写事件绑定的 `WasmBuildProcessor`，负责注册和访问控制的 `BindingManager`、`TypeMap` 和 `WasmAccessManager`（涉及新类型及 `RequireComponent` 特性），以及 `RegisterLinks.UnityEngine` 和 `RegisterLinks.CVR`。CCK 还在 `Assembly-CSharp.dll` 中新增了使用 `WheelFrictionCurve` 的组件 `ABI.CCK.Components.CVRWheelController`。

插入新类型改变了类型 ID，因此绑定生成器重新生成了 126 个 `*Links` 文件。此版本未移除文件，条目总数由 1135 增至 1138。运行时模块的指定版本由 `0.0.68` 升至 **`0.0.71`**，中间的 `0.0.69` 和 `0.0.70` 为内部迭代版本。

**［比对结果］** `WheelCollider` 和 `WheelHit` 与 `Debug`、`GameObject`、`GraphicsBuffer`、`Object` 一样，均使用**手写**的适配层（`*LinksManual`）。源代码生成器无法自动绑定它们，例如 WheelCollider 有方法重载，也有使用 `out` 参数的方法，如 `GetGroundHit(out WheelHit)`。`RequireComponent` 属于特性，所以可调用类型列表中没有这一项，但构建时验证组件依赖关系的逻辑已能识别它。

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

公告没有注明 `Build ID`，公告原文也未保留，因此本节根据与 WASM.31 的包内容比对整理。

**完整改动记录**来自 `CCK_4.0.0_Release-WASM.31.unitypackage` 与 `CCK_4.0.0_Release-WASM.32.unitypackage` 的比对。

**CCK 基础版本由 `4.0.0` 升至 `4.0.1`。** 变更位于 `CVRCommon`。

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

原有的静态属性 `CCK_UNITYPACKAGE_NAME` 改为 `GetUnityPackageName(bool isWasm = false)` 方法。由 WASM 工具调用时，该方法会追加 `_WASM` 后缀，而 `Preview` 类型的版本会另外追加 `.<PreviewNumber>`。因此，**下一个预览版**的包名可能采用 `CCK_WASM_4.0.1_Preview.1.unitypackage`，沿用至今的旧格式为 `CCK_4.0.0_Preview.N-WASM.M.unitypackage`。这一阶段的 `Release` 构建仍使用 `CCK_4.0.0_Release-WASM.<n>.unitypackage`，因为 `ReleaseType == Release` 时不会添加预览编号。

**`WasmSerializer` 重写。** 为符合 Unity 的空值比较规则，对象类型的字段改用以下逻辑。

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

此处使用 `return`，下文的 WASM.33 将其改为 `continue`。旧实现直接将值转换为 `UnityEngine.Object` 后用 `obj == null` 判断，结果是 Unity 用于表示对象已销毁但引用仍存在的哨兵值会直接通过序列化处理，且没有提示。

**`WasmSerializedObject` 结构调整。** 约有 40 行改动，引用多了一层包装，具体用法见下文构建处理器的改动。

**`WasmBuildProcessor` 的引用改写。** `serializedObject.references[i]` 中的各个条目均已包装，并提供 `.Value` 属性。改写逻辑如下。

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

类型转换的目标放宽为 `object`，并从解析得到的 `WasmBehaviour b` 中读取实例 ID，再通过 `.Value` 赋值。运行时加载序列化对象时，也需要经由 `.Value` 读取该字段。

**`CVRLineRendererHelper` 菜单项名称修正**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

菜单项名称原是在早期版本中从 `CVRLeg` 复制代码时误留的，这次已修正。

**`WasmSourceGenerator.dll` 更新。** 由于它是二进制文件，无法按文本比对。这项更新很可能是为了适配新增的 `.Value` 包装层和序列化改动。

`RegisterLinks.UnityEngine`、`RegisterLinks.CVR`、`TypeMap`、`WheelColliderLinksManual`、`WheelHitLinksManual`、`CVRParameterStream` 和 `CCK_CVRParameterStreamEditorEntries` 在重新生成后哈希值有所变化，但代码内容逐行一致。

运行时模块的指定版本从 `0.0.71` 升至 **`0.0.72`**，末段版本号仅增加 1。此版本重新生成了 127 个 `*Links` 文件，未增删文件，条目总数仍为 1138。

**［比对结果］** `*Links` 文件没有增删，绑定范围与 WASM.31 一致。因此，标注为 WASM.31、包含 289 种类型的[绑定列表](/wasm/api/bindings-surface/)仍然适用。

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

这是针对 WASM.32 发布的热修复。公告未注明 `Build ID`，原文也未保留。

**逐行比对结果**（涉及两个文件）。

**`WasmSerializer` 的空值处理修复。** 此次将 `return` 改为 `continue`。WASM.32 对数组和列表逐项序列化时，在循环体内使用 `return` 处理空值。

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

使用 `return` 时，列表中的第一个空元素就会终止**整个**序列化过程，后续元素全部无法写入，且没有提示。数组中若含有空元素，存档数据也会在该处截断。改用 `continue` 后，只会跳过当前元素。**这是 .32 和 .33 中对用户最明显的改动。** 升级到 .32 后若发现存档条目缺失，原因便是此问题。

**`WasmBuildProcessor` 统一预序列化脚本行为，再按需查表。** 原实现如下。

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

此前，每个目标的处理流程都直接执行上述代码。更新后的实现如下。

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

现在每个脚本行为只需序列化一次，生成的结果可供各目标复用，从而省去重复计算，也避免序列化器状态不确定时各目标得到不一致的结果。

**［已核实］** 运行时模块仍指定为 **`0.0.72`**，`WasmBuildUtility` 未改动。WASM.33 的修改全部在 CCK 编辑器端，现有运行时即可配合使用，无需新的运行时构建版本。

**［比对结果］** 绑定范围仍与 WASM.31 和 .32 一致，绑定列表的快照仍然准确。

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata 于 2026-06-13 发布了该版本，公告未注明构建 ID。

**开发者公告**　此次修正了 `UnityEngine.AnimationCurve` 的序列化逻辑。此项变更会破坏兼容性，所有含 WASM 的内容都必须重新构建。

本次改动涉及两个文件。

**［已核实］** **`AnimationCurve` 和 `Gradient` 引用现已能正确序列化。** `WasmSerializedObject.ReferenceEntry` 为 `AnimationCurve` 和 `Gradient` 分别新增了专用的 `[SerializeField]` 存储槽，并增加两个 `ReferenceKind` 值。此前，这两类引用会写入 `[SerializeReference]` 的托管对象存储槽，但 Unity 无法使用该槽保存这两种类型（源码注释称之为「Unity 又一处边界情况」）。此修复解决了 `WasmBehaviour` 上的曲线或渐变字段在运行时读回为空的问题。

此版本指定的运行时模块版本由 `0.0.72` 升至 **`0.0.73`**。
