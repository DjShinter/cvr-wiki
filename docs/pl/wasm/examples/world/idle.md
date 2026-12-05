---
title: Gra typu idle
description: Gra typu idle do światów, która nalicza zasoby także pod nieobecność gracza i zapisuje stan przez FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

W tej grze przybywa `perSecond` jednostek zasobów na sekundę, nawet gdy gracza nie ma w świecie. Po powrocie skrypt oblicza postęp offline na podstawie zapisanego znacznika czasu uniksowego w milisekundach. Do zapisu binarnego i jego odczytu służą `BufferWriter` i `BufferReader`, a plik jest zapisywany przez `FileStorage`. Skrypt wymaga uprawnienia świata `FileStorageApiAllowed`, a w obecnej kompilacji gry również `FileStorageReadRawFiles`. Działa tylko w świecie, bo `FileStorage` i `WorldPermissions` mają powiązania tylko w tym kontekście.

## Konfiguracja sceny

Utwórz w świecie Canvas z etykietami `resourceLabel` (TMP) i `statusLabel` (TMP) oraz trzema przyciskami Save, Load i Reset. Podepnij je kolejno do metod z atrybutem `[ExternallyVisible]`, czyli `OnSaveClicked`, `OnLoadClicked` i `OnResetClicked`.

Dodaj komponent `Idle` do głównego obiektu świata i przypisz etykiety TMP. Ustaw tempo przyrostu w `perSecond` i wskaż stałą ścieżkę w `saveFileName` (domyślnie `idle-save.bin`).

## Format zapisu

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Każdy zapis zajmuje 17 bajtów. Przygotowanie i odczyt formatu odbywają się w module WASM. Jedyne wywołania hosta to `FileStorage.WriteFile(saveFileName, w.Span)` podczas zapisu i `FileStorage.ReadFile` podczas wczytywania.

## Postęp offline

Zapisuj razem wartości `(resources, lastTickUnixMs)`, żeby przy wczytywaniu wiedzieć, ile czasu upłynęło od zapisu zasobów. Przy wczytywaniu skrypt wykonuje cztery kroki.

1. Odczytuje zapisane `(resources, lastTickUnixMs)`.
2. Oblicza `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Dolicza zasoby przez `resources += offlineSeconds * perSecond`.
4. Ustawia `lastTickUnixMs = now`.

Od tej chwili pętla `Update` nalicza zasoby na bieżąco według czasu od ostatniego naliczenia. Obsługuje tylko okres, w którym gracz jest w świecie.

## Wskazówki i częste błędy

Do pomiaru rzeczywistego czasu użyj `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Moduł odczytuje zegar przez WASI, więc czas UTC jest poprawny również w środowisku izolowanym. `Time.time` zeruje się po załadowaniu sceny i nie biegnie pod nieobecność gracza.

Zapisuj stan po konkretnych zdarzeniach, takich jak naciśnięcie przycisku, zakup ulepszenia lub wyjście z gry. `FileStorage.WriteFile` wywołuje hosta, przepisuje cały plik i podlega limitowi miejsca, więc zapis co klatkę jest zbędny.

Zacznij zapis od bajtu wersji. Dzięki niemu możesz automatycznie przenieść dane ze starszego formatu po zmianie schematu i zachować postęp gracza. Wybierz 17-bajtowy format binarny, bo jego odczyt kosztuje mniej niż parsowanie JSON, a serializatory oparte na refleksji wymagają mechanizmu, który moduł domyślnie wyłącza. Trzymaj zasoby w zmiennej typu `double` lub typu całkowitego, bo `float` traci dokładność powyżej około 16 milionów.

Przed każdym dostępem do pliku wywołaj `StorageReady()`, które sprawdza uprawnienia `FileStorageApiAllowed` i `FileStorageReadRawFiles`. Dzięki temu gra działa także w nowym świecie lub po odmowie dostępu. Obsłuż również brak pliku. Przy pierwszym uruchomieniu gracz nie ma zapisu, więc sprawdź `FileExists` i zacznij od stanu początkowego. W obecnej kompilacji gry `ReadFile` zgłasza wyjątek, jeśli plik nie istnieje. Przy takim wywołaniu nie dostaniesz pustego `CVRFile`. Skrypt prosi o uprawnienia, jeśli brakuje choć jednej flagi. W obecnej kompilacji gry do utworzenia pliku zapisu potrzebne są obie (zobacz [Przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build)).

## Walidator

Wklej `Idle.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. W kontekstach **Avatar** i **Prop** walidator oznaczy `FileStorage` i `WorldPermissions` jako dostępne tylko w światach.

## Jak rozbudować przykład

| Rozszerzenie | Jak je dodać |
| --- | --- |
| Kilka rodzajów zasobów | Zapisz liczbę rodzajów w jednym bajcie, a za nim pary `(tag, value)`, po jednej na każdy rodzaj. |
| Zasoby za kliknięcia | Połącz ten przykład z [grą typu clicker](clicker.md). `OnClicked` dodaje porcję zasobów od razu, a `Update` nadal nalicza je z upływem czasu. |
| Ulepszenia mnożące `perSecond` | Zapisz kupione poziomy jako `int[]` i przelicz tempo przyrostu po wczytaniu. |
| Ranking graczy | Co jakiś czas rozsyłaj `resources` przez `Networking.SendMessage` i podpisuj każdy wpis nazwą nadawcy z `GetUsername()`. |

## Pełny kod źródłowy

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

## Zobacz też

[Przechowywanie plików](../../file-storage.md) opisuje API zapisu, [Uprawnienia świata](../../world-permissions.md) pokazują, jak prosić gracza o dostęp, a [BufferReader i BufferWriter](../../api/buffer-reader-writer.md) omawia pakowanie danych binarnych.
