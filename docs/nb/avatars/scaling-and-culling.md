---
title: "Skalering og skjuling"
description: "Størrelsen på avataren: universell skalering (intervall, generiske avatarer, eldre skalering, OSC), skjuling, Lookalikes og utlasting av andres avatarer."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "ae7e3ab24015"
---

Spilleren kan endre størrelsen på alle avatarer i spillet, uavhengig av om skaperen har laget en skaleringsmeny. Klienten til den som ser avataren, kan skjule den, vise en Lookalike i stedet eller motta færre nettverksdata når det ikke er behov for dem. Her beskrives begge funksjonene, fordi de avgjør hvordan avatarens rotskala, Animator-komponent og ansikt oppfører seg hos andre spillere.

## Universell skalering [#universal-scaling]

Med universell skalering kan spilleren som bruker avataren, velge høyden i meter målt til øynene. Når avataren er lastet opp og spillet laster den inn, bruker spillet Y-verdien i feltet View Position på [CVR Avatar](/cck/components/cvr-avatar) som avatarens opprinnelige øyehøyde. Den danner grunnlaget for all skalering.

### Høydeintervall [#range]

Kilden til forespørselen avgjør hvilket høydeintervall som er tilgjengelig.

| Kilde | Intervall | Bruk |
|--------|-------|---------|
| Spilleren | `0.2` m til `5` m | Glidebryteren Avatar Height i Main Menu (den starter på `0.25` m), tilbakestillingsknappen for glidebryteren, skaleringsbevegelsen og knappen Copy Height på en spillers side |
| OSC | `0.01` m til `10000` m | `/avatar/eyeheight`, se [OSC](/avatars/osc/) |

I gjeldende spillbuild kan verdener ikke begrense skaleringen. Spillet har støtte for et eget høydeintervall i verdenen og en innstilling for å slå av manuell skalering, med verdiene tilgjengelig via OSC som `/avatar/eyeheightmin`, `/avatar/eyeheightmax` og `/avatar/eyeheightscalingallowed`. CCK, Lua og WASM har ingen funksjoner som setter dem, så verdiene er alltid `0.2`, `5` og `true`. Skript kan lese høyden, men ikke sette den. Bruk `Avatar` `GetHeight` i Lua, eller metodene `GetInitialHeight()` og `GetCurrentHeight()` på en `CVR.Player` i WASM, for eksempel `LocalPlayer.PlayerObject.GetCurrentHeight()` (se [CVR-bindinger](/wasm/api/cvr-bindings)).

For å skalere avataren med håndbevegelser i VR holder du inne grepet på begge håndkontrollerne (knytter hendene) og fører hendene sammen eller fra hverandre. Når Invert Scale Gesture er av, blir du høyere når du fører hendene sammen, og mindre når du fører dem fra hverandre. Verktøytipset i menyen beskriver det motsatt. Hvis Avatar Scale Gesture er satt til Grip + Trigger, må du også holde inne begge avtrekkerne. Mens du holder inne knappene, viser spillet høyden mellom hendene og lar verdien feste seg til avatarens opprinnelige høyde når du passerer den.

### Beregning av skala [#how-the-scale-is-applied]

På klienten din setter spillet skalaen på avatarens rotobjekt for hvert bilde. For alle tre akser bruker det Y-verdien fra rotskalaen ved opplasting, multiplisert med forholdet mellom valgt høyde og opprinnelig øyehøyde. Siden spillet bare bruker Y-verdien, får et rotobjekt med ulik skala langs aksene lik skala langs alle aksene mens universell skalering er aktiv. Etter en skalaendring justerer spillet størrelsen på figurens collider (aldri under `0.05`), spilleområdet, det bærbare kameraet, menyene og strålene fra håndkontrollerne.

Andre spillere mottar øyehøyden din. Klientene deres bruker samme beregning på sin kopi av avataren, med utgangspunkt i kopiens øyehøyde og rotskala. De justerer også spillerkapselen din til en høyde på minst `0.5` m og en radius på `height / 6` (minst `0.05` m).

Dette gjelder også generiske avatarer. Klientene til andre spillere skalerer rotobjektet på en generisk avatar ut fra øyehøyden din og høyden i avatarens View Position, forutsatt at sistnevnte er større enn null. Posering med nettverks-IK krever fortsatt en humanoidrigg. Hvis spillet ikke får satt opp IK for avataren på klienten din (i praksis når avatarens `Animator` mangler en Avatar av typen Humanoid), sender klienten avataren som generisk til andre spillere. Kopien deres får da ingen nettverks-IK. I situasjoner der klientene ellers ville vist en humanoid Lookalike eller reservefiguren, viser de i stedet spillets generiske erstatningsmodell (se [Lookalikes](/avatars/lookalikes)).

