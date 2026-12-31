---
title: Jeu à progression passive
description: Un jeu à progression passive pour les mondes, dans lequel les ressources s’accumulent en l’absence du joueur et l’état est sauvegardé avec FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

Dans ce jeu à progression passive, le joueur gagne `perSecond` unités de ressources par seconde, même lorsqu’il a quitté le monde. À son retour, le script calcule la progression hors ligne à partir d’un horodatage Unix en millisecondes enregistré dans la sauvegarde. Les données sont encodées dans un format binaire compact avec `BufferWriter` et `BufferReader`, puis stockées avec `FileStorage`. Le script nécessite donc l’autorisation de monde `FileStorageApiAllowed` ainsi que `FileStorageReadRawFiles` dans la version actuelle du jeu. Il fonctionne uniquement dans un monde, car `FileStorage` et `WorldPermissions` sont réservés aux mondes. Dans un prop, les appels restent sans effet.

## Configuration de la scène [#scene-setup]

1. Créez un Canvas dans le repère du monde avec deux libellés `TextMeshProUGUI`, l’un pour les ressources et l’autre pour les messages d’état.
2. Ajoutez trois boutons, Save, Load et Reset, puis associez leur événement On Click () respectivement à `OnSaveClicked`, `OnLoadClicked` et `OnResetClicked`.
3. Ajoutez un composant `Idle` à un GameObject du monde, glissez les libellés dans les champs `Resource Label` et `Status Label`, puis réglez `Per Second` sur le rythme de production souhaité. Conservez la même valeur dans `Save File Name` (`idle-save.bin` par défaut), car toute modification entraîne la création d’une nouvelle sauvegarde.

## Format de sauvegarde [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Chaque sauvegarde occupe 17 octets. L’encodage se fait dans le script, de sorte que l’enregistrement nécessite seulement un appel à `FileStorage.WriteFile(saveFileName, w.Span)` et le chargement un appel à `FileStorage.ReadFile`.

## Progression hors ligne [#offline-progress]

Le principe consiste à sauvegarder ensemble `(resources, lastTickUnixMs)` pour conserver à la fois la quantité de ressources et la date à laquelle elle a été calculée. Au chargement, le script suit ces étapes.

1. Lisez la paire `(resources, lastTickUnixMs)` enregistrée.
2. Calculez la durée de l’absence avec `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Ajoutez les ressources produites avec `resources += offlineSeconds * perSecond`.
4. Actualisez l’horodatage avec `lastTickUnixMs = now`.

La boucle `Update` gère ensuite uniquement la progression pendant la présence du joueur, en accumulant les ressources en temps réel depuis la dernière mise à jour.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Pour mesurer le temps écoulé, utilisez `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, qui fournit l’heure UTC réelle dans les scripts. `Time.time` ne convient pas ici, car cette valeur mesure le temps depuis le lancement du jeu et ne tient pas compte de l’absence du joueur.

Réservez les sauvegardes aux événements ponctuels, comme un clic sur un bouton ou l’achat d’une amélioration. Évitez toute écriture à chaque image. `FileStorage.WriteFile` réécrit le fichier entier et sa taille entre dans le calcul du quota. Les scripts ne reçoivent jamais `OnApplicationQuit`. Un bouton de sauvegarde ou un enregistrement toutes les quelques minutes constitue donc une solution fiable.

Placez un octet de version au début de la sauvegarde. Il permet de convertir les anciennes sauvegardes sans intervention du joueur lorsque le format évolue, et ainsi de préserver sa progression. Évitez JSON, car les sérialiseurs qui utilisent la réflexion nécessitent de cocher Enable Reflection sur un composant `CCK Wasm Project Descriptor`, et le traitement d’un bloc binaire de 17 octets coûte bien moins cher que l’analyse de texte. Stockez les ressources dans un `double` ou un type entier, car un `float` perd en précision au-delà d’environ 16 millions.

Avant tout accès à un fichier, vérifiez le résultat de `StorageReady()`, qui contrôle les autorisations `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le jeu reste ainsi utilisable dans un monde qui vient d’être créé ou lorsque le joueur refuse l’accès. Gérez aussi l’absence de fichier. Au premier lancement, le joueur n’a pas encore de sauvegarde. Vérifiez donc son existence avec `FileExists` et initialisez l’état si nécessaire, car dans la version actuelle du jeu, `ReadFile` lève une exception si le fichier est absent au lieu de renvoyer un `CVRFile` vide. Le script envoie la demande dès que l’une des deux autorisations manque, puisque cette version du jeu nécessite les deux pour créer le fichier de sauvegarde (voir [Stockage de fichiers](../../file-storage.md#differences-in-the-current-game-build)).

## Test du jeu [#test-it]

1. Utilisez Build & Test dans l’outil de compilation du CCK. Acceptez la demande d’autorisation en activant File Storage et Read User Files, puis observez l’accumulation des ressources.
2. Appuyez sur Save, quittez le monde, attendez une minute, puis revenez. Les ressources accumulées pendant l’absence sont prises en compte.
3. Appuyez sur Reset pour supprimer la sauvegarde. Pour afficher de nouveau la demande d’autorisation, supprimez le fichier `WasmPermissions.json` du monde comme indiqué dans [05. Bloc-notes avec stockage de fichiers](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validateur [#validator]

Collez `Idle.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Dans les contextes **Avatar** et **Prop**, il signale que `FileStorage` et `WorldPermissions` sont réservés aux mondes.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs types de ressources | Encodez le nombre de types sur un octet, suivi d’une paire `(tag, value)` par type. |
| Gain de ressources au clic | Associez cet exemple au [jeu de clics](clicker.md). `OnClicked` ajoute une quantité fixe de ressources tandis que `Update` poursuit leur production passive. |
| Améliorations qui multiplient `perSecond` | Enregistrez les niveaux achetés dans un `int[]` et recalculez le rythme de production au chargement. |
| Classement | Diffusez `resources` de temps à autre avec `Networking.SendMessage` et indiquez pour chaque entrée le nom de l’expéditeur obtenu avec `GetUsername()`. |

## Code source complet [#full-source]

Le fichier est également disponible au téléchargement sous [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

La page [Stockage de fichiers](../../file-storage.md) décrit l’API de sauvegarde, [Autorisations des mondes](../../world-permissions.md) détaille le déroulement des demandes d’autorisation et [BufferReader et BufferWriter](../../api/buffer-reader-writer.md) présente l’encodage binaire.
