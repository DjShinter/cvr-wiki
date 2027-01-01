---
title: "Skalning och synlighetsgallring"
description: "Avatarstorlek: universell skalning (intervall, generiska avatarer, äldre skalning, OSC). Andras avatarer döljs, visas som Lookalikes eller rensas ur minnet."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "ae7e3ab24015"
---

Alla avatarer kan ändra storlek i spelet även om skaparen inte har byggt en skalningsmeny. Andra spelares avatarer kan döljas, ersättas med sina Lookalikes eller få mindre nätverksdata när betraktaren inte behöver dem. Båda funktionerna påverkar avatarens rotskala, Animator och ansiktsrörelser hos andra spelare.

## Universell skalning [#universal-scaling]

Med universell skalning kan spelaren välja höjd på valfri avatar. Höjden avser avatarens ögonhöjd i meter. När avataren laddas upp och läses in använder spelet Y-värdet för View Position på komponenten [CVR Avatar](/cck/components/cvr-avatar) som avatarens naturliga ögonhöjd. All skalning utgår från den höjden.

### Höjdintervall [#range]

Det tillåtna höjdintervallet beror på varifrån begäran kommer.

| Källa | Intervall | Används av |
|--------|-------|---------|
| Spelaren | `0.2` m till `5` m | Reglaget Avatar Height i Main Menu (det börjar vid `0.25` m), dess återställningsknapp, skalningsgesten och knappen Copy Height på en spelares sida |
| OSC | `0.01` m till `10000` m | `/avatar/eyeheight`, se [OSC](/avatars/osc/) |

Världar kan inte begränsa skalningen i den aktuella builden. Spelet har stöd för ett höjdintervall som kan anges av världen och en inställning som stänger av manuell skalning. OSC rapporterar dessa som `/avatar/eyeheightmin`, `/avatar/eyeheightmax` och `/avatar/eyeheightscalingallowed`, men eftersom varken CCK, Lua eller WASM kan ange dem är värdena alltid `0.2`, `5` och `true`. Skript kan läsa höjden men inte ändra den, i Lua med `Avatar` och dess metod `GetHeight` och i WASM med `GetInitialHeight()` och `GetCurrentHeight()` på en `CVR.Player`, till exempel `LocalPlayer.PlayerObject.GetCurrentHeight()` (se [CVR-bindningar](/wasm/api/cvr-bindings)).

Skalningsgesten i VR görs genom att knyta båda händerna och föra dem mot eller ifrån varandra. När Invert Scale Gesture är av ökar höjden när händerna förs ihop och minskar när de förs isär. Verktygstipset i menyn beskriver riktningarna tvärtom. När Avatar Scale Gesture är inställt på Grip + Trigger måste även båda avtryckarna hållas inne. Under gesten visar spelet höjden mellan händerna och snäpper till avatarens naturliga höjd när den passeras.

### Tillämpning av skalan [#how-the-scale-is-applied]

På den lokala klienten beräknas avatarens rotskala varje bildruta genom att multiplicera Y-värdet för rotskalan vid uppladdningen med kvoten mellan vald höjd och naturlig ögonhöjd. Resultatet används längs alla tre axlarna. Spelet använder bara rotskalans Y-värde, så en ojämn rotskala blir likformig medan universell skalning är aktiv. Efter en skaländring anpassar spelet storleken på karaktärens collider (aldrig under `0.05`), spelområdet, den portabla kameran, menyerna och handkontrollernas strålar.

Höjden skickas till andra spelare som en ögonhöjd. Deras klienter skalar sin kopia av avataren på samma sätt, utifrån kopians ögonhöjd och rotskala, och anpassar spelarens kollisionskapsel till en höjd på minst `0.5` m och en radie på `height / 6` (minst `0.05` m).

Detta gäller även generiska avatarer. Andra spelares klienter skalar rotobjektet på en generisk avatar utifrån spelarens ögonhöjd och höjden i avatarens View Position, men bara om den senare är större än noll. Posering via nätverks-IK kräver fortfarande en humanoid avatar. Om spelet inte kan konfigurera IK för avataren på den lokala klienten (i praktiken en avatar vars `Animator` saknar en humanoid Avatar) skickar klienten den som generisk till andra spelare. Deras kopia får då ingen nätverks-IK, och i de fall där en humanoid Lookalike eller reservfigur annars skulle visas används spelets generiska ersättningsmodell (se [Lookalikes](/avatars/lookalikes)).

