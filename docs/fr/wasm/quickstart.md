---
title: Premiers pas avec WASM
description: 'Création, compilation et exécution d’un premier script WASM pour CVR qui écrit « Hello, world! » dans le journal.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Ce guide explique comment écrire et exécuter un premier script WASM dans CVR. La procédure commence par l’installation du paquet CCK Wasm et l’ajout d’un `CCKWasmProjectDescriptor` à la racine du contenu. Elle se poursuit par l’écriture d’un `WasmBehaviour` qui affiche « Hello, world! » dans le journal, puis par la compilation et l’envoi du contenu. L’ensemble prend moins de cinq minutes pour qui a déjà écrit un script Unity.

## Prérequis [#what-you-need]

Le projet doit utiliser la version de Unity qui correspond au CCK de CVR et contenir le paquet `CVR.CCK.Wasm`. La première compilation requiert une connexion Internet, car la chaîne de compilation télécharge la préversion du SDK .NET 10, le SDK WASI 25 et le module WASM 0.0.86 du CCK dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application.

## Disponibilité de WASM [#status]

Les scripts WASM fonctionnent déjà en jeu sur la branche public-scripting, qui suit la version stable, ainsi que sur public-nightly. Le CCK WASM nécessaire à leur compilation est encore en phase de test privé, sur invitation. À terme, WASM doit remplacer Lua pour l’écriture de scripts dans CVR.

## Étape 1. Création du script [#step-1-create-the-script]

Dans Unity, choisissez `Assets > Create > CVR Wasm Behavior (C#)`, puis nommez le fichier `HelloWorld.cs`. Unity crée le script à partir du modèle ci-dessous.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Le tableau précise le rôle des trois éléments essentiels du modèle.

| Élément | Rôle |
| --- | --- |
| `using WasmScripting;` | Cet espace de noms contient `WasmBehaviour` et les attributs de sérialisation. |
| `: WasmBehaviour` | Tout script WASM doit passer par cette classe pour hériter de `MonoBehaviour`. |
| `partial` | Ce mot-clé est obligatoire. Le générateur de sérialisation produit une autre partie de la classe à la compilation. |

## Étape 2. Écriture d’un message dans le journal [#step-2-say-hello]

Dans `Start()`, ajoutez l’appel qui écrit le message dans le journal.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

La méthode `Debug.Log(string)` utilise le système de journalisation de CVR. Le message s’affiche ainsi dans la fenêtre Console de Unity en Play Mode et dans le journal de CVR en jeu.

## Étape 3. Ajout du script à un GameObject [#step-3-attach-to-a-gameobject]

1. Ajoutez un cube à la scène avec `GameObject > 3D Object > Cube`.
2. Sélectionnez le cube.
3. Dans la fenêtre Inspector, cliquez sur Add Component, recherchez `HelloWorld` et ajoutez le composant.

## Étape 4. Ajout du descripteur de contenu [#step-4-wire-a-content-descriptor]

Le GameObject racine de l’avatar, du prop ou du monde doit porter un `CCKWasmProjectDescriptor`. Pour un premier essai, utilisez un prop ou un monde. Dans le client actuel, un script d’avatar lève une exception à chaque appel soumis à un contrôle d’accès, ce qui concerne la quasi-totalité des appels à Unity (voir [Autorisations](permissions.md#layer-2-the-script-context)). Comme `Debug.Log` est dispensée de ce contrôle, cet exemple fonctionnerait également sur un avatar, mais les appels ajoutés par la suite risquent d’échouer.

1. Sélectionnez le GameObject racine du contenu.
2. Dans la fenêtre Inspector, choisissez Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Conservez les valeurs par défaut, puisque le processeur de compilation repère automatiquement les composants `WasmBehaviour`.

Si le GameObject `HelloWorld` ne figure pas déjà parmi les enfants de la racine du contenu, placez-le à cet endroit.

## Étape 5. Compilation du contenu [#step-5-build]

Suivez la procédure habituelle du CCK. Pour un prop, sélectionnez le composant `CVRSpawnable` et cliquez sur Upload. Pour un avatar ou un monde, utilisez le bouton d’envoi correspondant. Lors de la première compilation, les barres de progression `Installing .NET SDK` et `Installing WASI SDK` s’affichent dans la fenêtre Console de Unity pendant les quelques minutes que dure l’installation. Une fois celle-ci terminée, la chaîne de compilation utilise les outils en cache et les compilations suivantes ne prennent que quelques secondes.

Le CCK écrit le module compilé dans `Assets/WasmModule.wasm` et ajoute à la racine du contenu un `WasmVMAnchor` qui référence ce module.

## Étape 6. Consultation du journal [#step-6-see-the-log]

Lorsqu’un joueur rejoint une instance où le contenu compilé est présent, CVR charge le module WASM et déclenche `Start`. Le message ci-dessous devrait alors apparaître dans le journal du client ou, pour un essai en Play Mode, dans la fenêtre Console de Unity.

```text
Hello, world!
```

## Pages connexes [#what-to-read-next]

La page [Écriture d’un script WASM](authoring.md) détaille la procédure complète, les attributs de sérialisation et les champs du descripteur. Le catalogue des [événements](events.md) répertorie ceux que le script peut gérer (`Update`, `OnPlayerJoined`, événements de déclenchement, etc.), et la page [Autorisations](permissions.md) explique pourquoi certains appels lèvent une exception et comment organiser le code pour qu’il fonctionne dans le bac à sable.

Les [exemples](/wasm/examples/) abordent progressivement les éléments d’un système de course complet. La page [Performances](performance.md) explique comment préserver les performances d’un script à mesure qu’il s’étoffe.

## Dépannage du premier script [#if-something-went-wrong]

La page [Dépannage](troubleshooting.md) traite des problèmes courants lors d’un premier essai, du téléchargement bloqué à la première compilation jusqu’au script qui compile sans produire d’effet ni signaler d’erreur. Elle couvre aussi l’erreur `error CS0103` sur un type qui semble importé et l’exception `WasmAccessDeniedException`.
