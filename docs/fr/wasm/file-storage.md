---
title: Stockage de fichiers
description: "Stockage entre visites par script de monde ChilloutVR : API, quota et effets de sa saturation, règles de nommage et emplacement des fichiers de test."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

Avec `FileStorage`, un script de monde peut enregistrer des fichiers sur l’ordinateur du joueur et les relire lors d’une visite ultérieure, par exemple pour conserver une partie, des paramètres ou des records. Cette API est réservée aux scripts de monde, sous réserve de l’accord du joueur et dans la limite du quota choisi. Chaque joueur conserve sa propre copie des fichiers sur son ordinateur, sans partage ni synchronisation. Pour transmettre aux autres joueurs les données dont ils ont besoin, utilisez le [réseau](networking.md).

## Prérequis [#before-you-can-use-it]

Le script doit appartenir à un monde. Dans un prop ou un avatar, chaque appel à `FileStorage` compile mais reste sans effet, sans lever d’exception. `FileExists` renvoie `false`, `ReadFile` un fichier vide, `GetFiles` un tableau vide, les appels qui donnent une taille renvoient 0 et les écritures sont ignorées.

Le joueur doit également avoir autorisé le stockage de fichiers. Tant que ce n’est pas le cas, chaque appel sauf `GetTotalCapacity()` lève une exception dont le message commence par `File Storage API is currently not permitted.` Demandez l’autorisation avec `WorldPermissions.Request` et commencez à utiliser le stockage lorsque `OnWorldPermissionsChanged` signale que `FileStorageApiAllowed` est accordée. La page [Autorisations des mondes](world-permissions.md) décrit la demande d’autorisation, les réponses partielles et les tests.

