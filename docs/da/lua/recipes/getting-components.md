---
title: "Komponentopslag"
description: "Find komponenter på et GameObject, dets underobjekter eller overordnede objekter fra Lua ved hjælp af det fulde typenavn."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Alle GameObjects og de fleste komponenter har metoderne `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` og `TryGetComponent`. Alle metoderne tager det fulde typenavn som en streng. Visse komponenttyper mangler metoderne, herunder tekstkomponenterne i TextMeshPro og elementer i brugerfladen som `Button`, `Toggle`, `Slider`, `Dropdown` og `InputField`. Bind i stedet komponentens GameObject, og foretag opslag på det. Scriptet nedenfor afprøver hver metode på det aktuelle GameObject, dets underobjekter og dets overordnede objekter.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` og `GetComponentsInParent` tager et valgfrit andet argument, der afgør, om opslaget også finder komponenter på inaktive GameObjects. Standardværdien afhænger af, hvad metoderne kaldes på. På et GameObject medtager `GetComponentInChildren` og `GetComponentInParent` inaktive objekter, medmindre argumentet er `false`. Når opslagene udføres på en komponent som `transform`, eller når `GetComponentsInChildren` og `GetComponentsInParent` bruges på et GameObject eller en komponent, springes inaktive objekter over, medmindre argumentet er `true`. Angiv argumentet eksplicit, når det har betydning.

Typenavnet skelner ikke mellem store og små bogstaver. Hvis navnet ikke svarer til nogen type, skriver spillet `Type <name> not found in game.` til scriptloggen, og opslaget returnerer `nil` (eller et tomt array). Et opslag kan også give et tomt resultat uden en besked i loggen. En type, der findes i spillet, men mangler en Lua-binding, giver `nil` (eller et tomt array). [Bindingskataloget](../api/bindings) viser de tilgængelige typer. På et GameObject returnerer `GetComponent`, `GetComponentInChildren` og `GetComponentInParent` en tom reference i stedet for `nil`, når komponenten mangler, så betingelsen `if component then` er stadig opfyldt. Kontrollér resultatet med `IsValid(component)`, som returnerer `false` i alle disse tilfælde.

Opslag virker på alle objekter, scriptet har adgang til. På komponenter uden for dit eget indhold kan scriptet læse egenskaber, men ikke skrive til dem. De fleste metoder, der ændrer noget, er også blokeret, men enkelte, f.eks. `AudioSource.Play` og `Rigidbody.AddForce`, virker stadig.

Disse opslag kan være ressourcekrævende, så foretag kun opslag så ofte som nødvendigt. Udfør dem i `Start`, og gem resultatet.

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
