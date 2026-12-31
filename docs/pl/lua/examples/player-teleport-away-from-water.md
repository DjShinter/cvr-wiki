---
title: "Teleportacja z wody"
description: "Skrypt świata teleportujący lokalnego gracza do ustalonej pozycji po całkowitym zanurzeniu w wodzie."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Skrypt świata teleportuje lokalnego gracza do ustalonego miejsca, gdy tylko całkowicie zanurzy się pod wodą. W ten sposób świat może na przykład przenosić gracza z powrotem na brzeg po zanurkowaniu na głębokiej wodzie. Przykład pokazuje odczyt stanu lokalnego gracza w każdej klatce i przemieszczanie go za pomocą `TeleportPlayerTo`.

## Konfiguracja [#setup]

1. Utwórz w świecie obszar wody, w którym gracz może pływać, za pomocą komponentu CCK [Fluid Volume](/cck/components/fluid-volume). Bez niego gracz nigdy nie będzie zanurzony.
2. Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w świecie, na przykład pustego obiektu o nazwie `Scripts`.
3. Utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset. Zastąp `(0, 10, 0)` współrzędnymi bezpiecznego miejsca w świecie.

## Kod [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Działanie skryptu [#how-it-works]

Wartość `ImmersionDepth` mieści się w zakresie od `0` (poza wodą) do `1` (całkowite zanurzenie) i jest dostępna tylko dla lokalnego gracza. Każdy gracz uruchamia własną kopię skryptu świata, która przemieszcza wyłącznie tego gracza. Za teleportację każdego gracza odpowiada więc jego własny klient.

Wywołanie `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` w tym przykładzie przenosi gracza natychmiast (bez interpolacji), aktualizuje stan kontaktu z podłożem w nowym miejscu i zeruje dotychczasową prędkość. Dzięki temu gracz po teleportacji nie porusza się dalej w dół.

## Użycie poza światem [#use-it-outside-a-world]

Skrypt powinien pozostać skryptem świata, ponieważ skrypty świata mogą zawsze przemieszczać gracza. Skrypt avatara lub propa może wywołać tę samą funkcję, ale gra wykona operację tylko wtedy, gdy świat zezwala na lot i gdy ustawienie gracza dotyczące przemieszczania bez jego udziału zezwala na działanie danego avatara lub propa (domyślnie zawartości gracza i jego znajomych). W przeciwnym razie wywołanie nie przynosi żadnego efektu ani komunikatu. Zasady opisuje sekcja [Uprawnienia do wywoływania funkcji](../api/player-api#who-can-call-what).

## Testowanie [#test-it]

Zbuduj świat, wskocz do wody i zanurkuj aż do całkowitego zanurzenia. Gracz pojawi się w miejscu docelowym, a w konsoli Lua w menu głównym przy każdej teleportacji pojawi się jeden komunikat „Teleporting”.
