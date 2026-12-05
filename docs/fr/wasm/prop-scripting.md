---
title: "Écrire des scripts pour les props"
description: "Les appels disponibles dans les scripts WASM de props et des exemples pour viser depuis la vue du joueur, lire les clics, lancer des rayons, réserver la logique au propriétaire et synchroniser l’état."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Les scripts de props passent par l’éditeur de liens des props, qui leur donne accès aux requêtes physiques, à `Camera.main`, à `Player.GetViewPoint()`, à `CVR.CVRInput` et à `Networking`. La lecture des commandes est le piège le plus courant. Les lectures via `UnityEngine.Input` renvoient `0` ou `false` sans erreur, et le jeu ne transmet jamais les événements `OnMouse*` aux scripts. Pour viser, utilisez `Camera.main` avec `GetViewPoint()` en secours. Pour lire les clics, utilisez `CVRInput.InteractRight` (bouton gauche de la souris en mode bureau) et `CVRInput.GripRight` (bouton droit). Ne traitez les commandes que si `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Les informations de cette page ont été vérifiées avec la version actuelle du jeu (public-scripting 2026-11-28 (build 27001621)) et le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). Les scripts d’avatar utilisent le même éditeur de liens que les props, donc la colonne des appels réservés aux mondes s’applique aussi à eux. Presque aucun appel de la colonne des appels disponibles ne fonctionne sur un avatar. Dans cette version, le jeu ne donne pas de contexte de propriétaire aux scripts d’avatar, et tout membre soumis à un contrôle d’accès y lève une exception. Cela concerne tous les membres Unity sauf `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Du côté des API CVR et WASM, seules les méthodes de lecture CVR sans contrôle d’accès, `Networking` et `WasmUtils.GetOwnerContext` fonctionnent sur les avatars (voir le cas des avatars dans [Autorisations et contrôle d’accès](/wasm/permissions/)).

## Ce que signifie « sans effet »

`WasmScripting.BindingManager.BindProp` enregistre l’API exposée aux props. Avant le démarrage du module, `WasmScripting.WasmVM` fournit une implémentation vide pour chaque import absent de l’éditeur de liens des props. Le résultat est ramené à zéro et prend la forme de `0`, de `false`, d’un vecteur nul, d’une chaîne vide ou de la référence brute `0` pour un appel qui renvoie un objet. Le module invité assimile uniquement la référence `-1` à `null`. L’objet renvoyé par une implémentation vide passe donc le test contre `null`, puis échoue dès que vous l’utilisez. L’implémentation vide ne lève aucune exception et n’écrit rien dans le journal, d’où l’absence d’effet apparent quand un prop appelle une fonction réservée aux mondes.

Si un membre est exposé et que son contrôle d’accès refuse l’appel, votre script reçoit une exception `WasmAccessDeniedException`. L’hôte consigne alors l’erreur dans `Player.log` (voir [Erreurs de compilation et débogage](/wasm/errors-and-debugging/)).

## Appels disponibles dans les props

Dans ce tableau, les lectures regroupent les méthodes de lecture et les autres méthodes en lecture seule. Elles acceptent tout objet de la scène sauf les ressources de type prefab (portée `Self` ou `ExternalContent`). Les écritures regroupent les méthodes d’écriture et les autres méthodes qui modifient un objet. Elles acceptent uniquement les objets de votre propre prop (portée `Self`). Consultez les pages de la [Référence des types](/wasm/api/types/) pour voir le badge de chaque membre.

