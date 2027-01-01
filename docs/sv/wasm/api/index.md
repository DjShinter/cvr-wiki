---
title: API-referens
description: "Anrop i ChilloutVR:s WASM-skript, hur stöd för världar, props och avatarer anges i typreferensen, vilka objekt som får ändras och nekade anrop."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fabb4a393921"
---

Utöver vanlig C# har ett `WasmBehaviour`-skript tillgång till tre delar: ChilloutVR:s API, hjälpfunktionerna i `WasmScripting` och stora delar av Unitys API. Här beskrivs vad varje del innehåller, hur stödet anges i typreferensen, vilka objekt skriptet får ändra och vad som händer när ett anrop inte fungerar i den aktuella innehållstypen.

Avsnittet gäller CCK 4.0.3-Preview.2-WASM (CCK:s WASM-modul 0.0.86) och spelbuilden public-scripting från 2027-01-01 (build-ID 27823568).

## Tillgängliga anrop [#what-you-can-call]

| Del | Namnrymder | Innehåll | Dokumentation |
| --- | --- | --- | --- |
| ChilloutVR:s API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` samt `Networking` och `SendType` (i `CVR` i builden och i `WasmScripting` i Unity, så båda namnrymderna behöver importeras) | [CVR-API](cvr-bindings.md) |
| Hjälpfunktioner för skript | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` samt attribut för serialisering och händelser | [CVR-API](cvr-bindings.md), [BufferReader och BufferWriter](buffer-reader-writer.md), [Tillgängliga attribut](available-attributes.md) |
| Unitys API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Omkring 320 typer för transformer, fysik, rendering, ljud, animation, användargränssnitt, text och navigering | [Tillgängliga delar av UnityEngine](unity-surface.md), [Typreferens](/wasm/api/types/), [Bindningsöversikten](bindings-surface.mdx) |
| Vanlig C# | `System` och övriga .NET | Matematik, strängar, samlingar, LINQ och Unitys värdetyper som `Vector3`, `Quaternion` och `Color` | Körs inuti skriptet utan anrop till spelet och fungerar därför i alla innehållstyper |

Övriga API:er, som `Application`, `PlayerPrefs` och korutiner, saknas helt. Sidan [API:er som saknas](not-exposed.md) beskriver vanliga begränsningar och alternativen till dem.

## Kod som kan kompileras i både Unity och builden [#write-code-that-compiles-in-unity-and-in-the-build]

Skriptet kompileras två gånger. Unity kompilerar det mot CCK:s kopia av API:et så att skriptet kan redigeras och dess fält fyllas i i Inspector. När innehållet byggs kompilerar CCK skriptet igen mot API:et som spelet kör, CCK:s WASM-modul 0.0.86. Den andra kompileringen avgör om innehållet går att bygga, och API:erna är inte helt identiska.

