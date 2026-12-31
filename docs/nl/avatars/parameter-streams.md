---
title: "Parameterstreams"
description: "Alle CVR Parameter Stream-typen met hun opgeslagen nummer, uitgelezen waarden en bereiken, bewerkingen en werking van een stream op avatars."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

Een [CVR Parameter Stream](/cck/components/cvr-parameter-stream) geeft actuele spelgegevens, zoals de tijd, de microfoonstatus van de speler, de ping of de snelheid van een Rigidbody, zonder scripts door aan Animator-parameters. Deze pagina vermeldt alle streamtypen met het nummer dat de CCK ervoor opslaat, de gegevens die elk type uitleest en het bijbehorende waardebereik, gevolgd door de mogelijke bewerkingen. De componentpagina behandelt de velden, de updatevoorwaarden en de andere componenten die per categorie nodig zijn.

## Parameterstreams op een avatar [#streams-on-an-avatar]

Een parameterstream op een avatar draait uitsluitend op de lokale kopie van de eigen avatar. Tijdens het laden verwijdert het spel de component uit de kopieën bij andere spelers. Voor avatars biedt de Inspector twee uitvoermogelijkheden.

| Output | Doel | Zichtbaar voor andere spelers |
| --- | --- | --- |
| Avatar Animator | Een parameter op de eigen `Animator` van de avatar, via dezelfde schrijffunctie als het menu Advanced Settings | Ja, als de parameter een synchronisatieslot heeft |
| Sub Animator | Een parameter op een andere `Animator` binnen de avatar, rechtstreeks ingesteld | Nee |

Voor de uitvoer Avatar Animator gelden de [regels voor het instellen van parameters](/avatars/parameter-setters/). Het spel negeert kernparameters, zet de waarde om naar het type van de parameter en stuurt de wijziging alleen bij een parameter met een synchronisatieslot door naar andere spelers ([Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/)). Laat de parameternaam beginnen met `#` als de waarde alleen lokaal zichtbaar moet zijn, bijvoorbeeld voor een pictogram dat uitsluitend aan de lokale speler toont of de microfoon gedempt is.

Omdat de parameterstream alleen op de client van de speler die de avatar draagt actief is, verwijzen alle streamtypen voor de lokale speler naar die speler. Op een prop of in een wereld verwerkt elke client zijn eigen waarden, tenzij een van de updatevoorwaarden van de component dat verhindert. Zo toont Local Ping op een prop aan elke speler diens eigen ping.

De meeste typen worden elk frame bijgewerkt. Koppelingen die naar een CVR Variable Buffer schrijven, worden alleen tijdens de langzame update bijgewerkt, ongeveer tweemaal per seconde.

## Tijd [#time]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `0` | Time Seconds | Lokale tijd in seconden sinds middernacht, met milliseconden in het breukdeel. |
| `10` | Time Seconds Utc | Dezelfde waarde in UTC. |

## Headset, vensterfocus en zoom [#headset-focus-and-zoom]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `20` | Device Mode | `1` in VR, `0` in desktopmodus. |
| `30` | Headset On Head | `1` zolang de nabijheidssensor aangeeft dat de speler de headset draagt. |
| `31` | Game Focused | `1` zolang het spelvenster focus heeft. |
| `40` | Zoom Factor | De actuele zoomfactor in desktopmodus. Zonder zoom is deze `0` en bij de standaardzoom loopt de waarde geleidelijk op tot `0.5`. Scrollen tijdens het zoomen verandert de waarde binnen het bereik van `0` tot `0.9`. |
| `50` | Zoom Factor Curve | Dezelfde waarde als Zoom Factor. |
| `130` | Time Since Headset Removed | Seconden sinds de speler de headset heeft afgezet, `0` zolang de speler de headset draagt. |
| `131` | Time Since Game Unfocused | Seconden sinds het spelvenster de focus verloor, `0` zolang het focus heeft. |
| `132` | Time Since AFK | Seconden sinds de speler AFK is gegaan, `0` als de speler niet AFK is. |

