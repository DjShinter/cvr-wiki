---
title: RPG dla jednego gracza
description: RPG dla jednego gracza w świecie, z punktami zdrowia i doświadczenia, poziomami, złotem, rosnącymi progami awansu i zapisem przez FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Ten podstawowy szkielet RPG można rozbudować o walki z przeciwnikami, ekwipunek i zadania, korzystając ze stanu, który skrypt już przechowuje. Gra ma trzy przyciski akcji (Attack, Heal, Rest) i cztery etykiety statystyk (HP, Level, XP, Gold). Po przekroczeniu progu XP postać automatycznie awansuje na kolejny poziom, a do zapisu postępu służy `FileStorage`. Magazyn danych jest przypisany do świata, lecz zawartość plików pozostaje po stronie lokalnego klienta, więc każdy gracz ma własny zapis. Skrypt działa w świecie głównie ze względu na dostęp do `FileStorage`.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas i dodaj cztery etykiety TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) oraz etykietę `statusLabel` na komunikaty o wyniku akcji.

Dodaj przyciski Attack, Heal i Rest, a następnie przypisz im odpowiednio metody `OnAttackClicked`, `OnHealClicked` i `OnRestClicked`. Dodaj również przycisk Reset i przypisz mu metodę `OnResetClicked`. Każda z czterech metod jest `public` i ma atrybut `[ExternallyVisible]`.

Dodaj komponent `RpgGame` do obiektu głównego świata, przypisz do niego wszystkie etykiety i ustaw pole `saveFileName`, którego domyślną wartością jest `rpg-save.bin`.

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

Zapis zajmuje 25 bajtów. Dane przygotowane przez `BufferWriter` trafiają jako `w.Span` do `FileStorage.WriteFile`, a skrypt odczytuje je za pomocą `new BufferReader(file.Bytes)`. Zarówno zapisanie, jak i wczytanie stanu wymaga więc tylko jednego wywołania hosta przez `FileStorage`.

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

Przy każdym awansie maksymalne HP rośnie o 10, zdrowie wraca do pełnej wartości, a próg XP dla następnego poziomu wzrasta o 50. Dostosuj te wartości do założeń gry. Gdy nagroda w XP wystarcza do przekroczenia kilku progów, pętla `while` uwzględni każdy z tych awansów w jednym wywołaniu.

## Wskazówki i częste błędy [#tips-and-common-mistakes]

W tym przykładzie każde naciśnięcie przycisku wywołuje zapis, ponieważ koszt pojedynczej operacji jest znikomy (25 bajtów na kliknięcie). Zapisuj stan tylko po istotnych zmianach, a operacje odczytu i zapisu wykonuj poza `Update`, bo zapisywanie co klatkę szybko wyczerpie limit miejsca i niczego nie wniesie. Pomiń też sprawdzanie limitu za pomocą `FileStorage.GetTotalSize()` przy każdym zapisie. Zapis, który przekroczyłby limit, zakończy się niepowodzeniem, a blok `catch` zgłosi błąd.

`StorageReady()` sprawdza uprawnienia `FileStorageApiAllowed` i `FileStorageReadRawFiles`. Jeśli brakuje choć jednego, skrypt wysyła prośbę o dostęp, ponieważ obecny build gry wymaga obu do utworzenia pliku zapisu. Szczegóły opisuje strona [Przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build).

Jeśli plik zapisu jest uszkodzony, ma inną wersję lub nie istnieje, rozpocznij rozgrywkę od nowa. Gracz straci dotychczasowy postęp, ale nadal będzie mógł grać.

Przechowuj stan w typach prostych, bo `int` i `byte` po zapisaniu przez `BufferWriter` zajmują niewiele miejsca. Własne klasy z obsługą serializacji wprowadzaj tylko wtedy, gdy rzeczywiście ułatwiają przygotowanie zawartości gry. Zapisuj HP jako liczbę całkowitą, aby uniknąć błędów wynikających z ograniczonej precyzji typu `float` i zmniejszyć rozmiar zapisu. Utrwalaj migawkę bieżącego stanu, dzięki czemu plik nie będzie rósł bez ograniczeń jak przy dopisywaniu każdej akcji. Historię odtwarzaj ze zdarzeń lub z osobnych logów. Moduł domyślnie wyłącza refleksję, więc serializatory, które jej wymagają, takie jak `Newtonsoft.Json`, są niedostępne. Do zapisu i odczytu danych zwykle służą `BufferWriter` i `BufferReader`.

Do losowania użyj `UnityEngine.Random.Range(...)`, podając pełną nazwę metody, ponieważ dyrektywa `using System;` udostępnia też `System.Random`.

## Walidator [#validator]

Wklej zawartość pliku `RpgGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. W kontekście **Avatar** lub **Prop** walidator wskaże, że `FileStorage` i `WorldPermissions` są dostępne wyłącznie w światach.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Jak to zrobić |
| --- | --- |
| Ekwipunek | Użyj tablicy `int[] itemIds` lub `byte[] itemCounts`. Zapisz najpierw długość tablicy, a potem bajty. |
| Przeciwnicy | Użyj pętli zarządzania stanem na wzór `TurnBasedGame`, w której świat pełni rolę właściciela, a ruchy przeciwnika wyznacza logika NPC. |
| Zadania | Użyj tablicy `byte[] questFlags` i zmieniaj odpowiednie bity po podniesieniu przedmiotu albo odwiedzeniu miejsca. |
| Tryb wieloosobowy | [Sieciowe RPG](networked-rpg.md) pokazuje, jak rozbudować ten przykład, by wiele osób mogło grać razem w jednym świecie. |

## Pełny kod źródłowy [#full-source]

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

## Powiązane strony [#related]

Strona [Przechowywanie plików](../../file-storage.md) opisuje API zapisu, a [BufferReader i BufferWriter](../../api/buffer-reader-writer.md) omawia sposób pakowania danych w formacie binarnym. Przykład [gry typu idle](idle.md) wykorzystuje podobny mechanizm zapisywania i wczytywania stanu, oparty na upływie czasu.
