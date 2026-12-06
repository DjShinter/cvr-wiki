---
title: "Komponent skryptu Lua"
description: "Składowe globalnego obiektu Script (CVRLuaClientBehaviour) do identyfikowania, zatrzymywania i usuwania skryptu oraz odczytywania zmiennych i wywoływania funkcji globalnych innych skryptów."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Globalny obiekt `Script` to działający komponent `CVRLuaClientBehaviour`, którego metody pozwalają zatrzymać skrypt (`Crash`, `Destroy`) lub ustalić, gdzie działa (`GetPath`, `GetOwnerID`, `GetObjectID`). Odwołanie do komponentu innego skryptu pozwala również odczytywać jego zmienne globalne i wywoływać funkcje globalne.

## Dostęp do komponentu skryptu [#getting-a-behaviour]

`Script` wskazuje komponent bieżącego skryptu. Aby uzyskać dostęp do innego skryptu, powiąż jego komponent `CVRLuaClientBehaviour` w `BoundObjects` albo wyszukaj go metodą `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` na obiekcie GameObject dostępnym dla skryptu. Oba sposoby udostępniają te same składowe.

Komponent udostępnia również typowe składowe Unity, w tym `gameObject`, `transform`, `name`, `tag`, `enabled` (zapis możliwy tylko dla komponentów skryptów w obrębie zawartości, do której należy bieżący skrypt), `isActiveAndEnabled`, `CompareTag` oraz rodzinę metod `GetComponent*`.

## Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `Hash : string` | Skrót SHA-512 obliczony z tekstu skryptu i zapisany w formacie Base64. |
| `HashBytes : byte[]` | Ten sam skrót zapisany jako tablica bajtów. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nazwa zasobu skryptu. |
| `PathArray : string[]` | Poszczególne segmenty ścieżki do komponentu w hierarchii. |
| `IsScriptInitialized : bool` | Informacja o tym, czy skrypt zakończył inicjalizację. |
| `Globals : Table` | Tablica z elementami globalnymi skryptu. |

## Metody [#methods]

| Metoda | Opis |
| --- | --- |
| `Crash(string message) : void` | Zapisuje `message` w logu jako błąd, wyświetla okno z komunikatem o błędzie, a następnie wyłącza komponent i zwalnia interpreter. Wyłączony komponent pozostaje na obiekcie GameObject. |
| `Destroy(string message) : void` | Wykonuje te same czynności co `Crash`, a na końcu niszczy komponent. |
| `GetPath() : string` | Zwraca ścieżkę, która zaczyna się od `/` i zawiera segmenty z `PathArray` rozdzielone znakiem `/`. |
| `GetOwnerID() : string` | Zwraca identyfikator użytkownika, który korzysta z avatara lub przywołał propa. Dla świata zwraca `"SYSTEM"`. |
| `GetObjectID() : string` | Zwraca identyfikator zasobu avatara, propa lub świata, do którego należy skrypt. |
| `CallGlobalFunction(string name, ...) : value` | Wywołuje funkcję globalną o nazwie `name` z dowolną liczbą argumentów i zwraca jej wynik. Gdy nazwa należy do funkcji obsługi zdarzenia (np. `Start`, `Update` lub `OnTriggerEnter`), wywołanie kończy się błędem. |
| `GetGlobalBoolean(string name) : bool?` | Zwraca wartość logiczną zmiennej globalnej albo `nil`, jeśli skrypt nie działa. |
| `GetGlobalNumber(string name) : number?` | Zwraca wartość zmiennej globalnej w postaci liczby. |
| `GetGlobalString(string name) : string?` | Zwraca wartość zmiennej globalnej w postaci ciągu znaków. |
| `GetGlobalTable(string name) : table?` | Zwraca tablicę zapisaną w zmiennej globalnej w trybie tylko do odczytu. |

W ten sposób dostępne są wyłącznie elementy globalne. Podstawowym sposobem ograniczania dostępu do wnętrza skryptu jest deklarowanie funkcji i zmiennych jako `local`, dzięki czemu inne skrypty nie mogą tych funkcji wywołać ani odczytać tych zmiennych. Szczegóły opisano na stronie [Bezpieczeństwo](../security#rule-1-scope).

## Przykład [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
