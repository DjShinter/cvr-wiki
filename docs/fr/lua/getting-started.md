---
title: "Premiers pas avec Lua"
description: "Configuration d’un projet CCK pour éditer les scripts Lua de ChilloutVR dans VSCode avec l’extension LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Les scripts Lua de ChilloutVR sont de simples fichiers texte. Le CCK prend en charge leur édition dans VSCode avec l’extension `sumneko.lua` (LuaLS). Installez l’éditeur et l’extension, puis exécutez la commande *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* dans Unity une fois par projet.

## Prérequis [#install-the-tools]

1. Un projet CCK fonctionnel dans Unity.
2. [Visual Studio Code](https://code.visualstudio.com/) avec l’extension [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configuration du projet [#configure-the-project]

Il suffit de configurer chaque projet une fois.

1. Fermez toutes les fenêtres de VSCode, car l’éditeur risque d’écraser le fichier de paramètres tant qu’il le garde ouvert.
2. Dans l’éditeur Unity, exécutez la commande *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Cette commande ajoute le dossier `LuaStubs/Common` du CCK au paramètre `Lua.workspace.library` dans le fichier `.vscode/settings.json` du projet. Une seconde exécution de la commande retire cette entrée, et une coche dans le menu indique que la configuration est active. Une fois le projet configuré, le CCK propose d’ouvrir la page de l’extension et la documentation Lua.

:::note
Dans la version 4.0.2 Preview.3 du CCK, le dossier `LuaStubs/Common` est fourni avec pour seuls éléments le fichier `config.json` et un dossier `library` vide. LuaLS accède donc au dossier, mais n’y trouve que peu de définitions d’API, voire aucune. Pour connaître les API effectivement disponibles, consultez la [référence de l’API](/lua/api/) et le [catalogue des liaisons](/lua/api/bindings/).
:::

## Ouverture du dossier du projet [#open-the-project-not-the-file]

Dans VSCode, ouvrez le dossier du projet (le dossier parent d’`Assets`), même si le travail ne porte que sur un fichier `*.lua`. LuaLS lit dans ce dossier les paramètres de l’espace de travail dont dépendent l’autocomplétion et l’analyse du code.

## Création d’un script [#create-a-script]

Dans la fenêtre Project, faites un clic droit sur un dossier, puis sélectionnez *Create* > *CVR Lua Script*. Le fichier créé à partir du modèle du CCK contient deux fonctions vides, `Start()` et `Update()`. Poursuivez avec le guide du [premier script Lua](/lua/hello-world/).
