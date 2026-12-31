---
title: "Parameterstrømmer"
description: "Alle strømtypene i CVR Parameter Stream med nummeret CCK lagrer for hver type, hva de leser og i hvilket verdiområde, operasjonene og hvordan en parameterstrøm fungerer på en avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "b1f0f46ba12b"
---

En [CVR Parameter Stream](/cck/components/cvr-parameter-stream)-komponent skriver løpende spilldata til Animator-parametere uten bruk av skript, for eksempel klokkeslett, mikrofonstatus, ping eller hastighet fra en Rigidbody-komponent. Her finner du alle strømtypene med nummeret CCK lagrer for hver type, hvilke data de leser, verdiområdet og til slutt operasjonene. Komponentsiden beskriver feltene, oppdateringsvilkårene og hvilke andre komponenter hver kategori trenger.

## Parameterstrømmer på avatarer [#streams-on-an-avatar]

En Parameter Stream på en avatar kjører bare på din egen avatarkopi. Spillet fjerner komponenten fra kopiene hos andre spillere ved innlasting. På en avatar har du to utganger å velge mellom i Inspector.

| Output | Mål for skriving | Synlig for andre spillere |
| --- | --- | --- |
| Avatar Animator | En parameter i avatarens egen `Animator`, med samme parameterhåndtering som Advanced Settings-menyen | Ja, hvis parameteren har en synkroniseringsplass |
| Sub Animator | En parameter i en annen `Animator` inne i avataren, satt direkte | Nei |

Avatar Animator følger [reglene for parametersettere](/avatars/parameter-setters/). Spillet ignorerer kjerneparametere, konverterer verdien til parameterens type og sender den bare til andre spillere hvis parameteren har en synkroniseringsplass ([Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/)). La parameternavnet begynne med `#` hvis verdien bare skal vises på din egen skjerm, for eksempel for et ikon for dempet mikrofon som bare du trenger å se.

Fordi parameterstrømmen bare kjører på din klient, leser alle strømtyper som henter data fra «den lokale spilleren», data fra deg som bruker avataren. På en prop eller i en verden kjører hver klient strømmen med sine egne verdier, med mindre et av komponentens oppdateringsvilkår hindrer det. Local Ping på en prop viser altså hver enkelt spiller sin egen ping.

De fleste strømtypene oppdateres for hvert bilde. Oppføringer som skriver til en CVR Variable Buffer-komponent, oppdateres bare ved den langsomme oppdateringen, omtrent to ganger i sekundet.

## Tid [#time]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `0` | Time Seconds | Lokalt klokkeslett i sekunder siden midnatt, med millisekunder i desimaldelen. |
| `10` | Time Seconds Utc | Det samme i UTC. |

## Hodesett, vindusfokus og zoom [#headset-focus-and-zoom]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `20` | Device Mode | `1` i VR, `0` i skrivebordsmodus. |
| `30` | Headset On Head | `1` så lenge nærhetssensoren viser at du har på hodesettet. |
| `31` | Game Focused | `1` så lenge spillvinduet har fokus. |
| `40` | Zoom Factor | Gjeldende zoom i skrivebordsmodus, fra `0` uten zoom med en gradvis overgang til `0.5` ved standardzoom. Med rullehjulet kan du justere verdien mellom `0` og `0.9` mens du zoomer. |
| `50` | Zoom Factor Curve | Samme verdi som Zoom Factor. |
| `130` | Time Since Headset Removed | Sekunder siden du tok av hodesettet, `0` mens det er på. |
| `131` | Time Since Game Unfocused | Sekunder siden spillvinduet mistet fokus, `0` mens det har fokus. |
| `132` | Time Since AFK | Sekunder siden du gikk AFK, `0` når du ikke er AFK. |

## Øyne og leppesynkronisering [#eyes-and-lip-sync]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Blikkretningen til avatarens venstre øye, innover og utover (X) og nedover og oppover (Y), fra `-1` til `1` relativt til øyets vinkelgrenser. |
| `80`, `90` | Eye Movement Right X, Right Y | Det samme for høyre øye. |
| `100`, `110` | Eye Blinking Left, Right | Hvor mye det aktuelle øyet er lukket, fra `0` til `1`. |
| `120` | Viseme Level | Lydstyrken for leppesynkronisering, samme verdi som kjerneparameteren `VisemeLoudness`. |

