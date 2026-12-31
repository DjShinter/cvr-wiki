---
title: "Affichage des images de profil et d’avatar"
description: "Récupération de l’image de profil du joueur local et de celle de son avatar pour les afficher sur deux plans."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Ce script demande l’image de profil du joueur local ainsi que l’image de son avatar actuel, puis les affiche sur deux plans distincts. Il illustre le traitement d’une requête asynchrone : le jeu reçoit une fonction en argument et l’appelle une fois l’image téléchargée.

Le script fonctionne dans un monde, sur un prop ou sur un avatar, à condition que les deux plans fassent partie du même contenu. Chaque joueur qui exécute le script voit ses propres images. Sur un avatar ou un prop dont l’option d’exécution est activée, seul le joueur qui porte l’avatar ou qui a fait apparaître le prop exécute le script. Les autres joueurs voient donc les plans avec leur matériau d’origine.

## Configuration [#setup]

1. Créez deux plans dans le contenu, l’un pour l’image de profil, l’autre pour l’image d’avatar. Affectez-leur un matériau dont le shader possède une texture `_MainTex`, comme Standard ou Unlit/Texture de Unity.
2. Ajoutez un composant `CVR Lua ClientBehaviour` à un GameObject quelconque du même contenu.
3. Dans Bound Objects, ajoutez `playerMeshRenderer` et `avatarMeshRenderer`. Glissez chaque plan dans l’entrée correspondante, puis utilisez le bouton C pour sélectionner son composant Mesh Renderer. La référence doit pointer vers le renderer lui-même (l’entrée affiche alors l’icône du composant Mesh Renderer). Si les références pointent vers les GameObjects, appelez `GetComponent("UnityEngine.MeshRenderer")` sur chacun dans le script.
4. Créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset.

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

## Fonctionnement [#how-it-works]

`RequestProfileImage` et `RequestImage` rendent immédiatement la main et appellent la fonction de rappel une fois l’image téléchargée. Elles lui transmettent en premier argument la texture, ou `nil` si le téléchargement a échoué, puis en second argument l’identifiant du joueur (pour `RequestProfileImage`) ou celui de l’avatar (pour `RequestImage`). Les fonctions anonymes de cet exemple englobent les véritables fonctions de traitement pour leur transmettre aussi le joueur et le renderer associés à la requête.

Le second argument `true` permet de recevoir une `Texture` à la place d’une `Texture2D`, car `Material.SetTexture` attend une `Texture`. L’accès à `renderer.material` renvoie une copie du matériau propre au renderer, de sorte que le changement de texture ne concerne que le plan correspondant.

`player.Avatar.IsLoaded` conditionne la demande d’image d’avatar, car aucune image d’avatar ne peut être récupérée tant que le joueur est en cours de chargement.

## Essai en jeu [#test-it]

Chargez le contenu. Après un court délai, le premier plan affiche l’image de profil du joueur local et le second celle de son avatar actuel. La console Lua du menu principal affiche les lignes « Requesting » et « Received ». Si un plan reste vide, recherchez « it was nil » dans la console, ce qui indique un échec du téléchargement, et vérifiez que le matériau du plan utilise `_MainTex`.