Följande spelarinställningar finns under Settings > Interactions > Avatar Scaling:

| Inställning (nyckel) | Standardvärde | Betydelse |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | på | Låter avatarens egen skalningsanimation ta över, se nedan. |
| Persistent Height (`AvatarScalingPersistHeight`) | av | Behåller den valda höjden vid avatarbyte och omstart av spelet. När inställningen är av börjar varje avatar vid sin egen ögonhöjd. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | av | Vänder på riktningen så att höjden ökar när händerna förs isär. |
| Smooth Scaling (`AvatarScalingSmooth`) | av | Övergår gradvis till den nya höjden. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip eller Grip + Trigger. |

Senast valda höjd sparas som `AvatarHeight` (`0` när ingen höjd har sparats).

### Äldre skalningsanimationer [#legacy-scaling-animations]

Äldre avatarer ändrar storlek genom att animera rotskalan med en av/på-knapp eller ett reglage i menyn. Spelet identifierar sådana ändringar för att undvika att universell skalning motverkar animationen. Om Detect Legacy Scaling är på och rotskalan ändras till ett värde som spelet inte har skrivit, mer än en sekund efter den senaste universella skaländringen, växlar spelet till läget för äldre skalning. Spelet slutar då skriva över rotskalan, låter animationen styra den och anpassar den sparade höjden efter resultatet. Eftersom den höjden skickas till andra spelare ser även de den animerade storleken.

Nästa gång reglaget, gesten eller OSC används tar universell skalning över igen och skriver över animationen. När Detect Legacy Scaling är av fortsätter spelet hela tiden att styra rotskalan, så animationer av den får ingen effekt. Identifieringen är också spärrad under den första sekunden efter att avataren lästs in. Spelet skriver därför över rotskalan om den anges i ett standardtillstånd.

### OSC-adresser [#osc-endpoints]

Skalvärdena finns tillgängliga via OSC, och de skrivskyddade värdena listas även i OSCQuery. Övriga OSC-funktioner beskrivs under [OSC](/avatars/osc/).

