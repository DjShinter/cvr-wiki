---
title: "Komponentensuche in der Hierarchie"
description: "Komponenten lassen sich in Lua anhand ihres vollständigen Typnamens auf einem GameObject sowie auf unter- und übergeordneten GameObjects suchen."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Jedes GameObject und die meisten Komponenten bieten die Methoden `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` und `TryGetComponent`. Alle erwarten den vollständigen Typnamen als Zeichenkette. Bei einigen Komponententypen fehlen diese Methoden, darunter die Textkomponenten von TextMeshPro und UI-Elemente wie `Button`, `Toggle`, `Slider`, `Dropdown` und `InputField`. In diesem Fall wird das zugehörige GameObject gebunden, auf dem sich die Suchmethoden aufrufen lassen. Das folgende Skript erprobt jede dieser Methoden am aktuellen GameObject sowie an unter- und übergeordneten GameObjects.

Bei `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` und `GetComponentsInParent` bestimmt ein optionales zweites Argument, ob auch Komponenten auf inaktiven GameObjects gefunden werden. Der Standardwert hängt davon ab, auf welchem Objekt die Methode aufgerufen wird. Auf einem GameObject berücksichtigen `GetComponentInChildren` und `GetComponentInParent` auch inaktive Objekte, sofern nicht `false` übergeben wird. Bei Aufrufen auf einer Komponente wie `transform` sowie bei `GetComponentsInChildren` und `GetComponentsInParent` auf GameObjects und Komponenten werden inaktive Objekte übersprungen, sofern nicht `true` übergeben wird. Ist dieses Verhalten relevant, sollte das Argument ausdrücklich angegeben werden.

Beim Typnamen spielt die Groß- und Kleinschreibung keine Rolle. Entspricht der Name keinem Typ, erscheint `Type <name> not found in game.` im Skriptlog und die Suche liefert `nil` (oder ein leeres Array). Die Suche kann auch ohne Logeintrag ein leeres Ergebnis liefern. Bei Typen, die im Spiel existieren, für die jedoch keine Lua-Bindung vorliegt, lautet das Ergebnis `nil` (oder ein leeres Array). Die [Bindungsübersicht](../api/bindings) führt die abrufbaren Typen auf. Bei Aufrufen von `GetComponent`, `GetComponentInChildren` und `GetComponentInParent` auf einem GameObject wird außerdem eine leere Referenz anstelle von `nil` zurückgegeben, wenn die gesuchte Komponente fehlt. Die Bedingung `if component then` ist somit trotzdem erfüllt. Ergebnisse sollten mit `IsValid(component)` geprüft werden, da diese Funktion in allen genannten Fällen `false` zurückgibt.

Die Suchmethoden funktionieren auf jedem Objekt, das vom Skript erreichbar ist. Auf Komponenten außerhalb des eigenen Inhalts lassen sich Eigenschaften nur lesen. Auch die meisten Methoden, die Änderungen vornehmen, sind gesperrt. Einige Methoden, etwa `AudioSource.Play` oder `Rigidbody.AddForce`, funktionieren jedoch auch dort.

Da die Suche rechenaufwendig sein kann, sollten Suchmethoden nur so oft wie nötig aufgerufen werden. Dazu erfolgt die Suche in `Start`, und das Ergebnis wird gespeichert.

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
