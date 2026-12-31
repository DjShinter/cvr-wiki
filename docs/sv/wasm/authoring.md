---
title: Skriptarbete i WASM
description: "WASM-skript i ChilloutVR: regler för skriptklasser, anrop mellan skript, tillägg av skript vid körning och C#-funktioner som saknas."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Ett WASM-skript är en C#-klass som ärver från `WasmBehaviour` och läggs som en komponent på ett objekt i en värld, prop eller avatar. Skriptet skrivs ungefär som en `MonoBehaviour` i Unity, men kompileringen till en modul som körs i en sandlåda ställer vissa krav. Här beskrivs reglerna och hur flera skript kan samarbeta.

## Skriptkomponentens klass [#create-a-behaviour]

Välj Create > CVR Wasm Behavior (C#) i fönstret Project. Unity skapar `NewWasmBehavior.cs` från följande mall, där klassen får samma namn som filen.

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

Lägg skriptet som en komponent på ett valfritt objekt i innehållet och bygg det. CCK hittar automatiskt alla skriptkomponenter i innehållet, även på inaktiva objekt, så ingen ytterligare konfiguration behövs. CCK Wasm Project Descriptor är valfri och innehåller bara bygginställningar (se [Byggprocessen](build-pipeline.md#project-descriptor)).

## Regler för skriptklasser [#rules-for-script-classes]

| Regel | Följd om regeln inte följs |
| --- | --- |
| Ärv från `WasmBehaviour`, direkt eller via en egen basklass. | En klass som ärver från `MonoBehaviour` kan inte kompileras in i modulen. Kompileringen ger felet `CS7036` och skriptet körs inte i spelet. |
| Deklarera klassen som `partial`. | Byggprocessen lägger till den andra halvan av klassen och misslyckas med `CS0260`. |
| Behåll en publik parameterlös konstruktor eller utelämna konstruktorn helt. | En konstruktor med parametrar ger byggfelet `CS7036` i en genererad fil och en parameterlös konstruktor som är `private` eller `protected` ger `WASM0001`. Lägg initieringen i `Awake` eller `Start` i stället. |
| Lägg en skriptklass i varje fil och ge klassen samma namn som filen. | Unity kräver att namnen överensstämmer för komponenter. Om filen innehåller ytterligare en skriptklass kan spelet dessutom skapa fel skript, eftersom byggprocessen numrerar skriptklasserna efter namn. |
| Ge varje skriptklass ett unikt namn, även mellan olika namnrymder. | Byggprocessen skiljer skriptklasser åt enbart efter namn, så två skriptklasser med samma namn ger byggfel även om de ligger i olika namnrymder. Varningen `CS8785` anger att namnet på en genererad fil måste vara unikt, följt av `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Deklarera händelsemetoder i en gemensam basklass som `protected`. | En `private` händelsemetod i en basklass ger byggfelet `CS0122`. |
| Deklarera inte publika fält som `readonly`. | Bygget misslyckas med `CS0192` (se [Serialisering](serialization.md#which-fields-are-included)). |

Abstrakta basklasser fungerar så länge klasserna som läggs på objekt inte är abstrakta. Filomfattande namnrymder fungerar också.

## Samarbete mellan skript [#how-scripts-work-together]

Alla skript inom ett och samma innehåll körs i samma modul och kan därför samarbeta som vanliga Unity-skript. Ett fält med ett eget skript som typ visas i Inspector och innehåller en referens till det andra skriptobjektet i spelet. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` och deras varianter för flera komponenter hittar skript i det egna innehållet efter klass. Alla skript i innehållet delar `static`-fält. Ett metodanrop till ett annat skript är ett vanligt C#-anrop utan extra kostnad.

Följande två skript fungerar i världar och props.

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

Med `[ExternallyVisible]` kan en knapp i gränssnittet eller en CVR Interactable-komponent anropa `Hit` (se [Anrop till skript från Unity-händelser](unity-events-rewiring.md)). Skript i annat innehåll går inte att komma åt. En prop kan exempelvis varken hitta eller anropa ett världsskript. Använd [Nätverk](networking.md) för att skicka meddelanden till innehållets kopior på andra klienter.

## Skriptkomponenter vid körning [#adding-scripts-at-run-time]

`AddComponent<T>()` med en egen skriptklass går att kompilera och fungerar i CCK:s testläge i redigeraren, men kastar ett undantag i världs- och propskript i den aktuella spelbuilden. Lägg i stället skriptet på objektet i Unity med komponentens kryssruta avmarkerad, sätt fälten från koden och aktivera komponenten med `enabled = true`. Då körs `OnEnable` direkt och `Start` före nästa `Update`. Följande två skript fungerar i världar och props.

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

Unity-komponenter som `Light` kan bara läggas till i världar (se [Anrop enbart för världsskript](architecture.md#what-only-world-scripts-can-call)). Avatarskript kan inte lägga till några komponenter i den aktuella spelbuilden.

## Preprocessorsymboler vid kompilering [#compile-defines]

Byggprocessen definierar exakt en symbol för innehållstypen, så kod som inte gäller för den aktuella typen kan utelämnas.

| Symbol | Definieras vid bygge av |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Världar |
| `CVR_SCRIPTING_CONTEXT_PROP` | Props |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Avatarer |
| `CVR_SCRIPTING_ENVIRONMENT` | Alltid när WASM-modulen byggs, aldrig vid Unitys egen kompilering |

Lägg anrop som bara fungerar i världar i villkorliga block med `#if CVR_SCRIPTING_CONTEXT_WORLD`. I en prop eller avatar går anropen annars att kompilera men får ingen effekt. Använd `#if !CVR_SCRIPTING_ENVIRONMENT` för kod som bara Unity ska kompilera, exempelvis hjälpverktyg för redigeraren eller attribut som saknas i modulen. Egna preprocessorsymboler hämtas från Project Defines i projektbeskrivaren.

Följande exempel gäller en värld eller prop. I en avatar kastar `lamp.enabled = true` ett undantag i den aktuella spelbuilden (se [Avatarskript](permissions.md#avatar-scripts)).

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

## Funktioner som saknar stöd [#what-is-not-available]

| Funktion utan stöd | Alternativ |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Går inte att kompilera. Räkna tiden i `Update`. |
| Trådar och `async`-kod som väntar | Modulen saknar trådar och inget återupptar en väntande metod (se [Skriptens körning](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` och andra API:er utanför sandlådan | [API:er som saknas](api/not-exposed.md) listar alternativ, som [Fillagring](file-storage.md) i världar. |
| Reflektion (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Använd `switch` eller delegater, eller aktivera Enable Reflection (se [Byggprocessen](build-pipeline.md#reflection)). |
| `OnMouseDown` och övriga mushändelser, `OnGUI` | Använd en knapp i gränssnittet, en CVR Interactable-komponent eller `CVRInput` (se [Händelser](events.md#mouse-events)). |
| `Debug.DrawLine` och `Debug.DrawRay` | Går att kompilera men ritar ingenting. |
| Data i egna ScriptableObject-resurser | Spara gemensamma data i fält på ett skript. |
| Skript på prefabresurser utanför scenen | Lägg objektet i scenen eller propen, inaktivt vid behov, och kopiera det med `Instantiate` (bara i världar). |
| Animering av skriptfält med en `Animator` | Styr värdena från koden eller läs Animator-parametrar. |

## Byggförberedelser [#before-you-build]

Kontrollera att varje skriptklass på ett objekt ärver från `WasmBehaviour` och är `partial`, att anrop som bara fungerar i världar ligger bakom `#if CVR_SCRIPTING_CONTEXT_WORLD` i gemensamma skript och att alla metoder som anropas av knappar har attributet `[ExternallyVisible]`. [Skriptvalideraren](validator.mdx) kontrollerar att skriptet följer reglerna innan innehållet byggs i Unity.

## Vidare läsning [#related]

[Händelser](events.md) listar alla händelser med deras signaturer, [Serialisering](serialization.md) beskriver vilka fält som följer med in i spelet, [Skriptets åtkomst](permissions.md) förklarar varför anrop kan nekas och [Byggprocessen](build-pipeline.md) beskriver vad som händer när innehållet byggs.