| I Unity | I builden | Åtgärd |
| --- | --- | --- |
| Unity-medlemmar utan bindning, som `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Saknas. Byggprocessen misslyckas, oftast med CS0103, CS0117, CS0246 eller CS1061 | Utelämna medlemmarna. Lägg attribut som bara används i Unity inuti `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` och `SendType` ligger i `WasmScripting` | De ligger i `CVR` | Skriv `using CVR;` och `using WasmScripting;` och använd de korta namnen |
| `WasmAccessDeniedException` finns | Saknas under det namnet | Fånga `Exception`, se [Undantag som kan fångas](#errors-you-can-catch) |
| `CVRFile.Bytes` är en `byte[]` | Typen är `Span<byte>` | Använd värdet som en span |
| `CVR.CVRCamera` finns | Saknas | Undvik typen, se [CVR-kameror](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` saknas | De finns | Lägg kod som använder dem inuti `#if CVR_SCRIPTING_ENVIRONMENT`. Bara `CVRUtils.CrashVM()` har någon effekt, se [Begränsningar](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` ligger i `ABI_RC.Core` | Namnet är `CVR.CVRLayers` | Använd lagernumren från [Lager](/cck/layers#the-layer-table) |

En namnkonflikt finns i båda miljöerna. Med både `using CVR;` och `using UnityEngine;` kan `Avatar` syfta på antingen `CVR.Avatar` eller `UnityEngine.Avatar`. Därför måste namnet `CVR.Avatar` skrivas ut, annars misslyckas kompileringen med CS0104.

Vid byggandet definieras också någon av symbolerna `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` eller `CVR_SCRIPTING_CONTEXT_AVATAR` för innehållstypen. Med `#if CVR_SCRIPTING_CONTEXT_WORLD` utesluts kod som bara fungerar i världar när en prop byggs. Unity definierar ingen av symbolerna, och under körning ger `WasmUtils.GetObjectContext()` motsvarande besked.

`CVR_SCRIPTING_ENVIRONMENT` definieras i alla builds men aldrig i Unity. Med `#if CVR_SCRIPTING_ENVIRONMENT` döljs namn som bara finns i builden för Unity, och med `#if !CVR_SCRIPTING_ENVIRONMENT` utesluts kod som bara fungerar i Unity från builden (se [Preprocessorsymboler vid kompilering](../authoring.md#compile-defines)).

## Typreferensens sidor [#reading-a-type-page]

Varje typ med bindning har en sida i [typreferensen](/wasm/api/types/). Varje medlem har tre etiketter, en för världsskript, en för propskript och en för avatarskript.

| Etikett | Betydelse |
| --- | --- |
| Works | Anropet fungerar. Kolumnen Access anger vilka objekt anropet godtar |
| Limited | Bara vissa överlagringar, enbart läsning eller enbart skrivning fungerar här |
| Does nothing | Medlemmen fungerar bara i världar. I props eller avatarer kompileras anropet men får ingen effekt och returnerar ett standardvärde |
| Throws | Anropet kastar undantag här. I avatarer gäller det alla medlemmar med åtkomstkontroll |

| Access | Betydelse |
| --- | --- |
| none | Ingen kontroll, så anropet fungerar även i avatarskript |
| any target | Godtar alla objekt. Kastar aldrig undantag i världar och props och kastar alltid undantag i avatarer |
| own or other content | Godtar det egna innehållet och annat innehåll i scenen. En prefabresurs ger undantag |
| own content only | Kastar undantag om objektet inte tillhör skriptets eget innehåll |
| spawner's copy only | I en prop får bara skriptkopian som körs för spelaren som spawnade propen göra anropet. Världsskript godkänns alltid |

Reglerna för läsning och skrivning av samma egenskap skiljer sig ofta åt. `Transform.position` kan läsas från annat innehåll men får bara ändras på eget innehåll. I [bindningsöversikten](bindings-surface.mdx) går det att söka fram samma uppgifter för alla medlemmar, samt se om spelet behåller respektive komponenttyp på avatarer, props och i världar.

## Eget innehåll [#your-own-content]

De flesta anrop som berör ett objekt kontrollerar först vilket innehåll objektet tillhör.

| Skriptet finns på | Skriptets eget innehåll |
| --- | --- |
| En värld | Alla objekt i världens egen scen, inklusive objekt som skriptet skapar där |
| En prop | Propens rotobjekt och alla objekt under det |
| En avatar | Inget användbart i den aktuella spelbuilden, se nedan |

Allt annat räknas som annat innehåll: spelare och deras avatarer, andra props, portaler och spelets egna objekt. Läsning från annat innehåll fungerar vanligtvis, medan ändringar får anropet att kasta undantag. Alla anrop på prefabresurser utanför en scen nekas, även läsanrop och `Instantiate`. För att spawna kopior i en värld används därför ett inaktivt mallobjekt i scenen som instansieras. Statiska medlemmar som `Physics.Raycast` eller `Time.time` saknar målobjekt och beror därför bara på vilken innehållstyp skriptet körs i.

Propskript körs på varje klient som har propen inläst och vars innehållsfilter Scripts tillåter skriptkörning (som standard för spelaren som spawnade propen och den spelarens vänner). Skriptkopian på datorn hos spelaren som spawnade propen är ägaren. De övriga kopiorna har ingen sådan ägarroll, och vissa anrop som `Prop.Destroy()` är reserverade för ägarens kopia. `WasmUtils.GetOwnerContext()` anger vilken kopia skriptet körs i. Världsskript körs också på varje klient och uppfyller alla ägarregler.

Avatarskript läses in och körs, men den aktuella spelbuilden tilldelar dem ingen ägare, så alla anrop med åtkomstkontroll kastar undantag. Det gäller alla Unity-medlemmar utom `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` och `Object.GetHashCode` samt alla CVR-anrop som ändrar något. Vanlig C#, de flesta läsmetoder i CVR (utom `Player.GetUserId()` och `GetUsername()`), `Networking`, `CVRInput` och kontroller med `== null` fungerar fortfarande. Typreferensen anger stödet för varje medlem.

Med `WasmUtils.GetScopeContext(obj)` kan skriptet kontrollera åtkomsten innan ett objekt ändras. Metoden returnerar `Self` för eget innehåll, `ExternalContent` för annat innehåll och `None` för en prefabresurs. Följande världs- eller propskript roterar ett tilldelat objekt förutsatt att objektet tillhör samma värld eller prop.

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

Unitys Play Mode provar inga av dessa regler. I redigeraren behandlar CCK alla objekt som skriptets eget innehåll och alla skript som ägare, så ett anrop som kastar undantag i spelet fungerar där. Världsskript testas i spelet med Build & Test. Build & Test spawnar inga props i den aktuella spelbuilden, så en prop behöver laddas upp, spawnas och sedan testas från ytterligare en klient som inte spawnade den. På den klienten körs propskriptet bara om spelaren är vän med spelaren som spawnade propen eller har ställt in filtret Scripts för props på Show.

## Anrop som inte fungerar i innehållstypen [#when-a-call-does-not-work-where-you-are]

Fyra olika utfall är möjliga. Bara det första märks under byggprocessen.

| Utfall | Villkor | Resultat |
| --- | --- | --- |
| Byggprocessen misslyckas | Medlemmen finns inte i buildens API | Ett C#-fel i CCK:s byggutdata, vanligen CS0103, CS0117, CS0246 eller CS1061, trots att Unity kompilerade skriptet |
| Anropet får ingen effekt | En medlem som bara fungerar i världar anropas från ett prop- eller avatarskript | Inget fel. Tal returneras som 0, `bool` som false och strukturer nollställs. Strängar och arrayer från Unity-medlemmar returneras som `null`, medan CVR-medlemmar som `FileStorage` returnerar tomma värden. Ett anrop som ska returnera ett objekt ger `null` eller ett objekt som inte är `null` men som inte motsvarar något verkligt objekt. Användning av objektet kastar `Handle resolves to ..., expected ...` eller påverkar ett annat objekt i det egna innehållet |
| Anropet kastar undantag | En åtkomstkontroll misslyckas, en gräns nås eller medlemmen är inte implementerad | Ett undantag med spelets meddelande, se nedan |
| Skriptet avbryts | Ett anrop överskrider den tilldelade körtiden | Se [Begränsningar](../limits.md) |

Delad kod som kan hamna i en prop bör kontrollera `WasmUtils.GetObjectContext()` innan en medlem som bara fungerar i världar anropas, eftersom skriptet inte får något besked i efterhand om att anropet saknade effekt.

### Undantag som kan fångas [#errors-you-can-catch]

Följande felmeddelanden är de vanligaste.

| Meddelande | Orsak |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Skriptet försökte ändra annat innehåll än sitt eget |
| `... requires Self or ExternalContent scope, the target object is None.` | Objektet är en prefabresurs |
| `... requires Any owner context, this script runs as None.` | Ett avatarskript anropade en medlem med åtkomstkontroll |
| `... requires Self owner context, this script runs as Other.` | En propkopia hos någon annan än spelaren som spawnade propen anropade en medlem som bara ägaren får använda |
| `The method or operation is not implemented.` | Medlemmen finns men har ännu ingen funktion (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` med flera | En säkerhetsgräns, se [Gränser och säkerhetsregler](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Spelaren har inte beviljat tillstånd till fillagring |

Det första ordet i ett åtkomstfel anger medlemmen enligt spelets namngivning, exempelvis `Transform_set_position_1` för skrivmetoden till `Transform.position`.

Vad `catch` tar emot beror på hur innehållet byggdes. I en vanlig build (Build & Test eller uppladdning) kommer varje fel som spelet rapporterar som en `WasmScripting.WasmRemoteException` med motsvarande meddelande ovan. Typen finns bara i builden, så Unity kan inte kompilera en `catch` för den. I en felsökningsbuild (Unitys Play Mode eller med felsökning aktiverad på `CCKWasmProjectDescriptor`) omsluter CCK alla undantag som kastas inuti `try` innan de når skriptets `catch`, även fel från skriptets egen kod. `e.Message` innehåller då inte det verkliga meddelandet (omslaget saknar eget meddelande och utan aktiverad reflektion visas något i stil med `Exception_WasThrown, ...`), och det verkliga undantaget finns i `e.InnerException`. Fånga därför alltid `Exception` och läs `e.GetBaseException().Message`, som i exemplet ovan. En typad `catch`, exempelvis `catch (IndexOutOfRangeException)`, matchar i en vanlig build men aldrig i en felsökningsbuild.

Spelet skriver också en rad som `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` och hela undantaget till sin logg, oavsett om skriptet fångar undantaget. Även undantag som inte fångas loggas (från `OnWorldPermissionsChanged` visas i stället en `TrapException`, se [Världsbehörigheter](../world-permissions.md#when-your-script-learns-the-answer)). Vid en händelse som skickas till alla innehållets skript samtidigt, exempelvis `Update`, avbryts också händelsen för de återstående skripten. De skriptkomponenter i samma värld eller prop som fortfarande väntar på `Update` får alltså inget anrop under den bildrutan.

### Objektreferenser [#objects-you-hold]

Objekt som returneras från API:et är referenser till objekt i spelet och lagras i en tabell för skriptet på den aktuella klienten. Kontroll med `== null` frågar spelet om objektet fortfarande finns. `is null`, `?.` och `??` kontrollerar bara C#-variabeln. Ett förstört objekt jämförs som lika med `null`, och anrop på objektet kastar undantag.

En referens har ingen betydelse utanför skriptet på den aktuella klienten och får därför aldrig sparas via fillagring eller skickas i ett nätverksmeddelande. Skicka i stället ett stabilt värde, exempelvis `Player.GetNetworkId()` eller ett index i en array med skriptets egna objekt. Arrayer som returneras från exempelvis `Player.GetAllPlayers()` eller `GetComponents<T>()` är kopior som skapas vid anropet. Gör därför ett nytt anrop när aktuella data behövs, och spara hämtade värden i fält för att undvika anrop varje bildruta (se [Prestanda](../performance.md)).

All skriptkod körs på spelets huvudtråd inuti händelsen som anropade den. Reflektion är avstängd om funktionen inte har aktiverats på `CCKWasmProjectDescriptor`, vilket gör modulen betydligt större.

## Dokumentation per område [#where-to-find-each-area]

| Uppgift | Sida |
| --- | --- |
| Hitta spelare, props, avatarer och portaler | [CVR-API](cvr-bindings.md) |
| Förflytta den lokala spelaren, ändra fart, hopp eller gravitation | [LocalPlayer.CharacterController](character-controller.md) |
| Läsa av eller åsidosätta spelarens kontroller | [CVR:s insignaler](cvr-input.md) |
| Dölja props eller andra spelare | [Världsinställningar](world-settings.md) |
| Använda spelarens kamera eller egna kameror | [CVR-kameror](cvr-camera.md) |
| Skicka data till andra spelare | [Nätverk](../networking.md) och [BufferReader och BufferWriter](buffer-reader-writer.md) |
| Spara data mellan besök | [Fillagring](../file-storage.md) och [Världsbehörigheter](../world-permissions.md) |
| Ange fältvärden i Inspector, anropa metoder från knappar | [Tillgängliga attribut](available-attributes.md) och [Serialisering](../serialization.md) |
| Reagera på att spelare ansluter, utlösare och insignaler | [Händelser](../events.md) |
| Använda Unity-typer och se deras begränsningar | [Tillgängliga delar av UnityEngine](unity-surface.md) |
| Ta reda på varför något saknas | [API:er som saknas](not-exposed.md) |
| Slå upp en enskild medlem | [Typreferens](/wasm/api/types/) eller [Bindningsöversikten](bindings-surface.mdx) |
