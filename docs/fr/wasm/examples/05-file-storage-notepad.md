---
title: "05. Bloc-notes avec stockage de fichiers"
description: "Bloc-notes de monde : enregistre le texte sur disque avec FileStorage, demande des autorisations de monde et reçoit la saisie par événements d’interface."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Ce bloc-notes conserve du texte sur l’ordinateur du joueur d’une visite à l’autre. Le joueur saisit du texte dans un `TMP_InputField`. Les boutons Enregistrer, Charger et Effacer permettent respectivement d’écrire le texte dans un fichier géré par `FileStorage`, de le relire et de supprimer le fichier. Au premier chargement, le script demande au joueur l’autorisation de stocker des fichiers avec un quota de 64 Kio. Il continue de fonctionner en cas de refus et affiche un message d’état. Le stockage de fichiers est réservé aux mondes.

## Configuration de la scène [#scene-setup]

1. Créez un `Canvas` dans le repère du monde.
2. Ajoutez un enfant avec un composant `TMP_InputField` pour la saisie. La saisie sur plusieurs lignes est facultative.
3. Ajoutez un enfant avec un composant `TextMeshProUGUI` pour afficher les messages d’état et, éventuellement, un second pour afficher une copie du texte chargé.
4. Ajoutez trois enfants avec un composant `Button`, nommés `SaveBtn`, `LoadBtn` et `ClearBtn`.
5. Créez un GameObject avec le composant `Notepad`. Associez `Input Field` au champ de saisie, `Status Label` au libellé d’état et `Display Label` au libellé qui affiche une copie du texte chargé (ou laissez ce dernier champ vide). Le champ `File Name` vaut `notepad.txt` par défaut.
6. Dans la liste On Value Changed (String) du champ de saisie, ajoutez une entrée qui cible `Notepad` et sélectionnez `OnTextChanged` dans la section dynamique en haut de la liste pour transmettre le texte courant à chaque frappe.
7. Dans la liste On Click () de chaque bouton, sélectionnez la méthode correspondante, `OnSaveClicked`, `OnLoadClicked` ou `OnClearClicked`.

## Code [#code]

Ce script est destiné aux mondes.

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

