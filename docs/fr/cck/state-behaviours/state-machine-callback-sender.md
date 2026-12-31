---
title: "StateMachineCallbackSender"
description: "Comportement d’état qui transmet les événements d’entrée et de sortie de l’Animator à un CVR Interactable ou à un script Lua repéré par un chemin relatif à l’Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender permet à un état de l’Animator de déclencher un traitement en dehors de l’Animator. À l’entrée ou à la sortie de l’état, il notifie un récepteur situé dans la hiérarchie de l’Animator, un composant [CVR Interactable](/cck/components/cvr-interactable) ou un script Lua. Utilisez ce comportement pour exécuter des actions du composant interactif ou du code Lua à un moment précis d’une animation, par exemple à la fin de l’ouverture d’une porte ou d’un état de temporisation.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Ignore la fonction de rappel sur les copies distantes d’un avatar et les props apparus à l’initiative d’un autre joueur. Voir les [règles de synchronisation](#sync-rules). |
| `receiverPath` | `string` | Vide | Chemin entre le GameObject de l’Animator et le récepteur, résolu par `Transform.Find`. |

Un champ d’objet figure à côté du chemin dans l’Inspector. Faites-y glisser le récepteur pour que le CCK renseigne son chemin relatif. Ce chemin reste utilisable indépendamment de la manière dont le contrôleur d’animation est partagé entre les objets.

## Récepteurs [#receivers]

Le récepteur doit être l’un des deux composants du CCK ci-dessous. Le jeu retire tout `MonoBehaviour` personnalisé au chargement du contenu, et les scripts WASM ne reçoivent aucun événement de machine à états dans la version avec scripts. Pour réagir à un état depuis un script de monde ou de prop, vérifiez cet état dans `Update` avec `Animator.GetCurrentAnimatorStateInfo` ou utilisez un [Animator Driver](/cck/state-behaviours/animator-driver) pour définir un paramètre que le script lit avec `GetBool` ou `GetFloat`.

| Récepteur | Comportement |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Les actions associées aux déclencheurs On State Machine Enter ou On State Machine Exit s’exécutent. Le champ State Tag de l’action filtre les états selon leur tag. Laissez ce champ vide pour réagir à n’importe quel état. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Le jeu appelle la fonction d’événement `OnStateMachineEnter(animator, stateInfo, layerIndex)` ou `OnStateMachineExit(...)` du script. Voir les [événements Lua](/lua/api/events). |

L’émetteur utilise le premier composant récepteur rencontré sur l’objet cible.

## Entrée et sortie d’état [#enter-and-exit]

L’émetteur recherche son récepteur une seule fois, à la première entrée ou sortie de l’état. Si aucun CVR Interactable ou CVR Lua Client Behaviour n’est présent à l’emplacement indiqué par `receiverPath` à cet instant, l’émetteur reste ensuite sans effet pour cet Animator et ne renouvelle pas la recherche. Assurez-vous que le récepteur existe avant la première exécution de l’état, même s’il est inactif. Par la suite, chaque événement d’entrée ou de sortie est transmis au même récepteur.

## Règles de synchronisation [#sync-rules]

L’émetteur transmet les appels sur chaque client indépendamment et ne communique lui-même aucune donnée sur le réseau. La transmission dépend du type d’Animator (voir [Comportements d’état](/cck/state-behaviours/)) et de l’option Local Only.

| Animator | Local Only activé (par défaut) | Local Only désactivé |
| --- | --- | --- |
| Animator principal de l’avatar local | Transmis | Transmis |
| Animator principal de l’avatar d’un autre joueur | Ignoré | Transmis |
| Animator de prop, client du joueur qui l’a fait apparaître | Transmis | Transmis |
| Animator de prop, tous les autres clients | Ignoré | Transmis |
| Animator de monde et Animator secondaires des avatars | Transmis | Transmis |

Il revient au récepteur de synchroniser sur le réseau tout effet destiné aux autres joueurs. Sur un prop, les actions du composant interactif sont toujours exécutées localement. Pour que le résultat soit visible par tous, faites agir le prop sur une valeur synchronisée. Les composants interactifs des mondes disposent des types d’exécution réseau répertoriés sur la page CVR Interactable.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Prise en charge |
| --- | --- |
| Avatars | Oui, avec un script Lua comme récepteur. Le jeu retire les composants CVR Interactable, qui ne sont pas autorisés sur les avatars. |
| Props | Oui, avec l’un ou l’autre récepteur. Les actions du composant interactif s’exécutent localement. |
| Mondes | Oui, avec l’un ou l’autre récepteur. Local Only reste sans effet sur les Animator de monde. |
