---
title: API-naslag
description: "ChilloutVR WASM-API: beschikbare aanroepen, beschikbaarheid per contenttype op typepagina's, welke objecten scripts mogen wijzigen en geweigerde aanroepen."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

Naast gewone C#-code kunnen scripts op een `WasmBehaviour` gebruikmaken van de ChilloutVR-API, de hulpfuncties in `WasmScripting` en een groot deel van de Unity-API. Deze pagina beschrijft de inhoud van die API's, de beschikbaarheidslabels op de typepagina's, welke objecten een script mag wijzigen en wat er gebeurt als een aanroep in de desbetreffende scriptcontext niet werkt.

Deze naslag beschrijft CCK 4.0.3-Preview.2-WASM (CCK WASM-module 0.0.86) en de spelbuild public-scripting van 2026-12-31 (build 27800895).

## Beschikbare API's [#what-you-can-call]

| Onderdeel | Naamruimten | Inhoud | Naslag |
| --- | --- | --- | --- |
| ChilloutVR-API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, en daarnaast `Networking` en `SendType` (in de build onder `CVR` en in Unity onder `WasmScripting`, dus importeer beide naamruimten) | [CVR-API](cvr-bindings.md) |
| Hulpfuncties voor scripts | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` en de attributen voor serialisatie en gebeurtenissen | [CVR-API](cvr-bindings.md), [BufferReader en BufferWriter](buffer-reader-writer.md), [Beschikbare attributen](available-attributes.md) |
| Unity-API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Ongeveer 320 typen voor transforms, fysica, rendering, audio, animatie, UI, tekst en navigatie | [Beschikbare UnityEngine-API](unity-surface.md), [Typenoverzicht](/wasm/api/types/), [Beschikbare bindings](bindings-surface.mdx) |
| Gewone C#-code | `System` en de rest van .NET | Wiskundige bewerkingen, tekenreeksen, collecties, LINQ en Unity-waardetypen zoals `Vector3`, `Quaternion` en `Color` | Draait rechtstreeks in het script, zonder aanroepen naar het spel, en werkt daardoor in elk contenttype |

Overige API's, zoals `Application`, `PlayerPrefs` en coroutines, ontbreken volledig. De pagina [Niet beschikbaar](not-exposed.md) vermeldt de meest voorkomende ontbrekende API's en de alternatieven.

## Compilatie in Unity en tijdens de build [#write-code-that-compiles-in-unity-and-in-the-build]

Een script wordt tweemaal gecompileerd. Unity compileert tegen de versie van de API in de CCK, zodat het script te bewerken is en de velden in de Inspector ingevuld kunnen worden. Tijdens het bouwen compileert de CCK het script opnieuw, ditmaal tegen de API die het spel uitvoert, CCK WASM-module 0.0.86. De tweede compilatie is doorslaggevend en beide API's komen niet volledig overeen.

| In Unity | In de build | Aanpak |
| --- | --- | --- |
| Unity-API-elementen zonder binding, zoals `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Ontbreken. De build mislukt, meestal met CS0103, CS0117, CS0246 of CS1061 | Laat ze weg. Plaats attributen die alleen in Unity werken binnen `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` en `SendType` staan in `WasmScripting` | Ze staan in `CVR` | Schrijf `using CVR;` en `using WasmScripting;` en gebruik de korte namen |
| `WasmAccessDeniedException` bestaat | Bestaat onder die naam niet | Vang `Exception` af, zie [Af te vangen fouten](#errors-you-can-catch) |
| `CVRFile.Bytes` is een `byte[]` | Het is een `Span<byte>` | Gebruik de waarde als een span |
| `CVR.CVRCamera` bestaat | Ontbreekt | Gebruik deze API niet, zie [CVR-camera's](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` ontbreken | Bestaan wel | Plaats code die ze gebruikt binnen `#if CVR_SCRIPTING_ENVIRONMENT`. Alleen `CVRUtils.CrashVM()` heeft effect, zie [Limieten](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` staat in `ABI_RC.Core` | Het type heet `CVR.CVRLayers` | Gebruik de laagnummers uit [Lagen](/cck/layers#the-layer-table) |

Eén naam veroorzaakt in beide gevallen een conflict. Met zowel `using CVR;` als `using UnityEngine;` kan `Avatar` verwijzen naar `CVR.Avatar` of `UnityEngine.Avatar`. Schrijf daarom `CVR.Avatar`, anders mislukt de compilatie met CS0104.

Bij het bouwen wordt ook een van de symbolen `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` of `CVR_SCRIPTING_CONTEXT_AVATAR` gedefinieerd, afhankelijk van het contenttype. Met `#if CVR_SCRIPTING_CONTEXT_WORLD` blijft code die alleen in werelden werkt zo buiten een propbuild. Unity definieert geen van deze symbolen. Tijdens het uitvoeren geeft `WasmUtils.GetObjectContext()` dezelfde informatie.

`CVR_SCRIPTING_ENVIRONMENT` is in elke build gedefinieerd en in Unity nooit. Met `#if CVR_SCRIPTING_ENVIRONMENT` blijven namen die alleen in de build bestaan buiten Unity en met `#if !CVR_SCRIPTING_ENVIRONMENT` blijft code die alleen in Unity werkt buiten de build (zie [Preprocessorsymbolen voor compilatie](../authoring.md#compile-defines)).

## Indeling van de typepagina's [#reading-a-type-page]

Elk type met een binding heeft een pagina in het [typenoverzicht](/wasm/api/types/). Elk API-element krijgt drie labels, één voor wereldscripts, één voor propscripts en één voor avatarscripts.

| Label | Betekenis |
| --- | --- |
| Works | De aanroep wordt uitgevoerd. De kolom Access geeft aan welke objecten zijn toegestaan |
| Limited | Alleen bepaalde overloads, alleen uitlezen of alleen instellen werkt hier |
| Does nothing | Het API-element werkt alleen in werelden. In een prop of avatar compileert de aanroep, maar doet niets en geeft een standaardwaarde terug |
| Throws | De aanroep leidt hier tot een uitzondering. Bij avatars geldt dit voor elk API-element met een toegangscontrole |

| Access | Betekenis |
| --- | --- |
| none | Geen controle, dus ook beschikbaar in avatarscripts |
| any target | Accepteert elk object. De controle leidt in werelden en props nooit tot een uitzondering, in avatars altijd |
| own or other content | Accepteert objecten uit de eigen content en uit andere content in de scène. Een prefabasset leidt tot een uitzondering |
| own content only | Leidt tot een uitzondering tenzij het object bij de eigen content hoort |
| spawner's copy only | In een prop mag alleen de kopie die draait voor de speler die de prop heeft gespawnd de aanroep uitvoeren. Wereldscripts doorstaan deze controle altijd |

Voor het uitlezen en instellen van dezelfde eigenschap gelden vaak verschillende regels. Zo is `Transform.position` uit te lezen bij andere content, maar alleen in te stellen bij eigen content. [Beschikbare bindings](bindings-surface.mdx) maakt deze informatie voor alle API-elementen in één zoekfunctie toegankelijk en geeft ook aan welke componenttypen het spel op avatars, props en werelden behoudt.

## Eigen content [#your-own-content]

Bij de meeste aanroepen op een object controleert het spel eerst bij welke content het object hoort.

| Script op | Eigen content |
| --- | --- |
| Een wereld | Alle objecten in de eigen scène van de wereld, inclusief objecten die het script daar aanmaakt |
| Een prop | Het hoofdobject van de prop en alles daaronder |
| Een avatar | Geen bruikbare objecten in de huidige spelbuild, zie hieronder |

Alle overige objecten behoren tot andere content, waaronder spelers en hun avatars, andere props, portals en de eigen objecten van het spel. Uitlezen van andere content werkt doorgaans, terwijl wijzigingen tot een uitzondering leiden. Bij prefabassets die in geen enkele scène staan, wordt elke aanroep geweigerd, ook bij uitlezen en bij `Instantiate`. Gebruik daarom voor het spawnen van kopieën in een wereld een uitgeschakeld sjabloonobject in de scène en maak daar instanties van. Statische API-elementen zoals `Physics.Raycast` of `Time.time` hebben geen doelobject, dus hun beschikbaarheid hangt alleen af van de context waarin het script draait.

Propscripts draaien op elke client die de prop heeft geladen en waarvoor het contentfilter Scripts de uitvoering toestaat (standaard de client van de speler die de prop heeft gespawnd en die van diens vrienden). De kopie op de computer van de speler die de prop heeft gespawnd is de eigenaar, de overige kopieën zijn dat niet. Sommige aanroepen, zoals `Prop.Destroy()`, zijn voorbehouden aan de kopie van de eigenaar. `WasmUtils.GetOwnerContext()` geeft de eigenaarscontext van de kopie terug. Wereldscripts draaien eveneens op elke client en voldoen aan alle eigenaarscontroles.

Avatarscripts worden geladen en uitgevoerd, maar in de huidige spelbuild krijgen ze geen eigenaar toegewezen. Elke aanroep met een toegangscontrole leidt daardoor tot een uitzondering. Dat geldt voor alle Unity-API-elementen behalve `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` en `Object.GetHashCode`, en voor elke CVR-aanroep die iets wijzigt. Gewone C#-code, de meeste CVR-getters (met uitzondering van `Player.GetUserId()` en `GetUsername()`), `Networking`, `CVRInput` en controles met `== null` werken nog wel. De typepagina's geven de beschikbaarheid per API-element aan.

Controleer vóór een wijziging de scope van het object met `WasmUtils.GetScopeContext(obj)`. De functie geeft `Self` terug voor eigen content, `ExternalContent` voor andere content en `None` voor een prefabasset. Dit wereldscript of propscript draait elk toegewezen object rond, mits het tot dezelfde wereld of prop behoort.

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

De Play Mode van Unity test geen van deze regels. In de editor behandelt de CCK elk object als eigen content en elk script als eigenaar, waardoor een aanroep die in het spel tot een uitzondering leidt daar gewoon werkt. Test wereldscripts met Build & Test in het spel. In de huidige spelbuild spawnt Build & Test geen props. Upload de prop daarom, spawn deze en controleer de werking opnieuw vanaf een tweede client die de prop niet heeft gespawnd. Die client voert het propscript alleen uit als de speler een vriend is van de speler die de prop heeft gespawnd of het filter Scripts voor props op Show heeft ingesteld.

## Aanroepen die niet werken in de scriptcontext [#when-a-call-does-not-work-where-you-are]

Er zijn vier mogelijke uitkomsten. Alleen de eerste is al tijdens het bouwen zichtbaar.

| Uitkomst | Wanneer | Zichtbaar resultaat |
| --- | --- | --- |
| De build mislukt | Het API-element bestaat niet in de API van de build | Een C#-fout in de builduitvoer van de CCK, meestal CS0103, CS0117, CS0246 of CS1061, hoewel Unity het script wel compileerde |
| De aanroep doet niets | Een propscript of avatarscript roept een API-element aan dat alleen in werelden werkt | Geen fout. Getallen krijgen de waarde 0, `bool` is false en alle velden van structs worden op nul gezet. Tekenreeksen en arrays van Unity-API-elementen krijgen de waarde `null`, terwijl CVR-API-elementen zoals `FileStorage` lege exemplaren teruggeven. Een aanroep die een object zou moeten teruggeven levert `null` op of een object dat niet `null` is maar niet werkelijk bestaat. Bij gebruik ervan volgt de uitzondering `Handle resolves to ..., expected ...` of wordt de bewerking op een ander object uit eigen content uitgevoerd |
| De aanroep leidt tot een uitzondering | Een toegangscontrole mislukt, een limiet wordt bereikt of het API-element is niet geïmplementeerd | Een uitzondering met de foutmelding van het spel, zie hieronder |
| Het script wordt afgebroken | Eén aanroep overschrijdt het tijdsbudget | Zie [Limieten](../limits.md) |

Gedeelde code die ook in een prop kan belanden, moet met `WasmUtils.GetObjectContext()` de context controleren voordat een API-element wordt aangeroepen dat alleen in werelden werkt. Achteraf volgt namelijk geen melding dat de aanroep niets heeft gedaan.

### Af te vangen fouten [#errors-you-can-catch]

De volgende meldingen komen het vaakst voor.

| Melding | Oorzaak |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Het script heeft geprobeerd andere content te wijzigen |
| `... requires Self or ExternalContent scope, the target object is None.` | Het object is een prefabasset |
| `... requires Any owner context, this script runs as None.` | Een avatarscript heeft een API-element met een toegangscontrole aangeroepen |
| `... requires Self owner context, this script runs as Other.` | Een kopie van een propscript op een andere client dan die van de speler die de prop heeft gespawnd heeft een API-element aangeroepen dat aan de eigenaar is voorbehouden |
| `The method or operation is not implemented.` | Het API-element bestaat, maar heeft nog geen werking (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` en andere | Een veiligheidslimiet, zie [Limieten en veiligheidsregels](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | De speler heeft geen toestemming gegeven voor bestandsopslag |

Het eerste woord van een melding over toegang is de naam van het API-element in de notatie van het spel, bijvoorbeeld `Transform_set_position_1` voor de setter van `Transform.position`.

Wat het `catch`-blok ontvangt, hangt af van de manier waarop het script is gebouwd. In een normale build (Build & Test, upload) komt elke door het spel gemelde fout binnen als een `WasmScripting.WasmRemoteException` met de bovenstaande melding. Dat type bestaat alleen in de build, waardoor Unity een `catch` voor dat type niet kan compileren. In een debugbuild (de Play Mode van Unity of met debugging ingeschakeld op de `CCKWasmProjectDescriptor`) plaatst de CCK elke uitzondering binnen een `try` in een wrapper voordat het `catch`-blok deze ontvangt. Dat geldt ook voor fouten uit de eigen code. `e.Message` bevat dan niet de eigenlijke melding (de wrapper heeft geen eigen melding en zonder ingeschakelde reflectie verschijnt bijvoorbeeld `Exception_WasThrown, ...`). De eigenlijke uitzondering staat in `e.InnerException`. Vang daarom altijd `Exception` af en lees `e.GetBaseException().Message` uit, zoals in het voorbeeld hierboven. Een `catch` voor een specifiek type, zoals `catch (IndexOutOfRangeException)`, werkt in een normale build, maar nooit in een debugbuild.

Het spel schrijft ook een regel zoals `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` en de volledige uitzondering naar het logbestand, ongeacht of het script de uitzondering afvangt. Ook een niet-afgevangen uitzondering komt in het logbestand terecht (vanuit `OnWorldPermissionsChanged` verschijnt deze als een `TrapException`, zie [Wereldrechten](../world-permissions.md#when-your-script-learns-the-answer)). Bij een gebeurtenis voor alle eigen scripts tegelijk, zoals `Update`, breekt het spel die gebeurtenis ook af voor de overige scripts. Scriptinstanties in dezelfde wereld of prop die nog op `Update` wachten, krijgen deze gebeurtenis dat frame niet.

### Objectreferenties [#objects-you-hold]

Objecten die de API teruggeeft, zijn referenties naar objecten in het spel. Het spel bewaart ze op de client in een tabel voor het script. Controleer ze met `== null`, zodat het spel nagaat of het object nog bestaat. `is null`, `?.` en `??` controleren alleen de C#-variabele. Een vernietigd object is bij vergelijking gelijk aan `null` en aanroepen op dat object leiden tot een uitzondering.

Een referentie heeft alleen betekenis binnen het script op de betreffende client. Bewaar deze daarom nooit via bestandsopslag en verstuur deze nooit in een netwerkbericht. Verstuur een stabiele waarde, zoals `Player.GetNetworkId()` of een index in een array met eigen objecten. Arrays die een aanroep teruggeeft, zoals bij `Player.GetAllPlayers()` of `GetComponents<T>()`, zijn kopieën die op het moment van de aanroep worden gemaakt. Herhaal de aanroep als actuele gegevens nodig zijn en bewaar opgehaalde gegevens in velden om ze niet elk frame opnieuw op te vragen (zie [Prestaties](../performance.md)).

Alle code draait op de hoofdthread van het spel, binnen de gebeurtenis die de code heeft aangeroepen. Reflectie is uitgeschakeld tenzij deze op de `CCKWasmProjectDescriptor` wordt ingeschakeld, waardoor de module aanzienlijk groter wordt.

## Naslag per onderwerp [#where-to-find-each-area]

| Doel | Pagina |
| --- | --- |
| Spelers, props, avatars en portals vinden | [CVR-API](cvr-bindings.md) |
| De lokale speler bewegen, snelheid, springen of zwaartekracht aanpassen | [LocalPlayer.CharacterController](character-controller.md) |
| De besturing van de speler uitlezen of overschrijven | [CVR-invoer](cvr-input.md) |
| Props of andere spelers verbergen | [Wereldinstellingen](world-settings.md) |
| De camera van de speler of eigen camera's gebruiken | [CVR-camera's](cvr-camera.md) |
| Gegevens naar andere spelers sturen | [Netwerkcommunicatie](../networking.md) en [BufferReader en BufferWriter](buffer-reader-writer.md) |
| Gegevens tussen bezoeken bewaren | [Bestandsopslag](../file-storage.md) en [Wereldrechten](../world-permissions.md) |
| Velden in de Inspector instellen, methoden via knoppen aanroepen | [Beschikbare attributen](available-attributes.md) en [Serialisatie](../serialization.md) |
| Reageren op spelers die aansluiten, triggers en invoer | [Gebeurtenissen](../events.md) |
| Unity-typen gebruiken en de bijbehorende limieten raadplegen | [Beschikbare UnityEngine-API](unity-surface.md) |
| Achterhalen waarom een API ontbreekt | [Niet beschikbaar](not-exposed.md) |
| Afzonderlijke API-elementen opzoeken | [Typenoverzicht](/wasm/api/types/) of [Beschikbare bindings](bindings-surface.mdx) |
