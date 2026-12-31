---
title: Premiers pas avec WASM
description: 'Écriture, compilation et exécution d’un premier script WASM dans ChilloutVR pour inscrire le message « Hello, world! » dans le journal du jeu.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Ce guide présente les étapes nécessaires pour créer un `WasmBehaviour` à partir d’un script vide, l’ajouter à un objet dans un monde, compiler le contenu avec Build & Test et retrouver le message du script dans le journal du jeu. Pour qui a déjà écrit un script Unity, la procédure prend quelques minutes, auxquelles s’ajoute le téléchargement initial des outils.

## Prérequis [#what-you-need]

ChilloutVR doit être sur la branche bêta public-scripting (public-nightly fonctionne aussi). Sur la branche par défaut, le jeu retire les scripts WASM de tous les mondes, props et avatars qu’il charge, si bien qu’aucun script WASM ne s’exécute. Le projet Unity doit contenir le CCK de ChilloutVR et son paquet d’écriture de scripts WASM. Il faut utiliser une version de l’éditeur comprise entre 2021.3.19f1 et 2022.3.61f1 sous Windows ou Linux, avec Windows comme plateforme cible. Le CCK refuse les versions de l’éditeur en dehors de cet intervalle avec le message « Unity version '...' is not supported. » Sous Linux, ajoutez Windows Build Support comme indiqué sur la page [Linux](/linux). Le CCK WASM est encore en phase de test privé et son API continue d’évoluer d’une version à l’autre.

La première compilation télécharge les outils du compilateur, ce qui nécessite une connexion Internet et quelques minutes d’attente. Les compilations suivantes ne prennent que quelques secondes.

## Étape 1. Création du script [#step-1-create-the-script]

Dans la fenêtre Project, choisissez Create > CVR Wasm Behavior (C#), puis nommez le fichier `HelloWorld`. Ouvrez-le et ajoutez à `Start` un appel de journalisation.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Trois éléments du modèle sont importants. `using WasmScripting;` donne accès à `WasmBehaviour` et aux attributs. `: WasmBehaviour` remplace `MonoBehaviour`, que les scripts ne peuvent pas utiliser. Le mot-clé `partial` est obligatoire, car la compilation génère l’autre partie de la classe. Le préfixe `[HelloWorld]` permet de retrouver facilement le message dans le journal, qui n’indique pas quel script a écrit chaque ligne.

## Étape 2. Ajout du script au contenu [#step-2-put-it-in-your-content]

Utilisez un monde pour le premier essai. Dans la version actuelle du jeu, Build & Test ne fait pas apparaître les props (ChilloutVR affiche « Loading local test prop » et rien n’apparaît) et les scripts d’avatar lèvent une exception lors de presque tous les appels (voir [Scripts d’avatar](permissions.md#avatar-scripts)). Pour essayer un script de prop, envoyez le prop puis faites-le apparaître en jeu.

1. Sélectionnez un objet dans la scène du monde. Un objet vide suffit.
2. Dans la fenêtre Inspector, choisissez Add Component, recherchez `HelloWorld` et ajoutez le composant.

Aucune autre configuration n’est nécessaire. Le CCK repère le script à la compilation.

## Étape 3. Compilation et essai [#step-3-build-and-test]

1. Ouvrez le panneau de contrôle du CCK et sélectionnez le monde.
2. Choisissez le mode de compilation Local Test et cliquez sur Build & Test.
3. Lors de la première compilation, attendez que la barre de progression affiche successivement « Installing .NET SDK », « Installing WASI SDK » et « Installing CCK Wasm Module ». L’étape « Compiling Wasm » suit, puis ChilloutVR démarre avec le contenu.

En cas d’échec de la compilation, les lignes rouges dans la fenêtre Console de Unity en indiquent la cause. La page [Chaîne de compilation](build-pipeline.md#where-build-errors-appear) explique comment les interpréter.

## Étape 4. Consultation du journal [#step-4-find-your-message]

Il n’est pas nécessaire de rejoindre une instance. ChilloutVR quitte l’instance en cours et charge le monde dans une instance de test locale où le joueur est seul, en affichant « Loading local test world ». Le script exécute `Start` dès que le monde est chargé. Ouvrez le journal du jeu et recherchez `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

Sous Windows, le journal est le fichier `Player.log` dans `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Sous Proton, il se trouve dans le même dossier à l’intérieur du préfixe Proton du jeu, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. En jeu, Settings > Support > Open Logs Folder ouvre ce dossier. Le jeu crée un nouveau journal à chaque lancement. Consultez-le avant de redémarrer. La page [Erreurs de compilation et débogage](errors-and-debugging.md) détaille la lecture du journal.

## Ressources complémentaires [#what-to-read-next]

La page [Écriture d’un script WASM](authoring.md) décrit les règles applicables aux classes de script et les interactions entre scripts. La page [Événements](events.md) recense tous les événements que le script peut traiter, comme `Update`, `OnPlayerJoined` et les événements de déclenchement. La page [Accès des scripts aux objets](permissions.md) explique pourquoi certains appels lèvent une exception. La page [Cycle de vie d’un script](runtime-lifecycle.md) précise à quel moment et sur quels clients le code s’exécute.

Les [exemples](/wasm/examples/) vont de ce premier script à un système de course complet. La page [Dépannage](troubleshooting.md) couvre les problèmes courants lors d’un premier essai, comme une première compilation qui semble bloquée, un type accepté par le compilateur de Unity mais refusé par la compilation WASM ou un script qui compile sans produire d’effet.
