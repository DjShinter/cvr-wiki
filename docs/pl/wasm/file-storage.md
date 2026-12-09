---
title: Przechowywanie plików
description: Zapis plików świata w CVR między sesjami, ich format na dysku, limit miejsca zatwierdzany przez użytkownika i problemy w bieżącym buildzie gry.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Tylko skrypty światów mogą zapisywać dane, które pozostają na dysku między sesjami. Każdy świat ma osobny katalog `ChilloutVR/WorldData/{worldId}/LocalStorage/` w lokalnych danych aplikacji, a gra maskuje zawartość każdego pliku operacją XOR z losowym kluczem o długości 128 bajtów. Skrypt wskazuje plik po nazwie, z której gra wylicza skrót używany jako nazwa na dysku, więc mechanizm działa jak magazyn klucz-wartość. Limit miejsca wynika z uprawnień świata i domyślnie wynosi 4 MB, o ile wniosek nie przewiduje większej wartości.

## Wymagania dostępu do plików [#prerequisites]

Funkcje `FileStorage` udostępnia wyłącznie linker świata. W skryptach propów i avatarów każde wywołanie trafia do pustej implementacji, która zwraca wartość domyślną.

Dopóki użytkownik nie przyzna światu uprawnienia `FileStorageApiAllowed`, każde wywołanie zgłasza wyjątek `WasmAccessDeniedException` (komunikat „File Storage API is currently not permitted.”). Szczegóły opisano na stronie [Uprawnienia świata](world-permissions.md). Wszystkie zapisane dane muszą się zmieścić w zatwierdzonym limicie `FileStorageStorageLimit`.

