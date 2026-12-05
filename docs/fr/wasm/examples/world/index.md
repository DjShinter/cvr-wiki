---
title: Exemples dans le contexte d’un monde
description: "Les possibilités supplémentaires des scripts WASM dans les mondes par rapport aux props, leurs limites et tous les exemples de jeux."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Les scripts de monde disposent de toutes les liaisons des props, ainsi que de `FileStorage` (avec autorisation), de `WorldPermissions`, de `WorldSettings`, de `World` et des types Unity réservés aux mondes. Le contrôle de portée autorise la modification des objets qui font partie de la scène chargée du monde. La plupart des jeux se prêtent à ce contexte, car ils ont besoin de stockage persistant et d’un état partagé géré par un joueur qui fait autorité.

## Possibilités des scripts de monde

Un script de monde dispose des mêmes possibilités qu’un script de prop. Il peut aussi déplacer le joueur local et régler ses déplacements via `LocalPlayer.CharacterController`, notamment avec `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` et `IgnoreCollision`. `LocalPlayer.Respawn()` fait réapparaître le joueur.

Pour conserver des données propres au monde, utilisez `FileStorage`, qui exige `FileStorageApiAllowed` et, pour créer des fichiers dans la version actuelle du jeu, `FileStorageReadRawFiles`. `WorldPermissions.Request(...)` demande à l’utilisateur l’accès à son identité, à HTTP ou au stockage. `WorldSettings.SetPropVisibility` et `WorldSettings.SetPlayerVisibility` fonctionnent. Les autres méthodes de `WorldSettings` présentes dans les implémentations vides du CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) restent sans effet, faute de liaison hôte. Un script de monde peut aussi lire `World.GetCurrentWorld().Name` et `ContentId`.

Le script peut lire et modifier les Transform dans la scène du monde (portée `Self`), déplacer les portails avec `Portal.SetPosition` / `SetRotation` et utiliser `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` et `RenderParams`.

Pour modifier les commandes avec `CVRInput.Set*`, effectuez les appels dans une méthode `OnInputReady()`. Les VM de monde recopient les valeurs dans le jeu juste après cet événement. Sans cette méthode, elles ne recopient rien.

## Limites des scripts de monde

Un script de monde ne peut pas modifier la hiérarchie d’un avatar distant. Les avatars sont du contenu externe et le contrôle de portée bloque la modification. Chaque client peut uniquement déplacer son joueur local. Pour déplacer un autre joueur, envoyez un message à son client pour qu’il applique lui-même le déplacement.

Un script de monde ne peut ni créer des portails ni faire apparaître des props. L’accès au système de fichiers et au réseau passe par `FileStorage`, `Networking` et l’autorisation HTTP. Vous ne pouvez pas non plus modifier l’ordre d’exécution de vos scripts par rapport aux systèmes de Unity ou de CVR, car `[DefaultExecutionOrder]` règle uniquement l’ordre des comportements au sein d’une même VM.

## Techniques adaptées aux mondes

Demandez les autorisations une seule fois dans `Start`, puis vérifiez-les de nouveau dans `OnWorldPermissionsChanged`.

Pour un état partagé, comme le score, le tour ou la phase de jeu, désignez un joueur qui fait autorité. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Chaque client choisit donc le joueur qui a le plus petit identifiant réseau parmi ceux renvoyés par `Player.GetAllPlayers()`. Tous obtiennent ainsi le même joueur (voir la fonction utilitaire dans [Réseau](/wasm/networking#authority-patterns)). À chaque message reçu, vérifiez que l’expéditeur est bien le joueur qui doit faire autorité, qu’il ait été choisi par cette méthode ou désigné explicitement. Écrivez les messages avec `BufferWriter` et lisez-les avec `BufferReader`. Un marqueur d’un octet et quelques valeurs de types primitifs donnent un format plus compact que JSON, avec un encodage déterministe.

`FileStorage.WriteFile` réécrit le fichier entier. Enregistrez à des moments précis du jeu ou après un délai qui repart à chaque modification, sans écrire à chaque image. Pour l’affichage tête haute, mettez à jour le texte TMP uniquement quand l’état change. À la fin de la partie, annulez les modifications apportées au joueur avec `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erreurs courantes

Évitez les traitements sans limite à chaque image, comme parcourir la liste des joueurs ou créer des objets temporaires. Chaque appel de l’hôte vers le module invité est soumis à une limite de temps par époque (50 ms pour les VM de monde dans la version actuelle du jeu). Si l’appel dépasse cette limite, la VM déclenche une interruption WASM. La page [Performances](/wasm/performance/) explique comment respecter ce budget.

`OnApplicationQuit` et les autres événements interdits ne sont jamais transmis. Unity n’exécute pas non plus le code marqué `[RuntimeInitializeOnLoadMethod]`. Utilisez `Start` ou l’attribut `[WasmRuntimeInitializeOnLoadMethod]` du CCK.

`Time.time` repart de zéro à chaque changement de scène. Pour mesurer le temps écoulé entre deux sessions, utilisez `DateTimeOffset.UtcNow`.

## Exemples inclus

| Exemple | Ce qu’il montre |
|---------|---------------|
| [Jeu de clics](/wasm/examples/world/clicker/) | Un jeu incrémental à un bouton où des paliers débloquent des objets. |
| [Jeu à progression passive](/wasm/examples/world/idle/) | Des ressources qui s’accumulent au fil du temps, même hors ligne. |
| [Roman visuel](/wasm/examples/world/visual-novel/) | Un arbre de dialogue à embranchements avec affichage progressif du texte. |
| [Jeu au tour par tour](/wasm/examples/world/turn-based/) | Un jeu sur grille à deux joueurs où le joueur qui fait autorité valide chaque coup. |
| [Jeu de rôle](/wasm/examples/world/rpg/) | Un jeu solo avec des caractéristiques, des montées de niveau et un système de sauvegarde et de chargement. |
| [Jeu de rôle en réseau](/wasm/examples/world/networked-rpg/) | Une version multijoueur dans laquelle le joueur qui fait autorité gère le groupe. |

## Voir aussi

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès et la page [Autorisations des mondes](/wasm/world-permissions/) détaille les capacités que l’utilisateur peut autoriser. Pour les sauvegardes, consultez [Stockage de fichiers](/wasm/file-storage/). Pour les échanges entre clients, consultez [Réseau](/wasm/networking/).
