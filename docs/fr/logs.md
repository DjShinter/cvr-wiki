---
title: "Journaux du jeu"
description: "Emplacement du fichier log (Player.log) de ChilloutVR, ouverture depuis le jeu, contenu et journal de l’éditeur Unity pour les compilations avec le CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Un avatar bloqué, un monde qui refuse de se charger ou un script qui se comporte mal en jeu trouvent généralement leur explication dans le journal du jeu. ChilloutVR consigne tout dans `Player.log`, le journal standard des applications Unity. C’est le premier fichier que demande généralement la personne qui aide à diagnostiquer le problème.

## Emplacement du journal [#where-the-log-is]

Le jeu enregistre `Player.log` dans le dossier de données persistantes d’Unity, qui correspond pour ChilloutVR au dossier `ChilloutVR\ChilloutVR` situé sous `AppData\LocalLow`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

Sous Windows, collez directement `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` dans la barre d’adresse de l’Explorateur ou dans la boîte de dialogue Exécuter (Win+R).

À chaque lancement, le jeu crée un nouveau `Player.log` et renomme le précédent en `Player-prev.log`. Récupérez le journal avant de redémarrer le jeu. Après un redémarrage, la session recherchée se trouve dans `Player-prev.log`. Après un deuxième redémarrage, elle est perdue.

## Accès au journal depuis le jeu [#opening-it-from-the-game]

Ouvrez le menu principal, accédez à Settings, choisissez la catégorie Support et cliquez sur « Open Logs Folder ». Sous Windows, l’Explorateur s’ouvre avec le fichier `Player.log` déjà sélectionné (ou simplement le dossier si le fichier n’existe pas encore). Sous Proton, le bouton ouvre l’Explorateur de Wine. Il est donc plus rapide d’accéder directement au dossier indiqué dans le tableau précédent depuis le gestionnaire de fichiers du bureau.

## Contenu du journal [#what-is-in-it]

Les premières lignes indiquent la version du jeu, la branche Steam et l’identifiant de build en cours d’utilisation, ainsi que les chemins des données utilisés au démarrage. Incluez ces informations dans tout signalement, car le comportement varie souvent entre la branche publique et les branches à activer explicitement comme public-nightly.

Les lignes que le jeu consigne lui-même comportent un horodatage et le nom de la méthode qui les a produites, par exemple `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les lignes provenant directement d’Unity ne sont pas horodatées et sont souvent suivies de quelques lignes de trace de la pile d’appels. Cherchez d’abord les erreurs et les exceptions. Une recherche de `Exception` ou de `Error` permet de les repérer rapidement.

Quelques marqueurs permettent de cibler des informations précises.

| À rechercher | Informations obtenues |
| --- | --- |
| `[AssetFilter]` | Contrôles effectués au chargement du contenu : début du filtrage d’un avatar, d’un prop ou d’un monde (`AF0000`), durée du filtrage (`AF0002`) et composants que le jeu n’a pas pu retirer (`AF0004`). |
| `[Lua]` | Messages et erreurs des scripts Lua, suivis du chemin de l’objet auquel le script est attaché et du nom du script. |
| `threw` | Une fonction hôte WASM a levé une exception dans un script. La page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) explique ces lignes. |

Les messages de `Debug.Log`, `Debug.LogWarning` et `Debug.LogError` dans les scripts WASM, ainsi que ceux de `print` dans les scripts Lua, se retrouvent tous dans le même fichier. Les messages WASM ne comportent aucun marqueur propre. Faites-les commencer par un repère facile à rechercher, comme `[Door]`.

## Partage du journal [#sharing-a-log]

Le journal est au format texte brut. Il peut donc être ouvert dans n’importe quel éditeur et joint tel quel à un rapport de bogue ou à une demande d’aide. Il peut contenir le nom d’utilisateur, les identifiants des mondes et des contenus chargés, ainsi que les chemins du dossier utilisateur Windows. Relisez-le avant de le publier.

## Journal de l’éditeur Unity (compilations avec le CCK) [#the-unity-editor-log-cck-builds]

Les problèmes survenus lors d’une compilation ou d’un envoi avec le CCK ne figurent pas dans `Player.log`. Ils apparaissent dans la fenêtre Console d’Unity et sont également consignés dans le journal de l’éditeur.

| Système | Journal de l’éditeur |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Comme pour le journal du jeu, Unity conserve celui de la session précédente à côté du fichier actuel, sous le nom `Editor-prev.log`. Le journal de l’éditeur contient également les détails d’un éventuel plantage de l’éditeur que la fenêtre Console n’a pas le temps d’afficher.

## Pages associées [#related]

Sous Linux, la page [ChilloutVR sous Linux](/linux/) présente les solutions aux problèmes courants de Proton. Pour les problèmes de scripts, la page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) explique les erreurs WASM de la compilation à l’exécution en jeu, et la [rubrique Lua](/lua/) traite de l’écriture de scripts Lua.
