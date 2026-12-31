---
title: "Paghahanap ng mga component"
description: "Paghahanap sa Lua ng mga component ng GameObject, mga child nito o mga parent nito ayon sa buong pangalan ng type."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

May mga method na `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` at `TryGetComponent` ang bawat GameObject at karamihan sa mga component. Tumatanggap ang bawat isa ng string na naglalaman ng buong pangalan ng type. Wala ang mga method na ito sa ilang type ng component, kabilang ang mga text component ng TextMeshPro at mga kontrol ng UI gaya ng `Button`, `Toggle`, `Slider`, `Dropdown` at `InputField`, kaya i-bind ang GameObject ng mga ito at doon tawagin ang mga method sa paghahanap. Sinusubukan ng script sa ibaba ang bawat method sa kasalukuyang GameObject, pati sa mga child at parent nito.

May opsyonal na pangalawang argument ang `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` at `GetComponentsInParent` na tumutukoy kung kasama sa paghahanap ang mga component sa mga inactive na GameObject. Depende ang default sa object kung saan tinatawag ang method. Sa GameObject, isinasama ng `GetComponentInChildren` at `GetComponentInParent` ang mga inactive na object maliban kung `false` ang ipinasa. Sa isang component gaya ng `transform`, pati sa `GetComponentsInChildren` at `GetComponentsInParent` sa GameObject man o component, nilalaktawan ang mga inactive na object maliban kung `true` ang ipinasa. Tahasang ipasa ang argument kapag mahalaga kung kasama o hindi ang mga inactive na object.

Hindi case sensitive ang pangalan ng type. Kung walang tumugmang type, lalabas sa log ng script ang `Type <name> not found in game.` at ibabalik ng method ang `nil` (o array na walang laman). Maaari ring walang makitang resulta nang walang mensahe sa log. Kung may ganoong type sa laro pero wala itong Lua binding, `nil` (o array na walang laman) ang ibabalik. Nakalista sa [Katalogo ng mga Binding](../api/bindings) ang mga type na maaaring makuha. Sa GameObject, walang lamang reference ang ibinabalik ng `GetComponent`, `GetComponentInChildren` at `GetComponentInParent` kapag wala ang component, sa halip na `nil`, kaya papasa pa rin ang `if component then`. Suriin ang mga resulta gamit ang `IsValid(component)`, na `false` sa lahat ng ganitong sitwasyon.

Gumagana ang paghahanap sa anumang object na maa-access ng script. Sa mga component sa labas ng sariling content ng script, mababasa ang mga property pero hindi mababago ang mga ito. Hinaharang din ang karamihan sa mga method na may binabago, bagaman may ilang gumagana pa rin doon gaya ng `AudioSource.Play` o `Rigidbody.AddForce`.

Maaaring mabigat sa pagproseso ang mga paghahanap na ito, kaya iwasang gawin ang mga ito nang mas madalas kaysa kailangan. Gawin ang paghahanap sa `Start` at itabi ang resulta.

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
