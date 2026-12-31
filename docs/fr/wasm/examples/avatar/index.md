---
title: Exemples dans le contexte d’un avatar
description: "Possibilités et limites d’un script WASM sur un avatar dans la version actuelle du jeu, et solutions de remplacement."
tags: [wasm, examples, avatar]
sourceHash: "59af78422ee4"
---

Un script d’avatar s’exécute sur chaque client qui charge l’avatar et autorise ses scripts, y compris celui du joueur qui le porte. Par défaut, le filtre de contenu Scripts d’un joueur autorise l’exécution uniquement sur son propre avatar et celui de ses amis, sauf s’il force l’affichage de l’avatar (voir [Clients qui exécutent le code](/wasm/runtime-lifecycle#who-runs-your-code)). Dans la version actuelle du jeu, les possibilités des scripts d’avatar sont très limitées : presque tous les appels qui accèdent à un objet Unity échouent, même pour les objets enfants de l’avatar. Consultez la rubrique suivante avant de créer du contenu scripté sur un avatar, car un prop fixé à l’avatar convient généralement mieux pour héberger le script.

## Appels disponibles sur un avatar actuellement [#what-runs-on-an-avatar-today]

Dans la version actuelle du jeu (public-scripting 27800895), le jeu considère qu’un script d’avatar n’a aucun propriétaire et que tous les objets appartiennent à un contenu tiers, même les propres enfants de l’avatar. Par conséquent, tout appel qui lit ou modifie un objet Unity lève une exception. Cela concerne `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` et presque tous les autres membres Unity, ainsi que des appels CVR tels que `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` et les méthodes d’écriture de `LocalPlayer.CharacterController`. Le message d’exception indique le membre concerné et la raison du refus, par exemple `requires Any owner context, this script runs as None.` pour une lecture ou `requires Self scope, the target object is ExternalContent.` pour une écriture. Le même texte figure dans le journal du jeu.

Les appels suivants restent utilisables.

| Appels disponibles sur un avatar | Remarques |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Écriture dans le journal du jeu. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` et les autres méthodes de lecture de `Player`, `Avatar`, `AvatarPoint`, `Prop` et `Portal` | Y compris `Player.GetAllPlayers`, `GetRemotePlayers` et `GetNetworkId`. Exceptions : `GetUsername` et `GetUserId`. |
| `LocalPlayer.PlayerObject` et les méthodes de lecture de `LocalPlayer.CharacterController` | Les méthodes d’écriture lèvent une exception. |
| Lecture de `CVRInput` | Toujours les commandes du joueur local sur ce client. |
| `Networking.SendMessage` et `Networking.OnReceiveMessage` | Fonctionnent sous réserve de la limite décrite ci-dessous. |
| `WasmUtils.GetObjectContext()` | Renvoie `Avatar`. Ce contexte est fixé lors de la compilation du script par le CCK. |
| `WasmUtils.GetOwnerContext()` | Renvoie `None` sur tous les clients, ce qui empêche de distinguer le joueur qui porte l’avatar des autres joueurs. |

Pour identifier le joueur qui porte l’avatar, comparez `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`. Les deux appels fonctionnent sur un avatar.

Les possibilités de communication sur le réseau restent très limitées. La copie de l’avatar sur le client du joueur qui le porte et les copies sur les autres clients ne se reconnaissent pas comme un même objet. Les messages envoyés depuis la copie du joueur qui porte l’avatar n’atteignent donc jamais les autres copies, et les messages destinés à sa copie n’arrivent pas non plus. En revanche, les copies présentes sur les clients de deux autres joueurs peuvent communiquer entre elles. La rubrique [Échanges réseau](/wasm/networking/#batching-and-flushing) explique comment les copies sont mises en correspondance.

Chaque page de la [référence des types](/wasm/api/types/) indique les membres utilisables sur les avatars. Testez les scripts d’avatar dans le jeu lui-même, en complément des essais dans l’éditeur.

## Fonctionnement prévu des scripts d’avatar [#what-avatar-scripts-are-meant-to-do]

Le module du CCK prévoit des scripts d’avatar qui distinguent le joueur qui porte l’avatar (`Self`) des autres joueurs (`Other`) et modifient les objets de leur propre avatar. La version actuelle du jeu ne fournit pas encore ce contexte aux scripts d’avatar. Prévoyez donc un prop pour les fonctionnalités visibles ou synchronisées sur le réseau, et limitez les scripts d’avatar aux appels du tableau précédent.

## Limites des scripts d’avatar [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` et `World` sont réservés aux mondes. Sur un avatar, les appels compilent mais restent sans effet et renvoient des valeurs par défaut. `OnWorldPermissionsChanged` ne se déclenche jamais sur les copies d’un avatar présentes sur les clients des autres joueurs. Dans la version actuelle du jeu, la copie du joueur qui porte l’avatar reçoit bien les choix effectués pour le monde, mais elle ne peut toujours demander aucune autorisation ni utiliser `FileStorage` (voir [Autorisations de monde](/wasm/world-permissions/#props-and-avatars)). La création d’objets (`Instantiate`, `AddComponent`, `new GameObject()` et autres) et les types Unity réservés aux mondes, par exemple `Graphics`, `ComputeShader` et `Input`, se comportent de la même façon. Tous les autres accès aux objets Unity lèvent une exception, comme décrit plus haut. Limitez donc les scripts d’avatar aux appels du tableau.

Il n’existe aucune API de stockage pour les avatars, de sorte que l’état n’est conservé que tant que l’avatar est chargé. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` et `OnGUI` ne sont jamais appelés sur aucun script (voir les [événements](/wasm/events/) disponibles).

## Solutions de contournement [#working-with-these-limits]

De simples bascules ne nécessitent aucun script. La rubrique Advanced Settings de l’avatar permet d’afficher ou de masquer les objets et le jeu synchronise leur état pour tous les joueurs.

Pour toute fonctionnalité visible ou synchronisée sur le réseau, un prop fixé à l’avatar avec un composant `CVR Attachment` convient mieux. Dans un prop, `SetActive` fonctionne sur ses propres enfants sur chaque client qui exécute le script, `WasmUtils.GetOwnerContext()` permet d’identifier le joueur qui l’a fait apparaître et les messages atteignent toutes les copies du script. L’exemple de [bascule des accessoires](/wasm/examples/avatar/accessory-toggle/) illustre cette technique.

Si un script reste sur l’avatar, il s’exécute sur tous les clients qui l’autorisent. Réservez les actions qui doivent se produire une seule fois au client du joueur qui porte l’avatar, identifié par la comparaison indiquée plus haut. Exploitez `CVRInput` uniquement sur ce client, car sur les autres clients il contient les commandes de leurs joueurs respectifs.

## Essai en jeu [#test-it]

Envoyez l’avatar (ou utilisez Build & Test dans le CCK, qui le charge uniquement sur le client local), portez-le et ouvrez le journal du jeu comme indiqué dans [Journaux du jeu](/logs/). Chaque appel qui échoue y laisse une ligne d’exception. Pour vérifier ce que reçoivent les autres joueurs, rejoignez une instance avec un second client, car le script s’exécute séparément sur chacun. Le client d’un ami permet d’observer une copie distante du script. Celui d’un joueur qui ne figure pas parmi les amis permet de vérifier ce qui se passe pour la majorité des autres joueurs : avec le filtre Scripts par défaut, aucune copie du script ne s’exécute.

## Exemple de la rubrique [#example-in-this-section]

La [bascule des accessoires](/wasm/examples/avatar/accessory-toggle/) montre comment afficher ou masquer des accessoires dans la version actuelle du jeu, avec une bascule sans script dans Advanced Settings ou un prop scripté fixé à l’avatar qui synchronise les clients autorisant son script.

## Documentation connexe [#related]

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès, [Échanges réseau](/wasm/networking/) la communication avec les autres clients et [CVR Input](/wasm/api/cvr-input/) les règles de lecture et d’écriture des commandes.
