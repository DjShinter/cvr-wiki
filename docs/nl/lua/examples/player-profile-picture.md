---
title: "Profiel- en avatarafbeelding van de lokale speler"
description: "De profielafbeelding van de lokale speler en de afbeelding van de actieve avatar opvragen en op twee vlakken tonen."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Dit script vraagt de profielafbeelding van de lokale speler en de afbeelding van de huidige avatar op en toont beide op een eigen vlak. Het voorbeeld laat zien hoe een script omgaat met aanvragen die pas later klaar zijn. Het script geeft een functie mee die het spel aanroept zodra de afbeelding is gedownload.

Het script werkt in een wereld, op een prop of op een avatar, zolang beide vlakken tot dezelfde content behoren. Elke speler die het script uitvoert, ziet de eigen afbeeldingen. Als de schakelaar voor uitvoering uitsluitend door de eigenaar op een avatar of prop aanstaat, zien andere spelers de vlakken met hun oorspronkelijke materiaal.

## Configuratie [#setup]

1. Maak binnen de content twee vlakken aan, één voor de profielafbeelding en één voor de avatarafbeelding. Geef beide een materiaal met een shader die een `_MainTex`-textuur heeft, bijvoorbeeld Standard of Unlit/Texture in Unity.
2. Voeg een `CVR Lua ClientBehaviour` toe aan een GameObject binnen dezelfde content.
3. Voeg onder Bound Objects de koppelingen `playerMeshRenderer` en `avatarMeshRenderer` toe. Sleep elk vlak naar de bijbehorende koppeling en selecteer met de knop C de Mesh Renderer-component, zodat de koppeling naar de renderer verwijst en het pictogram van de Mesh Renderer toont. Roep in het script `GetComponent("UnityEngine.MeshRenderer")` aan op de GameObjects als die rechtstreeks zijn gekoppeld.
4. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset.

## Code [#code]

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- The two Mesh Renderers bound in Bound Objects
    local playerMeshRenderer = BoundObjects.playerMeshRenderer
    local avatarMeshRenderer = BoundObjects.avatarMeshRenderer

    -- We're going to use the local player
    local player = PlayerAPI.LocalPlayer

    -- Request the profile picture image for the player
    print("Requesting the player's profile image for player " .. player.UserID)
    player.RequestProfileImage(function(texture)
        -- Wrap the handler so it also receives the player and the renderer
        OnPlayerProfileImage(texture, player, playerMeshRenderer)
    end, true)

    -- If the player has the avatar loaded, request the current avatar image for the player
    if player.Avatar.IsLoaded then
        print("Requesting the avatar's profile image for avatar " .. player.Avatar.AvatarID)
        -- Wrap the handler so it also receives the avatar and the renderer
        player.Avatar.RequestImage(function(texture)
            OnAvatarImage(texture, player.Avatar, avatarMeshRenderer)
        end, true)
    end
end

function OnPlayerProfileImage(texture, player, playerMeshRenderer)
    print("Received the Player Profile Image for user " .. player.UserID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = playerMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end

function OnAvatarImage(texture, avatar, avatarMeshRenderer)
    print("Received the Avatar Profile Image for avatar " .. avatar.AvatarID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = avatarMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end
```

## Werking [#how-it-works]

`RequestProfileImage` en `RequestImage` keren direct terug. Zodra de download klaar is, roepen ze de meegegeven functie aan met als eerste argument de textuur, of `nil` als de download is mislukt. Het tweede argument bevat de gebruikers-ID (bij `RequestProfileImage`) of de avatar-ID (bij `RequestImage`). De anonieme functies in dit voorbeeld roepen de eigenlijke afhandelingsfuncties aan en geven daarbij ook de bijbehorende speler en renderer door.

Het tweede argument `true` vraagt een `Texture` aan in plaats van een `Texture2D`, omdat `Material.SetTexture` een `Texture` verwacht. Bij het uitlezen van `renderer.material` ontstaat een eigen materiaalkopie voor de renderer, zodat de wijziging van de textuur alleen op dat vlak zichtbaar is.

De controle van `player.Avatar.IsLoaded` voorkomt dat het script de avatarafbeelding aanvraagt voordat de avatar van de speler is geladen.

## Testen [#test-it]

Laad de content. Even later toont het eerste vlak de eigen profielafbeelding en het tweede de afbeelding van de huidige avatar. In de Lua-console in het hoofdmenu verschijnen de regels met "Requesting" en "Received". Blijft een vlak leeg, controleer dan of de melding "it was nil" in de console staat, die wijst op een mislukte download. Controleer ook of het materiaal van het vlak `_MainTex` gebruikt.
