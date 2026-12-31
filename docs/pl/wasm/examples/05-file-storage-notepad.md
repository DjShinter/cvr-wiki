---
title: "05: Notatnik z zapisem do pliku"
description: "Notatnik w świecie zapisuje tekst na dysku przez FileStorage, prosi o uprawnienia świata i odbiera dane wejściowe przez zdarzenia UI."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Ten notatnik przechowuje tekst na komputerze gracza między kolejnymi wizytami w świecie. Gracz wpisuje tekst do `TMP_InputField`, a przyciski Save, Load i Clear służą do zapisu tekstu w pliku obsługiwanym przez `FileStorage`, odczytu i usuwania pliku. Przy pierwszym wczytaniu skrypt prosi gracza o uprawnienie do przechowywania plików z limitem miejsca 64 KB. W razie odmowy notatnik nadal działa i informuje o tym w wierszu stanu. Przechowywanie plików jest dostępne wyłącznie w światach.

## Konfiguracja sceny [#scene-setup]

1. Utwórz w świecie `Canvas` renderowany w układzie współrzędnych świata.
2. Dodaj podrzędne pole `TMP_InputField` do wpisywania tekstu. Tryb wielowierszowy jest opcjonalny.
3. Dodaj podrzędną etykietę `TextMeshProUGUI` na komunikaty o stanie i opcjonalnie drugą do wyświetlania wczytanego tekstu.
4. Dodaj trzy podrzędne przyciski z komponentem `Button`: `SaveBtn`, `LoadBtn` i `ClearBtn`.
5. Utwórz obiekt GameObject z komponentem `Notepad`. W polu `Input Field` przypisz pole tekstowe, w polu `Status Label` etykietę stanu, a w polu `Display Label` etykietę wczytanego tekstu (lub pozostaw to pole puste). Domyślna wartość pola `File Name` to `notepad.txt`.
6. Na liście On Value Changed (String) pola tekstowego dodaj wpis wskazujący `Notepad` i wybierz metodę `OnTextChanged` z sekcji argumentów dynamicznych na górze listy, aby bieżący tekst był przekazywany po każdym naciśnięciu klawisza.
7. Na liście On Click () każdego przycisku wybierz odpowiednio `OnSaveClicked`, `OnLoadClicked` lub `OnClearClicked`.

## Kod [#code]

