---
title: "Rzutowanie promienia z punktu widoku gracza"
description: "Skrypt avatara rzutuje promień z punktu widoku gracza korzystającego z avatara, uwzględniając warstwy wody i innych graczy."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Skrypt avatara rzutuje promień zgodnie z kierunkiem spojrzenia gracza korzystającego z avatara i wypisuje informacje o trafieniu. Przykład pokazuje tworzenie maski warstw na podstawie `CVR.CVRLayers`, odczyt informacji o trafieniu zwracanych przez `Physics.Raycast` oraz sprawdzanie miejsca uruchomienia skryptu i usuwanie go, jeśli działa w niewłaściwym miejscu.

Promień może trafić tylko w innych graczy i obiekty na warstwie wody. Skrypt rzutuje go wyłącznie wtedy, gdy parametr podstawowy `Toggle` ma wartość `1`. Aby ją ustawić, otwórz Quick Menu, przejdź do Emotes & Toggles i naciśnij drugi przycisk w sekcji Toggles, czyli `State 1` (w avatarze przycisk może mieć inną nazwę, patrz [Sloty przełączników](/avatars/override-slots-and-layers#toggle-slots)). Przycisk `Default` przywraca wartość `0`, a w trybie desktopowym parametr ustawiają również skróty klawiszowe przełączników.

## Konfiguracja [#setup]

1. Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w hierarchii avatara i pozostaw włączoną opcję „Run only for Avatar's Wearer”.
2. Utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset.
3. Prześlij avatar.

## Kod [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Działanie skryptu [#how-it-works]

Funkcja `Start` sprawdza `RunningInAvatar` i `IsWornByMe`, a jeśli którakolwiek z tych wartości jest fałszywa, wywołuje `Script.Destroy` z podaniem przyczyny. Gdy przełącznik ograniczający uruchamianie jest włączony, skrypt i tak działa tylko u gracza korzystającego z avatara. Sprawdzenia zabezpieczają skrypt na wypadek skopiowania go do propa lub wyłączenia przełącznika. Metoda `Script.Destroy` zapisuje komunikat jako błąd w pliku `Player.log` i usuwa skrypt, który znika również z konsoli Lua. Przyczynę usunięcia można sprawdzić w pliku `Player.log`.

Maski warstw to liczby, w których każdej warstwie odpowiada jeden bit. Wywołanie `bit32.lshift(1, layer)` tworzy maskę jednej warstwy, a `bit32.bor` łączy dwie maski. Warstwa `CVR.CVRLayers.PlayerNetwork` obejmuje innych graczy.

Oprócz punktu początkowego i kierunku metoda `UnityEngine.Physics.Raycast` przyjmuje odległość, maskę warstw i ustawienie określające, czy promień ma trafiać w kolidery w trybie Is Trigger. Zwraca dwie wartości, `true` lub `false` oraz informacje o trafieniu zawierające `point`, `normal` i `distance`. Rzutowanie promienia tylko co 200 klatek pozwala zachować czytelność logu. W docelowym skrypcie wystarczy rzutować promień wtedy, gdy potrzebny jest wynik.

## Przykładowy wynik [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Aby przetestować skrypt, załóż avatar, naciśnij przycisk `State 1` w sekcji Toggles na stronie Emotes & Toggles w Quick Menu i spójrz na innego gracza lub wodę. W konsoli Lua w menu głównym pod nazwą skryptu pojawią się powyższe wpisy. Na klientach innych graczy skrypt nigdy się nie uruchamia, ponieważ działa tylko u gracza korzystającego z avatara.
