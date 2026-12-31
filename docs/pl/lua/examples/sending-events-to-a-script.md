---
title: "Wysyłanie własnych zdarzeń do skryptu"
description: "Wywoływanie funkcji globalnej innego skryptu Lua za pomocą metody CallGlobalFunction i korzystanie ze zwróconej wartości."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Skrypt może wywołać funkcję innego skryptu, jeśli na jego liście Bound Objects znajduje się powiązanie z komponentem `CVR Lua ClientBehaviour` skryptu odbierającego. Wystarczy wywołać na nim metodę `CallGlobalFunction("Name", ...)`. Pozwala to podzielić większy projekt na mniejsze skrypty, na przykład kilka przycisków przekazujących informacje do jednego kontrolera. W skrypcie odbierającym wystarczy zdefiniować funkcję globalną o danej nazwie na najwyższym poziomie skryptu, tak jak `RECEIVE_Touch` w poniższym przykładzie. Gra rejestruje funkcje globalne skryptu tylko raz, zaraz po jego pierwszym uruchomieniu, więc nie wywoła funkcji utworzonej później (na przykład wewnątrz `Start`), a skrypt wysyłający otrzyma `nil`.

W tym przykładzie strefa wyzwalania zgłasza skryptowi licznika każdy kolider, który do niej wchodzi, a licznik zwraca łączną liczbę zgłoszeń. Oba skrypty muszą należeć do tej samej zawartości (avatara, propa lub świata). Przykład najłatwiej przetestować w świecie.

## Konfiguracja [#setup]

1. Utwórz obiekt GameObject o nazwie `Counter`, dodaj komponent `CVR Lua ClientBehaviour` i przypisz mu poniższy skrypt odbierający.
2. Utwórz obiekt GameObject o nazwie `Zone` z komponentem `BoxCollider` i włączonym polem Is Trigger, dodaj komponent `CVR Lua ClientBehaviour` i przypisz mu poniższy skrypt wysyłający.
3. W komponencie skryptu obiektu `Zone` dodaj do listy Bound Objects wpis o nazwie `OtherScript`, przeciągnij do niego obiekt `Counter` i przyciskiem C wybierz jego komponent `CVRLuaClientBehaviour`.

## Skrypt odbierający [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Skrypt wysyłający [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Działanie skryptu [#how-it-works]

Metoda `CallGlobalFunction` od razu wykonuje funkcję skryptu odbierającego i zwraca jej wynik, więc zmienna `total` zawiera stan licznika odbiorcy. W ten sposób można wywoływać tylko funkcje globalne. Zmienna `touches` jest oznaczona jako `local`, więc nadawca nie może jej odczytać ani zmienić. Pozwala to zachować prywatny stan skryptu.

Jeśli wykonanie funkcji jest niemożliwe, wywołanie nie zgłasza błędu. Zwraca `nil`, gdy skrypt odbierający nie ma takiej funkcji lub został zatrzymany. Jeżeli funkcja odbiorcy zgłosi błąd, skrypt odbierający przestaje działać, a nadawca otrzymuje `nil` i kontynuuje pracę. Czas wykonania funkcji odbiorcy wlicza się również do jednosekundowego limitu nadawcy. Jeśli odbiorca przekroczy sekundę, zostanie zatrzymany jako pierwszy, a nadawca zatrzyma się przy wykonaniu następnej linii. W ten sposób nie można wywołać funkcji obsługi zdarzeń, takich jak `Update` lub `OnTriggerEnter`. Jeśli odbiorca definiuje taką funkcję, wywołanie zatrzymuje skrypt odbierający i zapisuje w logu na przykład `Update is a Game Event function, and can't be manually called!`. Jeśli funkcji nie zdefiniowano, wywołanie zwraca po prostu `nil`.

Oba skrypty działają na tym samym kliencie i nic nie jest przesyłane innym graczom. Pozostałe składowe dostępne przez odwołanie do komponentu opisuje strona [Komponent skryptu Lua](../api/lua-behaviour).

## Testowanie [#test-it]

Wejdź do strefy. W konsoli Lua w menu głównym pod nazwą skryptu odbierającego pojawia się komunikat licznika, a pod nazwą skryptu wysyłającego łączna liczba zgłoszeń. Obie wartości rosną wraz z każdym koliderem wchodzącym do strefy.
