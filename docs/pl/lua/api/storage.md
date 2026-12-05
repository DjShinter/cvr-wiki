---
title: "Storage"
description: "Globalny obiekt Storage udostępnia publiczny magazyn danych w formacie JSON i zaszyfrowany magazyn prywatny dla każdego zasobu, przechowywane na komputerze lokalnego gracza. Pozwala też odczytywać publiczne magazyny innych zasobów."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Dzięki `Storage` skrypt może zachować dane między sesjami. `Storage.Public` i `Storage.Private` przechowują na komputerze lokalnego gracza pary klucz i wartość przypisane do danego awatara, rekwizytu lub świata. Zapisywać do nich może tylko właściciel zawartości. Gra sama zapisuje zmiany na dysku, więc API nie udostępnia metody `Save()`.

## Jak działa przechowywanie danych

Każdy klient gry ma własne pliki. Magazyn jest przypisany do lokalnego użytkownika i jednego identyfikatora zasobu, więc każdy gracz ma własną kopię twoich danych. Pamiętaj o tym przy awatarach. Skrypt na cudzym awatarze odczytuje plik przypisany do tego awatara na koncie lokalnego gracza, niezależnie od tego, kto używa awatara.

Pliki znajdziesz w folderze trwałych danych gry pod ścieżką `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Publiczny magazyn danych znajduje się w `public.json`, a prywatny w `private.dat`.

| Zawartość | Limit rozmiaru na magazyn |
| --- | --- |
| Awatar | 100 KiB (102400 bajtów) |
| Rekwizyt | 100 KiB (102400 bajtów) |
| Świat | 4 MiB (4194304 bajty) |

Do limitu wliczają się tylko twoje dane. Nagłówki i dodatkowe dane związane z szyfrowaniem nie zajmują miejsca w ramach tego limitu.

### Zapis

Zmiany pozostają w pamięci do czasu, aż gra zapisze je na dysku. Gra co 5 sekund sprawdza, czy coś czeka na zapis, i zapisuje zmieniony magazyn najwyżej raz na 30 sekund. Zapisuje go także po zakończeniu działania ostatniego skryptu korzystającego z tego magazynu oraz przy zamykaniu gry.

### Uprawnienia

| Operacja | Kiedy jest dozwolona |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Zawsze. |
| `Set*`, `Clear()` | Właścicielem skryptu jest lokalny gracz (dowolny skrypt świata, skrypt własnego awatara lub własnego rekwizytu). |
| `Storage.Private` | Obowiązuje ta sama reguła co przy zapisie. Próba odczytu prywatnego magazynu ze skryptu cudzego awatara lub rekwizytu zgłasza wyjątek. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Obiekt magazynu należy do tej samej zawartości co skrypt. |

## Globalny obiekt Storage

| Składowa | Opis |
| --- | --- |
| `Storage.Public` | [Publiczny magazyn danych](#public-bin). |
| `Storage.Private` | [Prywatny magazyn danych](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Publiczny magazyn danych innego zasobu, tylko do odczytu](#read-only-public-bin). |

## Składowe magazynu

Oba magazyny mają te same składowe.

### Właściwości

| Nazwa | Typ | Opis |
| --- | --- | --- |
| `HasData` | `bool` | Czy znaleziono i wczytano plik. |
| `SizeAllowed` | `int` | Limit rozmiaru magazynu w bajtach (zobacz tabelę wyżej). |
| `CurrentSize` | `int` | Liczba zajętych bajtów. |
| `Path` | `string` | Pełna ścieżka do pliku. |
| `IsEncrypted` | `bool` | `true` dla prywatnego magazynu, `false` dla publicznego. |

### Metody

| Nazwa | Opis |
| --- | --- |
| `GetBoolean(string key) : bool?` | Wartość logiczna lub `nil`, jeśli jej brakuje. |
| `GetNumber(string key) : number?` | Wartość liczbowa lub `nil`, jeśli jej brakuje. |
| `GetString(string key) : string?` | Wartość jako ciąg znaków lub `nil`, jeśli jej brakuje. |
| `GetTable(string key) : table?` | Wartość jako tabela lub `nil`, jeśli jej brakuje. |
| `HasValue(string key) : bool` | Czy klucz istnieje. |
| `SetBoolean(string key, bool? value) : void` | Ustawia wartość logiczną. Jeśli podasz `nil`, usuwa klucz. |
| `SetNumber(string key, number? value) : void` | Ustawia wartość liczbową. Jeśli podasz `nil`, usuwa klucz. |
| `SetString(string key, string? value) : void` | Ustawia ciąg znaków. Jeśli podasz `nil`, usuwa klucz. |
| `SetTable(string key, table? value) : void` | Ustawia tabelę. Jeśli podasz `nil`, usuwa klucz. |
| `Clear() : void` | Usuwa wszystkie klucze. |

:::caution
`SetTable` bez zgłaszania błędu pomija w tabeli i jej zagnieżdżonych tabelach wszystkie wartości poza `nil`, liczbami, wartościami logicznymi, ciągami znaków i tabelami. Funkcje, korutyny i dane typu userdata nie są zapisywane.
:::

## Publiczny magazyn danych

`Storage.Public` jest zapisywany jako niezaszyfrowany plik JSON. Użyj go na ustawienia, które użytkownik może chcieć edytować ręcznie, oraz dane, które chcesz udostępnić skryptom innej zawartości.

## Prywatny magazyn danych

`Storage.Private` jest zapisywany jako zaszyfrowany plik binarny. Nadaje się na wyniki i postępy, których użytkownik nie powinien móc łatwo zmienić. Plik nadal znajduje się na komputerze użytkownika, więc jego zawartość może zostać zmodyfikowana (zobacz [Bezpieczeństwo](../security#persistence)).

## Publiczny magazyn danych tylko do odczytu

`Storage.GetPublicStorage(contentType, assetGuid)` otwiera publiczny magazyn innego zasobu do odczytu. Zwrócony magazyn udostępnia tylko `HasData`, `HasValue` i metody `Get*`. Jeśli plik nie istnieje, `HasData` ma wartość `false`. Nieprawidłowy ciąg znaków GUID powoduje błąd.

Argument `contentType` jest wartością typu `CVR.CVRContentType`, więc najpierw wczytaj moduł `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Dostępne wartości to `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` i `CVR.CVRContentType.World`.

Pełny skrypt znajdziesz w [przykładzie trwałego zapisu lokalnego](../examples/persistence).
