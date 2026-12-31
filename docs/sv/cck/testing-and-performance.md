---
title: "Verktyg för testning och prestanda"
description: "Verktyg för att testa och optimera innehåll i spelet, med Shader Performance Viewer, reservmetoden för innehåll utan SPI, MockHMD, gizmos vid körning, loggar, lokalt testinnehåll, förhandsvisning av Lookalikes, props i offlineläge och användbara startalternativ."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR innehåller flera verktyg som gör det möjligt att kontrollera innehåll direkt i spelet som komplement till Unity-redigeraren. Här beskrivs var verktygen finns, vad de visar, vilka loggar som förklarar vad som hänt med innehållet och vad andra spelare ser under testningen.

De flesta renderingsverktyg finns i Quick Menu på fliken Toolbox, under kategorin Developer Tools. Där finns Toggle MockHMD, Force Multi-Pass och sidan Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer visar shaderkostnaden som en värmekarta direkt över spelarens vy, både i skrivbordsläge och VR. Öppna Quick Menu, gå till Toolbox och sedan Developer Tools och öppna sidan Shader Performance Viewer. Verktyget aktiveras och inaktiveras med det stora reglaget högst upp.

Den aktuella världen läses in på nytt när verktyget slås på eller av, och reglaget är låst i fem sekunder efter varje tryckning. Första gången verktyget aktiveras under en session förbereder spelet alla shaders innan världen läses in, så den första omladdningen kan ta märkbart längre tid. Tidsåtgången anges på en loggrad som börjar med `Shader warmup completed in`.

Det finns fyra vyer, varav en är aktiv åt gången. Knappen för den aktiva vyn är nedtonad. Instructions är standardvyn.

| Vy | Vad varje pixel visar | Värmekartans standardintervall |
| --- | --- | --- |
| Instruction Visualizer | Det totala antalet shaderinstruktioner som körts för pixeln, summerat över alla ritanrop som berört den. | 8192 |
| Texture Fetch Visualizer | Antalet texturavläsningar som shaders utfört för pixeln. | 256 |
| Overdraw Visualizer | Antalet gånger pixeln har skrivits. | 128 |
| Surface Instruction Visualizer | Antalet instruktioner för enbart det senaste ritanropet som skrev pixeln. Vyn visar alltså kostnaden för shadern på den synliga ytan utan att summera kostnaden för allt bakom den. | 2048 |

Reglaget Heatmap Range bestämmer vilket värde som motsvarar värmekartans övre gräns. Reglaget är exponentiellt enligt formeln `2^(16 × slider)` och sträcker sig från 16 på lägsta inställningen till 65536 på den högsta. Texten ovanför visar aktuellt värde. Allt som överskrider gränsen visas i cyan. Vid vybyte återställs reglaget till standardvärdet för den valda vyn enligt tabellen.

Vyerna kan kombineras på följande sätt.

1. Läs in avataren eller världen och ställ spelaren på en plats där innehållet normalt betraktas.
2. Slå på verktyget och vänta tills världen har lästs in igen.
3. Börja med vyn Surface Instruction för att hitta det enskilda material som kräver mest resurser. Växla sedan till Instructions för att se hur kostnaden för genomskinliga effekter i flera lager summeras.
4. Kontrollera Overdraw för partiklar, hårplan, pälsskikt och genomskinliga plan i flera lager, eftersom de ofta får samma pixel att skrivas upprepade gånger.
5. Stäng av verktyget efter kontrollen. Världen läses då in på nytt.

## Innehåll utan stöd för single pass instanced [#content-without-single-pass-instanced-support]

