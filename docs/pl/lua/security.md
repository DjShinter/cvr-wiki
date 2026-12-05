---
title: "Bezpieczeństwo skryptów"
description: "Model zagrożeń i zasady projektowania skryptów Lua w ChilloutVR. Zakładaj, że klient może podać fałszywe dane, ograniczaj zakres i trzymaj poufne dane poza skryptem."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Każdy klient dostaje twój skrypt w postaci zwykłego tekstu i uruchamia go na sprzęcie kontrolowanym przez gracza. Dlatego skrypt nie może przechowywać poufnych danych ani polegać na własnym stanie. Środowisko uruchomieniowe umieszcza skrypty w środowisku izolowanym. To od ciebie zależy, czy skrypt ujawni dane.

## Model zagrożeń

CVR uruchamia Lua po stronie klienta w interpreterze [MoonSharp](https://moonsharp.org). Dostęp podlega regułom sprawdzanym w czterech wymiarach, które opisuje strona [Kontekst i uprawnienia](/lua/api/context-and-permissions/). Każdy bajt skryptu dociera do każdego klienta, który wczytuje twoją zawartość. Wszystkie zmienne trafiają do pamięci kontrolowanej przez gracza. Gracz może je odczytać, zmienić albo podmienić cały skrypt. Obecna kompilacja gry nie ma modułu sieciowego dla Lua, więc skrypty na różnych klientach nie mają kanału, którym mogłyby się ze sobą komunikować.

Z tego wynikają trzy zasady.

1. Nigdy nie ufaj klientowi. Zakładaj, że gracz może sfałszować każdą informację przekazaną przez klienta, od sygnałów sterowania i parametrów komponentu Animator po zapisane dane. [Zasada 0](#rule-0-never-trust-the-client) pokazuje to na przykładzie.
2. Ogranicz zakres do minimum. Inne skrypty mogą odczytywać twoje elementy globalne i wywoływać twoje funkcje globalne za pomocą `CallGlobalFunction`, więc używaj `local`. Zobacz [Zasadę 1](#rule-1-scope).
3. Dopasuj sprawdzanie do skutków akcji. Efekt wizualny może działać bez sprawdzania danych. Jeśli akcja daje graczowi coś wartościowego, potrzebujesz wiarygodnego źródła danych poza skryptem. Lua po stronie klienta nie ma takiego źródła.

## Tożsamość i własność

Na listach dozwolonych użytkowników i przy sprawdzaniu, czy gracz jest właścicielem, używaj `Player.UserID`. Wartość `Player.Username` może się zmienić, a nazwy użytkowników łatwiej pomylić.

Jeśli logika na awatarze lub rekwizycie ma działać tylko u właściciela, sprawdzaj wartości globalne `IsWornByMe` i `IsSpawnedByMe`. Operacje zastrzeżone dla właściciela, takie jak `SetFlight`, `Respawn`, `SwitchAvatar` i zapis danych, już zgłaszają wyjątek, gdy próbuje ich użyć ktoś inny. Każdy klient wykonuje te sprawdzenia lokalnie, więc zmodyfikowany klient może je pominąć.

## Trwały zapis danych

`Storage.Public` to zwykły plik JSON, który gracz może edytować. `Storage.Private` jest szyfrowany, ale również znajduje się na komputerze gracza. Zapis jest dozwolony tylko wtedy, gdy lokalny gracz jest właścicielem zawartości (zobacz [Storage](/lua/api/storage/)). Gracz może skasować, skopiować lub przywrócić własne pliki, więc żaden z tych zapisów nie jest wiarygodnym potwierdzeniem stanu gry.

## Czego nigdy nie umieszczać w skrypcie

Trzymaj klucze, tokeny i hasła poza skryptem. Każdy, kto rozpakuje pakiet zawartości, może je odczytać. Zaciemnianie kodu też nie pomaga. [Zasada 0](#rule-0-never-trust-the-client) pokazuje dlaczego.

Pomiń też wszystko, czego nie chcesz ujawnić, na przykład flagi debugowania, ukryte tryby testowe czy komentarze o innych osobach.

## Co się sprawdza

Do sprawdzania, czy gracz wpisał właściwy kod, używaj skrótów kryptograficznych. Porównaj skrót wpisanej wartości z zapisanym skrótem. Dzięki temu sam kod nie pojawia się w skrypcie.

Ogranicz ilość danych wejściowych i trzymaj się ustalonego formatu. Im mniej formatów przyjmuje funkcja, tym łatwiej sprawdzić dane.

Ogranicz też częstotliwość wywołań. Inny skrypt może wywołać każdą funkcję globalną, więc ustal, jak często mogą się wykonywać kosztowne operacje.

## Zasada 0. Nigdy nie ufaj klientowi [#rule-0-never-trust-the-client]

:::caution
Każdy, komu wystarczająco na tym zależy, może zmodyfikować swojego klienta. Zawsze zakładaj, że gracze mogą czytać i zmieniać skrypty działające po stronie klienta.
:::

Typowy przykład to klawiatura numeryczna otwierająca drzwi.

### Błędne podejście

W najprostszym wariancie kod otwierający drzwi jest stałą zapisaną w skrypcie.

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

Każdy, kto rozpakuje zawartość, może odczytać `KEYCODE`.

### Nieco mniej oczywisty błąd

Zaciemnienie stałej, na przykład przez wyliczenie `1234` za pomocą długiego ciągu działań, daje tylko pozory bezpieczeństwa. Gracz z możliwością modyfikowania skryptu może dopisać jeden wiersz po tym wyrażeniu.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Szyfrowanie ma tę samą wadę, bo klucz też musi znaleźć się w skrypcie.

### Porównywanie skrótów

Zapisz skrót kryptograficzny kodu, a przed porównaniem oblicz skrót wartości wpisanej przez gracza. Ponieważ `require` ładuje tylko moduły CVR, wklej do skryptu bibliotekę obliczającą skróty napisaną w czystym Lua, na przykład jeden z modułów z biblioteki [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Dzięki temu osoba czytająca skrypt nie zobaczy kodu do drzwi. Zmodyfikowany klient nadal może pominąć sprawdzenie i otworzyć drzwi lokalnie, więc nie uzależniaj niczego wartościowego wyłącznie od wyniku sprawdzenia po stronie klienta.

## Zasada 1. Zakres [#rule-1-scope]

Inne skrypty mogą wywoływać twoje funkcje globalne i odczytywać twoje zmienne globalne. Szczegóły znajdziesz na stronie [Lua Behaviour](/lua/api/lua-behaviour/). Wszystko, co ma pozostać wewnątrz twojego skryptu, zadeklaruj jako `local`.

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

Wyrób sobie nawyk nadawania każdej funkcji i zmiennej najmniejszego zakresu, w jakim jest potrzebna.
