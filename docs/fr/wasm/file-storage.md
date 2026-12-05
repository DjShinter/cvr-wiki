---
title: Stockage de fichiers
description: Comment les scripts de monde de CVR conservent des fichiers entre les sessions, où ces fichiers sont stockés, comment fonctionne le quota approuvé par l’utilisateur et quels problèmes présente la version actuelle du jeu.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Dans un script de monde, vous pouvez enregistrer des données d’une session à l’autre. Cette possibilité est réservée aux mondes. Chaque monde a son dossier, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, dans le dossier local des données d’application. Les données de chaque fichier sont masquées par un XOR avec une clé aléatoire de 128 octets. Vous utilisez le nom du fichier pour y accéder et le jeu le stocke sous une empreinte. En pratique, vous disposez donc d’un stockage clé-valeur. Le quota dépend des autorisations du monde et vaut 4 Mo, sauf si la demande d’autorisation prévoit davantage.

## Prérequis

Utilisez un script de monde. Les fonctions de `FileStorage` existent uniquement dans l’éditeur de liens des mondes. Dans un prop ou un avatar, chaque appel passe par une implémentation vide qui renvoie une valeur par défaut.

L’utilisateur doit aussi accorder l’autorisation de monde `FileStorageApiAllowed`. Tant qu’il ne l’a pas fait, chaque appel lève une exception `WasmAccessDeniedException` avec le message "File Storage API is currently not permitted." (voir [Autorisations des mondes](world-permissions.md)). Toutes vos écritures doivent respecter le quota `FileStorageStorageLimit` approuvé.

