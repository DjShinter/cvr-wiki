---
title: Dépannage des scripts WASM
description: Symptômes, causes et solutions pour les problèmes les plus fréquents à la compilation et à l’exécution des scripts WASM de CVR.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Cette page décrit les problèmes les plus courants lors de l’écriture de scripts WASM pour CVR, en précisant dans chaque cas comment les reconnaître, ce qui les provoque et ce qu’il faut corriger. Elle couvre les échecs à la compilation dans Unity ou à la publication par le CCK, les erreurs en jeu et les problèmes de logique liés aux autorisations, à la sérialisation, au réseau et au stockage.

La page [Erreurs de compilation et débogage](errors-and-debugging.md) répertorie tous les codes de diagnostic du validateur, explique les causes propres à ChilloutVR des erreurs du compilateur C# et indique où trouver le journal du jeu ainsi que les lignes à y rechercher.

## Problèmes à la compilation [#build-time]

### Pourquoi la première compilation avec le CCK reste-t-elle sur « Installing... » ? [#first-cck-build-hangs-at-installing]

Lors de la première compilation, la barre de progression peut rester sur « Installing .NET SDK » ou « Installing WASI SDK » plus de quelques minutes. Ce délai est normal, car le CCK télécharge les SDK .NET et WASI ainsi que son module WASM dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application. Laissez l’installation se terminer pour que les compilations suivantes puissent réutiliser les fichiers mis en cache. Si le téléchargement est effectivement bloqué, supprimez les dossiers incomplets `local-dotnet/` et `wasi-sdk/`, puis relancez la compilation pour que `WasmBuildUtility.EnsureDotnetInstalled` les télécharge à nouveau.

### Pourquoi la compilation d’une classe dérivée de WasmBehaviour échoue-t-elle avec `error CS0103` ? [#error-cs0103-inside-a-wasmbehaviour-subclass]

La fenêtre Console d’Unity affiche `The name 'Foo' does not exist in the current context` alors même que le type a bien été importé. Pour publier le module WASM, `Microsoft.NET.Sdk` s’appuie sur les assemblies d’adaptation du module WASM du CCK, qui ne couvrent qu’une partie de la DLL `UnityEngine`. L’utilisation d’un type absent de ces assemblies, comme `UnityEngine.Application`, fait donc échouer dotnet publish, même si le code a compilé dans l’éditeur Unity. Supprimez l’utilisation du type ou remplacez-la par un appel à une API exposée. La page [API non exposées](api/not-exposed.md) répertorie les éléments indisponibles.

### Pourquoi la publication échoue-t-elle avec `error NETSDK1005` faute de framework compatible ? [#error-netsdk1005-no-matching-frameworks]

Si la commande dotnet publish signale une erreur concernant le framework cible, c’est que la version de dotnet installée ne correspond pas à celle que le CCK fixe dans `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` dans la version actuelle du CCK). Supprimez le dossier `local-dotnet` dans `CVRBuildTools`, puis relancez la compilation pour que le CCK réinstalle la version exacte.

### Pourquoi le CCK affiche-t-il `WasmCompilationException: Failed To Compile Wasm` ? [#wasmcompilationexception-failed-to-compile-wasm]

Lorsque le script ne compile pas pour WASM, le CCK lève cette exception, précédée d’une ou plusieurs lignes `error`, le plus souvent `error CS*`. Le message d’exception indique le code de sortie de `dotnet publish` et reprend toute sa sortie à l’exception des avertissements. Remontez jusqu’aux lignes d’erreur dans la fenêtre Console d’Unity pour corriger le code en cause. Les causes courantes sont l’utilisation d’une API non exposée (voir plus haut), une méthode générique que le compilateur ne peut résoudre sans réflexion avec le réglage `IlcDisableReflection=true`, ou des méthodes `async void` qui laissent un `Task` sortir de la portée d’`Update` ou d’un gestionnaire d’événement.

