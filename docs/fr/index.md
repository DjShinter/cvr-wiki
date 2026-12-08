---
title: cvr.wiki
description: Guide indépendant de la création de contenu pour ChilloutVR, consacré aux composants du CCK, aux avatars et aux scripts WASM et Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki est une référence non officielle consacrée à la création d’avatars, de props, de mondes et de scripts pour ChilloutVR. Le contenu des pages est vérifié avec la version actuelle du CCK (4.0.3) et celle du jeu. Ouvrez la rubrique qui correspond au projet en cours.

## Rubriques [#sections]

| Rubrique | Contenu |
|---------|--------|
| [ChilloutVR sous Linux](/linux/) | Solutions pour jouer et créer sous Proton, notamment en cas de problème avec les lecteurs vidéo, une mise à jour de yt-dlp, la VR ou le CCK. |
| [Journaux du jeu](/logs/) | Où trouver `Player.log`, comment l’ouvrir et quoi y chercher. Le journal de l’éditeur Unity sert à diagnostiquer les problèmes de compilation avec le CCK. |
| [Avatars](/avatars/) | Paramètres d’Animator, gestes des mains, emplacements de remplacement, suivi du visage via OSC, flux de paramètres et synchronisation des Advanced Avatar Settings. |
| [Composants du CCK](/cck/) | Les propriétés de chaque composant du CCK, son comportement en jeu et ses cas particuliers. |
| [Scripts Lua](/lua/) | L’environnement d’exécution Lua MoonSharp, avec ses variables globales, ses événements, ses liaisons, ses autorisations, des exemples et l’historique des modifications. |
| [Scripts WASM](/wasm/) | L’environnement d’exécution WASM en bac à sable, avec la référence de l’API, des exemples, des portages UdonSharp et le validateur. |

## Sources [#sources]

La vérification s’appuie sur les paquets CCK et WASM CCK tels qu’ils sont distribués, ainsi que sur la version actuelle du jeu. Lorsqu’il est utile de pouvoir retrouver la classe décrite, la page en indique le nom dans son champ `source:`, par exemple `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`.

cvr.wiki n’est affilié ni à Disconeering LLC, la société responsable de ChilloutVR, ni à la ChilloutVR Team.
