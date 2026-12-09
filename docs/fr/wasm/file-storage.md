---
title: Stockage de fichiers
description: Stockage de fichiers entre les sessions pour les scripts de monde de ChilloutVR, emplacement et format sur disque, quota autorisé par l’utilisateur et problèmes connus dans la version actuelle du jeu.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Seuls les scripts de monde peuvent conserver des données d’une session à l’autre. Chaque monde dispose d’un dossier `ChilloutVR/WorldData/{worldId}/LocalStorage/` dans les données d’application locales, où le jeu enregistre les fichiers après avoir masqué le contenu de chacun par un XOR avec une clé aléatoire de 128 octets. Le script accède au fichier par son nom, dont le jeu calcule l’empreinte pour le stockage sur disque. L’API fonctionne ainsi comme un stockage clé-valeur. Le quota relève des autorisations du monde et s’élève à 4 Mo, sauf si la demande porte sur une valeur supérieure.

## Prérequis [#prerequisites]

Le stockage de fichiers nécessite un script de monde, car seul l’éditeur de liens des mondes expose les fonctions de `FileStorage`. Dans un prop ou un avatar, chaque appel aboutit à une implémentation vide qui renvoie une valeur par défaut.

Tant que l’utilisateur n’a pas accordé l’autorisation de monde `FileStorageApiAllowed`, chaque appel lève une exception `WasmAccessDeniedException` avec le message « File Storage API is currently not permitted. » (voir [Autorisations des mondes](world-permissions.md)). Une fois le stockage autorisé, toutes les écritures restent soumises au quota `FileStorageStorageLimit` approuvé par l’utilisateur.