W bieżącym buildzie gry utworzenie pliku wymaga również uprawnienia `FileStorageReadRawFiles`. Bez niego wyszukiwanie nazwy, pod którą nie ma jeszcze pliku, nie zwraca wyniku, przez co pierwsze wywołanie `WriteFile` dla tej nazwy zgłasza wyjątek `ArgumentNullException`. Szczegóły opisano w sekcji [Różnice między grą a edytorem](#differences-in-the-current-game-build).

## Wniosek o uprawnienia [#permission-request]

W aktualnym API dostarczanym z CCK `WasmScripting.FileStorage` pełni funkcję warstwy pośredniej i przekazuje wszystkie wywołania bezpośrednio do `FileStorageManager`. Ponieważ CCK nie udostępnia metod pomocniczych `CanUseFileStorage` ani `RequestUseFileStorage`, wywołaj `WorldPermissions.Request` z kodu skryptu. Uwzględnij we wniosku odczyt zwykłych plików, żeby skrypt mógł tworzyć pliki w bieżącym buildzie gry.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Wznów przerwaną operację w obsłudze zdarzenia `OnWorldPermissionsChanged`, gdy użytkownik udzieli zgody. Sprawdź obie flagi, ponieważ użytkownik może zezwolić na przechowywanie plików bez przyznawania prawa do odczytu zwykłych plików.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Zakres API [#api-surface]

Klasa `FileStorageBindings` (w CCK `WasmScripting.FileStorageBindings`) definiuje w module importu `CVR` jedenaście funkcji hosta, które udostępnia wyłącznie linker świata. Każda z nich sprawdza dostęp z parametrami `(Any, Any, Any)`, a następnie wywołuje `FileStorageManager.CheckAPIAccess`.

| API modułu WASM (`WasmScripting.FileStorage`) | Import z hosta | Zachowanie |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Odczytuje cały plik, a host przydziela miejsce na wynik w pamięci modułu WASM. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Zwraca wskazany zakres bajtów lub pusty wynik, jeśli zakres wykracza poza koniec pliku. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Zastępuje plik, o ile zapis mieści się w limicie miejsca. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | To przeciążenie służy do zapisu od podanego przesunięcia. W bieżącym buildzie gry dopisuje dane na końcu pliku (szczegóły poniżej). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Zmienia nazwę pliku w obrębie świata, a jeśli plik o nowej nazwie już istnieje, zgłasza wyjątek `IOException`. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Zwraca listę wszystkich nazw plików. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | W bieżącym buildzie gry zwraca liczbę bajtów zajmowanych przez plik na dysku, łącznie z nagłówkiem. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Podaje łączną liczbę bajtów zajętych przez pliki świata. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Podaje aktualny limit miejsca dla świata. |

Host i moduł WASM przekazują sobie nazwy plików w kodowaniu UTF-8 (`WasmBindingUtils.ReadString`).

## Układ plików na dysku [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` zapisuje pliki `.wasmdata` w poniższym formacie.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Dane trafiają najpierw do pliku tymczasowego `{hash}.part.wasmdata`. Po zakończeniu zapisu gra usuwa poprzedni plik `{hash}.wasmdata` i przenosi na jego miejsce plik tymczasowy. Do podmiany dochodzi nawet po wyjątku w trakcie zapisu, więc na dysku może pozostać krótszy plik.

Plik `index.wasmdata` wlicza się do limitu miejsca i limitu 1000 plików na tych samych zasadach co pozostałe pliki `.wasmdata`. W bieżącym buildzie gry wyszukiwanie w indeksie nigdy nie zwraca pliku. Nawet jeśli gra natrafi na pasujący wpis, kończy odczyt bez wyniku i przeszukuje katalog. Gdy znajdzie plik w katalogu, zapisuje w miejscu zakończenia odczytu kolejny wpis, który zajmuje (32 + długość nazwy) × 2 + 2 bajtów. W niewielkim indeksie zapis trafia na koniec pliku, przez co indeks rośnie. Jeśli indeks przekracza rozmiar bufora odczytu lub gra wcześniej natrafiła na pasujący wpis, nowy wpis może nadpisać istniejące bajty. W obu przypadkach indeks daje niewiarygodny obraz zawartości katalogu, a jego pełny rozmiar nadal wlicza się do limitu miejsca.

## Nazwy plików [#addressing]

Skrypt odwołuje się do plików za pomocą nazw logicznych, takich jak `"player_stats.bin"` czy `"session/last-run.json"`. Gra wylicza skrót z całej nazwy i zapisuje plik pod tym jednym skrótem, więc ukośnik nie tworzy podkatalogu. Aby grupować pliki w tej płaskiej przestrzeni nazw, oznacz grupę w samej nazwie pliku.

## Limit miejsca [#quota]

Domyślny limit podawany we wniosku wynosi 4 MB (`FileStorageStorageLimit = 4194304` w `WorldPermissions` i w deklaracjach API CCK). Limit świata wynosi 0, dopóki gra nie uwzględni zatwierdzonego wniosku. Użytkownik może zmienić limit w pierwszym oknie z prośbą o zgodę lub później w interfejsie CVR, który oferuje 46 wartości od 1 KB do 16 GB.

Jeśli `sum(file sizes) + bufferSize` przekracza `_maxSizeLimit`, metoda `FileStorageManager.CheckCanWrite` wykrywa to przy sprawdzaniu zawartości katalogu, blokuje zapis i zgłasza wyjątek. Do wyjątku dochodzi też przy próbie utworzenia pliku `.wasmdata`, gdy katalog zawiera już 1000 takich plików (limit `MaxFileLimit = 1000`). Aktualny limit zwraca `GetTotalCapacity()`, a rozmiar zajętego miejsca wraz z nagłówkami i indeksem podaje `GetTotalSize()`.

## Zwykłe pliki [#raw-files]

Druga flaga, `FileStorageReadRawFiles`, pozwala skryptowi świata odczytywać zwykłe pliki dodane do katalogu przez użytkownika. Służy do odczytu dużych pakietów zawartości, które użytkownik celowo umieszcza w katalogu, aby udostępnić je tylko do odczytu. Takie pliki nie wliczają się do limitu miejsca, lecz każdy zapis nadal mu podlega.

W bieżącym buildzie gry `GetFiles` uwzględnia wszystkie pliki w `LocalStorage/`, których nazwy nie kończą się na `.wasmdata`, nawet bez uprawnienia do odczytu zwykłych plików. Uprawnienie jest wymagane przy odczycie takiego pliku po nazwie. Gra traktuje te pliki jako `IsUserFile`, więc pomija je przy obliczaniu limitu i nie maskuje ich zawartości operacją XOR. Wywołanie `DeleteFile` lub `RenameFile` usuwa lub przenosi wskazany plik użytkownika.

## Różnice między grą a edytorem [#differences-in-the-current-game-build]

Gra (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów) nadal korzysta ze starszej wersji `FileStorageManager` niż CCK 4.0.3-Preview.2-WASM. W trybie testowym edytor używa wersji z CCK, więc zapis działający w Play Mode może się nie powieść w grze. Przy pisaniu skryptu kieruj się zachowaniem opisanym w kolumnie bieżącego buildu gry.

| Wywołanie | Bieżący build gry | CCK 4.0.3-Preview.2-WASM w edytorze |
| --- | --- | --- |
| `WriteFile(name, bytes)` lub `RenameFile` z nieużywaną nazwą docelową | Zgłasza wyjątek `ArgumentNullException`, jeśli świat nie ma uprawnienia `FileStorageReadRawFiles` | Tworzy plik |
| `WriteFile(name, bytes, offset)` dla nieistniejącego pliku | Zarówno z uprawnieniem do odczytu zwykłych plików, jak i bez niego zgłasza wyjątek (`ArgumentNullException` lub `FileNotFoundException`) | Tworzy plik |
| `ReadFile(name)` lub `GetFileSize(name)` dla nieistniejącego pliku | Zgłasza `ArgumentNullException` bez uprawnienia do odczytu zwykłych plików lub `FileNotFoundException` po jego przyznaniu | Zwraca odpowiednio pusty plik lub `0` |
| `DeleteFile(name)` dla nieistniejącego pliku | Zgłasza wyjątek `ArgumentNullException`, jeśli świat nie ma uprawnienia do odczytu zwykłych plików | Nie wykonuje operacji |
| `WriteFile(name, bytes, offset)`, gdy `offset` ma wartość większą od 0 | Bez względu na przesunięcie zachowuje dotychczasową zawartość pliku w całości i dopisuje `bytes` na końcu | Kopiuje pierwsze `offset` bajtów (w razie potrzeby dopełniając zerami poza końcem pliku), zapisuje `bytes` i zachowuje dalszą część pierwotnej zawartości |
| `ReadFile(name, offset, 0)`, gdy `offset` ma wartość większą od 0 | Zwraca pusty plik | Odczytuje od `offset` do końca pliku |
| `GetFileSize(name)` | Rozmiar pliku na dysku, łącznie ze 129 bajtami nagłówka i bajtami nazwy | Długość samych danych |
| `GetFiles()` | Uwzględnia wszystkie pliki o nazwach, które nie kończą się na `.wasmdata`, nawet bez uprawnienia do odczytu zwykłych plików | Uwzględnia pliki użytkownika tylko wtedy, gdy świat ma uprawnienie do odczytu zwykłych plików |
| `GetTotalSize()`, zanim inne wywołanie utworzy `LocalStorage/` | Zgłasza wyjątek `DirectoryNotFoundException` | Zwraca `0` |
| `DeleteFile` lub `RenameFile` dla zwykłego pliku użytkownika | Odpowiednio usuwa lub przenosi plik | Zgłasza wyjątek `UnauthorizedAccessException` |
| Ujemna wartość `offset` lub `length` | Pomija sprawdzanie wartości | Zgłasza wyjątek `ArgumentOutOfRangeException` |
| Nazwy zawierające znaki spoza ASCII | Zapisuje plik, którego później nie można odnaleźć, ponieważ mechanizm wyszukiwania porównuje zapisaną w nagłówku liczbę znaków z liczbą bajtów w UTF-8 | Obsługuje takie nazwy |
| `index.wasmdata` | Wyszukiwanie w indeksie nigdy nie zwraca pliku. Gdy gra znajdzie istniejący plik w katalogu, zapisuje kolejny wpis, który może powiększyć indeks lub nadpisać jego wcześniejsze dane | Edytor nie używa indeksu |

Dopóki gra korzysta ze starszej wersji kodu, uwzględniaj we wniosku `FileStorageReadRawFiles` razem z `FileStorageApiAllowed` i ogranicz nazwy plików do znaków ASCII. Sprawdź istnienie pliku przez `FileExists` przed wywołaniem `ReadFile`, `GetFileSize` lub `DeleteFile`. Jedno wywołanie `FileExists` wystarczy też do utworzenia katalogu potrzebnego metodzie `GetTotalSize`. Przed utworzeniem pliku sprawdź obie flagi. Przy zmianie fragmentu zapisz cały plik przez `WriteFile(name, bytes)`, pomijając przesunięcie. Aby dopisywać dane, utwórz plik przez `WriteFile(name, bytes)` i dopiero po jego utworzeniu użyj `WriteFile(name, bytes, GetFileSize(name))`, ponieważ w grze dowolne przesunięcie większe od 0 powoduje dopisanie danych na końcu pliku.

## Atomowość zapisu [#atomicity]

Pełny zapis korzysta z pliku tymczasowego. W bieżącym buildzie gra najpierw usuwa poprzedni plik, a następnie przenosi plik tymczasowy na jego miejsce, nawet jeśli podczas zapisu wystąpił błąd. Jeśli utrata zapisu ma znaczenie, zachowaj drugą kopię lub dodaj do danych bajt oznaczający wersję. Zapisy częściowe również nie są atomowe.

## Bezpieczeństwo [#security]

Ten mechanizm nie zapewnia ochrony kryptograficznej. Operacja XOR z kluczem zapisanym w znanym miejscu pliku jedynie maskuje dane, więc może je odczytać każdy, kto ma dostęp do systemu plików. Zapisuj w ten sposób zwykły stan skryptu i pomijaj dane logowania, tokeny oraz inne informacje poufne.

Ponieważ zapisane dane należą do katalogu `{worldId}`, każdy świat ma własny limit miejsca i własną przestrzeń nazw.

## Formaty danych binarnych [#working-with-binary-data]

Pliki zawierają ciągi bajtów bez informacji o typie, więc format serializacji można dobrać do zapisywanych danych.

| Dane | Format |
|------|--------|
| Niewielki zestaw danych o określonej strukturze | JSON (w .NET przez `System.Text.Json`). |
| Dane o stałym formacie binarnym | `BinaryWriter` / `BinaryReader` lub `MemoryMarshal.AsBytes`. |
| Tablice typów prostych | Do szybkiego ponownego użycia danych wystarczy `MemoryMarshal.AsBytes`. |

## Kod źródłowy [#source]

| Typ | Rola |
|------|------|
| `FileStorageManager` | Format zapisu z maskowaniem XOR oraz kontrola limitu miejsca, liczby plików (1000) i długości nazwy (100 znaków). |
| `FileStorageBindings` | Powiązania dla 11 funkcji hosta. |
| `CVRFile` | Obiekt opakowujący wynik zwracany modułowi WASM (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Warstwa pośrednia udostępniająca API modułowi WASM. |

## Powiązane strony [#related]

Strona [Uprawnienia świata](world-permissions.md) opisuje flagę uprawnienia i suwak limitu miejsca, a [Uprawnienia](permissions.md) wyjaśniają, dlaczego API działa wyłącznie w światach. [Przykład notatnika z zapisem do pliku](examples/05-file-storage-notepad.md) pokazuje, jak korzystać z obu mechanizmów w jednym skrypcie.