| Type | Disponible dans un prop | Réservé aux mondes (implémentation vide dans un prop) | Absent des liaisons |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Toutes les requêtes (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Pour `IgnoreCollision`, les deux colliders doivent appartenir à votre prop. Lecture de `gravity` et des autres paramètres | Modification de `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (absents du module du CCK, donc la compilation échoue) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Chaque lecture appelle l’hôte | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, toutes les méthodes de lecture, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` et les autres conversions. Écritures possibles uniquement sur une caméra de votre prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, tampons de commandes | `CVR.CVRCamera` (voir [Caméras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lectures sur tout objet de la scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Écritures sur les objets de votre prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructeurs | Valeurs et objets utilitaires (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, toutes les surcharges de `new Texture2D(...)`, `new PhysicMaterial(...)` (désormais absent de toutes les liaisons), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Une implémentation vide renvoie une référence `0`, distincte de null et sans objet réel derrière elle | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sur tout Animator de la scène. `SetFloat`, `SetBool`, `SetTrigger` sur les Animator de votre prop | | |
| `UnityEngine.Input` | | Tous les membres. Renvoient `0`, `false` ou une chaîne vide | |
| `CVR.CVRInput` | Toutes les lectures (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Consultez les restrictions sur la page [Commandes de CVR](/wasm/api/cvr-input/) | Les méthodes `Set*` modifient uniquement votre propre copie | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` et `SetOriginRotation` sont exposées mais lèvent `NotImplementedException` |
| `CVR.AvatarPoint` | Les dix méthodes de lecture (voir [Fonctions hôtes de CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` fonctionne uniquement sur le client du joueur qui a fait apparaître le prop | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Événements Unity | `Start`, `Update`, `FixedUpdate`, événements de déclenchement et de collision, `OnInputReady`, événements de joueurs et de props | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` et les autres événements `OnMouse*` ne sont jamais transmis (voir [Événements](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Tous les membres | |

Les surcharges qui prennent un rayon fonctionnent aussi. Vous pouvez utiliser `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` ou les surcharges qui prennent séparément une origine et une direction. `Ray` et `RaycastHit` sont des structures copiées en mémoire linéaire. Toutes les requêtes qui prennent `QueryTriggerInteraction` dans Unity le prennent aussi ici et le transmettent tel quel.

## Viser depuis la vue du joueur

Les props ont accès à `Camera.main`, qui renvoie la caméra principale du jeu, celle du joueur local. En mode bureau, le jeu utilise `Camera.main` pour diriger son propre pointeur (`ABI_RC.Core.InteractionSystem.ControllerRay`), et le vecteur avant de la caméra passe par le réticule. La caméra est extérieure à votre prop et sa portée est donc `ExternalContent`. Vous pouvez lire `transform.position` et `transform.forward`. Toute écriture sur la caméra lève une exception.

En secours, utilisez `LocalPlayer.PlayerObject.GetViewPoint()`. Cette méthode fournit un Transform placé au point de vue de l’avatar et rattaché à l’os de la tête. Son vecteur avant suit donc la rotation de cet os. La correspondance exacte entre l’inclinaison de la tête et celle de la caméra en mode bureau dépend de l’avatar et de la cinématique inverse (IK) et reste à confirmer. Sans avatar humanoïde, le point de vue se trouve à 1,6 m au-dessus de la racine du joueur, dans la direction avant de la racine, à l’horizontale. Si la visée doit suivre le réticule, utilisez `Camera.main`.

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

## Lire les clics en mode bureau et en VR

En mode bureau, les commandes par défaut associent le bouton gauche de la souris à Interact et le bouton droit à Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, avec les actions de `DesktopControls`). Ces commandes alimentent `CVRInput.InteractRight` et `CVRInput.GripRight`, ainsi que les bits `CVRButton.InteractRight` et `CVRButton.GripRight`. En VR, les mêmes champs proviennent de la gâchette et de la commande de préhension de la manette droite. `CVRInput` est écrit dans chaque VM, y compris celles des props, une fois par cycle de mise à jour des commandes.

Détectez vous-même les pressions en comparant l’état des commandes au cycle actuel et au précédent. Dans le module actuel du CCK, `WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux true à chaque changement. Ils ne permettent donc pas de distinguer une pression d’un relâchement (voir [Commandes de CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` n’a aucun indicateur pour signaler qu’un menu est ouvert ou que le joueur saisit du texte. Pour ignorer les clics destinés à un menu, ajoutez dans le prop un `CVRParameterStream` qui écrit `IsAnyMenuOpen`, `ChatBoxIsTyping` et `GrippedObjectRight` dans un Animator. Lisez ensuite ces valeurs depuis le script avec `Animator.GetFloat`. Le même flux peut écrire `TriggerRightValue` et `GripRightValue`. Le jeu lit ces valeurs dans les mêmes champs du gestionnaire de commandes que `CVRInput.InteractRight` et `CVRInput.GripRight`. Il reste à confirmer si le jeu remet déjà ces commandes à zéro lorsqu’un menu a le focus.

`UnityEngine.Input.GetMouseButton` est sans effet dans un prop. L’éditeur de liens des props n’expose aucun membre de `Input`, donc l’appel renvoie toujours `false`.

## Lancer un rayon depuis un prop

Cet exemple rassemble les étapes précédentes. Seule la copie du joueur qui a fait apparaître le prop traite les commandes. Le rayon suit la vue du joueur et le script vérifie chaque impact avant de parcourir la hiérarchie.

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

Le contrôle de portée couvre les cas particuliers. Dans la version actuelle du jeu, tous les objets encore présents dans la scène, y compris les joueurs et les objets du jeu marqués `ABI_INTERNAL_OBJECT`, reçoivent la portée `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). La lecture de leur Transform est donc autorisée. Une référence de portée `None` (une ressource de type prefab) est refusée à chaque lecture. Si le collider est détruit après l’impact, le prochain appel sur ce collider lève `WasmInvalidHandleException` et `GetScopeContext` renvoie `None`. Le contrôle coûte un appel à l’hôte et évite qu’un impact sur un objet inattendu interrompe le traitement des commandes. Les écritures exigent toujours la portée `Self`. Vérifiez ce bit avant de déplacer l’objet touché ou de changer son état d’activation.

L’énumération des portées du jeu déclare aussi `GameInternal` (valeur 4). Aucun code de la version actuelle du jeu ne l’attribue, et cette valeur n’a pas de nom dans la copie de l’énumération fournie par le module du CCK. Des créateurs de props signalent des erreurs d’accès en manipulant le Transform d’un joueur ou d’un objet du jeu touché par un rayon. La version actuelle du jeu ne produit pas cette erreur en lecture. Si vous la rencontrez, vérifiez si l’appel faisait une écriture ou si l’objet avait déjà été détruit.

## Logique réservée au propriétaire

Un script de prop s’exécute sur chaque client qui a chargé le prop. `WasmUtils.GetOwnerContext()` renvoie `CVRScriptOwnerContext.Self` sur le client du joueur qui a fait apparaître le prop et `Other` sur les autres clients. Lisez les commandes, déplacez le prop et envoyez les messages qui font autorité uniquement si le contexte vaut `Self`. L’appel à `Prop.Destroy()` est refusé aux clients dont le contexte vaut `Other`. La page [Autorisations et contrôle d’accès](/wasm/permissions/) détaille tous les contrôles.

## Synchroniser l’état avec les nouveaux arrivants

Le jeu synchronise les props indépendamment des échanges réseau des scripts, sans coût pour votre script. Le code ne permet pas de confirmer que le jeu répercute les déplacements de la racine lorsque seul votre script la déplace. Des créateurs indiquent que cela fonctionne si le prop exécute aussi un `CVRParameterStream` sur le client du joueur qui l’a fait apparaître. Vérifiez-le en instance avant de vous appuyer sur ce comportement.

Toute autre décision de votre script, comme une sélection, un score ou un ordre, reste locale tant que vous ne l’envoyez pas avec `Networking.SendMessage`. Chaque VM de prop dispose d’un débit soutenu de 8 Ko/s, d’un budget de 32 Ko pour les envois en rafale et d’une file d’attente de 256 Ko. L’hôte ne conserve aucun historique. Un client qui charge le prop plus tard ne reçoit aucun des messages déjà envoyés. Dans `Start`, faites demander l’état actuel par cette copie au joueur qui a fait apparaître le prop, comme dans l’exemple du [lanceur de dés](/wasm/examples/prop/dice-roller/). La page [Réseau](/wasm/networking/#props) détaille les budgets et les cas où des messages sont abandonnés sans avertissement.

## Pourquoi un appel reste sans effet ni erreur

Vérifiez les causes probables dans l’ordre.

1. L’appel est réservé aux mondes. L’éditeur de liens des props fournit donc une implémentation vide (`Input`, écriture de `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. L’événement n’est jamais transmis (`OnMouse*`).
3. La méthode d’écriture cible un objet extérieur à votre prop. Cet appel lève une exception. Vérifiez `Player.log`.
4. Le message a été abandonné faute de budget réseau (`Networking.WillMessageBeDropped` vous le signale à l’avance).
5. Le code s’exécute sur la copie d’un autre joueur, où le contrôle du propriétaire arrête le traitement.

Pour les problèmes de compilation, consultez la page [Dépannage](/wasm/troubleshooting/).

## Coût par image

Une VM de prop dispose de 2 à 50 ms par appel, tirées d’une réserve de calcul de 500 ms qui se recharge à raison de 50 ms par seconde (voir [Limites](/wasm/limits/)). Chaque membre Unity déclenche un appel à l’hôte, y compris chaque méthode de lecture de `RaycastHit`. Lisez donc `hit.point` une seule fois et placez le résultat dans une variable locale. `Physics.OverlapSphere`, `OverlapBox` et `OverlapCapsule` allouent un nouveau tableau à chaque appel. Comme ces tests de chevauchement n’ont pas de variante NonAlloc, exécutez-les à intervalles réguliers si possible et espacez les appels de plusieurs images. Si vous avez besoin de nombreux impacts par image, `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` et `CapsuleCastNonAlloc` sont exposées.

Gardez `Camera.main`, `LocalPlayer.PlayerObject` et le point de vue en cache, mais actualisez-les toutes les secondes ou toutes les deux secondes. La caméra principale peut changer lorsque le joueur passe du mode bureau à la VR ou inversement. La page [Performances](/wasm/performance/) détaille les coûts.

## Voir aussi

La page [Exemples de scripts pour les props](/wasm/examples/prop/) montre les pratiques à suivre et les pièges à éviter. La page [Liaisons disponibles](/wasm/api/bindings-surface/) permet de rechercher chaque membre. La page [Écriture de scripts assistée par IA](/wasm/ai-assisted-authoring/) fournit des consignes pour les assistants de programmation.
