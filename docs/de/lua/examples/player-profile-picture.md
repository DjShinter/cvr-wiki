---
title: "Profilbild und Avatarbild"
description: "Das Profilbild und das Avatarbild des lokalen Spielers abrufen und auf zwei Flächen anzeigen."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Das Skript fordert das Profilbild des lokalen Spielers und das Bild seines aktuellen Avatars an und zeigt die Bilder auf jeweils einem Plane-Objekt an. Das Beispiel veranschaulicht den Umgang mit asynchronen Anfragen: Eine Funktion wird als Argument übergeben und vom Spiel aufgerufen, sobald das Bild heruntergeladen wurde.

Das Skript funktioniert in Welten, auf Props und auf Avataren, sofern beide Plane-Objekte zum selben Inhalt gehören. Jeder Spieler, bei dem das Skript ausgeführt wird, sieht seine eigenen Bilder. Ist auf einem Avatar oder Prop die Ausführungsbeschränkung aktiviert, läuft das Skript nur für den Avatarträger beziehungsweise den Spieler, der das Prop gespawnt hat. Andere Spieler sehen die Plane-Objekte mit ihrem ursprünglichen Material.

## Einrichtung [#setup]

1. Zwei Plane-Objekte innerhalb des Inhalts erstellen, eines für das Profilbild und eines für das Avatarbild. Beiden ein Material zuweisen, dessen Shader über eine Textur namens `_MainTex` verfügt, etwa Standard oder Unlit/Texture aus Unity.
2. Ein `CVR Lua ClientBehaviour` zu einem beliebigen GameObject desselben Inhalts hinzufügen.
3. Unter Bound Objects die Einträge `playerMeshRenderer` und `avatarMeshRenderer` hinzufügen. Das jeweilige Plane-Objekt in den Eintrag ziehen und über die Schaltfläche C dessen Mesh Renderer auswählen, sodass der Eintrag auf die Komponente verweist und das Symbol des Mesh Renderer zeigt. Bei einer Bindung der GameObjects muss deren Komponente im Skript mit `GetComponent("UnityEngine.MeshRenderer")` abgerufen werden.
4. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen.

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

## Funktionsweise [#how-it-works]

`RequestProfileImage` und `RequestImage` kehren sofort zurück. Nach Abschluss des Downloads rufen sie die übergebene Funktion auf. Das erste Argument enthält die Textur oder bei fehlgeschlagenem Download `nil`, das zweite die Benutzer-ID (bei `RequestProfileImage`) beziehungsweise die Avatar-ID (bei `RequestImage`). Die anonymen Funktionen im Beispiel umschließen die eigentlichen Ereignishandler, damit auch der zugehörige Spieler und Renderer übergeben werden können.

Mit dem zweiten Argument `true` wird eine `Texture` anstelle einer `Texture2D` angefordert, da `Material.SetTexture` eine `Texture` erwartet. Der Zugriff auf `renderer.material` liefert eine eigene Kopie des Materials für den jeweiligen Renderer. Das Setzen der Textur verändert daher nur das betreffende Plane-Objekt.

`player.Avatar.IsLoaded` stellt vor der Anfrage sicher, dass der Avatar geladen ist. Während des Ladevorgangs kann noch kein Avatarbild abgerufen werden.

## Überprüfung im Spiel [#test-it]

Kurz nach dem Laden des Inhalts zeigt die erste Fläche das eigene Profilbild und die zweite das Bild des aktuellen Avatars. In der Lua-Konsole im Main Menu erscheinen die Zeilen mit „Requesting“ und „Received“. Bleibt eine Fläche leer, lässt sich in der Konsole nach „it was nil“ suchen. Diese Meldung weist auf einen fehlgeschlagenen Download hin. Außerdem sollte geprüft werden, ob das Material der Fläche `_MainTex` verwendet.
