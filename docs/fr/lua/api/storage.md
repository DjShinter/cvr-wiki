---
title: "Stockage"
description: "La variable globale Storage donne accès à un espace de stockage public au format JSON et à un espace privé chiffré par contenu, sur l’ordinateur du joueur local, ainsi qu’aux espaces publics des autres contenus en lecture seule."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage` permet à un script de conserver des données entre les sessions, comme des paramètres, un record ou la progression dans un monde. Les espaces de stockage `Storage.Public` et `Storage.Private` contiennent des paires clé-valeur enregistrées sur l’ordinateur du joueur local pour l’avatar, le prop ou le monde concerné. Seul le propriétaire du contenu peut y écrire. Il n’existe pas de méthode `Save()`, car le jeu enregistre automatiquement les modifications sur le disque.

## Fonctionnement du stockage [#how-storage-works]

Chaque ordinateur conserve les fichiers de son joueur, sans aucun partage sur le réseau. Chaque espace de stockage est associé à l’utilisateur local et à un identifiant de ressource. Chaque joueur possède donc sa propre copie des données du contenu. Tenez-en compte pour les avatars et les props dont l’option d’exécution est désactivée. Le script d’un avatar porté par un autre joueur lit le fichier associé à cet avatar sur l’ordinateur du joueur local, indépendamment de la personne qui le porte.

Les fichiers se trouvent dans le dossier des données du jeu, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` sous Windows, dans le sous-dossier `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. L’espace public correspond au fichier `public.json` et l’espace privé au fichier `private.dat`. La propriété `Storage.Public.Path` donne accès au chemin complet depuis un script.

| Contenu | Taille maximale par espace de stockage |
| --- | --- |
| Avatar | 100 Kio (102 400 octets) |
| Prop | 100 Kio (102 400 octets) |
| Monde | 4 Mio (4 194 304 octets) |

Seules les données du script comptent dans cette limite. Les en-têtes et les octets ajoutés par le chiffrement en sont exclus.

### Enregistrement [#saving]

Les modifications restent en mémoire jusqu’à leur écriture sur le disque. Le jeu vérifie toutes les 5 secondes si des données ont changé et enregistre un espace modifié au plus une fois toutes les 30 secondes. Il enregistre également les données lorsque le dernier script qui utilise cet espace disparaît (suppression du prop, déchargement de l’avatar ou du monde), ainsi qu’à la fermeture du jeu. En cas de plantage, les modifications effectuées depuis la dernière écriture sont perdues.

### Conditions d’accès [#who-can-do-what]

| Opération | Condition d’accès |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` sur `Storage.Public` | Toujours autorisée. |
| `Set*` et `Clear()` sur l’un ou l’autre espace | Le joueur local possède le contenu (tout script de monde, avatar qu’il porte ou prop qu’il a fait apparaître). |
| Toute opération sur `Storage.Private`, y compris la lecture | Même condition, accès réservé au propriétaire. Pour l’avatar ou le prop d’un autre joueur, même la lecture de `Storage.Private` provoque une erreur. |
| `Storage.GetPublicStorage(...)` | Toujours autorisée. |

Lorsque l’option d’exécution est activée, seul le propriétaire exécute un script d’avatar ou de prop. Ces restrictions entrent donc en jeu lorsque l’option est désactivée. La page [Contexte et autorisations](./context-and-permissions) explique le fonctionnement de cette option.

## Variable globale Storage [#storage-global]

