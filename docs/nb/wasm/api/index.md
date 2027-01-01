---
title: API-referanse
description: "Kall i WASM-skript i ChilloutVR, hvordan typesidene viser tilgang i verdener, propper og avatarer, hvilke objekter du kan endre, og avviste kall."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fabb4a393921"
---

I tillegg til vanlig C# kan `WasmBehaviour`-skript bruke tre grupper av API-er: ChilloutVRs API, hjelpefunksjonene i `WasmScripting` og store deler av Unitys API. Siden beskriver innholdet i hver gruppe, hvordan typesidene viser tilgjengeligheten, hvilke objekter du kan endre, og hva som skjer når et kall ikke fungerer i skriptets innholdstype.

Denne delen av referansen gjelder CCK 4.0.3-Preview.2-WASM (CCK WASM-modul 0.0.86) og spillbuilden public-scripting fra 2027-01-01 (build-ID 27823568).

## Tilgjengelige API-er [#what-you-can-call]

| Gruppe | Navnerom | Innhold | Referanse |
| --- | --- | --- | --- |
| ChilloutVRs API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, samt `Networking` og `SendType` (i `CVR` i builden og i `WasmScripting` i Unity, så importer begge navnerommene) | [CVR-API-et](cvr-bindings.md) |
| Hjelpefunksjoner for skripting | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` og attributtene for serialisering og hendelser | [CVR-API-et](cvr-bindings.md), [BufferReader og BufferWriter](buffer-reader-writer.md), [Tilgjengelige attributter](available-attributes.md) |
| Unitys API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Omtrent 320 typer for posisjon, rotasjon og skalering, fysikk, gjengivelse, lyd, animasjon, grensesnitt, tekst og navigasjon | [Oversikt over UnityEngine](unity-surface.md), [Typereferanse](/wasm/api/types/), [Bindingsoversikt](bindings-surface.mdx) |
| Vanlig C# | `System` og resten av .NET | Matematikk, strenger, samlinger, LINQ og Unitys verdityper som `Vector3`, `Quaternion` og `Color` | Kjører i selve skriptet uten kall til spillet og fungerer derfor i alle innholdstyper |

Alt annet, som `Application`, `PlayerPrefs` og korutiner, er utilgjengelig. [Utilgjengelige API-er](not-exposed.md) beskriver vanlige begrensninger og hvilke alternativer som finnes.

## Kompilering i Unity og i builden [#write-code-that-compiles-in-unity-and-in-the-build]

Skriptet kompileres to ganger. Unity kompilerer det mot CCKs kopi av API-et, slik at du kan redigere skriptet og fylle inn feltene i Inspector. Under byggingen kompilerer CCK skriptet på nytt mot API-et spillet bruker, CCK WASM-modul 0.0.86. Det er den andre kompileringen som er avgjørende, og API-ene samsvarer ikke helt.

| I Unity | I builden | Løsning |
| --- | --- | --- |
| Unity-medlemmer som mangler binding, som `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Mangler. Byggingen mislykkes, vanligvis med CS0103, CS0117, CS0246 eller CS1061 | Utelat dem. Legg attributter som bare brukes i Unity, inne i `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` og `SendType` ligger i `WasmScripting` | De ligger i `CVR` | Skriv `using CVR;` og `using WasmScripting;` og bruk de korte navnene |
| `WasmAccessDeniedException` finnes | Finnes ikke under det navnet | Fang `Exception`, se [Unntak du kan fange](#errors-you-can-catch) |
| `CVRFile.Bytes` er en `byte[]` | Den er en `Span<byte>` | Bruk verdien som et utsnitt av bufferen |
| `CVR.CVRCamera` finnes | Mangler | Unngå typen, se [CVR-kameraer](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` mangler | De finnes | Legg kode som bruker dem, inne i `#if CVR_SCRIPTING_ENVIRONMENT`. Bare `CVRUtils.CrashVM()` har noen virkning, se [Grenser](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` ligger i `ABI_RC.Core` | Den heter `CVR.CVRLayers` | Bruk lagnumrene fra [Lag](/cck/layers#the-layer-table) |

Ett navn er tvetydig ved begge kompileringene. Med både `using CVR;` og `using UnityEngine;` kan `Avatar` vise til enten `CVR.Avatar` eller `UnityEngine.Avatar`. Skriv derfor `CVR.Avatar`, ellers mislykkes kompileringen med CS0104.

Under byggingen definerer CCK også ett av symbolene `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` eller `CVR_SCRIPTING_CONTEXT_AVATAR` avhengig av innholdstypen. Med `#if CVR_SCRIPTING_CONTEXT_WORLD` kan du dermed utelate kode som bare skal kjøre i verdener, fra en prop. Unity definerer ingen av symbolene, og `WasmUtils.GetObjectContext()` gir deg tilsvarende informasjon under kjøring.

`CVR_SCRIPTING_ENVIRONMENT` er definert i alle builds og aldri i Unity, slik at `#if CVR_SCRIPTING_ENVIRONMENT` skjuler navn som bare finnes i builden, for Unity, og `#if !CVR_SCRIPTING_ENVIRONMENT` utelater kode som bare brukes i Unity, fra builden (se [Symboler for betinget kompilering](../authoring.md#compile-defines)).

## Typesider [#reading-a-type-page]

Hver type med binding har en side under [Typereferanse](/wasm/api/types/). Hvert medlem har tre merker, ett for verdensskript, ett for propskript og ett for avatarskript.

| Merke | Betydning |
| --- | --- |
| Works | Kallet fungerer. Kolonnen Access viser hvilke objekter det godtar |
| Limited | Bare enkelte overlastede varianter fungerer her, eller tilgangen er begrenset til lesing eller skriving |
| Does nothing | Medlemmet fungerer bare i verdener. I en prop eller avatar kompilerer det, men kallet gjør ingenting og returnerer en standardverdi |
| Throws | Kallet kaster et unntak her. I avatarer gjelder dette alle medlemmer med tilgangskontroll |

| Access | Betydning |
| --- | --- |
| none | Ingen kontroll, slik at kallet også fungerer i avatarskript |
| any target | Godtar alle objekter. Kaster aldri unntak i verdener eller propper og alltid unntak i avatarer |
| own or other content | Godtar eget og annet innhold i scenen. En prefab-ressurs fører til unntak |
| own content only | Kaster unntak hvis objektet ikke tilhører ditt eget innhold |
| spawner's copy only | For en prop kan bare skriptkopien på klienten til spilleren som satte den ut, bruke kallet. Verdensskript passerer alltid kontrollen |

Lesing og skriving av samme egenskap har ofte ulike krav. Du kan lese `Transform.position` fra annet innhold, men bare skrive til eget innhold. [Bindingsoversikten](bindings-surface.mdx) samler den samme informasjonen om alle medlemmer i ett søk, og viser om spillet beholder hver komponenttype på avatarer, propper og verdener.

## Eget innhold [#your-own-content]

De fleste kall som bruker et objekt, kontrollerer først hvilket innhold objektet tilhører.

| Skript på | Eget innhold |
| --- | --- |
| En verden | Alle objekter i verdenens egen scene, inkludert objekter skriptet oppretter der |
| En prop | Proppens rotobjekt og alle underordnede objekter |
| En avatar | Ingen tilgjengelige objekter i gjeldende spillbuild, se nedenfor |

Alt annet regnes som annet innhold, inkludert spillere og avatarene deres, andre propper, portaler og spillets egne objekter. Lesing av annet innhold fungerer vanligvis, mens endringer fører til unntak. For prefab-ressurser som ikke ligger i en scene, avviser spillet alle kall, også lesing og `Instantiate`. Hvis du vil sette ut kopier av et objekt i en verden, behold derfor et deaktivert malobjekt i scenen og instansier det. Statiske medlemmer som `Physics.Raycast` og `Time.time` har ikke noe målobjekt, så tilgangen avhenger bare av innholdstypen skriptet kjører i.

Propskript kjører på alle klienter som har proppen lastet inn og tillater skriptene gjennom innholdsfilteret Scripts (som standard klientene til spilleren som satte ut proppen, og vennene til spilleren). Skriptkopien på klienten til spilleren som satte ut proppen, har eierstatus, og enkelte kall, som `Prop.Destroy()`, er forbeholdt denne kopien. Med `WasmUtils.GetOwnerContext()` kan skriptet finne ut hvilken kopi det kjører i. Verdensskript kjører også på alle klienter og passerer alle eierkontroller.

Avatarskript lastes inn og kjører, men i gjeldende spillbuild får de ingen eier. Alle kall med tilgangskontroll kaster derfor unntak. Det gjelder alle Unity-medlemmer unntatt `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` og `Object.GetHashCode`, samt alle CVR-kall som endrer noe. Vanlig C#, de fleste lesemetodene i CVR (unntatt `Player.GetUserId()` og `GetUsername()`), `Networking`, `CVRInput` og kontroller med `== null` fungerer fortsatt. Typesidene viser tilgjengeligheten for hvert medlem.

Bruk `WasmUtils.GetScopeContext(obj)` til å sjekke tilgangen før du endrer et objekt. Metoden returnerer `Self` for eget innhold, `ExternalContent` for alt annet og `None` for en prefab-ressurs. Dette verdensskriptet eller propskriptet roterer objektet du angir, forutsatt at objektet tilhører samme verden eller prop.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Play Mode i Unity tester ingen av disse kontrollene. I editoren behandler CCK alle objekter som eget innhold og alle skript som eiere, så kall som kaster unntak i spillet, fungerer der. Test verdensskript med Build & Test i spillet. Build & Test setter ikke ut propper i gjeldende spillbuild. Last derfor opp proppen, sett den ut og test den fra en annen klient som ikke satte den ut. Denne klienten kjører bare propskriptet hvis spilleren er en venn av deg eller har satt filteret Scripts for propper til Show.

## Kall som ikke fungerer i skriptets innholdstype [#when-a-call-does-not-work-where-you-are]

Fire ulike utfall er mulige, og bare det første viser seg under byggingen.

| Utfall | Når | Resultat |
| --- | --- | --- |
| Byggingen mislykkes | Medlemmet finnes ikke i buildens API | En C#-feil i CCKs byggeutdata, vanligvis CS0103, CS0117, CS0246 eller CS1061, selv om Unity kompilerte skriptet |
| Kallet gjør ingenting | Et propskript eller avatarskript kaller et medlem som bare fungerer i verdener | Ingen feil. Tall returneres som 0, `bool` som false og strukturer med nullstilte verdier. Strenger og tabeller fra Unity-medlemmer returneres som `null`, mens CVR-medlemmer som `FileStorage` returnerer tomme verdier. Et kall som skal returnere et objekt, returnerer `null` eller et objekt som ikke er `null`, men som ikke representerer et reelt objekt. Bruk av det fører til unntak med meldingen `Handle resolves to ..., expected ...` eller påvirker et annet av dine egne objekter |
| Kallet kaster unntak | En tilgangskontroll mislykkes, en grense nås eller medlemmet mangler implementasjon | Et unntak med spillets feilmelding, se nedenfor |
| Skriptet avbrytes | Ett kall overskrider tidsbudsjettet | Se [Grenser](../limits.md) |

Delt kode som kan brukes i en prop, bør sjekke `WasmUtils.GetObjectContext()` før den kaller et medlem som bare fungerer i verdener, fordi kallet ikke gir noen tilbakemelding om at det var uten virkning.

### Unntak du kan fange [#errors-you-can-catch]

Dette er de vanligste feilmeldingene.

| Melding | Årsak |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Du forsøkte å endre noe utenfor ditt eget innhold |
| `... requires Self or ExternalContent scope, the target object is None.` | Objektet er en prefab-ressurs |
| `... requires Any owner context, this script runs as None.` | Et avatarskript kalte et medlem med tilgangskontroll |
| `... requires Self owner context, this script runs as Other.` | En skriptkopi på en annen klient enn den som satte ut proppen, kalte et medlem som er forbeholdt eieren |
| `The method or operation is not implemented.` | Medlemmet finnes, men mangler foreløpig implementasjon (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` og andre | En sikkerhetsgrense, se [Grenser og sikkerhetsregler](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Spilleren har ikke gitt tillatelse til fillagring |

Det første ordet i en feilmelding om tilgang angir medlemmet med spillets egen navngiving, for eksempel `Transform_set_position_1` for setteren til `Transform.position`.

Hva `catch` mottar, avhenger av hvordan skriptet ble bygd. I en vanlig build (Build & Test eller opplasting) kommer alle feil som spillet rapporterer, som en `WasmScripting.WasmRemoteException` med feilmeldingen ovenfor. Typen finnes bare i builden, så Unity kan ikke kompilere en `catch` for den. I en feilsøkingsbuild (Play Mode i Unity eller med feilsøking aktivert i `CCKWasmProjectDescriptor`) pakker CCK inn alle unntak som kastes inne i en `try`, før `catch` mottar dem, også feil fra din egen kode. Da inneholder `e.Message` ikke den egentlige meldingen (innpakningen har ingen egen melding, og uten aktivert refleksjon ser den ut som `Exception_WasThrown, ...`), mens det egentlige unntaket ligger i `e.InnerException`. Fang derfor `Exception` uten å angi en mer spesifikk type, og les `e.GetBaseException().Message`, som i eksempelet ovenfor. En `catch` med en spesifikk unntakstype, som `catch (IndexOutOfRangeException)`, fanger unntaket i en vanlig build, men aldri i en feilsøkingsbuild.

Spillet skriver også en linje som `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` og hele unntaket til spilloggen, uansett om skriptet fanger unntaket. Unntak som skriptet ikke fanger, logges også (fra `OnWorldPermissionsChanged` vises de i stedet som en `TrapException`, se [Verdenstillatelser](../world-permissions.md#when-your-script-learns-the-answer)). Hvis hendelsen sendes til alle skriptene dine samtidig, som `Update`, avbrytes den også for de øvrige skriptene. Skriptkomponentene i samme verden eller prop som fortsatt venter på `Update`, går glipp av hendelsen i dette bildet.

### Objektreferanser [#objects-you-hold]

Objekter fra API-et er referanser til objekter i spillet og ligger i en tabell for skriptet på denne klienten. Sjekk dem med `== null`, som undersøker om objektet fortsatt finnes i spillet. `is null`, `?.` og `??` sjekker bare C#-variabelen. Et objekt som er fjernet, er lik `null` ved sammenligning, og kall på det kaster unntak.

En referanse har ingen betydning utenfor skriptet på denne klienten, så lagre den aldri med fillagring eller send den i en nettverksmelding. Send i stedet en stabil verdi, for eksempel `Player.GetNetworkId()` eller en indeks i en tabell med egne objekter. Tabeller du får tilbake, for eksempel fra `Player.GetAllPlayers()` eller `GetComponents<T>()`, er kopier som opprettes ved kallet. Kall metoden på nytt når du trenger oppdaterte data, og behold de innhentede verdiene i felter fremfor å hente dem i hvert bilde (se [Ytelse](../performance.md)).

All kode i skriptet kjører på spillets hovedtråd, inne i hendelsen som kalte den. Refleksjon er deaktivert med mindre du aktiverer den i `CCKWasmProjectDescriptor`, noe som gjør modulen mye større.

## Referansesider etter emne [#where-to-find-each-area]

| Oppgave | Side |
| --- | --- |
| Finne spillere, propper, avatarer og portaler | [CVR-API-et](cvr-bindings.md) |
| Flytte den lokale spilleren, endre fart, hopp eller tyngdekraft | [LocalPlayer.CharacterController](character-controller.md) |
| Lese eller overstyre spillerens inndata | [Inndata i CVR](cvr-input.md) |
| Skjule propper eller andre spillere | [Verdensinnstillinger](world-settings.md) |
| Bruke spillerens kamera eller egne kameraer | [CVR-kameraer](cvr-camera.md) |
| Sende data til andre spillere | [Nettverks-API-et](../networking.md) og [BufferReader og BufferWriter](buffer-reader-writer.md) |
| Lagre data mellom besøk | [Fillagring](../file-storage.md) og [Verdenstillatelser](../world-permissions.md) |
| Sette felter i Inspector, kalle metoder fra knapper | [Tilgjengelige attributter](available-attributes.md) og [Serialisering](../serialization.md) |
| Reagere på spillere som blir med, utløsere og inndata | [Hendelser](../events.md) |
| Bruke Unity-typer og finne begrensningene deres | [Oversikt over UnityEngine](unity-surface.md) |
| Finne ut hvorfor noe mangler | [Utilgjengelige API-er](not-exposed.md) |
| Sjekke ett medlem | [Typereferanse](/wasm/api/types/) eller [Bindingsoversikt](bindings-surface.mdx) |
