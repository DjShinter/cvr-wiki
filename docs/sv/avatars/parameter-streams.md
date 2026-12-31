---
title: "Parameterströmmar"
description: "Alla typer i CVR Parameter Stream: sparade nummer, avlästa värden och intervall, operationer och hur en parameterström fungerar på avatarer."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

En [CVR Parameter Stream](/cck/components/cvr-parameter-stream)-komponent överför aktuella spelvärden till Animator-parametrar utan skript, till exempel klockslag, mikrofonens status, spelarens ping eller en fysikkropps fart. Sidan beskriver varje strömtyp med det nummer som CCK sparar, vilket värde den läser och värdeintervallet, följt av de tillgängliga operationerna. På komponentsidan beskrivs fälten, uppdateringsvillkoren och vilka andra komponenter som krävs för varje kategori.

## Parameterströmmar på avatarer [#streams-on-an-avatar]

En parameterström på en avatar körs bara på bärarens egen kopia. Spelet tar bort komponenten när andra spelare läser in sina kopior. För avatarer finns två utgångar i Inspector.

| Utgång | Skriver till | Andra spelare ser ändringen |
| --- | --- | --- |
| Avatar Animator | En parameter i avatarens egen `Animator`, via samma skrivmetod som menyn Advanced Settings | Ja, om parametern har en plats i synklayouten |
| Sub Animator | En parameter i en annan `Animator` på avataren, som skrivs direkt | Nej |

Utgången Avatar Animator följer [reglerna för parameterskrivning](/avatars/parameter-setters/). Kärnparametrar ignoreras, värdet omvandlas till parameterns typ och når bara andra spelare om parametern har en plats i synklayouten ([Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/)). Låt parameternamnet börja med `#` om värdet ska stanna på bärarens skärm, till exempel för en statusikon för avstängd mikrofon som bara bäraren behöver se.

Eftersom bara bärarens klient kör parameterströmmen hämtar alla typer som läser den lokala spelarens värden dem från bäraren. På en prop eller i en värld kör varje klient strömmen med sina egna värden, såvida inget av komponentens uppdateringsvillkor stoppar körningen. Local Ping på en prop visar därför varje betraktare sitt eget pingvärde.

De flesta typer uppdateras varje bildruta. Poster som skriver till en CVR Variable Buffer-komponent uppdateras bara vid den långsamma uppdateringen, ungefär två gånger per sekund.

## Klockslag [#time]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `0` | Time Seconds | Lokalt klockslag i sekunder sedan midnatt, med millisekunder som decimaldel. |
| `10` | Time Seconds Utc | Motsvarande klockslag i UTC. |

## Headset, fönsterfokus och zoom [#headset-focus-and-zoom]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `20` | Device Mode | `1` i VR, `0` i skrivbordsläge. |
| `30` | Headset On Head | `1` så länge headsetets närhetssensor anger att spelaren har det på huvudet. |
| `31` | Game Focused | `1` så länge spelfönstret har fokus. |
| `40` | Zoom Factor | Aktuell zoom i skrivbordsläge. Värdet är `0` utan zoom och övergår mjukt till `0.5` vid standardzoom. Med mushjulet under zoomning kan värdet ändras mellan `0` och `0.9`. |
| `50` | Zoom Factor Curve | Samma värde som Zoom Factor. |
| `130` | Time Since Headset Removed | Sekunder sedan headsetet togs av, `0` medan det är på. |
| `131` | Time Since Game Unfocused | Sekunder sedan spelet förlorade fokus, `0` medan det har fokus. |
| `132` | Time Since AFK | Sekunder sedan spelaren blev AFK, `0` medan spelaren inte är AFK. |

## Ögonrörelser och läppsynk [#eyes-and-lip-sync]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Blickriktningen för avatarens vänstra öga, inåt och utåt (X) samt nedåt och uppåt (Y), från `-1` till `1` i förhållande till ögats vinkelgränser. |
| `80`, `90` | Eye Movement Right X, Right Y | Motsvarande värden för höger öga. |
| `100`, `110` | Eye Blinking Left, Right | Hur mycket respektive öga är slutet, från `0` till `1`. |
| `120` | Viseme Level | Ljudstyrkan för läppsynken, samma värde som kärnparametern `VisemeLoudness`. |

