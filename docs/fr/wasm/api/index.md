---
title: Référence de l’API
description: "Appels WASM dans ChilloutVR, lecture de leur disponibilité (mondes, props, avatars) sur les fiches de types, objets modifiables et appels refusés."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fabb4a393921"
---

En plus du C# standard, les scripts `WasmBehaviour` ont accès à trois ensembles de fonctionnalités : l’API de ChilloutVR, les fonctions utilitaires de `WasmScripting` et une grande partie de l’API Unity. Cette page présente leur contenu, explique comment lire les indications de disponibilité dans la référence des types, quels objets un script peut modifier et ce qui se passe lorsqu’un appel ne fonctionne pas dans son contexte d’exécution.

Cette section décrit le CCK 4.0.3-Preview.2-WASM (module WASM du CCK 0.0.86) et la version du jeu public-scripting du 1er janvier 2027 (build 27823568).

## API accessibles [#what-you-can-call]

| Partie | Espaces de noms | Contenu | Documentation |
| --- | --- | --- | --- |
| API de ChilloutVR | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, ainsi que `Networking` et `SendType` (dans `CVR` à la compilation et dans `WasmScripting` dans Unity, importez donc les deux espaces de noms) | [API CVR](cvr-bindings.md) |
| Fonctions utilitaires pour les scripts | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` et les attributs de sérialisation et d’événement | [API CVR](cvr-bindings.md), [BufferReader et BufferWriter](buffer-reader-writer.md), [Attributs disponibles](available-attributes.md) |
| API Unity | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Environ 320 types : Transform, physique, rendu, audio, animation, interfaces, texte et navigation | [API UnityEngine disponible](unity-surface.md), [Référence des types](/wasm/api/types/), [Liaisons disponibles](bindings-surface.mdx) |
| C# standard | `System` et le reste de .NET | Calculs, chaînes, collections, LINQ et types valeur de Unity comme `Vector3`, `Quaternion` et `Color` | S’exécute directement dans le script sans solliciter le jeu, donc dans tous les types de contenu |

Le reste, comme `Application`, `PlayerPrefs` ou les coroutines, est absent de l’API. La page [API non exposées](not-exposed.md) recense les absences les plus courantes et les solutions de remplacement.

## Compatibilité du code entre Unity et le jeu [#write-code-that-compiles-in-unity-and-in-the-build]

Le script est compilé deux fois. Unity le compile avec la version de l’API fournie par le CCK, ce qui permet de le modifier et de renseigner ses champs dans l’inspecteur. Lors de la compilation du contenu, le CCK le recompile avec l’API utilisée en jeu, celle du module WASM du CCK 0.0.86. C’est cette seconde compilation qui compte, et les deux API présentent quelques différences.

| Dans Unity | À la compilation du contenu | Marche à suivre |
| --- | --- | --- |
| Membres de Unity sans liaison, tels que `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Absents. La compilation échoue, généralement avec CS0103, CS0117, CS0246 ou CS1061 | Écartez-les. Placez les attributs réservés à Unity dans un bloc `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` et `SendType` sont dans `WasmScripting` | Ils sont dans `CVR` | Écrivez `using CVR;` et `using WasmScripting;`, puis utilisez les noms courts |
| `WasmAccessDeniedException` existe | Absent sous ce nom | Interceptez `Exception`, voir [Exceptions à intercepter](#errors-you-can-catch) |
| `CVRFile.Bytes` est un `byte[]` | C’est un `Span<byte>` | Utilisez-le comme un span |
| `CVR.CVRCamera` existe | Absent | Évitez de l’utiliser, voir [Caméras CVR](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` sont absents | Ils existent | Placez le code qui les utilise dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT`. Seul `CVRUtils.CrashVM()` a un effet, voir [Limites](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` est dans `ABI_RC.Core` | C’est `CVR.CVRLayers` | Utilisez les numéros de calque de la page [Calques](/cck/layers#the-layer-table) |

Un nom est ambigu dans les deux environnements. Avec `using CVR;` et `using UnityEngine;`, `Avatar` peut désigner `CVR.Avatar` ou `UnityEngine.Avatar`. Écrivez donc `CVR.Avatar` pour éviter l’erreur de compilation CS0104.

La compilation du contenu définit également l’un des symboles `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` ou `CVR_SCRIPTING_CONTEXT_AVATAR` selon le type de contenu. Un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD` exclut ainsi le code réservé aux mondes d’un prop. Unity ne définit aucun de ces symboles. À l’exécution, `WasmUtils.GetObjectContext()` fournit la même information.

Le symbole `CVR_SCRIPTING_ENVIRONMENT` est défini à chaque compilation du contenu et jamais dans Unity. Un bloc `#if CVR_SCRIPTING_ENVIRONMENT` masque donc à Unity les noms réservés à la compilation du contenu, tandis que `#if !CVR_SCRIPTING_ENVIRONMENT` exclut le code réservé à Unity de cette compilation (voir [Symboles de compilation](../authoring.md#compile-defines)).

## Lecture d’une page de type [#reading-a-type-page]

Chaque type doté d’une liaison a sa page dans la [référence des types](/wasm/api/types/). Chaque membre comporte trois indicateurs de disponibilité, un pour les scripts de monde, un pour ceux de prop et un pour ceux d’avatar.

| Indicateur | Signification |
| --- | --- |
| Works | L’appel fonctionne. La colonne Access indique les objets acceptés |
| Limited | Seules certaines surcharges, ou seulement la lecture ou l’écriture, fonctionnent |
| Does nothing | Le membre est réservé aux mondes. Dans un prop ou un avatar, il compile mais reste sans effet et renvoie une valeur par défaut |
| Throws | L’appel lève une exception. Dans les avatars, cela concerne tous les membres soumis à un contrôle d’accès |

| Access | Signification |
| --- | --- |
| none | Aucun contrôle, donc le membre fonctionne aussi dans les scripts d’avatar |
| any target | Accepte tout objet. Ne lève jamais d’exception dans les mondes et les props, mais en lève toujours une dans les avatars |
| own or other content | Accepte le contenu propre au script et les autres contenus de la scène. Une ressource de type prefab provoque une exception |
| own content only | Lève une exception sauf si l’objet appartient au contenu propre au script |
| spawner's copy only | Dans un prop, seule la copie exécutée pour le joueur qui l’a fait apparaître peut effectuer l’appel. Les scripts de monde passent toujours ce contrôle |

Les conditions de lecture et d’écriture d’une même propriété diffèrent souvent. La lecture de `Transform.position` accepte les autres contenus, alors que l’écriture exige le contenu propre au script. La page [Liaisons disponibles](bindings-surface.mdx) permet de rechercher ces informations pour tous les membres au même endroit et indique quels types de composants le jeu conserve sur les avatars, les props et les mondes.

## Contenu propre au script [#your-own-content]

La plupart des appels qui portent sur un objet vérifient d’abord à quel contenu il appartient.

| Script sur | Contenu propre au script |
| --- | --- |
| Un monde | Tous les objets de la scène propre au monde, y compris ceux que le script y crée |
| Un prop | L’objet racine du prop et tous ses descendants |
| Un avatar | Aucun objet utilisable dans la version actuelle du jeu, voir ci-dessous |

Tout le reste relève des autres contenus : joueurs et leurs avatars, autres props, portails et objets propres au jeu. La lecture des autres contenus fonctionne généralement, mais leur modification lève une exception. Tout appel concernant une ressource de type prefab qui n’appartient à aucune scène est refusé, même en lecture. Cela vaut aussi pour `Instantiate`. Pour faire apparaître des copies dans un monde, conservez un objet modèle désactivé dans la scène et instanciez-le. Les membres statiques comme `Physics.Raycast` ou `Time.time` n’ont pas de cible et ne dépendent donc que du contexte d’exécution du script.

Les scripts de prop s’exécutent sur chaque client qui a chargé le prop et dont le filtre de contenu Scripts autorise leur exécution (par défaut, les clients du joueur qui a fait apparaître le prop et de ses amis). La copie exécutée sur l’ordinateur du joueur qui a fait apparaître le prop est celle du propriétaire. Certains appels, comme `Prop.Destroy()`, lui sont réservés. `WasmUtils.GetOwnerContext()` indique le contexte de propriétaire de la copie. Les scripts de monde s’exécutent aussi sur chaque client et passent tous les contrôles de propriétaire.

Les scripts d’avatar se chargent et s’exécutent, mais la version actuelle du jeu ne leur attribue aucun propriétaire. Tout appel soumis à un contrôle d’accès lève donc une exception. Cela concerne tous les membres Unity sauf `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` et `Object.GetHashCode`, ainsi que tous les appels CVR qui modifient des données. Le C# standard, la plupart des accesseurs en lecture de CVR (sauf `Player.GetUserId()` et `GetUsername()`), `Networking`, `CVRInput` et les tests `== null` fonctionnent toujours. Les pages de types indiquent la disponibilité de chaque membre.

Pour vérifier les droits du script avant de modifier un objet, appelez `WasmUtils.GetScopeContext(obj)`. La méthode renvoie `Self` pour le contenu propre au script, `ExternalContent` pour les autres contenus et `None` pour une ressource de type prefab. Ce script de monde ou de prop fait tourner l’objet qui lui est affecté, à condition qu’il appartienne au même monde ou au même prop.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Le Play Mode de Unity ne permet pas de tester ces règles. Dans l’éditeur, le CCK considère que tous les objets appartiennent au contenu propre au script et que chaque script est celui du propriétaire. Un appel qui lève une exception en jeu peut donc y fonctionner sans problème. Testez les scripts de monde en jeu avec Build & Test. Dans la version actuelle du jeu, Build & Test ne permet pas de faire apparaître un prop. Envoyez donc le prop, faites-le apparaître et vérifiez-le depuis un second client qui ne l’a pas fait apparaître. Ce client n’exécute le script du prop que si son joueur est ami avec le joueur qui l’a fait apparaître ou s’il a réglé le filtre Scripts des props sur Show.

## Appels indisponibles dans le contexte du script [#when-a-call-does-not-work-where-you-are]

Quatre situations sont possibles. Seule la première est visible lors de la compilation du contenu.

| Résultat | Conditions | Effet observable |
| --- | --- | --- |
| Échec de la compilation | Le membre est absent de l’API utilisée à la compilation du contenu | Une erreur C# dans la sortie de compilation du CCK, généralement CS0103, CS0117, CS0246 ou CS1061, alors que Unity a compilé le script |
| Appel sans effet | Un membre réservé aux mondes est appelé depuis un script de prop ou d’avatar | Aucune erreur. Les nombres valent 0, les `bool` valent false et les champs des structures sont à zéro. Les chaînes et tableaux issus de membres Unity valent `null`, tandis que les membres de CVR comme `FileStorage` renvoient des chaînes ou tableaux vides. Un appel censé renvoyer un objet renvoie `null` ou un objet différent de `null` qui ne correspond à aucun objet réel : son utilisation lève une exception `Handle resolves to ..., expected ...` ou agit sur un autre objet propre au script |
| Exception | Échec d’un contrôle d’accès, limite atteinte ou membre non implémenté | Une exception accompagnée du message du jeu, voir ci-dessous |
| Interruption du script | Un appel dépasse son budget de temps | Voir [Limites](../limits.md) |

Le code partagé susceptible de s’exécuter dans un prop doit tester `WasmUtils.GetObjectContext()` avant d’appeler un membre réservé aux mondes, car rien ne signale ensuite que l’appel est resté sans effet.

### Exceptions à intercepter [#errors-you-can-catch]

Voici les messages les plus courants.

| Message | Cause |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Le script a modifié un objet qui n’appartient pas à son propre contenu |
| `... requires Self or ExternalContent scope, the target object is None.` | L’objet est une ressource de type prefab |
| `... requires Any owner context, this script runs as None.` | Un script d’avatar a appelé un membre soumis à un contrôle d’accès |
| `... requires Self owner context, this script runs as Other.` | Une copie du prop autre que celle de son propriétaire a appelé un membre réservé au propriétaire |
| `The method or operation is not implemented.` | Le membre existe mais reste sans effet pour le moment (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` et autres | Une limite de sécurité, voir [Limites et règles de sécurité](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Le joueur n’a pas accordé l’autorisation de stockage de fichiers |

Le premier mot d’un message de contrôle d’accès indique le membre dans la notation propre au jeu, par exemple `Transform_set_position_1` pour l’accesseur en écriture de `Transform.position`.

Ce que reçoit le bloc `catch` dépend du mode de compilation. Lors d’une compilation normale (Build & Test, envoi), chaque erreur signalée par le jeu prend la forme d’une `WasmScripting.WasmRemoteException` qui contient le message indiqué ci-dessus. Ce type n’existe que dans le build, si bien que Unity ne peut pas compiler un bloc `catch` qui le désigne. En mode débogage (Play Mode de Unity ou débogage activé dans le `CCKWasmProjectDescriptor`), le CCK encapsule chaque exception levée dans un bloc `try` avant qu’elle n’arrive au bloc `catch`, y compris les erreurs du code du script. `e.Message` ne contient alors pas le véritable message (l’exception d’enveloppe n’a pas de message propre et, si la réflexion est désactivée, il ressemble à `Exception_WasThrown, ...`). L’exception réelle se trouve dans `e.InnerException`. Interceptez donc `Exception` sans préciser de type plus spécifique et lisez `e.GetBaseException().Message`, comme dans l’exemple précédent. Un bloc `catch` typé, tel que `catch (IndexOutOfRangeException)`, intercepte l’exception lors d’une compilation normale, mais jamais en mode débogage.

Le jeu écrit également une ligne telle que `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` et l’exception complète dans son journal, même si elle est interceptée. Une exception non interceptée est aussi consignée (depuis `OnWorldPermissionsChanged`, elle apparaît sous la forme d’une `TrapException`, voir [Autorisations de monde](../world-permissions.md#when-your-script-learns-the-answer)). Si elle survient pendant un événement transmis à tous les scripts du contenu à la fois, comme `Update`, elle interrompt aussi cet événement pour les autres scripts. Les comportements du même monde ou prop qui attendaient encore `Update` ne le reçoivent pas pendant cette image.

### Références aux objets [#objects-you-hold]

Les objets renvoyés par l’API sont des références à des objets du jeu, conservées dans une table propre au script sur ce client. Testez-les avec `== null`, qui vérifie auprès du jeu si l’objet existe encore. Les opérateurs `is null`, `?.` et `??` examinent uniquement la variable C#. Un objet détruit est considéré comme égal à `null` et tout appel sur cet objet lève une exception.

Une référence n’a de sens que pour le script qui la détient sur ce client. Ne l’enregistrez donc jamais dans le stockage de fichiers et ne l’envoyez pas dans un message réseau. Transmettez plutôt une valeur stable, comme `Player.GetNetworkId()` ou un indice dans un tableau d’objets propres au script. Les tableaux renvoyés, par exemple par `Player.GetAllPlayers()` ou `GetComponents<T>()`, sont des copies créées au moment de l’appel. Renouvelez l’appel lorsque des données à jour sont nécessaires et conservez les résultats dans des champs pour éviter de les redemander à chaque image (voir [Performances](../performance.md)).

Tout le code du script s’exécute sur le thread principal du jeu, pendant l’événement qui l’a appelé. La réflexion est désactivée sauf si elle est activée dans le `CCKWasmProjectDescriptor`, ce qui augmente fortement la taille du module.

## Documentation par opération [#where-to-find-each-area]

| Opération | Page |
| --- | --- |
| Trouver des joueurs, des props, des avatars et des portails | [API CVR](cvr-bindings.md) |
| Déplacer le joueur local, modifier sa vitesse, ses sauts ou la gravité | [LocalPlayer.CharacterController](character-controller.md) |
| Lire ou remplacer les commandes du joueur | [Commandes de CVR](cvr-input.md) |
| Masquer des props ou d’autres joueurs | [Paramètres du monde](world-settings.md) |
| Utiliser la caméra du joueur ou des caméras propres au contenu | [Caméras CVR](cvr-camera.md) |
| Envoyer des données à d’autres joueurs | [Réseau](../networking.md) et [BufferReader et BufferWriter](buffer-reader-writer.md) |
| Conserver des données entre deux visites | [Stockage de fichiers](../file-storage.md) et [Autorisations de monde](../world-permissions.md) |
| Renseigner des champs dans l’inspecteur, appeler des méthodes depuis des boutons | [Attributs disponibles](available-attributes.md) et [Sérialisation](../serialization.md) |
| Réagir à l’arrivée des joueurs, aux déclencheurs et aux commandes | [Événements](../events.md) |
| Utiliser les types Unity et connaître leurs limites | [API UnityEngine disponible](unity-surface.md) |
| Comprendre pourquoi un membre est absent | [API non exposées](not-exposed.md) |
| Vérifier un membre précis | [Référence des types](/wasm/api/types/) ou [Liaisons disponibles](bindings-surface.mdx) |
