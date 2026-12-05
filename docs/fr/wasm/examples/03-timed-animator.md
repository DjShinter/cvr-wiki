---
title: "03. Animation périodique"
description: Un Transform oscille le long d’un axe configurable et se commande en jeu par des méthodes publiques.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Ce script fait osciller un `Transform` autour de sa position de départ suivant une sinusoïde. Vous pouvez vous en servir pour animer des objets saisissables qui flottent, des plateformes qui montent et descendent ou d’autres objets au repos. L’amplitude, la fréquence et l’axe sont des champs publics. Vous pouvez relier les méthodes `Play`, `Stop`, `SetAmplitude` et `SetFrequency`, marquées `[ExternallyVisible]`, à des boutons d’interface ou à des déclencheurs, ou les appeler depuis d’autres scripts. Vous pouvez modifier la position si la cible fait partie de votre propre contenu (portée `Self`).

## Configuration de la scène

Ajoutez le script `TimedAnimator` à un GameObject et placez un `CCKWasmProjectDescriptor` à la racine du contenu. Laissez le champ `Target` vide pour utiliser le Transform du GameObject qui porte le script, ou faites-y glisser le Transform d’un enfant de la racine de contenu.

## Code

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Le champ `cachedAxis` évite le calcul de `sqrt` dans `axis.normalized` à chaque image. `axis` reste public pour que vous puissiez le régler dans l’Inspector. La modification prend effet au prochain appel à `Play()`.

Le fichier source est `examples/03_TimedAnimator.cs`.

## Modèle d’autorisation

| Appel | Propriétaire | Portée |
| --- | --- | --- |
| `Transform.localPosition` (lecture) | Tous | `Self` ou contenu externe |
| `Transform.localPosition` (écriture) | Tous | `Self` uniquement |
| `Time.time` | Tous | Toutes |

`Mathf.Sin` et `Vector3.normalized` s’exécutent en C# dans le module invité, sans appel à l’hôte. Si vous faites glisser dans `Target` un Transform appartenant à un autre contenu (un autre prop, un joueur), la première affectation lève `WasmAccessDeniedException`. La page [Autorisations](../permissions.md) explique pourquoi les écritures exigent la portée `Self`.

## Pourquoi mémoriser `originLocalPosition`

Ce champ permet de faire osciller l’objet autour de la position où vous l’avez placé dans l’éditeur. Sans lui, le mouvement serait centré sur `(0,0,0)` dans le repère local. Le premier appel à `Start` relève la position initiale. `[WasmSerialized]` conserve ce champ privé dans l’état sérialisé (voir la raison dans [Sérialisation](../serialization.md)).

## À essayer

Réglez `axis` sur `new Vector3(1f, 0f, 1f)` pour obtenir un déplacement en diagonale. Vous pouvez aussi remplacer l’écriture dans `target.localPosition` par une rotation avec `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Ajoutez `[Range(0.1f, 5f)]` à `frequencyHz` pour obtenir un curseur dans l’Inspector. Cet attribut agit uniquement dans l’éditeur. Reliez `SetAmplitude(float)` à un curseur de l’interface pour ajuster le mouvement en jeu.
