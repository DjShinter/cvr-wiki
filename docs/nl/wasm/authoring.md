---
title: Ontwikkeling van WASM-scripts
description: "WASM-scripts voor ChilloutVR schrijven: regels voor scriptklassen, onderlinge aanroepen, scripts toevoegen tijdens uitvoering en ontbrekende C#-functies."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Een WASM-script is een C#-klasse die erft van `WasmBehaviour` en als component op een object in een wereld, prop of avatar staat. Het schrijven ervan lijkt op dat van een Unity-`MonoBehaviour`, met enkele aanvullende regels omdat de CCK het script compileert tot een module in een sandbox. Deze pagina behandelt die regels en de manieren waarop scripts kunnen samenwerken.

## Aanmaken van een scriptcomponent [#create-a-behaviour]

Kies in het Project-venster Create > CVR Wasm Behavior (C#). Unity maakt `NewWasmBehavior.cs` aan op basis van het volgende sjabloon en geeft de klasse de naam van het bestand:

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

Voeg het script als component toe aan een willekeurig object in de content en bouw de content. De CCK vindt alle scriptcomponenten in de content automatisch, ook die op inactieve objecten. Verdere configuratie is dus overbodig. De CCK Wasm Project Descriptor is optioneel en bevat alleen buildinstellingen (zie [Buildproces](build-pipeline.md#project-descriptor)).

## Regels voor scriptklassen [#rules-for-script-classes]

| Regel | Gevolg bij afwijking |
| --- | --- |
| Erf rechtstreeks of via een eigen basisklasse van `WasmBehaviour`. | Bij een klasse die erft van `MonoBehaviour` mislukt de compilatie naar de module met `CS7036`. De klasse draait dan niet in het spel. |
| Declareer de klasse als `partial`. | Het buildproces voegt het andere deel van de klasse toe en mislukt met `CS0260`. |
| Gebruik een openbare constructor zonder parameters of laat de constructor weg. | Een constructor met parameters leidt tijdens de build tot `CS7036` in een gegenereerd bestand. Een `private` of `protected` constructor zonder parameters leidt tot `WASM0001`. Voer de initialisatie uit in `Awake` of `Start`. |
| Plaats één scriptklasse per bestand en geef de klasse dezelfde naam als het bestand. | Unity vereist voor componenten dat beide namen overeenkomen. Bij een extra scriptklasse in een bestand kan het spel bovendien het verkeerde script aanmaken, omdat het buildproces scriptklassen op naam nummert. |
| Geef elke scriptklasse een unieke naam, ook over naamruimten heen. | Het buildproces onderscheidt scriptklassen alleen op naam. Twee gelijknamige scriptklassen leiden dus ook in verschillende naamruimten tot een mislukte build. Een waarschuwing met `CS8785` meldt dat de naam van een gegenereerd bestand uniek moet zijn, gevolgd door `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Declareer gebeurtenismethoden in een gedeelde basisklasse als `protected`. | Een `private` gebeurtenismethode in een basisklasse leidt tot een mislukte build met `CS0122`. |
| Declareer openbare velden nooit als `readonly`. | De build mislukt met `CS0192` (zie [Serialisatie](serialization.md#which-fields-are-included)). |

Abstracte basisklassen zijn toegestaan zolang de klassen op de objecten zelf niet abstract zijn. Een naamruimte die voor het hele bestand geldt, wordt ook ondersteund.

## Samenwerking tussen scripts [#how-scripts-work-together]

Alle scripts binnen dezelfde content draaien in dezelfde module en werken dus net als Unity-scripts samen. Een veld met een eigen scripttype verschijnt in de Inspector en verwijst in het spel naar het andere scriptobject. Met `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` en hun meervoudsvarianten zijn scripts binnen dezelfde content op klasse te vinden. Alle scripts van de content delen de `static` velden. Een methodeaanroep naar een ander script is een gewone C#-aanroep zonder extra kosten.

Deze twee scripts werken in werelden en props:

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

Met `[ExternallyVisible]` kan een UI-knop of CVR Interactable de methode `Hit` aanroepen (zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md)). Scripts van andere content zijn onbereikbaar. Een prop kan bijvoorbeeld geen wereldscript vinden of aanroepen. Verstuur met [Netwerkcommunicatie](networking.md) een bericht om de kopieën van de content op andere clients te bereiken.

## Scripts toevoegen tijdens het uitvoeren [#adding-scripts-at-run-time]

`AddComponent<T>()` met een eigen scriptklasse compileert en werkt in de testmodus van de CCK in de editor, maar leidt in de huidige spelbuild bij wereld- en propscripts tot een uitzondering. Plaats het script in Unity op het object en schakel de component uit. Stel de velden vanuit code in en zet de component aan met `enabled = true`. Op dat moment wordt `OnEnable` uitgevoerd, gevolgd door `Start` vóór de eerstvolgende `Update`. Deze twee scripts werken in werelden en props:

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

Unity-componenten zoals een `Light` toevoegen kan alleen in werelden (zie [API-elementen uitsluitend voor wereldscripts](architecture.md#what-only-world-scripts-can-call)). Avatarscripts kunnen in de huidige spelbuild helemaal geen componenten toevoegen.

## Preprocessorsymbolen [#compile-defines]

Het buildproces definieert precies één symbool voor het contenttype, zodat code die daarvoor niet van toepassing is buiten beschouwing kan blijven:

| Symbool | Gedefinieerd bij een build van |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Een wereld |
| `CVR_SCRIPTING_CONTEXT_PROP` | Een prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Een avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Elk contenttype bij de WASM-build, maar nooit bij de compilatie door Unity zelf |

Plaats aanroepen die alleen in werelden werken achter `#if CVR_SCRIPTING_CONTEXT_WORLD`. In een prop of avatar zouden ze wel compileren, maar geen effect hebben. Gebruik `#if !CVR_SCRIPTING_ENVIRONMENT` voor code die alleen Unity nodig heeft, zoals hulpfuncties voor de editor of attributen die de module niet bevat. Eigen preprocessorsymbolen worden ingesteld via Project Defines op de projectdescriptor.

Dit voorbeeld is bedoeld voor een wereld of prop. In een avatar leidt `lamp.enabled = true` in de huidige spelbuild tot een uitzondering (zie [Avatarscripts](permissions.md#avatar-scripts)).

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

## Niet-beschikbare functies [#what-is-not-available]

| Niet beschikbaar | Alternatief |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Deze aanroepen compileren niet. Houd de verstreken tijd bij in `Update`. |
| Threads en wachtende `async`-code | De module heeft geen threads en een wachtende methode wordt niet hervat (zie [Uitvoering van scripts](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` en andere API's buiten de sandbox | [Niet beschikbaar](api/not-exposed.md) bevat alternatieven, zoals [Bestandsopslag](file-storage.md) in werelden. |
| Reflectie (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Gebruik een `switch` of delegates, of zet Enable Reflection aan (zie [Buildproces](build-pipeline.md#reflection)). |
| `OnMouseDown` en de overige muisgebeurtenissen, `OnGUI` | Gebruik een UI-knop, een CVR Interactable of `CVRInput` (zie [Gebeurtenissen](events.md#mouse-events)). |
| `Debug.DrawLine` en `Debug.DrawRay` | Deze aanroepen compileren, maar tekenen niets. |
| Gegevens in eigen ScriptableObject-assets | Bewaar gedeelde gegevens in velden van een script. |
| Scripts op prefab-assets buiten de scène | Plaats het object in de scène of prop, zo nodig inactief, en kopieer het met `Instantiate` (alleen in werelden). |
| Velden van een script animeren met een `Animator` | Stel de waarden in vanuit code of lees Animator-parameters uit. |

## Controle vóór de build [#before-you-build]

Controleer of elke klasse op een object erft van `WasmBehaviour` en als `partial` is gedeclareerd, of aanroepen die alleen in werelden werken in gedeelde scripts achter `#if CVR_SCRIPTING_CONTEXT_WORLD` staan en of elke methode die een knop aanroept het attribuut `[ExternallyVisible]` heeft. De [Scriptvalidator](validator.mdx) toetst een script aan deze regels voordat de build in Unity begint.

## Verwante onderwerpen [#related]

[Gebeurtenissen](events.md) bevat alle gebeurtenissen met hun signatuur, [Serialisatie](serialization.md) vermeldt welke velden in het spel terechtkomen, [Toegang tot objecten vanuit scripts](permissions.md) verklaart waarom een aanroep kan worden geweigerd en [Buildproces](build-pipeline.md) beschrijft wat er tijdens een build gebeurt.