Dans la version actuelle du jeu, demandez aussi `FileStorageReadRawFiles`. Sans cette autorisation, il est impossible de créer un fichier qui n’existe pas encore. Le premier appel à `WriteFile` avec un nouveau nom lève une exception `ArgumentNullException`. Pour lire ou réécrire un fichier existant, `FileStorageApiAllowed` suffit. La rubrique [Particularités de la version actuelle du jeu](#differences-in-the-current-game-build) détaille ce comportement.

## API [#api]

Tous les membres de `WasmScripting.FileStorage` sont statiques. Les noms de fichiers sont des chaînes de caractères et leur contenu se compose d’octets. Le choix du format est libre.

| Membre | Comportement dans la version actuelle du jeu |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Lit le fichier entier. Lève une exception si aucun fichier ne porte ce nom. Appelez d’abord `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Lit `length` octets à partir de `offset`. Renvoie un fichier vide si la plage dépasse la fin du fichier, ainsi que lorsque `length` vaut 0 et que `offset` est supérieur à 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Remplace le contenu du fichier par `bytes` ou crée le fichier. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Prévu pour écrire à partir d’une position donnée. Si `offset` vaut 0, remplace le début du fichier et en conserve le reste. Pour toute valeur de `offset` supérieure à 0, ajoute `bytes` à la fin du fichier. Lève une exception si aucun fichier ne porte encore ce nom. |
| `void DeleteFile(string fileName)` | Prévu pour supprimer le fichier. Pour un fichier enregistré par le script, la version actuelle du jeu lève une exception `IOException` (« The process cannot access the file ... because it is being used by another process », car le jeu a laissé le fichier ouvert après la recherche de son nom) et le fichier subsiste. Si l’autorisation Read User Files est accordée, l’appel supprime effectivement un fichier déposé par le joueur dans le dossier. |
| `void RenameFile(string oldFileName, string newFileName)` | Reste sans effet si aucun fichier ne porte l’ancien nom. Lève une exception `IOException` avec le message « Target file already exists. » si le nouveau nom est déjà utilisé. Pour un fichier enregistré par le script, écrit la copie sous le nouveau nom (ce qui nécessite Read User Files dans cette version), puis lève une exception `IOException` en supprimant l’ancien fichier. Les deux noms subsistent donc. |
| `bool FileExists(string fileName)` | Renvoie `false` au lieu de lever une exception si aucun fichier ne porte ce nom. Appelez cette méthode avant `ReadFile`, `GetFileSize` ou `DeleteFile`. Les noms refusés par les [règles de nommage](#file-names), qui se terminent par `.wasmdata` ou ne contiennent plus aucun caractère après nettoyage, provoquent toujours une exception. |
| `string[] GetFiles()` | Renvoie les noms de tous les fichiers enregistrés, ainsi que de tous les fichiers déposés par le joueur dans le dossier. |
| `int GetFileSize(string fileName)` | Renvoie la taille sur le disque, soit les données, l’en-tête de 129 octets et le nom. |
| `long GetTotalSize()` | Renvoie le nombre d’octets utilisés par le monde, calculé selon les mêmes règles que le quota. Lève une exception `DirectoryNotFoundException` tant qu’un autre appel n’a pas créé le dossier du monde. Tout appel à `FileExists` crée ce dossier. |
| `long GetTotalCapacity()` | Renvoie le quota en octets. Fonctionne sans autorisation et renvoie 0 pour un monde dont le joueur n’a jamais traité la demande. |

`CVRFile` possède deux membres, `Bytes` et `int Length`. Dans le jeu, `Bytes` est un `Span<byte>` qui pointe vers une zone mémoire appartenant à l’objet `CVRFile`. Cette mémoire est libérée lorsque le ramasse-miettes récupère l’objet. Pour conserver les données au-delà d’une lecture immédiate, copiez-les avec `file.Bytes.ToArray()`. La version du CCK utilisée par Unity pour compiler les scripts déclare `Bytes` sous la forme d’un `byte[]`. Ajoutez donc `using System.Linq;` pour que cette ligne compile dans les deux cas.

Les types d’exceptions indiqués sur cette page sont ceux que le jeu mentionne dans le journal. Le script les intercepte sous le type `Exception` et `e.GetBaseException().Message` permet de récupérer le message du jeu (voir [Erreurs de compilation et débogage](errors-and-debugging.md#exceptions-in-your-script)). Encadrez donc les opérations de stockage avec `try`/`catch`.

## Quota [#the-quota]

Le quota correspond à la valeur de `FileStorageStorageLimit` enregistrée par le joueur pour le monde. Il dépend du réglage du curseur au moment de répondre à la demande, soit 4 Mo si le joueur conserve la valeur proposée par défaut, ou 0 s’il n’a jamais répondu. `GetTotalCapacity()` renvoie le quota et `GetTotalSize()` indique l’espace occupé.

Chaque fichier enregistré est comptabilisé selon sa taille sur le disque, soit les données, 129 octets et la longueur de son nom. Le dossier contient aussi `index.wasmdata`, un fichier dans lequel le jeu écrit automatiquement chaque fois qu’un appel retrouve un fichier existant. Il ne sert jamais à retrouver les fichiers du script, mais sa taille est également décomptée du quota. Les fichiers déposés par le joueur lui-même dans le dossier ne sont pas comptabilisés.

| Limite | Comportement |
| --- | --- |
| Quota | Une écriture qui ferait dépasser le quota lève une exception avant toute modification. L’ancien fichier reste donc intact. Le message est « The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more ». Lorsqu’un fichier est réécrit, seule la différence de taille est comptabilisée. Le contrôle tient compte des octets à écrire mais omet l’en-tête du nouveau fichier, si bien que le dossier peut dépasser le quota de la taille d’un en-tête. |
| 1 000 fichiers | La création d’un fichier lorsque le dossier contient déjà 1 000 fichiers enregistrés lève une exception avec le message « The max file limit was reached. Creating more files are not allowed. Delete other files to create more ». Le fichier d’index du jeu compte parmi ces 1 000 fichiers. Dans la version actuelle du jeu, `DeleteFile` ne permet pas de supprimer un fichier enregistré par le script. Réutilisez donc les noms existants pour éviter de créer de nouveaux fichiers. |
| Réduction du quota | Si le joueur réduit le quota en dessous de l’espace déjà occupé, les fichiers restent présents et lisibles. Toutefois, une écriture n’aboutit que si le total obtenu respecte le quota. Dans la version actuelle du jeu, `DeleteFile` ne permet pas de supprimer un fichier enregistré par le script. La seule possibilité pour le script de rentrer dans le quota consiste à remplacer le contenu d’un fichier par des données plus courtes. Cette seule écriture doit suffire à ramener le total dans la limite du quota (seule la différence de taille est comptabilisée). |

Pour disposer de plus d’espace, renouvelez la demande avec une valeur de `FileStorageStorageLimit` supérieure (choisie parmi les paliers du curseur) ou indiquez au joueur la page Permissions du monde dans le menu principal, où il peut augmenter lui-même le quota.

## Noms de fichiers [#file-names]

Le script désigne les fichiers par leur nom. Le jeu calcule l’empreinte de chaque nom et l’utilise comme nom de fichier sur le disque. Tous les noms appartiennent donc au même espace, sans sous-dossiers. Pour regrouper des fichiers, indiquez leur groupe dans leur nom, comme dans `slot1-progress.bin`.

| Règle | Effet |
| --- | --- |
| Les caractères interdits par Windows dans les noms de fichiers (`\ / : * ? " < > \|` et les caractères de contrôle) sont retirés, tout comme les espaces en début et en fin de nom | `saves/slot1.bin` et `savesslot1.bin` désignent le même fichier. Un nom devenu vide provoque une exception `ArgumentException` avec le message « Given file name is not valid ». |
| Les noms qui se terminent par `.wasmdata` sont refusés | Ils provoquent une exception `UnauthorizedAccessException` avec le message « Accessing raw contents of internal files is not allowed. » |
| Utilisez uniquement des caractères ASCII | Dans la version actuelle du jeu, un nom contenant d’autres caractères est enregistré mais devient introuvable. `FileExists` renvoie `false`, le fichier reste comptabilisé dans le quota et `GetFiles` renvoie un nom déformé. |
| Limitez les noms à 100 caractères | Les noms plus longs sont tronqués à 101 caractères. Dès qu’il existe un fichier dont le nom comporte 101 caractères, `GetFiles` lève une exception. |
| Les noms sont sensibles à la casse | `Save.bin` et `save.bin` désignent deux fichiers distincts. |

## Lecture des fichiers du joueur [#reading-the-players-own-files]

Avec l’autorisation `FileStorageReadRawFiles` (Read User Files dans la demande), `ReadFile` retrouve également les fichiers que le joueur a copiés dans le dossier `LocalStorage` du monde, à partir de leur nom, et les renvoie tels qu’ils figurent sur le disque. Ils ne sont pas comptabilisés dans le quota. Un monde peut ainsi charger du contenu fourni par le joueur, comme les ROM d’un émulateur. Si le script a enregistré un fichier du même nom, ce dernier est prioritaire.

`GetFiles` répertorie les fichiers du joueur même si celui-ci refuse Read User Files. Seule leur lecture nécessite cette autorisation. La demande d’autorisation indique aux joueurs que les mondes ne peuvent pas modifier ces fichiers. Pourtant, dans la version actuelle du jeu, si Read User Files est accordée, `DeleteFile` supprime effectivement le fichier du joueur qui porte le nom indiqué. Évitez donc d’y toucher. Un appel à `RenameFile` sur un tel fichier enregistre une copie sous le nouveau nom, puis lève une exception et laisse le fichier du joueur en place. Un appel à `WriteFile` avec le même nom crée un fichier enregistré par le script qui masque ensuite celui du joueur.

## Particularités de la version actuelle du jeu [#differences-in-the-current-game-build]

Le code de stockage du jeu dans public-scripting (build 27800895) est antérieur à celui du CCK 4.0.3-Preview.2-WASM. Le mode de test dans l’éditeur Unity utilise le code du CCK. Un script qui enregistre correctement ses fichiers dans l’éditeur peut donc échouer en jeu. Tenez compte du comportement indiqué dans la colonne du jeu.

| Appel | Version actuelle du jeu | CCK 4.0.3-Preview.2-WASM dans l’éditeur |
| --- | --- | --- |
| `WriteFile(name, bytes)` ou `RenameFile` vers un nom sans fichier correspondant | Lève une exception `ArgumentNullException` sauf si `FileStorageReadRawFiles` est accordée | Crée le fichier |
| `WriteFile(name, bytes, offset)` vers un nom sans fichier correspondant | Lève une exception avec ou sans autorisation de lecture brute (`ArgumentNullException` ou `FileNotFoundException`) | Crée le fichier |
| `ReadFile(name)` ou `GetFileSize(name)` pour un nom sans fichier correspondant | Lève une exception (`ArgumentNullException` sans autorisation de lecture brute, `FileNotFoundException` si elle est accordée) | Renvoie un fichier vide ou `0` |
| `DeleteFile(name)` pour un nom sans fichier correspondant | Lève une exception `ArgumentNullException` sauf si la lecture brute est autorisée | Reste sans effet |
| `DeleteFile` sur un fichier enregistré par le script | Lève une exception `IOException` et le fichier subsiste | Supprime le fichier |
| `RenameFile` sur un fichier enregistré par le script | Écrit le fichier sous le nouveau nom, puis lève une exception `IOException`. Les deux noms subsistent | Renomme le fichier |
| `WriteFile(name, bytes, offset)` avec `offset` supérieur à 0 | Conserve tout l’ancien contenu et ajoute `bytes` à la fin, quelle que soit la position | Copie les `offset` premiers octets (complétés par des zéros au-delà de la fin), écrit `bytes`, puis conserve le reste de l’ancien contenu |
| `ReadFile(name, offset, 0)` avec `offset` supérieur à 0 | Renvoie un fichier vide | Lit de `offset` jusqu’à la fin |
| `GetFileSize(name)` | Taille sur le disque, en-tête de 129 octets et nom compris | Longueur des données seules |
| `GetFiles()` | Répertorie aussi tous les fichiers déposés par le joueur dans le dossier, avec ou sans autorisation de lecture brute | Répertorie les fichiers du joueur uniquement si la lecture brute est autorisée |
| `GetTotalSize()` avant qu’un autre appel ait créé le dossier | Lève une exception `DirectoryNotFoundException` | Renvoie `0` |
| `DeleteFile` sur un fichier du joueur | Supprime le fichier | Lève une exception `UnauthorizedAccessException` |
| `RenameFile` sur un fichier du joueur | Enregistre une copie sous le nouveau nom, puis lève une exception `IOException`. Le fichier du joueur reste en place | Lève une exception `UnauthorizedAccessException` |
| Valeur négative de `offset` ou `length` | Aucun contrôle | Lève une exception `ArgumentOutOfRangeException` |
| Noms contenant des caractères hors ASCII | Enregistrés mais introuvables ensuite | Fonctionnent |
| `index.wasmdata` | Ne sert jamais à retrouver un fichier, mais les appels qui retrouvent un fichier existant y écrivent et sa taille est décomptée du quota | Inutilisé |

Tant que le jeu n’intègre pas le code plus récent, demandez `FileStorageReadRawFiles` avec `FileStorageApiAllowed`, utilisez des noms courts composés de caractères ASCII et appelez `FileExists` avant `ReadFile`, `GetFileSize` ou `DeleteFile` (un appel à `FileExists` crée aussi le dossier nécessaire à `GetTotalSize`). Vérifiez les deux indicateurs d’autorisation avant de créer un fichier et réécrivez le fichier entier avec `WriteFile(name, bytes)` pour éviter l’écriture à une position donnée. Pour ajouter des données à la fin, créez le fichier avec `WriteFile(name, bytes)` et attendez qu’il existe pour utiliser `WriteFile(name, bytes, GetFileSize(name))`. Cette méthode fonctionne dans la version du jeu, puisque toute position supérieure à 0 entraîne un ajout en fin de fichier.

## Fiabilité des sauvegardes [#saving-safely]

Lors d’une écriture complète, le jeu crée un fichier temporaire qui vient ensuite remplacer l’ancien. Dans la version actuelle du jeu, l’ancien fichier est d’abord supprimé, puis le remplacement a lieu même si l’écriture échoue en cours de route (par exemple si le disque est plein). Un fichier tronqué peut donc subsister après un échec. Si le contrôle du quota échoue, le jeu lève une exception avant de toucher aux fichiers. Lorsque la perte d’une sauvegarde aurait des conséquences importantes, conservez deux copies et écrivez dans chacune à tour de rôle, comme dans l’exemple ci-dessous. Incluez un numéro de version dans les données pour reconnaître un fichier endommagé ou obsolète.

Le jeu masque chaque fichier avec une clé aléatoire stockée dans ce même fichier. La demande d’autorisation présente ce procédé comme un chiffrement, alors qu’il sert uniquement à rendre les données illisibles au premier coup d’œil. Chacun peut lire ou modifier ses propres sauvegardes. Évitez d’y stocker des secrets et contrôlez toutes les valeurs chargées, car le joueur peut les modifier.

## Exemple [#example]

Ce script de monde conserve deux emplacements de sauvegarde, écrit dans chacun à tour de rôle et charge le plus récent dont les données sont valides. Appelez `Save` depuis un bouton ou depuis le code du jeu après une modification.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter et BufferReader](api/buffer-reader-writer.md) facilitent le regroupement des données en une suite d’octets, comme dans cet exemple. L’exemple du [bloc-notes avec stockage de fichiers](examples/05-file-storage-notepad.md) enregistre du texte. La page [Autorisations des mondes](world-permissions.md#complete-example) propose une sauvegarde de paramètres qui reste fonctionnelle si le joueur refuse le stockage.

## Emplacement des fichiers [#where-the-files-are]

Chaque monde possède son propre dossier, avec son propre quota et ses propres noms de fichiers.

| Système | Dossier |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` dans la bibliothèque Steam qui contient le jeu |

Le bouton Open Storage Folder de la page des autorisations du monde ouvre ce dossier. Les fichiers enregistrés portent le nom `<hash>.wasmdata`, ce qui empêche de les reconnaître à leur nom, tandis qu’un fichier déposé par le joueur conserve son nom d’origine. Une session Build & Test utilise son propre identifiant de monde, distinct de celui du monde publié. Pour repartir de zéro lors des tests, quittez le monde, supprimez le dossier `LocalStorage`, puis chargez de nouveau le monde. Supprimez également le fichier `WasmPermissions.json` situé à côté de ce dossier pour faire réapparaître la demande d’autorisation.

## Voir aussi [#related]

La page [Autorisations des mondes](world-permissions.md) explique comment demander l’accès au stockage et au quota. La page [Limites](limits.md) rassemble toutes les limites et la page [Autorisations](permissions.md) précise à quels éléments un script peut accéder en dehors du stockage.
