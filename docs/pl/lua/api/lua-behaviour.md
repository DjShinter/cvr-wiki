---
title: "Komponent skryptu Lua"
description: "Składowe elementu globalnego Script (CVRLuaClientBehaviour), identyfikacja i zatrzymywanie skryptu oraz odczytywanie elementów globalnych innego skryptu i wywoływanie jego funkcji globalnych."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Element globalny `Script` to działający komponent `CVR Lua ClientBehaviour`. Umożliwia zatrzymanie skryptu (`Crash`, `Destroy`), ustalenie miejsca jego działania (`GetPath`, `GetOwnerID`, `GetObjectID`) oraz odczyt elementów globalnych innego skryptu i wywoływanie jego funkcji globalnych, jeśli dostępna jest referencja do jego komponentu. Ta ostatnia możliwość pozwala skryptom komunikować się ze sobą, ponieważ Lua nie ma własnego mechanizmu przesyłania wiadomości.

## Dostęp do komponentu skryptu [#getting-a-behaviour]

`Script` wskazuje komponent bieżącego skryptu. Aby uzyskać dostęp do innego skryptu, przypisz jego komponent `CVR Lua ClientBehaviour` na liście [Bound Objects](./globals#bound-objects) (przyciskiem C wybierz komponent zamiast obiektu GameObject) lub odszukaj go za pomocą `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` na obiekcie GameObject. Oba sposoby dają dostęp do tych samych składowych.

Oprócz składowych opisanych poniżej komponent skryptu udostępnia standardowe składowe komponentów Unity, czyli `gameObject`, `transform`, `name`, `tag`, `enabled` (można ustawiać tylko w komponentach skryptów należących do tej samej zawartości), `isActiveAndEnabled`, `CompareTag` i rodzinę metod `GetComponent`.

## Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `Hash : string` | Skrót SHA-512 tekstu skryptu zakodowany w formacie Base64. |
| `HashBytes : byte[]` | Ten sam skrót w postaci tablicy bajtów. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nazwa zasobu skryptu wyświetlana w konsoli Lua. |
| `PathArray : string[]` | Nazwy obiektów GameObject w hierarchii, od obiektu bezpośrednio pod obiektem najwyższego poziomu sceny do obiektu z komponentem skryptu. Tablica pomija sam obiekt najwyższego poziomu. Ścieżka propa zaczyna się od jego obiektu głównego (z komponentem `CVR Spawnable`). Ścieżka avatara zaczyna się od obiektów gry nadrzędnych względem obiektu głównego avatara (`[PlayerAvatar]` u innych graczy), po których występuje obiekt główny avatara. Gdy komponent znajduje się na obiekcie najwyższego poziomu, tablica zawiera tylko nazwę tego obiektu GameObject. |
| `IsScriptInitialized : bool` | Informacja, czy skrypt zakończył wczytywanie. |
| `Globals : Table` | Tablica elementów globalnych skryptu. |

## Metody [#methods]

| Metoda | Opis |
| --- | --- |
| `Crash(string message) : void` | Zapisuje `message` w logu jako błąd i zatrzymuje skrypt. Gra wyłącza komponent i przestaje wywoływać jego funkcje obsługi zdarzeń. Komponent pozostaje na obiekcie GameObject. Gracze nie widzą komunikatu, a błąd trafia do logu i konsoli Lua. |
| `Destroy(string message) : void` | Działa jak `Crash`, po czym usuwa komponent. |
| `GetPath() : string` | Zwraca ścieżkę zaczynającą się od `/`, z elementami `PathArray` połączonymi znakiem `/`. |
| `GetOwnerID() : string` | Identyfikator użytkownika korzystającego z avatara lub gracza, który przywołał propa. Dla światów zwraca `"SYSTEM"`. |
| `GetObjectID() : string` | Identyfikator zasobu avatara, propa lub świata, do którego należy skrypt. |
| `CallGlobalFunction(string name, ...) : value` | Wywołuje funkcję globalną `name` danego skryptu z dowolną liczbą argumentów i zwraca jej wynik. Szczegóły poniżej. |
| `GetGlobalBoolean(string name) : bool?` | Wartość elementu globalnego jako wartość logiczna lub `nil`, jeśli skrypt nie działa. |
| `GetGlobalNumber(string name) : number?` | Wartość elementu globalnego jako liczba lub `nil`, jeśli skrypt nie działa. |
| `GetGlobalString(string name) : string?` | Wartość elementu globalnego jako ciąg znaków lub `nil`, jeśli skrypt nie działa. |
| `GetGlobalTable(string name) : table?` | Tablica zapisana w elemencie globalnym, dostępna tylko do odczytu, lub `nil`, jeśli skrypt nie działa. |

Metody `Crash` i `Destroy` przydają się, gdy skrypt stwierdzi, że nie może wykonać swojego zadania, na przykład z powodu braku obiektu na liście Bound Objects lub działania w niewłaściwym typie zawartości. Bez podania komunikatu `Crash` zapisuje w logu `The Lua Script called the Crash(msg) function.`, a `Destroy` zapisuje `The Lua Script called the $Destroy`. Zatrzymany skrypt pozostaje nieaktywny do ponownego wczytania zawartości.

## Wywoływanie funkcji innego skryptu [#calling-another-script]

`CallGlobalFunction` natychmiast uruchamia funkcję w innym skrypcie i zwraca jej wynik. Oba skrypty działają na tym samym kliencie. Żadne dane nie trafiają do innych graczy. Obowiązują następujące zasady.

| Sytuacja | Zachowanie |
| --- | --- |
| Drugi skrypt nie ma funkcji globalnej o podanej nazwie | Żadna funkcja się nie wykonuje, a wynikiem jest `nil`. |
| Drugi skrypt został zatrzymany | Żadna funkcja się nie wykonuje, a wynikiem jest `nil`. |
| Funkcja zgłasza błąd lub działa dłużej niż 1 sekundę | Drugi skrypt zatrzymuje się tak samo jak po błędzie we własnej funkcji obsługi zdarzenia. Skrypt wywołujący nadal działa i otrzymuje `nil`. |
| `name` jest nazwą jednej z funkcji obsługi zdarzeń drugiego skryptu (`Start`, `Update`, `OnTriggerEnter` itp.) | Gra odmawia wykonania wywołania i zatrzymuje drugi skrypt z błędem `... is a Game Event function, and can't be manually called!`. |

W ten sposób dostępne są wyłącznie elementy globalne. Inny skrypt nie może wywołać funkcji ani odczytać zmiennych zadeklarowanych jako `local`. Jest to główny sposób ochrony wewnętrznego stanu skryptu przed dostępem z zewnątrz. Każdy skrypt, który uzyska referencję do komponentu, także skrypt innego avatara, propa lub świata, może wywołać jego funkcje globalne, odczytać elementy globalne przez `Globals`, zatrzymać skrypt za pomocą `Crash` i usunąć komponent za pomocą `Destroy`. Żadne z tych wywołań nie jest ograniczone do zawartości, do której należy skrypt wywołujący. Sprawdzaj więc otrzymywane argumenty, a stan, który ma pozostać niedostępny do odczytu, przechowuj w zmiennych `local` (patrz [Bezpieczeństwo skryptów](../security#rule-1-scope)).

## Przykład [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

Przykład [Przesyłanie własnych zdarzeń do skryptu](../examples/sending-events-to-a-script) opisuje konfigurację krok po kroku.
