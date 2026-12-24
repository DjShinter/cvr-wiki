---
title: "Scripts WASM pour les props"
description: "Appels disponibles et restrictions des scripts de props, avec des exemples de visée depuis le point de vue du joueur, de détection des clics, de lancer de rayon, de contrôle du propriétaire et de synchronisation."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

L’éditeur de liens des props donne à leurs scripts accès aux requêtes physiques, à `Camera.main`, à `Player.GetViewPoint()`, à `CVR.CVRInput` et à `Networking`. La difficulté la plus fréquente concerne les commandes du joueur, car les lectures via `UnityEngine.Input` renvoient `0` ou `false` sans signaler d’erreur et le jeu ne transmet jamais les événements `OnMouse*` aux scripts. Pour déterminer la direction de visée, utilisez `Camera.main` et prévoyez `GetViewPoint()` en solution de repli. Détectez les clics avec `CVRInput.InteractRight` (bouton gauche de la souris en mode bureau) et `CVRInput.GripRight` (bouton droit), puis traitez ces commandes uniquement si la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` est remplie.

Les comportements décrits ici ont été vérifiés avec le build actuel du jeu (build 27217775 du 8 décembre 2026, branche public-scripting, version stable 2026.4.0 avec prise en charge des scripts) et le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). La colonne des appels réservés aux mondes vaut également pour les scripts d’avatar, puisque ces derniers utilisent le même éditeur de liens que les props. Sur un avatar, toutefois, la quasi-totalité des appels disponibles dans un prop échouent. Dans ce build, le jeu n’attribue aucun contexte de propriétaire aux scripts d’avatar, de sorte que tout appel soumis à un contrôle d’accès lève une exception. Le contrôle s’applique à tous les membres Unity à l’exception de `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Dans les API CVR et WASM, seuls les membres CVR qui donnent accès à une valeur sans contrôle d’accès, `Networking` et `WasmUtils.GetOwnerContext` restent utilisables sur les avatars (voir le contexte de propriétaire des avatars dans [Autorisations et contrôle d’accès](/wasm/permissions/)).

## Appels sans effet apparent [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` enregistre l’API mise à disposition des props. Avant que le module démarre, `WasmScripting.WasmVM` associe à chaque import que l’éditeur de liens des props ne définit pas une implémentation vide qui renvoie un résultat mis à zéro. Selon le type de retour, le résultat vaut `0`, `false`, un vecteur nul, une chaîne vide ou, si l’appel doit renvoyer un objet, la référence brute `0`. Comme le module invité considère que seule la référence `-1` vaut `null`, l’objet renvoyé par l’implémentation vide est distinct de `null`, mais toute tentative de l’utiliser échoue dès le premier accès. L’implémentation vide elle-même ne lève aucune exception et ne laisse aucune trace dans le journal, ce qui explique pourquoi un appel réservé aux mondes semble sans effet dans un prop.

Si le membre est exposé mais que le contrôle d’accès refuse l’appel, une exception `WasmAccessDeniedException` est levée dans le script et l’hôte consigne l’erreur dans `Player.log` (voir [Erreurs de compilation et débogage](/wasm/errors-and-debugging/)).

## Appels disponibles dans les props [#capability-matrix-for-props]

Dans le tableau, les lectures comprennent les accesseurs en lecture et les méthodes en lecture seule. Elles sont possibles sur tout objet de la scène (portée `Self` ou `ExternalContent`), à l’exception des ressources de type prefab. Les écritures, qui comprennent les accesseurs en écriture et les méthodes qui modifient un objet, sont réservées aux objets qui appartiennent au prop exécutant le script (portée `Self`). Les indicateurs de disponibilité propres à chaque membre figurent sur les pages de la [Référence des types](/wasm/api/types/).

