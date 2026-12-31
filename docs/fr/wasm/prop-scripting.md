---
title: "Scripts WASM pour les props"
description: "Scripts WASM de prop : possibilités, propriétaire, départ du joueur qui a fait apparaître le prop, visée, clics, lancers de rayon et synchronisation."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

Un script de prop s’exécute sur tous les clients qui ont chargé le prop et autorisent l’exécution de ses scripts (par défaut, le joueur qui l’a fait apparaître et ses amis). Il dispose des requêtes physiques, de `Camera.main`, du point de vue du joueur, de `CVRInput` et de `Networking`, et peut modifier les objets de son propre prop. La difficulté la plus fréquente concerne les commandes du joueur. Les lectures via `UnityEngine.Input` renvoient `0` ou `false` sans erreur et le jeu ne transmet jamais les événements `OnMouse*` aux scripts. Pour déterminer la direction de visée, utilisez `Camera.main` avec `GetViewPoint()` en solution de repli, détectez les clics avec `CVRInput.InteractRight` (bouton gauche de la souris en mode bureau) et `CVRInput.GripRight` (bouton droit de la souris), puis traitez les commandes uniquement sur la copie du joueur qui a fait apparaître le prop.

Les comportements décrits sur cette page ont été vérifiés avec la version actuelle du jeu (public-scripting du 31 décembre 2026, build 27800895) et le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). Les scripts d’avatar disposent des mêmes appels que ceux des props, mais la version actuelle du jeu ne leur attribue aucun propriétaire. Dans un avatar, presque tous les appels Unity lèvent donc une exception (seuls `Debug.Log*`, `Object.ToString` et `Object.GetHashCode` fonctionnent) et seuls les méthodes et accesseurs en lecture de CVR, `Networking` et `WasmUtils.GetOwnerContext` restent utilisables (voir [Accès des scripts aux objets](/wasm/permissions/)).

## Propriétaire d’un prop [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` indique à chaque copie du script dans quel contexte elle s’exécute.

| Copie | `GetOwnerContext()` | Opérations autorisées |
| --- | --- | --- |
| Client du joueur qui a fait apparaître le prop | `CVRScriptOwnerContext.Self` | Toutes les opérations décrites ci-dessous, ainsi que les appels réservés au propriétaire, comme `Prop.Destroy()`. |
| Tous les autres clients | `CVRScriptOwnerContext.Other` | Les mêmes lectures et écritures sur leur propre copie du prop. Les appels réservés au propriétaire lèvent une exception contenant `requires Self owner context, this script runs as Other`. |

Chaque copie exécute `Start`, `Update` et les autres événements, et peut déplacer les objets de sa propre copie du prop ou changer leur état d’activation. Ces changements restent locaux au client, sauf si la synchronisation des props du jeu les transmet ou si le script les envoie avec `Networking`. Traitez donc les commandes du joueur, modifiez l’état partagé et envoyez les messages qui font autorité uniquement sur la copie du joueur qui a fait apparaître le prop. Les autres copies appliquent les données reçues. `Prop.GetCurrentProp().GetSpawner()` renvoie le joueur qui a fait apparaître le prop sous forme de `Player`. Les autres copies comparent l’expéditeur d’un message à ce joueur.

Le propriétaire est défini au chargement d’une copie et reste le même tout au long de son exécution, ce qui a des conséquences lorsque le joueur qui a fait apparaître le prop quitte l’instance.

## Départ du joueur qui a fait apparaître le prop [#when-the-spawner-leaves]