Disse spillerinnstillingene ligger under Settings > Interactions > Avatar Scaling.

| Innstilling (nøkkel) | Standardverdi | Betydning |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | på | Lar avatarens egen skaleringsanimasjon overta, se nedenfor. |
| Persistent Height (`AvatarScalingPersistHeight`) | av | Beholder den valgte høyden når du bytter avatar og starter spillet på nytt. Når innstillingen er av, starter hver avatar med sin egen øyehøyde. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | av | Snur retningen på skaleringsbevegelsen slik at du blir høyere når du fører hendene fra hverandre. |
| Smooth Scaling (`AvatarScalingSmooth`) | av | Gir en gradvis overgang til den nye høyden. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip eller Grip + Trigger. |

Spillet lagrer den sist valgte høyden som `AvatarHeight` (`0` når ingen høyde er lagret).

### Eldre skaleringsanimasjoner [#legacy-scaling-animations]

Eldre avatarer endrer egen størrelse ved hjelp av et vekslevalg eller en glidebryter i menyen som animerer rotskalaen. Spillet kan oppdage slike animasjoner for å unngå at den universelle skaleringen konkurrerer med dem. Når Detect Legacy Scaling er på, går spillet over til eldre skaleringsmodus hvis rotskalaen endres til en verdi spillet ikke har skrevet, og det har gått mer enn ett sekund siden siste universelle skalaendring. Spillet slutter da å overstyre rotskalaen, lar animasjonen virke og tilpasser den lagrede høyden til den. Andre spillere mottar denne høyden og ser dermed også størrelsen som animasjonen angir.

Neste gang du bruker glidebryteren, skaleringsbevegelsen eller OSC, overtar universell skalering og overstyrer animasjonen igjen. Når Detect Legacy Scaling er av, beholder spillet styringen over rotskalaen hele tiden, og animasjoner av den får ingen virkning. Gjenkjenningen er også sperret det første sekundet etter at avataren er lastet inn. Spillet overstyrer derfor skalaen hvis en standardtilstand i Animator setter den.

### OSC-adresser [#osc-endpoints]

Skaleringen er tilgjengelig via OSC, og OSCQuery viser også de skrivebeskyttede verdiene. Se [OSC](/avatars/osc/) for de øvrige OSC-funksjonene.

