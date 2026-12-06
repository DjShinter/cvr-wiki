---
title: "05. Bloc-notes avec stockage de fichiers"
description: Un bloc-notes pour les mondes, avec saisie par événements d’interface, demande d’autorisation et enregistrement sur le disque avec FileStorage.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Réservé aux mondes, ce bloc-notes permet de retrouver le texte saisi d’une session à l’autre en l’enregistrant sur le disque. Dans le champ `TMP_InputField`, l’appel persistant associé à l’événement `onValueChanged(string)` est redirigé vers `OnTextChanged(string)`. Les boutons Enregistrer, Charger et Effacer agissent sur un fichier géré par `FileStorage`, et le chargement réinsère le texte du fichier dans le champ de saisie. À sa première exécution, le script demande l’autorisation `FileStorageApiAllowed` et un quota de 64 Kio. Si l’utilisateur refuse, le bloc-notes reste utilisable et signale le refus dans un message d’état.

## Configuration de la scène dans un monde [#scene-setup-world-context]

1. Créez un `Canvas` dont le rendu se fait dans le repère du monde.
2. Ajoutez sous le Canvas un GameObject enfant muni d’un composant `TMP_InputField` pour la saisie du texte. Activez la saisie sur plusieurs lignes si nécessaire.
3. Pour afficher une copie du texte chargé, ajoutez un GameObject enfant avec un composant `TextMeshProUGUI`. Cet affichage est facultatif.
4. Ajoutez un GameObject enfant muni d’un composant `TextMeshProUGUI` pour afficher les messages d’état.
5. Créez trois GameObjects enfants munis chacun d’un composant `Button` et nommez-les `SaveBtn`, `LoadBtn` et `ClearBtn`.
6. Ajoutez le script `Notepad` à un GameObject, puis associez le champ `Input Field` au composant `TMP_InputField`. Dans `Display Label`, renseignez le libellé qui affiche une copie du texte chargé ou laissez le champ vide. Associez le libellé d’état à `Status Label`. Le champ `File Name` contient par défaut la valeur `"notepad.txt"`.
7. Dans la liste du composant `TMP_InputField` intitulée `On Value Changed (String)`, ajoutez un appel qui cible le script `Notepad`, puis sélectionnez l’entrée dynamique `OnTextChanged` pour transmettre le texte du champ à chaque frappe.
8. Associez chaque événement `Button.OnClick ()` à la méthode correspondant au bouton, à savoir `OnSaveClicked`, `OnLoadClicked` ou `OnClearClicked`.
9. Ajoutez un `CCKWasmProjectDescriptor` sur le GameObject racine du monde.

## Code [#code]

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

L’exemple complet figure dans `examples/05_Notepad.cs`.

Parmi les liaisons de l’API TMPro figurent celles du composant `TMP_InputField`, notamment pour la propriété `text` et la méthode `SetTextWithoutNotify`. Lors d’un chargement ou d’un effacement, le script passe par `SetTextWithoutNotify` pour mettre à jour le champ de saisie sans déclencher `onValueChanged`, qui rappellerait `OnTextChanged`. Ces deux écritures exigent que le champ appartienne au même contenu que le script (portée `Self`).

## Traitement de la demande d’autorisation [#permission-flow]

1. À la première exécution, `Start` appelle `WorldPermissions.Request(...)`, ce qui ouvre la page des autorisations. L’utilisateur peut alors accepter la demande, ajuster le quota ou refuser l’accès. La demande inclut `FileStorageReadRawFiles`, car dans la version actuelle du jeu, la première tentative d’enregistrement d’un nouveau fichier lève une exception en l’absence de cette autorisation (voir [Stockage de fichiers](../file-storage.md#differences-in-the-current-game-build)). Le bloc `try`/`catch` qui encadre l’enregistrement signale cette erreur dans le libellé d’état.
2. L’hôte déclenche l’événement de jeu `OnWorldPermissionsChanged`. Le nom de la méthode suffit à la faire détecter, sans attribut. Le script relit alors la valeur de `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` et met à jour le libellé d’état.
3. Lors des sessions suivantes, le jeu charge les autorisations enregistrées dans `WasmPermissions.json` avant de lancer le script. Si l’autorisation a été accordée, `FileStorageApiAllowed` vaut donc déjà true. Le champ `permissionsRequested` sert uniquement à éviter une deuxième demande au cours de la même session.

L’utilisateur peut modifier les autorisations à tout moment dans l’interface de CVR, auquel cas le script reçoit de nouveau `OnWorldPermissionsChanged`. La page [Autorisations des mondes](../world-permissions.md) montre l’écran présenté à l’utilisateur lors de la demande.

## Organisation des fichiers sur le disque [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Chaque fichier de données contient d’abord l’en-tête `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, puis le contenu chiffré par XOR. Le jeu écrit les données dans un fichier `.part.wasmdata` et attend la fin de l’écriture pour remplacer l’ancien fichier. La page [Stockage de fichiers](../file-storage.md) présente l’API et le format complet.

## Modèle d’autorisation [#permission-model]

Seul l’éditeur de liens des mondes fournit les liaisons `FileStorage.*`, `WorldPermissions.Request` et `WorldSettings.*`. Dans un module de prop ou d’avatar, l’hôte résout ces imports avec des implémentations vides, de sorte que les appels restent sans effet et renvoient les valeurs par défaut. Dans un monde, chaque appel à `FileStorage` vérifie également l’autorisation `FileStorageApiAllowed` et le quota. Le module invité traite le texte et exécute `Encoding.UTF8.GetBytes` et `GetString` directement en C#, sans faire appel à une liaison.

## Fonctionnement en cas de refus d’autorisation [#when-permission-is-denied]

Avant d’accéder à l’API de stockage de fichiers, chaque gestionnaire vérifie de nouveau `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` et encadre l’appel par un bloc `try`/`catch`. Si l’utilisateur refuse l’autorisation ou la retire par la suite, l’interface reste utilisable, et le libellé d’état explique pourquoi la tentative d’enregistrement, de chargement ou d’effacement a échoué.

## Extensions de l’exemple [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs notes | Ajoutez une méthode `public`, `[ExternallyVisible]`, de signature `void SetFileName(string)` et reliez-la à un `TMP_Dropdown`. |
| Enregistrement automatique | Activez un indicateur de modification dans `OnTextChanged`. Dans `Update`, enregistrez le texte après une seconde sans saisie. |
| Affichage du quota | Lisez `FileStorage.GetTotalSize()` et `FileStorage.GetTotalCapacity()` toutes les quelques secondes et affichez `"Used: 12.3 KB of 64.0 KB"`. |
| Formats binaires | Préparez les données avec `WasmScripting.BufferWriter`, passez `writer.Span` à `FileStorage.WriteFile`, puis relisez-les avec `new BufferReader(file.Bytes)`. L’exemple [Jeu incrémental](world/idle.md) procède ainsi. |

La page [Redirection des événements Unity](../unity-events-rewiring.md) explique comment l’appel transmet la chaîne de caractères du champ de saisie à `OnTextChanged`.
