---
title: Jeu de rôle en solo
description: Un jeu de rôle en solo à intégrer dans un monde, avec des points de vie, des points d’expérience, des niveaux, de l’or, une courbe de progression et des sauvegardes gérées par FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Cette base de jeu de rôle réunit trois boutons d’action (Attack, Heal et Rest) et quatre libellés pour les caractéristiques (HP, Level, XP et Gold). Le joueur monte automatiquement de niveau dès que ses points d’expérience atteignent le seuil requis, et le script enregistre sa progression avec `FileStorage`. Le stockage est associé au monde, mais le contenu des fichiers est propre à chaque client local, de sorte que chaque joueur a sa propre sauvegarde. L’état que gère déjà le script peut servir de base à des rencontres avec des ennemis, à un inventaire ou à des quêtes. Le script s’exécute dans un monde avant tout parce qu’il a besoin de `FileStorage`.

## Configuration de la scène [#scene-setup]

Dans le monde, créez un Canvas comportant quatre libellés TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) ainsi que `statusLabel`, qui affiche le résultat des actions.

Ajoutez les boutons d’action Attack, Heal et Rest, puis reliez-les respectivement à `OnAttackClicked`, `OnHealClicked` et `OnRestClicked`. Prévoyez aussi un bouton Reset relié à `OnResetClicked`. Chacune de ces quatre méthodes est `public` et porte l’attribut `[ExternallyVisible]`.

Placez le composant `RpgGame` à la racine du monde, puis associez-lui tous les libellés et renseignez `saveFileName` (`rpg-save.bin` par défaut).

## Format de sauvegarde [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Pour enregistrer la sauvegarde de 25 octets, le script l’encode avec un `BufferWriter` avant de passer `w.Span` à `FileStorage.WriteFile`. Au chargement, il lit les données avec `new BufferReader(file.Bytes)`. L’enregistrement et le chargement nécessitent donc chacun un seul appel à l’hôte via `FileStorage`.

## Courbe de progression [#level-up-curve]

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

À chaque montée de niveau, le maximum de points de vie augmente de 10, le joueur récupère tous ses points de vie et le seuil du niveau suivant augmente de 50 XP. Ajustez ces valeurs aux besoins du jeu. Lorsqu’un gain d’XP suffit à franchir plusieurs seuils en un seul appel, la boucle `while` applique toutes les montées de niveau correspondantes.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Dans cet exemple, chaque clic déclenche une sauvegarde, car une écriture de 25 octets coûte peu. En règle générale, réservez les sauvegardes aux changements significatifs de l’état et évitez toute lecture ou écriture dans `Update`, puisqu’une sauvegarde à chaque image épuise rapidement le quota sans rien apporter au jeu. Évitez aussi d’appeler `FileStorage.GetTotalSize()` à chaque sauvegarde pour vérifier le quota. Toute écriture qui le dépasserait échoue et le bloc `catch` signale l’erreur.

La méthode `StorageReady()` vérifie les autorisations `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Si l’une d’elles manque, le script envoie la demande d’autorisation, car la version actuelle du jeu exige les deux pour créer le fichier de sauvegarde. Ce comportement est détaillé dans [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build).

Repartez d’un état initial si la sauvegarde est corrompue, si elle manque ou si elle correspond à une autre version. Le joueur perd alors sa progression, mais le jeu reste jouable.

Utilisez des types primitifs pour représenter l’état, puisque `BufferWriter` encode les `int` et les `byte` sous une forme compacte, et réservez les classes sérialisables personnalisées aux cas où elles facilitent réellement la création du jeu. Représentez les points de vie par un entier pour éviter les erreurs de précision d’un `float` et économiser des octets. Pour limiter la taille de la sauvegarde, enregistrez un instantané de l’état. Un format qui ajoute chaque action au fichier, par exemple, grossirait sans limite. Reconstituez l’historique à partir des événements ou de journaux séparés. Comme le module désactive la réflexion par défaut, les sérialiseurs qui en dépendent, comme `Newtonsoft.Json`, sont inutilisables. Utilisez les outils habituels, `BufferWriter` et `BufferReader`.

Pour effectuer un tirage aléatoire, qualifiez l’appel avec son espace de noms en écrivant `UnityEngine.Random.Range(...)`, puisque `using System;` rend aussi `System.Random` accessible.

## Validateur [#validator]

Collez `RpgGame.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Dans les contextes **Avatar** et **Prop**, le validateur signale que `FileStorage` et `WorldPermissions` sont réservés aux mondes.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Inventaire | Utilisez un tableau `int[] itemIds` ou `byte[] itemCounts`. Sérialisez la longueur, puis les octets. |
| Ennemis | Reprenez la boucle de gestion des actions de `TurnBasedGame`. Ici, le monde tient le rôle du propriétaire et la logique des PNJ joue le rôle de l’adversaire. |
| Quêtes | Dans un tableau `byte[] questFlags`, changez la valeur des bits concernés quand le joueur ramasse un objet ou visite un lieu. |
| Multijoueur | L’exemple [Jeu de rôle en réseau](networked-rpg.md) montre comment adapter ce jeu à plusieurs joueurs dans un monde partagé. |

## Code source complet [#full-source]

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

## Ressources connexes [#related]

La page [Stockage de fichiers](../../file-storage.md) décrit l’API utilisée pour les sauvegardes, tandis que [BufferReader et BufferWriter](../../api/buffer-reader-writer.md) détaille l’encodage binaire. Le [jeu à progression passive](idle.md) repose sur un mécanisme comparable d’enregistrement et de chargement, qui tient compte du temps écoulé.
