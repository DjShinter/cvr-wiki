---
title: Grænser
description: "Tid, hukommelse, lagerplads og båndbredde til WASM-scripts i ChilloutVR, følger ved overskridelse samt Unity-kald, der begrænses eller afvises."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

Alle scripts har en tidspulje til kald af koden, ekstra kontrol af de mere risikable Unity-kald, en lagerkvote pr. verden og et netværksbudget pr. indhold. Her kan du se de konkrete grænser, hvad der sker ved en overskridelse, og hvordan du holder scriptet inden for dem.

## Beregningsbudget [#compute-budget]

Hver indlæst kopi af dit indhold (verdenen, hver spawnet prop og hver avatar) har en tidspulje, som alle dens scriptkomponenter deler. Alle kald til dine scripts trækker på puljen, både et `Update`, en fysikcallback, en spillerhændelse og en modtaget besked. Spillet måler den faktiske tid fra kaldet til din kode, til den returnerer, inklusive den tid, der bruges på de Unity- og CVR-kald, scriptet foretager.

| Indstilling | Verden | Prop eller avatar |
| --- | --- | --- |
| Fuld tidspulje | 10000 ms | 500 ms |
| Genopfyldningshastighed | 200 ms pr. sekund | 50 ms pr. sekund |
| Mindste tidsbudget pr. kald | 10 ms | 2 ms |
| Største tidsbudget pr. kald | 200 ms | 50 ms |

Før hvert kald fylder spillet puljen op svarende til den tid, der er gået siden sidste kald, dog højst til puljens fulde kapacitet. Kaldet må derefter køre, så længe der er tid i puljen, men får altid mindst minimumsbudgettet og højst maksimumsbudgettet. Bagefter trækkes den tid, kaldet brugte, fra puljen. I praksis har et verdensscript ca. 200 ms til beregninger pr. sekund i realtid (20 %), mens et propscript eller avatarscript har ca. 50 ms (5 %). Bruger scriptet mere tid end det, tømmes puljen, og alle efterfølgende kald får kun minimumsbudgettet.

Det første billede er en undtagelse. Indtil det første fysiktrin for indholdet er gennemført, kan et kald bruge hele tidspuljen uden den normale maksimumsgrænse. Oprettelsen af scriptkomponenterne, gendannelsen af deres feltværdier og de første hændelser kan derfor tage op til 10 s i en verden eller 0,5 s på en prop eller avatar.

### Konsekvenser ved overskridelse af tidsbudgettet [#what-a-call-that-runs-over-does]

Spillet afbryder kaldet med det samme, og loggen viser en `TrapException`. Hvad der derefter sker, afhænger af tidspunktet for afbrydelsen.

| Tidspunkt | Konsekvens |
| --- | --- |
| Under oprettelsen af scriptkomponenterne og gendannelsen af deres gemte feltværdier | Loggen viser `WasmVM threw a trap exception:` sammen med årsagen. Spillet markerer indholdets scripts som gået ned, og ingen af indholdets scriptkomponenter modtager flere hændelser. |
| Under en senere hændelse | Loggen viser en `TrapException`. Spillet bliver ved med at kalde indholdets scripts, men et modul, der er blevet afbrudt midt i koden, kan ikke fortsætte. Alle efterfølgende kald til indholdets scripts fejler straks med endnu en `TrapException`. Ingen af dem kører igen, før indholdet indlæses på ny. De ændringer, det afbrudte kald var i gang med, bliver stående i en ufuldstændig tilstand. |

