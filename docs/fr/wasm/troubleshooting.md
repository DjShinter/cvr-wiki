---
title: Dépannage des scripts WASM
description: "Quand un script ne fonctionne pas : symptômes, causes et solutions des problèmes les plus courants de compilation et d’exécution des scripts WASM de CVR."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Cette page présente les difficultés les plus courantes lors de l’écriture de scripts WASM pour CVR, avec les symptômes observables, leurs causes et les corrections à apporter. Elle distingue les problèmes à la compilation dans Unity, les problèmes en jeu avec ou sans erreur dans le journal, et ceux liés aux autorisations, au stockage, aux échanges réseau et aux UnityEvents.

La page [Erreurs de compilation et débogage](errors-and-debugging.md) recense tous les codes de diagnostic du validateur et les causes propres à ChilloutVR des erreurs du compilateur C#. Elle indique aussi où se trouve le journal du jeu et quelles lignes y rechercher.

## Problèmes à la compilation [#build-time]

### Pourquoi la première compilation avec le CCK reste-t-elle sur « Installing... » ? [#first-cck-build-hangs-at-installing]

Lors de la première compilation, la barre de progression peut rester plus de quelques minutes sur « Installing .NET SDK » ou « Installing WASI SDK ». Il est normal de devoir patienter, car le CCK télécharge le SDK .NET, le SDK WASI et le module WASM du CCK dans le dossier `ChilloutVR/CVRBuildTools/` des données d’application locales. Laissez cette première compilation se terminer pour que les suivantes puissent réutiliser les fichiers téléchargés. Si le téléchargement est réellement bloqué, supprimez le dossier incomplet `local-dotnet` ou `wasi-sdk`, puis relancez la compilation pour télécharger à nouveau son contenu.

### Pourquoi un type importé provoque-t-il une erreur `error CS0103` ? [#error-cs0103-for-a-type-that-is-clearly-imported]

La fenêtre Console d’Unity affiche `The name 'Foo' does not exist in the current context`, alors que la compilation propre à Unity a accepté le script. Le CCK compile les scripts une deuxième fois à partir de son module WASM, qui ne contient que les parties de Unity accessibles aux scripts. Les types absents de ce module (par exemple `UnityEngine.Application`) provoquent donc une erreur à cette étape. Supprimez les appels à ce type ou remplacez-les par une solution disponible. La page [API non exposées](api/not-exposed.md) recense les éléments absents.

### `error CS0104`: 'Object' is an ambiguous reference [#error-cs0104-object-is-an-ambiguous-reference]

Lors de la compilation, le CCK ajoute `using System;` et quelques autres espaces de noms à chaque script. Le nom `Object` seul peut donc désigner `System.Object` ou `UnityEngine.Object`. Écrivez `UnityEngine.Object` en toutes lettres.

### `error NETSDK1005`: No matching frameworks [#error-netsdk1005-no-matching-frameworks]

Le SDK .NET installé ne correspond pas à la version fixée par le CCK (`10.0.100-preview.5.25277.114` dans la version actuelle du CCK). Supprimez le dossier `local-dotnet` dans `CVRBuildTools` et laissez la compilation réinstaller la version exacte.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

La compilation avec le CCK échoue en affichant cette exception, précédée d’une ou plusieurs lignes `error`, le plus souvent `error CS`. Le texte de l’exception indique aussi le code de sortie de `dotnet publish` et reproduit toutes les lignes de sa sortie hormis les avertissements. Remontez jusqu’aux lignes d’erreur dans la fenêtre Console d’Unity et corrigez les problèmes signalés. Les causes habituelles sont l’utilisation d’un membre inaccessible aux scripts, du code qui nécessite la réflexion alors qu’elle est désactivée (le réglage par défaut), ou l’absence de `partial` sur une classe dérivée de `WasmBehaviour` (`CS0260`).

### Pourquoi des avertissements ou des erreurs liés à la réflexion apparaissent-ils ? [#reflection-warnings-or-errors]

Les diagnostics `IL2026`, `IL3050` ou `IL3002` concernent la réflexion ou comprennent la mention « Using dynamic code ». Une partie du code nécessite la réflexion à l’exécution, que la configuration de compilation par défaut désactive. Il est préférable de supprimer le recours à la réflexion, dont les scripts n’ont presque jamais besoin. Il est également possible d’activer `enableReflection` dans le `CCKWasmProjectDescriptor`, mais cela augmente considérablement la taille du module.

