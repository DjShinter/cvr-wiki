---
title: "05: Notatnik z zapisem do pliku"
description: Notatnik działający w świecie, z zapisem tekstu na dysku przez FileStorage, prośbą o uprawnienia świata i obsługą tekstu przez zdarzenia interfejsu.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Notatnik działa wyłącznie w światach i przechowuje tekst na dysku między sesjami. Gdy tekst w `TMP_InputField` się zmienia, zdarzenie `onValueChanged(string)` przekazuje jego bieżącą treść do metody `OnTextChanged(string)` za pośrednictwem przepiętego trwałego wywołania. Przyciski „Zapisz”, „Wczytaj” i „Wyczyść” służą do zapisu notatki w pliku obsługiwanym przez `FileStorage`, wczytania tekstu z powrotem do pola i wyczyszczenia notatki. Przy pierwszym uruchomieniu skrypt prosi o uprawnienie `FileStorageApiAllowed` z limitem miejsca 64 KB. W razie odmowy notatnik nadal działa i informuje o braku dostępu w wierszu stanu.

## Konfiguracja sceny (kontekst świata) [#scene-setup-world-context]

1. Utwórz `Canvas` i ustaw renderowanie w układzie współrzędnych świata.
2. Pod obiektem interfejsu dodaj pole `TMP_InputField` do wpisywania tekstu. W razie potrzeby włącz tryb wielowierszowy.
3. Aby wyświetlać wczytany tekst również poza polem edycji, dodaj opcjonalną etykietę `TextMeshProUGUI` jako kolejny obiekt podrzędny.
4. Dodaj pod tym samym obiektem etykietę `TextMeshProUGUI` na komunikaty o stanie.
5. Utwórz pod obiektem interfejsu trzy przyciski z komponentem `Button` i nadaj im nazwy `SaveBtn`, `LoadBtn` i `ClearBtn`.
6. Umieść skrypt `Notepad` na obiekcie GameObject. W polu `Input Field` przypisz `TMP_InputField`, w polu `Display Label` przypisz etykietę TMP na wczytany tekst albo pozostaw to pole puste, a w polu `Status Label` przypisz etykietę TMP na komunikaty o stanie. Pole `File Name` ma domyślnie wartość `"notepad.txt"`.
7. W komponencie `TMP_InputField` dodaj na liście `On Value Changed (String)` wywołanie skierowane do `Notepad` i wybierz pozycję `OnTextChanged` z argumentem dynamicznym, aby skrypt otrzymywał bieżący tekst przy każdym naciśnięciu klawisza.
8. Przypisz zdarzeniom `Button.OnClick ()` kolejnych przycisków metody `OnSaveClicked`, `OnLoadClicked` i `OnClearClicked`.
9. Umieść komponent `CCKWasmProjectDescriptor` na głównym obiekcie świata.

## Kod [#code]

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

Kod źródłowy znajduje się w pliku `examples/05_Notepad.cs`.

API TMPro udostępnia przez powiązania komponent `TMP_InputField`, między innymi jego właściwość `text` i metodę `SetTextWithoutNotify`. Gdy skrypt wczytuje lub czyści tekst, aktualizuje pole za pomocą `SetTextWithoutNotify`, aby zmiana nie uruchamiała zdarzenia `onValueChanged` i w konsekwencji metody `OnTextChanged`. Obie operacje wymagają, by pole należało do tej samej zawartości co skrypt (zakres `Self`).

## Uzyskiwanie uprawnień [#permission-flow]

