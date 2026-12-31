---
title: Exemples
description: Six exemples WASM de difficulté progressive, de la journalisation à la synchronisation d’un état sur le réseau, avec des séries pour les avatars, les props et les mondes ainsi que des portages UdonSharp.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Ces six scripts complets présentent les usages courants de WASM dans ChilloutVR, de la simple écriture dans le journal à la gestion d’un état partagé entre tous les joueurs d’une instance. Ils s’accompagnent de séries consacrées aux avatars, aux props et aux mondes, ainsi que de [portages UdonSharp](/wasm/examples/ports/) pour les créateurs qui viennent de VRChat. Tous les exemples ciblent le CCK 4.0.3-Preview.2-WASM et ont été vérifiés avec le build public-scripting 27800895 du jeu.

## Utilisation d’un exemple [#how-to-use-an-example]

1. Importez le CCK avec le paquet `CVR.CCK.Wasm` dans le projet Unity.
2. Copiez le script de l’exemple dans le dossier `Assets/` du projet. Chaque script est également disponible sous `/assets/examples/` et peut être téléchargé depuis le lien figurant sur sa page.
3. Ajoutez le composant à un GameObject du monde, du prop ou de l’avatar, conformément à la configuration de la scène décrite sur la page.
4. Renseignez les champs dans l’Inspector (libellés, boutons, Transform, tableaux de points de passage) et reliez les éventuels boutons aux méthodes du script.
5. Compilez avec le CCK et testez le contenu en jeu en suivant les indications de la rubrique d’essai.

Ces exemples fonctionnent sans composant `CCK Wasm Project Descriptor`. Lors de la compilation, le CCK regroupe dans un même module tous les `WasmBehaviour` qu’il trouve sur le contenu. Ajoutez ce descripteur à la racine du contenu uniquement pour compiler des fichiers de script supplémentaires, définir des symboles de compilation du projet ou activer Enable Debugging ou Enable Reflection.

## Progression des exemples [#the-examples]

Chaque exemple introduit des notions supplémentaires par rapport au précédent. Pour découvrir l’écriture de scripts WASM, il est donc préférable de les suivre dans l’ordre.

| N° | Exemple | Type de contenu | Notions abordées |
| --- | --- | --- | --- |
| 01 | [Bonjour le monde](/wasm/examples/01-hello-world/) | monde, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Compteur de clics](/wasm/examples/02-click-counter/) | monde | Appel de méthodes du script depuis un bouton d’interface, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animation périodique](/wasm/examples/03-timed-animator/) | monde, prop | Animation de Transform pilotée par `Update`, méthodes appelables depuis des boutons, modification des objets du contenu propre au script |
| 04 | [Course sur plusieurs tours](/wasm/examples/04-racing-system/) | monde | Deux scripts qui coopèrent, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validation des tours, affichage tête haute |
| 05 | [Bloc-notes avec stockage de fichiers](/wasm/examples/05-file-storage-notepad/) | monde | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, poursuite de l’exécution en cas de refus du joueur |
| 06 | [Compteur synchronisé sur le réseau](/wasm/examples/06-networked-counter/) | monde | `Networking.SendMessage` et `OnReceiveMessage`, `BufferWriter` et `BufferReader`, choix du joueur qui fait autorité selon l’identifiant réseau le plus petit, transfert d’autorité dans `OnPlayerJoined` et `OnPlayerLeft` |

## Séries par type de contenu [#context-packs]

Ces séries regroupent des scripts plus courts selon le type de contenu sur lequel ils s’exécutent : [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) et [monde](/wasm/examples/world/).

## Portages UdonSharp [#udonsharp-ports]

Pour migrer un projet depuis VRChat, l’[index des portages](/wasm/examples/ports/) présente cinq paquets de la communauté (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) et [six extraits de la documentation de VRChat](/wasm/examples/ports/snippets/) adaptés à CVR WASM, avec des précisions sur les fonctionnalités transposables et leurs limites.

## Prérequis de compilation [#before-you-build]

Lors de la première compilation sur une machine, les outils nécessaires sont téléchargés dans `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, ce qui prend un certain temps. Les compilations suivantes réutilisent ces outils.

Les appels disponibles dépendent du type de contenu sur lequel s’exécute le script. Les scripts de monde bénéficient de l’accès le plus large. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, la création d’objets (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) et les types Unity comme `Graphics`, `ComputeShader` et `Input`, sont réservés aux mondes. Dans un prop ou un avatar, ces appels compilent, mais restent sans effet et renvoient des valeurs par défaut, ce qui peut masquer un bug. Dans la version actuelle du jeu, les avatars sont soumis à des restrictions bien plus importantes, détaillées dans les [exemples dans le contexte d’un avatar](/wasm/examples/avatar/).

Les écritures ne sont possibles que sur les objets du contenu propre au script. Un script de monde peut modifier les objets de la scène du monde, et un script de prop les objets situés sous son propre prop. Toute autre modification lève une exception qui précise la cause du refus. La page [Autorisations](/wasm/permissions/) détaille ces règles.

## Essais en jeu [#testing]

Dans le panneau de compilation du CCK, Build & Test compile un monde ou un avatar et l’ouvre dans ChilloutVR sur la machine locale, en lançant le jeu si nécessaire. C’est la méthode la plus rapide pour vérifier la plupart des exemples. Les props font exception. Dans la version actuelle du jeu, Build & Test ne les fait pas apparaître (ChilloutVR affiche « Loading local test prop », puis rien n’apparaît). Envoyez donc le prop et faites-le apparaître en jeu. Les exemples synchronisés sur le réseau nécessitent un second client dans la même instance (un autre joueur ou un second compte). Envoyez-les et rejoignez la même instance depuis les deux clients. Dans le cas d’un prop, le second joueur doit être ami avec celui qui l’a fait apparaître ou régler le filtre Scripts des props sur Show pour que son client exécute le script. Les messages de `Debug.Log` et les exceptions de script figurent dans le journal du jeu, dont l’emplacement est indiqué sur la page [Journaux du jeu](/logs/).

## Documentation connexe [#related]

La page [Écriture de scripts](/wasm/authoring/) présente la procédure de création, [Événements](/wasm/events/) répertorie les noms des méthodes qu’un script peut définir et [Référence de l’API](/wasm/api/) indique où trouver les types utilisés dans chaque exemple.
