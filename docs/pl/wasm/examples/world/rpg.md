---
title: RPG dla jednego gracza
description: RPG dla jednego gracza w świecie, z HP, XP, poziomami i złotem, rosnącymi progami awansu oraz zapisem przez FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

To podstawowy szkielet RPG, który można rozbudować. Zawiera trzy przyciski akcji (Attack, Heal, Rest), cztery etykiety statystyk (HP, Level, XP, Gold), automatyczny awans na kolejny poziom po przekroczeniu progu XP oraz zapisy przez `FileStorage`. Magazyn danych jest przypisany do świata, ale zawartość plików jest przechowywana po stronie lokalnego klienta, więc każdy gracz ma własny zapis. Walki z przeciwnikami, ekwipunek i zadania można oprzeć na stanie już obsługiwanym przez skrypt. Gra działa tylko w świecie, ponieważ wymaga dostępu do `FileStorage`. W propie wywołania służące do zapisu niczego nie zmieniają.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas i dodaj cztery etykiety TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) oraz etykietę `statusLabel` do komunikatów o wyniku akcji.

Dodaj trzy przyciski rozgrywki (Attack, Heal i Rest) i przypisz im odpowiednio metody `OnAttackClicked`, `OnHealClicked` i `OnRestClicked`. Dodaj również przycisk Reset z metodą `OnResetClicked`. Wszystkie cztery metody są `public` i mają atrybut `[ExternallyVisible]`.

Umieść komponent `RpgGame` na obiekcie GameObject w świecie, przeciągnij do niego wszystkie etykiety i ustaw pole `Save File Name` (domyślnie `rpg-save.bin`).

## Format zapisu [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Zapis zajmuje 25 bajtów. Dane zapisane za pomocą `BufferWriter` trafiają jako `w.Span` do `FileStorage.WriteFile`, a do ich odczytu służy `new BufferReader(file.Bytes)`. Każdy zapis i każde wczytanie wymagają więc jednego wywołania `FileStorage`.

## Progi awansu [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Każdy awans na kolejny poziom zwiększa maksymalne HP o 10, całkowicie odnawia HP i podnosi próg następnego poziomu o 50. Dostosuj te wartości do założeń gry. Pętla `while` jest potrzebna, gdy duża nagroda w XP pozwala przekroczyć kilka progów w jednym wywołaniu, ponieważ uwzględnia każdy osiągnięty poziom.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

W tym przykładzie każde naciśnięcie przycisku wyzwala zapis, ponieważ koszt operacji jest niewielki (25 bajtów na kliknięcie). Zasadniczo zapisuj stan tylko po istotnych zmianach, a odczyt i zapis wykonuj poza `Update`. Zapis w każdej klatce oznacza ciągłe zapisywanie na dysku, co wydłuża czas przetwarzania klatki i zużywa budżet czasu skryptu. Do limitu miejsca wliczane są tylko rozmiary plików, więc wielokrotne nadpisywanie tego samego małego pliku nie wyczerpie limitu. Pomiń również sprawdzanie limitu przez `FileStorage.GetTotalSize()` przy każdym zapisie. Zapis, który spowodowałby przekroczenie limitu, zakończy się niepowodzeniem, a blok `catch` zgłosi błąd.

Funkcja `StorageReady()` sprawdza zarówno `FileStorageApiAllowed`, jak i `FileStorageReadRawFiles`. Jeśli brakuje choć jednego uprawnienia, skrypt wysyła prośbę o dostęp, ponieważ w obecnym buildzie gry utworzenie pliku zapisu wymaga obu (zobacz [Przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build)).

Jeśli plik zapisu jest uszkodzony, nie istnieje lub ma inną wersję, rozpocznij od stanu początkowego. Gracz utraci dotychczasowy postęp, ale nadal będzie mógł grać.

Przechowuj stan w typach prostych. Wartości `int` i `byte` zajmują niewiele miejsca po zapisaniu za pomocą `BufferWriter`, więc wprowadzaj własne klasy z obsługą serializacji tylko wtedy, gdy rzeczywiście ułatwiają tworzenie gry. Przechowuj HP jako liczbę całkowitą, aby uniknąć błędów precyzji typu `float` i zmniejszyć rozmiar zapisu. Zapisuj migawkę stanu, by plik nie rozrastał się bez ograniczeń jak przy dopisywaniu każdej akcji. Historię odtwarzaj ze zdarzeń lub osobnych logów. Serializatory oparte na refleksji, takie jak `Newtonsoft.Json`, są niedostępne, ponieważ refleksja pozostaje wyłączona do czasu zaznaczenia opcji Enable Reflection w komponencie `CCK Wasm Project Descriptor`. Zwykle do zapisu i odczytu danych służą `BufferWriter` oraz `BufferReader`.

Do losowania użyj `UnityEngine.Random.Range(...)` z pełną nazwą przestrzeni nazw, ponieważ dyrektywa `using System;` udostępnia również `System.Random`.

## Testowanie [#test-it]

1. Użyj funkcji Build & Test w narzędziu do budowania CCK i zaakceptuj prośbę o uprawnienia z włączonymi opcjami File Storage i Read User Files.
2. Naciśnij kilka razy Attack, aż postać awansuje na kolejny poziom, a następnie użyj Heal i Rest.
3. Ponownie dołącz do świata. Poziom, XP i złoto zostaną przywrócone z zapisu.
4. Naciśnij Reset, aby rozpocząć od nowa. Aby ponownie wyświetlić prośbę o uprawnienia, usuń plik `WasmPermissions.json` świata zgodnie z opisem na stronie [05: Notatnik z zapisem do pliku](../05-file-storage-notepad.md#where-the-note-is-saved).

## Walidator [#validator]

Wklej `RpgGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. W kontekście **Avatar** lub **Prop** walidator zgłosi, że `FileStorage` i `WorldPermissions` są dostępne tylko w światach.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Ekwipunek | Użyj tablicy `int[] itemIds` lub `byte[] itemCounts`. Zapisz najpierw długość tablicy, a potem bajty. |
| Przeciwnicy | Użyj pętli zarządzania stanem na wzór `TurnBasedGame`, w której rolę właściciela pełni świat, a rolę przeciwnika przejmuje logika NPC. |
| Zadania | Użyj tablicy `byte[] questFlags`, w której określone bity zmieniają wartość po podniesieniu przedmiotu lub odwiedzeniu miejsca. |
| Tryb wieloosobowy | Przykład [Sieciowe RPG](networked-rpg.md) pokazuje, jak rozbudować grę, aby wiele osób mogło grać razem w jednym świecie. |

## Pełny kod źródłowy [#full-source]

Plik można też pobrać z [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Powiązane tematy [#related]

Interfejs API zapisu opisuje strona [Przechowywanie plików](../../file-storage.md), a przygotowywanie danych binarnych omawia [BufferReader i BufferWriter](../../api/buffer-reader-writer.md). Przykład [gry typu idle](idle.md) wykorzystuje podobny zapis i odczyt danych oparty na pomiarze czasu.