## Avatar og lokal spiller [#avatar-and-local-player]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Sekunder siden spillet sist ga deg en figur. Det kan være da avataren var ferdig lastet inn, da reservefiguren kom på plass ved begynnelsen av hvert avatarbytte, eller da du tok på en Lookalike for forhåndsvisning. På din egen avatar starter tellingen når avataren er lastet inn. På en prop eller i en verden starter tellingen på nytt så snart du begynner å bytte avatar, så en lav verdi betyr ikke nødvendigvis at den nye avataren er klar. |
| `150` | Local World Download Percentage | Fra `0` til `1` mens verdenen du er på vei inn i, lastes ned, ellers `0`. |
| `160` | Local FPS | Bildefrekvensen din, beregnet ut fra tiden for forrige bilde. |
| `170` | Local Ping | Din gjeldende ping til instansens spillserver, `0` når du ikke er tilkoblet. |
| `180` | Local Player Count | Antall spillere i instansen, inkludert deg selv. |
| `190` | Local Time Since First World Join | Sekunder siden du gikk inn i den første verdenen i denne økten. |
| `200` | Local Time Since World Join | Sekunder siden du gikk inn i den gjeldende verdenen. |
| `210` | Local Player Muted | `1` når mikrofonen er dempet, og mens tekst til tale klargjør eller spiller av meldingen din. |
| `220` | Local Player Hud Enabled | `1` mens HUD vises. |
| `230` | Local Player Nameplates Enabled | `1` mens andre spilleres navneskilt vises. |
| `240` | Local Player Height | Verdien i innstillingen Player Height i meter, delt på `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Et tall som angir kontrollertypen i den aktuelle hånden. Tallene er oppført på komponentsiden. |
| `260` | Local Player Full Body Enabled | `1` mens helkroppssporing er aktiv. |
| `265` | Local Player Eye Tracking | `1` mens spillet har øyesporingsdata for deg. |
| `266` | Local Player Mouth Tracking | `1` mens spillet har munnsporingsdata for deg. |
| `400` | Avatar Height | Høyden på avatarens synspunkt (øyehøyde) i meter, med skalering medregnet. |
| `401` | Avatar Upright | Gjeldende synshøyde delt på høyden når du står oppreist, fra `0` til `1`. Verdien synker når du setter deg på huk, legger deg ned eller lener deg. |

## Hender og inndata [#hands-and-input]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Utslag på avtrekkeren, fra `0` til `1`. Venstre har alltid verdien `0` i skrivebordsmodus. |
| `290`, `300` | Grip Left Value, Grip Right Value | Utslag på grepet, fra `0` til `1`. Venstre har alltid verdien `0` i skrivebordsmodus. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` mens den aktuelle hånden holder et objekt. I skrivebordsmodus følger verdien for høyre hånd det ene objektet du holder, mens verdien for venstre forblir `0`. |
| `1000` til `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Inndata fra kjøretøykontrollene. |
| `1100`, `1101` | Input Movement X, Y | Inndata for bevegelse, sidelengs (X) og fremover (Y). |
| `1110`, `1111` | Input Look X, Y | Råverdier fra kontrollene for blikkretning. |
| `1120` | Input Jump | `1` mens du holder inne hoppeknappen. |
| `1150`, `1151` | Input Gesture Left, Right | Håndbevegelsen for den aktuelle hånden, med samme verdi som `GestureLeft` og `GestureRight` (se [Håndbevegelser](/avatars/hand-gestures/)). |

## Transform [#transform]

Disse strømtypene leser fra Transform-komponenten på objektet der Parameter Stream sitter.

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `500` til `502` | Transform Global Position X, Y, Z | Posisjon i verdenskoordinater. |
| `510` til `512` | Transform Global Rotation X, Y, Z | Euler-vinkler i verdenskoordinater, fra `0` til `360`. |
| `513` til `515` | Transform Global Scale X, Y, Z | Skalering i verdenskoordinater (tilnærmet). |
| `520` til `522` | Transform Local Position X, Y, Z | Lokal posisjon. |
| `530` til `532` | Transform Local Rotation X, Y, Z | Lokale Euler-vinkler, fra `0` til `360`. |
| `533` til `535` | Transform Local Scale X, Y, Z | Lokal skalering. |

## Væskevolumer [#fluid-volumes]

På en avatar leser disse strømtypene data om deg som spiller. På en prop leser de fra [Physics Influencer](/cck/components/physics-influencer) på samme GameObject som parameterstrømmen eller på et overordnet objekt.

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` når du befinner deg i væske opp til skuldrene (avatar), eller når proppen befinner seg i væske. |
| `601` | Fluid Volume Depth | Hvor dypt du eller proppen er nedsenket i væsken. |
| `602` | Fluid Volume Time Since Entered | Sekunder siden innpassering i en væske. |
| `603` | Fluid Volume Time Since Exit | Sekunder siden utpassering fra en væske. |

## Instans og menyer [#instance-and-menus]

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `1400` | Current Instance Type | Instansens tilgangsnivå som tall. Tallene er oppført på komponentsiden. |
| `1401` | Is Private Instance | `1` i en privat instans. |
| `1402` | Is Public Instance | `1` når instansen ikke er privat. |
| `1403` | Is Group Instance | `1` i en gruppeinstans. |
| `3000` | Is Any Menu Open | `1` mens en av spillmenyene er åpen. |
| `3001` | Is Main Menu Open | `1` mens Main Menu er åpen. |
| `3002` | Is Quick Menu Open | `1` mens Quick Menu er åpen. |
| `10000` | ChatBox Is Typing | `1` mens skriveindikatoren din vises. |