| Adresse | Retning | Type | Betydning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | inn og ut | flyttall | Gjeldende øyehøyde i meter. Send ett flyttall for å sette høyden. Spillet sender verdien ved hver høydeendring og etter avatarbytte. |
| `/avatar/eyeheightmin` | ut | flyttall | Minste høyde spilleren kan velge. |
| `/avatar/eyeheightmax` | ut | flyttall | Største høyde spilleren kan velge. |
| `/avatar/eyeheightscalingallowed` | ut | boolsk verdi | Angir om manuell skalering er tillatt. Alltid `true` i gjeldende spillbuild, se [Høydeintervall](#range). |

### Oppsett av avataren [#what-to-do-as-a-creator]

1. Plasser View Position på [CVR Avatar](/cck/components/cvr-avatar) i øyehøyde. All skalering tar utgangspunkt i denne høyden, så et for høyt synspunkt gjør avataren for liten uansett hvilken høyde spilleren velger. Dette har også betydning for generiske avatarer, som andre spilleres klienter bare skalerer hvis høyden i View Position er større enn null.
2. Fjern vekslevalg og glidebrytere som animerer rotskalaen for å endre størrelsen. Universell skalering dekker behovet for alle spillere, og spillere som har slått av Detect Legacy Scaling, vil aldri se animasjonen.
3. Animer et underordnet objekt hvis du trenger en størrelseseffekt på en del av avataren. Spillet overstyrer bare skalaen på rotobjektet. Gjør det samme for posisjon og rotasjon. Etter at `Animator` har kjørt, gjenoppretter spillet rotobjektets lokale posisjon og rotasjon både på din og på andre spilleres klienter (se [Overstyringsplasser og lag](/avatars/override-slots-and-layers)). En animasjon kan dermed bare flytte et underordnet objekt, for eksempel armaturen.

For å teste skaleringen kan du justere glidebryteren Avatar Height mens du ser deg selv i et speil, og deretter sjekke fra en annen klient at avataren har samme størrelse der.

## Skjuling av andre spilleres avatarer [#remote-avatar-culling]

Hver klient avgjør for hver annen spiller om den skal vise avataren og hvor mye nettverksdata den skal be om.

### Kameraer i synsfeltberegningen [#cameras-that-count]

Spillet tar utgangspunkt i ditt eget synsfelt, og når det bærbare kameraet og dets banemodus er i bruk, teller synsfeltene deres også. Spillere som kameraet filmer, regnes derfor som synlige selv om du ser en annen vei. Ingen andre kameraer teller, heller ikke speil eller kameraer i verdener og propper. Når Cull Avatars by View er på, er en spiller utenfor synsfeltet ditt (se nedenfor) også skjult i speil og på skjermer som viser bildet fra et kamera i verdenen.

Spilleren regnes som synlig hvis spillerens rotobjekt er innenfor `3` m fra et av disse kameraene, eller ligger i en vinkel på mindre enn omtrent 101 grader fra kameraets framoverretning (skalarprodukt på minst `-0.2`). Beregningen bruker en vid kjegle uavhengig av kameraets faktiske synsvolum. Alle avstander nedenfor måles til nærmeste kamera som teller.

### Kriterier for skjuling [#why-an-avatar-gets-culled]

Hvert av kriteriene nedenfor styres av en innstilling hos den som ser avataren, under Settings > Content Filters > Avatar Distance Disabling. Når alle tre er av, skjuler spillet ingen avatarer etter disse kriteriene. Avstandsbasert skjuling er imidlertid på som standard. En ny eller tilbakestilt innstillingsfil har Disable Avatars at Distance på med en avstand på `25` m, og Filter Friends på. Spillet lagrer alle innstillingsverdier, også standardverdiene. Spillere som hadde en innstillingsfil før 2026.6.0, beholder derfor verdiene de hadde lagret. De som aldri har endret disse innstillingene, beholder de gamle standardverdiene, med avstandsbasert skjuling av, avstand på `10` m og unntak for venner. Tabellen viser standardverdiene i gjeldende spillbuild.

| Kriterium | Innstilling (nøkkel) | Standardverdi | Regel |
|--------|---------------|---------|------|
| Avstand | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), med avstanden i Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` til `50` m) | på, `25` m | Spillet skjuler avataren utenfor avstandsgrensen og viser den igjen når den kommer `0.5` m innenfor grensen. |
| Synsfelt | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | av | Avataren er skjult så lenge den er utenfor synsfeltet. |
| Rangering | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), med antallet i Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` til `50`) | av, `10` | Spillet viser bare de nærmeste avatarene opp til antallsgrensen. Avatarer som allerede vises, får et avstandsfortrinn på `1.5` m for å hindre at de stadig forsvinner og dukker opp igjen ved grensen. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) er på som standard, så spillet skjuler avatarene til venner etter avstand og rangering på samme måte som for andre spillere. Den som slår av innstillingen, unntar venner fra begge kriteriene, og vennene teller da heller ikke med i antallsgrensen. Den gamle innstillingen for å vise en plassholderavatar på avstand er fjernet. Spillet viser i stedet avatarens Lookalike når avataren er skjult.

Spillet håndterer skjuling av navneskilt separat. Navneskiltet vises så lenge spilleren er i synsfeltet og innenfor `25` m.

### Skjuling og ny visning av avataren [#what-happens-when-an-avatar-is-culled]

Når spillet skjuler en avatar på grunn av avstand eller rangering, viser klienten til den som ser avataren, spillerens [Lookalike](/avatars/lookalikes) eller reservefiguren i stedet og poserer den ved hjelp av nettverks-IK. Dette gjelder så lenge spilleren er i synsfeltet eller Cull Avatars by View er av. Hvis Cull Avatars by View skjuler spilleren, vises heller ingen erstatningsfigur.

