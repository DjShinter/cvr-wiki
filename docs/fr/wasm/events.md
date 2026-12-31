---
title: Événements
description: "Événements des scripts WASM de ChilloutVR : signatures, moment et lieu de déclenchement, événements Unity jamais transmis et ordre d’exécution."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Un script reçoit un événement s’il possède une méthode dont le nom et la signature lui correspondent, de la même manière que Unity appelle `Update` sur un `MonoBehaviour`. Cette page répertorie tous les événements transmis par le jeu, précise quand et où ils se déclenchent et indique les événements Unity dont les méthodes compilent mais ne sont jamais appelées dans ChilloutVR.

## Réception des événements par un script [#how-your-script-receives-events]

Déclarez une méthode d’instance dont le nom et les paramètres correspondent exactement à ceux des tableaux ci-dessous. Elle peut être `private`. N’utilisez pas `override`, qui provoque une erreur de compilation. Une méthode portant le bon nom mais dont les paramètres sont de types différents compile également, mais son appel échoue à l’exécution et une erreur apparaît dans le journal. Reprenez donc les signatures à l’identique.

Les méthodes de traitement des événements peuvent être définies dans une classe de base commune à plusieurs scripts. Déclarez-les alors `protected`. Un appel à une méthode `private` d’une classe de base ne peut pas être généré et la compilation échoue avec l’erreur `CS0122`.

