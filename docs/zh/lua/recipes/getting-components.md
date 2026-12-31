---
title: "组件查找"
description: "在 Lua 中按完整类型名查找游戏对象及其子对象或父对象上的组件。"
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

所有 GameObject 和大部分组件都提供 `GetComponent`、`GetComponentInChildren`、`GetComponentInParent`、`GetComponents`、`GetComponentsInChildren`、`GetComponentsInParent` 和 `TryGetComponent`。这些方法都要求以字符串形式传入完整类型名。TextMeshPro 的文本组件和 `Button`、`Toggle`、`Slider`、`Dropdown`、`InputField` 等 UI 控件不提供这些方法，因此对于这类组件，应绑定其所在的 GameObject，在该对象上调用查找方法。下方脚本逐一演示如何在当前游戏对象及其子对象和父对象上使用这些方法。

`GetComponentInChildren`、`GetComponentInParent`、`GetComponentsInChildren` 和 `GetComponentsInParent` 接受可选的第二个参数，用于指定是否查找未激活的 GameObject 上的组件。默认行为取决于调用方法的对象。在 GameObject 上调用 `GetComponentInChildren` 和 `GetComponentInParent` 时，默认包含未激活的对象，除非传入 `false`。在 `transform` 等组件上调用这两个方法时，以及在 GameObject 或组件上调用 `GetComponentsInChildren` 和 `GetComponentsInParent` 时，默认跳过未激活的对象，除非传入 `true`。需要明确查找范围时，应显式传入该参数。

类型名不区分大小写。如果没有匹配的类型，脚本日志会显示 `Type <name> not found in game.`，查找方法会返回 `nil`（或空数组）。有时查找结果为空，日志中也不会出现消息。如果游戏中存在该类型，但没有对应的 Lua 绑定，查找方法也会返回 `nil`（或空数组）。可获取的类型见[绑定目录](../api/bindings)。此外，在 GameObject 上调用 `GetComponent`、`GetComponentInChildren` 和 `GetComponentInParent` 时，如果组件不存在，方法会返回空引用而非 `nil`，因此 `if component then` 的条件仍会成立。使用 `IsValid(component)` 检查结果，上述情况均会得到 `false`。

脚本可以在任何能够访问的对象上查找组件。对于脚本所属内容以外的组件，可以读取属性，但不能设置属性，大部分会修改状态的方法也无法调用。少数操作仍可执行，例如 `AudioSource.Play` 或 `Rigidbody.AddForce`。

查找组件的开销可能较大，应避免不必要的重复查找。可以在 `Start` 中完成查找并保存结果。

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- Define the source as the current GameObject
    -- You can also use 'transform' as the source since both GameObjects and Components share the same methods
    local source = gameObject;
    -- local source = transform;

    -- Example 1: GetComponent
    -- Attempts to retrieve the Transform component attached to the current GameObject
    local transformComponent = source.GetComponent("UnityEngine.Transform")
    print("component.GetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 2: GetComponentInChildren
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children
    -- (on a GameObject this includes inactive children, on a component such as transform it skips them)
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform")
    print("component.GetComponentInChildren(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 3: GetComponentInChildren (include inactive children)
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children, including inactive ones
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform", true)
    print("component.GetComponentInChildren(\"UnityEngine.Transform\", true): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 4: GetComponentInParent
    -- Attempts to retrieve the Transform component from the current GameObject or any of its parents
    -- (on a GameObject this includes inactive parents, on a component it skips them)
    transformComponent = source.GetComponentInParent("UnityEngine.Transform")
    print("component.GetComponentInParent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 5: GetComponents
    -- Retrieves all Transform components attached to the current GameObject
    local transformComponents = source.GetComponents("UnityEngine.Transform")
    print("source.GetComponents(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 6: GetComponentsInChildren
    -- Retrieves all Transform components from the current GameObject and its children
    transformComponents = source.GetComponentsInChildren("UnityEngine.Transform")
    print("source.GetComponentsInChildren(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 7: GetComponentsInParent
    -- Retrieves all Transform components from the current GameObject and its parents
    transformComponents = source.GetComponentsInParent("UnityEngine.Transform")
    print("source.GetComponentsInParent(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 8: TryGetComponent
    -- Safely attempts to retrieve the Transform component and checks if it was successful
    local hasTransform
    hasTransform, transformComponent = source.TryGetComponent("UnityEngine.Transform")
    print("source.TryGetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil, ", hasComponent: ", hasTransform)
end
```
