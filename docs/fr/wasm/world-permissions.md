---
title: Autorisations des mondes
description: "Autorisations facultatives de monde : identifiants utilisateur réels, stockage de fichiers et fichiers du joueur, demande affichée et réponse à traiter."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Un script de monde peut demander au joueur quelques autorisations facultatives pour obtenir les identifiants utilisateur réels des joueurs, stocker des fichiers dans la limite d’un quota ou lire les fichiers que le joueur a placés dans le dossier de stockage du monde. Le script envoie la demande avec `WorldPermissions.Request`, le joueur se prononce sur une page du menu rapide et le script reçoit la réponse dans `OnWorldPermissionsChanged`. Seuls les scripts de monde peuvent faire cette demande. Le monde doit continuer de fonctionner en cas de refus.

## Effet de chaque autorisation [#what-each-permission-unlocks]

Les autorisations sont des champs de la classe `WasmScripting.WorldPermissions`. Les valeurs par défaut sont celles que contient un `new WorldPermissions()` avant toute modification de ses champs.

| Champ | Type | Valeur par défaut | Avec l’autorisation | Sans l’autorisation |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` renvoie l’identifiant utilisateur réel de chaque joueur. | `GetUserId()` renvoie `00000000-0000-0000-0000-000000000000` pour tous les joueurs. `GetUsername()` fonctionne dans les deux cas. |
| `FileStorageApiAllowed` | `bool` | `false` | API de [stockage de fichiers](file-storage.md). | Tout appel à `FileStorage`, sauf `GetTotalCapacity()`, lève une exception dont le message commence par `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Lecture des fichiers copiés par le joueur dans le dossier de stockage du monde. Dans la version actuelle du jeu, cette autorisation permet également à `WriteFile` de créer un fichier qui n’existe pas encore. | La lecture ou la suppression d’un nom qui ne correspond à aucun fichier enregistré lève `ArgumentNullException`, tout comme la première écriture d’un nouveau fichier. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 Mio) | Quota en octets pour l’ensemble des fichiers écrits par le monde. | Pour un monde dont le joueur n’a jamais traité la demande, le quota vaut 0. |
| `HttpApiAllowed` | `bool` | `false` | Aucun effet pour le moment. La version actuelle du jeu ne propose pas d’API HTTP pour les scripts et se contente d’enregistrer le choix. | |
| `HttpAllowedDomains` | `string[]` | `null` | Aucun effet pour le moment. Les domaines sont présentés au joueur et enregistrés avec sa décision. Chaque entrée doit commencer par `https://`. | |

L’autorisation d’accès aux identifiants utilisateur s’étend au-delà du script propre au monde. La valeur renvoyée par `Player.GetUserId()` dépend du choix enregistré pour le monde actuel. Un prop exécuté sur le même client obtient donc lui aussi les identifiants réels lorsque le joueur les a autorisés pour ce monde.

## Demande d’autorisation [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Renseignez un objet `WorldPermissions` avec les autorisations nécessaires au monde, puis passez-le à `Request`. Les champs non renseignés gardent leur valeur par défaut. Une demande d’accès au stockage de fichiers inclut donc un quota de 4 Mio.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` rend immédiatement la main. La réponse est communiquée ultérieurement par `OnWorldPermissionsChanged`, et n’arrive jamais si le joueur ignore la demande. L’affichage de la fenêtre de demande d’autorisation dépend des règles suivantes.

| Règle | Conséquence pour le script |
| --- | --- |
| Une seule fenêtre de demande par chargement du monde | La première demande qui ouvre la fenêtre épuise cette possibilité pour le chargement en cours. Tout appel ultérieur à `Request` pendant la même visite reste sans effet, même si la demande porte sur d’autres autorisations. Rejoindre à nouveau le monde déclenche un nouveau chargement. |
| Aucune fenêtre si les autorisations sont identiques | Si la demande correspond exactement aux choix enregistrés par le joueur pour ce monde (tous les indicateurs d’autorisation, le quota et la liste des domaines), aucune fenêtre ne s’ouvre. La moindre différence provoque son ouverture, y compris une demande d’autorisations moins étendues. |
| Mémorisation des choix par monde | La réponse est enregistrée pour ce monde et relue à chaque visite ultérieure, même après un redémarrage du jeu. |
| Demande à partir de `Start` | Le jeu réinitialise la limite d’une fenêtre par chargement et lit les choix enregistrés seulement après la fin du chargement du monde. Une demande faite dans `Awake` ou pendant l’appel à `OnWorldPermissionsChanged` que reçoit le monde au chargement risque d’être ignorée si une fenêtre a déjà été affichée dans le monde précédent. |
| Quota correspondant à un palier du curseur | Le curseur de la fenêtre ne propose que des paliers fixes. La réponse enregistrée contient le palier le plus proche de la valeur demandée. Si le quota demandé ne correspond à aucun palier, la réponse enregistrée diffère toujours de la demande et le joueur est sollicité à chaque visite. |
| Domaines commençant par `https://` | Une entrée vide ou utilisant un autre protocole amène `Request` à lever une exception avec le message `only https protocol is allowed in http api`. Aucune fenêtre ne s’affiche. La liste peut donc être corrigée et la demande renouvelée pendant la même visite. |

