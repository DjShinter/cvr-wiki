---
title: "03. Animation périodique"
description: Oscillation d’un Transform selon un axe réglable, avec des méthodes publiques pour piloter le mouvement en jeu.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Ce script déplace un composant `Transform` selon une sinusoïde autour de sa position initiale. Ce mouvement suffit pour faire flotter des objets saisissables, faire osciller des plateformes ou animer d’autres objets au repos. L’amplitude, la fréquence et l’axe se règlent dans l’Inspector. Les méthodes `Play`, `Stop`, `SetAmplitude` et `SetFrequency` portent l’attribut `[ExternallyVisible]` et peuvent être appelées depuis des boutons d’interface, un composant `CVR Interactable` ou d’autres scripts. Le script fonctionne dans un monde ou un prop.

## Configuration de la scène [#scene-setup]

1. Ajoutez le composant `TimedAnimator` à un GameObject dans le monde ou le prop.
2. Laissez le champ `Target` vide pour déplacer ce GameObject, ou faites-y glisser un autre composant Transform appartenant au même monde ou prop.
3. Réglez les champs `Axis`, `Amplitude` (en mètres) et `Frequency Hz`, puis décochez `Auto Start` si le mouvement doit démarrer par l’action d’un bouton.
4. Si nécessaire, associez des boutons à `Play` et `Stop` dans leurs listes On Click (), comme dans [02. Compteur de clics](02-click-counter.md).

## Code [#code]

Ce script fonctionne dans un monde ou un prop.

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

Le fichier [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs) est également disponible au téléchargement.

Le champ `cachedAxis` évite de normaliser l’axe à chaque image. Le champ `axis` reste public afin de pouvoir le régler dans l’Inspector, mais une modification ne prend effet qu’au prochain appel à `Play()`.

## Position de référence dans `originLocalPosition` [#why-store-originlocalposition]

Sans ce champ, l’objet oscillerait autour de `(0,0,0)` dans le repère local, au lieu d’osciller autour de la position définie dans l’éditeur. La mémorisation de la position initiale dans `Start` permet de respecter ce placement. L’attribut `[WasmSerialized]` indique simplement que la valeur du champ lors de la compilation est enregistrée. Le script repart de cette valeur à chaque chargement (voir les règles dans [Sérialisation](../serialization.md)).

## Types de contenu compatibles [#where-it-works]

La lecture d’un Transform fonctionne sur n’importe quel objet, mais l’écriture dans `localPosition` ne fonctionne que sur les objets appartenant au contenu propre au script. Pour un script de monde, il s’agit des objets de la scène du monde et, pour un script de prop, des objets sous le prop. Si le champ `Target` désigne un Transform appartenant à un autre contenu, par exemple le prop d’un autre joueur ou un avatar, la première écriture lève une exception indiquant que la cible ne fait pas partie du contenu propre au script. L’erreur apparaît dans le journal du jeu. `Mathf.Sin` et les calculs vectoriels s’exécutent dans le script et fonctionnent partout. `Time.time` fonctionne dans les mondes et les props. Sur un avatar, `Time.time` et les appels au Transform lèvent des exceptions dans la version actuelle du jeu ([Exemples dans le contexte d’un avatar](avatar/index.md)).

Chaque client exécute sa propre copie du script. Le mouvement n’est donc pas synchronisé entre les joueurs. La sinusoïde démarre au chargement du contenu chez chaque joueur, si bien que deux joueurs peuvent voir l’objet à des positions différentes le long de celle-ci. Cela ne pose généralement pas de problème dans un monde. Si la synchronisation importe, pilotez la phase du mouvement à partir d’une valeur partagée transmise sur le [réseau](../networking.md).

## Test en jeu [#test-it]

Utilisez Build & Test dans l’outil de compilation du CCK et observez le mouvement de l’objet. Si des boutons ont été associés au script, appuyez sur Stop pour ramener l’objet à sa position de départ et sur Play pour relancer le mouvement.

## Variantes de l’exemple [#things-to-try]

Donnez à `axis` la valeur `new Vector3(1f, 0f, 1f)` pour déplacer l’objet en diagonale, ou remplacez l’écriture dans `target.localPosition` par une rotation avec `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Ajoutez `[Range(0.1f, 5f)]` à `frequencyHz` pour obtenir un curseur dans l’Inspector (l’attribut agit uniquement dans l’éditeur. Les attributs `[Header]` et `[Tooltip]` fonctionnent aussi, mais `[Min]` et `[TextArea]` provoquent une erreur de compilation avec le module actuel du CCK). Associez `SetAmplitude(float)` à un curseur de l’interface pour régler le mouvement en direct.