| Adress | Riktning | Typ | Betydelse |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in och ut | float | Aktuell ögonhöjd i meter. Ett skickat flyttal anger höjden. Spelet skickar värdet varje gång höjden ändras och efter avatarbyte. |
| `/avatar/eyeheightmin` | ut | float | Lägsta höjd som spelaren får välja. |
| `/avatar/eyeheightmax` | ut | float | Högsta höjd som spelaren får välja. |
| `/avatar/eyeheightscalingallowed` | ut | bool | Om manuell skalning är tillåten. Alltid `true` i den aktuella builden, se [Höjdintervall](#range). |

### Inställningar vid skapande av avatarer [#what-to-do-as-a-creator]

1. Placera View Position på komponenten [CVR Avatar](/cck/components/cvr-avatar) i ögonhöjd. Punkten bestämmer referenshöjden för all skalning, så om den sitter för högt blir avataren för liten oavsett vald höjd. Detta gäller även generiska avatarer, eftersom andra spelares klienter bara skalar en generisk avatar om höjden i View Position är större än noll.
2. Ta bort av/på-knappar och reglage för storleksändring som animerar rotskalan. Universell skalning fungerar för alla spelare, och spelare som stängt av Detect Legacy Scaling ser aldrig animationen.
3. Animera ett barnobjekt om bara en del av avataren ska ändra storlek. Spelet skriver bara över rotobjektets skala. Gör likadant för position och rotation. Spelet återställer rotobjektets lokala position och rotation efter att `Animator` har körts, både på den lokala klienten och på övriga klienter (se [Ersättningsplatser och lager](/avatars/override-slots-and-layers)). Bara ett barnobjekt, exempelvis skelettet, kan därför flyttas eller roteras genom en animation.

Testa genom att ändra reglaget Avatar Height framför en spegel och kontrollera sedan från en andra klient att andra spelare ser samma storlek.

## Synlighetsgallring för andra spelares avatarer [#remote-avatar-culling]

Varje klient avgör för varje annan spelare om avataren ska ritas och hur mycket nätverksdata som ska begäras.

### Kameror som räknas [#cameras-that-count]

Spelet bedömer varje annan spelare utifrån den lokala spelarens vy och, när de är aktiva, den portabla kameran och dess banläge. Spelare som filmas räknas därmed som synliga på skärmen även när betraktaren tittar åt ett annat håll. Inga andra kameror räknas, varken speglar eller kameror i världar och props. När Cull Avatars by View är på döljs en spelare utanför betraktarens synfält (se nedan) även i en spegel eller på skärmen från en världskamera.

En spelare räknas som synlig om rotobjektet befinner sig inom `3` m från någon av dessa kameror eller ligger i en vinkel på mindre än cirka 101 grader från en kameras framåtriktning (skalärprodukt på minst `-0.2`). Testet använder en bred kon i stället för kamerans synvolym. Alla avstånd nedan mäts till den närmaste av de kameror som räknas.

### Orsaker till att avatarer döljs [#why-an-avatar-gets-culled]

Varje villkor nedan motsvarar en inställning för betraktaren under Settings > Content Filters > Avatar Distance Disabling. När alla tre är av döljs inga avatarer genom synlighetsgallring. Avståndsgallring är dock på från början. En ny eller återställd inställningsfil har Disable Avatars at Distance på med avståndet `25` m och Filter Friends på. Spelet sparar alla inställningar, även standardvärdena, så spelare som hade en inställningsfil före 2026.6.0 behåller sina sparade värden. De som aldrig ändrat dessa inställningar behåller de gamla standardvärdena, med avståndsgallring av, avståndet `10` m och vänner undantagna. Tabellen visar standardvärdena i den aktuella spelbuilden.

| Villkor | Inställning (nyckel) | Standardvärde | Regel |
|--------|---------------|---------|------|
| Avstånd | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), med avståndet i Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` till `50` m) | på, `25` m | Döljs utanför avståndsgränsen. En dold avatar visas igen `0.5` m innanför gränsen. |
| Synfält | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | av | Döljs utanför synfältet. |
| Rangordning | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), med antalet i Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` till `50`) | av, `10` | Bara de närmaste avatarerna visas upp till maxantalet. Redan synliga avatarer får ett avståndsförsprång på `1.5` m för att undvika flimmer vid gränsen. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) är på som standard, så även vänners avatarer döljs efter avstånd och rangordning. När betraktaren stänger av inställningen undantas vänner från avstånds- och rangbaserad synlighetsgallring. Undantagna vänner räknas inte in i maxantalet. Den tidigare inställningen som visade en reservavatar på avstånd finns inte längre. En dold avatar visas numera som sin Lookalike.

Synlighetsgallring för namnskyltar sker separat. En namnskylt visas så länge spelaren är inom synfältet och avståndet är högst `25` m.

### Förlopp när en avatar döljs [#what-happens-when-an-avatar-is-culled]

När avataren är dold på grund av avstånd eller rangordning ritar betraktarens klient spelarens [Lookalike](/avatars/lookalikes), eller reservfiguren, i dess ställe med kroppsställning från nätverks-IK, så länge spelaren är inom synfältet eller Cull Avatars by View är av. För en spelare som döljs av Cull Avatars by View ritas ingenting.

