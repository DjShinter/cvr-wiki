---
title: "Premiers pas avec Lua"
description: "Configurez un projet CCK pour modifier vos scripts Lua pour ChilloutVR dans VSCode avec l’extension LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Les scripts Lua pour ChilloutVR sont des fichiers texte. Le CCK prend en charge VSCode avec l’extension `sumneko.lua` (LuaLS). Installez les deux, puis lancez *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* dans Unity une fois par projet.

## Installer les outils

1. Préparez un projet CCK fonctionnel dans Unity.
2. Installez [Visual Studio Code](https://code.visualstudio.com/) et l’extension [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configurer le projet

Cette configuration se fait une seule fois par projet.

1. Fermez toutes les fenêtres de VSCode pour éviter que l’éditeur écrase le fichier de paramètres en cours de modification.
2. Dans l’éditeur Unity, lancez *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Cette commande ajoute le dossier `LuaStubs/Common` du CCK au paramètre `Lua.workspace.library` dans le fichier `.vscode/settings.json` du projet. Une coche apparaît dans le menu lorsque le projet est configuré. Si vous relancez la commande, elle retire l’entrée. Après la configuration, le CCK vous propose d’ouvrir la page de l’extension et la documentation Lua.

:::note
Dans CCK 4.0.2 Preview.3, le dossier `LuaStubs/Common` contient seulement le fichier `config.json` et un dossier `library` vide. LuaLS accède donc au dossier, avec peu ou pas de définitions d’API. Pour savoir ce que vous pouvez appeler, consultez la [référence de l’API](/lua/api/) et le [catalogue des liaisons](/lua/api/bindings/).
:::

## Ouvrir le dossier du projet

Dans VSCode, ouvrez le dossier du projet (le dossier parent d’`Assets`) avant d’ouvrir vos fichiers `*.lua`. LuaLS y lit les paramètres de l’espace de travail, dont il a besoin pour l’autocomplétion et l’analyse du code.

## Créer un script

Dans la fenêtre Project, faites un clic droit sur un dossier et choisissez *Create* > *CVR Lua Script*. Le CCK crée le fichier à partir de son modèle, avec les fonctions `Start()` et `Update()` vides. Poursuivez avec [Votre premier script](/lua/hello-world/).
