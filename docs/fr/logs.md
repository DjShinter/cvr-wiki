---
title: "Journaux du jeu"
description: "Emplacement du journal de ChilloutVR, accès depuis le jeu, informations à y repérer et journal de l’éditeur Unity pour les compilations avec le CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Qu’un avatar soit signalé comme bloqué, qu’un monde ne se charge pas ou qu’un script fonctionne mal, le journal du jeu permet souvent d’en trouver la cause. ChilloutVR consigne tout dans `Player.log`, le journal standard des applications Unity. C’est le premier fichier demandé pour diagnostiquer un problème en jeu.

## Emplacement du journal [#where-the-log-is]

Le jeu écrit `Player.log` dans le dossier de données persistantes d’Unity, qui correspond pour ChilloutVR au dossier `ChilloutVR\ChilloutVR` sous `AppData\LocalLow`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

Pour accéder directement au dossier sous Windows, collez `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` dans la barre d’adresse de l’Explorateur ou dans la boîte de dialogue Exécuter (Win+R).

À chaque lancement, le jeu crée un nouveau fichier `Player.log` après avoir renommé le précédent `Player-prev.log`. Récupérez le journal avant de relancer le jeu. Après un premier redémarrage, les traces de la session recherchée figurent encore dans `Player-prev.log`, que le deuxième redémarrage écrase.

## Accès au journal depuis le jeu [#opening-it-from-the-game]

Dans le menu principal, ouvrez Settings, sélectionnez la catégorie Support, puis cliquez sur « Open Logs Folder ». Sous Windows, l’Explorateur ouvre le dossier et sélectionne `Player.log` si le fichier existe déjà. Sous Proton, le bouton lance l’Explorateur de Wine. Pour accéder plus vite au dossier depuis le gestionnaire de fichiers du bureau, utilisez directement le chemin indiqué dans le tableau.

## Contenu du journal [#what-is-in-it]

Les premières lignes indiquent la version du jeu, la branche Steam et l’identifiant de build en cours d’utilisation, ainsi que les chemins d’accès aux données utilisés au démarrage. Joignez ces informations à tout signalement, car le comportement du jeu diffère souvent entre la branche publique et les branches à activer explicitement, comme public-nightly.

Le jeu ajoute à chaque message qu’il consigne un horodatage et le nom de la méthode qui l’a produit, comme dans `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les lignes qui proviennent directement d’Unity sont dépourvues d’horodatage et s’accompagnent souvent de quelques lignes de trace de la pile d’appels. Consultez en priorité les erreurs et les exceptions, qu’une recherche de `Exception` ou de `Error` permet de repérer rapidement.

Certains préfixes et mots-clés facilitent la recherche d’entrées précises dans le journal.

| À rechercher | Ce que le journal indique |
| --- | --- |
| `[AssetFilter]` | Les contrôles au chargement du contenu. Le journal indique le début du filtrage d’un avatar, d’un prop ou d’un monde (`AF0000`), la durée du filtrage (`AF0002`), les composants que le jeu n’a pas pu retirer (`AF0004`) et les tentatives de récupération de shaders pour les anciens contenus (`AF0010`). |
| `[Lua]` | Les messages et les erreurs des scripts Lua, suivis du chemin de l’objet auquel le script est attaché et du nom du script. |
| `threw` | Une fonction hôte WASM a levé une exception dans un script. La page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) explique ces lignes. |

Le journal rassemble les messages produits par `Debug.Log`, `Debug.LogWarning` et `Debug.LogError` dans les scripts WASM et ceux que produit `print` dans les scripts Lua. Comme les messages WASM ne portent pas de marqueur propre, ajoutez en tête un repère facile à retrouver, comme `[Door]`.

## Partage du journal [#sharing-a-log]

Comme le journal est au format texte brut, il s’ouvre dans n’importe quel éditeur de texte et peut être joint tel quel à un rapport de bogue ou à une demande d’aide. Relisez-le avant de le publier, car il peut contenir le nom d’utilisateur, les identifiants des mondes et des contenus chargés, ainsi que des chemins vers le dossier utilisateur Windows.

## Journal de l’éditeur Unity (compilations avec le CCK) [#the-unity-editor-log-cck-builds]

Lorsqu’un problème survient pendant une compilation ou un envoi avec le CCK, Unity l’affiche dans la fenêtre Console et le consigne dans le journal de l’éditeur. Le fichier `Player.log` ne contient aucune de ces entrées.

| Système | Journal de l’éditeur |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Comme pour le journal du jeu, Unity conserve celui de la session précédente dans le même dossier sous le nom `Editor-prev.log`. En cas de plantage de l’éditeur, le journal conserve aussi les informations que la fenêtre Console n’a pas eu le temps d’afficher.

## Pages associées [#related]

La page [ChilloutVR sous Linux](/linux/) propose des solutions aux problèmes courants sous Proton. La page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) explique les erreurs WASM qui peuvent survenir de la compilation à l’exécution en jeu, tandis que la [rubrique Lua](/lua/) est consacrée aux scripts Lua.
