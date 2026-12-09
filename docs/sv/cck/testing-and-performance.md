---
title: "Verktyg för testning och prestanda"
description: "Verktyg för att testa och optimera innehåll i spelet, med Shader Performance Viewer, varningar för innehåll utan SPI, MockHMD, gizmon vid körning, lokala testbyggen, props i offlineläge och startalternativ."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR har verktyg för att kontrollera innehåll direkt i spelet. Verktygen visar bland annat shaderkostnad och kollisionsområden, och lokala testbyggen gör det möjligt att prova innehåll före uppladdning.

De flesta renderingsverktygen finns på fliken Toolbox i Quick Menu, i kategorin Developer Tools. Där finns Toggle MockHMD, Force Multi-Pass och sidan Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer lägger en värmekarta över vyn för att visa shaderkostnaden i skrivbordsläge och VR. Verktyget finns i Quick Menu under Toolbox och Developer Tools. Det slås på och av med den stora växeln högst upp på sidan.

Världen läses in igen när verktyget slås på eller av, och växeln är låst i fem sekunder efter varje tryckning. Första gången verktyget aktiveras under en session förbereder spelet alla shaders innan världen läses in, så den första inläsningen kan ta märkbart längre tid. Loggraden som börjar med `Shader warmup completed in` visar hur lång tid det tog.

Verktyget har fyra vyer. En vy är aktiv åt gången och knappen för den vyn är nedtonad. Instructions är standardvyn.

| Vy | Vad varje pixel visar | Värmekartans standardintervall |
| --- | --- | --- |
| Instruction Visualizer | Totalt antal shaderinstruktioner för pixeln, summerat över alla ritanrop som berörde den. | 8192 |
| Texture Fetch Visualizer | Antal texturavläsningar som shaders gjorde för pixeln. | 256 |
| Overdraw Visualizer | Antal gånger pixeln skrevs. | 128 |
| Surface Instruction Visualizer | Antal instruktioner för det senaste ritanropet som skrev pixeln. Det visar kostnaden för den synliga ytans shader utan att räkna med ytor bakom den. | 2048 |

Reglaget Heatmap Range anger vilket värde som motsvarar värmekartans övre gräns. Reglaget är exponentiellt med intervallet `2^(16 × slider)`, från 16 på lägsta till 65536 på högsta inställningen. Texten ovanför visar aktuellt värde. Värden över gränsen ritas i cyan. Vid vybyte återställs reglaget till vyns standardvärde i tabellen.

Följande arbetsgång visar hur vyerna kan kombineras.

1. Läs in avataren eller världen och ställ spelaren där innehållet normalt betraktas.
2. Aktivera verktyget och vänta tills världen har lästs in igen.
3. Börja med vyn Surface Instruction för att hitta det dyraste enskilda materialet. Växla sedan till Instructions för att se den sammanlagda kostnaden för genomskinliga effekter i flera lager.
4. Kontrollera Overdraw för partiklar, hårplan, pälsskikt och överlappande genomskinliga plan. De gör ofta att samma pixel skrivs flera gånger.
5. Stäng av verktyget efter kontrollen. Världen läses då in igen.

## Innehåll utan stöd för single pass instanced [#content-without-single-pass-instanced-support]