Le script est aussi disponible au téléchargement à l’adresse [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Le composant `TMP_InputField` est accessible aux scripts, notamment sa propriété `text` et sa méthode `SetTextWithoutNotify`. Lors d’un chargement ou d’un effacement, le script utilise `SetTextWithoutNotify` pour modifier le champ sans déclencher On Value Changed, qui rappellerait `OnTextChanged`. Comme pour toute écriture, le champ de saisie doit appartenir au monde du script.

## Affichage présenté au joueur [#what-the-player-sees]

L’appel à `WorldPermissions.Request(...)` dans `Start` ouvre le menu rapide avec le message « World Requesting Permissions », qui propose au joueur d’examiner les autorisations à l’aide des boutons Review et Ignore. Le bouton Review ouvre la page Configure World Permissions avec les réglages demandés déjà sélectionnés, soit File Storage, Read User Files et un curseur de limite de stockage affichant « File Storage Limit: 64 KB ». Le joueur peut modifier chacun de ces réglages, puis appuyer sur Apply.

Le jeu affiche la demande au maximum une fois par chargement du monde, et uniquement lorsque les autorisations demandées diffèrent des choix que le joueur a enregistrés pour ce monde. Tous les réglages sont pris en compte, y compris la limite de stockage. Si le joueur modifie la valeur du curseur, la demande suivante sera donc considérée comme différente et réapparaîtra lorsqu’il rejoindra le monde.

## Traitement de la demande d’autorisation [#permission-flow]

1. Au chargement du monde, le jeu lit les choix enregistrés par le joueur pour ce monde et appelle `OnWorldPermissionsChanged` avec ces choix. Le nom de la méthode suffit à la faire reconnaître, sans attribut. Lors de la première visite, aucune autorisation n’a encore été accordée.
2. `Start` envoie la demande. Elle inclut `FileStorageReadRawFiles`, car dans la version actuelle du jeu, le premier enregistrement d’un nouveau fichier lève une exception sans cette autorisation (voir [Stockage de fichiers](../file-storage.md#differences-in-the-current-game-build)). Le bloc `try`/`catch` qui encadre l’enregistrement signale cette erreur dans le message d’état.
3. Lorsque le joueur appuie sur Apply, le jeu enregistre ses choix et rappelle `OnWorldPermissionsChanged`. Le script relit `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` et charge la note.
4. Lors des visites suivantes, les choix enregistrés sont transmis de la même manière et la note se charge sans demande d’autorisation. Le champ `permissionsRequested` empêche simplement le script d’envoyer deux demandes au cours d’une même session.

Le joueur peut rouvrir ultérieurement la page des autorisations du monde depuis le menu du jeu. Le script reçoit de nouveau `OnWorldPermissionsChanged` lorsque le joueur applique une modification. La page [Autorisations des mondes](../world-permissions.md) détaille la demande d’autorisation.

## Fonctionnement en cas de refus d’autorisation [#when-permission-is-denied]

Tous les appels à `FileStorage`, à l’exception de `GetTotalCapacity()`, lèvent une exception lorsque File Storage est désactivé. Le message est `File Storage API is currently not permitted.`, suivi sur une deuxième ligne de `You must request permissions from the user and the user must accept.`. Les boutons Enregistrer et Charger vérifient donc d’abord `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, et chaque méthode de traitement encadre les appels de stockage par un bloc `try`/`catch` (le bouton Effacer repose uniquement sur le traitement de l’exception). Si le joueur refuse l’autorisation ou la retire ensuite, l’interface reste utilisable et les trois boutons signalent la cause du problème dans le message d’état.

D’autres erreurs peuvent se produire en raison du quota (une écriture qui dépasserait la limite provoque l’erreur `The directory size limit was reach...`), de la limite de 1 000 fichiers ou des noms de fichiers. Les caractères interdits dans les noms de fichiers sont supprimés, les noms sont tronqués à environ 100 caractères et tout nom se terminant par `.wasmdata` est refusé. Dans la version actuelle du jeu, `ReadFile` lève une exception si le fichier n’existe pas. Le script vérifie donc d’abord `FileExists`.

## Emplacement de la note enregistrée [#where-the-note-is-saved]

Le jeu conserve les données de chaque monde sous `%LOCALAPPDATA%\ChilloutVR\WorldData\`, dans un dossier nommé d’après l’identifiant du monde. Les fichiers écrits par le script sont chiffrés et conservés dans son dossier `LocalStorage`. Les choix d’autorisation du joueur sont enregistrés dans `WasmPermissions.json` à côté de ce dossier. Le bouton Open Storage Folder de la page des autorisations ouvre le dossier `LocalStorage`.

Build & Test attribue au monde un identifiant distinct de celui du monde envoyé au service. Une session Build & Test dispose donc de son propre dossier, de sa propre note enregistrée et de ses propres choix d’autorisation. Le monde envoyé au service affiche de nouveau la demande. La page des autorisations (accessible par Review dans la demande) indique l’identifiant du monde sous son titre, et son bouton Open Storage Folder ouvre le dossier `LocalStorage` de ce monde.

Pour repartir de zéro pendant les tests, supprimez `WasmPermissions.json` afin de revoir la demande, ou le dossier entier pour supprimer également la note enregistrée.

## Compatibilité [#where-it-works]

`FileStorage`, `WorldPermissions` et `OnWorldPermissionsChanged` sont destinés aux mondes. Dans un prop, les appels se compilent mais restent sans effet. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` reste à `false` et le script affiche indéfiniment « Waiting for storage permission... ». Sur un avatar, même l’écriture du libellé d’état lève une exception dans la version actuelle du jeu, si bien que rien ne s’affiche. La copie locale de l’avatar porté par le joueur reçoit bien l’événement `OnWorldPermissionsChanged` du monde, mais ses appels à `FileStorage` restent sans effet ([Autorisations des mondes](../world-permissions.md#props-and-avatars)). Le traitement du texte et `Encoding.UTF8` fonctionnent dans tous les types de contenus.

Les données de `FileStorage` sont propres à chaque joueur et à chaque monde. Chaque joueur dispose donc de son propre fichier `notepad.txt` sur son ordinateur, que personne d’autre ne peut lire.

## Test en jeu [#test-it]

1. Utilisez Build & Test dans l’outil de compilation du CCK. La demande d’autorisation apparaît au chargement du monde. Appuyez sur Review, vérifiez que File Storage et Read User Files sont activés, puis appuyez sur Apply. Le message d’état affiche « No saved note. » (le script affiche d’abord « Permission granted. », mais le chargement remplace ce message au cours de la même image).
2. Saisissez du texte et appuyez sur Enregistrer. Le message d’état indique le nombre d’octets enregistrés.
3. Rejoignez de nouveau le monde et appuyez sur Charger (ou attendez simplement le chargement au démarrage du script). Le texte précédent réapparaît.
4. Supprimez `WasmPermissions.json` comme indiqué plus haut, rejoignez le monde à nouveau et appuyez cette fois sur Ignore. Les boutons Enregistrer, Charger et Effacer signalent désormais l’absence d’autorisation au lieu d’échouer silencieusement.

## Extensions de l’exemple [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Plusieurs notes | Ajoutez une méthode `public`, `[ExternallyVisible]`, de signature `void SetFileName(string)` et reliez-la à un `TMP_Dropdown`. |
| Enregistrement automatique | Activez un indicateur de modification dans `OnTextChanged` et enregistrez le texte depuis `Update` après une seconde sans saisie. |
| Affichage du quota | Lisez `FileStorage.GetTotalSize()` et `FileStorage.GetTotalCapacity()` toutes les quelques secondes et affichez `"Used: 12.3 KB of 64.0 KB"`. |
| Formats binaires | Préparez les données à enregistrer avec `WasmScripting.BufferWriter` et passez `writer.Span` à `FileStorage.WriteFile`, puis relisez-les avec `new BufferReader(file.Bytes)`. L’exemple [Jeu à progression passive](world/idle.md) procède ainsi. |

La page [Redirection des événements Unity](../unity-events-rewiring.md) explique comment le texte du champ de saisie parvient à `OnTextChanged`.
