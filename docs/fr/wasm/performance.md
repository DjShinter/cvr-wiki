---
title: Performances
description: "Optimisation des scripts WASM dans CVR par la réduction des appels à l’hôte, la mise en cache des valeurs lues et la maîtrise des allocations à chaque image."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Dans un script WASM de CVR, l’essentiel du coût vient des échanges avec l’hôte, car chaque appel à Unity ou à CVR passe par une couche de liaison qui convertit les données pour les transférer. Les opérations qui s’exécutent dans le module invité (`Mathf`, `Vector3` ou LINQ sur ses propres collections) sont bien moins coûteuses. Pour limiter le temps d’exécution, mettez en cache les valeurs lues, privilégiez les appels groupés lorsqu’ils sont disponibles et évitez les allocations dans le code exécuté à chaque image.

## Coût des échanges avec l’hôte [#the-interop-cost-model]

Un appel à l’API Unity ou CVR passe généralement par les étapes ci-dessous.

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

Le temps consacré à chaque aller-retour est intégralement déduit du budget de calcul de la VM. Ce budget est plafonné à 50 ms par appel et à 50 ms par seconde pour les props et les avatars, et à 200 ms par appel et à 200 ms par seconde pour les mondes. Lorsqu’un script consomme ce budget plus vite que la réserve de calcul ne se reconstitue, il épuise sa réserve et doit se contenter du minimum par appel (2 ms ou 10 ms selon le type de contenu). La page [Limites](limits.md#compute-budget) précise les modalités de ce budget.

## Mise en cache des valeurs lues [#cache-what-you-fetched]

Relire la même propriété auprès de l’hôte impose un aller-retour à chaque accès. Lisez la propriété une seule fois, stockez sa valeur dans une variable locale et réutilisez-la.

### Lectures répétées [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Lecture mise en cache et écriture groupée [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Choisissez la portée la plus large où la valeur mise en cache reste valide.

| Quand | Valeurs à conserver |
|-------|---------------|
| Une fois dans Start | Les références aux composants qui appartiennent au script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), le `transform` de sa propre racine et la position initiale. |
| Une fois par événement | Les références utiles au seul traitement de cet événement (le `gameObject` du collider, la référence à l’avatar d’un joueur). |
| Jamais dans Update | Évitez de refaire des recherches du type `GameObject.Find` à chaque image. |

## Appels groupés [#use-batched-apis]

Transférer toutes les données en un seul appel prend moins de temps que de solliciter l’hôte pour chaque valeur.

| Appels séparés | Appel groupé |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Appels répétés à `Material.SetFloat`, `SetColor` ou `SetVector` | Préparez un `MaterialPropertyBlock` et appliquez-le en une fois avec `Renderer.SetPropertyBlock`. |
| Lectures ou écritures élément par élément sur un grand tableau | Un seul appel à `ReadBlock` ou `WriteBlock` avec un `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Lisez `a.position` une fois dans un `Vector3` local. |

Avant de lire ou d’écrire les propriétés une à une, consultez la [référence de l’API](/wasm/api/) pour repérer un appel groupé équivalent.

## Calculs dans le module invité [#push-computation-into-the-guest]

Les opérations en C# pur, qu’il s’agisse de calculs, de manipulations de chaînes, de tri, d’analyse de données ou de requêtes LINQ sur les collections du module, s’exécutent entièrement dans le module WASM à la vitesse du code .NET compilé en AOT, sans appel à l’hôte. Lisez les valeurs nécessaires une seule fois, effectuez le traitement dans le module invité, puis écrivez le résultat en une seule opération.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Dans la version ci-dessous, chaque composante donne lieu à un nouvel appel à l’hôte.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Allocations à chaque image [#watch-per-frame-allocations]

Chaque utilisation de `new T[]`, chaque interpolation de `string` et chaque appel LINQ à `.ToArray()` alloue de la mémoire. Comme le ramasse-miettes s’exécute sur l’unique thread du module invité, une collecte longue peut suffire pour que l’appel atteigne la limite fixée par l’interruption par époque.

### Allocations à éviter dans `Update` et `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Code | Coût |
|------|------|
| `$"{a} / {b}"` | L’interpolation de chaînes alloue de la mémoire. Limitez les mises à jour de l’affichage tête haute à environ 10 Hz (voir [04. Course sur plusieurs tours](examples/04-racing-system.md)). |
| `list.ToArray()` ou `list.ToList()` | Alloue de la mémoire. |
| `new` sur un type référence | Alloue de la mémoire. Préférez les structures, qui sont des types valeur. |
| Fermeture qui capture des variables locales (`() => localVar`) | Alloue une instance de la fermeture. |

