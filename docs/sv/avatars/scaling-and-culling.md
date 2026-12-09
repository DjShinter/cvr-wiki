---
title: "Skalning och synlighetsbegränsning"
description: "Universell avatarskalning i den aktuella spelbuilden, med intervall, tillämpning, äldre skalningsanimationer och OSC-adresser, samt synlighetsbegränsning och minskad nätverkstrafik för andra spelares avatarer."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Alla avatarer kan skalas i spelet även om skaparen inte har lagt till en skalningsmeny. Varje klient kan dölja andra spelares avatarer eller begära mindre nätverksdata när den inte behöver återge dem fullt ut. Det påverkar avatarens rotskala, Animator och ansiktsrörelser hos andra spelare.

## Universell skalning [#universal-scaling]

Med universell skalning kan bäraren välja höjd för valfri avatar. Höjden mäts i meter vid avatarens ögon. Vid inläsningen används Y-värdet för View Position på [CVR Avatar](/cck/components/cvr-avatar) som avatarens naturliga ögonhöjd. All skalning utgår från den höjden. Skalningen finns i `ABI_RC.Systems.AvatarScaling.UniversalScaling` och `ABI_RC.Core.Player.PlayerSetup` i `Assembly-CSharp.dll`.

### Höjdintervall [#range]

Det tillåtna höjdintervallet beror på varifrån begäran kommer.

| Källa | Intervall | Användning |
|--------|-------|---------|
| Spelare | `0.2` m till `5` m eller ett snävare intervall enligt världsregeln | Reglaget Avatar Scale, skalningsgesten, åtgärden för att återställa höjden och knappen Copy Height på en spelares sida |
| Extern | `0.01` m till `10000` m, eller världens intervall om det har angetts | OSC-adressen `/avatar/eyeheight` och moddar |
| Värld | `0.01` m till `10000` m | Världsregler |

En världsregel kan förbjuda manuell skalning eller begränsa spelarens intervall, med båda gränserna inom `0.2` till `5` m. Reglerna upphör när spelaren lämnar världen. Om världen hade angett höjden återgår spelaren till den höjd som valts tidigare. I den aktuella spelbuilden går det bara att ange reglerna med moddar. CCK, Lua och WASM saknar stöd för det. När manuell skalning är förbjuden ignoreras begäran från spelaren och från OSC. Skript kan läsa höjden (Lua-metoden `GetHeight` på `Avatar` samt WASM-metoderna `GetInitialHeight` och `GetCurrentHeight`, se [CVR-bindningar](/wasm/api/cvr-bindings)) men kan inte ändra den.

### Tillämpning av skalan [#how-the-scale-is-applied]

