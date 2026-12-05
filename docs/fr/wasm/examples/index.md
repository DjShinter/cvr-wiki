---
title: Exemples
description: Six exemples WASM progressifs, de la journalisation à la synchronisation réseau, avec des séries par contexte et des portages UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Ces six scripts autonomes couvrent les usages courants de WASM dans ChilloutVR, du simple journal à la synchronisation d’un état sur le réseau. Vous trouverez aussi des séries d’exemples pour les avatars, les props et les mondes, ainsi que des [portages UdonSharp](/wasm/examples/ports/) pour les créateurs qui viennent de VRChat. Tous les exemples ciblent le CCK 4.0.3-Preview.2-WASM.

## Utiliser les exemples

1. Dans votre projet Unity qui contient le package `CVR.CCK.Wasm`, ajoutez un `CCKWasmProjectDescriptor` à la racine du contenu (monde ou prop).
2. Copiez le fichier `.cs` de l’exemple dans le dossier `Assets/` de votre projet.
3. Ajoutez le composant à un GameObject de ce contenu ou ajoutez le script à la liste `includedScripts` du descripteur.
4. Renseignez les références sérialisées dans l’Inspector (texte TMP, boutons, Transform, tableau des points de passage).
5. Compilez avec le CCK. Il rassemble tous les scripts inclus dans un seul module pour ce contenu et établit les liaisons en jeu.

## Les exemples

Chaque exemple s’appuie sur le précédent. Si vous débutez en WASM, suivez-les dans l’ordre.

| Nº | Exemple | Contexte | Notions abordées |
| --- | --- | --- | --- |
| 01 | [Bonjour le monde](/wasm/examples/01-hello-world/) | monde, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Compteur de clics](/wasm/examples/02-click-counter/) | monde | Redirection de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animation périodique](/wasm/examples/03-timed-animator/) | monde, prop | Animation d’un Transform dans `Update`, méthodes de contrôle en jeu, écritures dans la portée `Self` |
| 04 | [Course sur plusieurs tours](/wasm/examples/04-racing-system/) | monde | Configuration à plusieurs scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validation des tours, HUD |
| 05 | [Bloc-notes avec stockage de fichiers](/wasm/examples/05-file-storage-notepad/) | monde | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fonctionnement en mode dégradé |
| 06 | [Compteur synchronisé sur le réseau](/wasm/examples/06-networked-counter/) | monde | `Networking.SendMessage` et `OnReceiveMessage`, `BufferWriter` et `BufferReader`, autorité confiée au joueur dont l’identifiant réseau est le plus bas, synchronisation à l’arrivée avec `OnPlayerJoined` et transfert d’autorité au départ avec `OnPlayerLeft` |

## Séries par contexte

Ces séries regroupent des scripts plus courts par type de contenu ([avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) ou [monde](/wasm/examples/world/)).

## Portages UdonSharp

Si vous transférez un projet depuis VRChat, l’[index des portages](/wasm/examples/ports/) présente cinq packages communautaires (AAChair, OpenFlight, HnFClimbing, PlayerPicker et UdonChat) et [six extraits de la documentation de VRChat](/wasm/examples/ports/snippets/) adaptés à CVR WASM. Chaque page explique quelles parties ont été conservées et lesquelles ont dû être adaptées.

## Avant de compiler

Vérifiez que le package `CVR.CCK.Wasm` est importé. La première compilation télécharge les outils de compilation et les met en cache dans `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, ce qui accélère les suivantes.

Les avatars et les props partagent le même ensemble de liaisons. Celui des mondes ajoute `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` et les types Unity réservés aux mondes (`Graphics`, `ComputeShader`, `Input`, etc.). Quand un module de prop ou d’avatar fait un appel réservé aux mondes, une implémentation vide renvoie une valeur par défaut sans effectuer d’action. Dans la version actuelle du jeu, les avatars ont une autre limite. Tout membre qui effectue un contrôle d’accès lève une exception, ce qui fait échouer la plupart des appels Unity. La page [Exemples dans le contexte d’un avatar](/wasm/examples/avatar/) détaille ces limites.

Tous les exemples suivent le modèle présenté dans [Autorisations](/wasm/permissions/). Pour écrire dans une cible, celle-ci doit se trouver dans votre propre contenu. Certains appels exigent aussi un contexte de propriétaire précis.

## Voir aussi

La page [Écrire un script WASM](/wasm/authoring/) décrit le déroulement général. La page [Événements](/wasm/events/) répertorie les noms de méthodes que la compilation recherche, et la [Référence de l’API](/wasm/api/) indique où trouver les types utilisés dans les exemples.
