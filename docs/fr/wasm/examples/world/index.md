---
title: Exemples de scripts WASM pour les mondes
description: "Les possibilités des scripts WASM de monde par rapport aux scripts de prop, leurs limites et l’ensemble des exemples de jeux."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Les scripts de monde offrent le plus de possibilités. Ils disposent de toutes les fonctionnalités des scripts de prop, auxquelles s’ajoutent `FileStorage` (avec l’autorisation du joueur), `WorldPermissions`, `WorldSettings`, la création d’objets à l’exécution et les types Unity réservés aux mondes. Ils peuvent également modifier n’importe quel objet appartenant à la scène du monde. La plupart des jeux ont leur place dans un monde, car ils nécessitent une progression sauvegardée et un état partagé entre tous les joueurs.

## Possibilités des scripts de monde [#what-world-scripts-can-do]

Un script de monde peut effectuer toutes les opérations accessibles à un script de prop, notamment déplacer le joueur local et régler ses mouvements via `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` et d’autres méthodes), le faire réapparaître avec `LocalPlayer.Respawn()` et déplacer les portails avec `Portal.SetPosition` et `SetRotation`. Les possibilités qui suivent sont propres aux mondes.

`FileStorage` permet de sauvegarder des données propres à chaque joueur et à chaque monde. Le joueur doit accorder l’autorisation `FileStorageApiAllowed` et, dans la version actuelle du jeu, `FileStorageReadRawFiles` pour permettre la création d’un fichier. `WorldPermissions.Request(...)` demande au joueur l’accès à son identité, au stockage de fichiers ou aux requêtes HTTPS, et `OnWorldPermissionsChanged` indique les choix effectués. `WorldSettings.SetPropVisibility` et `WorldSettings.SetPlayerVisibility` sont utilisables. Dans la version de `WorldSettings` fournie par le CCK, `SetPropUsability`, `SetPenVisibility` et `SetPenUsability` figurent uniquement dans un commentaire. Elles sont donc absentes de Unity et du module de scripts, et tout script qui les appelle échoue à la compilation. `World.GetCurrentWorld()` existe, mais dans la version actuelle du jeu, cette méthode lève une exception (`NotImplementedException` apparaît dans le journal du jeu), tout comme `Name` et `ContentId`.

Un script de monde peut lire et modifier n’importe quel objet de la scène du monde, créer des objets avec `Instantiate`, `AddComponent`, `new GameObject()` et `new Material(...)`, et utiliser `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` et `RenderParams`.

Un script de monde peut également modifier les commandes du joueur. Dans une méthode nommée `OnInputReady()`, les valeurs définies avec `CVRInput.Set*` remplacent les commandes du joueur pour cette image. En dehors de `OnInputReady`, ainsi que dans les props et les avatars, ces écritures restent sans effet.

## Limites des scripts de monde [#what-world-scripts-still-cannot-do]

