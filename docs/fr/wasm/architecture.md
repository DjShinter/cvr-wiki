---
title: Fonctionnement des scripts
description: "Exécution WASM dans ChilloutVR : environnement, partage entre scripts, raison des références indirectes aux objets, temps par appel et exceptions."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Lors de la compilation d’un monde, d’un prop ou d’un avatar, le CCK regroupe tous ses scripts dans un seul module WebAssembly, que le jeu exécute dans un bac à sable associé au contenu. Cette page explique ce que les scripts partagent, à quoi ils ont accès, en quoi les références aux objets diffèrent de celles d’Unity, combien de temps peut durer un appel et ce qui se passe lorsqu’un script lève une exception.

## Un module par contenu [#one-module-per-content]

Chaque copie chargée d’un monde, d’un prop ou d’un avatar dispose de sa propre instance du module en cours d’exécution.

| Contenu | Instances en cours d’exécution |
| --- | --- |
| Monde | Une sur chaque client, tant que le monde reste chargé. |
| Prop | Une pour chaque prop apparu en jeu, sur chaque client qui le charge et autorise l’exécution de ses scripts. Deux copies d’un même prop ne partagent rien. |
| Avatar | Une par joueur qui porte l’avatar, sur chaque client qui charge l’avatar de ce joueur et autorise l’exécution de ses scripts. |

Tous les scripts d’un même contenu partagent le même module. Ils peuvent conserver des références les uns aux autres dans des champs, se retrouver avec `GetComponent<T>()`, appeler leurs méthodes publiques respectives et partager des champs `static`. Ces appels restent dans le module et ne coûtent donc pas plus cher qu’un autre appel C#. Les scripts de contenus différents ne se voient pas entre eux. Un prop ne peut pas appeler un script de monde et `GetComponent<T>()` sur un type de script ne trouve que les scripts du même contenu.

