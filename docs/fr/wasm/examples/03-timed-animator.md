---
title: "03. Animation périodique"
description: Oscillation d’un Transform selon un axe réglable, avec des méthodes publiques pour piloter le mouvement en jeu.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Ce script déplace un composant `Transform` de part et d’autre de sa position initiale selon un mouvement sinusoïdal, suffisant pour faire flotter des objets saisissables, animer des plateformes qui montent et descendent ou donner un mouvement similaire à d’autres objets au repos. Des champs publics règlent l’amplitude, la fréquence et l’axe. Les méthodes `Play`, `Stop`, `SetAmplitude` et `SetFrequency` portent l’attribut `[ExternallyVisible]` et peuvent être associées à des boutons d’interface ou à des déclencheurs, ou être appelées par d’autres scripts. La position ne peut être modifiée que si la cible appartient au même contenu que le script (portée `Self`).

## Configuration de la scène [#scene-setup]

Associez le script `TimedAnimator` à un GameObject et ajoutez un `CCKWasmProjectDescriptor` sur la racine de contenu. Pour animer le GameObject qui porte le script, laissez le champ `Target` vide. Pour animer un GameObject enfant de la racine de contenu, faites glisser son composant Transform dans le champ.

## Code [#code]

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

Le champ `cachedAxis` évite de recalculer à chaque image la racine carrée (`sqrt`) utilisée par `axis.normalized`. Le champ `axis` reste public pour permettre son réglage dans l’Inspector, mais les modifications ne prennent effet qu’au prochain appel à `Play()`.

L’exemple complet figure dans `examples/03_TimedAnimator.cs`.

## Modèle d’autorisation [#permission-model]

| Appel | Propriétaire | Portée |
| --- | --- | --- |
| `Transform.localPosition` (lecture) | Tous | `Self` ou contenu externe |
| `Transform.localPosition` (écriture) | Tous | `Self` uniquement |
| `Time.time` | Tous | Toutes |

Les calculs de `Mathf.Sin` et de `Vector3.normalized` se font directement en C# dans le module invité, sans appel à l’hôte. Si le champ `Target` désigne un composant Transform extérieur au contenu du script, par exemple celui d’un autre prop ou d’un joueur, la première affectation lève l’exception `WasmAccessDeniedException`. La page [Autorisations](../permissions.md) explique pourquoi l’écriture est limitée à la portée `Self`.

## Position de référence dans `originLocalPosition` [#why-store-originlocalposition]

Sans ce champ, l’objet oscillerait autour de `(0,0,0)` dans le repère local. Le premier appel à `Start` mémorise la position définie dans l’éditeur pour qu’elle serve de centre au mouvement. L’attribut `[WasmSerialized]` permet de conserver cette position dans l’état sérialisé même si le champ est privé (voir [Sérialisation](../serialization.md)).

## Variantes de l’exemple [#things-to-try]

Pour déplacer l’objet en diagonale, donnez à `axis` la valeur `new Vector3(1f, 0f, 1f)`. Pour le faire pivoter, remplacez l’écriture dans `target.localPosition` par l’affectation `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Ajoutez l’attribut `[Range(0.1f, 5f)]` au champ `frequencyHz` pour le régler avec un curseur dans l’Inspector. L’attribut agit uniquement dans l’éditeur. Pour ajuster le mouvement pendant l’animation en jeu, reliez `SetAmplitude(float)` à un curseur de l’interface.