### Pourquoi ILC signale-t-il des erreurs liées à la réflexion ? [#ilc-complains-about-reflection]

Les avertissements `IL2026`, `IL3050` ou `IL3002` qui contiennent « Using dynamic code » sont traités comme des erreurs lorsque le code a besoin de la réflexion à l’exécution, car le fichier csproj contient par défaut `<IlcDisableReflection>true</IlcDisableReflection>`. Supprimez de préférence le recours à la réflexion, dont les liaisons Unity n’ont pratiquement jamais besoin. Il est également possible de définir `CCKWasmProjectDescriptor.enableReflection = true`, ce qui augmente sensiblement la taille du module.

## Erreurs d’exécution dans le journal de CVR [#runtime-errors-visible-in-the-cvr-log]

Chaque fois qu’une liaison transmet une exception au script, l’hôte consigne également la ligne `<import> threw <Type>, dispatching to the wasm module to handle.` dans le journal de CVR, avec le nom de l’import concerné, par exemple `Transform_set_position_1`.

### Pourquoi l’écriture échoue-t-elle avec `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` ? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

L’exception survient lorsqu’un script tente de modifier un objet qui se trouve hors de sa racine de contenu, par exemple l’avatar d’un autre joueur ou, depuis un prop, un objet du monde. Les objets externes restent accessibles en lecture, tandis que l’écriture nécessite une référence à un objet enfant de la racine du contenu auquel le script appartient. Si la portée de l’objet cible est `None`, l’objet appartient à une ressource de prefab. Utilisez une instance dans la scène.

### Pourquoi l’appel échoue-t-il avec `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` ? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Certains appels, comme `Prop.Destroy`, ne fonctionnent que sur le client du propriétaire du contenu. Dans le cas d’un prop, ce propriétaire est le joueur qui l’a fait apparaître. Vérifiez que `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` avant d’effectuer l’appel, ou envoyez un message réseau au propriétaire pour que son client l’effectue.

### Pourquoi chaque appel à Unity lève-t-il une exception dans un script d’avatar ? [#every-unity-call-throws-in-an-avatar-script]

