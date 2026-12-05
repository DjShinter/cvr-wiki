---
title: Przechowywanie plików
description: Jak skrypty światów w CVR zapisują pliki między sesjami, jak te pliki trafiają na dysk, jak działa limit zatwierdzany przez użytkownika i jakie błędy występują w bieżącej kompilacji gry.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Skrypty światów mogą zapisywać dane, które pozostają na dysku między sesjami. Skrypty rekwizytów i awatarów nie mają tej możliwości. Każdy świat ma własny folder `ChilloutVR/WorldData/{worldId}/LocalStorage/` w folderze lokalnych danych aplikacji. Zawartość każdego pliku gra maskuje operacją XOR z losowym kluczem o długości 128 bajtów. W skrypcie podajesz nazwę pliku, a na dysku plik ma nazwę utworzoną z jej skrótu. W praktyce działa to jak magazyn klucz-wartość. Limit miejsca wynika z uprawnień świata i wynosi 4 MB, chyba że we wniosku podasz większą wartość.

## Wymagania

Użyj skryptu świata. Funkcje `FileStorage` są dostępne tylko w linkerze świata. W skrypcie rekwizytu lub awatara każde wywołanie trafia do pustej implementacji i zwraca wartość domyślną.

Użytkownik musi też przyznać światu uprawnienie `FileStorageApiAllowed`. Do tego czasu każde wywołanie zgłasza wyjątek `WasmAccessDeniedException` z komunikatem „File Storage API is currently not permitted.” (zobacz [Uprawnienia świata](world-permissions.md)). Wszystkie zapisy muszą się zmieścić w zatwierdzonym limicie `FileStorageStorageLimit`.

