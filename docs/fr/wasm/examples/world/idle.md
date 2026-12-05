---
title: Jeu à progression passive
description: Un jeu de monde qui continue à générer des ressources en l’absence du joueur et enregistre son état avec FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Dans ce jeu à progression passive, vous gagnez `perSecond` ressources par seconde, même en dehors du monde. À votre retour, le script calcule la progression hors ligne à partir d’un horodatage Unix enregistré en millisecondes. Il utilise `BufferWriter` et `BufferReader` pour écrire et lire une sauvegarde binaire compacte et `FileStorage` pour la stocker. Il lui faut donc l’autorisation de monde `FileStorageApiAllowed`, ainsi que `FileStorageReadRawFiles` dans la version actuelle du jeu. Le script s’exécute uniquement dans un monde, car les liaisons de `FileStorage` et de `WorldPermissions` sont réservées aux mondes.

## Configuration de la scène

Créez un Canvas dans le monde avec `resourceLabel` (TMP) et `statusLabel` (TMP), et trois boutons (Save, Load et Reset) reliés aux méthodes marquées `[ExternallyVisible]` `OnSaveClicked`, `OnLoadClicked` et `OnResetClicked`.

Ajoutez un composant `Idle` à la racine du monde. Assignez les champs TMP, réglez `perSecond` au rythme voulu et donnez à `saveFileName` un chemin fixe (`idle-save.bin` par défaut).

## Format de sauvegarde

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Chaque sauvegarde occupe 17 octets. Le module invité effectue lui-même l’encodage. Le script ne fait donc qu’un appel hôte à `FileStorage.WriteFile(saveFileName, w.Span)` à l’enregistrement et un appel à `FileStorage.ReadFile` au chargement.

## Progression hors ligne

Enregistrez `(resources, lastTickUnixMs)` ensemble pour savoir à quel moment la quantité de ressources a été sauvegardée. Au chargement, le script suit ces étapes.

1. Lisez la paire `(resources, lastTickUnixMs)` enregistrée.
2. Calculez le temps écoulé avec `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Ajoutez les ressources accumulées avec `resources += offlineSeconds * perSecond`.
4. Mettez à jour l’horodatage avec `lastTickUnixMs = now`.

La boucle `Update` gère ensuite la progression pendant que le joueur est en ligne. Elle ajoute les ressources en temps réel d’après le temps écoulé depuis la dernière mise à jour.

## Conseils et erreurs courantes

Pour mesurer le temps réel, utilisez `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Le module lit l’horloge via WASI, ce qui lui donne l’heure UTC correcte dans le bac à sable. `Time.time` repart de zéro au changement de scène et n’avance pas en l’absence du joueur.

Enregistrez lors d’événements ponctuels, par exemple quand le joueur appuie sur un bouton, achète une amélioration ou quitte le jeu. `FileStorage.WriteFile` est un appel hôte soumis à un quota qui réécrit le fichier en entier. Évitez donc de l’appeler à chaque image.

Placez un octet de version au début de la sauvegarde. Cet octet vous permet de migrer les anciennes sauvegardes en arrière-plan si vous changez leur structure. Utilisez le format binaire. La réflexion, dont dépendent certains sérialiseurs JSON, est désactivée par défaut dans le module. Un bloc binaire de 17 octets coûte aussi bien moins cher à lire que du texte. Conservez les ressources dans un `double` ou un type entier, car un `float` perd en précision au-delà d’environ 16 millions.

Avant chaque accès aux fichiers, appelez `StorageReady()` pour vérifier `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le jeu reste ainsi utilisable dans un monde qui vient d’être créé ou si l’utilisateur refuse. Au premier lancement, le joueur n’a pas encore de sauvegarde. Vérifiez donc `FileExists` et démarrez avec un état neuf si le fichier manque. Dans la version actuelle du jeu, `ReadFile` lève une exception quand le fichier manque au lieu de renvoyer un `CVRFile` vide. Le script demande les autorisations si l’un des deux indicateurs manque, car la version actuelle du jeu exige les deux pour créer le fichier (voir [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build)).

## Validateur

Collez `Idle.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Avec les contextes **Avatar** ou **Prop**, le validateur signale que `FileStorage` et `WorldPermissions` sont réservés aux mondes.

## Pistes d’extension

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs types de ressources | Écrivez le nombre de types sur un octet, puis une paire `(tag, value)` par type. |
| Gain de ressources au clic | Combinez cet exemple avec le [jeu de clics](clicker.md). `OnClicked` ajoute une quantité fixe, tandis que `Update` continue à générer les ressources automatiquement. |
| Améliorations qui multiplient `perSecond` | Stockez les niveaux achetés dans un `int[]` et recalculez le rythme au chargement. |
| Classement | Diffusez `resources` de temps à autre avec `Networking.SendMessage` et indiquez pour chaque entrée le nom fourni par `GetUsername()` sur l’expéditeur. |

## Code source complet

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

## Voir aussi

La page [Stockage de fichiers](../../file-storage.md) décrit l’API de sauvegarde, la page [Autorisations des mondes](../../world-permissions.md) explique comment les demander et la page [BufferReader et BufferWriter](../../api/buffer-reader-writer.md) détaille l’encodage binaire.
