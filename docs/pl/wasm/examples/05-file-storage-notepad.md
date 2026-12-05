---
title: "05: Notatnik z zapisem do pliku"
description: Notatnik w świecie zapisuje tekst na dysku przez FileStorage, prosi o uprawnienia świata i odbiera tekst ze zdarzeń interfejsu.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Ten notatnik działa tylko w światach i zachowuje tekst na dysku między sesjami. `TMP_InputField` przekazuje zmiany z `onValueChanged(string)` do `OnTextChanged(string)` przez przepięte trwałe wywołanie. Przyciski Save, Load i Clear pozwalają zapisać tekst przez `FileStorage`, wczytać go z powrotem do pola tekstowego lub wyczyścić notatkę. Przy pierwszym uruchomieniu skrypt prosi o `FileStorageApiAllowed` z limitem miejsca 64 KB. Jeśli gracz odmówi, notatnik nadal działa i wyświetla komunikat o odmowie.

## Konfiguracja sceny (kontekst świata)

1. Utwórz `Canvas` renderowany w układzie współrzędnych świata.
2. Dodaj potomny `TMP_InputField` do wpisywania tekstu. Możesz włączyć obsługę wielu wierszy.
3. Jeśli chcesz osobno wyświetlać wczytany tekst, dodaj potomny `TextMeshProUGUI`.
4. Dodaj potomny `TextMeshProUGUI` do komunikatów o stanie.
5. Dodaj trzy obiekty potomne z komponentami `Button` i nazwij je `SaveBtn`, `LoadBtn` oraz `ClearBtn`.
6. Dodaj obiekt GameObject ze skryptem `Notepad`. W polu `Input Field` wskaż `TMP_InputField`, w `Display Label` wskaż etykietę TMP do wyświetlania tekstu (lub zostaw to pole puste), a w `Status Label` wskaż etykietę TMP do komunikatów o stanie. Domyślna wartość pola `File Name` to `"notepad.txt"`.
7. Skonfiguruj `TMP_InputField`. Na liście `On Value Changed (String)` dodaj wywołanie wskazujące `Notepad` i wybierz dynamiczny wpis `OnTextChanged`, żeby skrypt dostawał bieżący tekst po każdym naciśnięciu klawisza.
8. Podepnij przyciski tak, żeby ich `Button.OnClick ()` wywoływało odpowiednio `OnSaveClicked`, `OnLoadClicked` i `OnClearClicked`.
9. Dodaj `CCKWasmProjectDescriptor` do głównego obiektu świata.

## Kod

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

Plik źródłowy to `examples/05_Notepad.cs`.

Powiązania API TMPro obejmują `TMP_InputField`, w tym `text` i `SetTextWithoutNotify`. Podczas wczytywania lub czyszczenia skrypt używa `SetTextWithoutNotify`, żeby zmiana pola nie wywołała ponownie `onValueChanged`, a przez nie `OnTextChanged`. Przy obu operacjach zapisu pole musi należeć do twojej zawartości (zakres `Self`).

## Jak skrypt uzyskuje uprawnienia

1. Przy pierwszym uruchomieniu `Start` wywołuje `WorldPermissions.Request(...)`. Otwiera się strona uprawnień, na której gracz może zaakceptować prośbę, zmienić limit miejsca lub odmówić. Prośba obejmuje `FileStorageReadRawFiles`, ponieważ w bieżącej kompilacji gry pierwszy zapis nowego pliku bez tego uprawnienia zgłasza wyjątek (zobacz [Przechowywanie plików](../file-storage.md#differences-in-the-current-game-build)). Blok `try`/`catch` wokół zapisu wyświetla wtedy komunikat w wierszu stanu.
2. Host wywołuje zdarzenie gry `OnWorldPermissionsChanged`. Metoda jest wyszukiwana po nazwie, więc nie potrzebuje atrybutu. Skrypt ponownie odczytuje `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i aktualizuje wiersz stanu.
3. W kolejnych sesjach gra wczytuje zapisane uprawnienia z `WasmPermissions.json` przed uruchomieniem skryptu, więc po udzieleniu zgody `FileStorageApiAllowed` ma już wartość true. `permissionsRequested` zapobiega jedynie ponownemu wyświetleniu prośby w tej samej sesji.

Gracz może w dowolnej chwili zmienić uprawnienia w interfejsie CVR. Skrypt ponownie odbierze wtedy `OnWorldPermissionsChanged`. Na stronie [Uprawnienia świata](../world-permissions.md) zobaczysz, jak wygląda prośba o dostęp z perspektywy gracza.

## Układ plików na dysku

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Każdy plik danych zaczyna się od nagłówka `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, po którym następuje zawartość zaszyfrowana operacją XOR. Zapis trafia najpierw do pliku `.part.wasmdata`, który po zakończeniu zapisu zastępuje dotychczasowy plik. Pełny opis API i formatu znajdziesz na stronie [Przechowywanie plików](../file-storage.md).

## Model uprawnień

Powiązania `FileStorage.*`, `WorldPermissions.Request` i `WorldSettings.*` są dostępne tylko w linkerze świata. W module rekwizytu lub awatara host przypisuje do tych importów puste implementacje. Takie wywołania nie wykonują operacji i zwracają wartości domyślne. W świecie każde wywołanie `FileStorage` sprawdza też `FileStorageApiAllowed` i limit miejsca. Przetwarzanie tekstu oraz wywołania `Encoding.UTF8.GetBytes` i `GetString` to zwykły kod C# wykonywany po stronie modułu WASM, bez powiązań z hostem.

## Gdy gracz odmówi dostępu

Każda funkcja obsługi ponownie sprawdza `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` przed użyciem API plików i obejmuje wywołanie blokiem `try`/`catch`. Jeśli gracz odmówi dostępu lub później go cofnie, interfejs dalej działa. Próba zapisu, wczytania lub wyczyszczenia pokazuje w wierszu stanu, co poszło nie tak.

## Jak rozbudować przykład

| Rozszerzenie | Jak je dodać |
| --- | --- |
| Kilka notatek | Dodaj metodę `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetFileName(string)`, a potem wywołuj ją z `TMP_Dropdown`. |
| Automatyczny zapis | Ustaw flagę niezapisanych zmian w `OnTextChanged`. W `Update` zapisz tekst, gdy od ostatniej zmiany minie sekunda. |
| Wyświetlanie limitu miejsca | Co kilka sekund odczytaj `FileStorage.GetTotalSize()` i `FileStorage.GetTotalCapacity()`, a potem wyświetl komunikat w formacie `"Used: 12.3 KB of 64.0 KB"`. |
| Formaty binarne | Przygotuj dane zapisu za pomocą `WasmScripting.BufferWriter` i przekaż `writer.Span` do `FileStorage.WriteFile`. Potem odczytaj dane przez `new BufferReader(file.Bytes)`. Zobacz, jak robi to [gra typu idle](world/idle.md). |

To, jak ciąg znaków z pola tekstowego dociera do `OnTextChanged`, opisuje strona [Przepinanie zdarzeń Unity](../unity-events-rewiring.md).