Spelet renderar VR med single pass instanced (SPI) i stereo. Äldre innehåll som byggdes före övergången till SPI kan visas fel i VR, till exempel bara i ett öga. API:t kan fortfarande markera en uppladdning som innehåll utan SPI-stöd, men spelet varnar inte längre för sådana uppladdningar och ersätter inte deras shaders. Enligt versionsinformationen för 2026.6.0 åtgärdar ChilloutVR:s servrar numera innehållet så att det kan renderas med SPI (se [Innehållsfiltrering](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Markeringen kommer från uppladdningen. Spelet granskar inte innehållets shaders.

| Situation | Beteende |
| --- | --- |
| Värld utan SPI-stöd i VR | Spelet använder sin manuella reservmetod med rendering i flera pass. Vid växling till VR i en sådan värld krävs inte längre någon bekräftelse. |
| Skrivbordsläge | Inga kompatibilitetsåtgärder vidtas. |

Alternativet Force Multi-Pass i Developer Tools tvingar fram den manuella reservmetoden med flera pass i alla världar, precis som i en värld utan SPI-stöd. Det har bara effekt i VR, fördubblar renderingsarbetet och kräver en bekräftelse första gången det aktiveras. Alternativet gör det möjligt att jämföra hur innehållet ser ut med och utan reservmetoden.

## MockHMD [#mockhmd]

MockHMD simulerar VR-rendering i stereo i skrivbordsläge, med ett vänster och ett höger öga, så att det går att kontrollera om shaders fungerar i stereo utan headset. Tryck på Toggle MockHMD i kategorin Developer Tools. Spelet begär en bekräftelse och ytterligare en om spelaren befinner sig i VR, eftersom växlingen avslutar VR-läget. Tryck en gång till för att återgå till vanligt skrivbordsläge.

När MockHMD är aktivt behandlar spelet fortfarande spelaren som en skrivbordsspelare. Styrning och menyer fungerar som i vanligt skrivbordsläge. Kompatibilitetsåtgärderna för innehåll utan SPI-stöd i föregående avsnitt används inte i detta läge, så innehållets egna shaders visas exakt som de renderas i stereo. Det är syftet med verktyget, men det innebär också att äldre innehåll från andra skapare kan visas fel medan läget används.

Spelet kan även startas direkt i MockHMD med startalternativet `--xrloader=mockhmd`. Typen `CVRCameraRenderingMode` med värdet `MockHMD`, som CCK visar i Unity, saknas i det API som WASM-skript byggs mot. Ett skript som använder typen går därför inte att bygga (se [CVR Camera](/wasm/api/cvr-camera)).

## Gizmos vid körtid [#runtime-gizmos]

Gizmos vid körtid visar formen och tillståndet för flera CCK-komponenter direkt i spelet, bland annat utlösarvolymer, pekarnas former, greppområden på gripbara objekt, interaktionsavstånd, rörelseföräldrar, fysikpåverkare och skadestrålar. De är avstängda som standard och aktiveras under Runtime Gizmos på fliken Experimental i Settings. Varje typ av gizmo har också en egen inställning där.

| Inställning | Standardvärde | Funktion |
| --- | --- | --- |
| Enable Gizmos | av | Huvudinställning. Inga gizmos ritas när den är avstängd. |
| Render on Top | av | Ritar gizmos framför geometrin så att de inte döljs av den. |
| Show Text | på | Visar textetiketter som vissa gizmos lägger till, exempelvis pekares och utlösares taggar. |
| Show Own Gizmos | på | Visar gizmos för objekt på spelarens egen avatar. Stäng av inställningen när avatarens utlösare och pekare skymmer det som ska granskas. |

Inställningarna för enskilda typer är alla aktiverade som standard.

| Inställning för typ av gizmo | Omfattar |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Alla pekare, inklusive dem som spelet lägger till på spelare (se [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Utlösare som hör till en avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Utlösare som hör till en prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) samt skadesiffror på [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) och [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua-skript som ritar egna gizmos, se [DebugAPI](/lua/api/debug-api) |

Gizmos för pekare och utlösare ritas bara inom 15 meter från spelarens kamera. Utlösarnas gizmos visas för avatarer och props men inte för utlösare som ingår i världen.

Show Own Gizmos arbetar utifrån lager. När inställningen är avstängd hoppas gizmos på lagret för den lokala spelaren (lager 8, där spelarens egen avatar finns) över.

### Dolda gizmos för enskilda objekt [#hiding-one-objects-gizmo]

Infoga `[NoGizmo]` på valfri plats i namnet på ett GameObject för att hindra spelet från att rita gizmos vid körning för komponenterna på objektet. Kontrollen är skiftlägeskänslig och utförs en gång när komponenten aktiveras för första gången, så namnändringar vid körning har ingen effekt. Det gäller interaktiva objekt, gripbara objekt, rörelseföräldrar, fysikpåverkare, kraftapplicerare, komponenter för skadestrålar, ben, hjul och Lua-beteenden. Gizmos för pekare och utlösare läser inte namnet, och döljs därför inte av `[NoGizmo]`.

## Loggar som förklarar varför innehåll saknas [#logs-that-explain-missing-content]

Ytterligare två inställningar på fliken Experimental gör att extra rader skrivs till `Player.log` (se [Spelloggar](/logs/) för filens plats). Båda kan skriva stora mängder loggdata i en aktiv instans, så stäng av dem efter felsökningen.

| Inställning | Vad som loggas |
| --- | --- |
| Content Filter, Enable Verbose Logging | Varje komponent som spelet tar bort från en avatar, prop eller värld och varje Unity-händelseanrop som inaktiveras, med orsaken och hur lång tid kontrollen tog vid respektive inläsning. Loggraderna finns under [Kontroll av vad som togs bort](/cck/allowed-components#finding-out-what-was-removed). |
| Synced Objects, Enable Verbose Logging | Rader som börjar med `[sync]` om synkroniserade props och världsobjekt. De visar vem som äger eller gör anspråk på objekten, uteblivna uppdateringar (`missed 1 relay(s), asking for a resync`) och när ett synkroniserat värde avviker från motsvarande Animator-parameter, med avslutningen ”so something is writing the parameter without going through the spawnable”. |

Andra rader skrivs alltid till loggen. Sök efter dem när en avatar eller dess Lookalike inte visas.

| Loggrad | Betydelse |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Spelarens filter stoppade nedladdningen av en avatar. Orsakerna anges med namn som `Visibility`, `Explicit`, `MaxDownloadSize` eller `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Servern aviserade en spelares avatar. Raden slutar med `, failed job <id>` när serverbearbetningen misslyckades. |
| `Lookalike for avatar <id> could not be read: <reason>` | En nedladdad Lookalike-fil kunde inte läsas (en misslyckad nedladdning loggas i stället som `Unable to finish download job for lookalike/<id>`). Om det sker vid den första inläsningen visar den lokala klienten reservfiguren för spelaren i fråga. |
| `Lookalike for avatar <id> could not be created: <reason>` | En Lookalike-fil lästes in, men en detaljnivå kunde inte skapas. Samma regel gäller här. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike misslyckades. |

[Lookalikes](/avatars/lookalikes#log-lines) beskriver orsakerna, och [Serverbearbetning](/cck/content-filtering#server-processing) listar raderna för uppladdningar där bearbetningen misslyckats.

## Lokala testbyggen [#testing-local-builds]

Knappen Build & Test i CCK bygger innehållet och överför paketet till det körande spelet via en `chilloutvr://test/...`-länk, så att det kan provas före uppladdning. Det fungerar för avatarer och världar, och HUD visar ”Loading local test avatar” eller ”Loading local test world”. Props fungerar inte i den aktuella spelbuilden. HUD visar ”Loading local test prop”, men propen spawnas aldrig och andra spelare får ingenting. Ladda i stället upp propen och spawna den (det fungerar även offline, se [Spawn av props i offlineläge](#spawning-props-offline)).

När en lokal testvärld läses in kopplas spelaren först bort från den aktuella instansen. Spelaren hamnar ensam i en lokal testinstans och på instansens detaljsida visas bara att inga uppgifter är tillgängliga.

### Lokala testavatarer för andra spelare [#local-test-avatars-and-other-players]

Om en lokal testavatar läses in i en nätansluten instans meddelar spelet servern att avatarbytet gäller ett lokalt test i stället för att skicka paketet. Andra spelare hämtar aldrig testbuilden. Deras klienter visar i stället reservfiguren i testarens spelarfärger (en Lookalike av avataren bara om servern skickar en sådan), med statusen Incompatible under namnskylten.

När en spelare bär en lokal testavatar skickar spelet inga värden från Advanced Avatar Settings, så ingen annan tar emot parametervärdena. Avatarbyten omfattas av en frekvensgräns. Vid för täta testbyggen visar HUD ”Switching avatar too fast” tillsammans med ”Others still see your previous avatar”.

Vid omladdning av en lokal testavatar läser spelet in avataren från samma fil på disken igen i stället för att hämta den senast uppladdade avataren. Om filen saknas (CCK tar bort det föregående testpaketet när ett nytt skapas) läses ingenting in på nytt och detta anges i loggen. Spelet skiljer lokala testpaket åt utifrån filnamn, storlek och tidpunkt för senaste skrivning, så även ett nytt bygge med samma storlek läses in som ett nytt paket.

### Förhandsvisning av Lookalike [#previewing-your-lookalike]

Med Wear Lookalike i panelen Lookalike på detaljsidan för en av spelarens uppladdade avatarer kan spelaren bära avatarens Lookalike på den egna klienten (se [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). För andra spelare räknas det som ett lokalt test. De ser reservfiguren med statusen Incompatible, och spelet skickar inga av spelarens avatarinställningar. Reload Avatar avslutar förhandsvisningen genom att läsa in den avatar spelaren bar tidigare. Även ett avatarbyte avslutar förhandsvisningen.

## Spawn av props i offlineläge [#spawning-props-offline]

Spelarens uppladdade props kan spawnas utan anslutning till en instans, till exempel i en lokal testvärld. Vid spawn utan anslutning hämtar spelet uppgifterna om propen från API:t och spawnar den enbart lokalt. Ingenting synkroniseras. Den lokala spelaren räknas som den som spawnade propen, så även logik som bara gäller ägaren körs.

Om propen fortfarande bearbetas på ChilloutVR:s servrar visar HUD Prop is being processed. Propen spawnas när bearbetningen är färdig, förutsatt att spelaren fortfarande befinner sig i samma värld. Om bearbetningen misslyckades eller har pausats visar HUD Cannot spawn prop tillsammans med orsaken (se [Serverbearbetning](/cck/content-filtering#server-processing)).

De vanliga kontrollerna gäller fortfarande. Världen måste tillåta props, props måste vara aktiverade i spelarens innehållsfilter och världen får inte dölja props för spelaren. Props i offlineläge räknas också mot spelarens propgräns.

Props i offlineläge hålls åtskilda från props i instanser. Props som spawnats offline förstörs så fort spelaren ansluter till en instans, och props som spawnats i en instans förstörs när spelaren kopplas bort från den.

## Startalternativ för testning [#launch-options-for-testing]

Startalternativ anges i spelets egenskaper i Steam. Alternativen för video och VR finns under [ChilloutVR på Linux](/linux).

| Startalternativ | Funktion |
| --- | --- |
| `--xrloader=mockhmd` | Startar spelet i MockHMD-läge. |
| `--safe-mode` | Läser in standardavataren och standardhemvärlden i stället för spelarens egna och stänger av inställningen för OSC-servern. Använd alternativet om avataren eller hemvärlden får spelet att krascha. Genom att hålla ned Left Ctrl, Left Shift och S när spelet går in i världen efter inloggning går det även att läsa in standardavataren och standardhemvärlden utan startalternativet. |
| `--profile=<name>` | Sparar inloggningen i en separat fil för det angivna profilnamnet, så att ett testkonto kan vara inloggat samtidigt som huvudkontot. Tecken som inte är tillåtna i filnamn tas bort. |
| `--videoplayer-debug` | Aktiverar utförlig loggning i VLC-videomotorn, vilket är användbart när en videospelare i en värld inte fungerar som avsett. |
