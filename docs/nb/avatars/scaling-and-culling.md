---
title: "Skalering og skjuling"
description: "Universell avatarskalering i gjeldende spillbuild, med høydegrenser, skalering, eldre skaleringsanimasjoner og OSC-adresser, samt skjuling av andre spilleres avatarer og begrensning av nettverksdata."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Du kan endre størrelsen på alle avatarer i spillet, også når avatarskaperen ikke har lagt inn en skaleringsmeny. Hver klient kan skjule andre spilleres avatarer eller be om mindre nettverksdata. Disse funksjonene avgjør hvordan skalaen på avatarens rot, Animator og ansikt oppfører seg hos andre spillere.

## Universell skalering [#universal-scaling]

Med universell skalering kan spilleren som bruker avataren, velge øyehøyden i meter. Ved innlasting leser spillet Y-verdien fra View Position i [CVR Avatar](/cck/components/cvr-avatar) som avatarens opprinnelige øyehøyde, og bruker den som grunnlag for all skalering. Skaleringslogikken ligger i `ABI_RC.Systems.AvatarScaling.UniversalScaling` og `ABI_RC.Core.Player.PlayerSetup` i `Assembly-CSharp.dll`.

### Høydeintervall [#range]

Det tillatte høydeintervallet avhenger av hvor forespørselen kommer fra.

| Kilde | Intervall | Bruk |
|--------|-------|---------|
| Spiller | `0.2` m til `5` m, eller et smalere intervall angitt av en verdensregel | Glidebryteren Avatar Scale, skaleringsbevegelsen, handlingen for å tilbakestille høyden og knappen Copy Height på en spillers side |
| Ekstern | `0.01` m til `10000` m, eller verdensintervallet hvis det er angitt | OSC-adressen `/avatar/eyeheight` og modifikasjoner |
| Verden | `0.01` m til `10000` m | Verdensregler |

En verdensregel kan slå av manuell skalering eller snevre inn spillerens intervall. Begge grensene holdes mellom `0.2` og `5` m. Spillet fjerner reglene når du forlater verdenen. Hvis verdenen satte høyden din, går du tilbake til høyden du selv valgte. I gjeldende spillbuild kan bare modifikasjoner sette disse reglene. CCK, Lua og WASM har ingen slik funksjon. Spillet ignorerer forespørsler fra spilleren og OSC mens manuell skalering er slått av. Skript kan lese høyden (Lua `Avatar` `GetHeight`, WASM `GetInitialHeight` og `GetCurrentHeight`, se [CVR-bindinger](/wasm/api/cvr-bindings)), men kan ikke sette den.

### Beregning av skala [#how-the-scale-is-applied]

