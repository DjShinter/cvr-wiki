---
title: Exemples de scripts WASM pour les mondes
description: "Les possibilités propres aux scripts de monde, leurs limites et l’ensemble des exemples de jeux."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Les scripts de monde ont accès à l’ensemble des liaisons. Aux liaisons communes avec les props s’ajoutent `FileStorage` (avec autorisation), `WorldPermissions`, `WorldSettings`, `World` et les types Unity réservés aux mondes. Le contrôle de portée autorise la modification d’un objet de scène dès lors qu’il appartient à la scène chargée du monde. La plupart des jeux prennent place dans un monde, car ils ont besoin d’un stockage persistant et d’un joueur qui fait autorité sur l’état partagé.

## Possibilités des scripts de monde [#what-world-scripts-can-do]

En plus des possibilités communes aux scripts de prop, les scripts de monde peuvent déplacer le joueur local et régler ses mouvements par l’intermédiaire de `LocalPlayer.CharacterController`, notamment avec `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` et `IgnoreCollision`. Le script peut aussi faire réapparaître le joueur avec `LocalPlayer.Respawn()`.

Les sauvegardes propres à chaque monde passent par `FileStorage`, qui exige `FileStorageApiAllowed` et, dans la version actuelle du jeu, `FileStorageReadRawFiles` pour créer des fichiers. Un appel à `WorldPermissions.Request(...)` permet de demander à l’utilisateur l’accès à son identité, aux requêtes HTTP ou au stockage. Le script peut régler la visibilité des props et des joueurs avec `WorldSettings.SetPropVisibility` et `WorldSettings.SetPlayerVisibility`. Les autres méthodes de `WorldSettings` déclarées dans les implémentations vides du CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) restent sans effet tant que l’hôte ne fournit pas les liaisons correspondantes. Le script peut aussi lire `World.GetCurrentWorld().Name` et `ContentId`.

Dans la scène du monde, le script peut lire et modifier les composants Transform (portée `Self`) et déplacer les portails avec `Portal.SetPosition` et `SetRotation`. Il peut également utiliser `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` et `RenderParams`.

Les appels à `CVRInput.Set*` modifient les valeurs des commandes lorsqu’ils sont effectués dans une méthode `OnInputReady()`. Les VM des mondes recopient ces valeurs dans le jeu juste après l’événement, à condition que la méthode soit présente.

## Limites des scripts de monde [#what-world-scripts-still-cannot-do]

Le contrôle de portée bloque toute modification de la hiérarchie d’un avatar distant, puisque les avatars sont du contenu externe. Chaque client peut uniquement déplacer son joueur local. Pour déclencher le déplacement d’un autre joueur, envoyez un message à son client afin qu’il effectue lui-même le déplacement.

Un script de monde ne peut ni créer un portail ni faire apparaître un prop. Pour accéder aux fichiers ou au réseau, il doit passer par `FileStorage`, `Networking` ou l’autorisation HTTP, selon l’opération. L’attribut `[DefaultExecutionOrder]` peut régler l’ordre d’exécution des comportements au sein d’une même VM, sans modifier leur ordre par rapport aux systèmes de Unity ou de CVR.

## Techniques adaptées aux mondes [#patterns-that-work]

Demandez les autorisations une seule fois dans `Start`, puis contrôlez de nouveau leur état dans `OnWorldPermissionsChanged`.

Confiez à un seul joueur l’autorité sur l’état partagé, par exemple le score, le tour ou la phase de jeu. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Pour que tous les clients désignent le même joueur, faites-leur choisir celui dont l’identifiant réseau est le plus bas parmi ceux que renvoie `Player.GetAllPlayers()`. La fonction utilitaire correspondante figure dans la page [Réseau](/wasm/networking#authority-patterns). À chaque message reçu, vérifiez que l’expéditeur est bien le joueur censé faire autorité, qu’il ait été choisi de cette façon ou désigné explicitement. Encodez les messages avec `BufferWriter` et lisez-les avec `BufferReader`. Un marqueur d’un octet suivi de quelques valeurs de types primitifs donne un encodage plus compact et plus déterministe que JSON.

Comme `FileStorage.WriteFile` réécrit le fichier en entier, enregistrez aux moments importants du jeu ou après un délai qui repart à chaque modification. Évitez toute écriture à chaque image. Appliquez le même principe à l’affichage tête haute, en actualisant le texte TMP uniquement lorsque l’état change. À la fin de la partie, rétablissez les réglages du joueur avec `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erreurs courantes [#common-mistakes]

Évitez de lancer à chaque image des traitements sans limite de durée, comme une recherche dans les listes de joueurs ou la création d’objets temporaires. Chaque appel de l’hôte au module invité dispose d’un budget de temps par époque, fixé à 50 ms pour les VM des mondes dans la version actuelle du jeu. La VM déclenche une interruption WASM si le budget est épuisé. Les techniques pour respecter cette limite sont détaillées dans la page [Performances](/wasm/performance/).

Le jeu ne transmet jamais `OnApplicationQuit` ni les autres événements interdits, et Unity n’exécute pas le code portant l’attribut `[RuntimeInitializeOnLoadMethod]`. Utilisez `Start` ou l’attribut `[WasmRuntimeInitializeOnLoadMethod]` du CCK.

Comme `Time.time` repart de zéro au chargement d’une scène, utilisez `DateTimeOffset.UtcNow` pour mesurer le temps écoulé d’une session à l’autre.

## Exemples de jeux [#included-in-this-book]

| Exemple | Ce qu’il montre |
|---------|---------------|
| [Jeu de clics](/wasm/examples/world/clicker/) | Un jeu incrémental à un bouton où des paliers débloquent des objets. |
| [Jeu à progression passive](/wasm/examples/world/idle/) | Des ressources qui s’accumulent au fil du temps, même hors ligne. |
| [Roman visuel](/wasm/examples/world/visual-novel/) | Un arbre de dialogue à embranchements avec affichage progressif du texte. |
| [Jeu au tour par tour](/wasm/examples/world/turn-based/) | Un jeu sur grille à deux joueurs où le joueur qui fait autorité valide chaque coup. |
| [Jeu de rôle](/wasm/examples/world/rpg/) | Un jeu solo avec des caractéristiques, des montées de niveau et un système de sauvegarde et de chargement. |
| [Jeu de rôle en réseau](/wasm/examples/world/networked-rpg/) | Une version multijoueur dans laquelle le joueur qui fait autorité gère le groupe. |

## Voir aussi [#related]

Pour le modèle d’accès, consultez la page [Autorisations](/wasm/permissions/). Les fonctionnalités soumises à l’accord de l’utilisateur sont détaillées dans la page [Autorisations des mondes](/wasm/world-permissions/). Les API de sauvegarde et d’échange de messages entre clients sont décrites dans les pages [Stockage de fichiers](/wasm/file-storage/) et [Réseau](/wasm/networking/).
