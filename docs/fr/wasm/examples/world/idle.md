---
title: Jeu à progression passive
description: Dans ce jeu à progression passive pour les mondes, les ressources s’accumulent même en l’absence du joueur et la progression est sauvegardée avec FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Les ressources s’accumulent au rythme de `perSecond` unités par seconde, même lorsque le joueur a quitté le monde. À son retour, le script calcule la progression hors ligne à partir de l’horodatage Unix sauvegardé en millisecondes. Il encode et décode l’état avec `BufferWriter` et `BufferReader` dans un format binaire compact. Le stockage de la sauvegarde avec `FileStorage` exige l’autorisation de monde `FileStorageApiAllowed` et, dans la version actuelle du jeu, `FileStorageReadRawFiles`. Comme les liaisons de `FileStorage` et de `WorldPermissions` sont réservées aux mondes, le script s’exécute uniquement dans ce contexte.

## Configuration de la scène [#scene-setup]

Sur un Canvas dans le monde, créez les deux textes TMP `resourceLabel` et `statusLabel`, puis ajoutez trois boutons, « Enregistrer », « Charger » et « Réinitialiser ». Reliez-les respectivement aux méthodes qui portent l’attribut `[ExternallyVisible]`, à savoir `OnSaveClicked`, `OnLoadClicked` et `OnResetClicked`.

Placez un composant `Idle` à la racine du monde et renseignez les champs TMP. Réglez `perSecond` sur le nombre de ressources à produire par seconde, puis choisissez pour `saveFileName` un chemin qui reste le même d’une session à l’autre (`idle-save.bin` par défaut).

## Format de sauvegarde [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Chaque sauvegarde tient sur 17 octets. Comme le module invité se charge de l’encodage, il suffit d’un appel à l’hôte pour l’enregistrement, `FileStorage.WriteFile(saveFileName, w.Span)`, et d’un autre pour le chargement, `FileStorage.ReadFile`.

## Progression hors ligne [#offline-progress]

Enregistrez la paire `(resources, lastTickUnixMs)` pour associer la quantité de ressources à la date de la dernière mise à jour. Le calcul de la progression au chargement suit quatre étapes.

1. Récupérez la paire `(resources, lastTickUnixMs)` dans la sauvegarde.
2. Calculez la durée de l’absence en secondes avec `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Ajoutez les ressources produites pendant cette absence avec `resources += offlineSeconds * perSecond`.
4. Fixez l’horodatage à l’instant présent avec `lastTickUnixMs = now`.

La boucle `Update` prend ensuite le relais pendant que le joueur est en ligne et ajoute les ressources en temps réel selon la durée écoulée depuis la dernière mise à jour.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Pour mesurer le temps écoulé, utilisez `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Le module accède à l’horloge via WASI et obtient ainsi l’heure UTC correcte dans le bac à sable. `Time.time` ne convient pas à ce calcul, car cette valeur repart de zéro au chargement d’une scène et reste figée en l’absence du joueur.

Réservez les sauvegardes aux événements ponctuels, par exemple lorsque le joueur appuie sur un bouton, obtient une amélioration ou quitte le jeu. Évitez toute écriture à chaque image, puisque l’appel à l’hôte `FileStorage.WriteFile` réécrit le fichier entier et qu’il est soumis à un quota.

Placez un octet de version en tête de chaque sauvegarde. En cas de changement de format, cet octet permet de convertir les sauvegardes existantes sans intervention du joueur ni perte de progression. Évitez JSON. Par défaut, le module désactive la réflexion dont dépendent certains sérialiseurs JSON. De plus, la lecture d’un bloc binaire de 17 octets coûte bien moins cher que l’analyse de texte. Stockez la quantité de ressources dans un `double` ou un type entier, car un `float` perd en précision au-delà d’environ 16 millions.

Avant tout accès à un fichier, vérifiez le résultat de `StorageReady()`, qui contrôle `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le jeu reste ainsi utilisable dans un monde qui vient d’être créé ou lorsque l’utilisateur refuse l’accès. Vérifiez la présence d’une sauvegarde avec `FileExists` et initialisez l’état du joueur si le fichier est absent, comme au premier lancement. Dans la version actuelle du jeu, un appel à `ReadFile` sur un fichier absent lève une exception au lieu de renvoyer un `CVRFile` vide. Comme la création du fichier de sauvegarde exige les deux autorisations dans cette version, le script envoie la demande dès que l’un des deux indicateurs manque. Ce comportement est détaillé dans la page [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build).

## Validateur [#validator]

Dans le [validateur](../../validator.mdx), sélectionnez le contexte **World** et collez le contenu de `Idle.cs`. Dans les contextes **Avatar** et **Prop**, le validateur signale que les liaisons de `FileStorage` et de `WorldPermissions` sont réservées aux mondes.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs types de ressources | Écrivez le nombre de types sur un octet, puis une paire `(tag, value)` par type. |
| Gain de ressources au clic | Combinez cet exemple avec le [jeu de clics](clicker.md). `OnClicked` ajoute une quantité fixe, tandis que `Update` continue à générer les ressources automatiquement. |
| Améliorations qui multiplient `perSecond` | Stockez les niveaux achetés dans un `int[]` et recalculez le rythme au chargement. |
| Classement | Diffusez `resources` de temps à autre avec `Networking.SendMessage` et indiquez pour chaque entrée le nom fourni par `GetUsername()` sur l’expéditeur. |

## Code source complet [#full-source]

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

## Voir aussi [#related]

L’API utilisée pour les sauvegardes est décrite dans la page [Stockage de fichiers](../../file-storage.md), tandis que le déroulement des demandes d’accès est détaillé dans la page [Autorisations des mondes](../../world-permissions.md). Les fonctions d’encodage binaire figurent dans la référence de [BufferReader et BufferWriter](../../api/buffer-reader-writer.md).