Le filtre de contenu Scripts d’un joueur détermine si les scripts d’un avatar ou d’un prop s’exécutent sur son client. Par défaut, son client n’exécute que les scripts de son propre avatar, de ses props et de ceux de ses amis (voir [Clients qui exécutent les scripts](runtime-lifecycle.md#who-runs-your-code)). Les scripts de monde s’exécutent toujours.

Puisque chaque client exécute sa propre copie, `Start` s’exécute une fois sur chaque client, les nombres aléatoires diffèrent d’un client à l’autre et toute modification d’un champ reste propre au client qui a exécuté le code. Déterminez quel client fait autorité (voir [Cycle de vie à l’exécution](runtime-lifecycle.md#who-runs-your-code)) et utilisez le [réseau](networking.md) pour informer les autres.

## Accès d’un script [#what-a-script-can-reach]

Trois règles déterminent si un appel fonctionne.

Le type de contenu détermine quelles API sont disponibles. Les scripts de monde ont accès à toutes les API. Les scripts de prop et d’avatar disposent d’un ensemble plus restreint, qui exclut la création d’objets, les paramètres globaux, les commandes et les services de monde répertoriés ci-dessous. Un appel à l’une de ces API depuis un prop ou un avatar compile et se charge, puis reste sans effet.

La règle de propriété détermine quels objets le script peut modifier. La plupart des accesseurs en lecture fonctionnent sur tout objet dont le script peut obtenir une référence. Les accesseurs en écriture et les méthodes de modification sont limités aux objets du contenu propre au script. La page [Autorisations](permissions.md) explique cette règle et l’exception levée lorsqu’elle n’est pas respectée.

Dans la version actuelle du jeu, les scripts d’avatar constituent un cas particulier. Tout membre qui effectue un contrôle de propriétaire lève une exception, ce qui concerne la quasi-totalité des membres Unity. Voir [Scripts d’avatar](permissions.md#avatar-scripts).

### Appels réservés aux scripts de monde [#what-only-world-scripts-can-call]

| Groupe | Membres |
| --- | --- |
| Commandes et calcul sur GPU | `Input`, `Graphics` (les props conservent la surcharge de `Graphics.DrawMeshInstanced` à douze arguments, dont les trois derniers sont `Camera`, `LightProbeUsage` et `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Création d’objets | `Object.Instantiate`, `GameObject.AddComponent` pour les composants Unity, ainsi que les constructeurs comme `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, la plupart des surcharges de `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Paramètres globaux | Accesseurs en écriture de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, paramètres d’ombres de `QualitySettings`, `Random.InitState`, données et liens du NavMesh, `NavMeshSurface.BuildNavMesh`. |
| Rendu à la demande | `Camera.Render` et ses variantes, tampons de commandes des caméras, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` et `GetData`. |
| Services CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Dans la version actuelle du jeu, l’ajout d’un script propre au contenu avec `gameObject.AddComponent<MyScript>()` lève une exception dans les scripts de monde et de prop. Le journal affiche `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Placez le script sur l’objet dans Unity, désactivez-le si nécessaire, puis activez-le depuis le code. La page [Liaisons disponibles](api/bindings-surface.mdx) détaille les possibilités de chaque type.

Un appel réservé aux mondes renvoie dans un prop ou un avatar une valeur par défaut comme `0`, `false`, un vecteur nul ou `null`. Si l’appel doit renvoyer un objet, il fournit une référence qui n’est pas `null` mais qui ne désigne aucun objet utile. Le premier appel sur cette référence échoue ou agit sur le mauvais objet. Excluez ces appels des compilations de props et d’avatars avec `#if CVR_SCRIPTING_CONTEXT_WORLD` (voir [Écriture d’un script WASM](authoring.md#compile-defines)) plutôt que de vérifier le résultat.

## Références aux objets [#object-references-are-handles]

Dans le script, un `GameObject`, un `Transform`, un `Player` ou tout autre objet du jeu est représenté par une référence de petite taille que le jeu utilise pour retrouver l’objet à chaque appel. Ce fonctionnement a trois conséquences.

`obj == null` et `if (obj)` interrogent le jeu pour savoir si l’objet existe encore. Dès que l’objet est détruit, `obj == null` est vrai et `if (obj)` est faux, comme dans Unity. `obj is null`, `obj?.Member` et `obj ?? other` vérifient uniquement la référence C# et ne détectent pas la destruction de l’objet. Chaque comparaison `== null` sur un objet du jeu constitue un appel au jeu. Évitez de la répéter des milliers de fois par image.

Deux références au même objet sont égales avec `==`, même si elles proviennent d’appels différents. `ReferenceEquals` ne convient pas à cette comparaison.

Une référence n’a de sens que dans le module en cours d’exécution qui l’a reçue. Évitez de l’enregistrer avec `FileStorage` ou d’envoyer sa valeur dans un message réseau, car un autre client, ou le même client après un rechargement, dispose de références différentes. Envoyez plutôt une valeur stable, comme `player.GetNetworkId()`, l’indice d’un enfant ou un indice dans un champ de type tableau.

Ce script de prop ou de monde conserve un `Player` pendant son exécution et envoie uniquement l’identifiant réseau du joueur.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Un seul thread et un appel à la fois [#one-thread-one-call-at-a-time]

Le jeu appelle le module depuis le thread principal d’Unity, à raison d’un appel à la fois. Le module ne possède aucun thread propre. Aucun verrou n’est nécessaire, mais il est également impossible de se mettre en attente au cours d’un appel. `StartCoroutine`, `Invoke` et `InvokeRepeating` n’existent pas et ne compilent pas. Une méthode `async` qui doit attendre à un `await` ne dispose d’aucun mécanisme de reprise, car le jeu n’exécute le module que lorsqu’il lui transmet un événement. Répartissez le travail sur plusieurs images depuis `Update` à l’aide de minuteurs propres au script.

Chaque appel exposé vérifie qu’il s’exécute sur le thread principal et lève sinon une exception `InvalidOperationException` avec le message `<member> must be called from the main thread.` Ce cas ne se présente pas dans le code ordinaire de gestion des événements.

## Budget de temps [#the-time-budget]

Chaque appel au module, par exemple un `Update` pour l’ensemble des scripts ou un événement de déclenchement, est limité dans le temps. Cette limite dépend d’un budget qui se reconstitue au fil du temps.

| | Monde | Prop ou avatar |
| --- | --- | --- |
| Durée maximale d’un appel | 200 ms | 50 ms |
| Limite minimale lorsque le budget est épuisé | 10 ms | 2 ms |
| Reconstitution du budget | 200 ms par seconde | 50 ms par seconde |
| Taille du budget | 10 s | 0,5 s |

En moyenne, un script de monde peut donc occuper 20 % du temps réel, contre 5 % pour un script de prop ou d’avatar. Jusqu’à la fin de la première image du contenu, un appel peut utiliser l’intégralité du budget, ce qui laisse davantage de temps au chargement et aux premiers appels de `Start`. Le temps est mesuré du moment où le jeu entre dans le module à celui où l’appel se termine. Le temps passé dans les appels au jeu est donc également comptabilisé. Voir la page [Limites](limits.md#compute-budget) pour le détail.

Lorsqu’un appel dépasse sa limite, le jeu l’interrompt immédiatement. Rien ne s’exécute après ce point, y compris les blocs `catch` et `finally`. Les scripts qui n’ont pas encore eu leur tour pendant cet appel ne seront pas exécutés. Le jeu journalise une `TrapException` et continue de transmettre les événements, mais un module interrompu au milieu de son code ne peut plus reprendre. Chaque appel ultérieur sur ce contenu échoue aussitôt avec une nouvelle `TrapException`. Aucun de ses scripts ne s’exécute de nouveau avant le rechargement du contenu. Considérez cette limite comme un plafond strict, car le dépassement a des conséquences qui persistent au-delà de l’image courante. Si la limite est atteinte pendant que le jeu crée les scripts et applique les valeurs de l’inspecteur, le jeu cesse également de transmettre les événements (voir ci-dessous).

## Exceptions dans les scripts [#when-your-script-throws]

Les conséquences d’une exception non interceptée dépendent de l’endroit où elle est levée.

| Origine de l’exception | Conséquences |
| --- | --- |
| Un événement individuel comme `Start`, `OnTriggerEnter` ou une méthode appelée par un bouton | L’appel se termine, le module journalise l’exception comme une erreur et le script continue de fonctionner. |
| Un événement lié aux images comme `Update`, `LateUpdate`, `FixedUpdate` ou un événement `Post`, ou un événement transmis à tous les scripts à la fois comme `OnPlayerJoined`, `OnPropSpawned` ou `OnInputReady` | L’appel se termine pour tous les scripts à la fois. Ceux qui n’ont pas encore eu leur tour ne reçoivent pas cet événement pour cette image (voir [Ordre d’exécution](events.md#execution-order)). Tous les scripts s’exécutent de nouveau lors du prochain appel. |
| Un constructeur, un initialiseur de champ ou `OnAfterDeserialize` | Le module entier s’arrête. Le journal affiche `WasmVM threw a trap exception:` et aucun script du contenu ne reçoit de nouvel événement avant le rechargement du contenu. |

Dans tous les cas, les composants restent activés et aucun message ne s’affiche pour les joueurs. Entourez le code susceptible de lever une exception de blocs `try` et `catch` et gardez les constructeurs et les initialiseurs de champs simples. Effectuez les opérations de configuration dans `Awake` ou `Start`.

Lorsqu’un appel au jeu échoue, par exemple une écriture sur un objet extérieur au contenu du script, le jeu journalise `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` et lève ensuite une exception dans le script. Dans la version actuelle du jeu, cette exception est toujours une `WasmScripting.WasmRemoteException`, indépendamment de l’exception levée par le jeu. Un bloc `catch (WasmAccessDeniedException)` ne pourrait donc jamais l’intercepter. Il ne compile d’ailleurs pas, car cette classe ne se trouve pas dans l’espace de noms `WasmScripting` lors de la compilation WASM, qui échoue alors avec `CS0246`. `WasmRemoteException` existe uniquement dans le module, de sorte que la compilation propre à Unity échoue si le script cite ce type. Interceptez `Exception` et lisez le message du jeu, par exemple `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Dans un build Debug, toute exception levée dans un bloc `try` parvient au bloc `catch` encapsulée dans une autre exception (voir [Chaîne de compilation](build-pipeline.md#debug-and-release-builds)). Récupérez donc `e.GetBaseException()`, qui donne la même exception dans les deux builds.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Pour arrêter volontairement le module, appelez `CVR.CVRUtils.CrashVM()`. Le jeu journalise `Purposely crashing the WasmVM.` et ne transmet plus aucun événement à ce contenu. Cette classe existe uniquement dans le module et est absente de l’éditeur Unity. Placez donc l’appel dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT`.

## Réflexion désactivée [#reflection-is-off]

Le CCK compile le module en retirant les métadonnées de réflexion pour réduire sa taille. Le code qui recherche des types ou des membres par leur nom à l’exécution, par exemple `Type.GetType`, `GetMethod` ou `Activator.CreateInstance`, ne fonctionne pas. Utilisez un `switch` ou une table de délégués, ou activez Enable Reflection dans le descripteur du projet, ce qui augmente considérablement la taille du module (voir [Chaîne de compilation](build-pipeline.md#project-descriptor)).

## Pages associées [#related]

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) explique quand chaque partie du script s’exécute, [Autorisations](permissions.md) détaille la règle de propriété, [Événements](events.md) répertorie chaque événement disponible et [Limites](limits.md) indique les limites de temps, de stockage et de réseau.
