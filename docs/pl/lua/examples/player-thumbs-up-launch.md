---
title: "Wybicie gracza po uniesieniu obu kciuków"
description: "Skrypt świata wybijający lokalnego gracza w górę, gdy wykona obiema dłońmi gest kciuka w górę."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Skrypt świata wybija lokalnego gracza w powietrze, gdy wykona on obiema dłońmi gest kciuka w górę. Przykład pokazuje odczyt gestów gracza z `Player.Core`, wykonanie akcji raz na gest, zamiast w każdej klatce, oraz przemieszczanie gracza za pomocą `LaunchCharacter`.

## Konfiguracja [#setup]

1. Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w świecie.
2. Utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset.

## Kod [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Działanie skryptu [#how-it-works]

Obiekt `Player.Core` zawiera wartości parametrów podstawowych komponentu Animator gracza. Wartości `GestureLeftIdx` i `GestureRightIdx` odpowiadają gestom poszczególnych dłoni, zaokrąglonym do liczb całkowitych. Wartość `2` oznacza gest kciuka w górę, a pozostałe opisano w sekcji [Wartości gestów](../api/player-api#gesture-values). Skrypt zapamiętuje stan z poprzedniej klatki w zmiennej `wasThumbsUp`, dzięki czemu utrzymywanie gestu powoduje tylko jedno wybicie, a nie wybicie w każdej klatce.

Metoda `LaunchCharacter(velocity, overrideVerticalVelocity)` dodaje prędkość do ruchu gracza. Przekazanie `true` jako drugiego argumentu zastępuje dotychczasową prędkość pionową zamiast ją zwiększać, więc wysokość skoku jest taka sama zarówno podczas stania, jak i spadania. Mechanizm kontaktu z podłożem utrzymuje stojącego gracza na ziemi, dlatego wywołanie `PauseGroundConstraint()` tuż przed wybiciem zwalnia to ograniczenie na 0,1 sekundy. Każdy gracz uruchamia własną kopię skryptu świata, która wybija tylko jego.

## Użycie poza światem [#use-it-outside-a-world]

Skrypt świata działa zawsze. W avatarze lub propie metody `LaunchCharacter`, `PauseGroundConstraint` i `AddForce` działają tylko wtedy, gdy świat zezwala na lot, a ustawienie gracza dotyczące przemieszczania bez jego udziału zezwala na działanie danej zawartości. W przeciwnym razie wywołania nie przynoszą żadnego efektu. Zasady opisuje sekcja [Uprawnienia do wywoływania funkcji](../api/player-api#who-can-call-what).

## Testowanie [#test-it]

Zbuduj świat, dołącz do niego w VR i wykonaj obiema dłońmi gest kciuka w górę. Gracz zostanie raz wybity w powietrze. Opuść dłonie i powtórz gest, aby ponownie się wybić. Przy każdym wybiciu w konsoli Lua w menu głównym pojawi się komunikat.