Spelet renderar VR i stereo med single pass instanced (SPI). Äldre innehåll som byggdes före övergången kan visas fel i VR, exempelvis i bara ett öga. API:t lagrar en kompatibilitetsversion för varje uppladdning (`NotSpi`, `ShouldBeSpi` eller `Unity2022` i `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Spelet varnar för och hanterar innehåll märkt `NotSpi` med kompatibilitetsåtgärder. Varningen bygger på uppladdningens flagga och granskar inga enskilda shaders.

| Situation | Beteende |
| --- | --- |
| Detaljsidor för avatarer och props | Menyn får uppgift om att innehållet är märkt `NotSpi` och kan visa en varning innan avataren tas på eller propen spawnas. |
| Världsinformation | Världens data innehåller samma flagga. |
| Växling till VR i en `NotSpi`-värld | Dialogrutan ”NonSpi World Detected” varnar för att den långsammare renderingsmetoden med flera pass används och att shaders på avatarer och props inte ersätts i världen. |
| `NotSpi`-värld i VR | Spelet använder manuell rendering med flera pass. |
| Avatarer och props märkta `NotSpi` i en SPI-värld i VR | Spelet ersätter deras shaders så långt det går. Det märks i loggen med filterraden `AF0010`, som beskrivs under [spelloggar](/logs/). |
| Skrivbordsläge | Inga kompatibilitetsåtgärder tillämpas. |

Material som aktiveras av en animation går genom samma shaderfilter som objektets ursprungliga material och får därför också sina shaders ersatta.

Force Multi-Pass under Developer Tools tvingar manuell rendering med flera pass i alla världar, som i en `NotSpi`-värld. Alternativet påverkar bara VR, fördubblar renderingsarbetet och kräver en bekräftelse första gången det aktiveras. Det kan användas för att jämföra hur innehållet ser ut med och utan reservmetoden.

## MockHMD [#mockhmd]

MockHMD simulerar stereorendering i skrivbordsläge med ett vänster- och ett högeröga. Det går därmed att kontrollera hur shaders renderas i stereo utan headset. Toggle MockHMD finns under Developer Tools och kräver en bekräftelse. Om spelaren är i VR visas ytterligare en bekräftelse eftersom växlingen avslutar VR. Samma knapp återgår till vanligt skrivbordsläge.

Med MockHMD aktivt fungerar kontroller och menyer som i skrivbordsläget. Kompatibilitetsåtgärderna för innehåll utan SPI i föregående avsnitt körs inte. Därför syns innehållets egna shaders precis som de renderas i stereo, medan äldre innehåll från andra skapare kan visas fel.

Spelet kan också startas direkt i MockHMD med startalternativet `--xrloader=mockhmd`. WASM-skript kan identifiera renderingsläget via `CVRCameraRenderingMode.MockHMD`. Se [CVR Camera](/wasm/api/cvr-camera).

## Gizmon vid körning [#runtime-gizmos]

Gizmon visar form och tillstånd för flera CCK-komponenter i det körande spelet, exempelvis utlösarvolymer, pekarformer, greppområden, räckvidd för interaktiva objekt, rörelseföräldrar, Physics Influencer och skadestrålar. De är av som standard och kan aktiveras under Experimental, där varje typ också har en egen växel.

| Inställning | Standardvärde | Funktion |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | av | Huvudströmbrytare. Inga gizmon ritas när den är av. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | av | Ritar gizmon framför geometri som annars hade skymt dem. |
| Show text (`ExperimentalGizmosShowText`) | på | Ritar textetiketter för gizmon som har sådana. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | på | Ritar gizmon för objekt på den egna avataren. Alternativet kan stängas av när egna utlösare och pekare skymmer det som kontrolleras. |

Alla växlar för enskilda typer är på som standard.

| Inställning per gizmotyp | Omfattar |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pekare (alla kontaktsändare, se [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Utlösare på avatarer ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Utlösare på props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) samt skadesiffror för [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) och [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua-skript som ritar egna gizmon, se [DebugAPI](/lua/api/debug-api) |

Pekares och utlösares gizmon ritas av kontaktsystemet och visas bara för kontakter inom 15 meter från spelarens kamera. Utlösarnas gizmon visas på avatarer och props.

Show Own Gizmos använder lager för att avgöra vad som ska visas. När alternativet är av hoppas gizmon på den lokala spelarens lager (lager 8, där den egna avataren ligger) över.

### Döljning av gizmon på ett enskilt objekt [#hiding-one-objects-gizmo]

`[NoGizmo]` var som helst i ett GameObject-namn hindrar spelet från att rita gizmon för objektets komponenter. Kontrollen är skiftlägeskänslig och görs en gång när komponenten aktiveras första gången. Namnändringar under körning får därför ingen effekt. Regeln gäller komponenter som själva registrerar gizmon, bland annat interaktiva objekt, greppbara objekt, rörelseföräldrar, Physics Influencer, Force Applicator, Damage Raycaster, ben, hjul och Lua-beteenden. Kontaktsystemet ritar pekares och utlösares gizmon utan att läsa objektets namn.

## Lokala testbyggen [#testing-local-builds]

Knappen Build & Test i CCK bygger innehållet och skickar paketet till det körande spelet via en `chilloutvr://test/...`-länk. Avatarer, världar och props kan därmed provas före uppladdning. HUD visar ”Loading local test avatar”, ”Loading local test prop” eller ”Loading local test world”.

När en lokal testvärld läses in kopplas spelaren först bort från den aktuella instansen och hamnar ensam i en lokal testinstans. På sidan med instansinformation visas bara att inga uppgifter är tillgängliga.

### Lokala testavatarer för andra spelare [#local-test-avatars-and-other-players]

Om en lokal testavatar läses in i en nätansluten instans meddelar spelet servern att bytet gäller ett lokalt test. Andra spelare hämtar aldrig testbygget. Deras klienter visar samma ersättningsavatar som för annat innehåll som inte kan läsas in, med texten ”Content Incompatible”.

Med en lokal testavatar skickar spelet inga värden från Advanced Avatar Settings, så inga andra spelare tar emot parametrarna. Avatarbyten har en frekvensgräns. Vid för täta provbyggen visar HUD ”Switching avatar too fast” och ”Others still see your previous avatar”.

När en lokal testavatar läses in på nytt hämtar spelet den från samma fil på disken i stället för att hämta den senast uppladdade avataren. Om filen saknas, exempelvis när CCK tar bort det tidigare testpaketet vid ett nytt bygge, avbryts inläsningen och orsaken skrivs till loggen.

## Spawn av props i offlineläge [#spawning-props-offline]

Uppladdade props kan spawnas utan anslutning till en instans, exempelvis i en lokal testvärld. Spelet hämtar propens uppgifter från API:t och spawnar den enbart lokalt. Ingenting synkroniseras. Den lokala spelaren räknas som den som spawnade propen, så även logik som bara gäller ägaren körs.

De vanliga villkoren gäller fortfarande. Världen måste tillåta props, innehållsfiltret måste ha dem aktiverade och världen får inte dölja dem för spelaren. Props i offlineläge räknas mot spelarens propgräns.

Props från offlineläge och från instanser hålls åtskilda. Props som spawnats offline förstörs när spelaren ansluter till en instans. Props som spawnats i en instans förstörs när spelaren kopplas bort från den.

## Startalternativ för testning [#launch-options-for-testing]

Startalternativ anges i spelets egenskaper i Steam. Startalternativ för video och VR finns under [ChilloutVR på Linux](/linux).

| Startalternativ | Funktion |
| --- | --- |
| `--xrloader=mockhmd` | Startar spelet i MockHMD-läge. |
| `--safe-mode` | Läser in standardavataren och standardhemvärlden i stället för spelarens egna och stänger av OSC-servern. Alternativet kan användas om avataren eller hemvärlden får spelet att krascha. Om Left Ctrl, Left Shift och S hålls ned när spelet går in i världen efter inloggning läses samma avatar och värld in utan startalternativet. |
| `--profile=<name>` | Sparar inloggningen i en separat fil för profilnamnet, så att ett testkonto kan vara inloggat parallellt med huvudkontot. Tecken som inte är tillåtna i filnamn tas bort. |
| `--videoplayer-debug` | Aktiverar utförlig loggning i VLC-avkodaren när en videospelare i en värld behöver felsökas. |