1. Przy pierwszym uruchomieniu metoda `Start` wywołuje `WorldPermissions.Request(...)`, co otwiera stronę uprawnień. Gracz może tam udzielić zgody, zmienić limit miejsca albo odmówić. Skrypt prosi także o `FileStorageReadRawFiles`, ponieważ w bieżącym buildzie gry próba pierwszego zapisu nowego pliku bez tego uprawnienia zgłasza wyjątek (szczegóły opisuje strona [Przechowywanie plików](../file-storage.md#differences-in-the-current-game-build)). Zapis jest objęty blokiem `try`/`catch`, dzięki czemu w razie tego błędu skrypt wyświetla komunikat w wierszu stanu.
2. Host przekazuje zdarzenie gry `OnWorldPermissionsChanged`, którego metodę obsługi rozpoznaje po nazwie, więc metoda nie wymaga atrybutu. Po odebraniu zdarzenia skrypt ponownie odczytuje `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i aktualizuje wiersz stanu.
3. W kolejnych sesjach gra wczytuje uprawnienia z `WasmPermissions.json` jeszcze przed uruchomieniem skryptu. Jeśli gracz wcześniej udzielił zgody, `FileStorageApiAllowed` ma już wtedy wartość true. Flaga `permissionsRequested` zapobiega ponownemu wyświetleniu prośby wyłącznie w obrębie jednej sesji.

Gracz może w każdej chwili zmienić uprawnienia w interfejsie CVR, a skrypt otrzyma wtedy kolejne zdarzenie `OnWorldPermissionsChanged`. Wygląd prośby o dostęp z perspektywy gracza pokazuje strona [Uprawnienia świata](../world-permissions.md).

## Układ plików na dysku [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Każdy plik danych zawiera nagłówek `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, a za nim zawartość zaszyfrowaną operacją XOR. Dane trafiają najpierw do pliku `.part.wasmdata`, który zastępuje poprzedni plik dopiero po zakończeniu zapisu. Pełny opis API i formatu danych znajduje się na stronie [Przechowywanie plików](../file-storage.md).

## Model uprawnień [#permission-model]

Powiązania `FileStorage.*`, `WorldPermissions.Request` i `WorldSettings.*` udostępnia wyłącznie linker świata. W module propa lub avatara host podstawia pod te importy puste implementacje, więc wywołania nie wykonują żadnej operacji i zwracają wartości domyślne. W świecie przy każdym wywołaniu `FileStorage` sprawdzane są również `FileStorageApiAllowed` i limit miejsca. Tekst jest przetwarzany w zwykłym kodzie C# modułu WASM, a metody `Encoding.UTF8.GetBytes` i `GetString` działają bez powiązań z hostem.

## Co się dzieje, gdy notatnik nie ma dostępu do plików? [#when-permission-is-denied]

Każda metoda obsługi ponownie sprawdza `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` przed skorzystaniem z API plików, a samo wywołanie obejmuje blokiem `try`/`catch`. Jeśli gracz odmówi dostępu lub później go cofnie, interfejs nadal działa, a przy próbie zapisu, wczytania lub wyczyszczenia notatki skrypt informuje w wierszu stanu, dlaczego operacja się nie powiodła.

## Rozszerzenia przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Wiele notatek | Dodaj metodę `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetFileName(string)`, po czym przypisz jej wywołanie do listy `TMP_Dropdown`. |
| Zapis automatyczny | W `OnTextChanged` ustaw flagę niezapisanych zmian, a w `Update` zapisz tekst po sekundzie przerwy w pisaniu. |
| Informacja o wykorzystaniu miejsca | Odczytuj co kilka sekund wyniki `FileStorage.GetTotalSize()` i `FileStorage.GetTotalCapacity()`, a następnie pokaż wykorzystanie miejsca w formacie `"Used: 12.3 KB of 64.0 KB"`. |
| Formaty binarne | Przygotuj dane za pomocą `WasmScripting.BufferWriter` i przekaż `writer.Span` do `FileStorage.WriteFile`, a do odczytu zapisu użyj `new BufferReader(file.Bytes)`. Przykładem jest [gra typu idle](world/idle.md). |

Drogę ciągu znaków od pola tekstowego do metody `OnTextChanged` opisuje strona [Przepinanie zdarzeń Unity](../unity-events-rewiring.md).
