---
title: "Componenten op typenaam"
description: "Componenten vanuit Lua opzoeken aan de hand van de volledige typenaam, op een GameObject of op onder- en bovenliggende objecten."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Op elk GameObject en de meeste componenten zijn de methoden `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` en `TryGetComponent` beschikbaar. Ze verwachten allemaal de volledige typenaam als tekenreeks. Bij enkele componenttypen ontbreken deze methoden, waaronder de tekstcomponenten van TextMeshPro en interfacecomponenten zoals `Button`, `Toggle`, `Slider`, `Dropdown` en `InputField`. Koppel in dat geval het bijbehorende GameObject en voer de zoekopdrachten daarop uit. Het onderstaande script probeert alle methoden uit op het huidige GameObject en de onder- en bovenliggende objecten.

Bij `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` en `GetComponentsInParent` bepaalt een optioneel tweede argument of de zoekopdracht ook componenten op inactieve GameObjects oplevert. De standaardwaarde hangt af van het object waarop de methode wordt aangeroepen. Op een GameObject zoeken `GetComponentInChildren` en `GetComponentInParent` ook op inactieve objecten, tenzij `false` wordt meegegeven. Bij aanroepen op een component zoals `transform`, en bij `GetComponentsInChildren` en `GetComponentsInParent` op zowel GameObjects als componenten, worden inactieve objecten overgeslagen tenzij `true` wordt meegegeven. Geef het argument expliciet op als dit verschil van belang is.

De typenaam is niet hoofdlettergevoelig. Komt de naam met geen enkel type overeen, dan verschijnt `Type <name> not found in game.` in het logbestand van het script en geeft de methode `nil` (of een lege array) terug. Een zoekopdracht kan ook zonder logmelding een leeg resultaat opleveren. Een type dat wel in het spel bestaat maar geen Lua-binding heeft, levert `nil` (of een lege array) op. Het [bindingsoverzicht](../api/bindings) bevat de beschikbare typen. Op een GameObject geven `GetComponent`, `GetComponentInChildren` en `GetComponentInParent` bovendien een lege referentie terug in plaats van `nil` als de component ontbreekt, waardoor de voorwaarde `if component then` toch waar is. Controleer het resultaat met `IsValid(component)`, dat in al deze gevallen `false` oplevert.

Zoekopdrachten werken op elk object dat het script kan bereiken. Van componenten buiten de eigen content kan het script eigenschappen uitlezen, maar niet instellen. De meeste methoden die wijzigingen aanbrengen zijn daar ook geblokkeerd. Enkele methoden, zoals `AudioSource.Play` en `Rigidbody.AddForce`, werken er wel.

Deze zoekopdrachten kunnen veel rekenkracht kosten. Voer ze daarom alleen uit wanneer dat nodig is, bijvoorbeeld in `Start`, en bewaar het resultaat voor hergebruik.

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
