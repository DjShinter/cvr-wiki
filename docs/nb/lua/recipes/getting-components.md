---
title: "Komponentoppslag fra Lua"
description: "Slå opp komponenter fra Lua på et GameObject eller på underordnede og overordnede objekter ved hjelp av fullt typenavn."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Alle objekter av typen GameObject og de fleste komponenter har metodene `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` og `TryGetComponent`. Alle tar det fulle typenavnet som en streng. Enkelte komponenttyper mangler disse metodene, blant annet TextMeshPro-tekstkomponentene og brukergrensesnittkomponenter som `Button`, `Toggle`, `Slider`, `Dropdown` og `InputField`. Bind i stedet GameObject-et de tilhører, og kall oppslagsmetodene på det. Skriptet nedenfor prøver hver av metodene på det aktuelle GameObject-et og dets underordnede og overordnede objekter.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` og `GetComponentsInParent` tar et valgfritt andre argument som avgjør om oppslaget finner komponenter på inaktive objekter av typen GameObject. Standardverdien avhenger av hva du kaller metodene på. På et GameObject tar `GetComponentInChildren` og `GetComponentInParent` med inaktive objekter med mindre du sender inn `false`. På en komponent som `transform`, og ved kall til `GetComponentsInChildren` og `GetComponentsInParent` på begge objekttypene, hopper metodene over inaktive objekter med mindre du sender inn `true`. Angi argumentet selv når dette har betydning.

Oppslaget skiller ikke mellom små og store bokstaver i typenavnet. Hvis navnet ikke samsvarer med noen type, får skriptloggen meldingen `Type <name> not found in game.`, og oppslaget returnerer `nil` (eller en tom tabell). Et oppslag kan også gi et tomt resultat uten noen melding i loggen. Hvis typen finnes i spillet, men mangler Lua-binding, returnerer oppslaget `nil` (eller en tom tabell). [Bindingsoversikten](../api/bindings) viser hvilke typer du kan hente. På et GameObject returnerer `GetComponent`, `GetComponentInChildren` og `GetComponentInParent` dessuten en tom referanse i stedet for `nil` hvis komponenten mangler, slik at betingelsen `if component then` likevel er sann. Kontroller resultatene med `IsValid(component)`, som gir `false` i alle disse tilfellene.

Oppslag fungerer på alle objekter skriptet kan nå. På komponenter utenfor ditt eget innhold kan skriptet lese egenskaper, men ikke sette dem. Spillet blokkerer også de fleste metoder som endrer noe, selv om enkelte, som `AudioSource.Play` og `Rigidbody.AddForce`, fortsatt fungerer.

Disse oppslagene kan være ressurskrevende, så unngå å gjøre dem oftere enn nødvendig. Gjør oppslagene i `Start` og ta vare på resultatet.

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
