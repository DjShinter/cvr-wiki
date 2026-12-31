---
title: "Parameterstrømme"
description: "Alle CVR Parameter Stream-typer med gemte numre, aflæste værdier og deres intervaller, anvendelsesmåder og parameterstrømmens funktion på avatarer."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

Med [CVR Parameter Stream](/cck/components/cvr-parameter-stream) kan du bruge aktuelle værdier fra spillet, f.eks. klokkeslættet, mikrofonens tilstand, din ping eller en Rigidbody-komponents hastighed, i Animator-parametre uden scripts. Denne side viser alle typer af parameterstrømme med det tal, CCK gemmer for hver type, hvad de aflæser, og hvilket interval værdien ligger i, efterfulgt af de mulige operationer på værdien. Komponentens egen side beskriver felterne, betingelserne for opdatering og de øvrige komponenter, hver kategori kræver.

## Parameterstrømme på en avatar [#streams-on-an-avatar]

En Parameter Stream på en avatar kører kun på din egen kopi. Spillet fjerner komponenten, når det indlæser andre spilleres kopier. På en avatar tilbyder Inspector to mål.

| Output | Skriver til | Ændringen er synlig for andre spillere |
| --- | --- | --- |
| Avatar Animator | En parameter på avatarens egen `Animator` via samme skrivemetode som menuen Advanced Settings | Ja, når parameteren har en plads i synkroniseringslayoutet |
| Sub Animator | En parameter på en anden `Animator` i avataren, som sættes direkte | Nej |

Med Avatar Animator som mål følger parameterstrømmen [reglerne for ændring af parametre](/avatars/parameter-setters/). Den springer kerneparametre over og konverterer værdien til parameterens type. Værdien når kun frem til andre spillere, hvis parameteren har en plads i synkroniseringslayoutet ([Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/)). Indled parameternavnet med `#`, hvis værdien kun skal gælde på din egen skærm, f.eks. for et ikon, der viser, at din mikrofon er slået fra, og som kun du behøver at se.

Da parameterstrømmen kun kører på din klient, aflæser alle typer, der læser »den lokale spiller«, værdier om dig, som bruger avataren. På en prop eller i en verden kører parameterstrømmen på hver klient med klientens egne værdier, medmindre en af komponentens opdateringsbetingelser forhindrer det. Local Ping på en prop viser derfor hver spiller sin egen ping.

De fleste typer opdateres pr. billede. Poster, der skriver til en CVR Variable Buffer, opdateres kun ved den langsomme opdatering, cirka to gange i sekundet.

## Tid [#time]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `0` | Time Seconds | Lokal tid i sekunder siden midnat, med millisekunder som decimaldel. |
| `10` | Time Seconds Utc | Samme værdi efter UTC. |

## Headset, vinduesfokus og zoom [#headset-focus-and-zoom]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `20` | Device Mode | `1` i VR, `0` i skrivebordstilstand. |
| `30` | Headset On Head | `1`, så længe headsettets nærhedssensor registrerer, at du har det på. |
| `31` | Game Focused | `1`, så længe spilvinduet har fokus. |
| `40` | Zoom Factor | Den aktuelle zoom i skrivebordstilstand. Værdien er `0` uden zoom og stiger gradvist til `0.5` ved standardzoom. Når du scroller, mens du zoomer, ændres værdien mellem `0` og `0.9`. |
| `50` | Zoom Factor Curve | Samme værdi som Zoom Factor. |
| `130` | Time Since Headset Removed | Sekunder siden du tog headsettet af, `0`, mens du har det på. |
| `131` | Time Since Game Unfocused | Sekunder siden spilvinduet mistede fokus, `0`, mens det har fokus. |
| `132` | Time Since AFK | Sekunder siden du gik AFK, `0`, når du ikke er AFK. |

## Øjne og læbesynkronisering [#eyes-and-lip-sync]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Blikretningen for avatarens venstre øje, indad og udad (X) samt nedad og opad (Y), fra `-1` til `1` i forhold til øjets vinkelgrænser. |
| `80`, `90` | Eye Movement Right X, Right Y | Samme værdier for højre øje. |
| `100`, `110` | Eye Blinking Left, Right | Hvor lukket det pågældende øje er, fra `0` til `1`. |
| `120` | Viseme Level | Lydstyrken ved læbesynkronisering, samme værdi som kerneparameteren `VisemeLoudness`. |

