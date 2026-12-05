---
title: "Journaux du jeu"
description: "Où ChilloutVR écrit son journal, comment l’ouvrir depuis le jeu, quoi y chercher et où trouver le journal de l’éditeur Unity pour les compilations avec le CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Si un avatar apparaît bloqué, qu’un monde refuse de se charger ou qu’un script se comporte mal, la réponse se trouve souvent dans le journal du jeu. ChilloutVR écrit tout dans `Player.log`, le journal standard d’Unity pour les jeux. C’est le premier fichier qu’on vous demandera pour vous aider.

## Où trouver le journal

Le jeu écrit `Player.log` dans le dossier de données persistantes d’Unity. Pour ChilloutVR, c’est le dossier `ChilloutVR\ChilloutVR` dans `AppData\LocalLow`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

Sous Windows, collez `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` directement dans la barre d’adresse de l’Explorateur ou dans la boîte de dialogue Exécuter (Win+R).

À chaque lancement, le jeu crée un nouveau fichier `Player.log` et renomme le précédent en `Player-prev.log`. Récupérez le journal avant de relancer le jeu. Si vous l’avez déjà relancé une fois, la session recherchée se trouve dans `Player-prev.log`. Au deuxième redémarrage, ce journal est écrasé.

## Ouvrir le journal depuis le jeu

Dans le menu principal, ouvrez Settings, choisissez la catégorie Support et cliquez sur « Open Logs Folder ». Sous Windows, l’Explorateur s’ouvre avec `Player.log` sélectionné. Si le fichier n’existe pas encore, seul le dossier s’ouvre. Sous Proton, le bouton ouvre l’Explorateur de Wine. Pour ouvrir le dossier dans le gestionnaire de fichiers de votre bureau, passez directement par le chemin du tableau.

## Que contient le journal ?

Les premières lignes indiquent la version du jeu, la branche Steam et l’identifiant de build utilisés, ainsi que les chemins d’accès aux données au lancement. Joignez ces lignes à votre rapport de problème, car le comportement varie souvent entre la branche publique et les branches à activer manuellement, comme public-nightly.

Chaque ligne écrite par le système de journalisation du jeu indique la date, l’heure et la méthode qui l’a écrite, par exemple `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les lignes qui viennent directement d’Unity n’ont pas d’horodatage et sont souvent suivies de quelques lignes de trace de la pile d’appels. Cherchez d’abord les erreurs et les exceptions. Pour les trouver rapidement, recherchez `Exception` ou `Error` dans le fichier.

Ces préfixes et mots-clés vous aident à cibler votre recherche.

| À rechercher | Ce que le journal indique |
| --- | --- |
| `[AssetFilter]` | Les contrôles au chargement du contenu. Le journal indique le début du filtrage d’un avatar, d’un prop ou d’un monde (`AF0000`), la durée du filtrage (`AF0002`), les composants que le jeu n’a pas pu retirer (`AF0004`) et les tentatives de récupération de shaders pour les anciens contenus (`AF0010`). |
| `[Lua]` | Les messages et les erreurs des scripts Lua, suivis du chemin de l’objet auquel le script est attaché et du nom du script. |
| `threw` | Une fonction hôte WASM a levé une exception dans un script. La page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) explique ces lignes. |

Les appels à `Debug.Log`, `Debug.LogWarning` et `Debug.LogError` dans les scripts WASM, ainsi que les appels à `print` dans les scripts Lua, écrivent tous dans le même fichier. Les messages des scripts WASM n’ont pas de préfixe propre. Commencez les vôtres par un repère facile à rechercher, comme `[Door]`.

## Partager un journal

Le journal est un fichier texte. Vous pouvez l’ouvrir dans n’importe quel éditeur de texte et le joindre tel quel à un rapport de bogue ou à une demande d’aide. Avant de le publier, relisez-le. Il peut contenir votre nom d’utilisateur, les identifiants des mondes et des contenus que vous avez chargés, ainsi que des chemins vers votre dossier utilisateur Windows.

## Le journal de l’éditeur Unity (compilations avec le CCK)

Si un problème survient pendant une compilation ou un envoi avec le CCK, consultez la Console d’Unity. Unity consigne aussi ces problèmes dans le journal de l’éditeur, en dehors de `Player.log`.

| Système | Journal de l’éditeur |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Comme pour le journal du jeu, Unity conserve le journal de la session précédente dans le même dossier, sous le nom `Editor-prev.log`. En cas de plantage de l’éditeur, le journal contient aussi les détails que la Console n’a pas eu le temps d’afficher.

## À lire aussi

Si vous utilisez Linux, la page [ChilloutVR sous Linux](/linux/) présente des solutions aux problèmes courants sous Proton. Si vous travaillez sur un script, la page [Erreurs de compilation et débogage](/wasm/errors-and-debugging/) couvre les erreurs WASM de la compilation à l’exécution en jeu. Pour Lua, consultez la [rubrique Lua](/lua/).
