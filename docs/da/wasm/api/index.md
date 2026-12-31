---
title: API-reference
description: De kald, et WASM-script i ChilloutVR kan foretage, betydningen af tilgængeligheden for verdener, props og avatarer på typesiderne, hvilke objekter du må ændre, og hvad der sker, når et kald ikke virker dér, hvor scriptet kører.
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fe451dd01c74"
---

Ud over almindelig C#-kode kan dine `WasmBehaviour`-scripts bruge ChilloutVR's API, hjælpefunktionerne i `WasmScripting` og en stor del af Unitys API. Her kan du se, hvad hver del indeholder, hvordan typesiderne angiver tilgængeligheden, hvilke objekter scriptet må ændre, og hvad der sker, når et kald ikke virker dér, hvor scriptet kører.

Dette afsnit beskriver CCK 4.0.3-Preview.2-WASM (CCK WASM-modul 0.0.86) og klientbuildet public-scripting fra 2026-12-31 (build 27800895).

## Tilgængelige API'er [#what-you-can-call]

| Del | Navnerum | Indhold | Dokumentation |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` samt `Networking` og `SendType` (i `CVR` i buildet og i `WasmScripting` i Unity, så importér begge navnerum) | [CVR API](cvr-bindings.md) |
| Hjælpefunktioner til scripts | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` samt attributter til serialisering og hændelser | [CVR API](cvr-bindings.md), [BufferReader og BufferWriter](buffer-reader-writer.md), [Tilgængelige attributter](available-attributes.md) |
| Unity API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Ca. 320 typer til transformer, fysik, rendering, lyd, animation, brugerflade, tekst og navigation | [UnityEngine-grænsefladen](unity-surface.md), [Typereference](/wasm/api/types/), [Bindingskatalog](bindings-surface.mdx) |
| Almindelig C# | `System` og resten af .NET | Matematik, strenge, samlinger, LINQ og Unitys værdityper som `Vector3`, `Quaternion` og `Color` | Kører i selve scriptet uden kald til spillet og virker derfor på alle indholdstyper |

Andre API'er, f.eks. `Application`, `PlayerPrefs` og korutiner, er helt utilgængelige. Siden [API'er uden bindinger](not-exposed.md) gennemgår de mest almindelige begrænsninger og alternativerne.

## Kode, der kan kompileres i Unity og i buildet [#write-code-that-compiles-in-unity-and-in-the-build]

Scriptet kompileres to gange. Unity kompilerer det mod CCK's kopi af API'et, så du kan redigere scriptet og udfylde dets felter i Inspector. Under build kompilerer CCK det igen mod det API, spillet bruger, nemlig CCK WASM-modul 0.0.86. Den anden kompilering er afgørende, og de to API'er er ikke helt ens.

