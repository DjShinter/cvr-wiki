---
title: Premiers pas
description: 'Écrivez, compilez et exécutez votre premier script WASM pour CVR, qui affiche "Hello, world!" dans le journal.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Dans ce guide, vous partez de zéro pour faire tourner un script WASM dans CVR. Vous installez le paquet CCK Wasm, ajoutez un `CCKWasmProjectDescriptor` à la racine de votre contenu, puis écrivez un `WasmBehaviour` qui affiche "Hello, world!" dans le journal avant de compiler et d’envoyer le contenu. Si vous avez déjà écrit un script Unity, comptez moins de cinq minutes.

## Prérequis

Utilisez la version de Unity qui correspond au CCK de CVR et importez le paquet `CVR.CCK.Wasm` dans votre projet. Une connexion Internet est nécessaire à la première compilation. La chaîne de compilation télécharge la préversion du SDK .NET 10, le SDK WASI 25 et le module WASM 0.0.86 du CCK dans `ChilloutVR/CVRBuildTools/`, sous le dossier local de données d’application.

## État actuel

Les scripts WASM fonctionnent déjà en jeu sur la branche public-scripting, qui suit la version stable, et sur public-nightly. Le CCK WASM nécessaire à leur compilation est encore en test privé, sur invitation. À terme, ce système doit remplacer les scripts Lua de CVR.

## Étape 1, créer le script

Dans Unity, choisissez `Assets > Create > CVR Wasm Behavior (C#)` et nommez le fichier `HelloWorld.cs`. Vous obtenez ce modèle.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Trois éléments du modèle sont nécessaires ici.

| Élément | Rôle |
| --- | --- |
| `using WasmScripting;` | Cet espace de noms contient `WasmBehaviour` et les attributs de sérialisation. |
| `: WasmBehaviour` | Tout script WASM doit passer par cette classe pour hériter de `MonoBehaviour`. |
| `partial` | Ce mot-clé est obligatoire. Le générateur de sérialisation produit une autre partie de la classe à la compilation. |

## Étape 2, écrire dans le journal

Ajoutez un appel de journalisation dans `Start()`.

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

`Debug.Log(string)` est relié au système de journalisation de CVR. Le message apparaît dans la console Unity en Play Mode et dans le journal de CVR en jeu.

## Étape 3, ajouter le script à un GameObject

1. Ajoutez une primitive à la scène avec `GameObject > 3D Object > Cube`.
2. Sélectionnez-la.
3. Dans l’Inspector, cliquez sur Add Component, recherchez `HelloWorld` et ajoutez-le.

## Étape 4, ajouter un descripteur de contenu

Le GameObject à la racine de votre contenu (avatar, prop ou monde) doit porter un `CCKWasmProjectDescriptor`. Utilisez un prop ou un monde pour votre premier essai. Dans le client actuel, les scripts d’avatar lèvent une exception à chaque appel soumis à un contrôle d’accès, ce qui couvre presque tous les appels Unity (voir [Autorisations et contrôle d’accès](permissions.md#layer-2-the-script-context)). `Debug.Log` échappe au contrôle d’accès. Cet exemple fonctionnerait donc aussi sur un avatar, mais les appels que vous ajouterez ensuite risquent d’échouer.

1. Sélectionnez la racine du contenu.
2. Choisissez Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Gardez les valeurs par défaut. Le processeur de compilation repère automatiquement vos composants `WasmBehaviour`.

Si votre GameObject `HelloWorld` se trouve ailleurs dans la scène, placez-le sous la racine du contenu.

## Étape 5, compiler

Suivez la procédure habituelle du CCK. Pour un prop, sélectionnez le `CVRSpawnable` et cliquez sur Upload. Pour un avatar ou un monde, utilisez le bouton d’envoi correspondant. À la première compilation, la console Unity affiche les barres de progression `Installing .NET SDK` et `Installing WASI SDK`. Cette installation prend quelques minutes et ne se fait qu’une fois. Ensuite, la chaîne de compilation utilise le cache et la compilation se termine en quelques secondes.

Le module compilé est écrit dans `Assets/WasmModule.wasm`. Un `WasmVMAnchor` qui le référence est ajouté à la racine du contenu.

## Étape 6, consulter le journal

Lorsque vous rejoignez une instance où le contenu compilé est chargé, CVR charge le module WASM et déclenche `Start`. Le journal du client, ou la console Unity si vous testez en Play Mode, devrait afficher ce message.

```text
Hello, world!
```

## Pour aller plus loin

[Écrire un script WASM](authoring.md) détaille la procédure complète, les attributs de sérialisation et les champs du descripteur. La page [Événements](events.md) recense les autres événements que vous pouvez gérer (`Update`, `OnPlayerJoined`, événements de déclenchement, etc.). La page [Autorisations et contrôle d’accès](permissions.md) explique pourquoi certains appels lèvent une exception et comment organiser votre code en tenant compte du bac à sable.

Les [Exemples](/wasm/examples/) vous guident pas à pas jusqu’à un système de course complet. La page [Performances](performance.md) montre comment garder votre script rapide à mesure qu’il s’étoffe.

## En cas de problème

La page [Dépannage](troubleshooting.md) couvre les problèmes courants lors d’un premier essai, dont le téléchargement bloqué à la première compilation, l’erreur `error CS0103` sur un type qui semble importé, l’exception `WasmAccessDeniedException` et le cas d’un script qui compile sans produire d’effet ni d’erreur.
