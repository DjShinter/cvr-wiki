---
title: Udvikling af et WASM-script
description: Udvikling af WASM-scripts til ChilloutVR, regler for scriptklasser, kald mellem scripts, tilføjelse af scripts under kørsel, præprocessorsymboler og begrænsninger i C#- og Unity-funktioner.
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1f767d644438"
---

Et WASM-script er en C#-klasse, der nedarver fra `WasmBehaviour` og sidder som komponent på et objekt i din verden, prop eller avatar. Du skriver scriptet stort set som en `MonoBehaviour` i Unity, men kompileringen til et modul i en sandbox medfører nogle særlige regler. Her gennemgås reglerne og fremgangsmåderne for scripts, der skal arbejde sammen.

## Oprettelse af en scriptkomponent [#create-a-behaviour]

Vælg Create > CVR Wasm Behavior (C#) i Project-vinduet. Unity opretter `NewWasmBehavior.cs` ud fra denne skabelon og giver klassen samme navn som filen.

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

Tilføj scriptet som komponent på et vilkårligt objekt i indholdet, og byg indholdet. CCK finder automatisk alle scriptkomponenter i indholdet, også dem på inaktive objekter, så der kræves ingen yderligere opsætning. Komponenten CCK Wasm Project Descriptor er valgfri og indeholder kun buildindstillinger (se [Buildforløbet](build-pipeline.md#project-descriptor)).

## Regler for scriptklasser [#rules-for-script-classes]

| Regel | Konsekvens ved brud på reglen |
| --- | --- |
| Nedarv fra `WasmBehaviour`, direkte eller via din egen basisklasse. | En klasse, der nedarver fra `MonoBehaviour`, kan ikke kompileres til modulet på grund af fejlen `CS7036` og kører ikke i spillet. |
| Deklarér klassen som `partial`. | Under build tilføjes den anden halvdel af klassen, og buildet afbrydes med `CS0260`. |
| Behold en offentlig konstruktør uden parametre, eller undlad at definere en konstruktør. | En konstruktør med parametre afbryder buildet med `CS7036` i en genereret fil, og en `private` eller `protected` konstruktør uden parametre giver `WASM0001`. Foretag initialiseringen i `Awake` eller `Start` i stedet. |
| Placér én scriptklasse i hver fil, og giv den samme navn som filen. | Unity kræver, at navnene stemmer overens for komponenter. En ekstra scriptklasse i en fil kan også få spillet til at oprette det forkerte script, fordi CCK nummererer scriptklasser efter navn under build. |
| Giv hver scriptklasse et unikt navn, også på tværs af navnerum. | Under build skelnes scriptklasserne alene ud fra deres navn. To scriptklasser med samme navn afbryder derfor buildet, også i forskellige navnerum. En advarsel med `CS8785` angiver, at et genereret filnavn skal være unikt, efterfulgt af `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Deklarér hændelsesmetoder i en fælles basisklasse som `protected`. | En `private` hændelsesmetode i en basisklasse afbryder buildet med `CS0122`. |
| Undlad at deklarere offentlige felter som `readonly`. | Buildet afbrydes med `CS0192` (se [Serialisering](serialization.md#which-fields-are-included)). |

Abstrakte basisklasser understøttes, så længe de klasser, du tilføjer på objekterne, er konkrete. Filafgrænsede navnerum understøttes også.

## Samarbejde mellem scripts [#how-scripts-work-together]

Alle scripts i det samme indhold kører i ét modul og kan derfor arbejde sammen på samme måde som Unity-scripts. Et felt med dit scripts type vises i Inspector, og i spillet refererer feltet til det andet scriptobjekt. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` og varianterne af metoderne med flertalsnavne finder indholdets scripts efter deres klasse. Alle indholdets scripts deler `static` felter. Et metodekald til et andet script er et almindeligt C#-kald og kræver ingen ekstra ressourcer.

Disse to scripts virker i verdener og props.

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

Med `[ExternallyVisible]` kan en knap i brugerfladen eller en CVR Interactable kalde `Hit` (se [Kald til scripts fra Unity-hændelser](unity-events-rewiring.md)). Scripts i andet indhold er utilgængelige. En prop kan ikke finde eller kalde et verdensscript. Send en besked via [Netværk](networking.md) for at nå frem til kopierne af dit indhold på de andre klienter.

## Tilføjelse af scripts under kørsel [#adding-scripts-at-run-time]

`AddComponent<T>()` med en af dine egne scriptklasser kan kompileres og virker i CCK's testtilstand i editoren, men i det aktuelle klientbuild kaster kaldet en undtagelse i verdensscripts og propscripts. Tilføj i stedet scriptet på objektet i Unity, fjern markeringen ved komponenten, indstil dens felter fra kode, og slå den til med `enabled = true`. `OnEnable` kører med det samme, og `Start` kører før det næste kald til `Update`. Disse to scripts virker i verdener og props.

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

Tilføjelse af Unity-komponenter som `Light` er forbeholdt verdener (se [Kald, der er forbeholdt verdensscripts](architecture.md#what-only-world-scripts-can-call)), og avatarscripts kan ikke tilføje noget i det aktuelle klientbuild.

## Præprocessorsymboler [#compile-defines]

Buildet definerer præcis ét symbol for indholdstypen, så du kan udelade kode, der ikke gælder for den pågældende type.

| Symbol | Defineres ved build af |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | En verden |
| `CVR_SCRIPTING_CONTEXT_PROP` | En prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | En avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Altid ved WASM-build, men aldrig ved Unitys egen kompilering |

Placér kald, der er forbeholdt verdener, bag `#if CVR_SCRIPTING_CONTEXT_WORLD`. I en prop eller avatar kan kaldene kompileres, men har ingen virkning. Brug `#if !CVR_SCRIPTING_ENVIRONMENT` til kode, som kun Unity skal se, f.eks. hjælpefunktioner til editoren eller attributter, som modulet ikke har. Angiv dine egne præprocessorsymboler i Project Defines i projektbeskrivelsen.

Eksemplet er beregnet til en verden eller prop. I en avatar kaster `lamp.enabled = true` en undtagelse i det aktuelle klientbuild (se [Avatarscripts](permissions.md#avatar-scripts)).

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

## Ikke-understøttede funktioner [#what-is-not-available]

| Ikke tilgængelig | Alternativ |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Kaldene kan ikke kompileres. Mål den forløbne tid i `Update`. |
| Tråde og ventende `async`-kode | Modulet har ingen tråde, og der er intet, der genoptager en ventende metode (se [Kørsel af scripts](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` og andre API'er uden for sandboxen | [API'er uden bindinger](api/not-exposed.md) viser alternativer, f.eks. [Fillager](file-storage.md) i verdener. |
| Refleksion (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Brug en `switch` eller delegater, eller slå Enable Reflection til (se [Buildforløbet](build-pipeline.md#reflection)). |
| `OnMouseDown` og de øvrige musehændelser, `OnGUI` | Brug en knap i brugerfladen, en CVR Interactable eller `CVRInput` (se [Hændelser](events.md#mouse-events)). |
| `Debug.DrawLine` og `Debug.DrawRay` | Kaldene kan kompileres, men tegner intet. |
| Data i dine egne ScriptableObject-assets | Gem fælles data i felter på et script. |
| Scripts på prefabassets uden for scenen | Placér objektet i din scene eller prop, om nødvendigt som inaktivt, og kopiér det med `Instantiate` (kun i verdener). |
| En `Animator`, der animerer scriptets felter | Styr værdierne fra kode, eller læs Animator-parametre. |

## Kontrol før build [#before-you-build]

Kontrollér, at alle klasser, der sidder på objekter, nedarver fra `WasmBehaviour` og er deklareret som `partial`, at kald, der er forbeholdt verdener, i fælles scripts står bag `#if CVR_SCRIPTING_CONTEXT_WORLD`, og at alle metoder, som en knap kalder, har `[ExternallyVisible]`. [Scriptvalidatoren](validator.mdx) kontrollerer et script efter disse regler, inden du starter et build i Unity.

## Relaterede sider [#related]

[Hændelser](events.md) viser alle hændelser med deres signaturer, [Serialisering](serialization.md) gennemgår, hvilke felter der kommer med ind i spillet, [Scripts og deres adgang](permissions.md) forklarer, hvorfor et kald kan blive afvist, og [Buildforløbet](build-pipeline.md) beskriver, hvad der sker, når du starter et build.
