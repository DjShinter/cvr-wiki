---
title: cvr.wiki
description: Un guide de référence non officiel pour créer du contenu dans ChilloutVR, des composants du CCK et des avatars aux scripts WASM et Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki est un guide de référence non officiel pour créer du contenu dans ChilloutVR, que vous prépariez un avatar, un prop, un monde ou un script. Les pages sont vérifiées avec le CCK actuel (4.0.3) et la version actuelle du jeu. Choisissez la rubrique qui correspond à votre projet.

## Rubriques

| Rubrique | Contenu |
|---------|--------|
| [ChilloutVR sous Linux](/linux/) | Solutions pour jouer et créer sous Proton, notamment en cas de problème avec les lecteurs vidéo, une mise à jour de yt-dlp, la VR ou le CCK. |
| [Journaux du jeu](/logs/) | Où trouver `Player.log`, comment l’ouvrir et quoi y chercher. Le journal de l’éditeur Unity sert à diagnostiquer les problèmes de compilation avec le CCK. |
| [Avatars](/avatars/) | Paramètres d’Animator, gestes des mains, emplacements de remplacement, suivi du visage via OSC, flux de paramètres et synchronisation des Advanced Avatar Settings. |
| [Composants du CCK](/cck/) | Les propriétés de chaque composant du CCK, son comportement en jeu et ses cas particuliers. |
| [Scripts Lua](/lua/) | L’environnement d’exécution Lua MoonSharp, avec ses variables globales, ses événements, ses liaisons, ses autorisations, des exemples et l’historique des modifications. |
| [Scripts WASM](/wasm/) | L’environnement d’exécution WASM en bac à sable, avec la référence de l’API, des exemples, des portages UdonSharp et le validateur. |

## Sources

Les pages sont vérifiées avec les paquets CCK et WASM CCK tels qu’ils sont distribués, ainsi qu’avec la version actuelle du jeu. Lorsque cela vous aide à retrouver la classe documentée, la page indique son nom dans le champ `source:`, par exemple `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`.

Ce site est indépendant d’Alpha Blend Interactive.
