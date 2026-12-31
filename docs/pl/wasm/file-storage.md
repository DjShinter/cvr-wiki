---
title: Przechowywanie plików
description: "Zapis danych między wizytami przez skrypt świata ChilloutVR: API, limit miejsca i skutki jego wyczerpania, zasady nazw plików i położenie plików testowych."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

Dzięki `FileStorage` skrypt świata może zapisywać pliki na komputerze gracza i odczytywać je podczas kolejnej wizyty, na przykład w celu zachowania stanu gry, ustawień lub najlepszych wyników. Mechanizm działa wyłącznie w skryptach światów, po uzyskaniu zgody gracza i w granicach wybranego przez niego limitu miejsca. Każdy gracz ma własną kopię plików na swoim komputerze. Pliki nie są udostępniane ani synchronizowane, więc dane potrzebne innym graczom należy przesłać za pomocą [komunikacji sieciowej](networking.md).

## Warunki korzystania [#before-you-can-use-it]

Mechanizm wymaga skryptu świata. W propie lub avatarze każde wywołanie `FileStorage` kompiluje się, ale nie wykonuje żadnej operacji. Metoda `FileExists` zwraca `false`, `ReadFile` pusty plik, `GetFiles` pustą tablicę, a metody sprawdzające rozmiar zwracają 0. Gra nie wykonuje też zapisów i nie zgłasza wyjątków.

Gracz musi również zezwolić na przechowywanie plików (File Storage). Do tego czasu każde wywołanie poza `GetTotalCapacity()` zgłasza wyjątek z komunikatem zaczynającym się od `File Storage API is currently not permitted.` Poproś o zgodę przez `WorldPermissions.Request` i zacznij korzystać z magazynu danych, gdy zdarzenie `OnWorldPermissionsChanged` zgłosi uprawnienie `FileStorageApiAllowed`. Strona [Uprawnienia świata](world-permissions.md) opisuje okno z pytaniem o zgodę, częściowe zgody i ich testowanie.