Les paliers de quota sont de 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 et 768 Kio, puis les mêmes valeurs en Mio, et enfin 1, 2, 3, 4, 6, 8, 12 et 16 Gio, sachant que 1 Kio vaut 1 024 octets. La valeur par défaut de 4 Mio correspond à un palier, tout comme `64 * 1024`.

Une réponse partielle étant enregistrée telle quelle, le choix d’un joueur qui a désactivé une autorisation diffère de la demande à la visite suivante. La fenêtre lui est donc présentée à nouveau, une fois par visite. Ce comportement convient généralement. Pour ne solliciter le joueur qu’une seule fois, omettez la demande lorsqu’il a déjà répondu.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Interface présentée au joueur [#what-the-player-sees]

Une demande ouvre le menu rapide sur une boîte de dialogue intitulée « World Requesting Permissions » qui affiche le message « This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions? » Elle comporte deux boutons, Review et Ignore.

Le bouton Ignore ferme le menu. Le jeu n’enregistre rien et le script ne reçoit aucune notification. Traitez donc l’absence de réponse comme un refus pour la visite en cours. Le bouton Review ouvre la page « Configure World Permissions », qui affiche l’identifiant du monde sous le titre et précise que les options sont préréglées aux valeurs recommandées par le monde.

| Commande | Effet |
| --- | --- |
| User Identity | Définit `AccessUserIdentity`. L’infobulle indique que le nom d’utilisateur est également concerné, mais seul l’identifiant utilisateur nécessite cette autorisation. |
| File Storage | Définit `FileStorageApiAllowed`. |
| Read User Files | Définit `FileStorageReadRawFiles`. L’option est grisée lorsque File Storage est désactivé. |
| Open Storage Folder | Ouvre le dossier `LocalStorage` du monde dans l’Explorateur de fichiers (sous Proton, dans le navigateur de fichiers de Wine). |
| File Storage Limit | Curseur permettant de choisir un palier de quota et affichant la valeur sous forme de texte, par exemple « 4 MB ». Il est grisé lorsque File Storage est désactivé. |
| HTTPS Requests | Définit `HttpApiAllowed`. La liste des domaines demandés s’affiche en dessous. |
| Apply | Enregistre les choix pour ce monde et les transmet au script. |

Les options prennent initialement les valeurs demandées par le script. Le joueur est libre de les activer ou de les désactiver et de déplacer le curseur dans les deux sens avant d’appuyer sur Apply. Il peut donc tout accepter, n’accorder qu’une partie des autorisations (le stockage sans Read User Files, ou un quota inférieur à celui demandé) ou tout refuser. Le script doit prendre en charge chacun de ces cas.

## Réception de la réponse par le script [#when-your-script-learns-the-answer]

Déclarez l’une des deux formes de l’événement dans n’importe quel `WasmBehaviour` du monde.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

L’événement se déclenche une fois au chargement du monde avec les choix enregistrés par ce joueur pour le monde (toutes les autorisations désactivées et un quota de 0 en l’absence de réponse préalable). Il se déclenche à nouveau chaque fois que le joueur appuie sur Apply pour ce monde, depuis la fenêtre de demande ou ultérieurement depuis le menu. Tous les comportements qui le définissent le reçoivent, y compris ceux des objets inactifs. `WorldPermissions.CurrentPermissions` est actualisé avant le déclenchement de l’événement. Si la méthode prend un paramètre, celui-ci contient le même objet. Jusqu’au premier appel, `CurrentPermissions` contient les valeurs par défaut de la classe indiquées dans le premier tableau.

Dans l’événement, le nouveau choix s’applique déjà à `FileStorage`, ce qui permet de charger une sauvegarde à ce moment précis. `Player.GetUserId()` fait exception. Lorsque l’appel résulte d’un appui sur Apply, `GetUserId()` continue de répondre selon le choix précédent jusqu’à la fin du traitement de l’événement. Lisez les identifiants utilisateur à l’image suivante, par exemple en définissant un indicateur que `Update` prendra en compte.

Interceptez les exceptions dans cet événement. La plupart des événements interceptent et consignent les exceptions non traitées par le script, mais celui-ci laisse l’appel s’interrompre au niveau du script qui a levé l’exception. Les scripts suivants ne reçoivent pas l’événement (`WorldPermissions.CurrentPermissions` contient déjà le nouveau choix), et le journal affiche une `TrapException` sans l’exception d’origine ni son message. Les scripts continuent de s’exécuter et reçoivent les événements ultérieurs. Si cela se produit après un appui sur Apply, `Player.GetUserId()` continue toutefois de répondre selon le choix précédent jusqu’au prochain chargement du monde.

## Modification ou révocation des autorisations [#changing-or-revoking-a-choice-later]

Le joueur peut modifier sa réponse à tout moment. Depuis le menu principal, ouvrez la page de détails du monde et appuyez sur Permissions. La même page s’ouvre avec les choix enregistrés, et Apply devient disponible dès qu’une modification est apportée. Si le joueur se trouve dans ce monde, le script reçoit immédiatement `OnWorldPermissionsChanged`.

Le joueur peut ainsi retirer des autorisations. Dès que File Storage est désactivé, tout appel à `FileStorage` lève de nouveau une exception. Arrêtez donc les sauvegardes dès la réception de l’événement, sans attendre l’échec de la prochaine écriture.

## Props et avatars [#props-and-avatars]

L’API existe dans les props et les avatars, mais ne permet pas d’y effectuer de demande utile. `Request` se compile et rend la main sans ouvrir de fenêtre ni lever d’exception. Un prop ne reçoit jamais `OnWorldPermissionsChanged` et sa propriété `CurrentPermissions` conserve donc les valeurs par défaut de la classe. Il en va de même pour les copies de l’avatar sur les clients des autres joueurs. Dans la version actuelle du jeu, le client du joueur qui porte l’avatar lui transmet en revanche l’événement `OnWorldPermissionsChanged` du monde. Sur ce client, `CurrentPermissions` reflète les choix du monde, mais l’avatar ne peut toujours pas demander d’autorisation ni utiliser `FileStorage`. Si plusieurs types de contenu partagent du code, encadrez la partie relative aux autorisations par `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Tests [#testing]

Le jeu enregistre la réponse dans `WasmPermissions.json`, à l’intérieur du dossier du monde, à côté du dossier `LocalStorage` utilisé pour le stockage de fichiers.

| Système | Dossier |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` dans la bibliothèque Steam qui contient le jeu |

L’identifiant du monde est celui affiché sous le titre de la page d’autorisations. En session Build & Test, le CCK attribue au build de test un identifiant distinct de celui du monde publié. Les sessions de test conservent ainsi leurs propres choix et fichiers.

1. Lancez Build & Test pour le monde et répondez à la demande d’autorisation.
2. Quittez le monde, supprimez `WasmPermissions.json` (ou le dossier entier du monde pour effacer également les sauvegardes), puis chargez de nouveau le monde. Le fichier est lu au chargement du monde. Sa suppression pendant une visite ne change donc rien avant le chargement suivant.
3. Répétez le test pour chaque réponse possible. Appuyez sur Apply avec toutes les options activées, avec File Storage activé et Read User Files désactivé, avec toutes les options désactivées, puis avec un quota inférieur à celui demandé. Testez également le bouton Ignore.
4. Dans un monde publié, modifiez la réponse depuis sa page de détails pendant que le monde est chargé et vérifiez que le script tient compte du changement.

Consignez dans le journal les valeurs fournies par l’événement, par exemple avec `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, car le jeu lui-même n’y écrit rien au sujet de la demande. La page [Erreurs de compilation et débogage des scripts WASM](errors-and-debugging.md#where-the-log-is) indique où trouver le journal.

## Exemple complet [#complete-example]

Ce script de monde mémorise le volume de la musique d’une visite à l’autre. Sans accès au stockage, il reste fonctionnel, mais le volume revient à sa valeur initiale à la prochaine visite et un libellé en explique la raison au joueur. Avec l’accès au stockage mais sans Read User Files, le script peut mettre à jour une sauvegarde existante, mais il ne peut pas en créer dans la version actuelle du jeu. Le libellé le précise également. Si le joueur règle le volume avant d’autoriser le stockage, la valeur choisie est conservée puis enregistrée dès que l’autorisation est accordée. Un échec d’écriture (quota trop faible ou stockage qui vient d’être désactivé) est consigné dans le journal sans perturber le fonctionnement du curseur.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Reliez On Value Changed d’un composant Slider de l’interface à `SetVolume` et assignez la source audio de la musique et un libellé de texte dans l’Inspector. Suivez ensuite les étapes de test ci-dessus. Le curseur doit fonctionner quelle que soit la réponse, et seule une acceptation complète doit permettre de retrouver le volume lors de la prochaine visite.

## Voir aussi [#related]

La page [Stockage de fichiers](file-storage.md) décrit l’API rendue accessible par ces autorisations, son quota et les particularités de la version actuelle du jeu. La page [Autorisations](permissions.md) détaille les contrôles auxquels tout script est soumis quels que soient les choix du joueur. Les [échanges réseau](networking.md) ne nécessitent aucune autorisation.
