---
title: Performances
description: "Performances WASM dans ChilloutVR : coût des appels au jeu, mise en cache, appels groupés, allocations par image à éviter et mesures."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Les opérations en C# standard à l’intérieur d’un script sont rapides. Chaque appel à Unity ou à CVR prend du temps. Pour réduire ce coût, mettez en cache les valeurs récupérées, privilégiez les appels qui effectuent plusieurs opérations à la fois et évitez les allocations dans le code exécuté à chaque image. Toutes ces opérations sont décomptées du budget de temps décrit dans la page [Limites](limits.md#compute-budget).

## Coût d’un appel au jeu [#what-a-call-into-the-game-costs]

Chaque script s’exécute dans son propre bac à sable. Tout accès à un membre de Unity ou de CVR, y compris la lecture d’une propriété comme `transform.position`, entraîne une sortie du bac à sable. Les arguments sont copiés, le jeu vérifie que le script a le droit d’accéder à l’objet, exécute l’appel Unity proprement dit et renvoie une copie du résultat. Les calculs sur `Vector3`, `Quaternion` et `Mathf`, les opérations sur les chaînes et les collections ainsi que LINQ sur les données propres au script s’exécutent dans le bac à sable sans passer par le jeu.

Un script de prop ou d’avatar dispose de 50 ms au maximum par appel et d’environ 50 ms par seconde. Dans un monde, ces deux valeurs passent à 200 ms. Si le script consomme son budget plus vite, sa réserve s’épuise et le temps par appel est limité à 2 ms (10 ms dans un monde) jusqu’à ce qu’elle se reconstitue.

## Mise en cache des valeurs récupérées [#cache-what-you-fetched]

Lire une propriété du jeu à chaque utilisation revient à payer le coût de l’appel à chaque fois. Lisez-la une seule fois dans une variable locale et réutilisez cette valeur.

### À éviter [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### À privilégier [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Conservez les valeurs en cache aussi longtemps que leur durée de validité le permet.

| Portée | Éléments à mettre en cache |
|-------|---------------|
| Une fois dans `Start` | Les composants utilisés par le script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), le `transform` de son propre objet et les valeurs constantes. |
| Une fois par événement | Les données dont la méthode de traitement a besoin plusieurs fois, comme le `gameObject` d’un collider ou l’avatar d’un joueur. |
| Jamais à chaque image | Les recherches avec `GameObject.Find` et `GetComponent`. Effectuez-les une seule fois et conservez le résultat. |

Les objets Unity mis en cache peuvent être détruits entre deux utilisations. Vérifiez leur validité avec `== null` (ou `IsDestroyed()`) avant de les utiliser et actualisez les références susceptibles de changer, comme `Camera.main` lorsqu’un joueur passe du mode bureau à la VR ou inversement.

## Appels groupés [#use-calls-that-do-more-at-once]

Un appel qui transmet toutes les données coûte moins cher que plusieurs appels distincts au jeu.

| Au lieu de | Utilisez |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Lisez `a.position` une fois dans un `Vector3` local. |
| Modifier `mesh.vertices[i]` dans une boucle (chaque lecture de `mesh.vertices` copie le tableau entier) | Conservez un `Vector3[]` ou une `List<Vector3>` dans le script, modifiez son contenu et transmettez-le une seule fois à `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` sur de nombreux renderers (chaque accès à `.material` crée une copie du matériau) | Conservez un `MaterialPropertyBlock`, renseignez ses valeurs et appliquez-le avec `renderer.SetPropertyBlock(block)`. |

## Traitement des données dans le script [#push-the-work-into-your-script]

Les calculs, les opérations sur les chaînes, le tri, l’analyse des données et LINQ sur les collections propres au script s’exécutent entièrement dans celui-ci. Lisez les valeurs nécessaires une seule fois, effectuez le traitement, puis écrivez le résultat en un seul appel.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

