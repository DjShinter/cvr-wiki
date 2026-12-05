---
title: Dépannage
description: Repérez et corrigez les problèmes les plus fréquents à la compilation et à l’exécution des scripts WASM de CVR.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Si votre script WASM ne fonctionne pas comme prévu, repérez à quel moment le problème se produit. Cette page couvre les erreurs de compilation dans Unity ou lors de la publication par le CCK, les erreurs en jeu et les problèmes de logique liés aux autorisations, à la sérialisation, au réseau et au stockage.

Pour retrouver les codes de diagnostic du validateur, comprendre les erreurs du compilateur C# dans ChilloutVR ou savoir où trouver le journal du jeu et quelles lignes y chercher, consultez [Erreurs de compilation et débogage](errors-and-debugging.md).

## À la compilation

### La première compilation avec le CCK reste bloquée sur « Installing... »

Lors de votre première compilation, la barre de progression affiche « Installing .NET SDK » ou « Installing WASI SDK » pendant plus de quelques minutes. Le CCK télécharge alors le SDK .NET, le SDK WASI et son module WASM dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application. Laissez la première installation se terminer. Les compilations suivantes réutilisent les fichiers mis en cache. Si le téléchargement est vraiment bloqué, supprimez les dossiers incomplets `local-dotnet/` et `wasi-sdk/`, puis relancez la compilation. `WasmBuildUtility.EnsureDotnetInstalled` les téléchargera de nouveau.

### `error CS0103` dans une classe dérivée de WasmBehaviour

La Console d’Unity affiche `The name 'Foo' does not exist in the current context` alors que vous avez bien importé le type. Pour publier le module WASM, `Microsoft.NET.Sdk` utilise les assemblies d’adaptation du module WASM du CCK à la place de la DLL `UnityEngine` complète. Un type absent de ces assemblies, comme `UnityEngine.Application`, provoque donc une erreur à l’étape dotnet publish même si la compilation dans l’éditeur Unity a réussi. Retirez cet appel ou remplacez-le par une API exposée. Consultez la liste des [API non exposées](api/not-exposed.md).

### `error NETSDK1005` et absence de framework compatible

Si dotnet publish signale un problème avec le framework cible, la version de dotnet installée diffère de celle fixée dans `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` dans le CCK actuel). Supprimez le dossier `local-dotnet` dans `CVRBuildTools` et relancez la compilation pour que le CCK installe la version attendue.

### `WasmCompilationException: Failed To Compile Wasm`

La compilation par le CCK échoue et affiche cette exception, précédée d’une ou plusieurs lignes `error`, généralement `error CS*`. Le texte de l’exception donne aussi le code de sortie de `dotnet publish` et reprend toutes les lignes de sortie sauf les avertissements. Votre script ne compile pas pour WASM. Remontez jusqu’aux lignes d’erreur dans la console Unity et corrigez-les. Les causes courantes sont l’utilisation d’une API non exposée (voir plus haut), une méthode générique que le compilateur ne peut pas résoudre sans réflexion avec `IlcDisableReflection=true`, ou des méthodes `async void` qui renvoient un `Task` hors de la portée d’`Update` ou d’un gestionnaire d’événement.

### ILC signale un problème de réflexion

Les avertissements `IL2026`, `IL3050` ou `IL3002` contenant « Using dynamic code » sont traités comme des erreurs. Votre code a besoin de la réflexion à l’exécution, alors que le fichier csproj contient par défaut `<IlcDisableReflection>true</IlcDisableReflection>`. Si possible, retirez le code qui utilise la réflexion. Les liaisons Unity en ont rarement besoin. Vous pouvez aussi définir `CCKWasmProjectDescriptor.enableReflection = true`, ce qui augmente sensiblement la taille du module.

## Erreurs visibles dans le journal de CVR en jeu

