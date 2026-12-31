---
title: "Profilbilde og avatarbilde"
description: "Hent profilbildet og avatarbildet til den lokale spilleren, og vis dem på hver sin flate."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Skriptet ber om profilbildet til den lokale spilleren og bildet av avataren spilleren bruker, og viser dem på hver sin flate. Eksemplet viser hvordan forespørsler som fullføres senere, håndteres. Du oppgir en funksjon som spillet kaller når bildet er lastet ned.

Skriptet virker i en verden, på en prop eller på en avatar, så lenge begge flatene tilhører samme innhold. Hver spiller som kjører skriptet, ser sine egne bilder. På en avatar eller prop der skriptet bare kjøres for eieren, er det bare du som kjører skriptet, og de andre spillerne ser flatene med det opprinnelige materialet.

## Oppsett [#setup]

1. Opprett to flater i innholdet, én for profilbildet og én for avatarbildet. Gi dem et materiale med en shader som har en `_MainTex`-tekstur, for eksempel Unitys Standard eller Unlit/Texture.
2. Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i samme innhold.
3. Legg til `playerMeshRenderer` og `avatarMeshRenderer` under Bound Objects. Dra inn hver av flatene og bruk C-knappen til å velge Mesh Renderer-komponenten, slik at oppføringen viser til selve komponenten (da vises Mesh Renderer-ikonet i oppføringen). Hvis du i stedet binder GameObject-ene, kall `GetComponent("UnityEngine.MeshRenderer")` på dem i skriptet.
4. Opprett et CVR Lua Script med koden nedenfor, og dra det til Script Asset.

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

## Virkemåte [#how-it-works]

`RequestProfileImage` og `RequestImage` returnerer umiddelbart og kaller funksjonen du oppga, når bildet er lastet ned. Det første argumentet er teksturen, eller `nil` hvis nedlastingen mislyktes. Det andre argumentet er bruker-ID-en (for `RequestProfileImage`) eller avatar-ID-en (for `RequestImage`). De anonyme funksjonene i eksemplet omslutter funksjonene som håndterer svarene, slik at de kan sende med spilleren og den tilhørende gjengivelseskomponenten.

Verdien `true` som andre argument ber om en `Texture` fremfor en `Texture2D`, siden `Material.SetTexture` tar en `Texture`. Ved å lese `renderer.material` får skriptet gjengivelseskomponentens egen kopi av materialet, slik at endringen av teksturen bare påvirker den aktuelle flaten.

`player.Avatar.IsLoaded` sjekker om avataren er ferdig innlastet før forespørselen sendes. Så lenge spilleren fortsatt lastes inn, finnes det ikke noe avatarbilde å hente.

## Testing [#test-it]

Last inn innholdet. Etter en liten stund viser den første flaten profilbildet ditt og den andre bildet av avataren du bruker. Lua-konsollen i hovedmenyen viser linjene med "Requesting" og "Received". Hvis en flate forblir tom, se etter meldingen "it was nil" i konsollen, som betyr at nedlastingen mislyktes, og sjekk at materialet på flaten bruker `_MainTex`.