1. Använd kärnparametern `IsAnimatorEnabled` för att försätta avataren i ett lämpligt tillstånd för pausen (se [Animator-parametrar](/avatars/animator-parameters)). I bildrutan då avataren döljs sätter spelet parametern till `false`, och Animator utvärderar tillståndet en sista gång med det värdet.
2. I nästa bildruta inaktiveras avatarens rotobjekt (GameObject) och spelarens Lookalike visas i dess ställe. Animator behåller sitt tillstånd medan komponenten är inaktiverad.
3. Medan avataren är dold slutar klienten tillämpa kärnparametrar från spelarens rörelsedata och ta emot spelarens värden för [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Avataren visas igen i slutet av den bildruta då den ska återkomma, efter att bildrutans kroppsställning från nätverket har skrivits till avataren. Spelarens Lookalike försvinner samtidigt. Rotobjektet aktiveras igen, `IsAnimatorEnabled` återgår till `true`, de senaste värdena för Advanced Avatar Settings tillämpas, alla kärnparametrars värden skrivs om och `CancelEmote` tvingas vara aktiv i en bildruta.

När rotobjektet är inaktivt stannar allt på avataren, inklusive Animator, Dynamic Bones och Magica Cloth (se [Dynamik](/avatars/dynamics)), Unitys begränsningskomponenter, partiklar, ljudkällor, ljus, Lua-skript och uppdateringar av Custom Render Texture, samt allt annat som kräver ett aktivt GameObject. Det som fortsätter fungera finns utanför avataren: spelarens röst, spelarens kapselcollider (vars storlek fortfarande anpassas efter spelarens höjd), namnskylten, rotpositionen, spelarens Lookalike som ritas i avatarens ställe och nätverksdata (se [Prioritering av nätverksdata för IK](#network-ik-interest)).

Om avataren förblir dold på grund av avstånd eller rangordning längre än tiden i Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, standardvärde `60`, `0` behåller avatarerna i minnet) tas den helt ur minnet. Spelet hämtar och bygger den på nytt när spelaren åter kommer inom gränsen. Gallring utifrån synfältet leder aldrig till att avataren tas ur minnet. Spelarens Lookalike visas medan avataren är ur minnet, och när spelaren åter kommer inom gränsen visar namnskylten statusvärdena Queued, Downloading N% och Loading tills avataren är tillbaka. En avatar som läses in på nytt börjar om från början och komponenterna konfigureras på nytt. Så länge en spelare är dold av något av de tre villkoren får hämtningen av avataren vänta. En spelare som ansluter långt bort visas därmed som en Lookalike tills spelaren kommer inom gränsen.

En synlig avatar från en annan spelare fortsätter att animeras även när ingen av dess renderare syns på skärmen. Spelet ställer in `Animator` på Always Animate för alla avatarer, både den lokala avataren och kopiorna av andra spelares avatarer, så att tillståndsmaskinen fortsätter köras och skelettbenen uppdateras. Bara spelets egen synlighetsgallring utifrån avstånd, synfält och rangordning stoppar detta genom att inaktivera hela avataren.

När Dehumanize Remote Avatars är på (samma avsnitt, av som standard) tar betraktarens klient bort humanoidriggen från andra spelares avatarer med högst 256 lager och 1024 parametrar medan de styrs via nätverks-IK. Riggen återställs under uppspelning av en emote och tillståndet i Animator bevaras. Menyn varnar för att uppspelningen av emotes kan hacka och att pågående övergångar kan återställas.

## Prioritering av nätverksdata för IK [#network-ik-interest]

Utöver synlighetsgallringen får varje betraktares klient mindre spårningsdata från en spelare ju längre bort spelaren befinner sig från betraktarens kameror som räknas. Datamängden minskar ytterligare när avataren är dold eller utanför synfältet. Servern bestämmer de exakta avståndsstegen.

Ansikts-, ögon- och fingerdata begärs bara för spelare inom synfältet. När prioriteten sjunker försvinner först ansikts- och ögonspårningen, därefter fingerdata. På de lägsta nivåerna skickas nästan bara rotdata och kroppens uppdateringsfrekvens begränsas. En dold spelare som visas som en Lookalike får fortfarande kroppsuppdateringar i normal takt för sitt avstånd, men inga ansikts-, ögon- eller fingerdata. Bara dolda spelare som inte ritas alls (utanför synfältet när Cull Avatars by View är på) får den lägre prioriteten för dolda avatarer.

När prioriteten för en annan spelares avatar inte längre omfattar ansiktsdata inaktiverar spelet dess läppsynk och ögonrörelser. Visem, blinkningar, ögonrörelser och värden för [ansiktsspårning via OSC](/avatars/osc-face-tracking) slutar då uppdateras på den kopian tills spelaren åter är nära och inom synfältet. Effekter som är beroende av ansiktsspårningsparametrar ser därför stillastående ut på långt avstånd eller bakom betraktaren.

## Vidare läsning [#related]

[Animator-parametrar](/avatars/animator-parameters) listar `IsAnimatorEnabled` och övriga kärnparametrar, [Lookalikes](/avatars/lookalikes) beskriver vad betraktaren ser i stället för en dold avatar, [OSC](/avatars/osc) beskriver övriga OSC-funktioner och View Position anges på komponenten [CVR Avatar](/cck/components/cvr-avatar).
