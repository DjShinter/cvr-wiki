---
title: Jeu de rôle en solo
description: Un jeu de rôle en solo pour un monde, avec des points de vie, de l’expérience, des niveaux, de l’or, une courbe de progression et des sauvegardes via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Cet exemple vous donne une base pour créer un jeu de rôle. Il propose trois boutons d’action (Attack, Heal et Rest) et quatre libellés de caractéristiques (HP, Level, XP et Gold). Le joueur monte automatiquement de niveau dès qu’il atteint un seuil d’expérience, et sa progression est enregistrée via `FileStorage`. Le stockage est propre à chaque monde et le contenu des fichiers reste sur le client local. Chaque joueur a donc sa propre sauvegarde. Vous pouvez ajouter des rencontres avec des ennemis, un inventaire et des quêtes en vous appuyant sur l’état que le script gère déjà. Le script s’exécute dans un monde, principalement parce qu’il utilise `FileStorage`.

## Configuration de la scène

Créez un Canvas dans le monde avec quatre libellés TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) et un libellé `statusLabel` pour afficher le résultat des actions.

Ajoutez trois boutons d’action (Attack, Heal et Rest) reliés à `OnAttackClicked`, `OnHealClicked` et `OnRestClicked`, ainsi qu’un bouton Reset relié à `OnResetClicked`. Les quatre méthodes sont `public` et portent l’attribut `[ExternallyVisible]`.

Ajoutez le composant `RpgGame` à la racine du monde, assignez tous les libellés et renseignez `saveFileName` (`rpg-save.bin` par défaut).

## Format de sauvegarde

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

La sauvegarde occupe 25 octets. Le script l’encode avec un `BufferWriter`, transmet `w.Span` à `FileStorage.WriteFile` et relit les données avec `new BufferReader(file.Bytes)`. Il suffit ainsi d’un appel hôte à `FileStorage` par enregistrement ou chargement.

## Courbe de progression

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

À chaque montée de niveau, le maximum de points de vie augmente de 10, les points de vie sont entièrement restaurés et le coût du niveau suivant augmente de 50 XP. Adaptez ces valeurs à votre jeu. Si un gros gain d’XP permet de franchir plusieurs seuils en un seul appel, la boucle `while` applique chaque montée de niveau.

## Conseils et erreurs courantes

Ici, chaque clic déclenche un enregistrement, car le coût est minime (25 octets par clic). En général, enregistrez uniquement quand l’état change de façon significative et évitez toute lecture ou écriture dans `Update`. Un enregistrement à chaque image épuise vite le quota sans bénéfice pour le joueur. Inutile d’appeler `FileStorage.GetTotalSize()` à chaque enregistrement pour vérifier le quota. Une écriture qui le dépasserait échoue et le bloc `catch` signale l’erreur.

`StorageReady()` vérifie à la fois `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le script envoie la demande dès que l’une des deux autorisations manque, car la version actuelle du jeu exige les deux pour créer le fichier de sauvegarde (voir [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build)).

Si la sauvegarde est corrompue, absente ou d’une autre version, repartez de zéro. Le joueur perd sa progression, mais peut continuer à jouer.

Stockez l’état dans des types primitifs. `BufferWriter` encode les `int` et les `byte` de façon compacte. Réservez donc les classes sérialisables personnalisées aux cas où elles facilitent vraiment la création du jeu. Stockez les points de vie sous forme d’entier pour éviter les erreurs de précision d’un `float` et économiser des octets. Enregistrez un instantané de l’état pour que la sauvegarde garde une taille limitée. Pour reconstituer l’historique, utilisez les événements ou des journaux séparés, car ajouter chaque action ferait grossir le fichier indéfiniment. Le module désactive la réflexion par défaut, ce qui écarte les sérialiseurs qui en dépendent, comme `Newtonsoft.Json`. Utilisez `BufferWriter` et `BufferReader`.

Pour les tirages aléatoires, utilisez `UnityEngine.Random.Range(...)` avec le nom complet de l’espace de noms, car `using System;` rend aussi `System.Random` accessible.

## Validateur

Collez `RpgGame.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Avec les contextes **Avatar** ou **Prop**, le validateur signale que `FileStorage` et `WorldPermissions` sont réservés aux mondes.

## Pistes d’extension

| Extension | Mise en œuvre |
| --- | --- |
| Inventaire | Utilisez un tableau `int[] itemIds` ou `byte[] itemCounts`. Sérialisez la longueur, puis les octets. |
| Ennemis | Reprenez la boucle de gestion des actions de `TurnBasedGame`. Ici, le monde tient le rôle du propriétaire et la logique des PNJ joue le rôle de l’adversaire. |
| Quêtes | Dans un tableau `byte[] questFlags`, changez la valeur des bits concernés quand le joueur ramasse un objet ou visite un lieu. |
| Multijoueur | L’exemple [Jeu de rôle en réseau](networked-rpg.md) montre comment adapter ce jeu à plusieurs joueurs dans un monde partagé. |

## Code source complet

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

## Voir aussi

[Stockage de fichiers](../../file-storage.md) décrit l’API de sauvegarde et [BufferReader et BufferWriter](../../api/buffer-reader-writer.md) explique comment encoder les données en binaire. L’exemple [Jeu à progression passive](idle.md) emploie un mécanisme similaire qui tient compte du temps écoulé entre l’enregistrement et le chargement.
