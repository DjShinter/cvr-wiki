---
title: "Bezpieczeństwo skryptów"
description: "Model zagrożeń i zasady projektowania skryptów Lua w ChilloutVR: brak zaufania do klienta, mały zakres dostępu i zakaz zamieszczania sekretów."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Każdy klient otrzymuje skrypt w postaci zwykłego tekstu i uruchamia go na sprzęcie kontrolowanym przez gracza. Skrypt nie może więc zachować poufności danych ani uznać własnego stanu za wiarygodny. Gra uniemożliwia skryptom dostęp do plików i sieci oraz blokuje większość zmian w cudzej zawartości. Skrypt nie może ustawiać właściwości obiektów poza zawartością, do której należy, a większość metod wprowadzających zmiany podlega temu samemu ograniczeniu. Niektóre operacje nadal działają w zawartości zewnętrznej, na przykład odtwarzanie dźwięku przez `AudioSource`, przyłożenie siły do `Rigidbody`, zmiana materiału przez `renderer.material` oraz wywołanie lub zatrzymanie innego skryptu (zob. [Zasada 1](#rule-1-scope)). Sam sposób zaprojektowania skryptu może jednak doprowadzić do ujawnienia danych lub uznania niewiarygodnej wartości za prawidłową.

## Model zagrożeń [#threat-model]

Skrypt jest dostarczany w avatarze, propie lub świecie, więc każdy jego bajt trafia do każdego klienta wczytującego zawartość, niezależnie od tego, czy klient uruchamia skrypt. Wszystkie zmienne znajdują się w pamięci kontrolowanej przez gracza, który może je odczytać, zmienić lub zastąpić cały skrypt. W bieżącym buildzie gry brakuje komunikacji sieciowej dla Lua, więc nie ma kanału komunikacji między klientami, który pozwalałby weryfikować jednego klienta na podstawie danych drugiego.

Z tego wynikają trzy zasady. Nie ufaj klientowi i przyjmuj, że wszystkie przekazywane przez niego dane (sygnały sterowania, parametry komponentu Animator, zawartość magazynu danych) można sfałszować, jak pokazuje [Zasada 0](#rule-0-never-trust-the-client). Ogranicz zakres do niezbędnego minimum. Inne skrypty mogą odczytywać zmienne globalne i wywoływać funkcje globalne danego skryptu, dlatego stosuj `local` (zob. [Zasada 1](#rule-1-scope)). Dobierz sposób weryfikacji do działania. Efekt kosmetyczny nie wymaga weryfikacji, ale każda operacja przyznająca coś wartościowego wymaga wiarygodnego źródła danych poza skryptem, a Lua działające po stronie klienta nie ma takiego źródła.

## Tożsamość gracza i uprawnienia właściciela [#identity-and-ownership]

Na listach dozwolonych użytkowników i przy sprawdzaniu uprawnień właściciela stosuj `Player.UserID` zamiast `Player.Username`. Nazwy użytkowników mogą się zmieniać i łatwiej je pomylić.

Aby uruchamiać logikę zastrzeżoną dla właściciela w avatarach i propach, pozostaw włączony przełącznik ograniczający uruchamianie skryptu do właściciela, dzięki czemu skrypt działa tylko u gracza korzystającego z avatara lub gracza, który przywołał prop. Gdy przełącznik jest wyłączony, sprawdzaj zmienne globalne `IsWornByMe` i `IsSpawnedByMe`. Wywołania zastrzeżone dla właściciela, takie jak `SetFlight`, `Respawn`, `SwitchAvatar` i zapis do magazynu danych, już powodują błąd u każdego innego gracza (zob. [Kontekst i uprawnienia](/lua/api/context-and-permissions/)). Każdy klient sprawdza te warunki lokalnie, więc zmodyfikowany klient może je pominąć.

## Trwały zapis danych [#persistence]

`Storage.Public` to zwykły plik JSON, który użytkownik może edytować. `Storage.Private` jest szyfrowany, ale również znajduje się na komputerze użytkownika. Zapis jest dozwolony wyłącznie wtedy, gdy lokalny gracz jest właścicielem zawartości (zob. [Storage](/lua/api/storage/)). Dane z żadnego z tych magazynów nie stanowią wiarygodnego dowodu, ponieważ gracz może usuwać, kopiować i przywracać własne pliki.

## Dane przechowywane poza skryptem [#what-never-goes-in-a-script]

Poufne dane (klucze, tokeny, hasła) nigdy nie powinny być wpisywane na stałe do skryptu, ponieważ każdy, kto wypakuje pakiet zawartości, może je odczytać. Zaciemnianie kodu również nie pomaga, a przyczynę pokazuje [Zasada 0](#rule-0-never-trust-the-client).

Pomiń też informacje, których ujawnienie mogłoby postawić autora w niezręcznej sytuacji, takie jak flagi debugowania, ukryte tryby testowe czy komentarze o innych osobach.

## Weryfikacja danych i ograniczanie wywołań [#what-does-work]

Aby sprawdzić, czy gracz wpisał właściwy kod, użyj skrótów kryptograficznych. Porównaj skrót wpisanej wartości z zapisanym skrótem, dzięki czemu sam kod nigdy nie pojawi się w skrypcie.

Ogranicz rozmiar danych wejściowych i ustal ich format. Im mniej postaci danych przyjmuje funkcja, tym łatwiej je zweryfikować.

Dodaj również ograniczenia częstotliwości wywołań. Każdą funkcję globalną może wywołać inny skrypt, więc ogranicz częstotliwość wykonywania kosztownych operacji. Każde wywołanie funkcji skryptu ma także limit jednej sekundy, którego przekroczenie zatrzymuje skrypt. Funkcję przetwarzającą w pętli dane przekazane przez wywołującego można więc wykorzystać do zatrzymania skryptu.

## Zasada 0. Brak zaufania do klienta [#rule-0-never-trust-the-client]

:::caution
Każdy wystarczająco zdeterminowany napastnik może zmodyfikować własnego klienta gry. Zawsze zakładaj, że gracze mogą odczytywać i modyfikować skrypty działające po stronie klienta.
:::

Typowym przykładem jest klawiatura numeryczna otwierająca drzwi.

### Kod zapisany wprost w skrypcie [#the-wrong-way]

Najprostszy wariant przechowuje kod do drzwi jako stałą w skrypcie.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

Każdy, kto wypakuje zawartość, może odczytać `KEYCODE`.

### Zaciemnianie kodu [#slightly-less-wrong]

Zaciemnienie wartości stałej, na przykład przez uzyskanie `1234` za pomocą długiego ciągu działań arytmetycznych, daje jedynie pozory bezpieczeństwa. Gracz, który może zmienić skrypt, musi jedynie dopisać jeden wiersz po zaciemnionym wyrażeniu.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Szyfrowanie ma tę samą wadę, ponieważ klucz również musi znajdować się w skrypcie.

### Porównanie skrótów kryptograficznych [#better-compare-hashes]

Zapisz skrót kryptograficzny kodu, a przed porównaniem oblicz skrót danych wejściowych. Ponieważ `require` wczytuje tylko moduły gry, wklej do skryptu implementację funkcji skrótu napisaną w czystym Lua. Wybierz implementację dla Lua 5.2, korzystającą z biblioteki `bit32`, ponieważ interpreter nie obsługuje operatorów bitowych z Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Dzięki temu osoby czytające skrypt nie widzą kodu do drzwi. Zmodyfikowany klient nadal może pominąć sprawdzenie i otworzyć drzwi lokalnie, dlatego nic wartościowego nie powinno zależeć wyłącznie od weryfikacji po stronie klienta.

## Zasada 1. Ograniczanie zakresu [#rule-1-scope]

Każdy skrypt, który uzyska referencję do komponentu `CVR Lua ClientBehaviour` danego skryptu, może wywoływać jego funkcje globalne, odczytywać zmienne globalne, pobrać całą tablicę globalną przez `Globals`, a także trwale zatrzymać skrypt za pomocą `Crash` lub `Destroy` (zob. [Komponent skryptu Lua](/lua/api/lua-behaviour/)). Żadna z tych operacji nie sprawdza, do kogo należy zawartość zawierająca skrypt wywołujący. Dotyczy to więc także skryptów w avatarach, propach i światach innych graczy, ponieważ wyszukiwanie komponentów działa na każdym obiekcie dostępnym dla skryptu. Wszystko, co ma pozostać wewnątrz danego skryptu, wymaga deklaracji `local`.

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

Każdej funkcji i zmiennej nadawaj najmniejszy potrzebny zakres oraz sprawdzaj typ i zakres wartości każdego argumentu przekazywanego do funkcji globalnej. Ponieważ inny skrypt może zatrzymać dany skrypt, projektuj działanie w taki sposób, aby po zatrzymaniu skryptu obiekty pozostały w bezpiecznym stanie, na przykład drzwi nadal były zamknięte.