La version suivante fait un appel au jeu pour chaque coordonnée.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Allocations dans le code exécuté à chaque image [#keep-allocations-out-of-per-frame-code]

Chaque `new T[]`, concaténation ou interpolation de chaîne et appel LINQ à `.ToArray()` alloue de la mémoire. Le ramasse-miettes s’exécute dans le script, sur le même thread unique. Un cycle de récupération de mémoire important peut faire dépasser la limite de temps d’un appel. Une fois allouée au script, la mémoire reste à sa disposition tant que le contenu est chargé.

| Code dans `Update` ou `FixedUpdate` | Coût |
|------|------|
| `$"{a} / {b}"` | Alloue une chaîne. Actualisez le texte quelques fois par seconde (voir [04 : Système de course](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Alloue une nouvelle collection. |
| `new` sur une classe | Alloue de la mémoire. Privilégiez les structures pour les valeurs de courte durée. |
| Lambdas qui capturent des variables locales (`() => localVar`) | Allouent une fermeture à chaque utilisation. |

Pour les données de travail temporaires nécessaires à chaque image, allouez le tampon une seule fois et conservez-le dans le comportement. Cet état est propre à l’exécution et ne nécessite donc pas de `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Événements exécutés systématiquement à chaque image [#what-runs-every-frame-anyway]

Tant qu’un contenu possède au moins un comportement activé, le jeu l’appelle à chaque image pour `Update`, `PostUpdate`, `LateUpdate` et `PostLateUpdate`, et à chaque pas de simulation physique pour `FixedUpdate` et `PostFixedUpdate`. Chaque appel passe par tous les comportements activés du contenu, même ceux qui ne définissent pas la méthode en question. Le coût est faible pour un comportement, mais devient significatif lorsqu’il y en a des centaines. Désactivez les comportements inutilisés (ou leurs objets) et concentrez la logique exécutée à chaque image dans quelques comportements.

Les autres événements concernent uniquement les comportements qui les définissent. Il s’agit des collisions et des déclenchements (les variantes Stay à chaque pas de simulation physique tant que le contact persiste), de `OnWillRenderObject` et `OnRenderObject` pour chaque caméra qui affiche l’objet, ainsi que des événements de joueurs et de props. Une méthode vide `OnTriggerStay` ou `OnCollisionStay` reste appelée à chaque pas de simulation physique. Supprimez donc les méthodes de traitement d’événements inutilisées.

## Choix de la phase d’exécution [#sample-at-the-right-phase]

| Phase | Utilisation |
|-------|---------|
| `PostLateUpdate` | Lecture de la pose finale d’un joueur, après la cinématique inverse de l’avatar et l’IK réseau. `Update` et `LateUpdate` donnent la pose avant ces traitements. |
| `FixedUpdate` | Traitement de la physique. La fréquence de simulation suit la fréquence de rafraîchissement de chaque joueur (30 à 144 pas par seconde). Utilisez donc `Time.fixedDeltaTime` au lieu de supposer une fréquence de 50 Hz. |
| `Update` | Affichage, commandes du joueur et autres traitements indépendants de la physique. |

À titre indicatif, 20 comportements simples avec un `Update` à 60 Hz et deux appels au jeu chacun effectuent 2 400 appels par seconde, ce qui reste tout à fait raisonnable. Deux cents comportements avec un `Update` et 20 appels chacun atteignent 240 000 appels par seconde, avec un coût mesurable.

## Mesure des performances [#measuring]

Il n’existe pas de profileur pour les scripts. Le temps d’exécution se mesure donc par chronométrage. Lire `Time.realtimeSinceStartup` au début et à la fin d’un bloc coûte un appel par lecture, un coût négligeable par rapport à celui du traitement mesuré. `System.Diagnostics.Stopwatch` fonctionne aussi dans le script sans appel à Unity. Limitez les appels à `Debug.Log` pendant la mesure, car chaque message entraîne un appel au jeu, qui doit aussi l’écrire dans `Player.log`.

Effectuez les mesures en jeu avec Build & Test et l’option Enable Debugging désactivée sur le `CCKWasmProjectDescriptor`. Le mode de test du CCK dans Unity compile toujours un module Debug, tout comme l’option Enable Debugging. Un tel module ne bénéficie pas des optimisations et effectue des opérations supplémentaires autour de chaque instruction pour produire ses rapports d’erreur. Il est donc plus lent que le module envoyé.

## Exemple pratique [#worked-example]

Cette technique est issue des recommandations de l’équipe de CVR.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Six appels suffisent ici, contre dix avec la version qui utilise `transform.position = Camera.current.transform.position;` puis la même ligne pour `rotation`. La logique est également plus lisible.

## Ressources complémentaires [#related]

La page [Limites](limits.md) décrit le budget de calcul et les conséquences d’un dépassement. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique quand chaque événement s’exécute et la page [Événements](events.md) présente les événements de fin de phase et leur ordre d’exécution.