## Erreurs en jeu consignées dans le journal [#runtime-an-error-in-the-log]

Lorsque le jeu refuse un appel, il indique dans le journal le nom de l’appel et le type de l’exception. Le script reçoit une exception portant le même message (voir [Exceptions dans les scripts](errors-and-debugging.md#exceptions-in-your-script)).

### Pourquoi un bloc `catch` ciblant un type d’exception précis ne s’exécute-t-il jamais ou ne compile-t-il pas ? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Dans un build Release (par défaut pour Build & Test et les envois), toute exception levée par le jeu dans le script arrive sous la forme d’une `WasmScripting.WasmRemoteException`, quel que soit le type indiqué dans le journal. Dans un build Debug (mode de test du CCK ou option Enable Debugging du `CCKWasmProjectDescriptor`), chaque exception est encapsulée avant de parvenir au bloc `catch`. Il est également impossible de nommer directement ces types. Le type `WasmRemoteException` est absent du module du CCK utilisé par Unity pour compiler les scripts, et `catch (WasmAccessDeniedException)` fait échouer la compilation du CCK avec `CS0246`. Interceptez `Exception` et consultez `e.GetBaseException().Message` (voir [Exceptions dans les scripts](errors-and-debugging.md#exceptions-in-your-script)).

### `requires Self scope, the target object is ExternalContent.` [#requires-self-scope-the-target-object-is-externalcontent]

Le script a tenté de modifier un objet extérieur à son propre contenu, par exemple l’avatar d’un autre joueur ou, depuis un prop, un objet du monde. La lecture est possible sur les autres contenus, mais l’écriture exige un objet appartenant au monde, au prop ou à l’avatar du script. Si le jeu indique `None` pour la cible, l’objet est une ressource de prefab. Utilisez alors une instance dans la scène.

### `requires Self owner context, this script runs as Other.` [#requires-self-owner-context-this-script-runs-as-other]

L’appel est réservé au client du propriétaire du contenu, qui est, dans le cas d’un prop, le joueur qui l’a fait apparaître. C’est par exemple le cas de `Prop.Destroy`. Vérifiez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` avant l’appel, ou envoyez un message réseau au joueur qui a fait apparaître le prop pour que son client effectue l’appel.

### Pourquoi chaque appel à Unity lève-t-il une exception dans un script d’avatar ? [#every-unity-call-throws-in-an-avatar-script]

Un script d’avatar lève une exception avec le message « this script runs as None », même pour des accesseurs en lecture tels que `transform.position`, alors que le même script fonctionne en mode de test du CCK et dans les props. Dans la version actuelle du jeu, aucun propriétaire n’est attribué aux scripts d’avatar. Tous les appels qui vérifient à quels objets le script peut accéder sont donc refusés, sans solution côté script (voir [Autorisations et contrôle d’accès](permissions.md#avatar-scripts)). Limitez la logique des avatars aux appels disponibles dans ce contexte (les méthodes de lecture de CVR, `Networking`, `Debug.Log`) ou déplacez-la dans un prop ou un monde.

### Pourquoi `TrapException` apparaît-elle dans le journal ? [#trapexception-in-the-log]

Le jeu a interrompu un appel parce qu’il a dépassé son budget de calcul ou que le script a rencontré une erreur fatale. Si l’interruption survient pendant la création des comportements du contenu, ses scripts sont considérés comme défaillants et leur exécution s’arrête définitivement. Un dépassement de budget au milieu du code lors d’un événement ultérieur a le même effet. Le jeu continue à tenter des appels, mais tous les appels suivants à ce contenu échouent immédiatement. Le journal affiche donc une `TrapException` à chaque image et aucun de ses scripts ne s’exécute avant le prochain chargement du contenu. Une exception non interceptée dans `OnWorldPermissionsChanged` produit aussi une `TrapException` dans le journal, mais les scripts continuent alors de s’exécuter.

Répartissez les traitements lourds sur plusieurs images et évitez les longues boucles qui parcourent les joueurs ou les objets de la scène. Le budget des props et des avatars est limité à 50 ms par appel et à environ 50 ms de calcul par seconde. Pour les mondes, il est de 200 ms par appel et d’environ 200 ms par seconde (voir [Limites](limits.md#compute-budget)).

### Pourquoi un appel lié aux textures, aux shaders ou à la physique lève-t-il une exception ? [#an-exception-from-a-texture-shader-or-physics-call]

Un garde-fou a rejeté les arguments. Les garde-fous refusent les textures de plus de 16 384 pixels de côté ou de 1 Gio, les textures non initialisées, les propriétés globales de shaders dépourvues d’un préfixe `_CCK`, `_AudioTexture` ou `_Udon`, les valeurs de gravité supérieures à 1 000 et les nombres non finis. Respectez les seuils indiqués sur la page [Limites](limits.md#guards).

### Pourquoi une erreur dans un script empêche-t-elle l’exécution d’`Update` dans les autres scripts ? [#one-scripts-error-stops-other-scripts-update]

Les comportements activés d’un même contenu reçoivent tous `Update` (et les autres événements par image) les uns après les autres, au cours d’une même passe, dans un ordre impossible à maîtriser (`[DefaultExecutionOrder]` est sans effet, voir [Ordre d’exécution](events.md#execution-order)). Une exception non interceptée dans l’`Update` d’un comportement interrompt cette passe pour l’image en cours. Les comportements qui attendaient leur tour ne reçoivent donc pas non plus leur `Update`, et le journal affiche l’exception à chaque image. Corrigez la cause de l’exception ou interceptez-la dans la méthode `Update` qui échoue.

## Problèmes en jeu sans message dans le journal [#runtime-nothing-in-the-log]

### Pourquoi le script reste-t-il sans effet ? [#the-script-silently-does-nothing]

Un appel ne produit aucun effet et aucun message n’apparaît dans le journal. Les causes suivantes sont les plus courantes.

| Cause | Vérification |
| --- | --- |
| L’appel est réservé aux mondes et le script appartient à un prop ou à un avatar, où l’appel compile mais reste sans effet. | L’indicateur de disponibilité du membre sur sa page de [référence des types](api/types/), ou la page [Liaisons disponibles](api/bindings-surface.mdx). |
| Le module du CCK expose l’API, mais le jeu ne l’implémente pas (`CVR.CVRClone`). | [API non exposées](api/not-exposed.md#in-the-module-but-not-callable). |
| Un appel réservé aux mondes a renvoyé un objet. Celui-ci est différent de `null`, le test de nullité réussit donc et l’appel suivant sur cet objet échoue ou agit sur un objet sans rapport. | Vérifiez le type de contenu avant l’appel, indépendamment de la valeur renvoyée. |
| Le nom d’une méthode d’événement est incorrect, de sorte que le jeu ne l’appelle jamais. | Comparez-le à ceux de la page [Événements](events.md). L’événement d’autorisation se nomme `OnWorldPermissionsChanged`. Les commentaires du CCK mentionnent encore l’ancien nom, `OnPermissionsResult`, qui n’est jamais appelé. |
| L’attribut `[ExternallyVisible]` manque sur la méthode cible d’un UnityEvent. | Voir [Pourquoi les appels de UnityEvent n’atteignent-ils pas le script ?](#unityevent-calls-do-not-reach-the-script). |
| Un garde-fou a limité la valeur. Par exemple, `Light.cullingMask` exclut les calques 13 à 15 et la distance d’affichage des ombres est plafonnée. | [Limites](limits.md#guards). |
| Le code s’exécute sur une copie où la vérification du propriétaire entraîne une sortie anticipée de la méthode. | Consignez `WasmUtils.GetOwnerContext()` dans le journal de chaque client. |

Placez le code qui ne concerne que les mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD` pour l’exclure de la compilation des props et des avatars, où ces appels seraient sans effet.

### Pourquoi un prop cesse-t-il de répondre après le départ du joueur qui l’a fait apparaître ? [#a-prop-stops-responding-after-its-spawner-leaves]

Le propriétaire d’un prop est déterminé au chargement de chaque copie. Si le prop reste en place après le départ du joueur qui l’a fait apparaître, toutes les copies restantes s’exécutent dans le contexte `Other`. Le code réservé au contexte `Self` ne s’exécute donc plus sur aucun client, et `Prop.GetCurrentProp().GetSpawner()` est considéré comme égal à `null`. Traitez le départ de ce joueur dans `OnPlayerLeft` et figez le prop, comme dans la page [Scripts de props](prop-scripting.md#when-the-spawner-leaves).

## Sérialisation après recompilation [#serialization-after-a-rebuild]

### Pourquoi un champ public reprend-il sa valeur par défaut après recompilation ? [#public-field-reset-after-rebuild]

Une valeur réglée dans la fenêtre Inspector d’Unity reprend sa valeur par défaut après une compilation avec le CCK. Le champ est `public`, mais son type n’est pas pris en charge. Il peut également s’agir d’une classe ou d’une structure personnalisée dont un champ n’est pas pris en charge (un seul champ privé dépourvu de `[SerializeField]`, une seule propriété automatique ou un seul champ de type non pris en charge suffit pour exclure le type entier). Choisissez un type pris en charge, déclarez le type personnalisé avec `[Serializable]` et `partial`, puis corrigez ses champs (voir [Sérialisation](serialization.md#your-own-classes-and-structs)).

### Pourquoi un champ privé perd-il la valeur réglée dans l’Inspector ? [#private-field-loses-its-inspector-value]

En jeu, un champ privé prend sa valeur par défaut au lieu de celle réglée dans l’Inspector. Ajoutez-lui `[SerializeField]` comme dans Unity pour afficher le champ dans l’Inspector et conserver sa valeur dans le build. L’attribut `[WasmSerialized]` seul n’affiche pas le champ dans l’Inspector. Il conserve simplement la valeur du champ dans l’éditeur au moment de la compilation. Aucun de ces deux attributs n’enregistre les modifications apportées par le script pendant son exécution. Le champ reprend la valeur du build à chaque chargement du contenu. Utilisez donc le [stockage de fichiers](file-storage.md) pour les données à conserver d’une visite à l’autre.

### Pourquoi un champ public conserve-t-il sa valeur alors qu’il devrait être réinitialisé ? [#public-field-unexpectedly-keeps-a-value]

Dans le cas inverse, un champ public destiné à mémoriser un état en jeu conserve la valeur qu’il avait dans l’éditeur, car les champs publics sont sérialisés par défaut. Ajoutez l’attribut `[NonWasmSerialized]` à ce champ.

## Autorisations des mondes [#world-permissions]

### Pourquoi la demande d’autorisation ne s’affiche-t-elle jamais ? [#the-permission-prompt-never-appears]

Le jeu affiche la demande au maximum une fois par chargement du monde. Elle ne s’affiche pas si les autorisations demandées correspondent exactement à celles déjà enregistrées par le joueur pour ce monde. Effectuez les vérifications suivantes dans l’ordre.

1. Le script appartient à un monde. Dans un prop ou un avatar, `WorldPermissions.Request` reste sans effet.
2. La demande est effectuée dans `Start` ou ultérieurement. Une demande depuis `Awake` ou depuis l’appel à `OnWorldPermissionsChanged` reçu pendant le chargement du monde peut être ignorée.
3. Aucune autre demande n’a été présentée plus tôt au cours de la même visite. Seule la première demande qui ouvre la fenêtre de demande d’autorisation est prise en compte.
4. Le joueur n’a pas déjà répondu en accordant exactement les autorisations demandées. Supprimez `WasmPermissions.json` dans le dossier de données du monde pour tester à nouveau l’affichage de la demande (voir son emplacement dans [Autorisations des mondes](world-permissions.md#testing)).
5. L’appel à `Request` n’a levé aucune exception. Un domaine dans `HttpAllowedDomains` qui ne commence pas par `https://` entraîne une exception avec le message `only https protocol is allowed in http api`.

### Pourquoi la demande d’autorisation s’affiche-t-elle à chaque visite ? [#the-prompt-appears-on-every-visit]

La réponse enregistrée par le joueur diffère des autorisations demandées, ce qui provoque une nouvelle demande à chaque visite. Soit le joueur a désactivé une autorisation, soit la valeur de `FileStorageStorageLimit` ne correspond à aucun des paliers du curseur, de sorte que la valeur enregistrée ne peut jamais être identique. Demandez un palier tel que 64 Ko, 1 Mo ou 4 Mo. La page [Autorisations des mondes](world-permissions.md#asking) indique aussi comment limiter la demande à une seule fois.

### Pourquoi `OnWorldPermissionsChanged` ne se déclenche-t-il jamais ? [#onworldpermissionschanged-never-fires]

Le nom de la méthode est incorrect (le nom exact est `OnWorldPermissionsChanged`), ou le script appartient à un prop ou à la copie de l’avatar d’un autre joueur, où cet événement n’est pas reçu. La copie locale de l’avatar pour le joueur qui le porte reçoit bien l’événement du monde (voir [Autorisations des mondes](world-permissions.md#props-and-avatars)). La méthode n’est pas non plus appelée lorsque le joueur choisit Ignore dans la fenêtre de demande d’autorisation. Les signatures `void OnWorldPermissionsChanged()` et `void OnWorldPermissionsChanged(WorldPermissions granted)` sont toutes deux valides, que la méthode soit publique ou privée. Elle est appelée une fois pendant le chargement du monde, même en l’absence de demande. Déclarez-la sans paramètre ou avec un unique paramètre de type `WorldPermissions`. Avec tout autre type de paramètre, la compilation réussit, mais chaque appel à la méthode échoue en raison d’une conversion de type invalide.

### Pourquoi `Player.GetUserId()` renvoie-t-elle `00000000-0000-0000-0000-000000000000` ? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Le joueur n’a pas accordé l’autorisation User Identity pour ce monde, ou la lecture a lieu pendant l’appel à `OnWorldPermissionsChanged` qui suit l’appui sur Apply. L’appel utilise encore le choix précédent à ce moment-là. Effectuez la lecture une image plus tard.

## Stockage de fichiers [#file-storage]

### Pourquoi les appels à `FileStorage` lèvent-ils une exception ou restent-ils sans effet ? [#filestorage-calls-throw-or-do-nothing]

Dans un prop ou un avatar, les appels restent sans effet et renvoient des valeurs vides, sans erreur. Dans un monde, ils lèvent une exception avec le message « File Storage API is currently not permitted. » tant que le joueur n’a pas accordé l’autorisation File Storage.

Déplacez la logique de stockage dans un script de monde qui déterminera quel client enregistre les données. Dans ce script, appelez `WorldPermissions.Request(...)` dans `Start` et n’utilisez `FileStorage` qu’à partir du moment où `OnWorldPermissionsChanged` indique que `FileStorageApiAllowed` est accordée.

### Pourquoi la première sauvegarde lève-t-elle `ArgumentNullException` ? [#the-first-save-throws-argumentnullexception]

Le joueur a accordé l’autorisation File Storage, mais l’écriture d’un fichier encore inexistant lève `ArgumentNullException`. Il en va de même pour `ReadFile`, `GetFileSize` et `DeleteFile` si le nom ne correspond à aucun fichier. Dans la version actuelle du jeu, cela se produit tant que l’autorisation Read User Files (`FileStorageReadRawFiles`) n’est pas également accordée. Demandez les deux autorisations et appelez `FileExists` avant toute lecture. Le problème ne se rencontre pas en mode de test du CCK dans l’éditeur, car le CCK 4.0.3-Preview.2-WASM contient une implémentation du stockage plus récente que celle du jeu. La page [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build) détaille toutes les différences.

### Pourquoi les sauvegardes cessent-elles de fonctionner au bout d’un certain temps ? [#saves-stop-working-after-a-while]

Une écriture lève une exception avec le message « The directory size limit was reach... » ou « The max file limit was reached... ». Les fichiers enregistrés pour le monde, leurs en-têtes et le fichier d’index du jeu dépasseraient ensemble le quota choisi par le joueur, ou le monde contient déjà 1 000 fichiers. Écrasez les fichiers devenus inutiles avec des données plus petites et réutilisez les noms existants au lieu de créer de nouveaux fichiers (seule la différence de taille compte lors d’un écrasement, et `DeleteFile` ne permet pas de supprimer un fichier enregistré dans la version actuelle du jeu). Limitez la taille des données ou demandez un quota plus élevé avec `WorldPermissions.Request`. Il est également possible que le joueur ait réduit le quota sur la page Permissions du monde.

### Pourquoi un fichier enregistré est-il introuvable ensuite ? [#a-saved-file-cannot-be-found-again]

Le nom contient des caractères hors ASCII, que la version actuelle du jeu enregistre mais ne parvient pas à retrouver ensuite. Il est également possible que deux noms ne diffèrent que par des caractères interdits par Windows dans les noms de fichiers, tels que `/`. Ces caractères sont supprimés et les deux noms désignent alors le même fichier. Utilisez des noms courts composés de caractères ASCII.

## Échanges réseau [#networking]

### Pourquoi `Networking.SendMessage` échoue-t-il sans signaler d’erreur ? [#networkingsendmessage-silently-fails]

Le script envoie un message qui n’arrive à aucun autre client. Le bloc de données dépasse peut-être 8 113 octets, ou la file d’attente dépasse 256 Ko. Dans les deux cas, `Networking.WillMessageBeDropped(size)` renvoie vrai (mesurez la taille avec `BufferWriter.Position` et non avec `Length`). Les messages peuvent aussi rester en attente si le budget d’envoi en pointe est épuisé, ce qu’indique `Networking.NetworkCloggedPercentage()`. Tous les identifiants dans `playerIds` peuvent correspondre à des joueurs qui ont quitté l’instance ou au seul joueur local. Pour que le client émetteur reçoive son propre message, il faut utiliser `loopback: true`. Enfin, il se peut que la copie du contenu sur le client destinataire n’ait pas encore été chargée à l’arrivée du message.

Selon la cause, fractionnez le bloc de données, espacez les envois, actualisez la liste des joueurs ou faites en sorte que les copies chargées plus tard demandent l’état actuel. Les règles complètes figurent sur la page [Échanges réseau](networking.md).

### Pourquoi les messages envoyés depuis un avatar n’arrivent-ils jamais ? [#messages-from-an-avatar-never-arrive]

Dans la version actuelle du jeu, la copie de l’avatar du joueur qui le porte ne peut pas échanger de messages avec les autres copies, car elle reçoit une adresse réseau différente. Placez la logique réseau dans un prop que l’avatar fait apparaître. La page [Échanges réseau](networking.md#avatar-scripts) explique la cause de ce comportement.

### Pourquoi les gestionnaires s’exécutent-ils sur le mauvais client ? [#handlers-run-on-the-wrong-client]

Un traitement destiné à un seul client s’exécute sur tous les clients ou sur aucun. Tous exécutent le même script, dont le code doit désigner le joueur qui fait autorité. Si le traitement dépend de la condition `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, il ne s’exécute sur aucun client. Dans la version actuelle du jeu, `GetInstanceOwner()` renvoie un objet qui ne correspond à aucun joueur réel, de sorte que la comparaison est fausse sur chaque client.

Désignez le joueur qui fait autorité dans le script. Sur chaque client, sélectionnez le joueur dont l’identifiant réseau est le plus bas parmi ceux renvoyés par `Player.GetAllPlayers()`, ce qui donne le même résultat partout, puis quittez immédiatement la méthode si le joueur sélectionné est différent de `LocalPlayer.PlayerObject`. À la réception, n’acceptez que l’état envoyé par ce joueur. La page [Échanges réseau](networking.md#authority-patterns) fournit la fonction utilitaire et traite les arrivées et les départs. Dans un prop, utilisez la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` pour donner l’autorité au joueur qui l’a fait apparaître.

## UnityEvents [#unityevents]

### Pourquoi les appels de UnityEvent n’atteignent-ils pas le script ? [#unityevent-calls-do-not-reach-the-script]

Un bouton déclenche son événement, mais la méthode du script ne s’exécute pas. Le tableau présente les causes les plus courantes.

| Cause | Correction |
| --- | --- |
| L’attribut `[ExternallyVisible]` manque sur la méthode. | Ajoutez-le. En son absence, la compilation redirige quand même l’appel, mais le script ne retrouve jamais la méthode. |
| La méthode n’est pas `public`. | Rendez-la publique. |
| La méthode prend plusieurs paramètres. Les appels persistants transmettent zéro ou un argument. | Déclarez la méthode avec un seul argument de type `int`, `float`, `string`, `bool` ou `Object`, ou sans argument. |
| L’appel n’a pas été redirigé à la compilation. | Recompilez avec le CCK et recherchez la cible dans les lignes `[RewireUnityEvents]` de la fenêtre Console. |

La page [Redirection des événements Unity](unity-events-rewiring.md) explique le fonctionnement de la redirection et la signification des lignes affichées dans la fenêtre Console.

## Demande d’assistance [#asking-for-help]

Pour signaler un problème, indiquez les versions du CCK et d’Unity, les options modifiées dans le `CCKWasmProjectDescriptor` et la ligne d’erreur exacte de la fenêtre Console d’Unity (pour les problèmes de compilation) ou de `Player.log` (pour les problèmes en jeu, voir l’emplacement du journal dans [Erreurs de compilation et débogage](errors-and-debugging.md#where-the-log-is)). Joignez si possible un script minimal qui reproduit le problème, idéalement en montrant les différences avec l’un des [exemples](/wasm/examples/).

## Ressources complémentaires [#related]

La page [Autorisations et contrôle d’accès](permissions.md) décrit les objets auxquels un script peut accéder, [Autorisations des mondes](world-permissions.md) explique la demande et les réponses possibles, [Stockage de fichiers](file-storage.md) détaille les particularités du stockage et [Redirection des événements Unity](unity-events-rewiring.md) décrit comment les appels persistants parviennent au script.
