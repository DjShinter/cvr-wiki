---
title: "StateMachineCallbackSender"
description: "Comportement d’état qui transmet l’entrée et la sortie d’un état de l’Animator à un CVR Interactable ou à un script Lua trouvé par un chemin relatif à l’Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender permet à un état de l’Animator de déclencher un traitement externe. À l’entrée ou à la sortie de l’état, il appelle `OnStateMachineEnter` ou `OnStateMachineExit` sur un objet récepteur situé sous l’Animator. Utilisez ce comportement pour lancer une action interactive ou du code Lua à un moment précis, par exemple lorsque l’ouverture d’une porte se termine ou qu’un état de temporisation prend fin.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Ignore l’appel sur les copies distantes d’un avatar et sur les props que le joueur local n’a pas fait apparaître. Voir [Règles de synchronisation](#sync-rules). |
| `receiverPath` | `string` | Vide | Chemin du GameObject de l’Animator au récepteur, résolu avec `Transform.Find`. |

L’Inspector affiche un champ d’objet à côté du chemin. Faites-y glisser l’objet récepteur pour que le CCK renseigne le chemin relatif. Comme ce chemin est relatif, il reste valable quelle que soit la manière dont le contrôleur est partagé entre les objets.

## Récepteurs [#receivers]

Un récepteur est un composant qui implémente `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Deux composants implémentent cette interface.

| Récepteur | Comportement |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Les actions dont le déclencheur est On State Machine Enter ou On State Machine Exit s’exécutent. State Tag filtre le tag de l’état. Laissez-le vide pour réagir à tous les états. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Le jeu appelle la fonction d’événement `OnStateMachineEnter(animator, stateInfo, layerIndex)` ou `OnStateMachineExit(...)` du script (voir [Événements Lua](/lua/api/events)). |

L’émetteur utilise le premier composant récepteur trouvé sur l’objet cible.

## Entrée et sortie d’état [#enter-and-exit]

L’émetteur recherche son récepteur une seule fois, au premier événement d’entrée ou de sortie de l’état. Si aucun composant situé à `receiverPath` n’implémente alors l’interface, l’émetteur n’envoie plus aucun appel pour cet Animator et ne relance pas la recherche. Assurez-vous que le récepteur existe avant la première exécution de l’état. Il peut être inactif. Ensuite, chaque entrée appelle `OnStateMachineEnter` et chaque sortie appelle `OnStateMachineExit` sur le même récepteur.

## Règles de synchronisation [#sync-rules]

L’émetteur transmet les appels séparément sur chaque client et n’envoie lui-même aucune donnée sur le réseau. La transmission dépend du type d’Animator (voir [Comportements d’état](/cck/state-behaviours/)) et du réglage Local Only.

| Animator | Local Only activé (par défaut) | Local Only désactivé |
| --- | --- | --- |
| Animator principal de l’avatar local | Transmis | Transmis |
| Animator principal d’un avatar distant | Ignoré | Transmis |
| Animator de prop, client du joueur qui l’a fait apparaître | Transmis | Transmis |
| Animator de prop, autres clients | Ignoré | Transmis |
| Animator de monde et Animator secondaires d’avatar | Transmis | Transmis |

Le récepteur doit synchroniser toute action que les autres joueurs doivent voir. Les actions de CVR Interactable sur un prop s’exécutent uniquement en local. Pour rendre un résultat visible à tous, pilotez une valeur synchronisée du prop. Les composants interactifs des mondes peuvent utiliser les types d’exécution réseau décrits dans la fiche CVR Interactable.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Prise en charge |
| --- | --- |
| Avatars | Oui, avec un script Lua comme récepteur. CVR Interactable est interdit sur les avatars et le jeu le retire. |
| Props | Oui, avec les deux types de récepteurs. Les actions interactives s’exécutent localement. |
| Mondes | Oui, avec les deux types de récepteurs. Local Only est sans effet sur les Animator des mondes. |