På bärarens klient skriver spelet avatarens `localScale` på rotobjektet varje bildruta.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` är rotobjektets skala vid uppladdningen. Spelet använder bara Y-värdet, så rotobjektet får samma skala längs alla axlar medan universell skalning är aktiv. Efter en skaländring ändras storleken på karaktärens collider (aldrig under `0.05`), spelområdet, den portabla kameran, menyerna och handkontrollernas strålar.

Ögonhöjden skickas i rotobjektets nätverksdata. Andra klienter använder ögonhöjden och den egna kopians rotskala för att skala avataren på samma sätt. Spelarens kapsel skalas till en höjd på minst `0.5` m och en radie på `height / 6` (minst `0.05` m). Skalningen på andra klienter gäller bara humanoida avatarer eftersom den använder nätverkets IK-rigg.

| Inställningsnyckel | Standardvärde | Betydelse |
|-------------|---------|---------|
| `AvatarHeight` | `0` (ingen sparad höjd) | Senast valda höjd i meter. |
| `AvatarScalingPersistHeight` | `false` | Behåller höjden vid avatarbyte. Om inställningen är av börjar varje avatar vid sin egen ögonhöjd. |
| `AvatarScalingSmooth` | `false` | Övergår gradvis till den nya höjden. |
| `GestureAvatarScale` | `2` | Skalningsgest i VR. `0` är av, `1` är grepp och `2` är grepp och avtryckare. |
| `GestureAvatarScaleInvert` | `false` | Byter plats på handrörelserna som förstorar respektive förminskar avataren. |
| `ControlScalingDetectLegacy` | `true` | Identifierar äldre skalningsanimationer enligt villkoren nedan. |

### Äldre skalningsanimationer [#legacy-scaling-animations]

Äldre avatarer kan skalas genom att en menyväxel eller ett reglage animerar rotobjektets `localScale`. Spelet kan upptäcka detta för att undvika att universell skalning skriver över animationen. Om identifieringen är aktiv och rotobjektets skala ändras till ett värde som spelet inte skrev mer än en sekund efter senaste universella skaländring, växlar spelet till det äldre läget. Då lämnas rotobjektets skala åt animationen och den lagrade höjden räknas om enligt `initialEyeHeight * animatedScale.y / InitialScale.y`. Den höjden skickas över nätverket, så även andra spelare ser den animerade storleken.

Nästa gång reglaget, gesten eller OSC används tar universell skalning över och skriver över animationen. Om identifieringen är av fortsätter spelet att styra rotobjektets skala, och animationerna får ingen effekt. Identifieringen är också avstängd den första sekunden efter inläsning, så spelet skriver över eventuell rotskala från standardtillståndet.

### OSC-adresser [#osc-endpoints]

OSC-avatarmodulen tillhandahåller skalvärdena. De skrivskyddade värdena listas även i OSCQuery. Övriga OSC-funktioner beskrivs under [ansiktsspårning via OSC](/avatars/osc-face-tracking).

| Adress | Riktning | Typ | Betydelse |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in och ut | float | Aktuell ögonhöjd i meter. Ett inkommande flyttal anger höjden som en extern begäran. Spelet skickar värdet vid varje höjdändring och efter avatarbyte. |
| `/avatar/eyeheightmin` | ut | float | Lägsta höjd som spelaren får välja. |
| `/avatar/eyeheightmax` | ut | float | Högsta höjd som spelaren får välja. |
| `/avatar/eyeheightscalingallowed` | ut | bool | `false` när en världsregel förbjuder skalning. Skrivningar till `/avatar/eyeheight` ignoreras då. |

### Inställningar vid skapande av avatarer [#what-to-do-as-a-creator]

1. Placera View Position på [CVR Avatar](/cck/components/cvr-avatar) i ögonhöjd. Punkten bestämmer referenshöjden för all skalning. Om den sitter för högt blir avataren för liten oavsett vald höjd.
2. Ta bort storleksväxlar och reglage som animerar rotobjektets skala. Universell skalning fungerar för alla spelare. Spelare som stängt av identifiering av äldre skalningsanimationer ser aldrig den animationen.
3. Animera ett underordnat objekt om bara en del av avataren ska ändra storlek. Spelet skriver bara över rotobjektets skala.

## Synlighetsbegränsning för andra spelares avatarer [#remote-avatar-culling]

Varje klient avgör vilka andra spelares avatarer som ritas och hur mycket nätverksdata som begärs för dem. Det hanteras av `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` och dess `CullingJob` i `Assembly-CSharp.dll`.

### Kameror som räknas [#cameras-that-count]

Spelet bedömer varje annan spelares avatar utifrån den lokala spelarens vy (den aktiva ljudlyssnaren) och upp till åtta viktiga kameror. Den portabla kameran och bankameran registrerar sig som viktiga, så avatarer som de filmar räknas som synliga även när spelaren tittar åt ett annat håll. Bara aktiva och aktiverade kameror räknas. Speglar ingår inte.

En spelare räknas som synlig om rotobjektet är inom `3` m från någon av kamerorna eller ligger i en vinkel på mindre än cirka 101 grader från kamerans framåtriktning (skalärprodukt på minst `-0.2`). Testet använder en bred kon. Avstånden nedan mäts från närmaste kamera som räknas.

### Varför döljs en avatar? [#why-an-avatar-gets-culled]

Spelaren väljer själv om avatarer ska döljas. Varje villkor nedan motsvarar en inställning i innehållsfiltret. När alla tre är av döljs inga avatarer av synlighetsbegränsningen.

| Villkor | Inställningsnyckel | Standardvärde | Regel |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, med avstånd i `ContentFilterBlockAvatarsAtDistanceDistance` | av, `10` m | Döljs utanför gränsen. En dold avatar visas igen `0.5` m innanför gränsen. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | av | Döljs utanför synfältet. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, med antal i `ContentFilterBlockAvatarsMaximumLimit` | av, `10` | Bara de närmaste avatarerna visas upp till maxantalet. Redan synliga avatarer får ett avståndsförsprång på `1.5` m för att undvika flimmer vid gränsen. |

Vänner undantas från avstånds- och rangbaserad synlighetsbegränsning om inte betraktaren aktiverar `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Undantagna vänner räknas inte in i maxantalet.