Le jeu retire les props d’un joueur lorsque le serveur le lui demande. Si un prop reste présent après le départ du joueur qui l’a fait apparaître, ses copies continuent à s’exécuter avec le contexte `Other`. Aucune copie ne devient propriétaire, le code réservé au propriétaire cesse de s’exécuter sur tous les clients et `GetSpawner()` renvoie un joueur qui, lors d’une comparaison, est considéré comme égal à `null`. Les copies reçoivent tout de même l’événement `OnPlayerLeft` avec ce joueur. Utilisez cet événement pour figer le prop ou masquer les commandes devenues inopérantes.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Appels disponibles dans les props [#what-works-in-a-prop]

Les lectures comprennent les accesseurs en lecture et les méthodes en lecture seule. Elles fonctionnent sur tout objet de la scène hormis les ressources de type prefab. Les écritures comprennent les accesseurs en écriture et les méthodes qui modifient un objet. Elles fonctionnent uniquement sur les objets propres au prop et lèvent une exception sur les autres objets. Un appel réservé aux mondes se compile et se charge dans un prop, mais reste sans effet. Il renvoie `0`, `false`, une valeur vide ou un objet différent de `null` qui provoque un échec dès sa première utilisation, sans exception ni message dans le journal au moment de l’appel initial. Les indicateurs de disponibilité propres à chaque membre figurent sur les pages de la [Référence des types](/wasm/api/types/).

| Type | Disponible dans un prop | Réservé aux mondes (sans effet dans un prop) | Indisponible |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Toutes les requêtes (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Avec `IgnoreCollision`, les deux colliders doivent appartenir au prop. Lecture de `gravity` et des autres paramètres | Modification de `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (absents du module du CCK, ce qui fait échouer la compilation) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Chaque lecture représente un appel distinct au jeu | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, tous les accesseurs en lecture, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` et les autres conversions. Accesseurs en écriture uniquement sur une caméra propre au prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, tampons de commandes | `CVR.CVRCamera` (voir [Caméras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lectures sur tout objet de la scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Écritures sur les objets propres au prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructeurs | Valeurs et objets utilitaires : `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, ainsi que `new PhysicMaterial(...)` et un constructeur de texture, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (passez `false` pour `createUninitialized`, car le jeu refuse les textures non initialisées) | `new Material(...)`, `new Mesh()`, toutes les autres surcharges de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Ces appels renvoient une référence différente de `null`, sans objet réel associé | |
| `UnityEngine.Rigidbody` | Lectures sur tout corps rigide de la scène, y compris `velocity`, `drag` et `angularDrag`, que le jeu associe à `linearVelocity`, `linearDamping` et `angularDamping` dans Unity 6. Écritures et appels à `AddForce` sur les corps rigides propres au prop | | `linearVelocity`, `linearDamping` et les autres noms d’Unity 6 (absents du module du CCK, ce qui fait échouer la compilation) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sur tout Animator de la scène. `SetFloat`, `SetBool`, `SetTrigger` sur les Animator propres au prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, tous les accesseurs en lecture et les accesseurs en écriture comme `volume`, `pitch`, `spatialBlend` et `spread` sur les sources audio propres au prop | Modification de `priority` et `spatialize`. La lecture des deux fonctionne | `SetSpatializerFloat` (renvoie `false` dans tous les types de contenu) |
| `UnityEngine.Input` | | Tous les membres. Renvoient `0`, `false` ou une chaîne vide | |
| `CVR.CVRInput` | Toutes les lectures (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Consultez les restrictions dans [Commandes de CVR](/wasm/api/cvr-input/) | Les méthodes `Set*` modifient uniquement la copie propre au script | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` et `SetOriginRotation` lèvent `NotImplementedException` |
| `CVR.AvatarPoint` | Les dix méthodes de lecture (voir [API CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` uniquement sur le client du joueur qui a fait apparaître le prop | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Événements Unity | `Start`, `Update`, `FixedUpdate`, événements de déclenchement et de collision, `OnInputReady`, événements de joueurs et de props | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` et les autres événements `OnMouse*` ne sont jamais transmis (voir [Événements](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Tous les membres (voir [Autorisations de monde](world-permissions.md#props-and-avatars)) | |

Les surcharges qui prennent un rayon en argument fonctionnent également. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` est disponible au même titre que les variantes qui prennent une origine et une direction distinctes. Toute requête qui accepte `QueryTriggerInteraction` dans Unity accepte ici ce même argument et le transmet sans modification.

`Player.GetUserId()` ne figure pas dans le tableau car son résultat dépend du monde. La méthode renvoie les véritables identifiants utilisateur seulement une fois que le monde actuel a reçu l’autorisation d’y accéder, et un identifiant composé uniquement de zéros dans les autres cas.

## Visée depuis le point de vue du joueur [#aim-from-the-players-view]

`Camera.main` fonctionne dans les props et renvoie la caméra principale du jeu, qui correspond à la vue du joueur local. Le jeu s’en sert pour orienter son propre pointeur en mode bureau. Dans ce mode, son vecteur avant passe par le réticule. Comme la caméra est extérieure au prop, le script peut lire `transform.position` et `transform.forward`, mais toute modification de la caméra lève une exception.

La solution de repli est `LocalPlayer.PlayerObject.GetViewPoint()`, un point rattaché à l’os de la tête de l’avatar et situé à la position de son point de vue. Son vecteur avant suit donc la rotation de l’os de la tête. Sans avatar humanoïde, le point de vue se situe à 1,6 m au-dessus de la racine du joueur. Il suit la direction avant de la racine sans aucune inclinaison verticale. Lorsque la visée doit coïncider avec le réticule, utilisez `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Détection des clics en mode bureau et en VR [#read-clicks-on-desktop-and-in-vr]

En mode bureau, la configuration des commandes par défaut associe le bouton gauche de la souris à Interact et le bouton droit à Grab. Ces actions alimentent `CVRInput.InteractRight` et `CVRInput.GripRight`, ainsi que les bits `CVRButton.InteractRight` et `CVRButton.GripRight`. En VR, ces mêmes champs proviennent de la gâchette et de la commande de préhension de la manette droite. Tous les scripts, y compris ceux des props, reçoivent de nouvelles valeurs de `CVRInput` à chaque cycle de mise à jour des commandes.

Pour détecter une pression, comparez l’état actuel de la commande à celui du cycle précédent. Dans le module actuel du CCK, `WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux vrai à chaque changement d’état, quelle qu’en soit la nature. Ces méthodes ne distinguent donc pas une pression d’un relâchement (voir [Commandes de CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` n’indique ni si un menu est ouvert ni si le joueur est en train de saisir du texte. Pour ignorer les clics destinés à un menu, ajoutez au prop un composant `CVRParameterStream` qui écrit `IsAnyMenuOpen`, `ChatBoxIsTyping` et `GrippedObjectRight` dans un composant Animator, puis lisez ces valeurs dans le script avec `Animator.GetFloat`. Le même flux de paramètres peut également écrire `TriggerRightValue` et `GripRightValue`, qui proviennent des mêmes commandes que `CVRInput.InteractRight` et `CVRInput.GripRight`. Le jeu ne remet pas ces commandes à zéro lorsqu’un menu est ouvert. Un clic sur un menu est donc aussi transmis via `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` reste sans effet dans un prop et renvoie toujours `false`.

## Lancer de rayon depuis un prop [#raycasting-from-a-prop]

Cet exemple associe les mécanismes précédents. Seule la copie du joueur qui a fait apparaître le prop traite les commandes, la visée suit le point de vue du joueur et chaque impact est vérifié avant que le script parcoure la hiérarchie.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Écrivez `UnityEngine.Object` en toutes lettres, comme ci-dessus. Lors de la compilation, le CCK ajoute `using System;` et quelques autres espaces de noms à chaque script. Le nom `Object` seul est donc ambigu et fait échouer la compilation.

Le contrôle de portée prend en compte les cas particuliers. Dans la version actuelle du jeu, tout objet encore présent dans la scène, y compris les joueurs et les objets propres au jeu, renvoie `ExternalContent`. La lecture de son Transform est donc autorisée. Une ressource de type prefab renvoie `None` et chaque lecture lève une exception. Un collider détruit après la détection de l’impact renvoie encore son ancienne portée via `GetScopeContext`, et l’appel suivant sur cet objet lève une exception (le journal indique `NullReferenceException`). Une comparaison avec `o == null` renvoie vrai pour un objet détruit, d’où cette première vérification dans `Readable`. Le contrôle coûte un appel et évite qu’un impact sur un objet inattendu provoque une exception en plein traitement des commandes. Les écritures nécessitent toujours `Self`. Vérifiez donc ce bit avant de déplacer l’objet touché ou de changer son état d’activation.

Certains créateurs de props signalent des erreurs d’accès lors de la manipulation du Transform d’un joueur ou d’un objet du jeu touché par un rayon. Dans la version actuelle, les lectures ne provoquent pas cette erreur. Si elle se produit, vérifiez si l’appel effectuait une écriture. Un objet détruit depuis la détection de l’impact provoque une `NullReferenceException`.

## Synchronisation de l’état avec les nouveaux arrivants [#syncing-state-and-late-joiners]

La synchronisation des props prise en charge par le jeu est indépendante des échanges réseau des scripts et ne coûte rien au script. Avant de compter sur cette synchronisation pour répercuter les déplacements effectués par le script, vérifiez son fonctionnement avec deux clients. Si les autres joueurs doivent voir la position du prop, le script peut aussi la transmettre directement avec `Networking`.

Toute autre décision prise par le script (une sélection, un score, un ordre) reste locale à un client tant qu’elle n’est pas transmise avec `Networking.SendMessage`. Chaque prop apparu en jeu dispose de son propre débit soutenu de 8 Ko/s, d’un budget d’envoi en pointe de 32 Ko et d’une file d’attente de 256 Ko. Ses messages atteignent uniquement les copies de ce prop précis. Aucun message n’est retransmis aux nouveaux arrivants. Un client qui charge le prop plus tard ne reçoit donc rien de ce qui a été envoyé auparavant. Dans `Start`, faites en sorte que la nouvelle copie demande l’état actuel au joueur qui a fait apparaître le prop. Sur la copie de ce joueur, traitez les demandes et répondez à leur expéditeur. La page [Réseau](networking.md#late-joiners) contient un exemple complet de prop et le [lanceur de dés](/wasm/examples/prop/dice-roller/) illustre le même mécanisme dans un script plus élaboré.

## Pourquoi un appel reste-t-il sans effet ni erreur ? [#why-a-call-silently-does-nothing]

Examinez les causes probables dans l’ordre.

1. Vérifiez si l’appel est réservé aux mondes et reste donc sans effet dans un prop (`Input`, l’accesseur en écriture de `Physics.gravity`, les accesseurs en écriture de `AudioSource.priority` et `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), ou si le jeu ne propose pas du tout cet appel (`AudioSource.SetSpatializerFloat`).
2. Vérifiez si le jeu transmet l’événement. Les événements `OnMouse*` ne sont jamais transmis.
3. Vérifiez si l’accesseur en écriture cible un objet extérieur au prop. Dans ce cas, l’appel lève une exception. Recherchez-la dans `Player.log`.
4. Vérifiez si les limites réseau ont entraîné l’abandon du message (`Networking.WillMessageBeDropped` permet de le savoir avant l’envoi).
5. Vérifiez si le code s’exécute sur une copie où le contrôle du propriétaire interrompt le traitement dès le début, ou si le joueur qui a fait apparaître le prop a quitté l’instance et qu’aucune copie n’est plus propriétaire.

Pour les causes liées à la compilation, consultez la page [Dépannage](/wasm/troubleshooting/).

## Coût par image [#cost-per-frame]

Un script de prop dispose de 2 à 50 ms par appel, prélevées sur une réserve de calcul de 500 ms qui se reconstitue à raison de 50 ms par seconde (voir [Limites](/wasm/limits/)). Chaque accès à un membre Unity entraîne un appel au jeu, y compris chaque accesseur en lecture de `RaycastHit`. Lisez donc `hit.point` une seule fois dans une variable locale. `Physics.OverlapSphere`, `OverlapBox` et `OverlapCapsule` allouent un nouveau tableau à chaque appel et ne possèdent pas de variante NonAlloc dans les scripts. Dans la mesure du possible, espacez ces tests à l’aide d’un minuteur. Pour récupérer de nombreux impacts à chaque image, les méthodes `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` et `CapsuleCastNonAlloc` fonctionnent.

Mettez en cache `Camera.main`, `LocalPlayer.PlayerObject` et le point de vue, puis actualisez-les toutes les secondes ou toutes les deux secondes, car la caméra principale peut changer lorsque le joueur passe du mode bureau à la VR ou inversement. La page [Performances](/wasm/performance/) détaille ces coûts.

## Test d’un script de prop [#testing-a-prop-script]

Le mode de test du CCK dans l’éditeur exécute chaque script en tant que propriétaire. `GetOwnerContext()` y renvoie toujours `Self`, de sorte que le code destiné aux autres copies ne s’exécute jamais. Testez ces parties en jeu avec le prop envoyé et un deuxième client connecté à la même instance avec un autre compte. Ce compte doit être ami avec le premier ou avoir réglé son filtre Scripts pour les props sur Show. Avec le filtre par défaut, le client d’un joueur inconnu ne dispose d’aucune copie du script du prop.

1. Faites apparaître le prop sur le premier client et vérifiez que la copie du deuxième client suit le joueur qui l’a fait apparaître.
2. Faites apparaître le prop avant que le deuxième client rejoigne l’instance et vérifiez que la copie chargée plus tard demande et reçoit l’état.
3. Si le prop gère le départ du joueur qui l’a fait apparaître, quittez l’instance avec ce joueur pendant que le deuxième client dispose encore du prop.

Consignez `WasmUtils.GetOwnerContext()` dans `Start` avec un marqueur dans le message pour identifier la copie dans le `Player.log` de chaque client.

## Ressources complémentaires [#related]

La page [Exemples de scripts pour les props](/wasm/examples/prop/) illustre les bonnes pratiques et les erreurs à éviter, la page [Liaisons disponibles](/wasm/api/bindings-surface/) permet de rechercher chaque membre, la page [Réseau](networking.md) décrit les messages entre les copies et la page [Écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) rassemble les consignes destinées aux assistants de programmation.