Pour un espace de travail temporaire utilisé à chaque image, allouez le tampon une seule fois et conservez-le dans le comportement.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Abonnements aux événements [#dont-subscribe-what-you-dont-need]

À la compilation, l’analyse active un bit pour chaque nom de méthode d’événement qu’elle détecte. Lorsqu’un bit est actif, l’hôte transmet l’événement associé à la VM. Ainsi, si un comportement déclare `OnPlayerTriggerEnter(Player)` alors qu’il ne se sert pas des colliders de déclenchement, l’hôte transmet tout de même l’événement chaque fois qu’un joueur traverse l’un de ces colliders sous la racine de contenu. Une méthode laissée vide ou devenue inutile ne demande aucun travail d’écriture supplémentaire, mais sa présence suffit à entraîner des appels en jeu. Supprimez les méthodes d’événement inutilisées pour éviter ce coût.

## Choix de la phase d’exécution [#sample-at-the-right-phase]

| Phase | Quand l’utiliser |
|-------|---------|
| `PostLateUpdate` | Pour relever la pose finale d’un joueur, après Avatar IK et Network IK. Évitez de le faire dans `Update` ou `LateUpdate`. |
| `FixedUpdate` | Pour les traitements liés à la simulation physique. Dans CVR, `Time.fixedDeltaTime` varie avec la fréquence de rafraîchissement de l’écran (de 30 à 144 Hz). Évitez de supposer que la simulation tourne à 50 Hz. |
| `Update` | Pour les mises à jour visuelles, les commandes et les réactions indépendantes de la simulation physique. |

Pour donner un ordre de grandeur, 20 comportements simples qui exécutent `Update` à 60 Hz et sollicitent chacun l’hôte deux fois par image totalisent 2 400 appels à l’hôte par seconde, un volume que le jeu absorbe sans difficulté. Avec 200 comportements et 20 appels à l’hôte par exécution de `Update`, le total atteint 240 000 appels par seconde et l’effet sur les performances devient mesurable.

## Mesure des performances [#profiling]

En attendant un profileur pour le module invité, mesurez le temps d’exécution d’un bloc en lisant `Time.realtimeSinceStartup` à l’entrée et à la sortie. Chaque lecture demande un appel à l’hôte dont le coût est généralement négligeable par rapport au temps mesuré. Pour mesurer la durée à l’intérieur d’un même appel dans le module invité, `System.Diagnostics.Stopwatch` convient aussi, puisqu’il s’appuie sur l’horloge WASI (`clock_time_get`, défini dans `WasmStubs`). Pendant les mesures, limitez les appels à `Debug.Log`, car chaque écriture dans le journal sollicite également l’hôte.

## Exemple de l’équipe CVR [#worked-example-official-pattern]

L’exemple ci-dessous reprend la méthode que recommande l’équipe CVR.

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

Cette version simplifie la lecture du code et ramène le nombre d’appels à l’hôte à quatre, contre au moins six avec une écriture directe.

## Pages connexes [#related]

La page [Limites](limits.md) détaille le budget de calcul et les conditions dans lesquelles il est dépassé. Pour situer la transmission des événements au cours de l’exécution, consultez le [Cycle de vie à l’exécution](runtime-lifecycle.md). La page [Événements](events.md) précise l’ordre d’exécution et les événements de fin de phase.