Les événements ne sont pas transmis sur le réseau. Chaque client les déclenche pour sa propre copie du contenu. Les tableaux indiquent les clients concernés. Sauf indication contraire, tous ces événements se déclenchent dans les scripts de monde, de prop et d’avatar. Toutefois, la majeure partie de l’API reste inaccessible depuis les méthodes de traitement des événements d’un script d’avatar (voir [Scripts d’avatar](permissions.md#avatar-scripts)). Le jeu ignore les événements qu’aucun script du contenu ne traite, à une exception près. Tant qu’au moins un script du contenu est activé, le jeu appelle son module pour `Update`, `LateUpdate`, `FixedUpdate` et les trois événements `Post`, même si aucun script ne définit les méthodes correspondantes.

## Événements du cycle de vie [#lifecycle-events]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `Awake` | `void Awake()` | Une seule fois, à la première activation de l’objet. Tous les scripts du contenu possèdent déjà les valeurs définies dans l’Inspector. |
| `OnEnable` | `void OnEnable()` | À chaque activation du composant sur un objet actif. |
| `Start` | `void Start()` | Une seule fois, avant le premier `Update` d’un script activé. |
| `OnDisable` | `void OnDisable()` | À chaque désactivation du composant ou de son objet, ainsi qu’avant `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | À la destruction de l’objet ou au retrait du contenu. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | En jeu, une seule fois au chargement, juste après l’application des valeurs de l’Inspector et avant `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Dans l’éditeur Unity, lors de la compilation, juste avant l’enregistrement des valeurs de l’Inspector. Jamais en jeu. |

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) présente l’ordre complet des événements et le déroulement du retrait du contenu. La page [Sérialisation](serialization.md#running-code-around-serialization) donne un exemple d’utilisation des deux événements de sérialisation.

## Événements par image [#frame-events]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `Update` | `void Update()` | Une fois par image. |
| `LateUpdate` | `void LateUpdate()` | Une fois par image, après les animations. |
| `FixedUpdate` | `void FixedUpdate()` | À chaque pas de simulation physique, soit zéro, une ou plusieurs fois par image. La durée du pas dépend de la fréquence d’images configurée par le joueur ou de la fréquence de rafraîchissement du casque. Lisez donc `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Une fois que le jeu et tous les autres scripts ont terminé leur phase `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Après `LateUpdate`, une fois que le jeu a calculé la pose de tous les joueurs pour l’image en cours. C’est à ce moment qu’il faut relever les positions finales des os et des points de vue. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Après chaque pas de simulation physique, une fois tous les appels à `FixedUpdate` terminés. |
| `OnInputReady` | `void OnInputReady()` | Une fois par image, lorsque le jeu a récupéré les commandes du joueur. Lisez `CVRInput` à ce moment. Les valeurs de remplacement définies lors de cet événement ne sont appliquées que si elles proviennent d’un script de monde (voir [CVR Input](api/cvr-input.md)). |

Les événements par image sont transmis à tous les scripts activés sur des objets actifs, sur chaque client.

## Événements de physique [#physics-events]

Unity transmet ces événements aux scripts du GameObject portant le collider ou à ceux du GameObject portant le composant `Rigidbody` auquel appartient le collider. Comme dans Unity, les scripts désactivés les reçoivent également.

| Événement | Signature | Déclenchement dans la version actuelle du jeu |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Oui, pour les colliders qui n’appartiennent ni à un joueur ni à un prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Oui, pour les mêmes colliders, à chaque pas de simulation physique tant qu’ils restent dans le volume. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Oui, pour les mêmes colliders. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Oui, pour les colliders qui n’appartiennent ni à un joueur ni à un prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Oui, pour les mêmes colliders. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Oui, pour les mêmes colliders. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` et même signature pour les autres | Jamais. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` et même signature pour les autres | Jamais. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Jamais. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Jamais. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Jamais. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Jamais. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Jamais. |

Lorsqu’un collider de joueur ou un collider situé dans un prop entre en contact avec celui du contenu, le jeu transmet les [événements liés aux joueurs](#player-events) ou les [événements liés aux props](#prop-events) décrits ci-dessous. Dans ce cas, `OnTriggerEnter` et `OnCollisionEnter` ne se déclenchent pas.

## Événements de rendu [#rendering-events]

| Événement | Signature | Déclenchement dans la version actuelle du jeu |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Oui, sur l’objet muni du renderer, dès qu’une caméra commence à le voir. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Oui, lorsqu’aucune caméra ne le voit plus. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Oui, pour chaque caméra sur le point d’effectuer le rendu de l’objet. |
| `OnRenderObject` | `void OnRenderObject()` | Oui, après le rendu de la scène par une caméra. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` et même signature pour les autres | Jamais. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Jamais. |

Les événements de rendu s’exécutent une fois par caméra. Plusieurs caméras peuvent effectuer un rendu au cours d’une même image (miroirs, caméra portable). Limitez donc au strict minimum les traitements effectués lors de ces événements.

## Événements d’animation, d’audio et de Transform [#animation-audio-and-transform-events]

| Événement | Signature | Déclenchement dans la version actuelle du jeu |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Oui, sur l’objet portant le composant `Animator`. Comme dans Unity, le composant Animator cesse alors d’appliquer automatiquement le mouvement racine. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Jamais. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Jamais. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Jamais. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Jamais. |

## Événements de la souris [#mouse-events]

Les méthodes `OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` et `OnMouseDrag` compilent mais ne sont jamais appelées, quel que soit le type de contenu, en mode bureau comme en VR. Pour traiter les clics, utilisez un composant d’interface `Button` ou un composant CVR Interactable qui appelle une méthode du script (voir [Appel de scripts depuis les événements Unity](unity-events-rewiring.md)), ou lisez `CVRInput` et effectuez un lancer de rayon dans le script (voir le [Guide des scripts de props](prop-scripting.md#raycasting-from-a-prop)).

## Événements liés aux joueurs [#player-events]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Sur chaque client, lorsqu’un joueur rejoint l’instance. Un script de monde reçoit également cet événement pour le joueur local et pour tous les joueurs déjà présents dans l’instance, car le client charge le monde avant de se connecter à l’instance. Un script de prop ou d’avatar ne le reçoit que pour les joueurs qui rejoignent l’instance après le chargement du contenu. Récupérez les autres avec `Player.GetAllPlayers()` dans `Start` et ignorez les joueurs déjà enregistrés. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Sur chaque client, lorsqu’un joueur quitte l’instance, ainsi que pour le joueur local lorsque son client se déconnecte de l’instance. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Sur chaque client, à la réapparition de n’importe quel joueur. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Lorsqu’un collider de joueur entre dans un volume de déclenchement sur le même GameObject que le script, sur chaque client où Unity détecte le contact. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | À chaque pas de simulation physique tant que le joueur reste dans le volume. Le script doit aussi définir `OnTriggerStay(Collider)`, quitte à laisser le corps de la méthode vide. Sans cette méthode, l’événement ne se déclenche jamais. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Lorsque le joueur quitte le volume de déclenchement. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Lorsqu’un collider de joueur heurte un collider du GameObject portant le script. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Tant que le contact persiste. Le script doit également définir `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Lorsque le contact prend fin. |

Les trois premiers événements sont transmis à tous les scripts activés qui définissent les méthodes correspondantes. Les événements de déclenchement et de collision ne parviennent qu’au script du GameObject touché et ne précisent pas quel collider de cet objet est concerné. Placez chaque zone sur son propre GameObject pour les distinguer. Le `Player` reçu peut correspondre à un joueur qui a déjà quitté l’instance au moment où le script utilise cette référence. Commencez donc la méthode de traitement par `if (player == null) return;`.

## Événements liés aux props [#prop-events]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Sur chaque client, à la fin de l’apparition de n’importe quel prop dans l’instance. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Sur chaque client, au retrait de n’importe quel prop. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Lorsqu’un collider situé dans un prop entre dans un volume de déclenchement du GameObject portant le script. `other` désigne le collider du prop. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Tant que le collider reste dans le volume. Le script doit également définir `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Lorsque le collider quitte le volume. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Lorsqu’un collider situé dans un prop heurte un collider du GameObject portant le script. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Tant que le contact persiste. Le script doit également définir `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Lorsque le contact prend fin. |

Voici un script de zone de déclenchement qui traite les contacts avec les joueurs, les props et les autres colliders, dans un monde ou un prop.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Événements liés aux portails [#portal-events]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Sur chaque client, lorsqu’un portail apparaît dans l’instance. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Sur chaque client, lorsqu’un portail se ferme. |

## Propriétaire de l’instance et messages réseau [#instance-owner-and-network-messages]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Sur chaque client, lorsque le serveur de jeu signale un changement de propriétaire de l’instance. |

Évitez d’utiliser `OnInstanceOwnerChange` ou `Networking.GetInstanceOwner()` pour déterminer quel client doit faire autorité. Dans la version actuelle du jeu, `GetInstanceOwner()` ne renvoie aucun joueur réel et l’événement ne signale que les changements annoncés par le serveur de jeu. Un script peut donc ne jamais connaître le propriétaire. La page [Échanges réseau](networking.md#authority-patterns) présente une méthode fonctionnelle.

Il n’existe aucune méthode d’événement pour les messages réseau. Abonnez-vous explicitement à `Networking.OnReceiveMessage` et désabonnez-vous à la destruction du script.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Le délégué est invoqué pour chaque message reçu par le contenu, que le script abonné soit activé ou non. La page [Échanges réseau](networking.md) détaille l’envoi des messages, les limites et la gestion des nouveaux arrivants.

## Événement lié aux autorisations de monde [#world-permissions-event]

| Événement | Signature | Déclenchement |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` ou `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Scripts de monde. Une fois au chargement du monde avec les choix enregistrés par le joueur, puis à chaque fois que celui-ci applique de nouveaux choix. Dans la version actuelle du jeu, la copie locale de l’avatar du joueur le reçoit aussi. Les props et les copies de l’avatar chez les autres joueurs ne le reçoivent jamais (voir [Autorisations des mondes](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` est transmis à tous les scripts du monde, qu’ils soient activés ou non. Le module ne capture pas les exceptions levées lors de cet événement. Une exception met fin à l’appel et une erreur `TrapException` apparaît dans le journal. Interceptez donc les exceptions dans la méthode de traitement. La page [Autorisations des mondes](world-permissions.md) décrit la demande d’autorisation et ses champs.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Événements jamais transmis [#events-that-never-run]

Les méthodes `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` et `OnApplicationPause(bool)` ont une implémentation vide dans `WasmBehaviour`. Les définir est donc sans effet. Les fonctions de rappel de l’éditeur, comme `OnValidate`, `Reset` et `OnDrawGizmos`, s’exécutent sur le composant dans l’éditeur Unity, où le script est un composant ordinaire. Elles ne sont jamais appelées en jeu.

## Ordre d’exécution [#execution-order]

L’attribut `[DefaultExecutionOrder]` compile, mais reste sans effet dans la version actuelle du CCK. La compilation attribue le même ordre à tous les scripts, si bien que leur ordre d’exécution pour un événement donné n’est pas garanti. Cela concerne les événements par image, les événements `Post`, `OnInputReady`, `OnInstanceOwnerChange` et les événements liés aux joueurs, aux props et aux portails transmis à tous les scripts, ainsi que `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` et les événements de déclenchement et de collision, que Unity appelle par objet. Aucun ordre n’est garanti non plus par rapport aux systèmes du jeu ou aux autres contenus. Lorsqu’un script doit précéder un autre, faites en sorte que le premier appelle le second, ou effectuez la seconde partie du traitement lors d’un événement `Post`, qui intervient après que tous les scripts ont terminé la phase correspondante. Dans cet exemple pour un monde ou un prop, le gestionnaire appelle lui-même les scripts qui dépendent de lui.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Si un script lève une exception lors d’un événement commun et ne l’intercepte pas, les scripts qui n’avaient pas encore été exécutés ne reçoivent pas cet événement pour l’image en cours (voir [Fonctionnement des scripts](architecture.md#when-your-script-throws)).

## Appel de méthodes depuis les événements Unity [#calling-your-methods-from-unity-events]

Dans un monde ou un prop, un composant d’interface `Button`, `Toggle`, `Slider` ou un composant CVR Interactable peut appeler une méthode du script si l’association est configurée dans l’Inspector. La méthode doit être `public`, porter l’attribut `[ExternallyVisible]` et accepter soit aucun argument, soit un seul argument de type `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Les événements d’animation ne peuvent pas l’appeler directement. La page [Appel de scripts depuis les événements Unity](unity-events-rewiring.md) explique comment configurer ces appels et quoi vérifier lorsqu’ils restent sans effet.

## Pages connexes [#related]

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) présente ces événements dans l’ordre, du chargement au retrait du contenu. La page [Autorisations et contrôle d’accès](permissions.md) explique pourquoi un appel effectué lors d’un événement peut lever une exception, et la page [Performances](performance.md) indique comment limiter le coût des événements par image.
