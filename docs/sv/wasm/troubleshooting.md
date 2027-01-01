---
title: Felsökning
description: "När ett skript inte fungerar: de vanligaste byggfelen och körfelen i WASM-skript för CVR, med symtom och åtgärder."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Här beskrivs vanliga problem som uppstår vid utveckling av WASM-skript för CVR, hur de märks, vad de beror på och hur de åtgärdas. Avsnitten omfattar fel vid bygget i Unity, körfel med eller utan meddelanden i loggen samt problem med behörigheter, lagring, nätverk och Unity-händelser.

I [Kompileringsfel och felsökning](errors-and-debugging.md) finns samtliga diagnoskoder från valideraren, en genomgång av C#-kompilatorns felmeddelanden och deras orsaker i ChilloutVR samt uppgifter om var spelloggen finns och vilka rader som är relevanta.

## Byggfel [#build-time]

### Varför fastnar det första CCK-bygget vid "Installing..."? [#first-cck-build-hangs-at-installing]

Vid det första bygget står förloppsindikatorn kvar på "Installing .NET SDK" eller "Installing WASI SDK" längre än ett par minuter. Under det första bygget hämtas .NET SDK, WASI SDK och CCK:s WASM-modul till `ChilloutVR/CVRBuildTools/` i den lokala mappen för programdata, så en viss väntetid är normal. Låt hämtningen slutföras, så återanvänds filerna vid senare byggen. Om hämtningen verkligen har fastnat, ta bort den ofullständiga mappen `local-dotnet` eller `wasi-sdk` och bygg på nytt. Då hämtas filerna igen.

### Varför visas `error CS0103` trots att typen har importerats? [#error-cs0103-for-a-type-that-is-clearly-imported]

Unitys Console visar `The name 'Foo' does not exist in the current context` trots att Unitys egen kompilering av skriptet lyckades. CCK kompilerar skripten en andra gång mot CCK:s WASM-modul, som bara innehåller de delar av Unity som skripten får använda. Därför uppstår fel för typer som saknas i modulen, exempelvis `UnityEngine.Application`. Ta bort användningen av typen eller ersätt den med ett tillgängligt alternativ. I [API:er som saknas](api/not-exposed.md) listas de API:er som saknar stöd.

### Varför visas `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Vid kompileringen lägger CCK till `using System;` och några andra namnrymder i varje skript. En referens till enbart `Object` kan därför avse antingen `System.Object` eller `UnityEngine.Object`. Skriv ut hela typnamnet `UnityEngine.Object`.

### Varför visas `error NETSDK1005`: No matching frameworks? [#error-netsdk1005-no-matching-frameworks]

Den installerade versionen av .NET SDK avviker från den version som CCK kräver (`10.0.100-preview.5.25277.114` i den aktuella CCK-versionen). Ta bort mappen `local-dotnet` i `CVRBuildTools`, så installeras rätt version igen vid nästa bygge.

### Varför uppstår `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

CCK avbryter bygget med det här undantaget och en eller flera rader med `error` strax ovanför, oftast `error CS`. Undantagstexten anger också avslutskoden från `dotnet publish` och återger alla utdatarader utom varningarna. Bläddra upp till felraderna i Unitys Console och rätta felen. Vanliga orsaker är användning av en medlem som skript saknar åtkomst till, kod som kräver reflektion när den är avstängd (standardinställningen) eller att `partial` saknas på en `WasmBehaviour` (`CS0260`).

### Varför visas varningar eller fel om reflektion? [#reflection-warnings-or-errors]

Kompileringen rapporterar `IL2026`, `IL3050` eller `IL3002` om reflektion eller "Using dynamic code". Någon del av koden behöver reflektion vid körning, men den är avstängd med byggprocessens standardinställningar. Ta i första hand bort reflektionen, eftersom skript nästan aldrig behöver den. Det går också att aktivera `enableReflection` på `CCKWasmProjectDescriptor`, men då blir modulen betydligt större.

## Körfel med felmeddelande i loggen [#runtime-an-error-in-the-log]

