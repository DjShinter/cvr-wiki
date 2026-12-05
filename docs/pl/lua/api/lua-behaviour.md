---
title: "Lua Behaviour"
description: "Składowe globalnego obiektu Script (CVRLuaClientBehaviour) służą do identyfikacji i zatrzymywania skryptu oraz odczytu elementów globalnych i wywoływania funkcji globalnych innego skryptu."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Globalny obiekt `Script` to działający komponent `CVRLuaClientBehaviour`. Za jego pomocą możesz zatrzymać skrypt (`Crash`, `Destroy`) i sprawdzić, gdzie działa (`GetPath`, `GetOwnerID`, `GetObjectID`). Jeśli masz odwołanie do innego skryptu, możesz też odczytać jego elementy globalne i wywołać jego funkcje globalne.

## Jak uzyskać dostęp do komponentu

`Script` wskazuje komponent twojego skryptu. Żeby dostać się do innego skryptu, powiąż jego komponent `CVRLuaClientBehaviour` w `BoundObjects` albo wyszukaj go przez `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` na obiekcie GameObject, do którego masz dostęp. W obu przypadkach masz dostęp do tych samych składowych.

Komponent ma też standardowe składowe komponentów Unity. Są to `gameObject`, `transform`, `name`, `tag`, `enabled` (zapis tylko dla komponentów w obrębie zawartości twojego skryptu), `isActiveAndEnabled`, `CompareTag` oraz rodzina metod `GetComponent*`.

## Właściwości

| Nazwa | Opis |
| --- | --- |
| `Hash : string` | Skrót SHA-512 tekstu skryptu zakodowany w Base64. |
| `HashBytes : byte[]` | Ten sam skrót w postaci bajtów. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nazwa zasobu skryptu. |
| `PathArray : string[]` | Elementy ścieżki do komponentu w hierarchii. |
| `IsScriptInitialized : bool` | Czy inicjalizacja skryptu dobiegła końca. |
| `Globals : Table` | Tablica elementów globalnych skryptu. |

## Metody

| Metoda | Opis |
| --- | --- |
| `Crash(string message) : void` | Zapisuje `message` w logu jako błąd, wyświetla okno z komunikatem o błędzie, wyłącza komponent i zwalnia interpreter. Komponent zostaje na obiekcie GameObject. |
| `Destroy(string message) : void` | Działa jak `Crash`, po czym niszczy komponent. |
| `GetPath() : string` | Zwraca `/`, a po nim elementy `PathArray` oddzielone przez `/`. |
| `GetOwnerID() : string` | Identyfikator gracza używającego awatara lub gracza, który przywołał rekwizyt. Dla światów zwraca `"SYSTEM"`. |
| `GetObjectID() : string` | Identyfikator zasobu awatara, rekwizytu lub świata, do którego należy skrypt. |
| `CallGlobalFunction(string name, ...) : value` | Wywołuje funkcję globalną `name` z dowolną liczbą argumentów i zwraca jej wynik. Dla nazw funkcji obsługi zdarzeń (`Start`, `Update`, `OnTriggerEnter` itd.) zgłasza błąd. |
| `GetGlobalBoolean(string name) : bool?` | Wartość elementu globalnego jako wartość logiczna lub `nil`, jeśli skrypt nie działa. |
| `GetGlobalNumber(string name) : number?` | Wartość elementu globalnego jako liczba. |
| `GetGlobalString(string name) : string?` | Wartość elementu globalnego jako ciąg znaków. |
| `GetGlobalTable(string name) : table?` | Tablica elementu globalnego, tylko do odczytu. |

W ten sposób udostępniasz tylko elementy globalne. Żeby zachować szczegóły implementacji wewnątrz skryptu, deklaruj funkcje i zmienne jako `local`. Inny skrypt nie może ich wtedy wywołać ani odczytać (zobacz [Bezpieczeństwo](../security#rule-1-scope)).

## Przykład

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
