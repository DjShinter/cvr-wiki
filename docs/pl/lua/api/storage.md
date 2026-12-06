---
title: "Storage"
description: "Globalny obiekt Storage udostępnia dla każdego zasobu publiczny magazyn danych w formacie JSON i zaszyfrowany magazyn prywatny. Gra przechowuje oba na komputerze lokalnego gracza, a skrypty mogą też odczytywać publiczne magazyny innych zasobów."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` pozwala skryptowi zachować dane między sesjami. Magazyny `Storage.Public` i `Storage.Private` przechowują na komputerze lokalnego gracza wartości przypisane do kluczy dla danego avatara, propa lub świata. Dane w tych magazynach może zapisywać tylko właściciel zawartości. Gra sama zapisuje zmiany na dysku, więc API nie udostępnia metody `Save()`.

## Zasady przechowywania danych [#how-storage-works]

Każdy klient gry przechowuje własne pliki, a magazyn danych jest przypisany do lokalnego użytkownika i jednego identyfikatora zasobu. Każdy gracz ma dzięki temu osobną kopię danych danego zasobu. Jeśli skrypt działa na avatarze innego gracza, odczytuje dane tego avatara z pliku lokalnego gracza.

W folderze trwałych danych gry pliki trafiają pod ścieżkę `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Gra przechowuje publiczny magazyn danych w pliku `public.json`, a prywatny w `private.dat`.

| Zawartość | Limit miejsca na magazyn |
| --- | --- |
| Avatar | 100 KiB (102400 bajtów) |
| Prop | 100 KiB (102400 bajtów) |
| Świat | 4 MiB (4194304 bajty) |

Limit obejmuje same dane, bez nagłówków i narzutu szyfrowania.

### Zapis na dysku [#saving]

Zmiany pozostają w pamięci do chwili zapisu na dysku. Gra co 5 sekund sprawdza, czy są zmiany do zapisania, a zmodyfikowany magazyn zapisuje najwyżej raz na 30 sekund. Zapis następuje również po zakończeniu działania ostatniego skryptu korzystającego z magazynu oraz przy zamykaniu gry.

### Uprawnienia dostępu [#who-can-do-what]

| Operacja | Warunek dostępu |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Zawsze. |
| `Set*`, `Clear()` | Właścicielem skryptu jest lokalny gracz. Dotyczy to dowolnego skryptu świata oraz skryptów avatara lub propa należących do lokalnego gracza. |
| `Storage.Private` | Obowiązuje warunek taki jak przy zapisie, dlatego próba odczytu prywatnego magazynu ze skryptu avatara lub propa innego gracza kończy się wyjątkiem. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Magazyn danych i skrypt należą do tego samego elementu zawartości. |

## Globalny obiekt Storage [#storage-global]

| Składowa | Opis |
| --- | --- |
| `Storage.Public` | [Publiczny magazyn danych](#public-bin). |
| `Storage.Private` | [Prywatny magazyn danych](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Publiczny magazyn danych innego zasobu z dostępem tylko do odczytu](#read-only-public-bin). |

## Składowe magazynów [#bin-members]

Oba magazyny udostępniają ten sam zestaw składowych.

### Właściwości [#properties]

| Nazwa | Typ | Opis |
| --- | --- | --- |
| `HasData` | `bool` | Wskazuje, czy gra znalazła i wczytała plik. |
| `SizeAllowed` | `int` | Limit miejsca w magazynie, wyrażony w bajtach zgodnie z tabelą powyżej. |
| `CurrentSize` | `int` | Liczba bajtów zajętych przez dane w magazynie. |
| `Path` | `string` | Pełna ścieżka pliku magazynu. |
| `IsEncrypted` | `bool` | Wartość `true` oznacza magazyn prywatny, a `false` publiczny. |

### Metody [#methods]

| Nazwa | Opis |
| --- | --- |
| `GetBoolean(string key) : bool?` | Zwraca wartość logiczną lub `nil`, jeśli klucz nie istnieje. |
| `GetNumber(string key) : number?` | Zwraca liczbę lub `nil`, jeśli klucz nie istnieje. |
| `GetString(string key) : string?` | Zwraca ciąg znaków lub `nil`, jeśli klucz nie istnieje. |
| `GetTable(string key) : table?` | Zwraca tablicę Lua lub `nil`, jeśli klucz nie istnieje. |
| `HasValue(string key) : bool` | Sprawdza obecność klucza w magazynie. |
| `SetBoolean(string key, bool? value) : void` | Zapisuje wartość logiczną pod kluczem, a po przekazaniu `nil` usuwa klucz. |
| `SetNumber(string key, number? value) : void` | Zapisuje liczbę pod kluczem, a po przekazaniu `nil` usuwa klucz. |
| `SetString(string key, string? value) : void` | Zapisuje ciąg znaków pod kluczem, a po przekazaniu `nil` usuwa klucz. |
| `SetTable(string key, table? value) : void` | Zapisuje tablicę Lua pod kluczem, a po przekazaniu `nil` usuwa klucz. |
| `Clear() : void` | Usuwa wszystkie klucze z magazynu. |

:::caution
`SetTable` zachowuje w tablicy i w tablicach zagnieżdżonych wyłącznie `nil`, liczby, wartości logiczne, ciągi znaków i tablice. Pozostałe wartości, w tym funkcje, korutyny i dane typu userdata, pomija bez komunikatu.
:::

## Publiczny magazyn danych [#public-bin]

Gra zapisuje `Storage.Public` w niezaszyfrowanym pliku JSON. Ten magazyn nadaje się na ustawienia, które użytkownik może chcieć zmienić ręcznie, oraz na dane przeznaczone do odczytu przez skrypty innych elementów zawartości.

## Prywatny magazyn danych [#private-bin]

Gra zapisuje `Storage.Private` w zaszyfrowanym pliku binarnym. Magazyn jest przeznaczony na dane o stanie gry, takie jak wyniki i postępy, które użytkownikowi powinno być trudniej zmienić. Plik znajduje się jednak na komputerze użytkownika, więc szyfrowanie nie gwarantuje, że dane pozostaną nienaruszone (zob. [Bezpieczeństwo](../security#persistence)).

## Publiczny magazyn danych tylko do odczytu [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` otwiera publiczny magazyn danych innego zasobu w trybie tylko do odczytu. Zwrócony obiekt udostępnia wyłącznie `HasData`, `HasValue` i metody `Get*`. Gdy plik nie istnieje, `HasData` ma wartość `false`, natomiast nieprawidłowy identyfikator GUID przekazany jako ciąg znaków powoduje błąd.

Ponieważ `contentType` jest wartością typu `CVR.CVRContentType`, najpierw wczytaj moduł `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Typ zawartości można wskazać jedną z wartości `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` lub `CVR.CVRContentType.World`.

Kompletny skrypt znajduje się w [przykładzie trwałego zapisu lokalnego](../examples/persistence).
