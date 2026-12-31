---
title: "Zdjęcie profilowe gracza i obraz avatara"
description: "Pobieranie zdjęcia profilowego lokalnego gracza i obrazu jego avatara oraz wyświetlanie ich na dwóch płaszczyznach."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Skrypt wysyła żądania pobrania zdjęcia profilowego lokalnego gracza i obrazu jego aktualnego avatara, a następnie wyświetla każdy obraz na osobnej płaszczyźnie. Przykład pokazuje obsługę żądań asynchronicznych. Skrypt przekazuje funkcję, którą gra wywołuje po pobraniu obrazu.

Skrypt działa w świecie, propie lub avatarze, o ile obie płaszczyzny należą do tej samej zawartości co skrypt. Każdy gracz, u którego skrypt działa, widzi własne obrazy. Jeśli w avatarze lub propie włączono przełącznik ograniczający uruchamianie skryptu do właściciela, skrypt działa tylko u niego, więc inni gracze widzą płaszczyzny z pierwotnym materiałem.

## Konfiguracja [#setup]

1. Utwórz w obrębie zawartości dwie płaszczyzny, jedną na zdjęcie profilowe, a drugą na obraz avatara. Przypisz im materiał z shaderem, który ma teksturę `_MainTex`, na przykład Standard lub Unlit/Texture w Unity.
2. Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w tej samej zawartości.
3. Na liście Bound Objects dodaj wpisy `playerMeshRenderer` i `avatarMeshRenderer`. Przeciągnij odpowiednie płaszczyzny do wpisów, a następnie przyciskiem C wybierz komponent Mesh Renderer każdej z nich. Wpis ma wskazywać renderer, a nie obiekt GameObject (pojawi się w nim ikona Mesh Renderer). Jeśli powiązania wskazują obiekty GameObject, wywołaj na nich w skrypcie `GetComponent("UnityEngine.MeshRenderer")`.
4. Utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset.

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

## Działanie skryptu [#how-it-works]

Metody `RequestProfileImage` i `RequestImage` od razu kończą wywołanie, a przekazaną funkcję uruchamiają później, po pobraniu obrazu. Pierwszym argumentem funkcji jest tekstura lub `nil`, jeśli pobieranie się nie powiodło, a drugim identyfikator użytkownika (w przypadku `RequestProfileImage`) lub identyfikator avatara (w przypadku `RequestImage`). Użyte w przykładzie funkcje anonimowe wywołują właściwe funkcje obsługi, przekazując im również odpowiedniego gracza i renderer.

Drugi argument o wartości `true` oznacza żądanie obiektu typu `Texture` zamiast `Texture2D`, ponieważ metoda `Material.SetTexture` przyjmuje typ `Texture`. Odczyt właściwości `renderer.material` zwraca kopię materiału należącą do danego renderera, więc zmiana tekstury wpływa tylko na tę płaszczyznę.

Sprawdzenie `player.Avatar.IsLoaded` warunkuje pobranie obrazu avatara, ponieważ jeśli avatar gracza jeszcze się wczytuje, nie ma obrazu do pobrania.

## Testowanie [#test-it]

Wczytaj zawartość. Po chwili na pierwszej płaszczyźnie pojawi się zdjęcie profilowe lokalnego gracza, a na drugiej obraz jego aktualnego avatara. W konsoli Lua w menu głównym pojawią się wpisy „Requesting” i „Received”. Jeśli płaszczyzna pozostaje pusta, sprawdź, czy w konsoli pojawił się tekst „it was nil”, oznaczający nieudane pobieranie, i czy materiał płaszczyzny używa tekstury `_MainTex`.