1. I bildet der avataren skjules, setter spillet kjerneparameteren `IsAnimatorEnabled` til `false`. Animator evaluerer én gang til med denne verdien. Bruk parameteren til å sette avataren i en tilstand som egner seg til å fryse animasjonen (se [Animator-parametere](/avatars/animator-parameters)).
2. I neste bilde deaktiverer spillet avatarens øverste GameObject og viser Lookaliken i stedet. Animator beholder tilstanden mens komponenten er deaktivert.
3. Så lenge avataren er skjult, slutter klienten å oppdatere kjerneparameterne med spillerens bevegelsesdata og mottar heller ikke spillerens verdier fra [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Når avataren vises igjen, skjer det på slutten av bildet etter at spillet har skrevet posituren fra nettverket for det aktuelle bildet til avataren. Lookaliken forsvinner samtidig. Spillet aktiverer rotobjektet igjen, setter `IsAnimatorEnabled` tilbake til `true`, tar i bruk de nyeste verdiene fra Advanced Avatar Settings, skriver alle kjerneverdiene på nytt og tvinger `CancelEmote` på i ett bilde.

Når rotobjektet er inaktivt, stanser alt på avataren som krever et aktivt GameObject. Det gjelder Animator, Dynamic Bones og Magica Cloth (se [Dynamikk](/avatars/dynamics)), constraints i Unity, partikler, lydkilder, lys, Lua-skript, oppdateringer av Custom Render Texture og andre funksjoner med samme krav. Det som fortsetter å fungere, ligger utenfor avataren. Det omfatter spillerens stemme, kapselcollideren (som fortsatt tilpasses spillerens høyde), navneskiltet, rotposisjonen, Lookaliken som vises i avatarens sted, og nettverksdataene (se [Interessenivå for nettverks-IK](#network-ik-interest)).

Hvis en avatar er skjult på grunn av avstand eller rangering lenger enn tiden angitt i Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, standard `60`, `0` beholder avatarene i minnet), fjerner spillet den helt fra minnet. Når avataren kommer innenfor grensen igjen, laster spillet den ned og bygger den på nytt. Skjuling på grunn av synsfeltet fører aldri til at avataren fjernes fra minnet. Lookaliken vises mens avataren er fjernet, og når spilleren kommer innenfor grensen igjen, viser navneskiltet statusene Queued, Downloading N% og Loading frem til avataren er tilbake. En avatar som lastes inn på nytt, starter fra begynnelsen med et nytt oppsett av komponentene. Så lenge spilleren er skjult etter ett av de tre kriteriene, venter spillet med å laste ned avataren. En spiller som kommer inn i instansen langt unna, vises derfor som en Lookalike frem til spilleren kommer innenfor grensen.

En synlig avatar fra en annen spiller fortsetter å animere selv om ingen av gjengivelseskomponentene er synlige på skjermen. Spillet setter `Animator` på alle avatarer, både din egen og kopiene av andre spilleres avatarer, til Always Animate. Dermed fortsetter tilstandsmaskinen å kjøre og Animator å oppdatere beina. Bare spillets egen skjuling etter avstand, synsfelt og rangering stanser animasjonen ved å deaktivere hele avataren.

Når Dehumanize Remote Avatars er på (i samme innstillingsseksjon, av som standard), fjerner klienten til den som ser avataren, humanoidriggen fra andre spilleres avatarer med høyst 256 lag og 1024 parametere mens den styrer dem med nettverks-IK. Når en spiller utfører en emote, gjenoppretter klienten riggen og beholder tilstanden til Animator. Menyen advarer om at avspillingen av en emote kan hakke og at pågående overganger kan bli tilbakestilt.

## Interessenivå for nettverks-IK [#network-ik-interest]

Uavhengig av skjulingen mottar hver klient mindre av sporingsdataene til en spiller jo lenger unna spilleren er fra kameraene som teller på klienten. Klienten mottar enda mindre data når avataren er skjult eller utenfor synsfeltet. Serveren fastsetter de nøyaktige avstandstrinnene.

Klienten ber bare om ansikts-, øye- og fingerdata for spillere i synsfeltet. Når interessenivået synker, faller først ansikts- og øyesporing bort, deretter fingerdata. På de laveste nivåene sendes lite annet enn rotdata, og frekvensen på kroppsoppdateringene begrenses. For en skjult spiller som vises som en Lookalike, mottar klienten fortsatt kroppsoppdateringer med normal frekvens for avstanden, men ingen ansikts-, øye- eller fingerdata. Bare skjulte spillere som ikke vises i det hele tatt (utenfor synsfeltet når Cull Avatars by View er på), får det reduserte interessenivået for skjulte avatarer.

Når interessenivået for en annen spillers avatar ikke lenger omfatter ansiktsdata, deaktiverer spillet leppesynkronisering og øyebevegelser på kopien. Visemer, blunking, øyebevegelser og verdier fra [OSC-ansiktssporing](/avatars/osc-face-tracking) oppdateres da ikke før spilleren igjen er nær og i synsfeltet. Ta hensyn til dette når du lager effekter som er avhengige av parametere for ansiktssporing. Andre spillere vil ikke se effektene bevege seg når avataren er langt unna eller bak dem.

## Relaterte emner [#related]

[Animator-parametere](/avatars/animator-parameters) lister opp `IsAnimatorEnabled` og de andre kjerneparameterne. [Lookalikes](/avatars/lookalikes) beskriver hva andre spillere ser i stedet for en skjult avatar, og [OSC](/avatars/osc) dekker de øvrige OSC-funksjonene. Du angir View Position på [CVR Avatar](/cck/components/cvr-avatar).