## Ogen en lipsynchronisatie [#eyes-and-lip-sync]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Kijkrichting van het linkeroog van de avatar, naar binnen en naar buiten (X) en omlaag en omhoog (Y), als waarde van `-1` tot `1` ten opzichte van de maximale ooghoeken. |
| `80`, `90` | Eye Movement Right X, Right Y | Dezelfde waarden voor het rechteroog. |
| `100`, `110` | Eye Blinking Left, Right | Mate waarin het betreffende oog gesloten is, van `0` tot `1`. |
| `120` | Viseme Level | De luidheid voor lipsynchronisatie, dezelfde waarde als de kernparameter `VisemeLoudness`. |

## Avatar en lokale speler [#avatar-and-local-player]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Seconden sinds het spel de speler voor het laatst een lichaam heeft toegewezen. De teller begint opnieuw zodra de avatar is geladen, maar ook bij het verschijnen van de vervangende figuur aan het begin van elke avatarwissel en bij het dragen van een Lookalike als voorbeeld. Op de eigen avatar begint de teller als die avatar is geladen. Op een prop of in een wereld begint de teller al opnieuw zodra de avatarwissel begint. Een lage waarde betekent daar dus niet dat de nieuwe avatar klaar is. |
| `150` | Local World Download Percentage | `0` tot `1` tijdens het downloaden van de wereld die de speler betreedt, anders `0`. |
| `160` | Local FPS | De lokale framerate, berekend aan de hand van de duur van het laatste frame. |
| `170` | Local Ping | De actuele ping van de lokale speler naar de spelserver van de instantie, `0` zolang er geen verbinding is. |
| `180` | Local Player Count | Aantal spelers in de instantie, inclusief de lokale speler. |
| `190` | Local Time Since First World Join | Seconden sinds de lokale speler de eerste wereld van deze sessie betrad. |
| `200` | Local Time Since World Join | Seconden sinds de lokale speler de huidige wereld betrad. |
| `210` | Local Player Muted | `1` zolang de microfoon van de lokale speler gedempt is en ook tijdens het voorbereiden of afspelen van diens bericht via tekst-naar-spraak. |
| `220` | Local Player Hud Enabled | `1` zolang het HUD zichtbaar is. |
| `230` | Local Player Nameplates Enabled | `1` zolang de naamplaatjes van andere spelers zichtbaar zijn. |
| `240` | Local Player Height | De instelling Player Height van de lokale speler in meters, gedeeld door `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Een getal voor het type controller in de betreffende hand. De componentpagina bevat het overzicht. |
| `260` | Local Player Full Body Enabled | `1` zolang full-bodytracking actief is. |
| `265` | Local Player Eye Tracking | `1` zolang het spel over oogtrackinggegevens van de lokale speler beschikt. |
| `266` | Local Player Mouth Tracking | `1` zolang het spel over mondtrackinggegevens van de lokale speler beschikt. |
| `400` | Avatar Height | De hoogte van het kijkpunt (oogniveau) van de lokale avatar in meters, inclusief schaling. |
| `401` | Avatar Upright | De huidige kijkpunthoogte gedeeld door de hoogte bij rechtop staan, van `0` tot `1`. De waarde daalt als de speler hurkt, plat gaat liggen of vooroverbuigt. |

## Handen en invoer [#hands-and-input]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Mate waarin de trekker is ingedrukt, van `0` tot `1`. De waarde voor links is in desktopmodus altijd `0`. |
| `290`, `300` | Grip Left Value, Grip Right Value | Mate waarin de greepknop is ingedrukt, van `0` tot `1`. De waarde voor links is in desktopmodus altijd `0`. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` zolang de betreffende hand een object vasthoudt. In desktopmodus volgt de waarde voor rechts het enige object dat de speler vasthoudt, terwijl de waarde voor links `0` blijft. |
| `1000` tot `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Invoer voor de voertuigbediening van de lokale speler. |
| `1100`, `1101` | Input Movement X, Y | Bewegingsinvoer van de lokale speler, zijwaarts (X) en vooruit (Y). |
| `1110`, `1111` | Input Look X, Y | Onbewerkte invoer voor de kijkrichting van de lokale speler. |
| `1120` | Input Jump | `1` zolang de springknop ingedrukt is. |
| `1150`, `1151` | Input Gesture Left, Right | Het gebaar van de betreffende hand, dezelfde waarde als `GestureLeft` en `GestureRight` (zie [Handgebaren](/avatars/hand-gestures/)). |

## Transform [#transform]

Deze typen lezen de Transform van het GameObject waarop de component Parameter Stream staat.

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `500` tot `502` | Transform Global Position X, Y, Z | Positie in het wereldcoördinatenstelsel. |
| `510` tot `512` | Transform Global Rotation X, Y, Z | Eulerhoeken in het wereldcoördinatenstelsel, van `0` tot `360`. |
| `513` tot `515` | Transform Global Scale X, Y, Z | Schaal in het wereldcoördinatenstelsel (lossy scale). |
| `520` tot `522` | Transform Local Position X, Y, Z | Positie in het lokale coördinatenstelsel. |
| `530` tot `532` | Transform Local Rotation X, Y, Z | Eulerhoeken in het lokale coördinatenstelsel, van `0` tot `360`. |
| `533` tot `535` | Transform Local Scale X, Y, Z | Lokale schaal. |

## Vloeistofvolumes [#fluid-volumes]

Op een avatar lezen deze typen gegevens van de lokale speler uit. Op een prop lezen ze de [Physics Influencer](/cck/components/physics-influencer) op het GameObject van de parameterstream of een bovenliggend object uit.

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` zolang de speler tot aan de schouders in een vloeistof staat (avatar) of de prop zich in een vloeistof bevindt. |
| `601` | Fluid Volume Depth | De diepte waarop de speler of de prop zich in de vloeistof bevindt. |
| `602` | Fluid Volume Time Since Entered | Seconden sinds het betreden van een vloeistof. |
| `603` | Fluid Volume Time Since Exit | Seconden sinds het verlaten van een vloeistof. |

