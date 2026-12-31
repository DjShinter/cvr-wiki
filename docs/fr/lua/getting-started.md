---
title: "Premiers pas avec Lua"
description: "Configuration d’un projet CCK pour éditer les scripts Lua de ChilloutVR dans VSCode avec l’extension LuaLS et créer une première ressource de script."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Les scripts Lua de ChilloutVR sont de simples fichiers texte qui s’éditent en dehors de Unity. L’éditeur pris en charge par le CCK est VSCode avec l’extension `sumneko.lua` (LuaLS). Installez les deux, puis exécutez la commande *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* dans Unity une fois par projet.

## Prérequis [#install-the-tools]

Il faut disposer d’un projet CCK fonctionnel dans Unity et de [Visual Studio Code](https://code.visualstudio.com/) avec l’extension [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Pour tester les scripts en jeu, il faut aussi sélectionner la branche Steam public-scripting ou public-nightly, car la branche par défaut n’exécute pas les scripts.

## Configuration du projet [#configure-the-project]

Cette configuration n’est nécessaire qu’une fois par projet.

1. Fermez toutes les fenêtres de VSCode, car l’éditeur risque d’écraser le fichier de paramètres tant qu’il le garde ouvert.
2. Dans l’éditeur Unity, exécutez la commande *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Cette commande ajoute le dossier `LuaStubs/Common` du CCK au paramètre `Lua.workspace.library` dans le fichier `.vscode/settings.json` du projet. Une nouvelle exécution retire cette entrée. Une coche dans le menu indique que le projet est configuré. Après cette configuration, le CCK propose d’ouvrir la page de l’extension et la documentation Lua.

:::note
Dans la version 4.0.3 Preview.2 du CCK, le dossier `LuaStubs/Common` ne contient que son fichier `config.json` et un dossier `library` vide. LuaLS accède donc au dossier mais ne reçoit aucune définition d’API, de sorte que l’autocomplétion ne connaît pas l’API du jeu. Pour connaître les API disponibles, consultez la [référence de l’API](/lua/api/) et le [catalogue des liaisons](/lua/api/bindings/).
:::

## Ouverture du dossier du projet [#open-the-project-not-the-file]

Dans VSCode, ouvrez le dossier du projet (le dossier parent d’`Assets`) plutôt que les fichiers `*.lua` individuellement. LuaLS lit les paramètres de l’espace de travail dans ce dossier. Sans ces paramètres, l’autocomplétion et l’analyse du code ne fonctionnent pas.

## Création d’un script [#create-a-script]

Dans la fenêtre Project, faites un clic droit sur un dossier, puis sélectionnez *Create* > *CVR Lua Script*. Le nouveau fichier, nommé `NewLuaScript.lua` jusqu’à son renommage, est créé à partir du modèle du CCK avec deux fonctions vides, `Start()` et `Update()`. Glissez-le dans le champ Script Asset d’un composant `CVR Lua ClientBehaviour`. Ce champ n’accepte que les fichiers `.lua`.

Au moment de l’importation du fichier, Unity conserve le texte du script dans la ressource. C’est ce texte qui sera inclus lors de l’envoi du contenu. Après avoir modifié un script dans VSCode, revenez dans Unity pour que l’éditeur prenne en compte les changements avant la compilation. La fenêtre Inspector du composant affiche le texte actuellement enregistré, ce qui permet de le vérifier rapidement.

Poursuivez avec le [premier script Lua](/lua/hello-world/).