| I Unity | I buildet | Fremgangsmåde |
| --- | --- | --- |
| Unity-medlemmer uden bindinger, f.eks. `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Mangler. Buildet fejler, som regel med CS0103, CS0117, CS0246 eller CS1061 | Udelad dem. Placér attributter, der kun findes i Unity, inden for `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` og `SendType` ligger i `WasmScripting` | De ligger i `CVR` | Skriv `using CVR;` og `using WasmScripting;`, og brug de korte navne |
| `WasmAccessDeniedException` findes | Findes ikke under det navn | Fang `Exception`, se [Undtagelser, scriptet kan fange](#errors-you-can-catch) |
| `CVRFile.Bytes` er et `byte[]` | Det er et `Span<byte>` | Brug værdien som et span |
| `CVR.CVRCamera` findes | Mangler | Undlad at bruge den, se [CVR-kameraer](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` mangler | De findes | Placér kode, der bruger dem, inden for `#if CVR_SCRIPTING_ENVIRONMENT`. Kun `CVRUtils.CrashVM()` har nogen virkning, se [Grænser](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` ligger i `ABI_RC.Core` | Typen hedder `CVR.CVRLayers` | Brug lagnumrene fra [Lag](/cck/layers#the-layer-table) |

Ét navn giver konflikt ved begge kompileringer. Med både `using CVR;` og `using UnityEngine;` kan `Avatar` referere til enten `CVR.Avatar` eller `UnityEngine.Avatar`. Skriv derfor `CVR.Avatar`, ellers fejler kompileringen med CS0104.

Buildet definerer også et af symbolerne `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` eller `CVR_SCRIPTING_CONTEXT_AVATAR` alt efter indholdstypen. Med `#if CVR_SCRIPTING_CONTEXT_WORLD` undgår du derfor at medtage kode forbeholdt verdener i en prop. Unity definerer ingen af symbolerne, og `WasmUtils.GetObjectContext()` giver samme oplysning under kørsel.

`CVR_SCRIPTING_ENVIRONMENT` er defineret i alle builds og aldrig i Unity. Med `#if CVR_SCRIPTING_ENVIRONMENT` kan du derfor skjule navne, der kun findes i buildet, for Unity, mens `#if !CVR_SCRIPTING_ENVIRONMENT` holder kode, der kun virker i Unity, ude af buildet (se [Præprocessorsymboler](../authoring.md#compile-defines)).

## Typesidernes oplysninger [#reading-a-type-page]

Hver bundet type har en side under [Typereference](/wasm/api/types/). Hvert medlem har tre statusmærker, ét for verdensscripts, ét for propscripts og ét for avatarscripts.

| Statusmærke | Betydning |
| --- | --- |
| Works | Kaldet udføres. Kolonnen Access angiver, hvilke objekter medlemmet accepterer |
| Limited | Kun visse overbelastninger eller kun læsning eller skrivning virker her |
| Does nothing | Medlemmet er forbeholdt verdener. I en prop eller avatar kompileres kaldet, men gør ingenting og returnerer en standardværdi |
| Throws | Kaldet kaster en undtagelse her. På avatarer gælder det alle medlemmer med adgangskontrol |

| Access | Betydning |
| --- | --- |
| none | Ingen kontrol, så medlemmet virker også i avatarscripts |
| any target | Accepterer alle objekter. Kaster aldrig en undtagelse i verdener og på props og kaster altid en undtagelse på avatarer |
| own or other content | Accepterer eget indhold og andet indhold i scenen. Et prefabasset medfører en undtagelse |
| own content only | Kaster en undtagelse, medmindre objektet hører til dit eget indhold |
| spawner's copy only | På en prop er kaldet forbeholdt den kopi af scriptet, der kører hos spilleren, som spawnede proppen. Verdensscripts består altid kontrollen |

Læsning og skrivning af samme egenskab har ofte forskellige krav. Ved læsning accepterer `Transform.position` også andet indhold, mens skrivning kræver eget indhold. [Bindingskataloget](bindings-surface.mdx) indeholder de samme oplysninger om alle medlemmer i én søgning og viser desuden, om spillet beholder hver komponenttype på avatarer, på props og i verdener.

## Eget indhold [#your-own-content]

De fleste kald, der bruger et objekt, kontrollerer først, hvem objektet tilhører.

| Script på | Dit eget indhold |
| --- | --- |
| En verden | Alle objekter i verdenens egen scene, herunder objekter, som dit script opretter dér |
| En prop | Proppens rodobjekt og alle objekter under det |
| En avatar | Ingen objekter, der kan bruges i det aktuelle klientbuild, se nedenfor |

Alt andet regnes som andet indhold, herunder spillere og deres avatarer, andre props, portaler og spillets egne objekter. Læsning af andet indhold virker som regel, mens ændringer kaster en undtagelse. Alle kald på prefabassets, der ikke befinder sig i en scene, bliver afvist, også læsekald og `Instantiate`. Hvis du vil spawne kopier i en verden, skal du derfor beholde et deaktiveret skabelonobjekt i scenen og instansiere det. Statiske medlemmer som `Physics.Raycast` og `Time.time` har intet målobjekt og afhænger derfor kun af, hvor scriptet kører.

Propscripts kører på alle klienter, som har indlæst proppen, og hvor indholdsfilteret Scripts tillader, at scriptet kører (som standard hos spilleren, der spawnede proppen, og spillerens venner). Kopien på den computer, hvor proppen blev spawnet, er ejer. Enkelte kald, f.eks. `Prop.Destroy()`, er forbeholdt denne kopi. `WasmUtils.GetOwnerContext()` oplyser, hvilken kopi scriptet er. Verdensscripts kører også på alle klienter og består alle ejerkontroller.

Avatarscripts indlæses og kører, men i det aktuelle klientbuild har de ingen ejer, så alle kald med adgangskontrol kaster en undtagelse. Det gælder alle Unity-medlemmer bortset fra `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` og `Object.GetHashCode`, samt alle CVR-kald, der ændrer noget. Almindelig C#, de fleste CVR-læsemetoder (bortset fra `Player.GetUserId()` og `GetUsername()`), `Networking`, `CVRInput` og kontroller med `== null` virker stadig. Typesiderne angiver tilgængeligheden for hvert medlem.

Kald `WasmUtils.GetScopeContext(obj)` for at kontrollere adgangen, før scriptet ændrer et objekt. Metoden returnerer `Self` for eget indhold, `ExternalContent` for alt andet indhold og `None` for et prefabasset. Dette verdens- eller propscript roterer det objekt, du tildeler, hvis det hører til samme verden eller prop.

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

Unitys Play Mode tester ingen af disse adgangsregler. I editoren behandler CCK alle objekter som eget indhold og alle scripts som ejere, så kald, der kaster en undtagelse i spillet, virker fint dér. Test verdensscripts i spillet med Build & Test. I det aktuelle klientbuild spawner Build & Test ingen props. Upload derfor proppen, spawn den, og kontrollér den igen fra en anden klient, der ikke spawnede den. Den pågældende klient kører kun proppens script, hvis dens spiller er din ven eller har sat filteret Scripts for props til Show.

## Kald, der ikke virker på indholdstypen [#when-a-call-does-not-work-where-you-are]

Der er fire mulige udfald, hvoraf kun det første viser sig under build.

| Udfald | Hvornår | Resultat |
| --- | --- | --- |
| Buildet fejler | Medlemmet findes ikke i buildets API | En C#-fejl i CCK's buildoutput, som regel CS0103, CS0117, CS0246 eller CS1061, selv om Unity kompilerede scriptet |
| Kaldet gør ingenting | Et verdensspecifikt medlem kaldes fra et propscript eller avatarscript | Ingen fejl. Tal returneres som 0, `bool` er false, og structs nulstilles. Strenge og arrays fra Unity-medlemmer returneres som `null`, mens CVR-medlemmer som `FileStorage` returnerer tomme strenge eller arrays. Et kald, der skulle returnere et objekt, returnerer `null` eller et objekt, der ikke er `null`, men heller ikke svarer til et reelt objekt. Kald på objektet kaster `Handle resolves to ..., expected ...` eller virker på et andet af dine objekter |
| Kaldet kaster en undtagelse | En adgangskontrol fejler, en grænse nås, eller medlemmet er ikke implementeret | En undtagelse med spillets fejlmeddelelse, se nedenfor |
| Scriptet afbrydes | Et kald overskrider sit tidsbudget | Se [Grænser](../limits.md) |

Fælles kode, der også kan bruges på en prop, bør kontrollere `WasmUtils.GetObjectContext()`, før den kalder et medlem forbeholdt verdener. Scriptet får nemlig ingen besked bagefter om, at kaldet ikke havde nogen virkning.

### Undtagelser, scriptet kan fange [#errors-you-can-catch]

Her er de mest almindelige fejlmeddelelser.

| Fejlmeddelelse | Årsag |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Scriptet ændrede noget uden for dit eget indhold |
| `... requires Self or ExternalContent scope, the target object is None.` | Objektet er et prefabasset |
| `... requires Any owner context, this script runs as None.` | Et avatarscript kaldte et medlem med adgangskontrol |
| `... requires Self owner context, this script runs as Other.` | En kopi af et propscript hos en anden spiller end den, der spawnede proppen, kaldte et medlem forbeholdt ejeren |
| `The method or operation is not implemented.` | Medlemmet findes, men har endnu ingen funktion (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` og andre | En sikkerhedsgrænse, se [Grænser og sikkerhedsregler](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Spilleren har ikke givet tilladelse til fillageret |

Det første ord i en adgangsfejl angiver medlemmet med spillets egen notation, f.eks. `Transform_set_position_1` for skrivemetoden til `Transform.position`.

Hvad din `catch` modtager, afhænger af buildtypen. I et normalt build (Build & Test eller upload) modtager scriptet alle fejl fra spillet som en `WasmScripting.WasmRemoteException` med fejlmeddelelsen ovenfor. Typen findes kun i buildet, så Unity kan ikke kompilere en `catch` for den. I et debugbuild (Unitys Play Mode, eller når fejlfinding er slået til i `CCKWasmProjectDescriptor`) pakker CCK alle undtagelser, der kastes inden for en `try`, ind i en wrapper, før din `catch` modtager dem. Det gælder også fejl i din egen kode. `e.Message` indeholder derfor ikke den egentlige fejlmeddelelse (wrapperen har ingen meddelelse selv, og hvis refleksion ikke er slået til, vil der stå noget i retning af `Exception_WasThrown, ...`). Den egentlige undtagelse ligger i `e.InnerException`. Fang derfor altid `Exception` uden at angive en mere specifik type, og læs `e.GetBaseException().Message` som i eksemplet ovenfor. En typespecifik `catch` som `catch (IndexOutOfRangeException)` fanger undtagelsen i et normalt build, men aldrig i et debugbuild.

Spillet skriver også en linje som `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` og den fulde undtagelse til sin log, uanset om scriptet fanger den. Spillet skriver også undtagelser, som scriptet ikke fanger, til loggen (fra `OnWorldPermissionsChanged` vises undtagelsen som en `TrapException`, se [Verdenstilladelser](../world-permissions.md#when-your-script-learns-the-answer)). Hvis en hændelse som `Update` går til alle dine scripts på én gang, afbryder undtagelsen også hændelsen for de øvrige scripts. Scriptkomponenter i samme verden eller prop, der stadig venter på `Update`, får intet kald ved det billede.

### Objektreferencer [#objects-you-hold]

Objekter, som API'et returnerer, er referencer til objekter i spillet og opbevares i en tabel til dit script på den lokale klient. Kontrollér dem med `== null`, som spørger spillet, om objektet stadig findes. `is null`, `?.` og `??` undersøger kun din C#-variabel. Et ødelagt objekt er lig med `null` ved sammenligning, og kald på det kaster en undtagelse.

En reference har ingen betydning uden for dit script på den lokale klient, så gem aldrig en reference i fillageret, og send den aldrig i en netværksbesked. Send i stedet en stabil værdi, f.eks. `Player.GetNetworkId()` eller et indeks i et array af dine egne objekter. Arrays, som f.eks. `Player.GetAllPlayers()` eller `GetComponents<T>()` returnerer, er kopier, der oprettes ved kaldet. Kald metoden igen, når scriptet skal bruge aktuelle data, og behold de hentede værdier i felter, så scriptet ikke behøver at hente dem for hvert billede (se [Ydeevne](../performance.md)).

Al din kode kører på spillets hovedtråd som led i den hændelse, der kaldte den. Refleksion er slået fra, medmindre du slår den til i `CCKWasmProjectDescriptor`, hvilket gør modulet betydeligt større.

## Opslag efter emne [#where-to-find-each-area]

| Opgave | Side |
| --- | --- |
| Finde spillere, props, avatarer og portaler | [CVR API](cvr-bindings.md) |
| Flytte den lokale spiller, ændre hastighed, hop eller tyngdekraft | [LocalPlayer.CharacterController](character-controller.md) |
| Aflæse eller tilsidesætte spillerens input | [CVR-input](cvr-input.md) |
| Skjule props eller andre spillere | [Verdensindstillinger](world-settings.md) |
| Bruge spillerens kamera eller egne kameraer | [CVR-kameraer](cvr-camera.md) |
| Sende data til andre spillere | [Netværk](../networking.md) og [BufferReader og BufferWriter](buffer-reader-writer.md) |
| Gemme data mellem besøg | [Fillager](../file-storage.md) og [Verdenstilladelser](../world-permissions.md) |
| Udfylde felter i Inspector, kalde metoder fra knapper | [Tilgængelige attributter](available-attributes.md) og [Serialisering](../serialization.md) |
| Reagere på spillere, der kommer ind, triggere og input | [Hændelser](../events.md) |
| Bruge Unity-typer og kende deres begrænsninger | [UnityEngine-grænsefladen](unity-surface.md) |
| Finde årsagen til, at et API mangler | [API'er uden bindinger](not-exposed.md) |
| Slå et enkelt medlem op | [Typereference](/wasm/api/types/) eller [Bindingskatalog](bindings-surface.mdx) |