När spelet avvisar ett anrop anger loggen vilket anrop och vilken undantagstyp det gäller. Skriptet tar emot undantaget med samma meddelande (se [Undantag i skript](errors-and-debugging.md#exceptions-in-your-script)).

### Varför körs aldrig `catch` för en viss undantagstyp, eller varför går det inte att kompilera? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

I en Release-build (standard för Build & Test och uppladdningar) får skriptet alla undantag som spelet kastar i form av `WasmScripting.WasmRemoteException`, oavsett vilken typ loggen anger. I en Debug-build (testläget i CCK eller Enable Debugging på `CCKWasmProjectDescriptor`) omsluts alla undantag innan de når `catch`. Det fungerar inte heller att ange undantagstypernas namn. `WasmRemoteException` saknas i den kopia av CCK som Unity kompilerar skripten mot och `catch (WasmAccessDeniedException)` ger felet `CS0246` vid CCK-bygget. Fånga `Exception` och läs `e.GetBaseException().Message` (se [Undantag i skript](errors-and-debugging.md#exceptions-in-your-script)).

### Varför visas `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Skriptet har försökt skriva till ett objekt utanför sitt eget innehåll, till exempel till en annan spelares avatar eller från en prop till ett objekt i världen. Läsning från annat innehåll fungerar, men skrivning kräver ett objekt i skriptets egen värld, prop eller avatar. Om målobjektet rapporteras som `None` är det en prefabresurs. Då behövs i stället en instans i scenen.

### Varför visas `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

Anropet fungerar bara på klienten som äger innehållet, vilket för en prop är klienten för spelaren som spawnade den. Ett exempel är `Prop.Destroy`. Kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` före anropet, eller skicka ett nätverksmeddelande till spelaren som spawnade propen så att den spelarens klient gör anropet.

### Varför kastar alla Unity-anrop undantag i ett avatarskript? [#every-unity-call-throws-in-an-avatar-script]

Ett avatarskript kastar undantag med meddelandet "this script runs as None" även vid läsmetoder som `transform.position`, medan samma skript fungerar i CCK:s testläge och på props. I den aktuella spelbuilden saknar avatarskript ägare. Alla anrop som kontrollerar skriptets åtkomst avvisas därför, och felet går inte att åtgärda från skriptet (se [Behörigheter](permissions.md#avatar-scripts)). Begränsa avatarlogiken till anrop som fungerar där (CVR:s läsmetoder, `Networking`, `Debug.Log`), eller flytta den till en prop eller värld.

### Varför visas `TrapException` i loggen? [#trapexception-in-the-log]

Spelet har avbrutit ett anrop eftersom det överskred sin beräkningsbudget eller för att ett allvarligt fel uppstod i skriptet. Om avbrottet sker medan innehållets skriptkomponenter skapas markeras skripten som kraschade och ingenting körs därefter. Om budgeten överskrids mitt under körningen av en senare händelse kan skripten inte heller fortsätta. Spelet fortsätter att anropa skripten, men varje efterföljande anrop till innehållet misslyckas omedelbart. Loggen visar då `TrapException` varje bildruta, och inget av innehållets skript körs förrän innehållet läses in på nytt. Ett undantag som inte fångas i `OnWorldPermissionsChanged` loggas också som `TrapException`, men i det fallet fortsätter skripten att köra.

Fördela krävande beräkningar över flera bildrutor och undvik långa loopar över spelare eller scenobjekt. Props och avatarer får högst 50 ms per anrop och ungefär 50 ms beräkningstid per sekund. För världar gäller 200 ms per anrop och ungefär 200 ms per sekund (se [Begränsningar](limits.md#compute-budget)).

### Varför kastar ett textur-, shader- eller fysikanrop undantag? [#an-exception-from-a-texture-shader-or-physics-call]

En skyddskontroll har avvisat argumenten. Kontrollerna avvisar texturer med fler än 16 384 pixlar per sida eller en storlek över 1 GiB, oinitierade texturer, globala shaderegenskaper som saknar något av prefixen `_CCK`, `_AudioTexture` och `_Udon`, gravitationsvärden över 1 000 samt värden som inte är ändliga tal. Håll värdena inom de gränser som anges i [Begränsningar](limits.md#guards).

### Varför stoppar ett fel i ett skript andra skripts `Update`? [#one-scripts-error-stops-other-scripts-update]

Alla aktiverade skriptkomponenter i samma innehåll får `Update` (och övriga bildrutehändelser) i ett och samma pass, i en följd vars ordning inte kan styras (`[DefaultExecutionOrder]` har ingen effekt, se [Körordning](events.md#execution-order)). Om ett undantag inte fångas i en skriptkomponents `Update` avbryts passet för den aktuella bildrutan. Komponenter som ännu inte fått sin tur får då inte heller något anrop till `Update`, och undantaget visas i loggen varje bildruta. Åtgärda orsaken till undantaget eller fånga det i den `Update` där felet uppstår.

## Körfel utan meddelande i loggen [#runtime-nothing-in-the-log]

### Varför får anropet ingen effekt och varför loggas inget? [#the-script-silently-does-nothing]

Anropet har ingen effekt och inget skrivs till loggen. Följande orsaker är vanliga.

| Orsak | Kontroll |
| --- | --- |
| Anropet fungerar bara i världar, men skriptet finns på en prop eller avatar där koden går att kompilera utan att anropet får någon effekt. | Medlemmens etikett i [typreferensen](api/types/) eller [Bindningsöversikten](api/bindings-surface.mdx). |
| API:t finns i CCK-modulen men har ingen effekt i spelet (`CVR.CVRClone`). | [API:er som saknas](api/not-exposed.md#in-the-module-but-not-callable). |
| Ett anrop som bara fungerar i världar har returnerat ett objekt. Objektet är inte `null`, så nullkontrollen passerar och nästa anrop på objektet misslyckas eller påverkar ett annat objekt som saknar koppling till anropet. | Kontrollera innehållstypen före anropet i stället för resultatet efteråt. |
| Namnet på en händelsemetod är felstavat, så spelet anropar aldrig metoden. | Jämför namnet med [Händelser](events.md). Behörighetshändelsen heter `OnWorldPermissionsChanged`. I kommentarerna i CCK står fortfarande det äldre namnet `OnPermissionsResult`, som aldrig anropas. |
| Målmetoden för en Unity-händelse saknar `[ExternallyVisible]`. | Se [Varför når Unity-händelsens anrop inte skriptet?](#unityevent-calls-do-not-reach-the-script). |
| En skyddskontroll har begränsat värdet. Exempelvis utesluter `Light.cullingMask` lager 13 till 15, och skuggavståndet begränsas. | [Begränsningar](limits.md#guards). |
| Koden körs på en kopia där kontrollen av ägaren avbryter metoden i förtid. | Logga `WasmUtils.GetOwnerContext()` på varje klient. |

Omge kod som bara är relevant i världar med `#if CVR_SCRIPTING_CONTEXT_WORLD`, så utelämnas den när en prop eller avatar byggs och inga verkningslösa anrop följer med.

### Varför slutar en prop svara när spelaren som spawnade den lämnar instansen? [#a-prop-stops-responding-after-its-spawner-leaves]

Propens ägare bestäms när respektive kopia läses in. Om propen finns kvar efter att spelaren som spawnade den har lämnat instansen körs alla återstående kopior som `Other`. Kod som kräver `Self` körs därför ingenstans, och jämförelsen visar att `Prop.GetCurrentProp().GetSpawner()` är lika med `null`. Hantera `OnPlayerLeft` för spelaren som spawnade propen och lås propen, enligt exemplet i [Guide till propskript](prop-scripting.md#when-the-spawner-leaves).

## Serialisering efter ombygge [#serialization-after-a-rebuild]

### Varför återställs ett publikt fält efter ombygge? [#public-field-reset-after-rebuild]

Ett värde som angetts i Unitys Inspector återgår till standardvärdet efter ett CCK-bygge. Fältet är antingen `public` men har en typ som saknar stöd, eller så har det en egendefinierad klass eller struktur med ett fält som inte stöds. Ett enda privat fält utan `[SerializeField]`, en automatiskt implementerad egenskap eller ett fält av en typ som saknar stöd räcker för att hela typen ska hoppas över. Byt till en typ som stöds, märk den egendefinierade typen med `[Serializable]` och `partial` och rätta dess fält (se [Serialisering](serialization.md#your-own-classes-and-structs)).

### Varför förlorar ett privat fält sitt värde från Inspector? [#private-field-loses-its-inspector-value]

Ett privat fält får sitt standardvärde i spelet trots att ett annat värde angetts i Inspector. Lägg till `[SerializeField]` som i vanlig Unity-kod, så visas fältet i Inspector och dess värde följer med i bygget. Enbart `[WasmSerialized]` gör inte fältet synligt i Inspector, utan tar bara med det värde som fältet har i redigeraren vid bygget. Inget av attributen sparar värden som skriptet ändrar vid körning. Fältet återgår till värdet från bygget varje gång innehållet läses in, så data som måste bevaras mellan besök i en värld behöver sparas med [Fillagring](file-storage.md).

### Varför behåller ett publikt fält oväntat sitt värde? [#public-field-unexpectedly-keeps-a-value]

Det omvända problemet uppstår när ett publikt fält som är avsett för tillstånd vid körtid behåller värdet från redigeraren, eftersom publika fält serialiseras som standard. Lägg till `[NonWasmSerialized]` på fältet.

## Världsbehörigheter [#world-permissions]

### Varför visas aldrig behörighetsförfrågan? [#the-permission-prompt-never-appears]

Spelet visar högst en behörighetsförfrågan per världsinläsning. Om begäran stämmer överens med spelarens sparade inställningar för världen visas ingen förfrågan alls. Kontrollera följande i tur och ordning.

1. Kontrollera att skriptet är ett världsskript. På en prop eller avatar har `WorldPermissions.Request` ingen effekt.
2. Kontrollera att begäran görs i `Start` eller senare. En begäran från `Awake` eller från det anrop till `OnWorldPermissionsChanged` som världen får under inläsningen kan ignoreras.
3. Kontrollera att ingen annan begäran har gjorts tidigare under samma besök. Bara den första begäran som öppnar förfrågan räknas.
4. Kontrollera att spelarens tidigare svar inte exakt motsvarar den aktuella begäran. Ta bort `WasmPermissions.json` i världens datamapp för att testa förfrågan igen (filens plats anges i [Världsbehörigheter](world-permissions.md#testing)).
5. Kontrollera att `Request` inte kastade ett undantag. En domän i `HttpAllowedDomains` som inte börjar med `https://` ger undantaget `only https protocol is allowed in http api`.

### Varför visas förfrågan vid varje besök? [#the-prompt-appears-on-every-visit]

Spelarens sparade svar skiljer sig från begäran, så förfrågan visas på nytt vid varje besök. Antingen har spelaren stängt av något eller så motsvarar `FileStorageStorageLimit` inget av reglagets steg, vilket gör att det sparade värdet aldrig kan stämma överens med begäran. Begär ett av stegen, exempelvis 64 KB, 1 MB eller 4 MB. I [Världsbehörigheter](world-permissions.md#asking) beskrivs hur förfrågan kan begränsas till ett tillfälle.

### Varför utlöses aldrig `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Metodnamnet är felstavat (det ska vara `OnWorldPermissionsChanged`) eller så ligger skriptet på en prop eller i en annan spelares kopia av en avatar, där metoden inte körs. Kopian hos spelaren som bär avataren tar däremot emot världens händelse (se [Världsbehörigheter](world-permissions.md#props-and-avatars)). Metoden körs inte heller när spelaren trycker på Ignore i förfrågan. Både `void OnWorldPermissionsChanged()` och `void OnWorldPermissionsChanged(WorldPermissions granted)` fungerar, oavsett om metoden är privat eller publik. Den körs en gång när världen läses in även om ingen begäran har gjorts. Använd en metod utan parametrar eller med exakt en parameter av typen `WorldPermissions`. Med en annan parametertyp lyckas bygget fortfarande, men anropet misslyckas med en ogiltig typomvandling varje gång händelsen skickas till skriptet.

### Varför returnerar `Player.GetUserId()` värdet `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Spelaren har inte godkänt User Identity för världen, eller så läses värdet i det anrop till `OnWorldPermissionsChanged` som följer på att spelaren trycker på Apply. Vid det tillfället returneras fortfarande spelarens tidigare val. Läs värdet en bildruta senare.

## Fillagring [#file-storage]

### Varför kastar anrop till `FileStorage` undantag eller saknar effekt? [#filestorage-calls-throw-or-do-nothing]

På en prop eller avatar har anropen ingen effekt och returnerar tomma värden utan felmeddelande. I en värld kastar de undantag med meddelandet "File Storage API is currently not permitted." tills spelaren godkänner File Storage.

Flytta lagringen till ett världsskript och låt skriptet avgöra vilken klient som ska spara. Anropa `WorldPermissions.Request(...)` i `Start` i världsskriptet och använd `FileStorage` först när `OnWorldPermissionsChanged` rapporterar `FileStorageApiAllowed`.

### Varför kastas `ArgumentNullException` vid den första sparningen? [#the-first-save-throws-argumentnullexception]

Spelaren har godkänt File Storage, men skrivning till en fil som ännu inte finns kastar `ArgumentNullException`. Samma sak händer när `ReadFile`, `GetFileSize` och `DeleteFile` anropas med ett filnamn som inte finns. I den aktuella spelbuilden uppstår felet om inte Read User Files (`FileStorageReadRawFiles`) också har godkänts. Begär båda behörigheterna och anropa `FileExists` före läsning. Problemet märks inte i CCK:s testläge i redigeraren, eftersom CCK 4.0.3-Preview.2-WASM innehåller nyare kod för fillagring än spelet. I [Fillagring](file-storage.md#differences-in-the-current-game-build) listas samtliga skillnader.

### Varför går det plötsligt inte att spara längre? [#saves-stop-working-after-a-while]

En skrivning kastar ett undantag med meddelandet "The directory size limit was reach..." eller "The max file limit was reached...". Världens sparade filer, deras filhuvuden och spelets egen indexfil skulle tillsammans överskrida spelarens valda lagringskvot, eller så har världen redan 1 000 filer. Skriv över filer som inte längre behövs med mindre datamängder och återanvänd filnamn i stället för att skapa nya filer. Vid överskrivning räknas bara storleksskillnaden och `DeleteFile` kan inte ta bort sparade filer i den aktuella spelbuilden. Håll datamängden nere eller begär en större kvot med `WorldPermissions.Request`. Spelaren kan också ha sänkt kvoten på världens Permissions-sida.

### Varför går det inte att hitta en sparad fil igen? [#a-saved-file-cannot-be-found-again]

Filnamnet innehåller tecken utanför ASCII, som den aktuella spelbuilden kan spara men inte hitta igen. En annan möjlig orsak är att två filnamn bara skiljer sig åt genom tecken som Windows inte tillåter i filnamn (exempelvis `/`). Tecknen tas bort och namnen avser då samma fil. Använd korta filnamn med enbart ASCII-tecken.

## Nätverk [#networking]

### Varför misslyckas `Networking.SendMessage` utan felmeddelande? [#networkingsendmessage-silently-fails]

Ett meddelande skickas utan att någon annan klient tar emot det. Meddelandedata kan överstiga 8 113 byte eller kön överskrida 256 KB, och `Networking.WillMessageBeDropped(size)` returnerar true i båda fallen (mät med `BufferWriter.Position` i stället för `Length`). Meddelanden kan också ligga kvar i kön om utrymmet för en sändningstopp är förbrukat, vilket framgår av `Networking.NetworkCloggedPercentage()`. Samtliga ID:n i `playerIds` kan tillhöra spelare som lämnat instansen eller enbart den lokala spelaren. För att den sändande klienten själv ska ta emot meddelandet krävs `loopback: true`. Det kan också hända att mottagarens kopia av innehållet ännu inte hade lästs in när meddelandet kom fram.

Dela upp meddelandedata i mindre delar, sänd mer sällan, uppdatera spelarlistan eller låt kopior som läses in senare begära det aktuella tillståndet, beroende på orsaken. Samtliga regler beskrivs i [Nätverk](networking.md).

### Varför kommer meddelanden från en avatar aldrig fram? [#messages-from-an-avatar-never-arrive]

I den aktuella spelbuilden kan kopian hos spelaren som bär avataren inte utbyta meddelanden med de andra kopiorna, eftersom den får en annan nätverksadress. Lägg logiken för nätverkskommunikation i en prop som avataren spawnar. Orsaken beskrivs i [Nätverk](networking.md#avatar-scripts).

### Varför körs händelsehanterare på fel klient? [#handlers-run-on-the-wrong-client]

Logik som är avsedd att köras på en enda klient körs på alla klienter eller uteblir helt. Alla klienter kör samma skript, och det är skriptets kod som avgör vem som har skrivrätt. Om logiken körs med villkoret `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` körs den aldrig. I den aktuella spelbuilden returnerar `GetInstanceOwner()` ett objekt som inte motsvarar någon verklig spelare, så jämförelsen är falsk på varje klient.

Välj i stället vilken spelare som får skrivrätt i skriptet. Varje klient väljer spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`, så att resultatet blir detsamma överallt, och avbryter metoden i förtid om den valda spelaren inte är `LocalPlayer.PlayerObject`. Vid mottagning godtas tillstånd bara från den valda spelaren. I [Nätverk](networking.md#authority-patterns) finns hjälpfunktionen samt hanteringen av spelare som ansluter och lämnar instansen. Använd villkoret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` i en prop, så att spelaren som spawnade propen får skrivrätt.

## Unity-händelser [#unityevents]

### Varför når Unity-händelsens anrop inte skriptet? [#unityevent-calls-do-not-reach-the-script]

En knapp utlöser händelsen, men metoden i skriptet körs inte. Det beror oftast på någon av följande orsaker.

| Orsak | Åtgärd |
| --- | --- |
| Metoden saknar `[ExternallyVisible]`. | Lägg till attributet. Utan attributet kopplas anropet fortfarande om vid bygget, men skriptet hittar aldrig metoden. |
| Metoden är inte `public`. | Gör metoden publik. |
| Metoden tar fler än en parameter. Beständiga anrop skickar noll eller ett argument. | Använd ett argument av typen `int`, `float`, `string`, `bool` eller `Object`, eller inget argument alls. |
| Anropet kopplades inte om vid bygget. | Bygg på nytt med CCK och sök efter målet på raderna med `[RewireUnityEvents]` i Console. |

I [Omkoppling av Unity-händelser](unity-events-rewiring.md) beskrivs hur anropen kopplas om och vad raderna i Console betyder.

## Felrapportering [#asking-for-help]

Ange CCK- och Unity-versionerna, vilka alternativ som ändrats i `CCKWasmProjectDescriptor` och den exakta felraden vid felrapportering. Vid byggfel finns raden i Unitys Console och vid körfel i `Player.log` (se [Kompileringsfel och felsökning](errors-and-debugging.md#where-the-log-is) för loggens plats). Ett minimalt skript som återskapar problemet underlättar felsökningen, särskilt om det går att jämföra skriptet med något av [exemplen](/wasm/examples/).

## Vidare läsning [#related]

[Behörigheter](permissions.md) beskriver skriptens åtkomst, [Världsbehörigheter](world-permissions.md) förfrågan och hur spelaren kan svara på den, [Fillagring](file-storage.md) lagringens egenheter och [Omkoppling av Unity-händelser](unity-events-rewiring.md) hur beständiga anrop når skriptet.
