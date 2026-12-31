---
title: Jeu de rôle en solo
description: Un jeu de rôle solo pour les mondes, avec des points de vie, des XP, des niveaux, de l’or, une courbe de progression et des sauvegardes avec FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Ce jeu de rôle minimal sert de base à un projet plus complet. Il comprend trois boutons d’action (Attack, Heal, Rest), quatre libellés de caractéristiques (HP, Level, XP, Gold), une montée de niveau automatique dès que les XP dépassent un seuil et des sauvegardes gérées par `FileStorage`. Le stockage est associé au monde, mais le contenu des fichiers est propre à chaque client local. Chaque joueur dispose ainsi de sa propre sauvegarde. Le script gère déjà un état sur lequel peuvent s’appuyer des combats contre des ennemis, un inventaire et des quêtes. Il fonctionne uniquement dans un monde, car il nécessite `FileStorage`. Dans un prop, les appels de sauvegarde restent sans effet.

## Configuration de la scène [#scene-setup]

Créez un Canvas dans le monde avec quatre libellés TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) et un libellé `statusLabel` pour afficher le résultat des actions.

Ajoutez trois boutons d’action (Attack, Heal et Rest) associés respectivement à `OnAttackClicked`, `OnHealClicked` et `OnRestClicked`, ainsi qu’un bouton Reset associé à `OnResetClicked`. Les quatre méthodes sont `public` et portent l’attribut `[ExternallyVisible]`.

Placez le composant `RpgGame` sur un GameObject du monde, glissez tous les libellés dans les champs correspondants et renseignez `Save File Name` (`rpg-save.bin` par défaut).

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

La sauvegarde occupe 25 octets. Le script l’encode avec un `BufferWriter`, transmet `w.Span` à `FileStorage.WriteFile` et relit les données avec `new BufferReader(file.Bytes)`. L’enregistrement et le chargement nécessitent ainsi chacun un seul appel à `FileStorage`.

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

À chaque montée de niveau, le maximum de points de vie augmente de 10, le joueur récupère tous ses points de vie et le seuil d’XP du niveau suivant augmente de 50. Adaptez ces valeurs aux besoins du jeu. La boucle `while` est importante lorsqu’un gain conséquent d’XP permet de franchir plusieurs seuils en un seul appel, car elle applique chaque montée de niveau.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Dans cet exemple, chaque clic sur un bouton déclenche une sauvegarde, puisque le coût est négligeable (25 octets par clic). En général, réservez les sauvegardes aux changements d’état significatifs et évitez toute lecture ou écriture dans `Update`. Enregistrer à chaque image entraîne une écriture sur le disque à chaque image, ce qui augmente le temps de traitement de l’image et entame le budget de temps du script. Le quota porte uniquement sur la taille des fichiers. Réécrire constamment le même petit fichier ne suffit donc jamais à le remplir. Évitez également d’appeler `FileStorage.GetTotalSize()` à chaque sauvegarde pour vérifier le quota. Une écriture qui le dépasserait échoue et le bloc `catch` signale l’erreur.

`StorageReady()` vérifie les autorisations `FileStorageApiAllowed` et `FileStorageReadRawFiles`. La demande est envoyée dès que l’une d’elles manque, car la version actuelle du jeu exige les deux pour créer le fichier de sauvegarde (voir [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build)).

Si la sauvegarde est corrompue, absente ou d’une autre version, repartez de l’état initial. Le joueur perd sa progression, mais le jeu reste jouable.

Représentez l’état avec des types primitifs. `int` et `byte` sont encodés de façon compacte avec `BufferWriter`. Réservez donc les classes sérialisables personnalisées aux cas où elles facilitent réellement la création du jeu, et stockez les points de vie sous forme d’entier plutôt que de `float` pour éviter les erreurs de précision et économiser des octets. Enregistrez un instantané de l’état pour que la taille de la sauvegarde reste limitée (un format qui ajoute chaque action au fichier grossirait sans limite), puis reconstituez l’historique à partir d’événements ou de journaux séparés. Les sérialiseurs qui utilisent la réflexion, comme `Newtonsoft.Json`, nécessitent de cocher Enable Reflection sur un composant `CCK Wasm Project Descriptor`. `BufferWriter` et `BufferReader` sont les outils habituellement utilisés.

Pour les tirages aléatoires, utilisez `UnityEngine.Random.Range(...)` en indiquant l’espace de noms complet, puisque `using System;` rend aussi `System.Random` accessible.

## Test du jeu [#test-it]

1. Utilisez Build & Test dans l’outil de compilation du CCK et acceptez la demande d’autorisation en activant File Storage et Read User Files.
2. Appuyez plusieurs fois sur Attack jusqu’à monter de niveau, puis sur Heal et Rest.
3. Rejoignez de nouveau le monde. Le niveau, les XP et l’or sont restaurés à partir de la sauvegarde.
4. Appuyez sur Reset pour recommencer. Pour afficher de nouveau la demande d’autorisation, supprimez le fichier `WasmPermissions.json` du monde comme indiqué dans [05. Bloc-notes avec stockage de fichiers](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validateur [#validator]

Collez `RpgGame.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Dans les contextes **Avatar** et **Prop**, il signale que `FileStorage` et `WorldPermissions` sont réservés aux mondes.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Inventaire | Un tableau `int[] itemIds` ou `byte[] itemCounts`. Sérialisez sa longueur, puis les octets. |
| Ennemis | Une boucle de gestion de l’autorité sur le modèle de `TurnBasedGame`, où le monde tient le rôle de « propriétaire » et la logique des PNJ celui de l’« ennemi ». |
| Quêtes | Un tableau `byte[] questFlags` dans lequel des bits précis changent de valeur lorsqu’un joueur ramasse un objet ou visite un lieu. |
| Multijoueur | L’exemple [Jeu de rôle en réseau](networked-rpg.md) montre comment adapter ce jeu à plusieurs joueurs dans un monde partagé. |

## Code source complet [#full-source]

Le fichier est également disponible au téléchargement sous [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

## Voir aussi [#related]

La page [Stockage de fichiers](../../file-storage.md) décrit l’API de sauvegarde et [BufferReader et BufferWriter](../../api/buffer-reader-writer.md) présente l’encodage binaire. Le [jeu à progression passive](idle.md) utilise un mécanisme similaire de sauvegarde et de chargement qui tient compte du temps écoulé.