På klienten din skriver spillet `localScale` på avatarens rot for hvert bilde.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` er skalaen på rotobjektet ved opplasting. Spillet bruker bare Y-verdien, så en rot med ulik skala langs aksene får lik skala langs alle aksene mens universell skalering er aktiv. Etter en skalaendring justerer spillet størrelsen på figurens collider (aldri under `0.05`), VR-spilleområdet, det bærbare kameraet, menyene og strålene fra håndkontrollerne.

Øyehøyden følger med rotdataene over nettverket. De andre klientene skalerer sin kopi av avataren på samme måte, med utgangspunkt i øyehøyden og rotskalaen til sin kopi. De justerer spillerkapselen til en høyde på minst `0.5` m og en radius på `height / 6` (minst `0.05` m). Bare Humanoid-avatarer skaleres på andre klienter, fordi skaleringen følger IK-riggen over nettverket.

| Innstillingsnøkkel | Standardverdi | Betydning |
|-------------|---------|---------|
| `AvatarHeight` | `0` (ingen lagret høyde) | Sist valgte høyde i meter. |
| `AvatarScalingPersistHeight` | `false` | Beholder høyden når du bytter avatar. Når innstillingen er av, starter hver avatar med sin egen øyehøyde. |
| `AvatarScalingSmooth` | `false` | Jevner ut overgangen til den nye høyden, slik at endringen ikke skjer momentant. |
| `GestureAvatarScale` | `2` | Skaleringsbevegelse i VR. `0` er av, `1` bruker grepet, og `2` bruker grepet og avtrekkeren. |
| `GestureAvatarScaleInvert` | `false` | Bytter om på håndbevegelsene for å øke og redusere størrelsen. |
| `ControlScalingDetectLegacy` | `true` | Gjenkjenner skaleringsanimasjoner, se nedenfor. |

### Eldre skaleringsanimasjoner [#legacy-scaling-animations]

Eldre avatarer kan skalere seg selv ved å animere rotens `localScale` fra et vekslevalg eller en glidebryter i menyen. Spillet kan oppdage dette for å unngå at animasjonen og universell skalering overstyrer hverandre. Når gjenkjenning er på, går spillet over til eldre modus hvis rotskalaen får en verdi spillet ikke har skrevet, og det har gått mer enn ett sekund siden forrige universelle skalaendring. Da slutter spillet å overstyre rotskalaen og setter den lagrede høyden til verdien fra animasjonen (`initialEyeHeight * animatedScale.y / InitialScale.y`). Spillet synkroniserer denne høyden, slik at andre spillere også ser den animerte størrelsen.

Neste gang du bruker glidebryteren, skaleringsbevegelsen eller OSC, overtar universell skalering igjen og overstyrer animasjonen. Når gjenkjenning av eldre animasjoner er av, overstyrer spillet alltid animert rotskala. Det første sekundet etter innlasting er gjenkjenningen også sperret, så spillet overstyrer en standardtilstand som setter rotskalaen.

### OSC-adresser [#osc-endpoints]

OSC-avatarmodulen gir tilgang til skaleringen. OSCQuery viser også de skrivebeskyttede verdiene. Se [OSC-ansiktssporing](/avatars/osc-face-tracking) for de øvrige OSC-adressene.

| Adresse | Retning | Type | Betydning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | inn og ut | flyttall | Gjeldende øyehøyde i meter. Send ett flyttall for å sette høyden via en ekstern forespørsel. Spillet sender verdien når høyden endres og etter avatarbytte. |
| `/avatar/eyeheightmin` | ut | flyttall | Minste høyde spilleren kan velge. |
| `/avatar/eyeheightmax` | ut | flyttall | Største høyde spilleren kan velge. |
| `/avatar/eyeheightscalingallowed` | ut | boolsk verdi | `false` når en verdensregel sperrer skalering. Spillet ignorerer da skriving til `/avatar/eyeheight`. |

### Oppsett av avataren [#what-to-do-as-a-creator]

1. Plasser View Position i [CVR Avatar](/cck/components/cvr-avatar) ved øynene. Det er utgangspunktet for all skalering, så et for høyt synspunkt gjør avataren for liten ved alle valgte høyder.
2. Fjern vekslevalg og glidebrytere som animerer rotskalaen. Universell skalering fungerer for alle spillere. Spillere som har slått av gjenkjenning av eldre skaleringsanimasjoner, ser aldri animasjonen.
3. Animer et underordnet objekt hvis du trenger en størrelseseffekt på en del av avataren. Spillet overstyrer bare skalaen på roten.

## Skjuling av andre spilleres avatarer [#remote-avatar-culling]

Hver klient avgjør om den skal tegne en annen spillers avatar og hvor mye nettverksdata den skal be om. Koden ligger i `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` med `CullingJob`, begge i `Assembly-CSharp.dll`.

### Kameraer i synsfeltberegningen [#cameras-that-count]

Spillet vurderer hver annen spiller mot en liste med kameraer. Den omfatter ditt eget synspunkt (den aktive Audio Listener-komponenten) og opptil åtte viktige kameraer. Det bærbare kameraet og banekameraet registrerer seg som viktige, slik at avatarene de filmer, regnes som synlige selv når du ser en annen vei. Bare aktive og aktiverte kameraer teller. Speil står ikke på listen.

En spiller er i synsfeltet hvis spillerens rot ligger innenfor `3` m fra et av kameraene, eller danner en vinkel på mindre enn omtrent 101 grader med kameraets framoverretning (skalarprodukt på minst `-0.2`). Sjekken bruker dermed en vid kjegle og er uavhengig av kameraets faktiske visningsvolum. Avstandene nedenfor måles til nærmeste kamera som teller.

### Kriterier for skjuling [#why-an-avatar-gets-culled]

Hvert kriterium styres av en innstilling i spillerens innholdsfilter. Når alle tre innstillingene er av, skjuler spillet ingen avatarer etter disse kriteriene.

| Kriterium | Innstillingsnøkkel | Standardverdi | Regel |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, avstand i `ContentFilterBlockAvatarsAtDistanceDistance` | av, `10` m | Spillet skjuler avataren utenfor avstandsgrensen og viser den igjen `0.5` m innenfor grensen. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | av | Spillet skjuler avataren mens den er utenfor synsfeltet. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, antall i `ContentFilterBlockAvatarsMaximumLimit` | av, `10` | Spillet viser de nærmeste avatarene opp til grensen. Avatarer som allerede vises, får et fortrinn på `1.5` m, slik at de ikke blinker ved grensen. |

Venner er unntatt fra avstands- og rangfiltrering med mindre spilleren slår på `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Venner som er unntatt, teller ikke mot antallsgrensen.