Dans la version actuelle du jeu, il vous faut aussi `FileStorageReadRawFiles` pour créer un fichier. Sans cette autorisation, la recherche d’un nom qui ne correspond encore à aucun fichier ne renvoie rien, et le premier appel à `WriteFile` avec ce nom lève une exception `ArgumentNullException`. Consultez les [différences dans la version actuelle du jeu](#differences-in-the-current-game-build) pour les détails.

## Demande d’autorisation

Dans l’implémentation fournie par le CCK actuel, `WasmScripting.FileStorage` transmet directement tous les appels à `FileStorageManager`. En l’absence de fonctions utilitaires `CanUseFileStorage` et `RequestUseFileStorage`, appelez vous-même `WorldPermissions.Request`. Demandez aussi la lecture brute pour pouvoir créer des fichiers dans la version actuelle du jeu.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Gérez ensuite l’événement `OnWorldPermissionsChanged` pour reprendre là où vous en étiez dès que l’utilisateur accepte. Vérifiez les deux indicateurs, car l’utilisateur peut autoriser le stockage et refuser la lecture brute.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API disponible

`FileStorageBindings` (nommé `WasmScripting.FileStorageBindings` dans le CCK) définit onze fonctions hôtes dans le module d’importation `CVR`. Elles sont liées uniquement dans l’éditeur de liens des mondes. Chacune vérifie l’accès avec `(Any, Any, Any)`, puis appelle `FileStorageManager.CheckAPIAccess`.

| API du module invité (`WasmScripting.FileStorage`) | Import de l’hôte | Notes |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lit le fichier entier. L’hôte alloue le résultat dans la mémoire du module invité. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lit une plage. Le résultat est vide si elle dépasse la fin du fichier. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Remplace le fichier dans la limite du quota. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Prévu pour écrire à partir d’une position donnée. Dans la version actuelle du jeu, ajoute les données à la fin (voir ci-dessous). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Renomme le fichier dans le même monde. Lève une exception `IOException` si la cible existe déjà. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Renvoie tous les noms. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Taille en octets sur le disque dans la version actuelle du jeu, en-tête compris. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Nombre d’octets utilisés par ce monde. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Quota actuel. |

Les noms sont transmis en UTF-8 entre le module invité et l’hôte (`WasmBindingUtils.ReadString`).

## Organisation des fichiers sur le disque

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` écrit chaque fichier `.wasmdata` selon ce format.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Le jeu commence par écrire dans `{hash}.part.wasmdata`. Une fois l’écriture terminée, il supprime l’ancien `{hash}.wasmdata` et déplace le fichier temporaire à sa place. Il fait de même si une exception survient pendant l’écriture. Un échec peut donc laisser un fichier tronqué.

`index.wasmdata` compte dans le quota et dans la limite de 1 000 fichiers, comme tout fichier `.wasmdata`. Dans la version actuelle du jeu, la recherche dans l’index n’aboutit jamais. Si une entrée correspond, la recherche s’arrête sans retrouver le fichier et le jeu parcourt alors le dossier. Lorsqu’il trouve le fichier, le jeu écrit une nouvelle entrée de (32 + longueur du nom) × 2 + 2 octets dans l’index, à l’endroit où la lecture s’est arrêtée. Quand l’index est petit, c’est la fin du fichier, qui grossit donc. Si l’index dépasse la taille du tampon de lecture ou si la recherche s’est arrêtée sur une entrée trouvée plus tôt, la nouvelle entrée peut écraser des octets existants. L’index ne répertorie donc pas vos fichiers de façon fiable et sa taille reste décomptée du quota.

## Noms de fichiers

Passez des noms logiques comme `"player_stats.bin"` ou `"session/last-run.json"`. Le jeu calcule une empreinte du nom complet et l’utilise comme nom de fichier sur le disque. Une barre oblique dans le nom ne crée donc aucun sous-dossier. Tous les fichiers partagent un seul espace de noms. Pour les regrouper, encodez le groupe dans leur nom.

## Quota

La valeur demandée par défaut est de 4 Mo (`FileStorageStorageLimit = 4194304` dans `WorldPermissions` et dans l’implémentation fournie par le CCK). Tant qu’aucune demande n’a été appliquée à un monde, sa limite est de 0. L’utilisateur peut la modifier à la première demande d’autorisation ou plus tard dans l’interface de CVR, qui propose 46 paliers de 1 Ko à 16 Go.

`FileStorageManager.CheckCanWrite` parcourt le contenu du dossier et refuse toute écriture qui porterait `sum(file sizes) + bufferSize` au-delà de `_maxSizeLimit`. L’appel lève alors une exception. La création d’un fichier `.wasmdata` en lève aussi une s’il en existe déjà 1 000 (limite `MaxFileLimit = 1000`). `GetTotalCapacity()` renvoie le quota actuel et `GetTotalSize()` l’espace utilisé, en-têtes et index compris.

## Fichiers bruts

Un deuxième indicateur, `FileStorageReadRawFiles`, autorise le monde à lire hors quota les fichiers bruts que l’utilisateur a déposés dans le dossier (les fichiers que le script n’a pas écrits). Il sert aux gros packs de contenu que l’utilisateur y place volontairement pour les utiliser en lecture seule. Les écritures restent soumises au quota.

Dans la version actuelle du jeu, `GetFiles` répertorie tous les fichiers de `LocalStorage/` dont le nom ne se termine pas par `.wasmdata`, même si l’autorisation est refusée. Pour lire l’un de ces fichiers par son nom, il faut toutefois l’autorisation. Ces fichiers sont traités comme `IsUserFile`, sans XOR ni quota. Un appel à `DeleteFile` ou à `RenameFile` sur l’un d’eux supprime ou déplace le fichier de l’utilisateur.

## Différences dans la version actuelle du jeu

Le `FileStorageManager` du jeu (public-scripting, build 27001621) est antérieur à celui du CCK 4.0.3-Preview.2-WASM. Le mode de test dans l’éditeur utilise la version du CCK. Un script qui enregistre correctement en Play Mode peut donc échouer en jeu. Pour écrire votre script, fiez-vous à la colonne du jeu.

| Appel | Version actuelle du jeu | CCK 4.0.3-Preview.2-WASM dans l’éditeur |
| --- | --- | --- |
| `WriteFile(name, bytes)` ou `RenameFile` vers un nom sans fichier correspondant | Lève une exception `ArgumentNullException` si `FileStorageReadRawFiles` n’est pas accordée. | Crée le fichier. |
| `WriteFile(name, bytes, offset)` vers un nom sans fichier correspondant | Lève une exception avec ou sans autorisation de lecture brute (`ArgumentNullException` ou `FileNotFoundException`). | Crée le fichier. |
| `ReadFile(name)` ou `GetFileSize(name)` pour un nom sans fichier correspondant | Lève une exception (`ArgumentNullException` sans autorisation de lecture brute, `FileNotFoundException` avec). | Renvoie un fichier vide ou `0`. |
| `DeleteFile(name)` pour un nom sans fichier correspondant | Lève une exception `ArgumentNullException` si la lecture brute est refusée. | Sans effet. |
| `WriteFile(name, bytes, offset)` avec `offset` supérieur à 0 | Conserve tout l’ancien contenu et ajoute `bytes` à la fin, quelle que soit la position indiquée. | Copie les `offset` premiers octets (complète avec des zéros au-delà de la fin du fichier), écrit `bytes`, puis conserve le reste de l’ancien contenu. |
| `ReadFile(name, offset, 0)` avec `offset` supérieur à 0 | Renvoie un fichier vide. | Lit de `offset` jusqu’à la fin du fichier. |
| `GetFileSize(name)` | Taille sur le disque, y compris les 129 octets d’en-tête et le nom. | Longueur des données seules. |
| `GetFiles()` | Répertorie aussi tous les fichiers sans extension `.wasmdata`, avec ou sans autorisation de lecture brute. | Répertorie les fichiers de l’utilisateur uniquement si la lecture brute est autorisée. |
| `GetTotalSize()` avant qu’un autre appel ait créé `LocalStorage/` | Lève une exception `DirectoryNotFoundException`. | Renvoie `0`. |
| `DeleteFile` ou `RenameFile` sur un fichier brut de l’utilisateur | Supprime ou déplace le fichier. | Lève une exception `UnauthorizedAccessException`. |
| Valeur négative de `offset` ou de `length` | Aucun contrôle. | Lève une exception `ArgumentOutOfRangeException`. |
| Noms contenant des caractères hors ASCII | Enregistrés mais introuvables ensuite, car l’en-tête stocke le nombre de caractères et la recherche le compare au nombre d’octets UTF-8. | Fonctionnent. |
| `index.wasmdata` | Ne sert jamais à retrouver un fichier. Les appels qui retrouvent un fichier existant y écrivent, ce qui peut l’agrandir ou écraser des entrées. | Inutilisé. |

Tant que le jeu n’intègre pas le code plus récent, demandez `FileStorageReadRawFiles` en même temps que `FileStorageApiAllowed` et limitez les noms de fichiers aux caractères ASCII. Appelez `FileExists` avant `ReadFile`, `GetFileSize` ou `DeleteFile` (un appel à `FileExists` crée aussi le dossier dont `GetTotalSize` a besoin). Vérifiez les deux indicateurs avant de créer un fichier. Pour modifier un fichier, réécrivez-le en entier avec `WriteFile(name, bytes)`. Pour ajouter des données à la fin, créez d’abord le fichier avec `WriteFile(name, bytes)`, puis utilisez `WriteFile(name, bytes, GetFileSize(name))` une fois qu’il existe. Cette méthode fonctionne dans la version actuelle du jeu, car toute position supérieure à 0 ajoute les données à la fin.

## Atomicité

Les écritures complètes passent par un fichier temporaire. Dans la version actuelle du jeu, l’ancien fichier est supprimé avant que le fichier temporaire prenne sa place. Le déplacement a lieu même si l’écriture a échoué. Si la perte d’une sauvegarde pose problème, gardez une deuxième copie ou ajoutez un octet de version aux données. Les écritures partielles ne sont pas atomiques non plus.

## Sécurité

Toute personne qui a accès au système de fichiers peut lire les données. Le XOR avec une clé stockée à un emplacement connu dans le fichier ne fait que masquer les données. Réservez ce stockage aux sauvegardes ordinaires et n’y mettez ni identifiants de connexion, ni jetons, ni autres secrets.

Les fichiers appartiennent au dossier `{worldId}`. Chaque monde a donc son propre quota et son propre espace de noms.

## Manipuler des données binaires

Un fichier contient une suite d’octets sans type. Vous choisissez le format de sérialisation.

| Données | Format |
|------|--------|
| Petit état structuré | JSON (disponible dans .NET via `System.Text.Json`). |
| Format binaire fixe | `BinaryWriter` / `BinaryReader` ou `MemoryMarshal.AsBytes`. |
| Tableaux de types primitifs | `MemoryMarshal.AsBytes` suffit pour les réutiliser rapidement. |

## Source

| Type | Rôle |
|------|------|
| `FileStorageManager` | Format XOR sur le disque, contrôle du quota, limite de 1 000 fichiers et de 100 caractères par nom de fichier. |
| `FileStorageBindings` | Liaisons hôtes (11 fonctions). |
| `CVRFile` | Enveloppe du résultat renvoyé au module invité (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptateur côté module invité. |

## Voir aussi

La page [Autorisations des mondes](world-permissions.md) décrit l’indicateur d’autorisation et le curseur du quota. La page [Autorisations](permissions.md) explique pourquoi l’API est réservée aux mondes. L’exemple du [bloc-notes avec stockage de fichiers](examples/05-file-storage-notepad.md) montre comment utiliser l’ensemble.
