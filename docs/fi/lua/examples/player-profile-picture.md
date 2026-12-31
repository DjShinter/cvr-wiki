---
title: "Pelaajan ja avatarin kuvat"
description: "Paikallisen pelaajan profiilikuvan ja avatarin kuvan pyytäminen ja näyttäminen kahdella tasopinnalla."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Skripti pyytää paikallisen pelaajan profiilikuvan sekä kuvan käytössä olevasta avatarista ja näyttää kummankin omalla tasopinnallaan. Esimerkki havainnollistaa viiveellä valmistuvia pyyntöjä. Pyynnön mukana annetaan funktio, jonka peli kutsuu, kun kuva on ladattu.

Skripti toimii maailmassa, propissa tai avatarissa, kunhan molemmat tasopinnat kuuluvat samaan sisältöön. Kukin skriptiä suorittava peliasiakas näyttää oman pelaajansa kuvat. Jos avatarin tai propin suoritusvalinta on käytössä, skripti suoritetaan vain avatarin käyttäjän tai propin maailmaan tuoneen pelaajan peliasiakkaalla, joten muut pelaajat näkevät pinnat alkuperäisine materiaaleineen.

## Käyttöönotto [#setup]

1. Luo sisältöön kaksi tasopintaa, toinen profiilikuvalle ja toinen avatarin kuvalle. Anna niille materiaali, jonka varjostimessa on tekstuuri `_MainTex`, esimerkiksi Unityn Standard tai Unlit/Texture.
2. Lisää `CVR Lua ClientBehaviour` mihin tahansa saman sisällön GameObjectiin.
3. Lisää Bound Objects -kenttään `playerMeshRenderer` ja `avatarMeshRenderer`. Vedä kumpikin tasopinta kenttään ja valitse C-painikkeella sen Mesh Renderer -komponentti. Sidonta viittaa tällöin GameObjectin sijaan renderöijään ja kohdassa näkyy Mesh Renderer -komponentin kuvake. Jos sidot GameObjectit, kutsu skriptissä niiden metodia `GetComponent("UnityEngine.MeshRenderer")`.
4. Luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään.

## Koodi [#code]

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

## Toimintaperiaate [#how-it-works]

`RequestProfileImage` ja `RequestImage` palauttavat ohjauksen heti ja kutsuvat annettua funktiota myöhemmin, kun kuva on ladattu. Ensimmäinen argumentti on tekstuuri tai `nil`, jos lataus epäonnistui, ja toinen on käyttäjätunniste (metodilla `RequestProfileImage`) tai avatarin tunniste (metodilla `RequestImage`). Esimerkin nimettömät funktiot kutsuvat varsinaisia kuvien käsittelijöitä ja välittävät niille myös kyseisen pelaajan ja renderöijän.

Toisella argumentilla `true` pyydetään tyyppiä `Texture` tyypin `Texture2D` sijaan, koska `Material.SetTexture` ottaa vastaan tyypin `Texture`. Ominaisuuden `renderer.material` lukeminen palauttaa renderöijän oman kopion materiaalista, joten tekstuurin asettaminen vaikuttaa vain kyseiseen tasopintaan.

`player.Avatar.IsLoaded` tarkistaa ennen avatarin kuvan pyytämistä, että avatar on latautunut. Keskeneräisen latauksen aikana pelaajalta ei vielä voi hakea avatarin kuvaa.

## Testaus [#test-it]

Lataa sisältö. Hetken kuluttua ensimmäisellä tasopinnalla näkyy oma profiilikuva ja toisella käytössä olevan avatarin kuva. Päävalikon Lua-konsoliin ilmestyvät rivit, joissa lukee "Requesting" ja "Received". Jos tasopinta jää tyhjäksi, tarkista, lukeeko konsolissa "it was nil", mikä tarkoittaa latauksen epäonnistumista. Tarkista myös, että tasopinnan materiaali käyttää tekstuuria `_MainTex`.
