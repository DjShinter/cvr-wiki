---
title: "Bezpieczeństwo skryptów"
description: "Model zagrożeń dla skryptów Lua w ChilloutVR oraz zasady dotyczące zaufania do klienta, ograniczania zakresu i przechowywania poufnych danych poza skryptem."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Każdy klient otrzymuje skrypt w postaci zwykłego tekstu i uruchamia go na sprzęcie, nad którym kontrolę ma gracz. Skrypt nie może więc zachować poufności danych ani uznać własnego stanu za wiarygodny. Środowisko uruchomieniowe uniemożliwia skryptom wydostanie się poza środowisko izolowane, ale sam sposób zaprojektowania skryptu może doprowadzić do ujawnienia danych.

## Model zagrożeń [#threat-model]

CVR uruchamia kod Lua po stronie klienta w interpreterze [MoonSharp](https://moonsharp.org), a dostęp podlega regułom sprawdzanym w czterech wymiarach, które opisuje strona [Kontekst i uprawnienia](/lua/api/context-and-permissions/). Pełna treść skryptu trafia do każdego klienta wczytującego zawartość, do której należy skrypt. Ponieważ wszystkie zmienne znajdują się w pamięci kontrolowanej przez gracza, gracz może je odczytać lub zmienić, a nawet podmienić cały skrypt. W bieżącym buildzie gry brakuje modułu komunikacji sieciowej dla Lua, więc skrypty działające u różnych graczy nie mają własnego kanału komunikacji, na którym mogłyby polegać.

Z takiego modelu wynikają trzy zasady projektowania skryptów.

1. Nigdy nie ufaj klientowi. Przyjmij, że dowolne dane przekazywane przez klienta, od sygnałów sterowania i parametrów komponentu Animator po zawartość magazynu danych, można sfałszować. [Zasada 0](#rule-0-never-trust-the-client) pokazuje to na przykładzie.
2. Ogranicz zakres do niezbędnego minimum. Ponieważ inne skrypty mogą odczytywać elementy globalne i wywoływać funkcje globalne danego skryptu za pomocą `CallGlobalFunction`, stosuj `local` zgodnie z [zasadą 1](#rule-1-scope).
3. Dobierz sposób weryfikacji do skutków operacji. Efekt kosmetyczny nie wymaga weryfikacji, ale operacja, która przyznaje graczowi coś wartościowego, wymaga wiarygodnego źródła danych poza skryptem. Skrypt Lua działający po stronie klienta nie ma takiego źródła.

## Tożsamość gracza i uprawnienia właściciela [#identity-and-ownership]

Na listach dozwolonych użytkowników i przy sprawdzaniu, czy operację wykonuje właściciel, stosuj `Player.UserID` zamiast `Player.Username`, ponieważ nazwy użytkowników mogą się zmieniać i łatwiej je pomylić.

Aby skrypt avatara lub propa wykonywał określone operacje tylko u właściciela, sprawdź zmienne globalne `IsWornByMe` i `IsSpawnedByMe`. Operacje zastrzeżone dla właściciela, takie jak `SetFlight`, `Respawn`, `SwitchAvatar` i zapis w magazynie danych, już zgłaszają wyjątek przy próbie wykonania przez innego gracza. Każdy klient sprawdza te warunki lokalnie, więc zmodyfikowany klient może je pominąć.

## Trwały zapis danych [#persistence]

Gra zapisuje `Storage.Public` w zwykłym pliku JSON, który gracz może edytować. `Storage.Private` jest szyfrowany, ale również znajduje się na komputerze gracza. Gra zezwala na zapis wyłącznie wtedy, gdy lokalny gracz jest właścicielem zawartości (zob. [Storage](/lua/api/storage/)). Gracz może usuwać, kopiować i przywracać własne pliki, więc dane z żadnego z tych magazynów nie stanowią wiarygodnego dowodu.

## Dane przechowywane poza skryptem [#what-never-goes-in-a-script]

Klucze, tokeny i hasła przechowuj poza kodem skryptu, ponieważ po wypakowaniu pakietu zawartości może je odczytać każdy. Zaciemnianie kodu również nie chroni tych danych, co pokazuje przykład w [zasadzie 0](#rule-0-never-trust-the-client).

Pomiń też informacje, których ujawnienie mogłoby być kłopotliwe, na przykład flagi debugowania, ukryte tryby testowe czy komentarze o innych osobach.

## Weryfikacja danych i ograniczanie wywołań [#what-does-work]

Aby sprawdzić, czy gracz wpisał właściwy kod, porównaj skrót kryptograficzny wpisanej wartości z zapisanym skrótem. Dzięki temu sam kod nie pojawia się w skrypcie.

Ogranicz rozmiar danych wejściowych i ustal ich format. Im mniej postaci danych dopuszcza funkcja, tym łatwiej poprawnie je zweryfikować.

Ogranicz również częstotliwość wykonywania kosztownych operacji, ponieważ inny skrypt może wywołać każdą funkcję globalną.

## Zasada 0. Brak zaufania do klienta [#rule-0-never-trust-the-client]

:::caution
Zdeterminowany gracz może zmodyfikować własnego klienta gry. Zawsze przyjmuj, że gracze mogą odczytywać i zmieniać skrypty działające po stronie klienta.
:::

Typowym przykładem jest klawiatura numeryczna, która po wpisaniu kodu otwiera drzwi.

### Kod zapisany wprost w skrypcie [#the-wrong-way]

W najprostszym wariancie skrypt przechowuje kod do drzwi jako stałą.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Po wypakowaniu zawartości każdy może odczytać wartość `KEYCODE`.

### Zaciemnianie kodu [#slightly-less-wrong]

Zaciemnienie wartości stałej, na przykład przez wyliczenie `1234` za pomocą długiego ciągu działań, daje jedynie pozory bezpieczeństwa. Gracz, który ma możliwość zmiany skryptu, może po zaciemnionym wyrażeniu dopisać jeden wiersz.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Szyfrowanie ma tę samą wadę, ponieważ klucz również musi się znaleźć w skrypcie.

### Porównanie skrótów kryptograficznych [#better-compare-hashes]

Zapisz skrót kryptograficzny kodu do drzwi, a przed porównaniem oblicz skrót wartości wpisanej przez g`require` wczytuje tylko moduły CVR, wklej do skryptu bibliotekę obliczającą skróty napisaną w czystym Lua, na przykład jeden z modułów [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Takie rozwiązanie ukrywa kod do drzwi przed osobą czytającą skrypt, ale zmodyfikowany klient nadal może pominąć weryfikację i otworzyć drzwi lokalnie. Dlatego żadna operacja, która daje graczowi coś wartościowego, nie powinna zależeć wyłącznie od sprawdzenia po stronie klienta.

## Zasada 1. Ograniczanie zakresu [#rule-1-scope]

Inne skrypty mogą wywoływać funkcje globalne danego skryptu i odczytywać jego zmienne globalne, co opisuje strona [Komponent skryptu Lua](/lua/api/lua-behaviour/). Wszystkie funkcje i zmienne przeznaczone do użytku wyłącznie w obrębie skryptu deklaruj jako `local`.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Każdej funkcji i zmiennej nadawaj najmniejszy zakres potrzebny do jej działania.
