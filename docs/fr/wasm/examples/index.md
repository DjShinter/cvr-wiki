---
title: Exemples
description: Six exemples pour passer de la journalisation à la synchronisation d’un état sur le réseau en WASM, avec des séries pour les avatars, les props et les mondes, ainsi que des portages UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Ces six scripts autonomes illustrent les usages courants de WASM dans ChilloutVR, de l’écriture dans le journal à la synchronisation d’un état sur le réseau. Ils s’accompagnent de séries consacrées aux avatars, aux props et aux mondes, ainsi que de [portages UdonSharp](/wasm/examples/ports/) pour les créateurs qui viennent de VRChat. Tous les exemples sont prévus pour le CCK 4.0.3-Preview.2-WASM.

## Installation et compilation des exemples [#how-to-use]

1. Dans le projet Unity qui contient le package `CVR.CCK.Wasm`, ajoutez un `CCKWasmProjectDescriptor` au GameObject racine du contenu, qu’il s’agisse d’un monde ou d’un prop.
2. Copiez le fichier `.cs` de l’exemple dans le dossier `Assets/` du projet.
3. Ajoutez le composant à un GameObject qui fait partie de ce contenu ou inscrivez le script dans la liste `includedScripts` du descripteur.
4. Dans l’Inspector, assignez les références sérialisées (texte TMP, boutons, Transform et tableau des points de passage).
5. Lancez la compilation depuis le CCK, qui regroupe tous les scripts inclus dans un seul module pour ce contenu et établit les liaisons à l’exécution.

## Progression des exemples [#the-examples]

Pour découvrir l’écriture de scripts WASM, suivez les exemples dans l’ordre, car chacun reprend le précédent et introduit quelques notions supplémentaires.

| Nº | Exemple | Contexte | Notions abordées |
| --- | --- | --- | --- |
| 01 | [Bonjour le monde](/wasm/examples/01-hello-world/) | monde, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Compteur de clics](/wasm/examples/02-click-counter/) | monde | Redirection de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animation périodique](/wasm/examples/03-timed-animator/) | monde, prop | Animation d’un Transform dans `Update`, méthodes de contrôle en jeu, écritures dans la portée `Self` |
| 04 | [Course sur plusieurs tours](/wasm/examples/04-racing-system/) | monde | Configuration à plusieurs scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validation des tours, HUD |
| 05 | [Bloc-notes avec stockage de fichiers](/wasm/examples/05-file-storage-notepad/) | monde | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fonctionnement en mode dégradé |
| 06 | [Compteur synchronisé sur le réseau](/wasm/examples/06-networked-counter/) | monde | `Networking.SendMessage` et `OnReceiveMessage`, `BufferWriter` et `BufferReader`, autorité confiée au joueur dont l’identifiant réseau est le plus bas, synchronisation à l’arrivée avec `OnPlayerJoined` et transfert d’autorité au départ avec `OnPlayerLeft` |

## Séries par type de contenu [#context-packs]

Les séries consacrées aux [avatars](/wasm/examples/avatar/), aux [props](/wasm/examples/prop/) et aux [mondes](/wasm/examples/world/) regroupent des scripts plus courts selon le type de contenu dans lequel ils s’exécutent.

## Portages UdonSharp [#udonsharp-ports]

Pour la migration d’un projet VRChat, l’[index des portages](/wasm/examples/ports/) présente les versions CVR WASM de cinq packages communautaires (AAChair, OpenFlight, HnFClimbing, PlayerPicker et UdonChat) et de [six extraits de la documentation de VRChat](/wasm/examples/ports/snippets/), en précisant ce qui a pu être repris et ce qui a dû être adapté.

## Prérequis de compilation [#before-you-build]

Vérifiez que le package `CVR.CCK.Wasm` est importé. Lors de la première compilation, le CCK télécharge les outils nécessaires et les met en cache dans `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, ce qui accélère les compilations suivantes.

Les avatars et les props partagent un ensemble de liaisons distinct de celui des mondes. Celui des mondes comprend en plus `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` et les types Unity réservés aux mondes (`Graphics`, `ComputeShader`, `Input`, etc.). Si un module de prop ou d’avatar effectue un appel réservé aux mondes, une implémentation vide se substitue à cet appel et renvoie une valeur par défaut sans agir. Dans la version actuelle du jeu, les avatars présentent une limite supplémentaire. Tout membre soumis à un contrôle d’accès lève une exception, ce qui rend la plupart des appels Unity inutilisables sur un avatar. La page [Exemples dans le contexte d’un avatar](/wasm/examples/avatar/) décrit ces restrictions.

Tous les exemples respectent le modèle décrit dans [Autorisations](/wasm/permissions/). Une écriture n’est possible que si la cible appartient au même contenu que le script, et certains appels exigent aussi un contexte de propriétaire précis.

## Documentation connexe [#related]

La page [Écrire un script WASM](/wasm/authoring/) décrit les étapes de création d’un script. La page [Événements](/wasm/events/) donne les noms de méthodes que le CCK recherche à la compilation, et la [Référence de l’API](/wasm/api/) indique où trouver les types utilisés dans chaque exemple.