Spillet skjuler navneskilt separat. Det viser et navneskilt mens spilleren er i synsfeltet og innenfor `25` m.

### Skjuling og ny visning [#what-happens-when-an-avatar-is-culled]

1. Sett kjerneparameteren `IsAnimatorEnabled` til `false` i bildet der avataren skjules. Spillet lar Animator evaluere én gang til med denne verdien. Bruk parameteren til å velge hvilken tilstand avataren skal fryse i (se [Animator-parametere](/avatars/animator-parameters)).
2. Deaktiver avatarens GameObject i roten i neste bilde. Animator beholder tilstanden mens objektet er deaktivert.
3. Stans oppdateringen av kjerneparametere fra bevegelsespakken og avslutt abonnementet på spillerens [Advanced Avatar Settings](/avatars/aas-bookkeeping) mens avataren er skjult.
4. Aktiver roten igjen når avataren vises. Spillet setter `IsAnimatorEnabled` tilbake til `true`, bruker de mellomlagrede AAS-verdiene, skriver alle kjerneverdiene på nytt og tvinger `CancelEmote` på i ett bilde.

Når roten er inaktiv, stanser alt som ligger på avataren og krever et aktivt GameObject. Det omfatter Animator, Dynamic Bones, Magica Cloth (se [Dynamikk](/avatars/dynamics)), constraints i Unity, partikler, lydkilder, lys, Lua-skript og oppdateringer av Custom Render Texture. Spillerens stemme, kapselcollider, navneskilt og rotposisjon ligger utenfor avataren og fortsetter å fungere. Kapselen følger fortsatt øyehøyden fra nettverket, mens nettverket sender data på et lavere interessenivå.

Hvis spillet har skjult en avatar på grunn av avstand eller rang i mer enn `ExperimentalDormantAvatarSeconds` (standard `60`), fjerner det avataren helt fra minnet og laster ned og bygger den på nytt når den kommer innenfor grensen. Skjuling utenfor synsfeltet fører aldri til at spillet fjerner avataren fra minnet.

Synlige avatarer fra andre spillere følger fortsatt Unitys egen culling. Spillet setter modusen på deres Animator til Cull Update Transforms. Da fortsetter tilstandsmaskinen å kjøre utenfor skjermen, mens Animator lar beina stå urørt når ingen av avatarens rendere er synlige.

## Interessenivå for nettverks-IK [#network-ik-interest]

Uavhengig av skjuling melder hver klient til spillserveren hvilket interessenivå hver annen spiller har. Klienten beregner verdien per spiller ut fra avstanden til nærmeste kamera som teller, om avataren tegnes, og om den ligger i synsfeltet. En hysterese på `0.5` m hindrer raske vekslinger ved grensen. Klienten sender endringer høyst én gang per `0.15` s, og serveren reduserer størrelsen og frekvensen på spillerens IK-pakker tilsvarende, omtrent som ved flytkontroll for tale.

Klienten ber bare om ansikts-, øye- og fingerdata for spillere i synsfeltet. Når interessen synker, utelater serveren først ansikts- og øyesporing, deretter fingrene. På de laveste nivåene inneholder pakken lite annet enn roten, og serveren begrenser frekvensen på oppdateringer av kroppens muskelverdier. Skjulte avatarer får et eget, redusert interessenivå. De nøyaktige avstandstrinnene er en del av serverprotokollen og er ikke tilgjengelige i `Assembly-CSharp.dll`.

Hvis interessenivået for en annen spillers avatar ikke lenger omfatter ansiktsdata, deaktiverer spillet komponentene for leppesynkronisering og øyebevegelser. Den kopien får da ingen oppdateringer av visemer, blunking, øyebevegelser eller verdier fra [OSC-ansiktssporing](/avatars/osc-face-tracking) før spilleren er nær og i synsfeltet igjen. Ta hensyn til dette når du bygger effekter som avhenger av ansiktssporingsparametere. Effektene beveger seg ikke hvis avataren er langt unna eller bak den som ser den.

## Relaterte emner [#related]

[Animator-parametere](/avatars/animator-parameters) beskriver `IsAnimatorEnabled` og de andre kjerneparameterne. [OSC-ansiktssporing](/avatars/osc-face-tracking) dekker de øvrige OSC-adressene. Du angir View Position i [CVR Avatar](/cck/components/cvr-avatar).