| Membre | Description |
| --- | --- |
| `Storage.Public` | [Espace de stockage public](#public-bin). |
| `Storage.Private` | [Espace de stockage privé](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Espace de stockage public en lecture seule](#read-only-public-bin) d’un autre contenu. |

## Membres des espaces de stockage [#bin-members]

Les deux espaces disposent des mêmes membres.

### Propriétés [#properties]

| Nom | Type | Description |
| --- | --- | --- |
| `HasData` | `bool` | Indique si un fichier a été trouvé et chargé. |
| `SizeAllowed` | `int` | Nombre d’octets autorisés pour cet espace (voir le tableau ci-dessus). |
| `CurrentSize` | `int` | Taille des données de l’espace lors du dernier enregistrement par le jeu. L’espace public actualise également cette valeur au chargement du fichier. Pour l’espace privé, elle vaut `0` jusqu’au premier enregistrement. Les appels à `Set*` ne la modifient pas. |
| `Path` | `string` | Chemin complet du fichier. |
| `IsEncrypted` | `bool` | `true` pour l’espace privé, `false` pour l’espace public. |

### Méthodes [#methods]

| Nom | Description |
| --- | --- |
| `GetBoolean(string key) : bool?` | Valeur sous forme de booléen, ou `nil` si elle est absente. |
| `GetNumber(string key) : number?` | Valeur sous forme de nombre, ou `nil` si elle est absente. |
| `GetString(string key) : string?` | Valeur sous forme de chaîne, ou `nil` si elle est absente. |
| `GetTable(string key) : table?` | Valeur sous forme de table, ou `nil` si elle est absente. |
| `HasValue(string key) : bool` | Indique si la clé existe. |
| `SetBoolean(string key, bool? value) : void` | Définit un booléen, ou supprime la clé avec `nil`. |
| `SetNumber(string key, number? value) : void` | Définit un nombre, ou supprime la clé avec `nil`. |
| `SetString(string key, string? value) : void` | Définit une chaîne, ou supprime la clé avec `nil`. |
| `SetTable(string key, table? value) : void` | Enregistre une copie de la table, ou supprime la clé avec `nil`. |
| `Clear() : void` | Supprime toutes les clés. |

:::caution
`SetTable` écarte sans avertissement toute valeur autre que `nil`, un nombre, un booléen, une chaîne ou une table, y compris dans les tables imbriquées. Les fonctions, les coroutines et les valeurs de type userdata, telles que les vecteurs ou les GameObjects, ne sont pas enregistrées. Enregistrez donc `x`, `y` et `z` sous forme de nombres au lieu d’un `Vector3`.

Si une table contient une entrée à l’indice `1`, `SetTable` conserve uniquement sa partie liste (`[1]`, `[2]` et ainsi de suite, jusqu’au premier indice manquant) et élimine toutes les autres clés de la table, y compris les clés nommées. Cette règle s’applique également aux tables imbriquées. Placez les listes et les champs nommés dans des tables distinctes, par exemple `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` enregistre une copie de la table. Toute modification ultérieure de la table d’origine reste donc sans effet sur les données à enregistrer. Rappelez `SetTable` après chaque modification.

## Espace de stockage public [#public-bin]

`Storage.Public` est enregistré en clair au format JSON. Cet espace convient aux paramètres que l’utilisateur peut vouloir modifier à la main et aux données destinées à être lues par d’autres contenus.

## Espace de stockage privé [#private-bin]

`Storage.Private` est enregistré au format binaire chiffré. Il convient aux données d’état que l’utilisateur ne devrait pas pouvoir modifier facilement, comme les scores ou la progression. Le fichier reste sur l’ordinateur de l’utilisateur, donc ne supposez pas qu’il est à l’abri de toute modification (voir [Sécurité](../security#persistence)).

## Espace de stockage public en lecture seule [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` ouvre l’espace de stockage public d’une autre ressource en lecture seule. Un prop peut ainsi lire des paramètres enregistrés par un monde pour le même joueur. L’espace renvoyé dispose uniquement de `HasData`, `HasValue` et des méthodes `Get*`. Si le fichier n’existe pas, `HasData` vaut `false`. Si la chaîne fournie ne représente pas un GUID valide, une erreur interrompt le script. Validez donc les données saisies par l’utilisateur avant de les transmettre.

L’argument `contentType` étant une valeur de type `CVR.CVRContentType`, chargez d’abord le module `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Les valeurs possibles sont `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` et `CVR.CVRContentType.World`.

## Échecs d’enregistrement [#when-saving-goes-wrong]

En cas de problème d’enregistrement, le jeu écrit un message dans `Player.log` sans provoquer d’erreur dans le script. Si un espace dépasse sa taille maximale au moment de l’enregistrement, le jeu ignore l’écriture. Le fichier sur le disque conserve son contenu précédent et une ligne commençant par `Failed to save the persistence file` apparaît dans le journal. La valeur de `CurrentSize` change uniquement à l’enregistrement et reflète donc les modifications avec un décalage. Après un échec, elle conserve la dernière taille enregistrée avec succès. Le jeu attend aussi une nouvelle modification de l’espace avant de réessayer. Limitez la taille des listes qui s’allongent au fil du temps, par exemple en fixant un nombre maximal d’entrées.

Si un fichier est illisible au chargement du contenu, le jeu initialise un espace vide, conserve le fichier endommagé au même emplacement en ajoutant `.broken.load` à son nom et inscrit `Failed to load the persistence file ... The file has been Reset...` dans le journal. Pour le script, `HasData` vaut alors `false`, comme lors de la première exécution.

## Tests [#testing]

Pour reproduire une première exécution, supprimez le dossier de la ressource sous `Persistence` alors que le contenu n’est pas chargé, par exemple en fermant le jeu. Sinon, le jeu réécrit les modifications en attente à son déchargement. Le moyen le plus rapide de vérifier les données enregistrées par le script consiste à ouvrir `public.json` dans un éditeur de texte.

Pour un script complet, voir l’exemple [Stockage persistant](../examples/persistence).