Quand une liaison transmet une exception à votre script, l’hôte écrit aussi `<import> threw <Type>, dispatching to the wasm module to handle.` dans le journal de CVR. Vous y trouverez le nom de l’import, par exemple `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Vous avez essayé de modifier un objet hors de votre racine de contenu, par exemple l’avatar d’un autre joueur ou un objet du monde depuis un prop. Vous pouvez lire les objets externes. Pour écrire, il vous faut une référence à un objet enfant de votre propre racine. Si la portée de la cible est `None`, l’objet appartient à un asset de prefab. Utilisez une instance dans la scène.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

L’appel fonctionne uniquement sur le client propriétaire du contenu. Pour un prop, c’est le joueur qui l’a fait apparaître. C’est le cas de `Prop.Destroy`, par exemple. Vérifiez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` avant l’appel, ou envoyez un message réseau au propriétaire pour qu’il fasse l’appel.

### Tout appel à Unity dans un script d’avatar lève une exception

Un script d’avatar lève `WasmAccessDeniedException` avec le message « this script runs as None », même pour des lectures comme `transform.position`. Le même script fonctionne dans le mode de test du CCK et sur les props. Pour la racine d’un avatar, le client attribue le contexte d’objet et le contexte de propriétaire `None`. Aucun masque d’accès n’accepte `None` (voir [Autorisations et contrôle d’accès](permissions.md#layer-2-the-script-context)). Dans cette version, vous ne pouvez pas corriger ce problème depuis le script. Limitez le script d’avatar aux appels sans contrôle d’accès, ou déplacez la logique dans un prop ou un monde.

### Le script ne fait rien et ne signale aucune erreur

Un appel reste sans effet et le journal ne contient aucune erreur. Voici les causes les plus fréquentes.

| Cause | Que vérifier |
| --- | --- |
| La fonction est réservée aux mondes et le script tourne dans un prop ou un avatar. L’éditeur de liens des props ne fournit pas cette fonction, donc l’import est remplacé par une implémentation vide. | [Liaisons disponibles](api/bindings-surface.mdx) et [Architecture](architecture.md#what-only-the-world-linker-has). |
| Aucune liaison n’expose cette fonction dans le client. | Recherchez dans le jeu la classe de liaison du type (par exemple `WasmScripting.Bindings.UnityEngine.TransformLinks`) ou les classes de liaison propres à CVR (`PlayerBindings` et les classes apparentées). |
| Seules certaines surcharges sont exposées aux props et aux avatars et vous en appelez une autre. Aucun membre ne présente ce cas dans la version actuelle du jeu. Cette cause ne s’appliquera que si une version ultérieure introduit cette restriction. | Le badge du membre sur sa [page de référence](api/types/) indique la surcharge utilisable. |
| Le module du CCK déclare l’API, mais le jeu ne fournit aucune liaison pour elle (`CVR.CVRClone`). | [API non exposées](api/not-exposed.md#in-the-module-but-not-callable). |
| Un appel à une implémentation vide a renvoyé un objet. La référence `0` renvoyée par l’appel passe le test de nullité. L’appel suivant sur cette référence échoue ou agit sur un autre objet. | Vérifiez le type de contenu avant l’appel. |
| Le nom d’une méthode d’événement diffère de celui dans `UnityEvents` ou `GameEvents`. | Utilisez `OnWorldPermissionsChanged`. Le nom `OnPermissionsResult` ne déclenche aucun appel. |
| Un appel persistant de UnityEvent n’a pas été redirigé. | Vérifiez que la cible est une classe dérivée de `WasmBehaviour`, puis recompilez. |
| Un garde-fou a limité la valeur. Par exemple, `Light.cullingMask` exclut les calques 13 à 15, et la distance d’affichage des ombres est plafonnée. | [Limites](limits.md#guards). |

Vérifiez les noms de vos événements dans les énumérations `WasmScripting.Enums.UnityEvents` et `GameEvents` et vos appels dans les listes de liaisons. Placez le code réservé aux mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` dans le journal

Soit l’appel a dépassé son budget de calcul, soit le module invité a subi une interruption WASM (accès mémoire hors limites, instruction unreachable ou exception non interceptée dans le module invité). Si l’interruption survient au chargement ou à la création d’un comportement, la machine virtuelle est marquée comme plantée et ne traite plus aucun événement. Si elle survient lors d’un événement ultérieur, elle est consignée dans le journal et la machine virtuelle continue à tourner. Si `Update` dépasse son budget, le dépassement se reproduit donc à chaque image.

Répartissez les calculs lourds sur plusieurs images, évitez les longues boucles sur les joueurs ou les objets de la scène et interceptez les exceptions prévues dans vos gestionnaires. Les props et les avatars disposent au maximum de 50 ms de calcul par appel et de 50 ms par seconde. Les mondes disposent de 200 ms par appel et de 200 ms par seconde (voir [Limites](limits.md#compute-budget)).

### `InvalidOperationException` lors d’un appel lié aux textures, aux shaders ou à la physique

Un garde-fou a rejeté les arguments. Les garde-fous refusent les textures de plus de 16 384 pixels ou de plus de 1 Gio, les textures non initialisées, les propriétés globales de shaders sans préfixe `_CCK`, `_AudioTexture` ou `_Udon`, une gravité supérieure à 1 000 et les valeurs non finies. Respectez les valeurs indiquées dans [Limites](limits.md#guards).

### `OnWorldPermissionsChanged` ne se déclenche jamais

L’utilisateur modifie une autorisation dans l’interface de CVR et votre script ne réagit pas. Le nom de la méthode doit correspondre exactement à celui de l’énumération. La méthode doit aussi être une méthode d’instance sans paramètre. Une méthode privée convient, car la recherche utilise `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. Vérifiez que la signature est bien `void OnWorldPermissionsChanged()`.

## Changements de comportement sans erreur en jeu après recompilation

### Un champ public revient à sa valeur par défaut après recompilation

Une valeur réglée dans l’Inspector d’Unity revient à sa valeur par défaut après une compilation avec le CCK. Le champ est `public`, mais son type n’est pas pris en charge ou la classe qui le contient n’a pas l’attribut `[WasmSerialized]`. Choisissez un type pris en charge (voir [Sérialisation](serialization.md)), ou ajoutez `[WasmSerialized]` à la classe si c’est un type personnalisé.

### Un champ privé est réinitialisé à chaque chargement

Un compteur privé ou un cache censé survivre au rechargement du script repart de zéro, car les champs privés ne sont pas sérialisés par défaut. Ajoutez `[WasmSerialized]` au champ.

### Un champ public conserve sa valeur alors qu’il devrait être réinitialisé

Un champ qui stocke l’état de l’interface ou un compteur de débogage garde sa valeur, car les champs publics sont sérialisés par défaut. Ajoutez `[NonWasmSerialized]` au champ.

## Réseau

### `Networking.SendMessage` échoue sans signaler d’erreur

Vous appelez `Networking.SendMessage(...)` et aucun client distant ne reçoit le message. Le bloc de données peut dépasser 8 113 octets ou la file d’attente d’envoi peut dépasser 256 Ko. Dans les deux cas, `Networking.WillMessageBeDropped(size)` renvoie vrai. Vous avez peut-être épuisé le budget d’envoi en pointe. Consultez `Networking.NetworkCloggedPercentage()` et réduisez la fréquence d’envoi tant que la valeur reste élevée. Il se peut aussi que tous les identifiants dans `playerIds` désignent des joueurs partis, ou uniquement votre propre joueur. Pour recevoir votre propre diffusion, utilisez `loopback: true`.

Selon la cause, découpez le bloc de données, envoyez moins souvent ou actualisez la liste des joueurs. Consultez [Réseau](networking.md) pour connaître toutes les conditions dans lesquelles un message est écarté.

### Les gestionnaires se déclenchent sur le mauvais client

Le code prévu pour un seul client s’exécute sur tous les clients ou sur aucun. Tous exécutent le même script, qui doit désigner le joueur qui fait autorité. Si vous utilisez la condition `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, le code ne s’exécute sur aucun client. Dans la version actuelle du jeu, `GetInstanceOwner()` est une méthode provisoire qui ne renvoie aucun joueur réel. La condition est donc toujours fausse.

Désignez vous-même le joueur qui fait autorité. Sur chaque client, prenez le joueur dont l’identifiant réseau est le plus bas dans `Player.GetAllPlayers()`. Le résultat est le même partout. Quittez la méthode immédiatement sauf si ce joueur est `LocalPlayer.PlayerObject`. À la réception, acceptez l’état envoyé uniquement par ce joueur. La page [Réseau](networking.md#authority-patterns) contient la fonction utilitaire et explique comment gérer les arrivées et les départs. Dans un prop, testez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` pour donner l’autorité au joueur qui l’a fait apparaître.

## Stockage de fichiers

### Les appels à `FileStorage` lèvent une exception ou restent sans effet

Dans un prop ou un avatar, les fonctions sont remplacées par des implémentations vides qui ne lèvent aucune exception. Dans un monde, elles lèvent une exception avec le message « File Storage API is currently not permitted. » tant que l’utilisateur n’a pas accordé l’autorisation `FileStorageApiAllowed`.

Si votre script tourne sur un avatar ou un prop, déplacez le stockage de fichiers dans un script de monde et laissez ce script décider quel client enregistre les données. Dans un script de monde, appelez `WorldPermissions.Request(...)` une fois dans `Start` et ne faites les appels à `FileStorage` que si `CurrentPermissions.FileStorageApiAllowed` est vrai.

### La première sauvegarde lève `ArgumentNullException`

L’utilisateur a autorisé le stockage de fichiers, mais l’écriture d’un fichier qui n’existe pas encore lève `ArgumentNullException`. Le même problème touche `ReadFile`, `GetFileSize` et `DeleteFile` avec un nom qui ne correspond à aucun fichier. Dans la version actuelle du jeu, la recherche d’un fichier inexistant ne renvoie aucun résultat à moins que l’autorisation `FileStorageReadRawFiles` ait aussi été accordée. Demandez `FileStorageReadRawFiles = true` en même temps que `FileStorageApiAllowed` et vérifiez `FileExists` avant la lecture. Le problème ne se manifeste pas dans le mode de test du CCK dans l’éditeur, car le CCK 4.0.3-Preview.2-WASM utilise un code de stockage plus récent que le jeu. La page [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build) détaille ces différences.

### Quota dépassé

Les écritures commencent à échouer lorsque le monde approche de son quota. L’écriture ferait dépasser au dossier `LocalStorage` du monde la limite totale de `FileStorageStorageLimit` octets, ou le monde contient déjà 1 000 fichiers. Supprimez des fichiers avant d’écrire ou demandez un quota plus élevé en appelant à nouveau `WorldPermissions.Request` avec une valeur supérieure pour `FileStorageStorageLimit`.

## Redirection des UnityEvent

### Un appel persistant n’atteint pas le script

Le bouton Unity déclenche l’événement, mais la méthode ne s’exécute pas dans le module WASM. Voici les causes les plus courantes.

| Cause | Correction |
| --- | --- |
| L’appel persistant cible toujours le type `WasmBehaviour`. Après compilation, vérifiez dans l’Inspector que la cible indique `WasmRuntimeBehaviour`, le type qui le remplace en jeu. | Recompilez avec le CCK pour relancer la redirection. |
| La méthode n’est pas `public` dans le script. La redirection suppose que les méthodes sont publiques. | Rendez la méthode publique. |
| La méthode a plusieurs paramètres. La redirection prend uniquement en charge les méthodes à un seul argument ou les appels void sans argument. | Regroupez les valeurs dans une structure et transmettez-la sous forme de chaîne ou d’octets dans un seul argument. |

## Demander de l’aide

Quand vous signalez un problème, indiquez les versions du CCK et d’Unity, les options choisies dans `CCKWasmProjectDescriptor` et la ligne d’erreur exacte. Pour un problème de compilation, prenez-la dans la console Unity. Pour un problème en jeu, prenez-la dans `Player.log` (voir [Erreurs de compilation et débogage](errors-and-debugging.md#where-the-log-is) pour trouver le journal). Joignez si possible un script minimal qui reproduit le problème, idéalement sous la forme d’un diff par rapport à l’un des [exemples](/wasm/examples/).

## Voir aussi

La page [Autorisations et contrôle d’accès](permissions.md) explique la répartition entre les éditeurs de liens et les contrôles d’accès. La page [Autorisations des mondes](world-permissions.md) décrit comment demander et accorder des autorisations. La page [Redirection des événements Unity](unity-events-rewiring.md) explique comment les appels persistants sont redirigés.
