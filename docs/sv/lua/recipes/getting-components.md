---
title: "Komponentsökning"
description: "Sökning i Lua efter komponenter på ett GameObject eller dess barn- och föräldraobjekt med fullständiga typnamn."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Alla GameObject och de flesta komponenter har metoderna `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` och `TryGetComponent`. Samtliga tar emot det fullständiga typnamnet som en sträng. Vissa komponenttyper saknar metoderna, däribland textkomponenterna i TextMeshPro och gränssnittskomponenter som `Button`, `Toggle`, `Slider`, `Dropdown` och `InputField`. Bind i sådana fall komponentens GameObject och anropa sökmetoderna på objektet. Skriptet nedan provar alla metoder på det aktuella objektet och dess barn- och föräldraobjekt.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` och `GetComponentsInParent` tar emot ett valfritt andra argument som avgör om komponenter på inaktiva GameObject hittas. Standardbeteendet beror på vilket objekt metoden anropas på. På ett GameObject omfattar `GetComponentInChildren` och `GetComponentInParent` även inaktiva objekt om argumentet inte är `false`. Vid anrop på en komponent som `transform`, och vid anrop till `GetComponentsInChildren` och `GetComponentsInParent` på endera typen, hoppas inaktiva objekt över om argumentet inte är `true`. Ange argumentet uttryckligen när det har betydelse.

Typnamnet är inte skiftlägeskänsligt. Om namnet inte motsvarar någon typ skrivs `Type <name> not found in game.` i skriptloggen och sökningen returnerar `nil` (eller en tom array). Sökningen kan också ge ett tomt resultat utan något meddelande i loggen. En typ som finns i spelet men saknar Lua-bindning ger `nil` (eller en tom array). Tillgängliga typer finns i [Bindningskatalogen](../api/bindings). På ett GameObject ger dessutom `GetComponent`, `GetComponentInChildren` och `GetComponentInParent` en tom referens i stället för `nil` när komponenten saknas, så villkoret `if component then` blir ändå sant. Kontrollera resultat med `IsValid(component)`, som ger `false` i alla dessa fall.

Sökningarna fungerar på alla objekt som skriptet kan nå. På komponenter utanför det egna innehållet går det att läsa egenskaper men inte ändra dem. De flesta metoder som ändrar något blockeras också, även om några, som `AudioSource.Play` och `Rigidbody.AddForce`, fortfarande fungerar där.

Sökningarna kan vara resurskrävande och bör därför bara göras vid behov. Gör dem i `Start` och spara resultatet.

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