W bieżącym buildzie gry poproś również o uprawnienie `FileStorageReadRawFiles`. Bez niego nie można utworzyć nowego pliku. Pierwsze wywołanie `WriteFile` z nową nazwą zgłasza wyjątek `ArgumentNullException`. Do odczytu i nadpisywania istniejących plików wystarczy `FileStorageApiAllowed`. Szczegóły opisano w sekcji [Różnice w bieżącym buildzie gry](#differences-in-the-current-game-build).

## API [#api]

Wszystkie składowe klasy `WasmScripting.FileStorage` są statyczne. Nazwy plików są ciągami znaków, a zawartość ma postać bajtów. Format danych można wybrać dowolnie.

| Składowa | Działanie w bieżącym buildzie gry |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Odczytuje cały plik. Zgłasza wyjątek, jeśli plik o podanej nazwie nie istnieje, więc najpierw wywołaj `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Odczytuje `length` bajtów od przesunięcia `offset`. Zwraca pusty plik, gdy zakres wykracza poza koniec pliku, a także gdy `length` ma wartość 0 i `offset` jest większe od 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Zastępuje zawartość pliku danymi `bytes` lub tworzy plik. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Ma zapisywać dane od wskazanego przesunięcia. Gdy `offset` ma wartość 0, nadpisuje początek pliku i zachowuje resztę. Gdy `offset` jest większe od 0, dopisuje `bytes` na końcu. Zgłasza wyjątek, jeśli plik o podanej nazwie jeszcze nie istnieje. |
| `void DeleteFile(string fileName)` | Ma usuwać plik. W bieżącym buildzie gry w przypadku pliku zapisanego przez skrypt zgłasza wyjątek `IOException` („The process cannot access the file ... because it is being used by another process”, ponieważ plik pozostaje otwarty po wyszukaniu nazwy). Plik pozostaje na dysku. Jeśli gracz zezwolił na Read User Files, metoda usuwa plik umieszczony w katalogu przez gracza. |
| `void RenameFile(string oldFileName, string newFileName)` | Nie wykonuje operacji, jeśli plik o starej nazwie nie istnieje. Zgłasza wyjątek `IOException` z komunikatem „Target file already exists.”, gdy nowa nazwa jest zajęta. W przypadku zapisanego pliku tworzy kopię pod nową nazwą (w tym buildzie wymaga to zgody na Read User Files), a przy usuwaniu starego pliku zgłasza wyjątek `IOException`, więc obie nazwy pozostają dostępne. |
| `bool FileExists(string fileName)` | Zwraca `false` zamiast zgłaszać wyjątek, gdy plik o podanej nazwie nie istnieje, więc wywołaj tę metodę przed `ReadFile`, `GetFileSize` lub `DeleteFile`. Nadal zgłasza wyjątek w przypadku nazw odrzucanych przez [zasady nazewnictwa plików](#file-names) (kończących się na `.wasmdata` lub pustych po usunięciu znaków). |
| `string[] GetFiles()` | Nazwy wszystkich zapisanych plików oraz wszystkich plików umieszczonych w katalogu przez gracza. |
| `int GetFileSize(string fileName)` | Rozmiar na dysku, obejmujący dane, nagłówek o długości 129 bajtów oraz nazwę. |
| `long GetTotalSize()` | Liczba bajtów zajętych przez świat, obliczana tak samo jak wykorzystanie limitu miejsca. Zgłasza wyjątek `DirectoryNotFoundException`, dopóki inna metoda nie utworzy katalogu świata. Wystarczy dowolne wywołanie `FileExists`. |
| `long GetTotalCapacity()` | Limit miejsca w bajtach. Działa bez uprawnienia i zwraca 0 w przypadku świata, dla którego gracz nigdy nie odpowiedział na pytanie o zgodę. |

Typ `CVRFile` ma dwie składowe, `Bytes` i `int Length`. W grze `Bytes` ma typ `Span<byte>` i wskazuje na pamięć należącą do obiektu `CVRFile`. Pamięć jest zwalniana, gdy mechanizm odśmiecania pamięci usunie ten obiekt, więc jeśli dane mają służyć do czegoś więcej niż jednorazowy odczyt, skopiuj je przez `file.Bytes.ToArray()`. W wersji CCK, względem której Unity kompiluje skrypty, składowa `Bytes` ma typ `byte[]`, więc dodaj `using System.Linq;`, aby ten wiersz kompilował się w obu wersjach.

Typy wyjątków podane na tej stronie odpowiadają nazwom w logu gry. Skrypt przechwytuje je jako `Exception`, a `e.GetBaseException().Message` zwraca komunikat gry ([Błędy kompilatora i debugowanie](errors-and-debugging.md#exceptions-in-your-script) wyjaśniają przyczynę), więc obejmij kod obsługi plików blokami `try`/`catch`.

## Limit miejsca [#the-quota]

Limit miejsca to wartość `FileStorageStorageLimit` zapisana przez gracza dla danego świata. Odpowiada wartości suwaka wybranej przy udzielaniu zgody, wynosi 4 MB, jeśli gracz pozostawił domyślną wartość wniosku, lub 0, jeśli nigdy nie odpowiedział. Metoda `GetTotalCapacity()` zwraca limit, a `GetTotalSize()` ilość zajętego miejsca.

Każdy zapisany plik wlicza się do limitu według rozmiaru na dysku, czyli rozmiaru danych powiększonego o 129 bajtów i długość nazwy. Katalog zawiera również plik `index.wasmdata`, do którego gra samodzielnie zapisuje dane za każdym razem, gdy wywołanie odnajdzie istniejący plik. Gra nigdy nie korzysta z niego do wyszukiwania plików, ale również wlicza go do limitu. Pliki samodzielnie umieszczone w katalogu przez gracza nie obciążają limitu.

| Limit | Skutek |
| --- | --- |
| Limit miejsca | Zapis, który spowodowałby przekroczenie limitu, zgłasza wyjątek przed zapisaniem jakichkolwiek danych, więc poprzedni plik pozostaje w dotychczasowym stanie. Komunikat brzmi „The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more”. Przy nadpisywaniu pliku uwzględniana jest tylko różnica rozmiarów. Przy sprawdzaniu limitu gra uwzględnia zapisywane bajty, ale pomija nagłówek nowego pliku, więc katalog może ostatecznie przekroczyć limit o rozmiar nagłówka. |
| 1000 plików | Próba utworzenia nowego pliku, gdy katalog zawiera już 1000 zapisanych plików, zgłasza wyjątek z komunikatem „The max file limit was reached. Creating more files are not allowed. Delete other files to create more”. Plik indeksu gry wlicza się do tego limitu. W bieżącym buildzie gry metoda `DeleteFile` nie może usunąć zapisanego pliku, więc używaj ponownie tych samych nazw zamiast tworzyć nowe. |
| Obniżony limit miejsca | Jeśli gracz obniży limit poniżej ilości zajętego miejsca, pliki pozostają dostępne do odczytu, ale zapis powiedzie się tylko wtedy, gdy łączny rozmiar po zapisie zmieści się w limicie. W bieżącym buildzie gry metoda `DeleteFile` nie może usunąć zapisanego pliku, więc skrypt może zmieścić się w limicie tylko przez nadpisanie pliku mniejszą ilością danych. Już ten jeden zapis musi zmniejszyć łączny rozmiar do wartości mieszczącej się w limicie (przy nadpisywaniu uwzględniana jest jedynie różnica rozmiarów). |

Aby uzyskać więcej miejsca, ponownie poproś o zgodę, podając większą wartość `FileStorageStorageLimit` (jedną z wartości dostępnych na suwaku), lub wskaż graczowi stronę Permissions danego świata w menu głównym, gdzie może sam zwiększyć limit.

## Nazwy plików [#file-names]

Skrypt odwołuje się do plików za pomocą nazw, a gra nadaje każdemu plikowi nazwę wyznaczoną na podstawie skrótu jego nazwy. Wszystkie nazwy należą więc do jednej przestrzeni bez podkatalogów. Aby pogrupować pliki, uwzględnij grupę w samej nazwie, na przykład `slot1-progress.bin`.

| Zasada | Skutek |
| --- | --- |
| Znaki niedozwolone w nazwach plików systemu Windows (`\ / : * ? " < > \|` i znaki sterujące) są usuwane, podobnie jak spacje na początku i końcu nazwy | `saves/slot1.bin` i `savesslot1.bin` oznaczają ten sam plik. Jeśli po usunięciu znaków nazwa jest pusta, gra zgłasza wyjątek `ArgumentException` z komunikatem „Given file name is not valid”. |
| Nazwy kończące się na `.wasmdata` są odrzucane | Gra zgłasza wyjątek `UnauthorizedAccessException` z komunikatem „Accessing raw contents of internal files is not allowed.”. |
| Wyłącznie znaki ASCII | W bieżącym buildzie gry plik o nazwie zawierającej inne znaki zostaje zapisany, ale później nie można go odnaleźć. Metoda `FileExists` zwraca `false`, plik nadal wlicza się do limitu miejsca, a `GetFiles` zwraca zniekształconą nazwę. |
| Maksymalnie 100 znaków w nazwie | Dłuższe nazwy są skracane do 101 znaków. Gdy istnieje plik o nazwie składającej się ze 101 znaków, metoda `GetFiles` zgłasza wyjątek. |
| Rozróżnianie wielkości liter | `Save.bin` i `save.bin` to dwa różne pliki. |

## Odczyt plików gracza [#reading-the-players-own-files]

Z uprawnieniem `FileStorageReadRawFiles` (Read User Files w oknie z pytaniem o zgodę) metoda `ReadFile` wyszukuje po nazwie także pliki skopiowane przez gracza do katalogu `LocalStorage` danego świata i zwraca ich zawartość w postaci zapisanej na dysku. Nie wliczają się one do limitu miejsca. W ten sposób świat może wczytywać dane dostarczone przez gracza, na przykład pliki ROM dla emulatora. Zapisany przez skrypt plik o takiej samej nazwie ma pierwszeństwo przed plikiem gracza.

Metoda `GetFiles` wymienia pliki gracza bez względu na zgodę na Read User Files. Uprawnienia wymaga sam odczyt. W oknie z pytaniem o zgodę widnieje informacja, że światy nie mogą modyfikować tych plików. Jednak w bieżącym buildzie gry po przyznaniu uprawnienia Read User Files wywołanie `DeleteFile` z taką nazwą usuwa plik gracza, więc nie modyfikuj tych plików. Wywołanie `RenameFile` dla takiego pliku zapisuje kopię pod nową nazwą, a następnie zgłasza wyjątek i pozostawia plik gracza na dysku. Wywołanie `WriteFile` z tą samą nazwą tworzy zapisany plik, który od tej chwili przesłania plik gracza.

## Różnice w bieżącym buildzie gry [#differences-in-the-current-game-build]

Kod obsługi przechowywania plików w grze, w buildzie 27800895 gałęzi public-scripting, jest starszy od wersji w CCK 4.0.3-Preview.2-WASM. Tryb testowy w edytorze Unity korzysta z wersji CCK. Skrypt, który prawidłowo zapisuje pliki w edytorze, może więc zawieść w grze. Pisz skrypty zgodnie z zachowaniem opisanym w kolumnie dotyczącej gry.

| Wywołanie | Bieżący build gry | CCK 4.0.3-Preview.2-WASM w edytorze |
| --- | --- | --- |
| `WriteFile(name, bytes)` lub `RenameFile` z nazwą nieistniejącego pliku docelowego | Zgłasza wyjątek `ArgumentNullException`, jeśli nie przyznano uprawnienia `FileStorageReadRawFiles` | Tworzy plik |
| `WriteFile(name, bytes, offset)` z nazwą nieistniejącego pliku | Zgłasza wyjątek bez względu na uprawnienie do odczytu zwykłych plików (`ArgumentNullException` lub `FileNotFoundException`) | Tworzy plik |
| `ReadFile(name)` lub `GetFileSize(name)` dla nieistniejącego pliku | Zgłasza wyjątek (`ArgumentNullException` bez uprawnienia do odczytu zwykłych plików, `FileNotFoundException` po jego przyznaniu) | Zwraca pusty plik lub `0` |
| `DeleteFile(name)` dla nieistniejącego pliku | Zgłasza wyjątek `ArgumentNullException`, jeśli nie przyznano uprawnienia do odczytu zwykłych plików | Nie wykonuje operacji |
| `DeleteFile` dla zapisanego pliku | Zgłasza wyjątek `IOException`, a plik pozostaje na dysku | Usuwa plik |
| `RenameFile` dla zapisanego pliku | Zapisuje plik pod nową nazwą, a następnie zgłasza wyjątek `IOException`. Obie nazwy pozostają dostępne | Zmienia nazwę pliku |
| `WriteFile(name, bytes, offset)`, gdy `offset` jest większe od 0 | Zachowuje całą dotychczasową zawartość i dopisuje `bytes`, niezależnie od przesunięcia | Kopiuje pierwsze `offset` bajtów (uzupełniając zerami poza końcem pliku), zapisuje `bytes` i zachowuje pozostałą część dotychczasowej zawartości |
| `ReadFile(name, offset, 0)`, gdy `offset` jest większe od 0 | Zwraca pusty plik | Odczytuje od `offset` do końca pliku |
| `GetFileSize(name)` | Rozmiar na dysku wraz z nagłówkiem o długości 129 bajtów i nazwą | Długość samych danych |
| `GetFiles()` | Wymienia również wszystkie pliki umieszczone przez gracza w katalogu, bez względu na uprawnienie do odczytu zwykłych plików | Wymienia pliki gracza tylko po przyznaniu uprawnienia do odczytu zwykłych plików |
| `GetTotalSize()` przed utworzeniem katalogu przez inne wywołanie | Zgłasza wyjątek `DirectoryNotFoundException` | Zwraca `0` |
| `DeleteFile` dla pliku gracza | Usuwa plik | Zgłasza wyjątek `UnauthorizedAccessException` |
| `RenameFile` dla pliku gracza | Zapisuje kopię pod nową nazwą, a następnie zgłasza wyjątek `IOException`. Plik gracza pozostaje na dysku | Zgłasza wyjątek `UnauthorizedAccessException` |
| Ujemna wartość `offset` lub `length` | Gra nie sprawdza wartości | Zgłasza wyjątek `ArgumentOutOfRangeException` |
| Nazwy zawierające znaki spoza ASCII | Gra zapisuje pliki, ale później ich nie odnajduje | Działają prawidłowo |
| `index.wasmdata` | Gra nigdy nie używa go do wyszukiwania plików, ale zapisuje do niego dane przy wywołaniach, które odnajdują istniejący plik, i wlicza go do limitu miejsca | Nie jest używany |

Dopóki gra nie zacznie korzystać z nowszej wersji kodu, proś o uprawnienie `FileStorageReadRawFiles` razem z `FileStorageApiAllowed`, stosuj krótkie nazwy plików złożone ze znaków ASCII, wywołuj `FileExists` przed `ReadFile`, `GetFileSize` lub `DeleteFile` (jedno wywołanie `FileExists` tworzy też katalog potrzebny metodzie `GetTotalSize`), sprawdzaj obie flagi przed utworzeniem pliku i nadpisuj cały plik przez `WriteFile(name, bytes)` zamiast zapisywać fragment od określonego przesunięcia. Aby dopisywać dane, utwórz plik przez `WriteFile(name, bytes)` i używaj `WriteFile(name, bytes, GetFileSize(name))` dopiero po jego utworzeniu. W tym buildzie gry taki zapis działa, ponieważ każde przesunięcie większe od 0 powoduje dopisanie danych na końcu.

## Bezpieczny zapis [#saving-safely]

Podczas pełnego zapisu dane trafiają do pliku tymczasowego, który następnie zastępuje poprzedni plik. W bieżącym buildzie gry poprzedni plik jest najpierw usuwany, a plik tymczasowy zajmuje jego miejsce nawet wtedy, gdy zapis przerwano z powodu błędu (na przykład przy zapełnieniu dysku). Nieudany zapis może więc pozostawić niekompletny plik. Przekroczenie limitu miejsca nie stanowi takiego zagrożenia, ponieważ gra zgłasza wyjątek przed wprowadzeniem jakichkolwiek zmian. Jeśli utrata zapisu byłaby dotkliwa, przechowuj dwie kopie i zapisuj je naprzemiennie, jak w poniższym przykładzie, oraz umieść w danych numer wersji, aby można było rozpoznać uszkodzony lub nieaktualny plik.

Gra maskuje zawartość każdego pliku losowym kluczem zapisanym w tym samym pliku. W oknie z pytaniem o zgodę mechanizm ten nazwano szyfrowaniem, ale maskuje on dane jedynie przed pobieżnym wglądem. Każdy gracz może odczytać lub zmienić własne zapisy. Nie przechowuj w nich poufnych informacji i sprawdzaj każdą wczytaną wartość, ponieważ gracz może ją zmodyfikować.

## Przykład [#example]

Ten skrypt świata przechowuje dwa sloty zapisu, zapisuje je naprzemiennie i wczytuje najnowszy, który uda się poprawnie odczytać. Wywołuj `Save` za pomocą przycisku lub z kodu skryptu po wprowadzeniu zmiany.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter i BufferReader](api/buffer-reader-writer.md) ułatwiają pakowanie danych w postaci bajtów, tak jak w tym przykładzie. [Notatnik z zapisem do pliku](examples/05-file-storage-notepad.md) pokazuje zapis tekstu, a strona [Uprawnienia świata](world-permissions.md#complete-example) zawiera przykład zapisywania ustawień, który działa także wtedy, gdy gracz odmówi zgody na przechowywanie plików.

## Położenie plików [#where-the-files-are]

Każdy świat ma odrębny katalog, a więc również własny limit miejsca i własny zestaw nazw plików.

| System | Katalog |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` w bibliotece Steam, w której znajduje się gra |

Katalog otwiera przycisk Open Storage Folder na stronie uprawnień świata. Zapisane pliki noszą nazwy w formacie `<hash>.wasmdata`, więc nie można ich rozpoznać po nazwie. Plik umieszczony w katalogu przez gracza zachowuje swoją nazwę. Sesja Build & Test korzysta z własnego identyfikatora świata, innego niż identyfikator opublikowanego świata. Aby rozpocząć testy od pustego magazynu danych, opuść świat, usuń katalog `LocalStorage` i ponownie wczytaj świat. Usuń też znajdujący się obok plik `WasmPermissions.json`, aby ponownie wyświetlić okno z pytaniem o zgodę.

## Powiązane strony [#related]

Strona [Uprawnienia świata](world-permissions.md) opisuje pytanie o zgodę na przechowywanie plików i limit miejsca, [Limity skryptów WASM](limits.md) zawierają zestawienie wszystkich limitów, a strona [Uprawnienia](permissions.md) wyjaśnia, do czego skrypt może uzyskać dostęp poza magazynem danych.
