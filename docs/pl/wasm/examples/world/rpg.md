---
title: Gra RPG dla jednego gracza
description: Gra RPG dla jednego gracza w świecie, z HP, XP, poziomami, złotem, rosnącymi progami awansu i zapisem przez FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

To prosty szkielet gry RPG, który możesz rozbudować. Ma trzy przyciski akcji (Attack, Heal, Rest) i cztery etykiety statystyk (HP, Level, XP, Gold). Postać automatycznie awansuje po osiągnięciu progu XP, a postęp jest zapisywany przez `FileStorage`. Pliki są przypisane do świata i przechowywane lokalnie u każdego klienta, więc każdy gracz ma własny zapis. Na bazie stanu, który skrypt już śledzi, możesz dodać walki z przeciwnikami, ekwipunek i zadania. Skrypt działa w świecie głównie dlatego, że potrzebuje `FileStorage`.

## Konfiguracja sceny

Utwórz w świecie Canvas z czterema etykietami TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) i etykietą `statusLabel` do wyświetlania wyników akcji.

Dodaj przyciski Attack, Heal i Rest, po czym podepnij je kolejno do `OnAttackClicked`, `OnHealClicked` i `OnRestClicked`. Dodaj też przycisk Reset i podepnij go do `OnResetClicked`. Wszystkie cztery metody są `public` i mają atrybut `[ExternallyVisible]`.

Dodaj komponent `RpgGame` do głównego obiektu świata, przypisz wszystkie etykiety i ustaw `saveFileName` (domyślnie `rpg-save.bin`).

## Format zapisu

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Zapis zajmuje 25 bajtów. `BufferWriter` przygotowuje dane, które trafiają jako `w.Span` do `FileStorage.WriteFile`. Do odczytu służy `new BufferReader(file.Bytes)`. Każdy zapis i każdy odczyt wymaga więc jednego wywołania hosta przez `FileStorage`.

## Progi awansu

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

Każdy awans zwiększa maksymalne HP o 10, uzupełnia HP do pełna i podnosi próg XP następnego poziomu o 50. Dostosuj te liczby do swojej gry. Pętla `while` przydaje się, gdy duża nagroda XP wystarcza na kilka awansów naraz. Dzięki niej skrypt w jednym wywołaniu uwzględnia każdy zdobyty poziom.

## Wskazówki i częste błędy

W tym przykładzie każde naciśnięcie przycisku uruchamia zapis, bo koszt jest znikomy (25 bajtów raz na kliknięcie). Zapisuj tylko po istotnych zmianach stanu i trzymaj odczyt oraz zapis poza `Update`. Zapisywanie co klatkę szybko wyczerpie limit i niczego nie da. Nie wywołuj też `FileStorage.GetTotalSize()` przed każdym zapisem, żeby sprawdzić limit. Próba zapisu ponad limit kończy się niepowodzeniem i zostanie zgłoszona w bloku `catch`.

`StorageReady()` sprawdza `FileStorageApiAllowed` i `FileStorageReadRawFiles`. Gdy któregokolwiek z tych uprawnień brakuje, skrypt wysyła prośbę o dostęp. W obecnej kompilacji gry utworzenie pliku zapisu wymaga obu uprawnień (zobacz [przechowywanie plików](../../file-storage.md#differences-in-the-current-game-build)).

Jeśli zapis jest uszkodzony, ma inną wersję lub go brakuje, zacznij od nowa. Gracz straci postęp, ale nadal będzie mógł grać.

Przechowuj stan w typach prostych. Wartości `int` i `byte` zajmują niewiele miejsca po zapisaniu przez `BufferWriter`, więc dodawaj własne klasy z obsługą serializacji tylko wtedy, gdy rzeczywiście ułatwiają pracę nad grą. Przechowuj HP jako liczbę całkowitą zamiast `float`, żeby uniknąć błędów precyzji i oszczędzić miejsce. Zapisuj migawkę bieżącego stanu, aby plik nie rósł bez końca, jak przy dopisywaniu każdej akcji. Historię odtwarzaj ze zdarzeń lub z osobnych logów. Moduł domyślnie wyłącza refleksję, więc serializatory, które na niej polegają, takie jak `Newtonsoft.Json`, odpadają. Zwykle wystarczą `BufferWriter` i `BufferReader`.

Do losowania użyj `UnityEngine.Random.Range(...)` z pełną przestrzenią nazw, bo `using System;` udostępnia także `System.Random`.

## Walidator

Wklej `RpgGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. W kontekście **Avatar** lub **Prop** walidator zgłosi, że `FileStorage` i `WorldPermissions` są dostępne tylko w świecie.

## Rozszerzenia

| Rozszerzenie | Jak to zrobić |
| --- | --- |
| Ekwipunek | Użyj tablicy `int[] itemIds` lub `byte[] itemCounts`. Zapisz najpierw długość tablicy, a potem bajty. |
| Przeciwnicy | Użyj pętli zarządzania stanem na wzór `TurnBasedGame`, w której świat pełni rolę właściciela, a ruchy przeciwnika wyznacza logika NPC. |
| Zadania | Użyj tablicy `byte[] questFlags` i zmieniaj odpowiednie bity po podniesieniu przedmiotu albo odwiedzeniu miejsca. |
| Tryb wieloosobowy | [Sieciowe RPG](networked-rpg.md) pokazuje, jak rozbudować ten przykład, by wiele osób mogło grać razem w jednym świecie. |

## Pełny kod źródłowy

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

## Powiązane strony

[Przechowywanie plików](../../file-storage.md) opisuje API zapisu, a [BufferReader i BufferWriter](../../api/buffer-reader-writer.md) wyjaśnia, jak pakować dane w formacie binarnym. [Gra typu idle](idle.md) korzysta z podobnego sposobu zapisywania i odczytywania stanu, opartego na upływie czasu.