## Avatar och lokal spelare [#avatar-and-local-player]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Sekunder sedan spelet senast gav den lokala spelaren en kropp. Det gäller när avataren har lästs in, men också när reservfiguren visas i början av varje avatarbyte och när spelarens Lookalike används som förhandsvisning. På den lokala spelarens egen avatar räknas tiden från det att avataren lästes in. På en prop eller i en värld börjar tiden räknas om så fort avatarbytet inleds. Ett lågt värde är därför ingen garanti för att den nya avataren är klar. |
| `150` | Local World Download Percentage | `0` till `1` medan den värld som spelaren ansluter till laddas ned, annars `0`. |
| `160` | Local FPS | Spelarens bildfrekvens, beräknad från tiden för den senaste bildrutan. |
| `170` | Local Ping | Spelarens aktuella ping till instansens spelserver, `0` utan anslutning. |
| `180` | Local Player Count | Antal spelare i instansen, inklusive den lokala spelaren. |
| `190` | Local Time Since First World Join | Sekunder sedan spelaren gick in i sessionens första värld. |
| `200` | Local Time Since World Join | Sekunder sedan spelaren gick in i den aktuella världen. |
| `210` | Local Player Muted | `1` medan spelarens mikrofon är avstängd och medan talsyntesen förbereder eller läser upp spelarens meddelande. |
| `220` | Local Player Hud Enabled | `1` medan HUD visas. |
| `230` | Local Player Nameplates Enabled | `1` medan andra spelares namnskyltar visas. |
| `240` | Local Player Height | Värdet i spelarens inställning Player Height i meter, dividerat med `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Ett nummer för handkontrollen i respektive hand. Numren anges på komponentsidan. |
| `260` | Local Player Full Body Enabled | `1` medan helkroppsspårning är aktiv. |
| `265` | Local Player Eye Tracking | `1` medan spelet har data från spelarens ögonspårning. |
| `266` | Local Player Mouth Tracking | `1` medan spelet har data från spelarens munspårning. |
| `400` | Avatar Height | Avatarens ögonhöjd (vypunktens höjd) i meter, inklusive skalning. |
| `401` | Avatar Upright | Spelarens aktuella vyhöjd dividerad med höjden i stående ställning, från `0` till `1`. Värdet sjunker när spelaren hukar sig, lägger sig ned eller lutar sig. |

## Händer och insignaler [#hands-and-input]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Hur långt respektive avtryckare är nedtryckt, från `0` till `1`. Värdet för vänster hand är alltid `0` i skrivbordsläge. |
| `290`, `300` | Grip Left Value, Grip Right Value | Hur långt respektive greppknapp är nedtryckt, från `0` till `1`. Värdet för vänster hand är alltid `0` i skrivbordsläge. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` medan respektive hand håller ett objekt. I skrivbordsläge följer värdet för höger hand det enda objekt som spelaren håller, medan vänster hand förblir på `0`. |
| `1000` till `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Spelarens insignaler för fordonsstyrning. |
| `1100`, `1101` | Input Movement X, Y | Spelarens rörelseinsignaler i sidled (X) och framåt (Y). |
| `1110`, `1111` | Input Look X, Y | Spelarens obearbetade insignaler för blickriktning. |
| `1120` | Input Jump | `1` medan hoppknappen hålls nedtryckt. |
| `1150`, `1151` | Input Gesture Left, Right | Gesten för respektive hand, samma värden som för `GestureLeft` och `GestureRight` (se [Handgester](/avatars/hand-gestures/)). |

## Transform [#transform]

Värdena hämtas från transformkomponenten på samma GameObject som Parameter Stream-komponenten.

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `500` till `502` | Transform Global Position X, Y, Z | Position i världskoordinater. |
| `510` till `512` | Transform Global Rotation X, Y, Z | Eulervinklar i världskoordinater, från `0` till `360`. |
| `513` till `515` | Transform Global Scale X, Y, Z | Global skala (approximativ). |
| `520` till `522` | Transform Local Position X, Y, Z | Position i lokala koordinater. |
| `530` till `532` | Transform Local Rotation X, Y, Z | Lokala eulervinklar, från `0` till `360`. |
| `533` till `535` | Transform Local Scale X, Y, Z | Lokal skala. |

## Vätskevolymer [#fluid-volumes]

På en avatar hämtas värdena från den lokala spelaren och på en prop från komponenten [Physics Influencer](/cck/components/physics-influencer) på parameterströmmens GameObject eller ett föräldraobjekt.

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` medan spelaren är nedsänkt i vätska till axlarna (avatar) eller medan propen befinner sig i vätska. |
| `601` | Fluid Volume Depth | Hur djupt spelaren eller propen befinner sig i vätskan. |
| `602` | Fluid Volume Time Since Entered | Sekunder sedan spelaren eller propen kom in i vätskan. |
| `603` | Fluid Volume Time Since Exit | Sekunder sedan spelaren eller propen lämnade vätskan. |