Skrypt jest przeznaczony do użycia w świecie.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Skrypt można również pobrać jako [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Skrypty mają dostęp do komponentu `TMP_InputField`, w tym do właściwości `text` i metody `SetTextWithoutNotify`. Przy wczytywaniu i czyszczeniu notatki skrypt używa `SetTextWithoutNotify`, dzięki czemu zmiana zawartości pola nie wyzwala zdarzenia On Value Changed i ponownego wywołania `OnTextChanged`. Jak każdy zapis, ta operacja działa tylko wtedy, gdy pole tekstowe należy do świata, w którym działa skrypt.

## Widok uprawnień dla gracza [#what-the-player-sees]

Wywołanie `WorldPermissions.Request(...)` w metodzie `Start` otwiera szybkie menu z komunikatem „World Requesting Permissions”. Gra pyta gracza, czy chce przejrzeć uprawnienia, i wyświetla przyciski Review i Ignore. Przycisk Review otwiera stronę Configure World Permissions z ustawieniami zgodnymi z żądaniem: przełącznikami File Storage i Read User Files oraz suwakiem limitu miejsca z napisem „File Storage Limit: 64 KB”. Gracz może zmienić każde z tych ustawień, a następnie naciska Apply.

Gra wyświetla komunikat najwyżej raz na wczytanie świata i tylko wtedy, gdy żądane uprawnienia różnią się od ustawień zapisanych wcześniej przez gracza dla danego świata. Porównywane są wszystkie pola, łącznie z limitem miejsca. Jeśli gracz zmienił wartość suwakiem, kolejne żądanie po ponownym dołączeniu zostanie uznane za inne i komunikat pojawi się ponownie.

## Uzyskiwanie uprawnień [#permission-flow]

1. Podczas wczytywania świata gra odczytuje ustawienia zapisane przez gracza dla danego świata, po czym wywołuje metodę `OnWorldPermissionsChanged` z tymi ustawieniami. Gra rozpoznaje metodę po nazwie, więc atrybut nie jest potrzebny. Przy pierwszej wizycie żadne uprawnienie nie jest jeszcze przyznane.
2. Metoda `Start` wysyła żądanie. Żądanie obejmuje `FileStorageReadRawFiles`, ponieważ w obecnym buildzie gry pierwszy zapis nowego pliku bez tego uprawnienia zgłasza wyjątek (patrz [Przechowywanie plików](../file-storage.md#differences-in-the-current-game-build)). Blok `try`/`catch` wokół zapisu pozwala wyświetlić ten błąd w wierszu stanu.
3. Gdy gracz naciśnie Apply, gra zapisuje jego wybory i ponownie wywołuje `OnWorldPermissionsChanged`. Skrypt ponownie odczytuje `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i wczytuje notatkę.
4. Przy kolejnych wizytach zapisane ustawienia trafiają do skryptu w ten sam sposób, więc notatka jest wczytywana bez wyświetlania komunikatu. Flaga `permissionsRequested` jedynie zapobiega ponownemu wysłaniu żądania w obrębie jednej sesji.

Gracz może później ponownie otworzyć stronę uprawnień świata z menu gry. Po zatwierdzeniu zmiany skrypt ponownie otrzymuje zdarzenie `OnWorldPermissionsChanged`. Komunikat szczegółowo opisuje strona [Uprawnienia świata](../world-permissions.md).

## Co się dzieje, gdy notatnik nie ma dostępu do plików? [#when-permission-is-denied]

Każde wywołanie `FileStorage` z wyjątkiem `GetTotalCapacity()` zgłasza wyjątek, gdy File Storage jest wyłączone. Komunikat brzmi `File Storage API is currently not permitted.`, a w drugim wierszu `You must request permissions from the user and the user must accept.` Dlatego metody Save i Load sprawdzają najpierw `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, a każda metoda obsługi obejmuje wywołania API plików blokiem `try`/`catch` (Clear polega wyłącznie na obsłudze wyjątku). Jeśli gracz odmówi dostępu lub później cofnie uprawnienie, interfejs nadal działa, a przyciski Save, Load i Clear informują w wierszu stanu, dlaczego operacja się nie powiodła.

Inne możliwe błędy dotyczą limitu miejsca (zapis, który przekroczyłby limit, zgłasza wyjątek `The directory size limit was reach...`), limitu 1000 plików i nazw. Niedozwolone znaki są usuwane z nazw plików, nazwy są skracane do około 100 znaków, a nazwy kończące się na `.wasmdata` są odrzucane. W obecnym buildzie gry `ReadFile` zgłasza wyjątek, gdy plik nie istnieje, więc skrypt najpierw sprawdza `FileExists`.

## Miejsce zapisu notatki [#where-the-note-is-saved]

Gra przechowuje dane każdego świata w katalogu `%LOCALAPPDATA%\ChilloutVR\WorldData\`, w folderze o nazwie odpowiadającej identyfikatorowi świata. Pliki zapisywane przez skrypt trafiają w postaci zaszyfrowanej do folderu `LocalStorage`, a ustawienia uprawnień gracza do znajdującego się obok pliku `WasmPermissions.json`. Przycisk Open Storage Folder na stronie uprawnień otwiera folder `LocalStorage`.

Funkcja Build & Test nadaje światu odrębny identyfikator niż ten, który ma przesłany świat. Sesja Build & Test ma więc własny folder, własną zapisaną notatkę i własne ustawienia uprawnień. Po wejściu do przesłanego świata komunikat pojawia się ponownie. Na stronie uprawnień (po naciśnięciu Review w komunikacie) pod tytułem znajduje się identyfikator świata, a przycisk Open Storage Folder otwiera folder `LocalStorage` tego świata.

Aby podczas testów zacząć od początku, usuń `WasmPermissions.json`, co spowoduje ponowne wyświetlenie komunikatu, albo cały folder, aby usunąć również zapisaną notatkę.

## Obsługiwane typy zawartości [#where-it-works]

`FileStorage`, `WorldPermissions` i `OnWorldPermissionsChanged` są przeznaczone do użycia w światach. W propie wywołania kompilują się, ale nic nie robią. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` pozostaje równe `false`, więc skrypt cały czas wyświetla „Waiting for storage permission...”. W avatarze nawet zapis do etykiety stanu zgłasza wyjątek w obecnym buildzie gry, więc etykieta nic nie wyświetla. Lokalna kopia avatara gracza otrzymuje wprawdzie zdarzenie świata `OnWorldPermissionsChanged`, ale jej wywołania `FileStorage` nadal nic nie robią ([Uprawnienia świata](../world-permissions.md#props-and-avatars)). Obsługa tekstu i `Encoding.UTF8` działają we wszystkich typach zawartości.

`FileStorage` przechowuje dane osobno dla każdego gracza i świata. Każdy gracz ma własny plik `notepad.txt` na swoim komputerze i nikt inny nie może go odczytać.

## Testowanie [#test-it]

1. Użyj funkcji Build & Test w narzędziu budowania CCK. Po wczytaniu świata pojawi się komunikat z prośbą o uprawnienia. Naciśnij Review, sprawdź, czy File Storage i Read User Files są włączone, a następnie naciśnij Apply. W wierszu stanu pojawi się „No saved note.” (skrypt najpierw ustawia „Permission granted.”, ale wczytywanie zastępuje komunikat w tej samej klatce).
2. Wpisz dowolny tekst i naciśnij Save. Wiersz stanu pokazuje liczbę zapisanych bajtów.
3. Dołącz ponownie do świata i naciśnij Load (lub po prostu zaczekaj, ponieważ skrypt wczytuje notatkę przy uruchomieniu). Tekst pojawi się ponownie.
4. Usuń `WasmPermissions.json` zgodnie z powyższym opisem, dołącz ponownie i tym razem naciśnij Ignore. Przyciski Save, Load i Clear będą teraz informować o braku uprawnienia, dzięki czemu niepowodzenie operacji będzie widoczne.

## Rozszerzenia przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Wiele notatek | Dodaj metodę `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetFileName(string)`, po czym przypisz jej wywołanie do listy `TMP_Dropdown`. |
| Zapis automatyczny | W `OnTextChanged` ustaw flagę niezapisanych zmian, a w `Update` zapisz tekst po sekundzie przerwy w pisaniu. |
| Informacja o wykorzystaniu miejsca | Odczytuj co kilka sekund wyniki `FileStorage.GetTotalSize()` i `FileStorage.GetTotalCapacity()`, a następnie pokaż wykorzystanie miejsca w formacie `"Used: 12.3 KB of 64.0 KB"`. |
| Formaty binarne | Przygotuj dane za pomocą `WasmScripting.BufferWriter` i przekaż `writer.Span` do `FileStorage.WriteFile`, a do odczytu zapisu użyj `new BufferReader(file.Bytes)`. Przykładem jest [gra typu idle](world/idle.md). |

Sposób przekazywania tekstu z pola edycji do metody `OnTextChanged` opisuje strona [Przepinanie zdarzeń Unity](../unity-events-rewiring.md).
