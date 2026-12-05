---
title: "Stockage"
description: "La variable globale Storage fournit à chaque contenu un espace de stockage public en JSON et un espace privé chiffré sur l’ordinateur du joueur local. Elle donne aussi accès en lecture seule aux espaces publics des autres contenus."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` permet à un script de conserver des données d’une session à l’autre. `Storage.Public` et `Storage.Private` associent des clés à des valeurs et les stockent sur l’ordinateur du joueur local pour cet avatar, ce prop ou ce monde. Seul le propriétaire du contenu peut y écrire. Le jeu écrit lui-même les modifications sur le disque. Il n’existe aucune méthode `Save()` à appeler.

## Fonctionnement du stockage

Chaque client conserve ses propres fichiers. Un espace de stockage est associé à l’utilisateur local et à l’identifiant d’une ressource. Chaque joueur possède donc sa propre copie des données. Tenez-en compte pour les avatars. Un script sur l’avatar d’un autre joueur lit le fichier de cet avatar chez le joueur local, même si quelqu’un d’autre le porte.

Les fichiers se trouvent dans le dossier des données persistantes du jeu, sous `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. L’espace public utilise `public.json` et l’espace privé utilise `private.dat`.

| Contenu | Taille maximale par espace de stockage |
| --- | --- |
| Avatar | 100 Kio (102 400 octets) |
| Prop | 100 Kio (102 400 octets) |
| Monde | 4 Mio (4 194 304 octets) |

La limite porte uniquement sur vos données. Les en-têtes et les octets ajoutés par le chiffrement sont exclus du calcul.

### Enregistrement

Les modifications restent en mémoire jusqu’à leur écriture sur le disque. Le jeu vérifie toutes les 5 secondes si des écritures sont en attente et enregistre chaque espace modifié au plus une fois toutes les 30 secondes. Il l’enregistre aussi lorsque le dernier script qui l’utilise est retiré et lorsque le jeu se ferme.

### Conditions d’accès

| Opération | Condition d’accès |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Toujours accessible. |
| `Set*`, `Clear()` | Le propriétaire du script est local (tout script de monde, votre propre avatar ou votre propre prop). |
| `Storage.Private` | Même règle que pour l’écriture. Une lecture de l’espace privé depuis l’avatar ou le prop de quelqu’un d’autre lève une exception. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | L’objet de stockage appartient au contenu sur lequel le script s’exécute. |

## Variable globale Storage

| Membre | Description |
| --- | --- |
| `Storage.Public` | L’[espace de stockage public](#public-bin). |
| `Storage.Private` | L’[espace de stockage privé](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | L’[espace de stockage public en lecture seule](#read-only-public-bin) d’un autre contenu. |

## Membres des espaces de stockage

Les deux espaces de stockage possèdent les mêmes membres.

### Propriétés

| Nom | Type | Description |
| --- | --- | --- |
| `HasData` | `bool` | Indique si un fichier a été trouvé et chargé. |
| `SizeAllowed` | `int` | Taille maximale de cet espace de stockage, en octets (voir le tableau ci-dessus). |
| `CurrentSize` | `int` | Nombre d’octets actuellement utilisés. |
| `Path` | `string` | Chemin complet du fichier. |
| `IsEncrypted` | `bool` | `true` pour l’espace privé, `false` pour l’espace public. |

### Méthodes

| Nom | Description |
| --- | --- |
| `GetBoolean(string key) : bool?` | Renvoie la valeur sous forme de booléen, ou `nil` si elle est absente. |
| `GetNumber(string key) : number?` | Renvoie la valeur sous forme de nombre, ou `nil` si elle est absente. |
| `GetString(string key) : string?` | Renvoie la valeur sous forme de chaîne, ou `nil` si elle est absente. |
| `GetTable(string key) : table?` | Renvoie la valeur sous forme de table, ou `nil` si elle est absente. |
| `HasValue(string key) : bool` | Indique si la clé existe. |
| `SetBoolean(string key, bool? value) : void` | Enregistre un booléen ou supprime la clé si vous passez `nil`. |
| `SetNumber(string key, number? value) : void` | Enregistre un nombre ou supprime la clé si vous passez `nil`. |
| `SetString(string key, string? value) : void` | Enregistre une chaîne ou supprime la clé si vous passez `nil`. |
| `SetTable(string key, table? value) : void` | Enregistre une table ou supprime la clé si vous passez `nil`. |
| `Clear() : void` | Supprime toutes les clés. |

:::caution
`SetTable` conserve uniquement `nil`, les nombres, les booléens, les chaînes et les tables, y compris dans les tables imbriquées. Les fonctions, les coroutines et les valeurs userdata sont ignorées sans message.
:::

## Espace de stockage public

`Storage.Public` est enregistré en JSON non chiffré. Utilisez cet espace pour les réglages que l’utilisateur peut modifier à la main et les données que vous souhaitez rendre accessibles à d’autres contenus.

## Espace de stockage privé

`Storage.Private` est enregistré dans un fichier binaire chiffré. Utilisez-le pour les données que l’utilisateur ne devrait pas pouvoir modifier facilement, comme les scores ou la progression. Le fichier reste sur son ordinateur, où il peut être altéré. Consultez la page [Sécurité](../security#persistence).

## Espace de stockage public en lecture seule

`Storage.GetPublicStorage(contentType, assetGuid)` ouvre l’espace public d’une autre ressource en lecture seule. L’objet renvoyé expose uniquement `HasData`, `HasValue` et les méthodes `Get*`. Si le fichier n’existe pas, `HasData` vaut `false`. Une chaîne GUID invalide provoque une erreur.

Comme `contentType` est une valeur de `CVR.CVRContentType`, chargez d’abord le module `CVR` avant de l’utiliser comme ci-dessous.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Les valeurs possibles sont `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` et `CVR.CVRContentType.World`.

Pour voir le script complet, consultez l’[exemple sur le stockage persistant](../examples/persistence).