Un script d’avatar lève `WasmAccessDeniedException` avec le message « this script runs as None » même pour un simple accès en lecture comme `transform.position`, alors que le même script fonctionne en mode de test du CCK et sur les props. Le client attribue aux racines d’avatar la valeur `None` pour le contexte d’objet comme pour le contexte de propriétaire, et aucun masque d’accès n’accepte `None` (voir [Autorisations et contrôle d’accès](permissions.md#layer-2-the-script-context)). Dans cette version, le script ne peut pas corriger le problème. Limitez la logique de l’avatar aux appels qui ne font l’objet d’aucun contrôle d’accès, ou déplacez-la dans un prop ou un monde.

### Pourquoi un appel du script reste-t-il sans effet ni message dans le journal ? [#the-script-silently-does-nothing]

Le tableau recense les causes les plus fréquentes lorsqu’un appel reste sans effet et que le journal ne contient aucun message à son sujet.

| Cause | Que vérifier |
| --- | --- |
| La fonction est réservée aux mondes et le script tourne dans un prop ou un avatar. L’éditeur de liens des props ne fournit pas cette fonction, donc l’import est remplacé par une implémentation vide. | [Liaisons disponibles](api/bindings-surface.mdx) et [Architecture](architecture.md#what-only-the-world-linker-has). |
| Aucune liaison n’expose cette fonction dans le client. | Recherchez dans le jeu la classe de liaison du type (par exemple `WasmScripting.Bindings.UnityEngine.TransformLinks`), la classe de liaison de compatibilité `WasmScripting.Bindings.Legacy2022.Legacy2022Links` ou les classes de liaison propres à CVR (`PlayerBindings` et les classes apparentées). |
| La surcharge appelée ne fait pas partie de celles qui sont exposées aux props et aux avatars. Dans la version actuelle du jeu, c’est le cas de `new Texture2D(...)` et de `Graphics.DrawMeshInstanced`, dont seule la surcharge ajoutée par les imports de compatibilité avec Unity 2022 est exposée aux props. | Le badge du membre sur sa [page de référence](api/types/) indique la surcharge utilisable. |
| Le module du CCK déclare l’API, mais le jeu ne fournit aucune liaison pour elle (`CVR.CVRClone`). | [API non exposées](api/not-exposed.md#in-the-module-but-not-callable). |
| Un appel à une implémentation vide a renvoyé un objet. La référence `0` renvoyée par l’appel passe le test de nullité. L’appel suivant sur cette référence échoue ou agit sur un autre objet. | Vérifiez le type de contenu avant l’appel. |
| Le nom d’une méthode d’événement diffère de celui dans `UnityEvents` ou `GameEvents`. | Utilisez `OnWorldPermissionsChanged`. Le nom `OnPermissionsResult` ne déclenche aucun appel. |
| Un appel persistant de UnityEvent n’a pas été redirigé. | Vérifiez que la cible est une classe dérivée de `WasmBehaviour`, puis recompilez. |
| Un garde-fou a limité la valeur. Par exemple, `Light.cullingMask` exclut les calques 13 à 15, et la distance d’affichage des ombres est plafonnée. | [Limites](limits.md#guards). |

Pour orienter le diagnostic, comparez les noms des méthodes d’événement à ceux des énumérations `WasmScripting.Enums.UnityEvents` et `GameEvents`, puis vérifiez les appels dans les listes de liaisons. Placez le code réservé aux mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Pourquoi `TrapException` apparaît-elle dans le journal ? [#trapexception-in-the-log]

L’exception signale un dépassement du budget de calcul de l’appel ou une interruption WASM dans le module invité, par exemple à la suite d’un accès mémoire hors limites, d’une instruction unreachable ou d’une exception non interceptée. Si l’interruption se produit au chargement ou à la création d’un comportement, la machine virtuelle est considérée comme défaillante et ne traite plus aucun événement. Lors d’un événement ultérieur, l’interruption est consignée dans le journal et la machine virtuelle poursuit son exécution. Un dépassement de budget dans `Update` se répète donc à chaque image.

Répartissez les traitements coûteux sur plusieurs images, évitez les longues boucles qui parcourent les joueurs ou les objets de la scène et interceptez les exceptions attendues dans les gestionnaires. Le budget de calcul est plafonné à 50 ms par appel et à 50 ms par seconde pour les props et les avatars, et à 200 ms par appel et à 200 ms par seconde pour les mondes (voir [Limites](limits.md#compute-budget)).

### Pourquoi un appel lié aux textures, aux shaders ou à la physique lève-t-il `InvalidOperationException` ? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Cette exception signifie qu’un garde-fou a rejeté les arguments. Les garde-fous refusent les textures de plus de 16 384 pixels, celles qui dépassent 1 Gio et celles qui ne sont pas initialisées. Les propriétés globales de shaders doivent porter l’un des préfixes `_CCK`, `_AudioTexture` ou `_Udon`. Une gravité supérieure à 1 000 ou une valeur non finie est également refusée. Respectez les seuils et les conditions de la page [Limites](limits.md#guards).

### Pourquoi `OnWorldPermissionsChanged` ne se déclenche-t-il jamais ? [#onworldpermissionschanged-never-fires]

Le script peut rester sans réaction quand l’utilisateur active ou désactive une autorisation dans l’interface de CVR si le nom de la méthode ne correspond pas exactement à celui de l’énumération, si la méthode est statique ou si elle prend des paramètres. La recherche utilise `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` et repère donc aussi les méthodes privées. Vérifiez que la signature est exactement `void OnWorldPermissionsChanged()`.

## Changements de comportement en jeu sans erreur signalée après recompilation [#runtime-silent-behaviour-changes-after-rebuild]

### Pourquoi un champ public reprend-il sa valeur par défaut après recompilation ? [#public-field-reset-after-rebuild]

Après une compilation avec le CCK, un champ `public` peut perdre la valeur réglée dans la fenêtre Inspector d’Unity et reprendre sa valeur par défaut si son type n’est pas pris en charge ou si la classe qui le contient n’est pas marquée avec `[WasmSerialized]`. Choisissez un type pris en charge (voir [Sérialisation](serialization.md)) ou ajoutez `[WasmSerialized]` à la classe s’il s’agit d’un type personnalisé.

### Pourquoi un champ privé est-il réinitialisé à chaque chargement ? [#private-field-resets-on-every-load]

Si un compteur privé ou un cache censé conserver son état repart de zéro au rechargement du script, c’est parce que les champs privés sont exclus de la sérialisation par défaut. Ajoutez `[WasmSerialized]` au champ pour qu’il soit sérialisé.

### Pourquoi un champ public conserve-t-il sa valeur alors qu’il devrait être réinitialisé ? [#public-field-unexpectedly-persists]

Un champ public qui mémorise l’état de l’interface ou la valeur d’un compteur de débogage conserve sa valeur, car les champs publics sont sérialisés par défaut. Ajoutez `[NonWasmSerialized]` au champ pour l’exclure de la sérialisation.

## Échanges réseau [#networking]

### Pourquoi `Networking.SendMessage` échoue-t-il sans signaler d’erreur ? [#networkingsendmessage-silently-fails]

Lorsqu’aucun client distant ne reçoit le message envoyé par `Networking.SendMessage(...)`, il se peut que le bloc de données dépasse 8 113 octets ou que la file d’attente d’envoi dépasse 256 Ko. Dans ces deux cas, `Networking.WillMessageBeDropped(size)` renvoie vrai. Le budget d’envoi en pointe peut aussi être épuisé. Consultez `Networking.NetworkCloggedPercentage()` et espacez les envois tant que la valeur reste élevée. Vérifiez également si tous les identifiants de `playerIds` correspondent à des joueurs qui ont quitté l’instance ou au seul joueur local. Pour que le client émetteur reçoive sa propre diffusion, utilisez `loopback: true`.

Selon la cause, fractionnez le bloc de données, espacez les envois ou actualisez la liste des joueurs. La page [Échanges réseau](networking.md) détaille toutes les conditions dans lesquelles un message est rejeté.

### Pourquoi les gestionnaires s’exécutent-ils sur les mauvais clients ? [#handlers-fire-on-the-wrong-client]

Un traitement destiné à un seul client peut s’exécuter sur tous les clients ou sur aucun, car tous exécutent le même script et seul le code de ce script désigne le joueur qui fait autorité. La condition `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` reste fausse sur tous les clients, puisque `GetInstanceOwner()` est une méthode provisoire qui ne renvoie aucun joueur réel dans la version actuelle du jeu.

Désignez le joueur qui fait autorité dans le script. Sur chaque client, sélectionnez dans `Player.GetAllPlayers()` le joueur dont l’identifiant réseau est le plus bas, ce qui donne le même résultat partout, puis quittez la méthode immédiatement si ce joueur diffère de `LocalPlayer.PlayerObject`. À la réception, n’acceptez que l’état envoyé par le joueur qui fait autorité. La section [Choix du joueur qui fait autorité](networking.md#authority-patterns) fournit la fonction utilitaire et décrit la gestion des arrivées et des départs. Dans un prop, utilisez la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` pour réserver ce traitement au joueur qui a fait apparaître le prop.

## Stockage de fichiers [#file-storage]

### Pourquoi les appels à `FileStorage` lèvent-ils une exception ou restent-ils sans effet ? [#filestorage-calls-throw-or-do-nothing]

Dans les scripts de prop et d’avatar, les fonctions de stockage sont remplacées par des implémentations vides et les appels restent sans effet, sans lever d’exception. Dans un script de monde, les appels lèvent une exception avec le message « File Storage API is currently not permitted. » tant que l’utilisateur n’a pas accordé l’autorisation `FileStorageApiAllowed`.

Pour un avatar ou un prop, transférez la logique de stockage à un script de monde et laissez ce script déterminer quel client enregistre les données. Dans le script de monde, appelez `WorldPermissions.Request(...)` une seule fois dans `Start`, puis limitez les appels à `FileStorage` aux cas où `CurrentPermissions.FileStorageApiAllowed` est vrai.

### Pourquoi la première sauvegarde échoue-t-elle avec `ArgumentNullException` ? [#the-first-save-throws-argumentnullexception]

Même lorsque l’utilisateur a autorisé le stockage, l’écriture d’un nouveau fichier lève `ArgumentNullException`. Il en va de même pour `ReadFile`, `GetFileSize` et `DeleteFile` si le nom indiqué ne correspond à aucun fichier. Dans la version actuelle du jeu, la recherche par nom renvoie un résultat vide si le fichier n’existe pas, sauf si l’utilisateur a aussi accordé `FileStorageReadRawFiles`. Demandez `FileStorageReadRawFiles = true` en même temps que `FileStorageApiAllowed` et vérifiez `FileExists` avant toute lecture. Le problème ne se manifeste pas en mode de test du CCK dans l’éditeur, car le CCK 4.0.3-Preview.2-WASM embarque une implémentation du stockage plus récente que celle du jeu. La page [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build) recense toutes ces différences.

### Pourquoi les écritures échouent-elles lorsque le monde approche de son quota ? [#quota-exceeded]

Une écriture échoue si elle porte la taille totale du dossier `LocalStorage` du monde au-delà de la limite en octets fixée par `FileStorageStorageLimit`, ou si le monde contient déjà 1 000 fichiers. Supprimez des fichiers avant d’écrire ou relancez `WorldPermissions.Request` avec une valeur plus élevée pour `FileStorageStorageLimit` afin de demander une augmentation du quota.

## Redirection des événements Unity [#unityevent-rewiring]

### Pourquoi un appel persistant n’atteint-il pas le script ? [#persistent-call-doesnt-reach-the-script]

Le tableau présente les causes les plus fréquentes lorsqu’un bouton Unity déclenche son événement sans que la méthode s’exécute dans le module WASM.

| Cause | Correction |
| --- | --- |
| L’appel persistant cible toujours le type `WasmBehaviour`. Après compilation, vérifiez dans l’Inspector que la cible indique `WasmRuntimeBehaviour`, le type qui le remplace en jeu. | Recompilez avec le CCK pour relancer la redirection. |
| La méthode n’est pas `public` dans le script. La redirection suppose que les méthodes sont publiques. | Rendez la méthode publique. |
| La méthode a plusieurs paramètres. La redirection prend uniquement en charge les méthodes à un seul argument ou les appels void sans argument. | Regroupez les valeurs dans une structure et transmettez-la sous forme de chaîne ou d’octets dans un seul argument. |

## Demande d’assistance [#asking-for-help]

Pour signaler un problème, indiquez les versions du CCK et d’Unity ainsi que les options choisies dans `CCKWasmProjectDescriptor`. Relevez la ligne d’erreur exacte dans la fenêtre Console d’Unity pour un problème de compilation ou dans `Player.log` pour un problème en jeu (voir [Erreurs de compilation et débogage](errors-and-debugging.md#where-the-log-is) pour localiser le journal). Joignez si possible un script minimal qui reproduit le problème, idéalement sous la forme d’un diff par rapport à l’un des [exemples](/wasm/examples/).

## Ressources complémentaires [#related]

La page [Autorisations et contrôle d’accès](permissions.md) détaille la répartition des liaisons entre les éditeurs de liens et les contrôles d’accès. La page [Autorisations des mondes](world-permissions.md) décrit la procédure de demande et d’approbation, et [Redirection des événements Unity](unity-events-rewiring.md) explique comment le CCK redirige les appels persistants.
