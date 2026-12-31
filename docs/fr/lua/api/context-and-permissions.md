---
title: "Contexte et autorisations"
description: "Joueurs qui exécutent un script Lua dans ChilloutVR, accès en lecture et en écriture sur les avatars, les props et les mondes, et erreurs en cas d’appel interdit."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Chaque script Lua s’exécute dans le contenu avec lequel il a été envoyé. Le jeu vérifie trois critères à chaque appel : le type de contenu qui héberge le script (avatar, prop ou monde), le fait que le joueur local en soit propriétaire ou non, et l’appartenance de l’objet concerné au contenu du script. La lecture est autorisée presque partout. Les modifications sont pour l’essentiel limitées aux objets du contenu du script, et certains appels sont réservés au propriétaire. Un appel interdit déclenche une erreur qui arrête le script. Les règles de cette page permettent d’éviter ces erreurs.

## Joueurs qui exécutent le script [#which-players-run-your-script]

Lua ne dispose d’aucune communication réseau. Chaque joueur qui exécute un script en exécute donc sa propre copie sur son ordinateur. Les joueurs concernés dépendent du type de contenu et d’une option du composant `CVR Lua ClientBehaviour`.

| Contenu | Option activée (par défaut) | Option désactivée |
| --- | --- | --- |
| Avatar (« Run only for Avatar's Wearer ») | Seul le client du joueur qui porte l’avatar exécute le script. Sur les clients des autres joueurs, le script ne démarre jamais. | Chaque client qui charge l’avatar exécute sa propre copie. `IsWornByMe` vaut `true` uniquement sur le client du joueur qui porte l’avatar. |
| Prop (« Run only for Prop's Spawner ») | Seul le client du joueur qui a fait apparaître le prop exécute le script. Sur les autres clients, le composant est retiré au chargement du prop. | Chaque client qui charge le prop exécute sa propre copie. `IsSpawnedByMe` vaut `true` uniquement sur le client du joueur qui a fait apparaître le prop. |

Les scripts de monde ne disposent pas de cette option. Chaque joueur présent dans le monde exécute sa propre copie du script.

Laissez l’option activée sauf si le code doit réellement s’exécuter sur le client de chaque joueur qui voit le contenu, par exemple pour animer localement un élément que l’Animator de l’avatar ne peut pas animer. Le CCK affiche un avertissement à la désactivation de cette option sur un avatar.

Les joueurs peuvent aussi bloquer les scripts. Le filtre de contenu des paramètres du jeu propose un filtre Scripts pour les avatars et un autre pour les props. Par défaut, les deux autorisent uniquement les scripts des avatars portés ou des props apparus à l’initiative d’un ami. Les avatars et les props du joueur lui-même sont traités comme ceux d’un ami. Lorsqu’un joueur force l’affichage d’un avatar depuis la modération personnelle (Force Show sous Avatar Visibility dans la liste des joueurs du menu rapide), les scripts de cet avatar s’exécutent même si le filtre devrait les bloquer. Forcer l’affichage d’un prop n’a pas cet effet. Les scripts de monde ne sont pas concernés par ces filtres. La page [Filtrage du contenu](/cck/content-filtering#filter-settings) présente les valeurs des filtres.

Lorsqu’un script est bloqué, aucun message ne s’affiche pour le joueur et le script ne démarre tout simplement pas. Les scripts ne s’exécutent par ailleurs que sur les branches Steam à activer volontairement, public-scripting et public-nightly. La branche public par défaut retire les composants Lua de tous les contenus. Concevez les avatars et les props de façon à ce que leur apparence et leur fonctionnement restent acceptables même en l’absence d’exécution du script.

Même si Lua ne peut pas envoyer de messages entre joueurs, il est possible de leur montrer le même résultat. Laissez l’option d’exécution activée pour que seule la copie du propriétaire prenne les décisions, puis faites-lui modifier ce que le jeu synchronise déjà. Sur un prop, le déplacement de la racine (l’objet portant le composant `CVR Spawnable`) ou d’un enfant configuré pour la synchronisation secondaire est répercuté chez tous les joueurs. Un appel à `SetValue(index, value)` sur le composant `CVR Spawnable` du prop modifie l’une de ses valeurs synchronisées (l’indice `0` correspond à la première valeur dans l’Inspector, et il faut charger le module `CVR.CCK` avant de rechercher le composant). Le paramètre de l’Animator piloté par cette valeur change alors chez tous les joueurs. Sur un avatar, un appel à `SetParameter` sur l’avatar du joueur qui le porte modifie un paramètre synchronisé chez tous les joueurs, comme le fait le menu ([AvatarAPI](./avatar-api#animator-parameters)).

## Lecture et modification des objets [#reading-and-changing-objects]

Un script peut lire presque tout ce à quoi il a accès, notamment l’avatar d’un autre joueur, un prop qu’un autre joueur a fait apparaître, les objets du monde et les impacts d’un lancer de rayon. Hormis les quelques méthodes citées après le tableau, les modifications sont limitées aux objets qui appartiennent au contenu du script.

| Contenu qui héberge le script | Objets modifiables |
| --- | --- |
| Un avatar | Tout ce qui se trouve sous la racine de l’avatar. |
| Un prop | Tout ce qui se trouve sous la racine du prop (l’objet portant le composant `CVR Spawnable`). |
| Un monde | Les objets de la scène du monde. |

Chaque accesseur en écriture d’une propriété sur un objet extérieur au contenu du script déclenche une erreur. Il en va de même pour la plupart des méthodes qui modifient un objet, notamment `SetActive`, les méthodes de `Transform` et les méthodes d’écriture de `Animator`. Certaines méthodes ne vérifient pas cette condition et fonctionnent sur n’importe quel objet accessible au script. C’est le cas de `Rigidbody.AddForce` et des autres méthodes d’application de force, de `AudioSource.Play` et `Stop`, de `SkinnedMeshRenderer.SetBlendShapeWeight`, de `SetText` sur les textes TextMeshPro, de `SetParameter` sur n’importe quel avatar ([AvatarAPI](./avatar-api#animator-parameters)), de `CVRSpawnable.SetValue`, de la plupart des méthodes de `CVRPickupObject`, de `CVRAttachment.DeAttach` et de `CallGlobalFunction`, `Crash` et `Destroy` sur le composant `CVR Lua ClientBehaviour` d’un autre script ([Composant de script Lua](./lua-behaviour)). Les scripts d’autres contenus peuvent aussi appeler ces méthodes sur les objets du contenu concerné. Concevez donc ce dernier de façon à ce qu’il continue de fonctionner dans ce cas. Les objets créés par le code avec `UnityEngine.GameObject("name")` sont retirés en même temps que le contenu du script. Comme ils se trouvent à la racine de la scène, en dehors de la hiérarchie du contenu, ils sont eux aussi considérés comme des objets externes par les scripts d’avatar et de prop.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

La même règle s’applique aux [objets liés (Bound Objects)](./globals#bound-objects). Une entrée qui désigne un objet situé en dehors du contenu du script est reçue sous la forme `nil` et le journal du script en indique la raison. Seuls les scripts de monde peuvent lier des prefabs.

## Appels réservés au propriétaire [#calls-that-need-the-owner]

Le propriétaire d’un avatar est le joueur qui le porte, et celui d’un prop est le joueur qui l’a fait apparaître. Les scripts de monde sont toujours considérés comme exécutés par le propriétaire. Tant que l’option d’exécution est activée, seul le propriétaire exécute le script. Ces restrictions entrent donc en jeu à la désactivation de l’option.

| Appel | Joueur autorisé à l’effectuer |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Le propriétaire. Voir [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` et les autres réglages de poids `SetBodyControl*` | Le propriétaire. |
| `Storage.Private`, ainsi que `Set*` et `Clear()` sur les deux espaces de stockage | Le propriétaire. Tous les joueurs peuvent lire `Storage.Public`. Voir [Storage](./storage). |

Les appels liés aux déplacements comme `TeleportPlayerTo`, `AddForce` et `SetPosition` ne sont pas réservés au propriétaire. Le jeu les applique uniquement si le réglage de déplacement du joueur concerné et le monde l’autorisent. La section [Conditions d’accès](./player-api#who-can-call-what) détaille ces règles.

## Appels réservés à un type de contenu [#calls-that-only-work-on-one-content-type]

La majeure partie de l’API fonctionne aussi bien dans les scripts d’avatar que dans ceux de prop ou de monde. Certains membres font exception.

| Réservé aux | Membres |
| --- | --- |
| Scripts de monde | Création de maillages (`UnityEngine.Mesh()` ou `UnityEngine.NewMesh()`) et tous les membres de `Mesh` et `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` et `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, le composant CCK `CVRVideoPlayer` et ses listes de lecture, `CVRVariableBuffer` et la façade `RCC`. |
| Scripts d’avatar | `AvatarAPI.CurrentAvatar` et `UnityEngine.AudioRenderer` (uniquement pour le joueur qui porte l’avatar). |

Un appel à l’un de ces membres depuis un type de contenu interdit déclenche une erreur qui nomme le type de contenu, par exemple `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Erreurs d’accès [#when-a-call-is-denied]

Lorsqu’un appel est refusé, Lua déclenche une erreur dont le message indique quel contrôle a échoué.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

L’erreur interrompt l’événement à l’origine de l’appel et arrête définitivement le script. Le jeu la consigne dans le journal sous la forme `Script Runtime Exception (Deferred): ...`, suivie du message et de la ligne de code, puis désactive le composant. Le script reste arrêté jusqu’au prochain chargement du contenu. Il ne peut pas intercepter les erreurs, car `pcall` et `xpcall` ne sont pas disponibles. Vérifiez donc les conditions d’accès avant tout appel. Juste avant l’erreur, le jeu écrit aussi dans le journal une ligne qui commence par `<CVRLuaContext` et indique le type de contenu et le propriétaire avec lesquels le script s’exécutait.

| Indication dans le message | Signification | Correction |
| --- | --- | --- |
| `AVATAR`, `PROP` ou `WORLD object context` | Le membre ne fonctionne pas dans ce type de contenu. | Consultez le tableau précédent ou déplacez le code dans un contenu du type approprié. Si le script est réutilisé dans plusieurs types de contenu, vérifiez d’abord `RunningInAvatar`, `RunningInProp` ou `RunningInWorld`. |
| `OTHER owner context` | Le joueur de ce client ne porte pas l’avatar et n’a pas fait apparaître le prop concerné. | Quittez la fonction avant l’appel sauf si `IsWornByMe` ou `IsSpawnedByMe` vaut vrai, ou laissez l’option d’exécution activée. |
| `EXTERNAL_CONTENT scope context` | L’objet appartient à un autre avatar, à un autre prop ou au monde. | Limitez l’accès à la lecture. Modifiez les objets du contenu du script. |
| `INTERNAL scope context` | L’objet appartient au jeu lui-même, par exemple le rig du joueur ou les menus. | Passez par les API du jeu (`PlayerAPI`, `AvatarAPI`) pour accéder à ces éléments. |
| `NONE scope context` | L’objet est une ressource de prefab, en dehors de la scène. | Lua ne permet ni de lire ni de modifier une ressource de prefab. Tout accès à un membre de celle-ci déclenche cette erreur. Un script de monde peut lier un prefab et le passer à `GameObject.Instantiate`, puis travailler sur la copie. |

## Contrôles préalables dans le code réutilisé [#guarding-shared-code]

Un script susceptible de s’exécuter sur les clients des joueurs qui voient le contenu, ou réutilisé dans plusieurs types de contenu, doit vérifier le contexte avant d’appeler les membres réservés au propriétaire ou à un type de contenu.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Le chargement de `UnityEngine` permet au jeu de transmettre le collider à `OnTriggerEnter` ([Événements](./events#how-the-game-finds-your-functions)). Le contrôle du calque empêche les colliders des autres joueurs et les props de faire réapparaître le joueur local.

Gardez à l’esprit que ces vérifications s’exécutent sur l’ordinateur de chaque joueur. Elles déterminent le comportement du script sur ce client, indépendamment des actions que les joueurs sont autorisés à effectuer dans l’instance. La page [Sécurité](../security) en explique les conséquences pour les fonctionnalités qui en dépendent.

## Références complémentaires [#related]

La page [Variables globales](./globals) recense les indicateurs de contexte, la page [Événements](./events) les fonctions appelées par le jeu, et le [Catalogue des liaisons](./bindings) les types accessibles depuis Lua. Les scripts WASM utilisent un modèle comparable, décrit sur la page [Autorisations](/wasm/permissions) consacrée à WASM.
