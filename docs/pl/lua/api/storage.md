---
title: "Storage"
description: "Globalny obiekt Storage udostępnia publiczny magazyn danych JSON i zaszyfrowany magazyn prywatny dla każdego elementu zawartości na komputerze lokalnego gracza oraz dostęp do odczytu publicznych magazynów innych elementów zawartości."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage` pozwala skryptowi zachować dane pomiędzy sesjami, np. ustawienia, najlepszy wynik lub postępy w świecie. `Storage.Public` i `Storage.Private` to magazyny klucz-wartość zapisywane na komputerze lokalnego gracza dla danego avatara, propa lub świata. Zapisywać w nich może tylko właściciel zawartości. Gra samodzielnie zapisuje zmiany na dysku, więc metoda `Save()` nie jest potrzebna i nie istnieje.

## Działanie magazynów danych [#how-storage-works]

Komputer każdego gracza przechowuje własne pliki, a dane nie są udostępniane w sieci. Magazyn należy do lokalnego użytkownika i jednego identyfikatora zasobu, więc każdy gracz ma własną kopię danych zawartości. Ma to znaczenie w przypadku avatarów i propów z wyłączonym przełącznikiem ograniczającym uruchamianie skryptu do właściciela. Skrypt na avatarze innego gracza odczytuje plik lokalnego gracza dla tego avatara, a nie plik gracza, który z niego korzysta.

Pliki znajdują się w katalogu danych gry, w systemie Windows jest to `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`, w podkatalogu `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Publiczny magazyn to plik `public.json`, a prywatny to `private.dat`. W skrypcie pełną ścieżkę można uzyskać przez `Storage.Public.Path`.

| Typ zawartości | Limit miejsca na magazyn |
| --- | --- |
| Avatar | 100 KiB (102400 bajtów) |
| Prop | 100 KiB (102400 bajtów) |
| Świat | 4 MiB (4194304 bajty) |

Do limitu wliczają się wyłącznie dane skryptu. Nagłówki i narzut szyfrowania nie zajmują miejsca w ramach limitu.

### Zapis na dysku [#saving]

Zmiany pozostają w pamięci, dopóki gra nie zapisze ich na dysku. Gra sprawdza obecność zmian co 5 sekund, a zmieniony magazyn zapisuje najwyżej raz na 30 sekund. Zapis następuje również po zakończeniu działania ostatniego skryptu korzystającego z magazynu (usunięciu propa, zwolnieniu avatara lub świata z pamięci) oraz przy zamykaniu gry. W razie awarii gry zmiany od ostatniego zapisu przepadają.

### Uprawnienia dostępu [#who-can-do-what]

