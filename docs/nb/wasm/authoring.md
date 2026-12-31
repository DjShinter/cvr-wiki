---
title: Utvikling av WASM-skript
description: Skriving av WASM-skript for ChilloutVR, regler for skriptklasser, samspill mellom skript, tillegg av skript under kjøring, betingede kompileringssymboler og funksjoner fra C# og Unity som ikke er tilgjengelige.
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1f767d644438"
---

Et WASM-skript er en C#-klasse som arver fra `WasmBehaviour` og ligger som en komponent på et objekt i verdenen, proppen eller avataren. Du skriver det omtrent som en `MonoBehaviour` i Unity, med noen ekstra regler fordi skriptet kompileres til en modul som kjører i en sandkasse. Her beskrives reglene og hvordan du kan få flere skript til å fungere sammen.

## Oppretting av en skriptklasse [#create-a-behaviour]

Velg Create > CVR Wasm Behavior (C#) i Project-vinduet. Unity oppretter `NewWasmBehavior.cs` med denne malen og gir klassen samme navn som filen:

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

Legg til skriptet som en komponent på et valgfritt objekt i innholdet, og bygg. CCK finner automatisk alle skriptkomponentene i innholdet, også på inaktive objekter, så det trengs ikke noe annet oppsett. CCK Wasm Project Descriptor er valgfri og inneholder bare byggeinnstillinger (se [Byggeprosessen](build-pipeline.md#project-descriptor)).

## Regler for skriptklasser [#rules-for-script-classes]

| Regel | Følge hvis regelen brytes |
| --- | --- |
| Arv fra `WasmBehaviour`, direkte eller via en egen basisklasse. | En klasse som arver fra `MonoBehaviour`, gir kompileringsfeilen `CS7036` når modulen bygges, og kjører ikke i spillet. |
| Deklarer klassen med `partial`. | Byggeprosessen legger til den andre delen av klassen og stopper med `CS0260`. |
| Bruk en offentlig konstruktør uten parametere, eller utelat konstruktøren. | En konstruktør med parametere gir `CS7036` i en generert fil, mens en konstruktør uten parametere merket med `private` eller `protected` gir `WASM0001`. Legg oppstartskoden i `Awake` eller `Start` i stedet. |
| Bruk én skriptklasse per fil med samme navn som filen. | Unity krever at navnene samsvarer for komponenter. En ekstra skriptklasse i filen kan også føre til at spillet oppretter feil skript, fordi byggeprosessen nummererer skriptklassene etter navn. |
| Gi hver skriptklasse et unikt navn, også på tvers av navnerom. | Byggeprosessen skiller skriptklassene fra hverandre bare ved hjelp av navnene. To skriptklasser med samme navn stopper derfor byggingen selv om de ligger i forskjellige navnerom. En advarsel med `CS8785` sier at et generert filnavn må være unikt, etterfulgt av `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Merk hendelsesmetoder i en felles basisklasse med `protected`. | En hendelsesmetode merket med `private` i en basisklasse stopper byggingen med `CS0122`. |
| Unngå `readonly` på offentlige felt. | Byggingen stopper med `CS0192` (se [Serialisering](serialization.md#which-fields-are-included)). |

Abstrakte basisklasser fungerer så lenge klassene du legger på objektene, er konkrete. Navnerom som gjelder hele filen, fungerer også.

## Samspill mellom skript [#how-scripts-work-together]

Alle skript i samme innhold kjører i én modul, slik at de kan samhandle på samme måte som Unity-skript. Et felt med din egen skriptklasse som type vises i Inspector, og i spillet refererer feltet til det andre skriptobjektet. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` og variantene som returnerer flere komponenter, finner skript i innholdet ut fra klassen. Alle skriptene i innholdet deler verdiene i `static`-felt. Et metodekall til et annet skript er et vanlig C#-kall uten ekstra kostnad.

Disse to skriptene fungerer i verdener og propper:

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

Med `[ExternallyVisible]` kan en knapp i brukergrensesnittet eller en CVR Interactable-komponent kalle `Hit` (se [Skriptkall fra Unity-hendelser](unity-events-rewiring.md)). Skript i annet innhold er utilgjengelige. En prop kan verken finne eller kalle et verdensskript. Bruk [nettverk](networking.md) til å sende en melding til kopiene av innholdet på andre klienter.

## Tillegg av skript under kjøring [#adding-scripts-at-run-time]

`AddComponent<T>()` med en av dine egne skriptklasser lar seg kompilere og fungerer i CCKs testmodus i Unity-editoren, men i gjeldende spillbuild kaster kallet et unntak i verdensskript og propskript. Legg heller skriptet på objektet i Unity med komponentens avkrysningsboks tom, angi feltverdiene fra kode og slå på komponenten med `enabled = true`. Da kjører `OnEnable` med en gang, og `Start` kjører før neste `Update`. Disse to skriptene fungerer i verdener og propper:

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

Du kan bare legge til Unity-komponenter som `Light` i verdener (se [Kall som bare fungerer i verdensskript](architecture.md#what-only-world-scripts-can-call)). Avatarskript kan ikke legge til noen komponenter i gjeldende spillbuild.

## Betingede kompileringssymboler [#compile-defines]

Byggeprosessen definerer nøyaktig ett symbol for innholdstypen, slik at du kan utelate kode som ikke gjelder for den:

| Symbol | Defineres ved bygging av |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | En verden |
| `CVR_SCRIPTING_CONTEXT_PROP` | En prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | En avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Alltid ved WASM-bygging, men aldri når Unity selv kompilerer |

Legg kall som bare fungerer i verdener, bak `#if CVR_SCRIPTING_CONTEXT_WORLD`. I en prop eller avatar ville de ha blitt kompilert uten å ha noen virkning. Bruk `#if !CVR_SCRIPTING_ENVIRONMENT` for kode som bare Unity skal se, for eksempel hjelpeverktøy for editoren eller attributter som ikke finnes i modulen. Du kan angi egne symboler under Project Defines i prosjektbeskrivelsen.

Dette eksempelet er beregnet på en verden eller en prop. I en avatar kaster `lamp.enabled = true` et unntak i gjeldende spillbuild (se [Avatarskript](permissions.md#avatar-scripts)).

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

## Funksjoner som ikke er tilgjengelige [#what-is-not-available]

| Utilgjengelig funksjon | Alternativ |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Kallene gir kompileringsfeil. Hold styr på tiden i `Update`. |
| Tråder og `async`-kode som venter | Modulen har ingen tråder, og ingen mekanisme gjenopptar en metode som venter (se [Kjøring av skript](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` og andre API-er utenfor sandkassen | [API-er som ikke er tilgjengelige](api/not-exposed.md) viser alternativer som [fillagring](file-storage.md) i verdener. |
| Refleksjon (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Bruk `switch` eller delegater, eller slå på Enable Reflection (se [Byggeprosessen](build-pipeline.md#reflection)). |
| `OnMouseDown` og de andre musehendelsene, `OnGUI` | Bruk en knapp i brukergrensesnittet, en CVR Interactable-komponent eller `CVRInput` (se [Hendelser](events.md#mouse-events)). |
| `Debug.DrawLine` og `Debug.DrawRay` | Kallene lar seg kompilere, men tegner ingenting. |
| Data i egne ScriptableObject-ressurser | Legg delte data i felt på et skript. |
| Skript på prefab-ressurser utenfor scenen | Legg objektet i scenen eller proppen, inaktivt om nødvendig, og kopier det med `Instantiate` (bare i verdener). |
| En `Animator` som animerer felt på skriptet | Styr verdiene fra kode, eller les Animator-parametere. |

## Kontroll før bygging [#before-you-build]

Kontroller at hver klasse som ligger på et objekt, arver fra `WasmBehaviour` og er deklarert med `partial`. Kall i delte skript som bare fungerer i verdener, må ligge bak `#if CVR_SCRIPTING_CONTEXT_WORLD`, og alle metoder som kalles av en knapp, må ha `[ExternallyVisible]`. [Skriptvalidatoren](validator.mdx) kontrollerer skriptet mot disse reglene før du starter en build i Unity.

## Relaterte sider [#related]

[Hendelser](events.md) viser alle hendelsene med signaturer, [Serialisering](serialization.md) forklarer hvilke felt som blir med inn i spillet, [Tilgang for skript](permissions.md) beskriver hvorfor et kall kan bli avvist, og [Byggeprosessen](build-pipeline.md) forklarer hva som skjer når du bygger.