## Fysikk, kjøretøy, kamp og navigasjon [#physics-vehicles-combat-and-navigation]

Hver av disse strømtypene leser fra en komponent på samme GameObject som parameterstrømmen eller på et overordnet objekt. Uten komponenten forblir verdien `0`.

| ID | Navn i Inspector | Datakilde | Verdi |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Fart i meter per sekund. |
| `1601` til `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Hastighet i verdenskoordinater. |
| `1604` til `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Hastighet i Rigidbody-komponentens lokale koordinater. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Størrelsen på hastighetsendringen per sekund. |
| `1611` til `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Akselerasjon i verdenskoordinater. |
| `1614` til `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Akselerasjon i lokale koordinater. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Fart forover. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Fartsfaktor. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1` når minst ett hjul har bakkekontakt. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` når dette hjulet har bakkekontakt. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Omdreininger per minutt for dette hjulet. |
| `1800` til `1802` | Current Health, Current Armor, Current Shield | Verdenens [Combat System](/cck/components/combat-system) for en avatar, en [Object Health](/cck/components/object-health)-komponent for en prop | Den gjeldende mengden. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Fart. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Gjenstående avstand langs ruten. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` mens agenten har en rute. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` mens agenten befinner seg på en forbindelse utenfor NavMesh. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Typen til den gjeldende forbindelsen mens den er aktiv. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` når den aktuelle foten har bakkekontakt. |

## Eier, frøverdier og spillerfarger [#owner-seeds-and-player-colours]

Disse strømtypene fungerer på avatarer og propper, og beholder verdien `0` i en verden. Eieren er spilleren som bruker avataren eller som satte ut proppen.

| ID | Navn i Inspector | Verdi |
|----|----------------|-------|
| `90000` | Seed Owner | En CRC32-verdi beregnet fra eierens bruker-ID, samme tall på alle klienter. |
| `90001` | Seed Instance | En CRC32-verdi beregnet fra proppens instans-ID. Bare for propper. |
| `90010` | Is Owner | `1` på propper du selv har satt ut, `0` på andre spilleres propper. På en avatar er verdien alltid `1` fordi strømmen bare kjører på avatarkopien hos spilleren som bruker den. |
| `90100` til `90102` | Owner Primary Color R, G, B | Eierens primære spillerfarge, fra `0` til `1` per kanal. |
| `90103` til `90105` | Owner Secondary Color R, G, B | Eierens sekundære farge. |
| `90106` til `90108` | Owner Emission Color R, G, B | Eierens glødefarge, den primære fargen hvis eieren har valgt å bruke den som glødefarge, ellers den sekundære fargen. |

En CRC32-verdi er et heltall på opptil omtrent 4,3 milliarder. Et flyttall kan bare representere heltall nøyaktig opp til omtrent 16,7 millioner, og halvparten av alle CRC32-verdier er for store for en Int-parameter. Bruk derfor frøverdiene med operasjonen `Mod` nedenfor, som regner med heltall. Seed Owner med `Mod` og en fast verdi på `4` gir hver spiller en stabil verdi fra `0` til `3`. For en eier som ikke er i instansen, leser strømmen standardfargene i ChilloutVR.

## Operasjoner [#application-modes]

Hver oppføring kombinerer strømverdien med en konstant (Static Value) eller med målets gjeldende verdi før resultatet skrives.

| ID | Operasjon | Resultat |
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
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` når `value` er henholdsvis mindre enn, mindre enn eller lik, lik, større enn eller lik, eller større enn `static`, ellers `0` |
| `141` | Mod | `value % static`, med absoluttverdien av `static` og en minsteverdi på `0.0001`. For Seed Owner og Seed Instance beregnes resten ved heltallsdivisjon med absoluttverdien av `static`, der desimaldelen fjernes og minsteverdien er `1`. |
| `151` | Pow | `value` opphøyd i `static` |

CCK viser feltet Static Value bare for operasjonene der ID-en ender på `1`. De fire `Current`-operasjonene leser målets gjeldende verdi ved hver oppdatering. For Avatar Animator leser de parameteren på avataren din (en boolsk verdi som `1` eller `0`), for en `Animator` flyttallsverdien til den navngitte parameteren, for Variable Buffer verdien i bufferen og for et egendefinert flyttall den synkroniserte verdien. Før build 27541677 (2026-12-20) ga mål av typen `Animator` alltid `0` ved denne lesingen, og SubtractWithCurrent leste `0` for alle mål.