## Avatar og lokal spiller [#avatar-and-local-player]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Sekunder siden spillet sidst gav dig en krop. Det gælder, når avataren er færdig med at indlæse, men også reservefiguren, som spillet giver dig ved begyndelsen af hvert avatarskift, og din Lookalike, når du bruger den som forhåndsvisning. På din egen avatar begynder tællingen, når den pågældende avatar er indlæst. På en prop eller i en verden starter den forfra, så snart du begynder at skifte avatar, så en lille værdi er ingen garanti for, at din nye avatar er klar. |
| `150` | Local World Download Percentage | Fra `0` til `1`, mens spillet henter den verden, du er på vej ind i, ellers `0`. |
| `160` | Local FPS | Din billedfrekvens beregnet ud fra det seneste billedes varighed. |
| `170` | Local Ping | Din aktuelle ping til instansens spilserver, `0`, når du ikke har forbindelse. |
| `180` | Local Player Count | Antal spillere i instansen inklusive dig selv. |
| `190` | Local Time Since First World Join | Sekunder siden du kom ind i den første verden i denne session. |
| `200` | Local Time Since World Join | Sekunder siden du kom ind i den aktuelle verden. |
| `210` | Local Player Muted | `1`, mens din mikrofon er slået fra, og mens tekst til tale forbereder eller afspiller din besked. |
| `220` | Local Player Hud Enabled | `1`, så længe HUD vises. |
| `230` | Local Player Nameplates Enabled | `1`, så længe andre spilleres navneskilte vises. |
| `240` | Local Player Height | Værdien af din indstilling Player Height i meter divideret med `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | En talværdi for controlleren i den pågældende hånd. Se listen på komponentens side. |
| `260` | Local Player Full Body Enabled | `1`, så længe helkropssporing er aktiv. |
| `265` | Local Player Eye Tracking | `1`, så længe spillet modtager data fra din øjensporing. |
| `266` | Local Player Mouth Tracking | `1`, så længe spillet modtager data fra din mundsporing. |
| `400` | Avatar Height | Højden på avatarens synsposition (øjenhøjde) i meter, med skalering medregnet. |
| `401` | Avatar Upright | Din aktuelle synshøjde divideret med synshøjden i stående stilling, fra `0` til `1`. Værdien falder, når du sætter dig på hug, lægger dig ned eller læner dig. |

## Hænder og input [#hands-and-input]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Hvor langt aftrækkeren er trykket ind, fra `0` til `1`. Værdien for venstre hånd er altid `0` i skrivebordstilstand. |
| `290`, `300` | Grip Left Value, Grip Right Value | Hvor langt grebsknappen er trykket ind, fra `0` til `1`. Værdien for venstre hånd er altid `0` i skrivebordstilstand. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1`, så længe hånden holder et objekt. I skrivebordstilstand følger højre hånd det ene objekt, du holder, mens værdien for venstre hånd forbliver `0`. |
| `1000` til `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Dit input til køretøjet. |
| `1100`, `1101` | Input Movement X, Y | Dit input til bevægelse sidelæns (X) og fremad (Y). |
| `1110`, `1111` | Input Look X, Y | Dit ubehandlede input til blikretningen. |
| `1120` | Input Jump | `1`, så længe hoppeknappen holdes nede. |
| `1150`, `1151` | Input Gesture Left, Right | Den pågældende hånds gestus, samme værdi som `GestureLeft` og `GestureRight` (se [Håndgestusser](/avatars/hand-gestures/)). |

## Transform [#transform]

Disse typer aflæser transformen på det GameObject, som komponenten Parameter Stream sidder på.

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `500` til `502` | Transform Global Position X, Y, Z | Position i verdenskoordinater. |
| `510` til `512` | Transform Global Rotation X, Y, Z | Euler-vinkler i verdenskoordinater, fra `0` til `360`. |
| `513` til `515` | Transform Global Scale X, Y, Z | Tilnærmet skalering i verdensrummet (lossy scale). |
| `520` til `522` | Transform Local Position X, Y, Z | Lokal position. |
| `530` til `532` | Transform Local Rotation X, Y, Z | Lokale Euler-vinkler, fra `0` til `360`. |
| `533` til `535` | Transform Local Scale X, Y, Z | Lokal skalering. |

## Væskevolumener [#fluid-volumes]

På en avatar aflæser disse typer værdier for din egen spillerfigur. På en prop aflæser de komponenten [Physics Influencer](/cck/components/physics-influencer) på parameterstrømmens GameObject eller et overordnet objekt.

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1`, så længe du er nedsænket til skuldrene (avatar), eller så længe proppen befinder sig i en væske. |
| `601` | Fluid Volume Depth | Din eller proppens dybde i væsken. |
| `602` | Fluid Volume Time Since Entered | Sekunder siden du eller proppen kom ind i en væske. |
| `603` | Fluid Volume Time Since Exit | Sekunder siden du eller proppen forlod en væske. |

