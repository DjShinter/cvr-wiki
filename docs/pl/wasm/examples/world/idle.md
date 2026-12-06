---
title: Gra typu idle
description: Gra typu idle do światów z przyrostem zasobów pod nieobecność gracza i zapisem stanu przez FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Zasoby przyrastają w tempie `perSecond` jednostek na sekundę, również pod nieobecność gracza. Gdy gracz wraca do świata, skrypt oblicza postęp offline na podstawie zapisanego znacznika czasu uniksowego w milisekundach. Stan gry mieści się w niewielkim zapisie binarnym, który skrypt przygotowuje za pomocą `BufferWriter` i odczytuje za pomocą `BufferReader`. Do przechowywania pliku służy `FileStorage`, więc skrypt wymaga uprawnienia świata `FileStorageApiAllowed`, a w obecnym buildzie gry także `FileStorageReadRawFiles`. Skrypt działa wyłącznie w światach, ponieważ powiązania `FileStorage` i `WorldPermissions` są dostępne tylko w tym kontekście.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obszar interfejsu z komponentem Canvas, dwiema etykietami TMP (`resourceLabel` i `statusLabel`) oraz trzema przyciskami „Zapisz”, „Wczytaj” i „Wyzeruj”. Powiąż przyciski kolejno z metodami oznaczonymi atrybutem `[ExternallyVisible]`, czyli `OnSaveClicked`, `OnLoadClicked` i `OnResetClicked`.

Dodaj komponent `Idle` do głównego obiektu świata i przypisz etykiety TMP. W polu `perSecond` ustaw tempo przyrostu zasobów, a w polu `saveFileName` podaj stałą ścieżkę do pliku zapisu (domyślnie `idle-save.bin`).

## Format zapisu [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Zapis zajmuje 17 bajtów, a dane binarne przygotowuje i odczytuje moduł WASM. Wystarczy więc jedno wywołanie hosta przy zapisie, `FileStorage.WriteFile(saveFileName, w.Span)`, i jedno przy wczytywaniu, `FileStorage.ReadFile`.

## Postęp offline [#offline-progress]

Zapisz parę `(resources, lastTickUnixMs)`, aby oprócz stanu zasobów zachować czas potrzebny do obliczenia postępu offline. Przy wczytywaniu skrypt wykonuje poniższe operacje.

1. Odczytaj zapisaną parę `(resources, lastTickUnixMs)`.
2. Oblicz czas nieobecności w sekundach za pomocą `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Dolicz zasoby z tego okresu za pomocą `resources += offlineSeconds * perSecond`.
4. Ustaw `lastTickUnixMs = now`.

Po wczytaniu pętla `Update` nalicza zasoby tylko podczas obecności gracza w świecie, na bieżąco uwzględniając czas od ostatniego naliczenia.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

Do pomiaru rzeczywistego czasu użyj `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Moduł odczytuje zegar przez WASI, dzięki czemu otrzymuje poprawny czas UTC także w środowisku izolowanym. Do tego pomiaru nie nadaje się `Time.time`, ponieważ zeruje się przy wczytywaniu scen i nie odmierza czasu pod nieobecność gracza.

Zapisuj stan przy konkretnych zdarzeniach, takich jak naciśnięcie przycisku, zakup ulepszenia lub wyjście z gry. Pomiń zapis w każdej klatce, ponieważ `FileStorage.WriteFile` to wywołanie hosta, które przepisuje cały plik i podlega limitowi miejsca.

Umieść bajt wersji na początku zapisu, aby po zmianie schematu skrypt mógł sam przenieść starsze zapisy do nowego formatu, bez utraty danych i bez udziału gracza. Pomiń JSON, ponieważ serializatory oparte na refleksji wymagają mechanizmu domyślnie wyłączonego w module, a obsługa 17-bajtowego zapisu binarnego kosztuje znacznie mniej niż parsowanie tekstu. Ilość zasobów przechowuj jako `double` lub w typie całkowitym, ponieważ `float` po przekroczeniu około 16 milionów traci precyzję.

Każdą operację na pliku uzależnij od wyniku `StorageReady()`. Funkcja sprawdza oba uprawnienia, `FileStorageApiAllowed` i `FileStorageReadRawFiles`, dzięki czemu gra działa także w nowym świecie oraz wtedy, gdy gracz odmówi dostępu. Sprawdź też za pomocą `FileExists`, czy plik istnieje. Przy pierwszym uruchomieniu gracz nie ma zapisu, więc zacznij od stanu początkowego. W obecnym buildzie gry `ReadFile` wywołane dla nieistniejącego pliku zgłasza wyjątek zamiast zwrócić pusty `CVRFile`. Skrypt prosi o uprawnienia, gdy brakuje choć jednej z flag, ponieważ w tym buildzie do utworzenia pliku zapisu potrzebne są obie (zobacz [Przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build)).

## Walidator [#validator]

Wklej `Idle.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Po wybraniu kontekstu **Avatar** lub **Prop** walidator zgłosi, że `FileStorage` i `WorldPermissions` są dostępne wyłącznie w światach.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Kilka rodzajów zasobów | Przeznacz pierwszy bajt na liczbę rodzajów zasobów, a po nim zapisz po jednej parze `(tag, value)` dla każdego rodzaju. |
| Zasoby za kliknięcia | Połącz ten przykład z [grą typu clicker](clicker.md), tak aby `OnClicked` dodawało porcję zasobów po kliknięciu, a `Update` nadal naliczało je z upływem czasu. |
| Ulepszenia z mnożnikiem `perSecond` | Zapisz poziomy zakupionych ulepszeń jako `int[]`, a po wczytaniu przelicz tempo przyrostu zasobów. |
| Ranking graczy | Rozsyłaj okresowo wartość `resources` przez `Networking.SendMessage`, a w każdym wpisie rankingu pokaż nazwę nadawcy odczytaną przez `GetUsername()`. |

## Pełny kod źródłowy [#full-source]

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

Interfejs zapisu opisuje strona [Przechowywanie plików](../../file-storage.md), przebieg prośby o dostęp przedstawiają [Uprawnienia świata](../../world-permissions.md), a format danych binarnych omawia strona [BufferReader i BufferWriter](../../api/buffer-reader-writer.md).
