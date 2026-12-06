---
title: "Stockage"
description: "La variable globale Storage donne accès, pour chaque contenu, à un espace de stockage public au format JSON et à un espace privé chiffré sur l’ordinateur du joueur local, ainsi qu’aux espaces publics des autres contenus en lecture seule."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` permet à un script de retrouver ses données d’une session à l’autre. Les espaces `Storage.Public` et `Storage.Private` conservent les données de l’avatar, du prop ou du monde sous forme de paires clé-valeur sur l’ordinateur du joueur local. L’écriture est réservée au propriétaire du contenu. Comme le jeu enregistre automatiquement les modifications sur le disque, l’API ne fournit pas de méthode `Save()`.

## Fonctionnement du stockage [#how-storage-works]

Chaque client conserve ses propres fichiers. Comme chaque espace de stockage est associé à l’utilisateur local et à un identifiant de ressource, chaque joueur dispose de sa propre copie des données. Tenez-en compte pour les scripts d’avatar, qui lisent toujours le fichier associé à cet avatar sur l’ordinateur du joueur local, même si c’est un autre joueur qui le porte.

Les fichiers se trouvent sous `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` dans le dossier des données persistantes du jeu. Les données de l’espace public sont enregistrées dans `public.json` et celles de l’espace privé dans `private.dat`.

| Contenu | Taille maximale par espace de stockage |
| --- | --- |
| Avatar | 100 Kio (102 400 octets) |
| Prop | 100 Kio (102 400 octets) |
| Monde | 4 Mio (4 194 304 octets) |

Seules les données enregistrées dans l’espace comptent dans cette limite, qui exclut les en-têtes et les octets ajoutés par le chiffrement.

### Enregistrement [#saving]

Le jeu garde les modifications en mémoire jusqu’à leur écriture sur le disque. Il vérifie toutes les 5 secondes si des écritures sont en attente et enregistre chaque espace de stockage modifié au plus une fois toutes les 30 secondes. L’enregistrement se fait aussi lorsque plus aucun script n’utilise l’espace, ainsi qu’à la fermeture du jeu.

### Conditions d’accès [#who-can-do-what]

| Opération | Condition d’accès |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Toujours accessible. |
| `Set*`, `Clear()` | Le propriétaire du script est local (tout script de monde, votre propre avatar ou votre propre prop). |
| `Storage.Private` | Même règle que pour l’écriture. Une lecture de l’espace privé depuis l’avatar ou le prop de quelqu’un d’autre lève une exception. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | L’objet de stockage appartient au contenu sur lequel le script s’exécute. |

## Variable globale Storage [#storage-global]

| Membre | Description |
| --- | --- |
| `Storage.Public` | L’[espace de stockage public](#public-bin). |
| `Storage.Private` | L’[espace de stockage privé](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | L’[espace de stockage public en lecture seule](#read-only-public-bin) d’un autre contenu. |

## Membres des espaces de stockage [#bin-members]

Les mêmes membres sont disponibles dans les espaces de stockage public et privé.

### Propriétés [#properties]

| Nom | Type | Description |
| --- | --- | --- |
| `HasData` | `bool` | Indique si un fichier a été trouvé et chargé. |
| `SizeAllowed` | `int` | Taille maximale de cet espace de stockage, en octets (voir le tableau ci-dessus). |
| `CurrentSize` | `int` | Nombre d’octets actuellement utilisés. |
| `Path` | `string` | Chemin complet du fichier. |
| `IsEncrypted` | `bool` | `true` pour l’espace privé, `false` pour l’espace public. |

### Méthodes [#methods]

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
`SetTable` écarte sans avertissement toute valeur autre que `nil`, un nombre, un booléen, une chaîne ou une table, y compris dans les tables imbriquées. Les fonctions, les coroutines et les valeurs de type userdata ne sont donc pas enregistrées.
:::

## Espace de stockage public [#public-bin]

`Storage.Public` est enregistré en clair au format JSON. Cet espace convient aux réglages que l’utilisateur peut souhaiter modifier à la main et aux données destinées à être lues par d’autres contenus.

## Espace de stockage privé [#private-bin]

`Storage.Private` est enregistré dans un fichier binaire chiffré. Cet espace convient aux données que l’utilisateur ne devrait pas pouvoir modifier facilement, comme les scores ou la progression. Comme le fichier reste sur l’ordinateur de l’utilisateur, ne partez pas du principe qu’il est à l’abri des modifications. Pour plus de détails, consultez la page [Sécurité](../security#persistence).

## Espace de stockage public en lecture seule [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` ouvre en lecture seule l’espace de stockage public d’une autre ressource. L’objet renvoyé donne uniquement accès à `HasData`, à `HasValue` et aux méthodes `Get*`. En l’absence de fichier, `HasData` vaut `false`, tandis qu’une chaîne qui ne représente pas un GUID valide provoque une erreur.

L’argument `contentType` est une valeur de type `CVR.CVRContentType`. Pour accéder à ce type, chargez d’abord le module `CVR`, comme dans l’exemple suivant.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Les valeurs acceptées sont `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` et `CVR.CVRContentType.World`.

L’exemple [Stockage persistant](../examples/persistence) présente un script complet.
