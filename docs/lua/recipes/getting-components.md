---
title: "Getting Components"
description: "Look up components on a GameObject, its children or its parents from Lua by full type name."
tags: [lua, recipes]
---

Every GameObject and most components have `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` and `TryGetComponent`, and all of them take the full type name as a string. Some component types don't have them, including the TextMeshPro text components and UI controls such as `Button`, `Toggle`, `Slider`, `Dropdown` and `InputField`, so bind their GameObject instead and call the lookups on that. The script below tries each one on the current GameObject, its children and its parents.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` and `GetComponentsInParent` take an optional second argument that decides whether components on inactive GameObjects are found. The default depends on what you call them on. On a GameObject, `GetComponentInChildren` and `GetComponentInParent` include inactive objects unless you pass `false`. On a component such as `transform`, and for `GetComponentsInChildren` and `GetComponentsInParent` on either, inactive objects are skipped unless you pass `true`. Pass the argument yourself when it matters.

The type name is not case sensitive. If it doesn't match any type, the script log gets `Type <name> not found in game.` and the lookup returns `nil` (or an empty array). A lookup can also come back empty with nothing in the log. A type that exists in the game but has no Lua binding returns `nil` (or an empty array); the [Bindings Catalog](../api/bindings) lists the types you can get. And on a GameObject, `GetComponent`, `GetComponentInChildren` and `GetComponentInParent` give you an empty reference rather than `nil` when the component isn't there, so `if component then` still passes. Check results with `IsValid(component)`, which is `false` in all of these cases.

Lookups work on any object you can reach. On components outside your own content you can read properties but not set them, and most methods that change things are blocked too, though a few, such as `AudioSource.Play` or `Rigidbody.AddForce`, still work there.

These lookups can be expensive, so avoid running them more often than you need to: do them in `Start` and keep the result.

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