| Type | Disponible dans un prop | Réservé aux mondes (implémentation vide dans un prop) | Absent des liaisons |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Toutes les requêtes (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Pour `IgnoreCollision`, les deux colliders doivent appartenir à votre prop. Lecture de `gravity` et des autres paramètres | Modification de `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (absents du module du CCK, donc la compilation échoue) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Chaque lecture appelle l’hôte | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, toutes les méthodes de lecture, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` et les autres conversions. Écritures possibles uniquement sur une caméra de votre prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, tampons de commandes | `CVR.CVRCamera` (voir [Caméras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lectures sur tout objet de la scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Écritures sur les objets de votre prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructeurs | Valeurs et objets utilitaires (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`). Les imports de compatibilité du jeu avec Unity 2022 ajoutent `new PhysicMaterial(...)` et la surcharge à huit arguments de `new Texture2D(...)` | `new Material(...)`, `new Mesh()`, toutes les autres surcharges de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Une implémentation vide renvoie une référence `0`, distincte de null, qui ne désigne aucun objet réel | |
| `UnityEngine.Rigidbody` | Lecture sur tout corps de la scène, y compris pour `velocity`, `drag` et `angularDrag`, que le jeu associe à `linearVelocity`, `linearDamping` et `angularDamping` dans Unity 6. Écriture et appels à `AddForce` sur les corps qui appartiennent au prop | | `linearVelocity`, `linearDamping` et les autres noms d’Unity 6 (absents du module du CCK, ce qui fait échouer la compilation) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sur tout Animator de la scène. `SetFloat`, `SetBool`, `SetTrigger` sur les Animator de votre prop | | |
| `UnityEngine.Input` | | Tous les membres. Renvoient `0`, `false` ou une chaîne vide | |
| `CVR.CVRInput` | Toutes les lectures (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Consultez les restrictions sur la page [Commandes de CVR](/wasm/api/cvr-input/) | Les méthodes `Set*` modifient uniquement votre propre copie | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` et `SetOriginRotation` sont exposées mais lèvent `NotImplementedException` |
| `CVR.AvatarPoint` | Les dix méthodes de lecture (voir [Fonctions hôtes de CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` fonctionne uniquement sur le client du joueur qui a fait apparaître le prop | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Événements Unity | `Start`, `Update`, `FixedUpdate`, événements de déclenchement et de collision, `OnInputReady`, événements de joueurs et de props | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` et les autres événements `OnMouse*` ne sont jamais transmis (voir [Événements](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Tous les membres | |

`Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` est disponible au même titre que les surcharges qui prennent une origine et une direction séparées. `Ray` et `RaycastHit` sont de simples structures dont les données sont copiées en mémoire linéaire. Toute requête qui accepte `QueryTriggerInteraction` dans Unity accepte ce même argument dans un script WASM et le transmet sans le modifier.

## Visée depuis le point de vue du joueur [#aim-from-the-players-view]

Dans un script de prop, `Camera.main` renvoie la caméra principale du jeu, qui correspond à la vue du joueur local. Le jeu oriente son propre pointeur en mode bureau à partir de `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). Dans ce mode, le vecteur avant de la caméra passe par le réticule. La caméra se trouvant hors du prop, sa portée vaut `ExternalContent`. Le script peut donc lire `transform.position` et `transform.forward`, mais toute écriture sur la caméra lève une exception.

La solution de repli, `LocalPlayer.PlayerObject.GetViewPoint()`, fournit un Transform placé au point de vue de l’avatar et rattaché à l’os de la tête, dont il suit la rotation. Il reste à confirmer si l’inclinaison verticale de cet os correspond exactement à celle de la caméra en mode bureau, car cette correspondance dépend de l’avatar et de la cinématique inverse (IK). En l’absence d’avatar humanoïde, le point de vue se situe à 1,6 m au-dessus de la racine du joueur et s’oriente à l’horizontale dans le sens où pointe cette racine. Si la visée doit coïncider avec le réticule, utilisez `Camera.main`.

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

En mode bureau, la configuration par défaut associe le bouton gauche de la souris à l’action Interact et le bouton droit à l’action Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, avec les actions de `DesktopControls`). Ces actions renseignent les champs `CVRInput.InteractRight` et `CVRInput.GripRight`, ainsi que les bits `CVRButton.InteractRight` et `CVRButton.GripRight`. En VR, ces mêmes champs sont alimentés par la gâchette et la commande de préhension de la manette droite. À chaque cycle de mise à jour des commandes, le jeu écrit `CVRInput` dans toutes les VM, y compris celles des props.

Pour détecter une pression, comparez l’état actuel de la commande à celui du cycle précédent. Avec le module actuel du CCK, `WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux vrai à chaque changement d’état, qu’il s’agisse d’une pression ou d’un relâchement (voir [Commandes de CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` n’indique ni si un menu est ouvert ni si le joueur est en train de saisir du texte. Pour ignorer les clics destinés à un menu, ajoutez au prop un composant `CVRParameterStream` qui écrit `IsAnyMenuOpen`, `ChatBoxIsTyping` et `GrippedObjectRight` dans un composant Animator, puis lisez ces valeurs dans le script avec `Animator.GetFloat`. Le même flux de paramètres peut aussi écrire `TriggerRightValue` et `GripRightValue`, que le jeu lit dans les mêmes champs du gestionnaire de commandes que ceux qui alimentent `CVRInput.InteractRight` et `CVRInput.GripRight`. Il reste à confirmer si le jeu remet déjà ces commandes à zéro lorsqu’un menu a le focus.

`UnityEngine.Input.GetMouseButton` est sans effet dans un prop. Comme l’éditeur de liens des props n’expose aucun membre de `Input`, l’appel renvoie systématiquement `false`.

## Lancer de rayon depuis un prop [#raycasting-from-a-prop]

Cet exemple combine les mécanismes précédents. Le script ne traite les commandes que sur la copie du prop chargée par le joueur qui l’a fait apparaître. Il oriente le rayon selon le point de vue du joueur et vérifie chaque impact avant de parcourir la hiérarchie.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Le contrôle de portée couvre les cas particuliers que le script peut rencontrer après un impact. Dans le build actuel, tous les objets encore présents dans la scène, y compris les joueurs et les objets internes portant le tag `ABI_INTERNAL_OBJECT`, reçoivent la portée `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Le script peut donc lire leur Transform. Une référence de portée `None`, comme celle d’une ressource de type prefab, est refusée à chaque lecture. Si le collider est détruit après la détection de l’impact, l’appel suivant sur ce collider lève une exception `WasmInvalidHandleException` et `GetScopeContext` renvoie `None`. Le contrôle coûte un appel à l’hôte et empêche qu’un impact sur un objet inattendu provoque une exception en plein traitement des commandes. Comme les écritures exigent toujours la portée `Self`, vérifiez le bit correspondant avant de déplacer l’objet touché ou de changer son état d’activation.

L’énumération des portées du jeu déclare également `GameInternal` (valeur 4), mais aucun chemin d’exécution ne l’attribue dans le build actuel et la copie de l’énumération fournie par le module du CCK ne donne pas de nom à cette valeur. Des créateurs de props signalent des erreurs d’accès sur le Transform d’un joueur ou d’un objet du jeu touché par un rayon. En cas d’erreur de ce type, vérifiez si l’appel effectuait une écriture ou si l’objet avait déjà été détruit, car les lectures ne provoquent pas cette erreur dans le build actuel.

## Logique réservée au propriétaire [#owner-only-logic]

Le script s’exécute sur tous les clients qui ont chargé le prop. Comme `WasmUtils.GetOwnerContext()` renvoie `CVRScriptOwnerContext.Self` sur le client du joueur qui a fait apparaître le prop et `Other` sur tous les autres, réservez la lecture des commandes, le déplacement du prop et l’envoi des messages qui font autorité au contexte `Self`. Le jeu refuse de toute façon l’appel à `Prop.Destroy()` sur les clients dont le contexte vaut `Other`. La page [Autorisations et contrôle d’accès](/wasm/permissions/) recense l’ensemble des contrôles.

## Synchronisation de l’état avec les nouveaux arrivants [#syncing-state-and-late-joiners]

La synchronisation des props est prise en charge par le jeu, indépendamment des échanges réseau des scripts et sans coût pour ceux-ci. Le code du jeu ne permet pas de confirmer que la synchronisation répercute les déplacements de la racine du prop lorsque seul le script la déplace. Des créateurs indiquent que ces déplacements sont répercutés si un composant `CVRParameterStream` s’exécute aussi dans le prop sur le client du joueur qui l’a fait apparaître. Vérifiez ce comportement en instance avant de vous y fier.

Tout autre résultat produit par le script, qu’il s’agisse d’une sélection, d’un score ou d’un ordre, reste local tant que le script ne le transmet pas avec `Networking.SendMessage`. Chaque VM de prop dispose de son propre débit soutenu de 8 Ko/s, d’un budget d’envoi en pointe de 32 Ko et d’une file d’attente d’envoi de 256 Ko. Comme l’hôte ne conserve pas d’historique, un client qui charge le prop plus tard ne reçoit aucun des messages déjà envoyés. Dans `Start`, faites en sorte que cette copie du prop demande l’état actuel au joueur qui l’a fait apparaître, comme dans l’exemple du [lanceur de dés](/wasm/examples/prop/dice-roller/). La page [Réseau](/wasm/networking/#props) précise les limites et les conditions dans lesquelles des messages sont abandonnés sans avertissement.

## Pourquoi un appel reste-t-il sans effet ni erreur ? [#why-a-call-silently-does-nothing]

Examinez dans l’ordre les causes les plus probables.

1. Vérifiez si l’appel est réservé aux mondes, auquel cas l’éditeur de liens des props fournit une implémentation vide (`Input`, écriture de `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Vérifiez si le jeu transmet l’événement aux scripts. Il ne transmet jamais les événements `OnMouse*`.
3. Si l’écriture cible un objet qui ne fait pas partie du prop, recherchez dans `Player.log` l’exception levée par l’appel.
4. Vérifiez si le budget réseau était insuffisant et que le message a été abandonné. `Networking.WillMessageBeDropped` permet de le savoir avant l’envoi.
5. Vérifiez si le code s’exécute sur la copie du prop chargée par un joueur qui ne l’a pas fait apparaître. Dans ce cas, le contrôle du propriétaire interrompt le traitement dès le début.

Pour rechercher une cause liée à la compilation, consultez la page [Dépannage](/wasm/troubleshooting/).

## Coût par image [#cost-per-frame]

Une VM de prop dispose de 2 à 50 ms par appel, prélevées sur une réserve de calcul de 500 ms qui se reconstitue à raison de 50 ms par seconde (voir [Limites](/wasm/limits/)). Chaque accès à un membre Unity, y compris à un accesseur en lecture de `RaycastHit`, entraîne un appel à l’hôte. Lisez donc `hit.point` une seule fois et stockez la valeur dans une variable locale. `Physics.OverlapSphere`, `OverlapBox` et `OverlapCapsule` allouent un tableau à chaque appel et n’ont pas de variante NonAlloc. Dans la mesure du possible, espacez ces tests de chevauchement à l’aide d’un minuteur pour éviter de les lancer à chaque image. Pour récupérer de nombreux impacts par image, les méthodes `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` et `CapsuleCastNonAlloc` sont disponibles.

Mettez en cache `Camera.main`, `LocalPlayer.PlayerObject` et le point de vue, puis actualisez-les toutes les secondes ou toutes les deux secondes, car la caméra principale peut changer lorsque le joueur passe du mode bureau à la VR ou inversement. La page [Performances](/wasm/performance/) explique en détail comment ces coûts se calculent.

## Ressources complémentaires [#related]

La page [Exemples de scripts pour les props](/wasm/examples/prop/) illustre les pratiques à suivre et les erreurs à éviter. La page [Liaisons disponibles](/wasm/api/bindings-surface/) permet de retrouver les membres un à un, tandis que la page [Écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) rassemble les consignes destinées aux assistants de programmation.