W bieżącej kompilacji gry do utworzenia pliku potrzebujesz też `FileStorageReadRawFiles`. Bez tego uprawnienia wyszukiwanie nazwy, pod którą nie ma jeszcze pliku, zwraca pusty wynik, a pierwsze wywołanie `WriteFile` dla tej nazwy zgłasza `ArgumentNullException`. Szczegóły znajdziesz w sekcji [Różnice w bieżącej kompilacji gry](#differences-in-the-current-game-build).

## Prośba o uprawnienia

W bieżącej implementacji zastępczej CCK `WasmScripting.FileStorage` przekazuje każde wywołanie bezpośrednio do `FileStorageManager`. Nie udostępnia metod pomocniczych `CanUseFileStorage` ani `RequestUseFileStorage`, więc wywołaj samodzielnie `WorldPermissions.Request`. Poproś też o odczyt zwykłych plików, żeby w bieżącej kompilacji gry dało się tworzyć nowe pliki.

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

Obsłuż zdarzenie `OnWorldPermissionsChanged`, żeby wznowić pracę po uzyskaniu zgody. Użytkownik może zezwolić na przechowywanie plików i odmówić odczytu zwykłych plików, więc sprawdź obie flagi.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Zakres API

`FileStorageBindings` (w CCK `WasmScripting.FileStorageBindings`) definiuje jedenaście funkcji hosta w module importu `CVR`. Powiązania tych funkcji są dostępne tylko w linkerze świata. Każda z nich sprawdza dostęp z parametrami `(Any, Any, Any)`, po czym wywołuje `FileStorageManager.CheckAPIAccess`.

| API gościa (`WasmScripting.FileStorage`) | Import z hosta | Uwagi |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Odczytuje cały plik. Host przydziela miejsce na wynik w pamięci gościa. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Odczytuje zakres bajtów. Jeśli zakres wykracza poza koniec pliku, zwraca pusty wynik. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Zastępuje plik z uwzględnieniem limitu miejsca. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Ma zapisywać od podanego przesunięcia. W bieżącej kompilacji gry dopisuje dane na końcu pliku (zobacz niżej). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Zmienia nazwę w obrębie tego samego świata. Jeśli plik docelowy już istnieje, zgłasza `IOException`. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Zwraca wszystkie nazwy. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | W bieżącej kompilacji gry zwraca rozmiar na dysku w bajtach wraz z nagłówkiem. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Zwraca liczbę bajtów zajętych przez ten świat. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Zwraca bieżący limit miejsca. |

Nazwy są przekazywane między gościem a hostem w UTF-8 (`WasmBindingUtils.ReadString`).

## Układ plików na dysku

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` zapisuje każdy plik `.wasmdata` w następującym formacie.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Dane trafiają najpierw do `{hash}.part.wasmdata`. Po zakończeniu zapisu gra usuwa stary plik `{hash}.wasmdata` i przenosi na jego miejsce plik tymczasowy. Robi to również wtedy, gdy zapis w trakcie zgłosi wyjątek, więc po takim błędzie może zostać skrócony plik.

`index.wasmdata` wlicza się do limitu miejsca i limitu 1000 plików tak samo jak inne pliki `.wasmdata`. W bieżącej kompilacji gry wyszukiwanie w indeksie nigdy nie zwraca pliku. Pasujący wpis kończy wyszukiwanie bez wyniku, więc gra przeszukuje folder. Gdy znajdzie plik, zapisuje w indeksie kolejny wpis o rozmiarze (32 + długość nazwy) × 2 + 2 bajtów, w miejscu, w którym zakończył się odczyt. Przy małym indeksie jest to koniec pliku, więc indeks rośnie. Gdy indeks przekroczy rozmiar bufora odczytu lub wyszukiwanie skończy się na wcześniejszym pasującym wpisie, zapis może nadpisać istniejące bajty. W obu przypadkach indeks nie odwzorowuje wiarygodnie listy plików, a cały jego rozmiar wlicza się do limitu miejsca.

## Nazwy plików

Podajesz nazwy logiczne, na przykład `"player_stats.bin"` lub `"session/last-run.json"`. Gra oblicza skrót całej nazwy, więc ukośnik nie tworzy podfolderu, a plik na dysku zawsze ma nazwę złożoną z jednego skrótu. Masz jedną płaską przestrzeń nazw. Jeśli chcesz grupować pliki, zapisz informację o grupie w samej nazwie.

## Limit miejsca

Domyślna wartość we wniosku to 4 MB (`FileStorageStorageLimit = 4194304` w `WorldPermissions` i w implementacji zastępczej CCK). Świat, dla którego nigdy nie zastosowano wniosku o uprawnienia, ma limit 0. Użytkownik może zmienić limit przy pierwszej prośbie o zgodę lub później w interfejsie CVR, gdzie ma do wyboru 46 wartości od 1 KB do 16 GB.

Zapis, który podniósłby `sum(file sizes) + bufferSize` powyżej `_maxSizeLimit`, zgłasza wyjątek. `FileStorageManager.CheckCanWrite` sprawdza zawartość folderu i blokuje taki zapis. Próba utworzenia nowego pliku `.wasmdata` również zgłasza wyjątek, jeśli istnieje już 1000 takich plików (limit `MaxFileLimit = 1000`). `GetTotalCapacity()` zwraca bieżący limit, a `GetTotalSize()` zwraca ilość zajętego miejsca, w tym nagłówki i indeks.

## Zwykłe pliki

Druga flaga, `FileStorageReadRawFiles`, pozwala światu odczytywać poza limitem miejsca zwykłe pliki, które użytkownik sam umieścił w folderze (pliki niezapisane przez ten skrypt). Służy do obsługi dużych pakietów zawartości przeznaczonych tylko do odczytu, które użytkownik świadomie umieszcza w folderze. Zapis nadal podlega limitowi miejsca.

W bieżącej kompilacji gry `GetFiles` pokazuje wszystkie pliki w `LocalStorage/`, których nazwy nie kończą się na `.wasmdata`, niezależnie od uprawnienia. Do odczytu takiego pliku po nazwie potrzebujesz jednak tej flagi. Gra oznacza te pliki jako `IsUserFile`, pomija maskowanie XOR i nie wlicza ich do limitu miejsca. Wywołanie `DeleteFile` lub `RenameFile` na takim pliku usuwa go lub przenosi.

## Różnice w bieżącej kompilacji gry

`FileStorageManager` w grze (gałąź public-scripting, kompilacja 27001621) jest starszy niż wersja z CCK 4.0.3-Preview.2-WASM. Edytor w trybie testowym używa wersji z CCK, więc skrypt, który poprawnie zapisuje dane w Play Mode, może zgłosić wyjątek w grze. Pisz skrypty zgodnie z zachowaniem opisanym w kolumnie gry.

| Wywołanie | Bieżąca kompilacja gry | CCK 4.0.3-Preview.2-WASM w edytorze |
| --- | --- | --- |
| `WriteFile(name, bytes)` lub `RenameFile` z nazwą, pod którą nie ma pliku | Zgłasza `ArgumentNullException`, jeśli nie przyznano `FileStorageReadRawFiles` | Tworzy plik |
| `WriteFile(name, bytes, offset)` z nazwą, pod którą nie ma pliku | Zgłasza wyjątek niezależnie od uprawnienia do odczytu zwykłych plików (`ArgumentNullException` lub `FileNotFoundException`) | Tworzy plik |
| `ReadFile(name)` lub `GetFileSize(name)` z nazwą, pod którą nie ma pliku | Zgłasza wyjątek (`ArgumentNullException` bez uprawnienia do odczytu zwykłych plików, `FileNotFoundException` z tym uprawnieniem) | Zwraca pusty plik albo `0` |
| `DeleteFile(name)` z nazwą, pod którą nie ma pliku | Zgłasza `ArgumentNullException`, jeśli nie przyznano uprawnienia do odczytu zwykłych plików | Nic nie robi |
| `WriteFile(name, bytes, offset)`, gdy `offset` jest większe od 0 | Zachowuje całą dotychczasową zawartość i dopisuje `bytes` na końcu, niezależnie od przesunięcia | Kopiuje pierwsze `offset` bajtów (uzupełnia zerami poza końcem pliku), zapisuje `bytes`, a potem zachowuje resztę starej zawartości |
| `ReadFile(name, offset, 0)`, gdy `offset` jest większe od 0 | Zwraca pusty plik | Czyta od `offset` do końca pliku |
| `GetFileSize(name)` | Rozmiar na dysku, w tym 129 bajtów nagłówka i długość nazwy | Rozmiar samych danych |
| `GetFiles()` | Pokazuje też wszystkie pliki bez rozszerzenia `.wasmdata`, niezależnie od uprawnienia do odczytu zwykłych plików | Pokazuje pliki użytkownika tylko po przyznaniu uprawnienia do odczytu zwykłych plików |
| `GetTotalSize()` przed utworzeniem `LocalStorage/` przez inne wywołanie | Zgłasza `DirectoryNotFoundException` | Zwraca `0` |
| `DeleteFile` lub `RenameFile` na zwykłym pliku użytkownika | Usuwa lub przenosi plik | Zgłasza `UnauthorizedAccessException` |
| Ujemne `offset` lub `length` | Nie sprawdza wartości | Zgłasza `ArgumentOutOfRangeException` |
| Nazwy ze znakami spoza ASCII | Zapisuje pliki, ale później ich nie znajduje, bo nagłówek zawiera liczbę znaków, a wyszukiwanie porównuje ją z liczbą bajtów w UTF-8 | Działają |
| `index.wasmdata` | Nie służy do znajdowania plików. Wywołania, które znajdą istniejący plik, zapisują w nim wpisy, więc indeks może rosnąć lub mieć nadpisane wpisy | Nie jest używany |

Dopóki gra nie przejmie nowszego kodu, proś o `FileStorageReadRawFiles` razem z `FileStorageApiAllowed` i używaj wyłącznie znaków ASCII w nazwach plików. Wywołuj `FileExists` przed `ReadFile`, `GetFileSize` lub `DeleteFile`. Jedno wywołanie `FileExists` utworzy też folder potrzebny metodzie `GetTotalSize`. Przed utworzeniem pliku sprawdź obie flagi. Gdy chcesz zmienić fragment, zapisz cały plik przez `WriteFile(name, bytes)`. Żeby dopisywać dane, najpierw utwórz plik przez `WriteFile(name, bytes)`, a dopiero potem użyj `WriteFile(name, bytes, GetFileSize(name))`. W grze działa to dlatego, że każde przesunięcie większe od 0 powoduje dopisanie danych na końcu.

## Atomowość

Pełny zapis korzysta z pliku tymczasowego, ale w bieżącej kompilacji gry gra usuwa stary plik przed przeniesieniem pliku tymczasowego. Przeniesienie następuje nawet po błędzie zapisu. Jeśli utrata zapisu byłaby dotkliwa, przechowuj drugą kopię lub dodaj do danych bajt wersji. Zapisy częściowe też nie są atomowe.

## Bezpieczeństwo

Przechowywanie plików nie zapewnia ochrony kryptograficznej. XOR z kluczem zapisanym w znanym miejscu pliku tylko maskuje dane. Każdy z dostępem do systemu plików może je odczytać. Zapisuj tam zwykły stan skryptu, bez danych logowania, tokenów ani innych poufnych danych.

Zawartość należy do folderu `{worldId}`, więc każdy świat ma osobny limit miejsca i osobną przestrzeń nazw.

## Praca z danymi binarnymi

Plik zawiera ciąg bajtów bez informacji o typie. Sam wybierasz format serializacji.

| Dane | Format |
|------|--------|
| Niewielki stan o określonej strukturze | JSON (dostępny przez `System.Text.Json` w .NET). |
| Stały format binarny | `BinaryWriter` / `BinaryReader` lub `MemoryMarshal.AsBytes`. |
| Tablice typów prostych | Samo `MemoryMarshal.AsBytes`, żeby szybko użyć danych ponownie. |

## Źródło

| Typ | Rola |
|------|------|
| `FileStorageManager` | Format XOR na dysku i egzekwowanie limitów miejsca, liczby plików (1000) i długości nazwy (100 znaków). |
| `FileStorageBindings` | Powiązania hosta (11 funkcji). |
| `CVRFile` | Obiekt opakowujący wynik dla gościa (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Warstwa pośrednia udostępniana gościowi. |

## Zobacz też

Na stronie [Uprawnienia świata](world-permissions.md) znajdziesz opis flagi uprawnienia i suwaka limitu miejsca. Na stronie [Uprawnienia](permissions.md) przeczytasz, czemu API jest dostępne tylko dla światów. [Przykład notatnika z zapisem do pliku](examples/05-file-storage-notepad.md) pokazuje, jak to wszystko połączyć.
