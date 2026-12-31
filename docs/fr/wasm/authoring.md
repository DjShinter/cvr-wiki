---
title: Écriture d’un script WASM
description: "Écriture WASM dans ChilloutVR : règles des classes de script, appels entre scripts, ajout de scripts à l’exécution et fonctionnalités C# absentes."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Un script WASM est une classe C# qui hérite de `WasmBehaviour` et se place comme composant sur un objet d’un monde, d’un prop ou d’un avatar. Son écriture ressemble beaucoup à celle d’un `MonoBehaviour` Unity, avec quelques règles propres à sa compilation en module isolé dans un bac à sable. Cette page présente ces règles et les façons de faire coopérer les scripts.

## Création d’un comportement [#create-a-behaviour]

Dans la fenêtre Project, choisissez Create > CVR Wasm Behavior (C#). Unity crée le fichier `NewWasmBehavior.cs` à partir du modèle suivant, en donnant à la classe le nom du fichier.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Ajoutez le script comme composant à un objet du contenu, puis lancez la compilation. Le CCK repère automatiquement tous les composants de script du contenu, y compris ceux des objets inactifs. Aucune configuration supplémentaire n’est nécessaire. Le composant CCK Wasm Project Descriptor est facultatif et contient uniquement des réglages de compilation (voir [Chaîne de compilation](build-pipeline.md#project-descriptor)).

## Règles de déclaration des classes de script [#rules-for-script-classes]

| Règle | Conséquence en cas de non-respect |
| --- | --- |
| Héritez de `WasmBehaviour`, directement ou par l’intermédiaire d’une classe de base personnalisée. | Une classe qui hérite de `MonoBehaviour` ne peut pas être compilée dans le module (erreur `CS7036`) et ne s’exécute pas en jeu. |
| Déclarez la classe avec `partial`. | La compilation génère l’autre partie de la classe et échoue avec l’erreur `CS0260`. |
| Conservez un constructeur public sans paramètre ou omettez le constructeur. | Un constructeur avec des paramètres provoque l’erreur `CS7036` dans un fichier généré à la compilation. Un constructeur `private` ou `protected` sans paramètre provoque l’erreur `WASM0001`. Effectuez l’initialisation dans `Awake` ou `Start`. |
| Placez une seule classe de script par fichier et donnez-lui le nom du fichier. | Unity exige que ces noms correspondent pour les composants. Une classe de script supplémentaire dans un fichier peut également conduire le jeu à créer le mauvais script, car la compilation numérote les classes de script selon leur nom. |
| Donnez un nom unique à chaque classe de script, même dans des espaces de noms différents. | La compilation distingue les classes de script uniquement par leur nom. Deux classes de même nom font donc échouer la compilation, même dans des espaces de noms différents. Un avertissement `CS8785` indique que le nom d’un fichier généré doit être unique, puis l’erreur `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context` apparaît. |
| Déclarez les méthodes d’événement d’une classe de base commune avec `protected`. | Une méthode d’événement `private` dans une classe de base provoque l’erreur de compilation `CS0122`. |
| Évitez de déclarer des champs publics avec `readonly`. | La compilation échoue avec l’erreur `CS0192` (voir [Sérialisation](serialization.md#which-fields-are-included)). |

Les classes de base abstraites sont acceptées tant que les classes ajoutées aux objets sont concrètes. Les espaces de noms à portée de fichier sont également pris en charge.

## Coopération entre scripts [#how-scripts-work-together]

Tous les scripts d’un même contenu s’exécutent dans le même module et peuvent donc coopérer comme des scripts Unity. Un champ dont le type est une classe de script apparaît dans la fenêtre Inspector et contient en jeu une référence à l’autre objet de script. Les méthodes `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` et leurs variantes au pluriel retrouvent les scripts du contenu par leur classe. Les champs `static` sont communs à tous les scripts du contenu. Un appel de méthode entre scripts est un appel C# standard, sans coût supplémentaire.

Ces deux scripts fonctionnent dans les mondes et les props.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

L’attribut `[ExternallyVisible]` permet à un bouton d’interface ou à un composant CVR Interactable d’appeler `Hit` (voir [Appels de scripts depuis les événements Unity](unity-events-rewiring.md)). Les scripts des autres contenus sont inaccessibles. Un prop ne peut pas trouver ou appeler un script de monde. Pour communiquer avec les copies du contenu sur les autres clients, envoyez un message au moyen de l’API [Réseau](networking.md).

## Ajout de scripts à l’exécution [#adding-scripts-at-run-time]

Un appel à `AddComponent<T>()` avec une classe de script personnalisée compile et fonctionne en mode de test du CCK dans l’éditeur, mais lève une exception dans les scripts de monde et de prop du build actuel du jeu. Placez plutôt le script sur l’objet dans Unity en laissant son composant décoché, renseignez ses champs depuis le code et activez-le avec `enabled = true`. La méthode `OnEnable` s’exécute à cet instant, puis `Start` avant le prochain appel à `Update`. Ces deux scripts fonctionnent dans les mondes et les props.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

L’ajout de composants Unity, comme un `Light`, est réservé aux mondes (voir [Appels réservés aux scripts de monde](architecture.md#what-only-world-scripts-can-call)). Dans le build actuel du jeu, les scripts d’avatar ne peuvent ajouter aucun composant.

## Symboles de compilation [#compile-defines]

La compilation définit exactement un symbole correspondant au type de contenu, ce qui permet d’exclure le code qui ne le concerne pas.

| Symbole | Défini à la compilation |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | D’un monde |
| `CVR_SCRIPTING_CONTEXT_PROP` | D’un prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | D’un avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Toujours lors de la compilation WASM, jamais lors de la compilation propre à Unity |

Placez les appels réservés aux mondes dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD`. Dans un prop ou un avatar, ces appels compileraient sans produire d’effet. Utilisez `#if !CVR_SCRIPTING_ENVIRONMENT` pour le code destiné uniquement à Unity, comme les outils de l’éditeur ou les attributs absents du module. Les symboles personnalisés se définissent dans le champ Project Defines du descripteur de projet.

Cet exemple est destiné à un monde ou à un prop. Dans un avatar, `lamp.enabled = true` lève une exception dans le build actuel du jeu (voir [Scripts d’avatar](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Fonctionnalités indisponibles [#what-is-not-available]

| Fonctionnalité indisponible | Solution |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Ces appels ne compilent pas. Mesurez le temps écoulé dans `Update`. |
| Threads et code `async` en attente | Le module ne dispose pas de threads et rien ne reprend l’exécution d’une méthode en attente (voir [Exécution des scripts](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` et autres API hors du bac à sable | La page [API non exposées](api/not-exposed.md) présente des solutions de remplacement, comme le [Stockage de fichiers](file-storage.md) dans les mondes. |
| Réflexion (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Utilisez un `switch` ou des délégués, ou activez Enable Reflection (voir [Chaîne de compilation](build-pipeline.md#reflection)). |
| `OnMouseDown` et les autres événements de souris, `OnGUI` | Utilisez un bouton d’interface, un composant CVR Interactable ou `CVRInput` (voir [Événements](events.md#mouse-events)). |
| `Debug.DrawLine` et `Debug.DrawRay` | Ces appels compilent mais ne dessinent rien. |
| Données des ressources ScriptableObject personnalisées | Stockez les données communes dans les champs d’un script. |
| Scripts de ressources prefab hors de la scène | Placez l’objet dans la scène ou dans le prop, désactivez-le si nécessaire et copiez-le avec `Instantiate` (réservé aux mondes). |
| Animation des champs d’un script par un `Animator` | Pilotez les valeurs depuis le code ou lisez les paramètres de l’Animator. |

## Vérifications avant compilation [#before-you-build]

Vérifiez que chaque classe ajoutée à un objet hérite de `WasmBehaviour` et porte le mot-clé `partial`, que les appels réservés aux mondes dans les scripts communs sont placés dans un bloc `#if CVR_SCRIPTING_CONTEXT_WORLD` et que chaque méthode appelée par un bouton porte l’attribut `[ExternallyVisible]`. Le [Validateur de scripts](validator.mdx) vérifie ces règles avant même de lancer une compilation dans Unity.

## Pages connexes [#related]

La page [Événements](events.md) répertorie chaque événement avec sa signature, la page [Sérialisation](serialization.md) indique quels champs parviennent jusqu’en jeu, la page [Autorisations](permissions.md) explique pourquoi un appel peut être refusé et la page [Chaîne de compilation](build-pipeline.md) décrit le déroulement de la compilation.
