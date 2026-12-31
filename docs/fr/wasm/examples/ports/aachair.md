---
title: Portage d’AAChair
description: Portage d’AAChair de Kamishiro (VRChat Udon) vers CVR WASM, dans lequel les sièges du CCK remplacent les stations et le réglage de l’assise dépend de la taille de l’avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair est une chaise de VRChat dont l’assise s’ajuste à la taille de l’avatar à partir de la position des os des jambes (pied, bas de la jambe et cuisse). CVR WASM ne fournit ni API de station ni accès aux os des avatars distants. Le portage utilise donc une action Sit At Position du composant CVR Interactable, dont les événements de siège appellent le script. Le calcul à partir des os cède la place à un décalage linéaire calculé à partir de la taille du joueur local, obtenue avec `Player.GetCurrentHeight()`.

## Fonctionnement dans VRChat [#what-the-original-does]

1. Le joueur clique sur la chaise. `Interact()` déclenche alors `UseAttachedStation()`.
2. `OnStationEntered` prend la propriété de l’objet, diffuse le message « disable collider » et active un paramètre booléen de l’`Animator`.
3. À chaque `LateUpdate` tant que le joueur est assis, le script calcule le minimum de `y` sur quatre os du bas des jambes et le minimum de `z` sur quatre os des pieds. Il en déduit le décalage de l’assise et règle le point d’entrée de la station.
4. `[UdonSynced]` transmet le décalage aux clients distants pour qu’ils affichent la même position de l’assise.

## Adaptations du portage [#port-strategy]

| Original | Portage |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Action Sit At Position du composant CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (valeur scalaire uniquement) |
| Ajustement à partir de chaque os | Relation linéaire : `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → nouvelle synchronisation | Même nom d’événement en WASM (méthode ordinaire) |

## Configuration du siège [#wiring]

1. Placez `AutoAdjustSeat` à la racine de la chaise.
2. Ajoutez un collider et un composant `CVR Interactable` à la chaise. Configurez un déclencheur On Interact Down avec une action Sit At Position. Dans le champ Sitting Location de l’action, indiquez l’enfant `enterPoint`, puis reliez l’événement On Enter Seat à `AutoAdjustSeat.OnSitClicked` et On Exit Seat à `OnStandClicked`. Le siège suit son Sitting Location, de sorte que le joueur assis se déplace avec `enterPoint` lorsque le script déplace celui-ci. Les deux événements se déclenchent uniquement sur le client du joueur qui s’assoit ou se lève. Ce client calcule donc le décalage et le diffuse.
3. Assignez l’`Animator` et le Transform `enterPoint` (l’enfant défini comme Sitting Location).
4. Réglez `referenceHeight` sur la taille idéale d’un avatar assis. `verticalGain` détermine de combien le siège descend pour les petits avatars.

## Essai en jeu [#test-it]

Le script de la chaise est destiné aux mondes. Envoyez le monde et rejoignez-le avec deux clients, car la position de l’assise est transmise à tous.

1. Asseyez-vous sur la chaise avec le premier client. L’assise monte ou descend selon la taille de l’avatar et le second client affiche la même position.
2. Levez-vous. L’assise revient à sa position de repos sur les deux clients.
3. Faites rejoindre l’instance à un autre client pendant qu’un joueur est assis. Le nouvel arrivant reçoit la position actuelle de l’assise du joueur qui fait autorité.

## Code source [#source]

Le script est disponible sous [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Le joueur qui fait autorité diffuse à nouveau l’état du siège dans `OnPlayerJoined`, afin que les nouveaux arrivants voient le même état. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Chaque client désigne donc lui-même le joueur qui fait autorité en choisissant celui dont l’identifiant réseau est le plus petit parmi les joueurs de `Player.GetAllPlayers()`. Tous les clients choisissent ainsi le même joueur.