Namnskyltar hanteras separat. En namnskylt visas så länge spelaren är inom synfältet och avståndet är högst `25` m.

### Förlopp när en avatar döljs [#what-happens-when-an-avatar-is-culled]

1. Spelet sätter kärnparametern `IsAnimatorEnabled` till `false` i den bildruta då avataren döljs. Animator utvärderar tillståndet en sista gång med det värdet. Parametern kan användas för att välja vilket tillstånd som ska ligga kvar under pausen. Se [Animator-parametrar](/avatars/animator-parameters).
2. Spelet inaktiverar avatarens rotobjekt i nästa bildruta. Animator behåller sitt tillstånd medan komponenten är avstängd.
3. Klienten slutar tillämpa kärnparametrar från rörelsepaketet medan avataren är dold och avslutar prenumerationen på spelarens [Advanced Avatar Settings](/avatars/aas-bookkeeping)-ström.
4. Spelet aktiverar rotobjektet när avataren visas igen, återställer `IsAnimatorEnabled` till `true`, tillämpar buffrade AAS-värden, skriver om alla kärnvärden och aktiverar `CancelEmote` i en bildruta.

När rotobjektet är inaktivt stannar allt på avataren som kräver ett aktivt GameObject, inklusive Animator, Dynamic Bones och Magica Cloth (se [dynamik](/avatars/dynamics)), Unitys constraints, partiklar, ljudkällor, ljus, Lua-skript och uppdateringar av Custom Render Texture. Utanför avataren fortsätter spelarens röst, kapselcollider (som fortfarande skalas efter ögonhöjden från nätverket), namnskylt och rotposition att fungera. Nätverksdata fortsätter att skickas med lägre prioritet.

Om avataren förblir dold på grund av avstånd eller rang längre än `ExperimentalDormantAvatarSeconds` (standard `60`), laddar spelet ur den helt. När den åter kommer inom gränsen hämtas och byggs den på nytt. Begränsning utifrån synfältet laddar aldrig ur avataren.

Synliga avatarer från andra spelare omfattas ändå av Unitys egen synlighetsbegränsning. Spelet väljer Cull Update Transforms för deras Animator-komponenter, så tillståndsmaskinen fortsätter att köras utanför bild men inga skelettben uppdateras när ingen av avatarens renderare är synlig.

## Prioritering av nätverksdata för IK [#network-ik-interest]

Oavsett om avatarer döljs rapporterar varje klient till spelservern hur mycket data den behöver för varje annan spelare. Prioritetsvärdet beräknas utifrån avstånd till närmaste kamera som räknas, om avataren ritas och om den är inom synfältet. En hysteres på `0.5` m förhindrar täta växlingar. Ändringar skickas högst var `0.15` s och servern anpassar storleken och frekvensen för spelarens IK-paket, ungefär som flödesreglering för röstdata.

Ansikts-, ögon- och fingerdata begärs bara för spelare inom synfältet. När prioriteten sjunker försvinner först ansikts- och ögonspårning, sedan fingerdata. På de lägsta nivåerna innehåller paketet nästan bara rotdata och kroppens muskelvärden uppdateras mer sällan. Dolda avatarer får en egen lägre prioritet. Avståndsstegen ingår i serverprotokollet och exponeras inte i `Assembly-CSharp.dll`.

När en annan spelares avatar inte längre får ansiktsdata inaktiverar spelet dess komponenter för läppsynk och ögonrörelser. Visem, blinkningar, ögonrörelser och värden för [ansiktsspårning via OSC](/avatars/osc-face-tracking) uppdateras då först när spelaren åter är nära och inom synfältet. Effekter som använder ansiktsspårningsparametrar kan därför se stillastående ut på långt avstånd eller bakom betraktaren.

## Vidare läsning [#related]

[Animator-parametrar](/avatars/animator-parameters) listar `IsAnimatorEnabled` och övriga kärnparametrar. [Ansiktsspårning via OSC](/avatars/osc-face-tracking) beskriver resten av OSC-gränssnittet, och View Position anges på [CVR Avatar](/cck/components/cvr-avatar).
