---
title: "05. Bloc-notes avec stockage de fichiers"
description: Un bloc-notes de monde qui enregistre le texte sur le disque via FileStorage, demande les autorisations du monde et reçoit la saisie par des événements d’interface.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Ce bloc-notes réservé aux mondes conserve le texte sur le disque entre les sessions. Un `TMP_InputField` transmet `onValueChanged(string)` à `OnTextChanged(string)` grâce à la redirection des appels persistants. Les boutons Save, Load et Clear permettent d’enregistrer, de recharger et d’effacer le texte. Le script utilise un fichier `FileStorage` et replace le texte chargé dans le champ de saisie. Au premier lancement, il demande l’autorisation `FileStorageApiAllowed` avec un quota de 64 Ko. Si l’utilisateur refuse, le bloc-notes reste utilisable et affiche un message d’état.

## Configuration de la scène (contexte de monde)

1. Placez un `Canvas` dans le repère du monde.
2. Ajoutez un enfant `TMP_InputField` pour la saisie. Vous pouvez autoriser plusieurs lignes.
3. Ajoutez un enfant `TextMeshProUGUI` pour afficher une copie du texte chargé (facultatif).
4. Ajoutez un enfant `TextMeshProUGUI` pour les messages d’état.
5. Ajoutez trois enfants `Button` nommés `SaveBtn`, `LoadBtn` et `ClearBtn`.
6. Créez un GameObject avec le script `Notepad`. Dans `Input Field`, indiquez le `TMP_InputField`. Dans `Display Label`, indiquez le libellé qui recopie le texte (ou laissez ce champ vide). Dans `Status Label`, indiquez le libellé d’état. La valeur par défaut de `File Name` est `"notepad.txt"`.
7. Sur le `TMP_InputField`, trouvez la liste `On Value Changed (String)` et ajoutez un appel qui cible `Notepad` et choisissez l’entrée dynamique `OnTextChanged`. Le texte courant est ainsi transmis à chaque frappe.
8. Configurez les boutons pour que chaque `Button.OnClick ()` appelle `OnSaveClicked`, `OnLoadClicked` ou `OnClearClicked`.
9. Placez un `CCKWasmProjectDescriptor` à la racine du monde.

## Code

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

Le fichier source est `examples/05_Notepad.cs`.

L’API TMPro exposée comprend `TMP_InputField`, dont `text` et `SetTextWithoutNotify`. Le script utilise `SetTextWithoutNotify` au chargement ou à l’effacement pour modifier le champ sans que `onValueChanged` rappelle `OnTextChanged`. Dans les deux cas, le champ doit faire partie de votre propre contenu (portée `Self`).

## Demande d’autorisation

1. Au premier lancement, `Start` appelle `WorldPermissions.Request(...)`. La page d’autorisations s’ouvre et l’utilisateur peut accepter la demande, ajuster le quota ou la refuser. La demande inclut `FileStorageReadRawFiles`, car dans la version actuelle du jeu, le premier enregistrement d’un nouveau fichier lève une exception sans cette autorisation (voir [Stockage de fichiers](../file-storage.md#differences-in-the-current-game-build)). Le bloc `try`/`catch` autour de l’enregistrement signale ce cas dans le libellé d’état.
2. L’hôte déclenche l’événement de jeu `OnWorldPermissionsChanged`. La méthode est détectée par son nom et n’a besoin d’aucun attribut. Le script relit `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` et actualise son libellé d’état.
3. Lors des sessions suivantes, les autorisations enregistrées sont relues depuis `WasmPermissions.json` avant l’exécution du script. `FileStorageApiAllowed` vaut donc déjà true. `permissionsRequested` sert uniquement à éviter de renouveler la demande au cours de la même session.

L’utilisateur peut modifier les autorisations à tout moment depuis l’interface de CVR. Le script reçoit alors de nouveau `OnWorldPermissionsChanged`. La page [Autorisations des mondes](../world-permissions.md) montre ce que voit l’utilisateur au moment de la demande.

## Organisation des fichiers sur le disque

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Chaque fichier de données commence par `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, suivi du contenu chiffré par XOR. L’écriture se fait d’abord dans un fichier `.part.wasmdata`, qui remplace l’ancien fichier une fois l’écriture terminée. La page [Stockage de fichiers](../file-storage.md) décrit l’API et le format en détail.

## Modèle d’autorisation

Les liaisons `FileStorage.*`, `WorldPermissions.Request` et `WorldSettings.*` sont disponibles uniquement dans l’éditeur de liens des mondes. Pour un module de prop ou d’avatar, l’hôte fournit des implémentations vides pour ces imports. Les appels sont alors sans effet et renvoient les valeurs par défaut. Dans un monde, chaque appel à `FileStorage` vérifie aussi `FileStorageApiAllowed` et le quota. Le traitement du texte et les appels à `Encoding.UTF8.GetBytes` et `GetString` s’exécutent directement en C# dans le module invité, sans passer par une liaison.

## Si l’autorisation est refusée

Chaque gestionnaire vérifie à nouveau `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` avant d’utiliser l’API de fichiers et encadre l’appel par un bloc `try`/`catch`. Si l’utilisateur refuse ou révoque l’autorisation, l’interface continue de fonctionner. Toute tentative d’enregistrement, de chargement ou d’effacement indique la cause du problème dans le libellé d’état.

## Pour aller plus loin

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs notes | Ajoutez une méthode `public`, `[ExternallyVisible]`, de signature `void SetFileName(string)` et reliez-la à un `TMP_Dropdown`. |
| Enregistrement automatique | Activez un indicateur de modification dans `OnTextChanged`. Dans `Update`, enregistrez le texte après une seconde sans saisie. |
| Affichage du quota | Lisez `FileStorage.GetTotalSize()` et `FileStorage.GetTotalCapacity()` toutes les quelques secondes et affichez `"Used: 12.3 KB of 64.0 KB"`. |
| Formats binaires | Préparez les données avec `WasmScripting.BufferWriter`, passez `writer.Span` à `FileStorage.WriteFile`, puis relisez-les avec `new BufferReader(file.Bytes)`. L’exemple [Jeu incrémental](world/idle.md) procède ainsi. |

La page [Redirection des événements Unity](../unity-events-rewiring.md) explique comment le texte saisi parvient à `OnTextChanged`.