Ved en uhåndteret undtagelse i din kode gælder andre regler. Spillet fanger undtagelsen ved afslutningen af hændelsen, skriver den til loggen og fortsætter (se [Kompileringsfejl og fejlfinding](errors-and-debugging.md#exceptions-in-your-script)). Hvis du vil standse indholdets scripts med vilje, skal du kalde `CVRUtils.CrashVM()` fra navnerummet `CVR`. Loggen viser `Purposely crashing the WasmVM.`, og ingen af indholdets scriptkomponenter modtager flere hændelser. `CVRUtils` findes kun i WASM-buildet og ikke i den udgave af API'et fra CCK, som Unity kompilerer dine scripts mod. Placér derfor kaldet inden for `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Fysikfrekvens [#physics-rate]

`FixedUpdate` kører ikke med Unitys normale frekvens på 50 trin pr. sekund. Spillet fastlægger `Time.fixedDeltaTime` ud fra headsettets opdateringsfrekvens i VR og ud fra grænsen for billedfrekvensen i skrivebordstilstand (144, hvis der ingen grænse er). Frekvensen ligger mellem 30 og 144 trin pr. sekund, og spillet sænker den trinvist, når billederne tager længere tid at beregne. Frekvensen varierer mellem spillere og kan ændre sig, mens spillet kører, så læs `Time.fixedDeltaTime` i stedet for at regne med en fast værdi.

## Tråde og hukommelse [#threads-and-memory]

Scripts kører i én tråd. Der er ingen arbejdstråde, og kode med `async` fortsætter på samme tråd, så `await` gør det ikke muligt at udføre arbejde parallelt.

Spillet sætter ingen særskilt hukommelsesgrænse for scripts. Den hukommelse, scriptet allokerer, frigives først, når indholdet fjernes fra hukommelsen, også selv om garbage collectoren har frigivet den internt i scriptet. Et stort array, der allokeres én gang, optager derfor hukommelsen under hele sessionen.

## Ekstra kontrol af Unity-kald [#guards]

Spillet kontrollerer argumenterne i en række Unity-kald, der kan påvirke spillet eller andet indhold negativt. Et afvist kald kaster en undtagelse med den angivne meddelelse i scriptet (loggen viser typen `InvalidOperationException`. Se [Undtagelser i dit script](errors-and-debugging.md#exceptions-in-your-script) for at læse, hvordan den fanges). Hvis en værdi blot begrænses til et interval, ændrer spillet den uden en fejlmeddelelse. De fleste af disse kald er i forvejen forbeholdt verdener.

| Kald | Grænse | Meddelelse ved afvisning |
| --- | --- | --- |
| Oprettelse af teksturer og renderteksturer | Højst 16384 pixel pr. side og 1 GiB pr. tekstur | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller `RenderTexture size is too large: ...` |
| Oprettelse af teksturer med `createUninitialized: true` | Afvises | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Kun id'er, som `Shader.PropertyToID` har returneret for et navn, der starter med `_CCK`, `_AudioTexture` eller `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Indstilling af `Physics.gravity` eller `Physics2D.gravity` | Størrelsen skal være endelig og højst 1000 | `Physics.gravity magnitude is capped at 1000.` (eller `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, områdeomkostninger for NavMesh og `NavMesh.avoidancePredictionTime` | Værdierne skal være endelige. Skyggeafstanden begrænses til 0 til 10000, kaskadeinddelingerne til 0 til 1 og forudsigelsestiden til 0 til 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Lag- eller områdeindeks fra 0 til 31 | `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Kun agentindstillinger, som verdenens scripts selv har oprettet | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Lag 13 til 15 fjernes altid fra masken | Ingen, værdien ændres |
| `AudioClip.Create` | 1 til 8 kanaler, 1000 til 192000 Hz, mindst én sample og højst 48.000.000 for antallet af samples ganget med antallet af kanaler | `AudioClip.Create: invalid length/channels/frequency.` eller `AudioClip.Create: clip is too large to be created at runtime.` |

Lydkilder, som et script tilføjer med `AddComponent`, føres gennem spillets mixer til lydeffekter i verdenen. `AudioSource.PlayClipAtPoint` tæller som verdenslyd i et verdensscript og ellers som proplyd.

Når en verden fjernes fra hukommelsen, gendanner spillet de globale indstillinger, som verdensscripts har ændret. `Time.timeScale` sættes tilbage til 1, tyngdekraften til `(0, -9.81, 0)` og 2D-lagenes kollisionsmasker og skyggeindstillingerne til deres standardværdier. Spillet nulstiller de globale shaderværdier, som scriptet har ændret, frigiver de midlertidige renderteksturer, scriptet har beholdt, og fjerner de NavMesh-data, forbindelser og agentindstillinger, det har oprettet.

## Fillager [#file-storage]

Hele API'et er beskrevet på siden [Fillager](file-storage.md).

| Grænse | Værdi |
| --- | --- |
| Kvote | Den værdi, spilleren har valgt på siden med tilladelser. Kvoten er 4 MB, hvis spilleren har accepteret standardværdien i din anmodning, og 0, hvis spilleren aldrig har svaret. Hver gemt fil tæller med i kvoten med sine data plus 129 byte plus filnavnet. Overskrider et skrivekald kvoten, kaster det en undtagelse uden at skrive noget. |
| Filer | 1000 pr. verden, inklusive spillets egen indeksfil. |
| Filnavne | Højst 100 tegn, ASCII, uden tegn, som Windows ikke tillader i filnavne. |
| Tilgængelighed | Kun verdensscripts, efter at spilleren har givet tilladelsen File Storage. I det nuværende klientbuild kræver oprettelse af en fil også Read User Files. |

## Netværk [#networking]

[Netværk](networking.md) beskriver, hvordan grænserne gælder for køen og samlingen af beskeder. Hver indlæst kopi af et stykke indhold har sit eget budget.

| Grænse | Værdi | Konsekvens ved overskridelse |
| --- | --- | --- |
| Beskedstørrelse | 8113 byte nyttedata | Beskeden kasseres ved kald til `SendMessage` uden fejlmeddelelse |
| Afsendelseshastighed over tid | 8 KB pr. sekund | Beskederne venter i køen |
| Kortvarig spidsbelastning | 32 KB | Beskederne venter, til der igen er plads i budgettet |
| Kø | 256 KB | Nye beskeder kasseres uden fejlmeddelelse |

## Første build og indlæsning [#startup-cost]

Første gang CCK bygger på en maskine, henter det .NET SDK, WASI SDK og CCK's WASM-modul til mappen med CVR's buildværktøjer. De genbruges ved senere builds. Spillet fungerer på samme måde. Første gang det indlæser dit indhold, kompilerer det modulet og gemmer resultatet i cachen. Ved senere indlæsninger bruger spillet cachen, hvilket går meget hurtigere.

## Overholdelse af grænserne [#staying-inside-the-limits]

| Undgå | Konsekvenser og alternativer |
| --- | --- |
| Lange løkker under en enkelt hændelse | For props og avatarer er 50 ms den absolutte grænse pr. kald, og med en tom tidspulje får kaldet kun 2 ms. Fordel arbejdet over flere billeder. |
| Allokering af store arrays i hvert billede | Hukommelsesforbruget vokser, og hukommelsen frigives ikke. Allokér én gang, og genbrug arrayet. |
| Mange Unity- eller CVR-kald fra hver scriptkomponent i hvert billede | Hvert kald kræver overførsel af kontrollen til spillet. Gem værdier i cachen, og saml arbejdet i færre kald (se [Ydeevne](performance.md)). |
| Forespørgsler på alle spillere i hvert billede | Vedligehold din egen liste ved hjælp af `OnPlayerJoined` og `OnPlayerLeft`. |
| Afsendelse af tilstand i hvert billede | Send tilstanden, når den ændrer sig, og hold hyppige beskeder små. |

## Relaterede sider [#related]

[Ydeevne](performance.md) beskriver, hvordan du holder scriptet inden for beregningsbudgettet. [Kørselsforløb](runtime-lifecycle.md) viser, hvilke kald der trækker på budgettet, og [Kompileringsfejl og fejlfinding](errors-and-debugging.md) viser de loglinjer, som grænserne kan give anledning til.
