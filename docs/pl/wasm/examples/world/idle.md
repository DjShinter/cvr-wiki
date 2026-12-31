---
title: Gra typu idle
description: Gra typu idle do światów, w której zasoby przyrastają także pod nieobecność gracza, a stan jest zapisywany przez FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

W grze typu idle zasoby przyrastają w tempie `perSecond` jednostek na sekundę, nawet gdy gracza nie ma w świecie. Po jego powrocie skrypt oblicza postęp offline na podstawie zapisanego znacznika czasu uniksowego w milisekundach. Stan gry jest zapisywany w zwartym formacie binarnym za pomocą `BufferWriter` i `BufferReader`, a plik przechowuje `FileStorage`. Skrypt wymaga więc uprawnienia świata `FileStorageApiAllowed`, a w obecnym buildzie gry również `FileStorageReadRawFiles`. Działa wyłącznie w świecie, ponieważ `FileStorage` i `WorldPermissions` są dostępne tylko w światach. W propie ich wywołania niczego nie zmieniają.

## Konfiguracja sceny [#scene-setup]

1. Utwórz obszar interfejsu z komponentem Canvas w układzie współrzędnych świata i dodaj dwie etykiety `TextMeshProUGUI`, jedną do wyświetlania zasobów, drugą do komunikatów o stanie.
2. Dodaj trzy przyciski Save, Load i Reset. Do ich zdarzeń On Click () przypisz odpowiednio metody `OnSaveClicked`, `OnLoadClicked` i `OnResetClicked`.
3. Dodaj komponent `Idle` do obiektu GameObject w świecie, przeciągnij etykiety do pól `Resource Label` i `Status Label`, ustaw tempo przyrostu w polu `Per Second` i zachowaj stałą wartość pola `Save File Name` (domyślnie `idle-save.bin`). Późniejsza zmiana nazwy spowoduje rozpoczęcie nowego zapisu.

## Format zapisu [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Każdy zapis zajmuje 17 bajtów. Skrypt sam przygotowuje dane binarne, więc do zapisu wystarczy jedno wywołanie `FileStorage.WriteFile(saveFileName, w.Span)`, a do wczytania jedno wywołanie `FileStorage.ReadFile`.

## Postęp offline [#offline-progress]

Zapisanie pary `(resources, lastTickUnixMs)` pozwala zachować zarówno ilość zasobów, jak i czas jej ustalenia. Przy wczytywaniu skrypt wykonuje następujące kroki.

1. Odczytaj zapisaną parę `(resources, lastTickUnixMs)`.
2. Oblicz czas nieobecności za pomocą `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Dolicz zasoby z tego okresu za pomocą `resources += offlineSeconds * perSecond`.
4. Ustaw `lastTickUnixMs = now`.

Od tej chwili pętla `Update` odpowiada tylko za przyrost zasobów podczas obecności gracza w świecie i nalicza je na bieżąco na podstawie czasu od ostatniego naliczenia.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

Do pomiaru rzeczywistego czasu użyj `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, które udostępnia skryptom rzeczywisty czas UTC. Zegar `Time.time` odlicza czas od uruchomienia gry, więc nie uwzględnia okresu nieobecności gracza.

Zapisuj stan przy konkretnych zdarzeniach, takich jak naciśnięcie przycisku lub zakup ulepszenia. Unikaj zapisu w każdej klatce, ponieważ `FileStorage.WriteFile` przepisuje cały plik i podlega limitowi miejsca. Skrypty nigdy nie otrzymują zdarzenia `OnApplicationQuit`, więc bezpiecznym rozwiązaniem jest przycisk zapisu lub automatyczny zapis co kilka minut.

Umieść bajt wersji na początku zapisu. Wystarczy on do automatycznego przeniesienia starszych zapisów do nowego formatu po zmianie schematu, bez utraty danych. Pomiń JSON, ponieważ serializatory oparte na refleksji wymagają włączenia opcji Enable Reflection w komponencie `CCK Wasm Project Descriptor`, a obsługa 17-bajtowego zapisu binarnego jest znacznie tańsza od parsowania tekstu. Ilość zasobów przechowuj w typie `double` lub typie całkowitym, ponieważ `float` traci precyzję po przekroczeniu około 16 milionów.

Każdą operację na pliku uzależnij od wyniku `StorageReady()`. Funkcja sprawdza oba uprawnienia, `FileStorageApiAllowed` i `FileStorageReadRawFiles`, aby gra działała także w nowym świecie oraz w razie odmowy dostępu przez gracza. Uwzględnij również brak pliku. Przy pierwszym uruchomieniu gracz nie ma zapisu, więc sprawdź jego istnienie przez `FileExists` i rozpocznij od stanu początkowego. W obecnym buildzie gry wywołanie `ReadFile` dla nieistniejącego pliku zgłasza wyjątek zamiast zwrócić pusty `CVRFile`. Skrypt prosi o uprawnienia, gdy brakuje choć jednej z flag, ponieważ w tym buildzie obie są potrzebne do utworzenia pliku zapisu (zobacz [Przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build)).

## Testowanie [#test-it]

1. Użyj funkcji Build & Test w narzędziu do budowania CCK. Zaakceptuj prośbę o uprawnienia z włączonymi opcjami File Storage i Read User Files i obserwuj przyrost zasobów.
2. Naciśnij Save, opuść świat, odczekaj minutę i wróć. Stan zasobów uwzględnia czas nieobecności.
3. Naciśnij Reset, aby usunąć zapis. Aby ponownie wyświetlić prośbę o uprawnienia, usuń plik `WasmPermissions.json` świata zgodnie z opisem na stronie [05: Notatnik z zapisem do pliku](../05-file-storage-notepad.md#where-the-note-is-saved).

## Walidator [#validator]

Wklej `Idle.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. W kontekście **Avatar** lub **Prop** walidator zgłosi, że `FileStorage` i `WorldPermissions` są dostępne tylko w światach.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Kilka rodzajów zasobów | Zapisz liczbę rodzajów w jednym bajcie, a po nim parę `(tag, value)` dla każdego rodzaju. |
| Zasoby za kliknięcia | Połącz przykład z [grą typu clicker](clicker.md). Metoda `OnClicked` jednorazowo dodaje porcję zasobów, a `Update` nadal nalicza je z upływem czasu. |
| Ulepszenia z mnożnikiem `perSecond` | Przechowuj poziomy zakupionych ulepszeń jako `int[]` i przelicz tempo przyrostu przy wczytywaniu. |
| Ranking graczy | Co pewien czas rozsyłaj `resources` za pomocą `Networking.SendMessage` i przy każdej pozycji rankingu wyświetl nazwę nadawcy z `GetUsername()`. |

## Pełny kod źródłowy [#full-source]

Plik można też pobrać z [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Powiązane tematy [#related]

Interfejs API zapisu opisuje strona [Przechowywanie plików](../../file-storage.md), przebieg prośby o dostęp przedstawia strona [Uprawnienia świata](../../world-permissions.md), a przygotowywanie danych binarnych omawia [BufferReader i BufferWriter](../../api/buffer-reader-writer.md).
