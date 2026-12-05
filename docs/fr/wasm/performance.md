---
title: Performances
description: "Accélérez vos scripts WASM dans CVR en limitant les appels entre la VM et l’hôte, en gardant les valeurs lues en mémoire et en évitant les allocations à chaque image."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Dans un script WASM de CVR, le coût principal vient des échanges entre le module invité et l’hôte. Chaque appel à Unity ou à CVR passe par les liaisons, qui convertissent les données pour les transférer. En comparaison, les opérations internes au module invité (`Mathf`, `Vector3` ou LINQ sur ses propres collections) coûtent peu. Gardez les valeurs lues en mémoire, utilisez les appels groupés quand ils existent et évitez les allocations dans le code exécuté à chaque image.

## Coût des échanges avec l’hôte

Un appel à l’API Unity ou CVR suit à peu près ces étapes.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Chaque aller-retour coûte du temps, entièrement imputé au budget de calcul de la VM. Pour les props et les avatars, ce budget est plafonné à 50 ms par appel et à 50 ms par seconde. Pour les mondes, il est plafonné à 200 ms par appel et à 200 ms par seconde. Si un script consomme son budget plus vite que la réserve ne se reconstitue, il finit par ne disposer que du minimum par appel (2 ms ou 10 ms). La page [Limites](limits.md#compute-budget) détaille ce budget.

## Gardez les valeurs lues en mémoire

Chaque lecture d’une propriété sur l’hôte impose un aller-retour. Lisez-la une fois dans une variable locale et réutilisez cette valeur.

### À éviter

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### À privilégier

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Conservez les valeurs aussi longtemps qu’elles restent valides.

| Quand | Valeurs à conserver |
|-------|---------------|
| Une fois dans Start | Les références aux composants qui appartiennent au script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), le `transform` de sa propre racine et la position initiale. |
| Une fois par événement | Les références utiles au seul traitement de cet événement (le `gameObject` du collider, la référence à l’avatar d’un joueur). |
| Jamais dans Update | Évitez de refaire des recherches du type `GameObject.Find` à chaque image. |

## Utilisez des appels groupés

Un seul appel qui transmet toutes les données coûte moins cher que plusieurs appels qui franchissent chacun la frontière avec l’hôte pour transférer une valeur.

| Appels séparés | Appel groupé |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Appels répétés à `Material.SetFloat`, `SetColor` ou `SetVector` | Préparez un `MaterialPropertyBlock` et appliquez-le en une fois avec `Renderer.SetPropertyBlock`. |
| Lectures ou écritures élément par élément sur un grand tableau | Un seul appel à `ReadBlock` ou `WriteBlock` avec un `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Lisez `a.position` une fois dans un `Vector3` local. |

Avant d’accéder à chaque propriété séparément, cherchez une variante groupée dans la [référence de l’API](/wasm/api/).

## Faites les calculs dans le module invité

Le code en C# pur s’exécute entièrement dans le module WASM, sans appel hôte et à la vitesse de .NET compilé en AOT. Cela couvre les calculs, la manipulation de chaînes, le tri, l’analyse de données et LINQ sur les collections du module. Lisez une fois les valeurs nécessaires, traitez-les dans le module invité et écrivez le résultat en une fois.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Voici la version qui revient vers l’hôte pour chaque composante.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Surveillez les allocations à chaque image

Chaque `new T[]`, chaque interpolation de `string` et chaque appel LINQ à `.ToArray()` alloue de la mémoire. Le ramasse-miettes tourne sur l’unique fil d’exécution du module invité. S’il prend trop de temps, l’appel peut atteindre la limite fixée par l’interruption par époque.

### Allocations à éviter dans `Update` et `FixedUpdate`

| Code | Coût |
|------|------|
| `$"{a} / {b}"` | L’interpolation de chaînes alloue de la mémoire. Limitez les mises à jour de l’affichage tête haute à environ 10 Hz (voir [04. Course sur plusieurs tours](examples/04-racing-system.md)). |
| `list.ToArray()` ou `list.ToList()` | Alloue de la mémoire. |
| `new` sur un type référence | Alloue de la mémoire. Préférez les structures, qui sont des types valeur. |
| Fermeture qui capture des variables locales (`() => localVar`) | Alloue une instance de la fermeture. |

Si vous avez besoin d’un espace de travail temporaire à chaque image, allouez le tampon une seule fois et conservez-le dans le comportement.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Abonnez-vous uniquement aux événements dont vous avez besoin

À la compilation, l’analyse active un indicateur pour chaque nom de méthode d’événement qu’elle trouve. Chaque indicateur actif demande à l’hôte de transmettre l’événement correspondant à votre VM. Si vous définissez `OnPlayerTriggerEnter(Player)` dans un comportement qui ne se sert pas des colliders de déclenchement, vous payez quand même le coût de l’appel chaque fois qu’un joueur traverse l’un de ces colliders dans votre racine de contenu. Même vides, les méthodes d’événement ont un coût en jeu. Supprimez celles que vous n’utilisez plus.

## Relevez les valeurs au bon moment

| Phase | Quand l’utiliser |
|-------|---------|
| `PostLateUpdate` | Pour relever la pose finale d’un joueur, après Avatar IK et Network IK. Évitez de le faire dans `Update` ou `LateUpdate`. |
| `FixedUpdate` | Pour les traitements liés à la simulation physique. Dans CVR, `Time.fixedDeltaTime` varie avec la fréquence de rafraîchissement de l’écran (de 30 à 144 Hz). Évitez de supposer que la simulation tourne à 50 Hz. |
| `Update` | Pour les mises à jour visuelles, les commandes et les réactions indépendantes de la simulation physique. |

Pour vous donner un ordre de grandeur, 20 comportements simples qui exécutent `Update` à 60 Hz et font chacun deux appels hôtes totalisent 2 400 appels hôtes par seconde. Ce volume passe sans difficulté. Avec 200 comportements qui exécutent `Update` et font chacun 20 appels hôtes, vous atteignez 240 000 appels par seconde, avec un effet mesurable.

## Mesure des performances

Le module invité ne dispose pas encore de profileur. Vous pouvez chronométrer un bloc en lisant `Time.realtimeSinceStartup` au début et à la fin. Chaque lecture coûte un appel hôte, un coût généralement négligeable par rapport à celui du bloc mesuré. `System.Diagnostics.Stopwatch` permet aussi de mesurer le temps écoulé dans un même appel côté invité. Il lit l’horloge WASI (`clock_time_get`, défini dans `WasmStubs`). Limitez les appels à `Debug.Log` pendant vos mesures, car écrire dans le journal coûte aussi un appel hôte.

## Exemple de l’équipe CVR

Voici la méthode conseillée par l’équipe CVR.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Cette version effectue quatre appels hôtes, là où une écriture directe en ferait au moins six. Le code est aussi plus facile à lire.

## Voir aussi

La page [Limites](limits.md) détaille le budget de calcul et les cas où il est dépassé. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) montre quand les événements sont transmis aux scripts. La page [Événements](events.md) couvre les événements de fin de phase et l’ordre d’exécution.
