---
title: "01. Bonjour le monde"
description: "Un script WASM minimal qui écrit dans le journal lors de Start, compte les images dans Update et écrit de nouveau dans le journal lors de OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Compilez ce premier script pour vérifier que la configuration fonctionne avant de passer à un script plus élaboré. Il écrit une ligne dans le journal du jeu au démarrage, une autre toutes les 60 images et une dernière à sa destruction. Il fonctionne dans un monde ou un prop.

## Configuration de la scène [#scene-setup]

1. Créez un GameObject vide dans le monde ou le prop (pour un prop, placez-le sous l’objet portant le composant `CVR Spawnable`).
2. Ajoutez-lui le composant `HelloWorld`.
3. Laissez le champ `Log Every N Frames` à `60` ou modifiez cette valeur.

## Code [#code]

Ce script fonctionne dans un monde ou un prop.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Le fichier [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs) est également disponible au téléchargement.

## Résultat attendu [#what-you-should-see]

Au chargement du contenu, le journal du jeu affiche `HelloWorld: script started.`, puis une ligne toutes les `logEveryNFrames` images, soit environ une fois par seconde à 60 images par seconde. Réglez le champ sur `0` ou une valeur négative pour désactiver les messages périodiques. À la destruction de l’objet, par exemple lors du déchargement du monde ou de la suppression du prop, le journal affiche `HelloWorld: script stopped.`

## Test en jeu [#test-it]

Utilisez Build & Test dans l’outil de compilation du CCK pour charger le monde dans ChilloutVR sur le client local. Dans la version actuelle du jeu, Build & Test ne permet pas de faire apparaître un prop (ChilloutVR affiche « Loading local test prop » et rien n’apparaît). Pour essayer le script dans un prop, envoyez celui-ci au service, puis faites-le apparaître. Ouvrez ensuite le journal comme indiqué dans [Journaux du jeu](/logs/) et recherchez `HelloWorld`. Les lignes du journal provenant de WASM ne portent aucun marqueur spécifique, d’où le nom du script au début des messages.

Si aucun message n’apparaît, vérifiez que le jeu utilise une branche avec prise en charge des scripts (public-scripting ou public-nightly) et recherchez dans le journal une exception survenue au moment du chargement du contenu.

## Fonctionnement [#walkthrough]

La déclaration `public int logEveryNFrames = 60;` définit un champ public. La valeur configurée dans l’Inspector est donc enregistrée lors de la compilation du contenu et utilisée au démarrage du script.

Dans la déclaration `[WasmSerialized] private int frames;`, le champ est privé et seul l’attribut permet d’enregistrer sa valeur. À chaque chargement du contenu, il reprend la valeur qu’il avait lors de la compilation. Aucune donnée n’est conservée d’une session à l’autre.

`Debug.Log` écrit dans le journal du jeu. La propriété `Time.time` correspond à celle de Unity, `Time.time`. Elle indique le nombre de secondes écoulées depuis le démarrage du jeu et ne vaut donc pas zéro au chargement du contenu.

## Types de contenu compatibles [#where-it-works]

Ce script fonctionne sans modification dans les mondes et les props. Sur un avatar, `Debug.Log` fonctionne, mais `Time.time` lève une exception dans la version actuelle du jeu, ce qui empêche l’écriture des messages périodiques. La page [Exemples dans le contexte d’un avatar](avatar/index.md) en explique les raisons.

## Variantes de l’exemple [#things-to-try]

Modifiez `logEveryNFrames` dans l’Inspector, recompilez le contenu et vérifiez que la nouvelle valeur est utilisée. Ajoutez `void OnEnable() => Debug.Log("Enabled");` et `void OnDisable() => Debug.Log("Disabled");`, puis activez et désactivez le GameObject pour observer leur exécution. Si le champ `logEveryNFrames` porte l’attribut `[NonWasmSerialized]`, la valeur de l’Inspector cesse d’être enregistrée et le script utilise la valeur par défaut définie dans le code.

La page [Événements](../events.md) répertorie les autres événements Unity à utiliser dans un script, et la page [Sérialisation](../serialization.md) détaille les règles d’utilisation des attributs.