Un script de monde ne peut pas modifier les props et les avatars présents dans le monde, car ils appartiennent à d’autres joueurs. Toute tentative d’écriture lève une exception indiquant que la cible n’appartient pas au contenu propre au script. La suppression d’un prop fait exception. `prop.Destroy()` supprime un prop que le joueur local a fait apparaître et masque les props des autres joueurs uniquement sur ce client, comme avec l’option Hide du menu. Un script de monde s’exécutant sur chaque client, un appel effectué partout retire le prop pour tout le monde ([API CVR](/wasm/api/cvr-bindings/#prop)). Le script ne peut pas non plus déplacer directement un autre joueur. Chaque client peut uniquement déplacer son propre joueur local. Pour déplacer un autre joueur, envoyez un message à son client afin qu’il effectue lui-même le déplacement.

Le script ne peut ni créer de portail ni faire apparaître de prop, et l’accès au système de fichiers et au réseau passe obligatoirement par `FileStorage` et `Networking`. Les autorisations de monde comprennent une option HTTPS Requests, mais le module actuel du CCK ne fournit aucune API permettant aux scripts d’effectuer ces requêtes. L’attribut `[DefaultExecutionOrder]` compile mais reste sans effet dans le CCK actuel, y compris sur l’ordre d’exécution des scripts du créateur. Lorsque cet ordre importe, appelez un script depuis un autre.

## Techniques adaptées aux mondes [#patterns-that-work]

Demandez les autorisations une seule fois dans `Start`, puis réagissez dans `OnWorldPermissionsChanged`, qui est appelé au chargement du monde avec les choix enregistrés et de nouveau chaque fois que le joueur en applique de nouveaux.

Pour un état partagé, comme le score, le tour ou la phase de jeu, confiez l’autorité à un seul joueur. `Networking.GetInstanceOwner()` ne peut pas remplir ce rôle dans la version actuelle du jeu, car la méthode ne renvoie aucun joueur réel. Chaque client choisit donc le joueur dont l’identifiant réseau est le plus petit parmi ceux renvoyés par `Player.GetAllPlayers()`, ce qui conduit tous les clients à désigner la même personne (la page [Réseau](/wasm/networking#authority-patterns) fournit la fonction utilitaire). À chaque message reçu, vérifiez que l’expéditeur est bien le joueur censé faire autorité. Encodez les messages avec `BufferWriter` et lisez-les avec `BufferReader`. Un marqueur d’un octet suivi de quelques valeurs donne un format plus compact et plus prévisible que JSON.

`FileStorage.WriteFile` réécrit le fichier entier. Réservez donc les sauvegardes aux événements importants ou déclenchez-les à intervalles réguliers, jamais à chaque image. Appliquez le même principe à l’affichage tête haute en actualisant le texte uniquement lorsque l’état change. À la fin de la partie, rétablissez les paramètres du joueur avec `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erreurs courantes [#common-mistakes]

Évitez les traitements sans limite de durée dans un seul événement, comme parcourir de longues listes de joueurs ou construire de gros objets temporaires à chaque image. Chaque appel au script dispose d’un budget de temps compris entre 10 et 200 ms dans un monde. En cas de dépassement, l’appel est interrompu et une erreur apparaît dans le journal du jeu. La page [Limites](/wasm/limits/) indique les valeurs et [Performances](/wasm/performance/) explique comment les respecter.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` et `OnGUI` ne sont jamais appelés. Les attributs `[RuntimeInitializeOnLoadMethod]` de Unity et `[WasmRuntimeInitializeOnLoadMethod]` du CCK sont indisponibles pour les scripts et provoquent un échec de compilation. Placez donc le code d’initialisation dans `Awake` ou `Start`.

`Time.time` compte les secondes écoulées depuis le lancement du jeu. Cette valeur ne convient donc ni à la mesure du temps entre les sessions ni aux comparaisons entre clients. Utilisez `DateTimeOffset.UtcNow`, qui donne l’heure UTC réelle dans les scripts.

## Test des scripts de monde [#testing-world-scripts]

Dans l’outil de compilation du CCK, Build & Test charge le monde sur le client local. Ce mode permet de tester la logique solo, les sauvegardes et la demande d’autorisation. Pour tester les fonctionnalités réseau, envoyez le monde et rejoignez la même instance depuis un deuxième client (un autre joueur ou un second compte). Pour réinitialiser les sauvegardes et les choix d’autorisation d’un monde, supprimez son dossier sous `%LOCALAPPDATA%\ChilloutVR\WorldData\`, comme indiqué dans [05. Bloc-notes avec stockage de fichiers](../05-file-storage-notepad.md). Build & Test utilise son propre identifiant de monde et dispose donc d’un dossier distinct de celui du monde envoyé.

## Exemples de cette rubrique [#examples-in-this-section]

| Exemple | Ce qu’il montre |
|---------|---------------|
| [Jeu de clics](/wasm/examples/world/clicker/) | Un jeu incrémental à un seul bouton avec des seuils de déblocage. |
| [Jeu à progression passive](/wasm/examples/world/idle/) | Une production de ressources au fil du temps, y compris hors ligne. |
| [Roman visuel](/wasm/examples/world/visual-novel/) | Un arbre de dialogue à embranchements avec apparition progressive du texte. |
| [Jeu au tour par tour](/wasm/examples/world/turn-based/) | Un jeu sur grille pour deux joueurs, dans lequel le joueur qui fait autorité valide chaque coup. |
| [Jeu de rôle](/wasm/examples/world/rpg/) | Des caractéristiques, des montées de niveau et un système de sauvegarde et de chargement en solo. |
| [Jeu de rôle en réseau](/wasm/examples/world/networked-rpg/) | Une version multijoueur dans laquelle le joueur qui fait autorité gère le groupe. |

## Voir aussi [#related]

La page [Autorisations](/wasm/permissions/) présente le modèle d’accès et [Autorisations des mondes](/wasm/world-permissions/) les choix proposés au joueur. Pour les sauvegardes, consultez [Stockage de fichiers](/wasm/file-storage/) et pour les échanges de messages entre clients, [Réseau](/wasm/networking/).