La création d’un fichier nécessite aussi l’autorisation `FileStorageReadRawFiles` dans la version actuelle du jeu. Sans cette autorisation, la recherche d’un nom encore inutilisé ne renvoie aucun résultat, si bien que le premier appel à `WriteFile` avec ce nom lève une exception `ArgumentNullException`. Le tableau des [écarts entre le jeu et le CCK](#differences-in-the-current-game-build) détaille ce comportement.

## Demande d’autorisation [#permission-request]

Dans le CCK actuel, `WasmScripting.FileStorage` est une simple enveloppe qui transmet chaque appel directement à `FileStorageManager`. Comme elle ne fournit ni `CanUseFileStorage` ni `RequestUseFileStorage`, appelez `WorldPermissions.Request` depuis le script. Demandez aussi l’autorisation de lecture brute, nécessaire à la création de fichiers dans la version actuelle du jeu.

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

Traitez ensuite l’événement `OnWorldPermissionsChanged` pour reprendre l’opération en attente dès que l’utilisateur donne son accord. Vérifiez les deux indicateurs d’autorisation, car l’accord sur le stockage peut s’accompagner d’un refus de la lecture brute.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API disponible [#api-surface]

`FileStorageBindings`, dont la version CCK est `WasmScripting.FileStorageBindings`, définit dans le module d’importation `CVR` onze fonctions hôtes que seul l’éditeur de liens des mondes rend accessibles. Chacune contrôle l’accès avec `(Any, Any, Any)` avant d’appeler `FileStorageManager.CheckAPIAccess`.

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

Le module invité et l’hôte échangent les noms de fichiers en UTF-8 (`WasmBindingUtils.ReadString`).

## Organisation des fichiers sur le disque [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` donne à chaque fichier `.wasmdata` la structure suivante.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Le jeu écrit d’abord dans `{hash}.part.wasmdata`, puis supprime l’ancien `{hash}.wasmdata` pour le remplacer par le fichier temporaire. Comme le remplacement a lieu même si une exception interrompt l’écriture, un échec peut laisser un fichier tronqué.

Le fichier `index.wasmdata` est pris en compte dans le quota et la limite de 1 000 fichiers au même titre que les autres fichiers `.wasmdata`. Dans la version actuelle du jeu, la recherche dans l’index ne permet jamais de retrouver un fichier, car elle s’arrête dès qu’une entrée correspond sans renvoyer le fichier recherché. Le jeu parcourt alors le dossier et, s’il y trouve le fichier, écrit dans l’index une nouvelle entrée de (32 + longueur du nom) × 2 + 2 octets, là où la lecture s’est arrêtée.

Dans un index de petite taille, ce point correspond normalement à la fin du fichier, de sorte que l’ajout agrandit l’index. Si l’index dépasse la taille du tampon de lecture ou que la recherche s’interrompt plus tôt sur une entrée correspondante, l’écriture peut écraser des octets existants. Dans les deux cas, l’index reste peu fiable pour retrouver les fichiers et sa taille est intégralement décomptée du quota.

## Noms de fichiers [#addressing]

Indiquez un nom logique tel que `"player_stats.bin"` ou `"session/last-run.json"`. Comme le nom sur disque se résume à une empreinte calculée à partir du nom complet, une barre oblique ne crée aucun sous-dossier. Tous les fichiers partagent donc un même espace de noms, sans hiérarchie. Pour les regrouper, indiquez le groupe dans leur nom.

## Quota [#quota]

Par défaut, la demande porte sur 4 Mo (`FileStorageStorageLimit = 4194304` dans `WorldPermissions` et dans l’implémentation fournie par le CCK). Un monde conserve toutefois un quota nul tant qu’aucune demande le concernant n’a pris effet. L’utilisateur peut ajuster cette limite lors de la première demande d’autorisation ou ultérieurement dans l’interface de CVR, qui propose 46 paliers de 1 Ko à 16 Go.

`FileStorageManager.CheckCanWrite` parcourt le contenu du dossier pour vérifier que `sum(file sizes) + bufferSize` ne dépasse pas `_maxSizeLimit`. Si le total dépasse cette limite, l’écriture est refusée et l’appel lève une exception. Il en va de même pour la création d’un fichier `.wasmdata` si le dossier en contient déjà 1 000 (limite `MaxFileLimit = 1000`). Pour connaître le quota en vigueur, appelez `GetTotalCapacity()`. L’appel à `GetTotalSize()` indique l’espace occupé, en-têtes et index compris.

## Fichiers bruts [#raw-files]

Le second indicateur d’autorisation, `FileStorageReadRawFiles`, permet au monde de lire hors quota les fichiers bruts que l’utilisateur a déposés dans le dossier et que le script n’a pas écrits. Cette autorisation est prévue pour les packs de contenu volumineux que l’utilisateur ajoute délibérément pour les utiliser en lecture seule. Les écritures, elles, restent soumises au quota.

Dans la version actuelle du jeu, `GetFiles` répertorie tous les fichiers de `LocalStorage/` dont le nom ne se termine pas par `.wasmdata`, que la lecture brute soit autorisée ou non. L’autorisation reste nécessaire pour lire un de ces fichiers en indiquant son nom. Le jeu les considère comme des fichiers de l’utilisateur (`IsUserFile`) et ne leur applique ni XOR ni quota. Si le script appelle `DeleteFile` ou `RenameFile` sur l’un d’eux, le jeu supprime ou déplace le fichier de l’utilisateur.

## Écarts entre la version actuelle du jeu et le CCK [#differences-in-the-current-game-build]

La version de `FileStorageManager` intégrée au jeu (build 27217775 du 8 décembre 2026, branche public-scripting, version stable 2026.4.0 avec prise en charge des scripts) reste antérieure à celle du CCK 4.0.3-Preview.2-WASM. Comme le mode de test dans l’éditeur utilise la version du CCK, un script qui enregistre correctement les données en Play Mode peut échouer en jeu. Pour écrire le script, prenez comme référence la colonne « Version actuelle du jeu ».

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

Tant que le jeu n’intègre pas le code plus récent, demandez `FileStorageReadRawFiles` avec `FileStorageApiAllowed` et utilisez uniquement des caractères ASCII dans les noms de fichiers. Vérifiez l’existence du fichier avec `FileExists` avant d’appeler `ReadFile`, `GetFileSize` ou `DeleteFile`. Un appel à `FileExists` suffit aussi à créer le dossier dont dépend `GetTotalSize`. Avant de créer un fichier, vérifiez que les deux indicateurs d’autorisation sont actifs.

Pour modifier un fichier, réécrivez-le en entier avec `WriteFile(name, bytes)` afin d’éviter l’écriture à une position donnée. Pour ajouter des données en fin de fichier, créez d’abord le fichier avec `WriteFile(name, bytes)`, puis appelez `WriteFile(name, bytes, GetFileSize(name))` une fois le fichier créé. Cette méthode fonctionne dans la version actuelle du jeu, car toute position strictement positive entraîne un ajout en fin de fichier.

## Atomicité [#atomicity]

Le jeu utilise un fichier temporaire pour les écritures complètes. Dans la version actuelle, il supprime l’ancien fichier avant de mettre le fichier temporaire à sa place, même si l’écriture a échoué. Si la perte d’une sauvegarde risque de poser problème, conservez une seconde copie ou ajoutez un octet de version aux données. Les écritures partielles ne sont pas atomiques non plus.

## Sécurité [#security]

Ce stockage n’offre aucune protection cryptographique. Le XOR masque les données avec une clé conservée à un emplacement connu du fichier, si bien que toute personne ayant accès au système de fichiers peut les lire. Réservez ce stockage aux données de sauvegarde ordinaires et n’y enregistrez ni identifiants de connexion, ni jetons, ni autres secrets.

Comme les fichiers sont rattachés au dossier `{worldId}`, chaque monde dispose de son propre quota et de son propre espace de noms.

## Sérialisation des données binaires [#working-with-binary-data]

Les fichiers contiennent des suites d’octets non typées, ce qui laisse au script le choix du format de sérialisation.

| Données | Format |
|------|--------|
| Petit état structuré | JSON (disponible dans .NET via `System.Text.Json`). |
| Format binaire fixe | `BinaryWriter` / `BinaryReader` ou `MemoryMarshal.AsBytes`. |
| Tableaux de types primitifs | `MemoryMarshal.AsBytes` suffit pour les réutiliser rapidement. |

## Source [#source]

| Type | Rôle |
|------|------|
| `FileStorageManager` | Format XOR sur le disque, contrôle du quota, limite de 1 000 fichiers et de 100 caractères par nom de fichier. |
| `FileStorageBindings` | Liaisons hôtes (11 fonctions). |
| `CVRFile` | Enveloppe du résultat renvoyé au module invité (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptateur côté module invité. |

## Voir aussi [#related]

La page [Autorisations des mondes](world-permissions.md) présente l’indicateur d’autorisation et le curseur de réglage du quota. La page [Autorisations](permissions.md) précise pourquoi l’API est réservée aux mondes, et l’exemple du [bloc-notes avec stockage de fichiers](examples/05-file-storage-notepad.md) montre comment réunir ces éléments dans un script.