## Instans och menyer [#instance-and-menus]

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `1400` | Current Instance Type | Instansens sekretessnivå som ett nummer. Numren anges på komponentsidan. |
| `1401` | Is Private Instance | `1` i en privat instans. |
| `1402` | Is Public Instance | `1` när instansen inte är privat. |
| `1403` | Is Group Instance | `1` i en gruppinstans. |
| `3000` | Is Any Menu Open | `1` medan någon av spelets menyer är öppen. |
| `3001` | Is Main Menu Open | `1` medan Main Menu är öppen. |
| `3002` | Is Quick Menu Open | `1` medan Quick Menu är öppen. |
| `10000` | ChatBox Is Typing | `1` medan indikatorn som visar att spelaren skriver är synlig. |

## Fysik, fordon, strid och navigering [#physics-vehicles-combat-and-navigation]

Varje typ läser en komponent på parameterströmmens GameObject eller ett föräldraobjekt. Saknas komponenten förblir värdet `0`.

| ID | Namn i Inspector | Läser från | Värde |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Fart i meter per sekund. |
| `1601` till `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Hastighet i världskoordinater. |
| `1604` till `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Hastighet i fysikkroppens lokala koordinater. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Storleken på hastighetsförändringen per sekund. |
| `1611` till `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Acceleration i världskoordinater. |
| `1614` till `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Acceleration i lokala koordinater. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Fart framåt. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Fartfaktor. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1` medan minst ett hjul har markkontakt. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` medan det aktuella hjulet har markkontakt. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Det aktuella hjulets varvtal i varv per minut. |
| `1800` till `1802` | Current Health, Current Armor, Current Shield | Världens [Combat System](/cck/components/combat-system) för en avatar, en [Object Health](/cck/components/object-health)-komponent för en prop | Aktuellt värde. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Fart. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Återstående avstånd längs rutten. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` medan agenten har en rutt. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` medan agenten befinner sig på en Off Mesh Link. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Typen för den aktuella länken medan en länk är aktiv. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` medan den aktuella foten har markkontakt. |

## Ägare, frövärden och spelarfärger [#owner-seeds-and-player-colours]

Typerna fungerar på avatarer och props. I en värld förblir värdena `0`. Ägaren är spelaren som bär avataren eller som spawnade propen.

| ID | Namn i Inspector | Värde |
|----|----------------|-------|
| `90000` | Seed Owner | Ett CRC32-värde beräknat på ägarens användar-ID, samma nummer på varje klient. |
| `90001` | Seed Instance | Ett CRC32-värde beräknat på propens instans-ID. Gäller bara props. |
| `90010` | Is Owner | `1` på props som den lokala spelaren har spawnat, `0` på andra spelares props. På en avatar är värdet alltid `1`, eftersom strömmen bara körs på bärarens kopia. |
| `90100` till `90102` | Owner Primary Color R, G, B | Ägarens primära spelarfärg, från `0` till `1` per kanal. |
| `90103` till `90105` | Owner Secondary Color R, G, B | Ägarens sekundärfärg. |
| `90106` till `90108` | Owner Emission Color R, G, B | Ägarens emissionsfärg. Primärfärgen används om ägaren valt den för emission, annars används sekundärfärgen. |

Ett CRC32-värde är ett heltal på upp till ungefär 4,3 miljarder. Flyttal kan bara representera alla heltal exakt upp till cirka 16,7 miljoner, och hälften av alla CRC32-värden ryms över huvud taget inte i en Int-parameter. Använd därför frövärden med operationen `Mod` nedan, som räknar med heltal. Seed Owner med `Mod` och det statiska värdet `4` ger varje spelare ett stabilt värde från `0` till `3`. Om ägaren saknas i instansen används ChilloutVR:s standardfärger.

## Operationer [#application-modes]

Varje post kombinerar värdet från parameterströmmen med en konstant (Static Value) eller målets aktuella värde innan resultatet skrivs.

| ID | Operation | Resultat |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` när `value` är mindre än, högst, lika med, minst respektive större än `static`, annars `0` |
| `141` | Mod | `value % static`, där absolutvärdet av `static` används och behandlas som minst `0.0001`. För Seed Owner och Seed Instance beräknas resten med heltal, där absolutvärdet av `static` kapas till ett heltal och behandlas som minst `1`. |
| `151` | Pow | `value` upphöjt till `static` |

CCK visar bara fältet Static Value för operationer vars ID slutar på `1`. De fyra `Current`-operationerna läser målets aktuella värde vid varje uppdatering. För Avatar Animator används avatarens parametervärde (ett booleskt värde som `1` eller `0`), för en `Animator` flyttalsvärdet för den namngivna parametern, för Variable Buffer buffertens värde och för ett eget flyttalsvärde det synkroniserade värdet. Före build 27541677 (2026-12-20) lästes från mål av typen `Animator` alltid värdet `0`, och SubtractWithCurrent läste `0` från alla mål.
