---
title: "01. Bonjour le monde"
description: "Un script WASM minimal qui écrit dans le journal dans Start, compte les images dans Update et écrit de nouveau dans OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Compilez d’abord ce script pour vérifier que votre chaîne d’outils fonctionne avant d’écrire le vôtre. Il hérite de `WasmBehaviour`, écrit dans le journal via `Debug.Log`, lit `Time.time` et sérialise un `int` privé. Toutes ces opérations sont autorisées dans les scripts de monde et de prop.

## Configuration de la scène

Placez un GameObject sous la racine de votre contenu et ajoutez un `CCKWasmProjectDescriptor` à la racine. Ajoutez le script `HelloWorld` au GameObject ou inscrivez-le dans `includedScripts` sur le descripteur.

## Code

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

Le fichier source est `examples/01_HelloWorld.cs`.

## Résultat attendu

Une fois le contenu chargé, la console de scripts affiche `HelloWorld: script started.`, puis une ligne toutes les `logEveryNFrames` images (60 par défaut, soit environ une fois par seconde à 60 images par seconde). Réglez cette valeur sur `0` ou moins pour désactiver les messages périodiques. Lorsque l’instance est libérée, par exemple si vous vous téléportez ailleurs ou si le monde se décharge, la console affiche `HelloWorld: script stopped.`

## Fonctionnement

`public int logEveryNFrames = 60;` déclare un champ public. Il est donc sérialisé par défaut et modifiable dans l’Inspector de Unity.

`[WasmSerialized] private int frames;` déclare un champ privé. Seul l’attribut permet de le sérialiser. La valeur au moment de la compilation est intégrée au module. Si le contenu est rechargé, le compteur repart de cette valeur.

`Debug.Log` est une liaison écrite à la main dans le jeu (`DebugLinks`) qui écrit dans le journal de CVR. `Time.time` est une propriété exposée en lecture seule qui renvoie le nombre de secondes écoulées depuis le chargement de la scène.

## Modèle d’autorisation

`Debug.Log` ne fait aucun contrôle d’accès. Le contrôle effectué par `Time.time` accepte tous les propriétaires et toutes les cibles. `HelloWorld` fonctionne donc dans les mondes et les props. Pour connaître l’état actuel de la prise en charge des scripts d’avatar, consultez [Contexte d’avatar](avatar/index.md).

## À essayer

Une fois que le script fonctionne, modifiez `logEveryNFrames` dans l’Inspector et vérifiez que la nouvelle compilation prend la valeur en compte. Vous pouvez aussi ajouter `void OnEnable() => Debug.Log("Enabled");` et `void OnDisable() => Debug.Log("Disabled");` pour observer l’activation et la désactivation. Si vous marquez ensuite `logEveryNFrames` avec `[NonWasmSerialized]`, les modifications faites dans l’Inspector ne se répercutent plus en jeu.

La page [Événements](../events.md) répertorie les autres événements Unity que vous pouvez ajouter. La page [Sérialisation](../serialization.md) décrit les règles des attributs.