## Instans og menuer [#instance-and-menus]

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `1400` | Current Instance Type | Instansens adgangstype som talværdi. Se listen på komponentens side. |
| `1401` | Is Private Instance | `1` i en privat instans. |
| `1402` | Is Public Instance | `1`, når instansen ikke er privat. |
| `1403` | Is Group Instance | `1` i en gruppeinstans. |
| `3000` | Is Any Menu Open | `1`, så længe en af spillets menuer er åben. |
| `3001` | Is Main Menu Open | `1`, så længe Main Menu er åben. |
| `3002` | Is Quick Menu Open | `1`, så længe Quick Menu er åben. |
| `10000` | ChatBox Is Typing | `1`, så længe indikatoren for, at du skriver, vises. |

## Fysik, køretøjer, kamp og navigation [#physics-vehicles-combat-and-navigation]

Hver af disse typer læser fra en komponent på parameterstrømmens GameObject eller et overordnet objekt. Værdien forbliver `0`, hvis komponenten mangler.

| ID | Navn i Inspector | Læser fra | Værdi |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Fart i meter pr. sekund. |
| `1601` til `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Hastighed i verdenskoordinater. |
| `1604` til `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Hastighed i komponentens lokale koordinatsystem. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Størrelsen af hastighedsændringen pr. sekund. |
| `1611` til `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Acceleration i verdenskoordinater. |
| `1614` til `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Acceleration i lokale koordinater. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Hastighed i fremadgående retning. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Hastighedsfaktor. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1`, så længe mindst ét hjul rører underlaget. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1`, så længe dette hjul rører underlaget. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Hjulets omdrejninger pr. minut. |
| `1800` til `1802` | Current Health, Current Armor, Current Shield | På en avatar læses verdenens [Combat System](/cck/components/combat-system). På en prop læses en [Object Health](/cck/components/object-health) | Det aktuelle antal point. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Fart. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Resterende afstand langs ruten. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1`, så længe agenten har en rute. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1`, så længe agenten er på en forbindelse uden for NavMesh. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Typen af den aktuelle forbindelse, når en forbindelse er aktiv. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1`, så længe den pågældende fod rører underlaget. |

## Ejer, seedværdier og spillerfarver [#owner-seeds-and-player-colours]

Disse typer virker på avatarer og props og har altid værdien `0` i en verden. Ejeren er spilleren, der bruger avataren eller spawnede proppen.

| ID | Navn i Inspector | Værdi |
|----|----------------|-------|
| `90000` | Seed Owner | CRC32 beregnet ud fra ejerens bruger-id, samme tal på hver klient. |
| `90001` | Seed Instance | CRC32 beregnet ud fra proppens instans-id. Kun for props. |
| `90010` | Is Owner | `1` på props, du selv har spawnet, `0` på andre spilleres props. På en avatar er værdien altid `1`, fordi parameterstrømmen kun kører på kopien hos den spiller, der bruger avataren. |
| `90100` til `90102` | Owner Primary Color R, G, B | Ejerens primære spillerfarve, fra `0` til `1` pr. kanal. |
| `90103` til `90105` | Owner Secondary Color R, G, B | Ejerens sekundære farve. |
| `90106` til `90108` | Owner Emission Color R, G, B | Ejerens farve til lysudsendelse. Kilden bruger primærfarven, hvis ejeren har valgt den til lysudsendelse, og ellers sekundærfarven. |

En CRC32 er et heltal på op til cirka 4,3 milliarder. En float kan kun repræsentere heltal nøjagtigt op til cirka 16,7 millioner, og halvdelen af alle CRC32-værdier er for store til en Int-parameter. Brug derfor seedværdierne med operationen `Mod` nedenfor, som regner med heltallet. Seed Owner med `Mod` og en statisk værdi på `4` giver hver spiller en stabil værdi fra `0` til `3`. Hvis ejeren ikke er i instansen, leverer farvekilderne ChilloutVRs standardfarver.

## Operationer på kildeværdien [#application-modes]

Hver post kombinerer værdien fra parameterstrømmen med en konstant (Static Value) eller med målets aktuelle værdi, inden posten skriver resultatet.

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
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`, når `value` henholdsvis er mindre end, højst lig med, lig med, mindst lig med eller større end `static`, ellers `0` |
| `141` | Mod | `value % static`, hvor den absolutte værdi af `static` anvendes, dog mindst `0.0001`. For Seed Owner og Seed Instance beregnes resten ved heltalsdivision med den absolutte værdi af `static`, hvor decimalerne fjernes, og værdien er mindst `1`. |
| `151` | Pow | `value` opløftet i `static` |

CCK viser kun feltet Static Value for operationer, hvis id ender på `1`. De fire operationer med `Current` læser målets aktuelle værdi ved hver opdatering. For Avatar Animator er det avatarens parameterværdi (en bool som `1` eller `0`), for en `Animator` er det float-værdien af den navngivne parameter, for en variabelbuffer er det bufferens værdi, og for en brugerdefineret float-værdi er det den synkroniserede værdi. Før build 27541677 (2026-12-20) læste mål af typen `Animator` altid `0` her, og SubtractWithCurrent læste `0` for alle mål.
