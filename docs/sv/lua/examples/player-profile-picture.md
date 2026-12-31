---
title: "Spelarens profilbild och avatarbild"
description: "Hämta den lokala spelarens profilbild och avatarbild och visa dem på varsitt plan."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Skriptet begär den lokala spelarens profilbild och den aktuella avatarens bild och visar dem sedan på varsitt plan. Exemplet visar hur asynkrona begäranden hanteras: en funktion skickas med som argument och spelet anropar den när bilden har laddats ned.

Skriptet fungerar i en värld, på en prop eller på en avatar, förutsatt att båda planen ingår i samma innehåll. Varje spelare som kör skriptet ser sina egna bilder. Om kryssrutan för skriptkörning är markerad på en avatar eller prop körs skriptet bara för ägaren, så andra spelare ser planen med deras ursprungliga material.

## Konfiguration [#setup]

1. Skapa två plan i innehållet, ett för profilbilden och ett för avatarbilden. Ge dem ett material med en shader som har texturen `_MainTex`, till exempel Unitys Standard eller Unlit/Texture.
2. Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i samma innehåll.
3. Lägg till posterna `playerMeshRenderer` och `avatarMeshRenderer` under Bound Objects. Dra in respektive plan och välj dess Mesh Renderer-komponent med knappen C så att posten pekar på själva renderaren (posten visar då ikonen för Mesh Renderer). Om posterna i stället pekar på objektens GameObject, anropa `GetComponent("UnityEngine.MeshRenderer")` på dem i skriptet.
4. Skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset.

## Kod [#code]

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

`RequestProfileImage` och `RequestImage` returnerar direkt och anropar den angivna funktionen när bilden har laddats ned. Det första argumentet är texturen eller `nil` om nedladdningen misslyckades. Det andra argumentet är användar-ID för `RequestProfileImage` eller avatar-ID för `RequestImage`. I exemplet omsluter de anonyma funktionerna de egentliga händelsehanterarna för att även kunna skicka med spelaren och respektive renderare.

Det andra argumentet `true` begär en `Texture` i stället för en `Texture2D`, eftersom `Material.SetTexture` tar en `Texture`. Vid läsning av `renderer.material` hämtas renderarens egen kopia av materialet, så bara det aktuella planet påverkas när texturen ändras.

`player.Avatar.IsLoaded` kontrolleras innan avatarbilden begärs, eftersom det ännu inte finns någon avatarbild att hämta när spelarens avatar fortfarande läses in.

## Testning [#test-it]

Läs in innehållet. Efter en kort stund visar det första planet den lokala spelarens profilbild och det andra den aktuella avatarens bild. Lua-konsolen i huvudmenyn visar raderna "Requesting" och "Received". Om ett plan förblir tomt, kontrollera om konsolen visar "it was nil", vilket betyder att nedladdningen misslyckades, och kontrollera att planets material använder `_MainTex`.