| Operacja | Warunek dostępu |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` w `Storage.Public` | Zawsze. |
| `Set*` i `Clear()` w dowolnym z magazynów | Lokalny gracz jest właścicielem zawartości. Dotyczy to każdego skryptu świata oraz własnego avatara i propa lokalnego gracza. |
| Każda operacja na `Storage.Private`, także odczyt | Ten sam warunek, wyłącznie dla właściciela. W avatarze lub propie innego gracza już sam odczyt `Storage.Private` powoduje błąd. |
| `Storage.GetPublicStorage(...)` | Zawsze. |

Przy włączonym przełączniku ograniczającym uruchamianie skryptów avatara lub propa do właściciela tylko on wykonuje te skrypty, więc ograniczenia mają znaczenie dopiero po wyłączeniu przełącznika. Jego działanie opisano na stronie [Kontekst i uprawnienia](./context-and-permissions).

## Globalny obiekt Storage [#storage-global]

| Składowa | Opis |
| --- | --- |
| `Storage.Public` | [Publiczny magazyn danych](#public-bin). |
| `Storage.Private` | [Prywatny magazyn danych](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Publiczny magazyn danych tylko do odczytu](#read-only-public-bin) innego elementu zawartości. |

## Składowe magazynów [#bin-members]

Oba magazyny mają takie same składowe.

### Właściwości [#properties]

| Nazwa | Typ | Opis |
| --- | --- | --- |
| `HasData` | `bool` | Określa, czy plik został znaleziony i wczytany. |
| `SizeAllowed` | `int` | Limit miejsca w magazynie w bajtach (zob. tabelę powyżej). |
| `CurrentSize` | `int` | Rozmiar danych magazynu z ostatniego zapisu gry. Dla magazynu publicznego gra ustawia tę wartość także podczas wczytywania pliku, a dla prywatnego wynosi ona `0` do pierwszego zapisu. Wywołanie `Set*` jej nie zmienia. |
| `Path` | `string` | Pełna ścieżka pliku. |
| `IsEncrypted` | `bool` | `true` dla magazynu prywatnego, `false` dla publicznego. |

### Metody [#methods]

| Nazwa | Opis |
| --- | --- |
| `GetBoolean(string key) : bool?` | Wartość logiczna lub `nil`, jeśli brak wartości. |
| `GetNumber(string key) : number?` | Liczba lub `nil`, jeśli brak wartości. |
| `GetString(string key) : string?` | Ciąg znaków lub `nil`, jeśli brak wartości. |
| `GetTable(string key) : table?` | Tablica lub `nil`, jeśli brak wartości. |
| `HasValue(string key) : bool` | Sprawdza obecność klucza. |
| `SetBoolean(string key, bool? value) : void` | Ustawia wartość logiczną lub usuwa klucz po przekazaniu `nil`. |
| `SetNumber(string key, number? value) : void` | Ustawia liczbę lub usuwa klucz po przekazaniu `nil`. |
| `SetString(string key, string? value) : void` | Ustawia ciąg znaków lub usuwa klucz po przekazaniu `nil`. |
| `SetTable(string key, table? value) : void` | Zapisuje kopię tablicy lub usuwa klucz po przekazaniu `nil`. |
| `Clear() : void` | Usuwa wszystkie klucze. |

:::caution
`SetTable` pomija bez komunikatu każdą wartość w tablicy (również w tablicach zagnieżdżonych) inną niż `nil`, liczba, wartość logiczna, ciąg znaków lub tablica. Funkcje, korutyny i wartości typu userdata, takie jak wektory czy obiekty GameObject, nie są zapisywane. Zapisz więc składowe `x`, `y` i `z` jako liczby zamiast obiektu `Vector3`.

Jeśli tablica zawiera wpis o indeksie `1`, `SetTable` zachowuje jedynie część listową (`[1]`, `[2]` itd., aż do pierwszej luki) i odrzuca wszystkie pozostałe klucze tej tablicy, również nazwane. Ta sama zasada obowiązuje dla tablic zagnieżdżonych. Przechowuj listy i pola nazwane w osobnych tablicach, np. `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` zapisuje kopię tablicy, więc późniejsze zmiany w tablicy nie wpływają na zapisane dane. Po zmianie wywołaj ponownie `SetTable`.

## Publiczny magazyn danych [#public-bin]

`Storage.Public` ma postać niezaszyfrowanego pliku JSON. Nadaje się do przechowywania ustawień, które użytkownik może chcieć edytować ręcznie, oraz danych przeznaczonych do odczytu przez skrypty innych elementów zawartości.

## Prywatny magazyn danych [#private-bin]

`Storage.Private` ma postać zaszyfrowanego pliku binarnego. Służy do przechowywania stanu, np. wyników lub postępów, którego użytkownik nie powinien móc łatwo zmienić. Plik nadal znajduje się jednak na komputerze użytkownika, więc nie należy zakładać, że jest odporny na manipulacje (zob. [Bezpieczeństwo](../security#persistence)).

## Publiczny magazyn danych tylko do odczytu [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` otwiera publiczny magazyn innego zasobu do odczytu, np. aby prop mógł odczytać ustawienia zapisane przez świat dla tego samego gracza. Zwrócony magazyn udostępnia tylko `HasData`, `HasValue` i metody `Get*`. Jeśli plik nie istnieje, `HasData` ma wartość `false`. Ciąg znaków, który nie jest prawidłowym identyfikatorem GUID, powoduje błąd i zatrzymanie skryptu, dlatego nie przekazuj bezpośrednio danych wprowadzonych przez użytkownika.

Ponieważ `contentType` jest wartością typu `CVR.CVRContentType`, najpierw wczytaj moduł `CVR`:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Dostępne wartości to `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` i `CVR.CVRContentType.World`.

## Problemy z zapisem [#when-saving-goes-wrong]

W razie problemu z zapisem gra nie zgłasza błędu w skrypcie, lecz zapisuje komunikat w `Player.log`. Jeśli podczas próby zapisu rozmiar magazynu przekracza limit, gra pomija zapis, plik na dysku zachowuje poprzednią zawartość, a w logu pojawia się wpis rozpoczynający się od `Failed to save the persistence file`. Wartość `CurrentSize` zmienia się dopiero przy zapisie magazynu przez grę, więc nie odzwierciedla na bieżąco zmian. Po nieudanym zapisie zachowuje ostatni prawidłowy rozmiar, a gra nie ponawia próby, dopóki nie zmieni się magazyn. Ogranicz rozmiary rosnących list samodzielnie, np. ustalając maksymalną liczbę wpisów.

Jeśli podczas wczytywania zawartości nie da się odczytać pliku, gra tworzy pusty magazyn, zachowuje obok uszkodzony plik z dopiskiem `.broken.load` w nazwie i zapisuje w logu `Failed to load the persistence file ... The file has been Reset...`. Skrypt odczytuje wówczas `HasData` jako `false`, podobnie jak przy pierwszym uruchomieniu.

## Testowanie [#testing]

Aby ponownie przetestować pierwsze uruchomienie, usuń katalog zasobu w `Persistence`, gdy zawartość nie jest wczytana, np. po zamknięciu gry. W przeciwnym razie przy zwalnianiu zawartości z pamięci gra zapisze z powrotem wszelkie niezapisane zmiany. Najszybszym sposobem sprawdzenia danych zapisanych przez skrypt jest otwarcie `public.json` w edytorze tekstu.

Kompletny skrypt zawiera [przykład trwałego zapisu lokalnego](../examples/persistence).
