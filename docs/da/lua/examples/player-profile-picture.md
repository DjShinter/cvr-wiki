---
title: "Spillerens profilbillede og avatarbillede"
description: "Hent den lokale spillers profilbillede og avatarbillede, og vis dem på hver sin flade."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Scriptet anmoder om den lokale spillers profilbillede og et billede af spillerens nuværende avatar og viser dem på hver sin flade. Eksemplet viser, hvordan en anmodning håndteres, når svaret kommer senere. Scriptet angiver en funktion, som spillet kalder, når billedet er hentet.

Scriptet virker i en verden, på en prop eller en avatar, så længe begge flader er en del af samme indhold. Hver spiller, som kører scriptet, ser sine egne billeder. Hvis indstillingen for kun at køre scriptet hos ejeren er slået til på avataren eller proppen, kører scriptet kun på din klient, så andre spillere ser fladerne med deres oprindelige materiale.

## Opsætning [#setup]

1. Opret to flader i indholdet, én til profilbilledet og én til avatarbilledet. Giv dem et materiale med en shader, der har en `_MainTex`-tekstur, f.eks. Unitys Standard eller Unlit/Texture.
2. Tilføj en `CVR Lua ClientBehaviour` til et valgfrit GameObject i samme indhold.
3. Tilføj `playerMeshRenderer` og `avatarMeshRenderer` under Bound Objects. Træk hver flade ind, og vælg dens Mesh Renderer-komponent med knappen C, så posten henviser til komponenten (posten viser derefter ikonet for Mesh Renderer). Hvis du i stedet binder de to GameObjects, skal du kalde `GetComponent("UnityEngine.MeshRenderer")` på dem i scriptet.
4. Opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset.

## Kode [#code]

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

## Funktion [#how-it-works]

`RequestProfileImage` og `RequestImage` returnerer med det samme. Når billedet er hentet, kalder spillet den angivne funktion med teksturen som første argument eller `nil`, hvis hentningen mislykkedes. Det andet argument er brugerens id (for `RequestProfileImage`) eller avatarens id (for `RequestImage`). De anonyme funktioner i eksemplet kalder de egentlige callbackfunktioner, så de også kan videregive den relevante spiller og renderer.

Det andet argument, `true`, anmoder om en `Texture` i stedet for en `Texture2D`, fordi `Material.SetTexture` forventer en `Texture`. Ved læsning af `renderer.material` får scriptet rendererens egen kopi af materialet, så ændringen af teksturen kun påvirker den pågældende flade.

`player.Avatar.IsLoaded` sikrer, at scriptet først anmoder om avatarbilledet, når avataren er indlæst. Under indlæsningen er der endnu intet avatarbillede at hente.

## Test [#test-it]

Indlæs indholdet. Efter et øjeblik viser den første flade dit profilbillede og den anden billedet af din nuværende avatar. Lua-konsollen i hovedmenuen viser linjerne med "Requesting" og "Received". Hvis en flade forbliver tom, skal du søge i konsollen efter "it was nil", som betyder, at hentningen mislykkedes. Kontrollér også, at fladens materiale bruger `_MainTex`.
