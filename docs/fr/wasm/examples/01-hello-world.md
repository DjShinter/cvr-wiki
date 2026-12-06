---
title: "01. Bonjour le monde"
description: "Un premier script WASM qui compte les images dans Update et consigne son démarrage dans Start, puis son arrêt dans OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Avant de développer un script plus complet, compilez cet exemple pour vérifier le fonctionnement de la chaîne d’outils. Dérivé de `WasmBehaviour`, le script écrit dans le journal avec `Debug.Log`, lit `Time.time` et sérialise un champ `int` privé. Ces opérations sont toutes autorisées dans les scripts de monde et de prop.

## Configuration de la scène [#scene-setup]

Créez un GameObject sous la racine de contenu et ajoutez un `CCKWasmProjectDescriptor` sur cette racine. Associez le script `HelloWorld` au GameObject ou ajoutez-le à la liste `includedScripts` du descripteur.

## Code [#code]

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

L’exemple complet figure dans `examples/01_HelloWorld.cs`.

## Résultat attendu [#what-to-look-for]

Au chargement du contenu, la console de scripts affiche `HelloWorld: script started.`, puis une nouvelle ligne toutes les `logEveryNFrames` images. Par défaut, l’intervalle est de 60 images, soit environ une seconde à 60 images par seconde. Pour désactiver les messages périodiques, réglez l’intervalle sur `0` ou sur une valeur négative. Lorsque l’instance est libérée, par exemple à la suite d’une téléportation ou du déchargement du monde, la console affiche `HelloWorld: script stopped.`

## Fonctionnement [#walkthrough]

Le champ déclaré par `public int logEveryNFrames = 60;` est public, ce qui suffit pour qu’il soit sérialisé par défaut et modifiable dans l’Inspector de Unity.

Dans la déclaration `[WasmSerialized] private int frames;`, c’est l’attribut qui permet de sérialiser le champ malgré sa visibilité privée. Le module intègre la valeur du champ à la compilation, puis le compteur reprend cette valeur à chaque rechargement du contenu.

Dans le jeu, la liaison `Debug.Log` est écrite à la main (`DebugLinks`) et alimente le journal de CVR. La propriété `Time.time`, exposée en lecture seule par une liaison, renvoie le temps écoulé en secondes depuis le chargement de la scène.

## Modèle d’autorisation [#permission-model]

`Debug.Log` s’exécute sans contrôle d’accès, tandis que `Time.time` effectue un contrôle qui accepte tous les propriétaires et toutes les cibles. Le script `HelloWorld` fonctionne donc aussi bien dans les mondes que dans les props. La page [Contexte d’avatar](avatar/index.md) présente les conditions de prise en charge propres aux scripts d’avatar dans la version actuelle.

## Variantes de l’exemple [#things-to-try]

Une fois le script opérationnel, modifiez `logEveryNFrames` dans l’Inspector, puis recompilez le contenu pour vérifier que la nouvelle valeur est prise en compte. Pour suivre les activations et les désactivations, ajoutez `void OnEnable() => Debug.Log("Enabled");` et `void OnDisable() => Debug.Log("Disabled");`. Si le champ `logEveryNFrames` porte ensuite l’attribut `[NonWasmSerialized]`, les changements effectués dans l’Inspector cessent de se répercuter en jeu.

Les autres événements Unity utilisables dans le script sont répertoriés dans [Événements](../events.md), et les règles d’utilisation des attributs figurent dans [Sérialisation](../serialization.md).