## Instantie en menu's [#instance-and-menus]

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `1400` | Current Instance Type | Het privacytype van de instantie als getal. De componentpagina bevat het overzicht. |
| `1401` | Is Private Instance | `1` in een privé-instantie. |
| `1402` | Is Public Instance | `1` als de instantie niet privé is. |
| `1403` | Is Group Instance | `1` in een groepsinstantie. |
| `3000` | Is Any Menu Open | `1` zolang een spelmenu geopend is. |
| `3001` | Is Main Menu Open | `1` zolang het Main Menu geopend is. |
| `3002` | Is Quick Menu Open | `1` zolang het Quick Menu geopend is. |
| `10000` | ChatBox Is Typing | `1` zolang de typindicator van de lokale speler zichtbaar is. |

## Fysica, voertuigen, gevechten en navigatie [#physics-vehicles-combat-and-navigation]

Elk van deze typen leest een component op het GameObject van de parameterstream of een bovenliggend object uit. Zonder die component blijft de waarde `0`.

| ID | Naam in de Inspector | Bron | Waarde |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Snelheid in meter per seconde. |
| `1601` tot `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Snelheid in het wereldcoördinatenstelsel. |
| `1604` tot `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Snelheid in het lokale coördinatenstelsel van de Rigidbody. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Grootte van de snelheidsverandering per seconde. |
| `1611` tot `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Versnelling in het wereldcoördinatenstelsel. |
| `1614` tot `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Versnelling in het lokale coördinatenstelsel. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Snelheid in voorwaartse richting. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Snelheidsfactor. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1` zolang minstens één wiel de grond raakt. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` zolang dit wiel de grond raakt. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Toerental van dit wiel in omwentelingen per minuut. |
| `1800` tot `1802` | Current Health, Current Armor, Current Shield | Op een avatar het [Combat System](/cck/components/combat-system) van de wereld, op een prop de component [Object Health](/cck/components/object-health) | De actuele waarde. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Snelheid. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Resterende afstand langs het pad. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` zolang de agent een pad heeft. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` zolang de agent zich op een Off Mesh Link bevindt. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Het type van de huidige link, zolang er een actief is. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` zolang de betreffende voet de grond raakt. |

## Eigenaar, seeds en spelerskleuren [#owner-seeds-and-player-colours]

Deze typen werken op avatars en props en blijven in een wereld `0`. De eigenaar is de speler die de avatar draagt of de speler die de prop heeft gespawnd.

| ID | Naam in de Inspector | Waarde |
|----|----------------|-------|
| `90000` | Seed Owner | Een CRC32 van de gebruikers-ID van de eigenaar, op elke client hetzelfde getal. |
| `90001` | Seed Instance | Een CRC32 van de instantie-ID van de prop. Alleen voor props. |
| `90010` | Is Owner | `1` op props die de lokale speler heeft gespawnd, `0` op props van andere spelers. Op een avatar is de waarde altijd `1`, omdat de parameterstream alleen draait op de kopie van de speler die de avatar draagt. |
| `90100` tot `90102` | Owner Primary Color R, G, B | Primaire spelerskleur van de eigenaar, van `0` tot `1` per kanaal. |
| `90103` tot `90105` | Owner Secondary Color R, G, B | Secundaire kleur van de eigenaar. |
| `90106` tot `90108` | Owner Emission Color R, G, B | Emissiekleur van de eigenaar. Dit is de primaire kleur als de eigenaar die als emissiekleur heeft gekozen, anders de secundaire kleur. |

Een CRC32 is een geheel getal tot ongeveer 4,3 miljard. Een float kan alleen gehele getallen tot ongeveer 16,7 miljoen exact opslaan. Bovendien past de helft van alle CRC32-waarden überhaupt niet in een Int-parameter. Gebruik seeds daarom met de onderstaande bewerking `Mod`, die met het gehele getal rekent. Seed Owner met `Mod` en een constante waarde van `4` levert voor elke speler een vaste waarde van `0` tot `3` op. Als de eigenaar niet in de instantie aanwezig is, worden de standaardkleuren van ChilloutVR uitgelezen.

## Bewerkingen [#application-modes]

Elke koppeling combineert de bronwaarde met een constante (Static Value) of met de actuele waarde van het doel voordat het resultaat wordt geschreven.

| ID | Bewerking | Resultaat |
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
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` als `value` respectievelijk kleiner dan, kleiner dan of gelijk aan, gelijk aan, groter dan of gelijk aan of groter dan `static` is, anders `0` |
| `141` | Mod | `value % static`, met de absolute waarde van `static` en een ondergrens van `0.0001`. Voor Seed Owner en Seed Instance gaat het om een moduloberekening met gehele getallen. Daarbij vervalt het breukdeel van de absolute waarde van `static` en geldt een ondergrens van `1`. |
| `151` | Pow | `value` tot de macht `static` |

De CCK toont het veld Static Value alleen bij de bewerkingen waarvan de ID eindigt op `1`. De vier bewerkingen met `Current` lezen bij elke update de actuele waarde van het doel uit. Bij Avatar Animator is dat de parameter van de eigen avatar (een bool als `1` of `0`), bij een `Animator` de floatwaarde van de opgegeven parameter, bij een variabelenbuffer de waarde in de buffer en bij een eigen float de synchronisatiewaarde. Vóór build 27541677 (2026-12-20) leverden doelen van het type `Animator` altijd `0` op bij het uitlezen en las SubtractWithCurrent bij elk doel `0` uit.
