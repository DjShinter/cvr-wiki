---
title: "Lookalikes"
description: "Hva andre ser når avataren din skjules: Lookaliken som lages av hver opplastede avatar, reservefiguren, dine Lookalike-innstillinger og testing."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

En Lookalike er en forenklet kopi av en opplastet avatar som ChilloutVRs tjenere lager. Andre spilleres klienter viser den i stedet for avataren din når selve avataren ikke vises, enten fordi den lastes ned, er skjult på grunn av avstand, blokkeres av innholdsfiltre eller ikke finnes i en versjon for plattformen deres. Lookalikes krever ingen oppsett i Unity, men du bestemmer om andre spillere får se kopien av avataren din. Det er derfor nyttig å vite hvilke deler av avataren som vises på den.

## Oppbygning av en Lookalike [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 har ingen komponent eller innstilling for Lookalikes. Tjenerne lager kopien fra opplastingen din. Når du tar på deg en avatar, laster alle klienter som kan vise din Lookalike, ned kopien på samme måte som annet innhold, slik at den er klar hvis selve avataren skjules. Klientene laster ned kopien selv om avataren overskrider størrelsesgrensene deres, fordi disse grensene bare gjelder selve avataren.

En Lookalike har opptil tre detaljnivåer. Hvert nivå består av én mesh med én komprimert tekstur på høyst 8192 ganger 8192 piksler. For en humanoidavatar følger meshen en kopi av avatarens skjelett, mens den for en generisk avatar er en statisk modell. Filen inneholder også et synspunkt og et stemmepunkt.

Spillet gjengir en Lookalike med sin egen shader uavhengig av materialene dine. Verdens lyskilder og lysprober belyser kopien, uten refleksjonsprober. På PC får det mest detaljerte nivået full skyggelegging og både kaster og mottar skygger i sanntid. De to enklere nivåene, og alle nivåer på Android, bruker belysning per verteks og ingen skygger. Spillet gjengir andre spilleres Lookalikes på laget `PlayerNetwork` (10), akkurat som avatarene deres. Speil og kameraer som viser andre spillere, viser derfor også Lookalikes.

## Når andre spillere ser en Lookalike [#when-other-players-see-it]

For hver annen spiller med skjult avatar velger klienten én av tre figurer: spillerens Lookalike, reservefiguren eller den generiske erstatningsmodellen. Reservefiguren er spillets innebygde erstatning for avataren. Den får spillerens primære og sekundære spillerfarge og beveger seg på samme måte som en Lookalike.

| Situasjon på den andre spillerens klient | Hva spilleren ser |
| --- | --- |
| Avataren din står i kø, lastes ned eller klargjøres, eller kopien venter på din egen klient | Din Lookalike |
| Avatar Distance Disabling skjuler avataren din (Disable Avatars at Distance eller Max Shown Avatar Limit), også etter at Unload Hidden Avatars After har fjernet den fra minnet | Din Lookalike, så lenge du er i spillerens synsfelt eller Cull Avatars by View er av |
| Cull Avatars by View skjuler deg fordi du er utenfor spillerens synsfelt | Ingenting |
| Spillerens Show Avatars for-innstilling, grense for nedlastingsstørrelse eller utpakket størrelse, eller filter for Flashing Effects, Screen Effects eller Jumpscare blokkerer avataren | Din Lookalike |
| Det finnes ingen brukbar versjon for spilleren (for eksempel en avatar som bare finnes for PC, sett fra Android), klienten kan ikke bruke opplastingen, eller tjenerne behandler den fortsatt | Din Lookalike |
| Spilleren har valgt Force Lookalike for deg eller avataren din | Din Lookalike |
| Ingen Lookalike er tilgjengelig, enten fordi tjeneren ikke sendte noen for avataren (for eksempel fordi du slo av funksjonen), eller fordi filen ikke kunne lastes ned eller leses | Reservefiguren |
| Spillerens Show Lookalikes for-innstilling omfatter ikke deg | Reservefiguren |
| Spilleren har skjult avataren din med Force Hide | Reservefiguren |
| Spilleren blokkerer avataren på grunn av vokseninnhold eller et av innholdsmerkene Explicit, Suggestive, Violence, Gore eller Horror, og du har ikke angitt at den genererte kopien er fri for avatarens innholdsmerker | Reservefiguren |
| Avataren er fjernet, eller behandlingen på tjeneren er satt på pause | Reservefiguren |
| Du bruker en Build & Test-avatar eller forhåndsviser din egen Lookalike | Reservefiguren (en Lookalike bare hvis tjeneren sender en) |
| Innlastingen av spillerens kopi eller behandlingen på tjeneren mislyktes, eller din egen klient meldte at den ikke kunne laste inn avataren | Reservefiguren som rødt hologram |

Så lenge avataren din fortsatt lastes inn og klienten ikke viser en Lookalike i stedet (fordi innstillingene utelater deg, avataren mangler Lookalike eller kopien selv fortsatt lastes inn), vises reservefiguren som et hologram.

Hvis du bruker en generisk avatar eller en avatar som din egen klient ikke klarte å sette opp IK for, erstatter andre spilleres klienter en humanoid Lookalike eller reservefiguren med spillets generiske erstatningsmodell, skalert til din høyde (se [Skalering og skjuling](/avatars/scaling-and-culling)). En Lookalike fra en generisk avatar brukes som den er, og det røde hologrammet ved feil erstattes aldri.

Hvis din Lookalike blir tilgjengelig etter at du har tatt på deg avataren, bytter andre klienter til den så snart tjeneren sender den. Så lenge klientenes innstillinger for skjuling skjuler deg, utsetter de også nedlastingen av avataren din. Du vises dermed som en Lookalike til du er innenfor rekkevidde igjen.

## Bevegelser [#how-it-moves]

Spillet setter posituren til en Lookalike for hvert bilde ut fra nettverkssynkronisert IK. Humanoidbeina, inkludert fingrene, følger posituren som den andre spillerens klient mottar fra deg. Hoftene følger også den nettverkssynkroniserte posituren, bortsett fra et kort øyeblikk etter at klienten din har byttet figuren du bruker, da de beholder hvileposisjonen. Bein utenfor humanoidriggen (hår, haler, ører, skjørt, tilbehør) forblir i hvileposituren.

En Lookalike har ingen blendshapes og viser derfor ingen ansiktsuttrykk, visemer, blunking eller øyebevegelser. Ingen av avatarens funksjoner kjører på kopien. Det gjelder vekslevalg, materialanimasjoner, partikler, lys, lyd, Dynamic Bones, Magica Cloth, constraints og skript.

Fingrene kopierer avatarens fingerpositur fra nettverkssynkronisert IK, slik at resultatet av håndbevegelsesanimasjonene eller fingersporingen vises på kopien, men bare så lenge den andre spillerens klient mottar fingerdataene dine. Du må da være i spillerens synsfelt og nær nok. Når en spiller er skjult på grunn av avstand eller rang og vises som en Lookalike, ber klienten som viser spilleren, bare om kroppsdata. Fingrene slutter da å følge avatarens fingerpositur. Se [Håndbevegelser](/avatars/hand-gestures) for mer om håndbevegelsene.

Størrelsen følger den gjeldende øyehøyden din, slik at universell skalering også gjelder for kopien. En Lookalike fra en generisk avatar er en statisk modell skalert til din høyde. Når en Lookalike vises, ligger navneskiltet ditt over hodet på den, mens stemmen og synspunktet ditt følger hodet.

## Detaljnivåer [#detail-levels]

Detaljnivået avhenger av hvor høy kopien ser ut på den andre spillerens skjerm, målt som hele figurens høyde i forhold til skjermhøyden fra det nærmeste kameraet som teller ved skjuling (se [Kameraer som teller](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Mest detaljerte nivå | Fra omtrent 6 % av skjermhøyden | Fra omtrent 18 % |
| Mellomnivå | Fra omtrent 2 % | Fra omtrent 6 % |
| Enkleste nivå | Under dette | Under dette |
| Lookalikes på mest detaljerte nivå samtidig | Ingen grense | 20 |
| Full skyggelegging og sanntidsskygger | Mest detaljerte nivå | Ingen |
| Tidsbudsjett for bygging av Lookalikes per bilde | 2 ms | 1 ms |

Spillet laster inn de to enklere nivåene først. Det mest detaljerte nivået lastes bare inn når kopien er stor nok på skjermen til å trenge det, og fjernes fra minnet igjen omtrent 10 sekunder etter at det sist var nødvendig. Det kan ta litt tid før en Lookalike blir skarpere når noen går bort til den, og i en instans med mange spillere kan det ta noen bilder før nye Lookalikes vises.

## Innholdsmerker og filtre [#content-tags-and-filters]

En annen spillers klient bruker bare din Lookalike når alle grunnene til at avataren din ikke vises, er blant disse: avataren lastes fortsatt inn eller skjules av Avatar Distance Disabling, Show Avatars for-innstillingen, grensen for nedlastingsstørrelse eller utpakket størrelse, filteret for Flashing Effects, Screen Effects eller Jumpscare, en inkompatibel opplasting eller en opplasting som fortsatt behandles, en Build & Test-avatar eller forhåndsvisning av Lookalike, eller Force Lookalike. I tillegg må spillerens Show Lookalikes for-innstilling omfatte deg, med mindre spilleren har valgt Force Lookalike for deg.

Vokseninnhold (en avatar merket med `Explicit` eller `Gore` når den andre spilleren har slått av vokseninnhold) og filtrene for `Explicit`, `Suggestive`, `Violence`, `Gore` og `Horror` skjuler også kopien, med mindre du har angitt at den gjeldende genererte kopien er fri for avatarens innholdsmerker. Med denne innstillingen på tillater også disse filtrene at kopien vises. Spillere som har skjult deg med Force Hide, eller hvis klienter ikke klarte å laste inn avataren din, får alltid reservefiguren.

Den offisielle siden om Lookalikes sier at kopien skjules når et innholdsmerke blokkeres. I den gjeldende spillbuilden gjelder dette Explicit, Suggestive, Violence, Gore og Horror. En spiller som blokkerer Flashing Effects, Screen Effects eller Jumpscare, ser fortsatt din Lookalike. Se [Innholdsfiltrering](/cck/content-filtering#mature-content-and-content-tags) for hele rekkefølgen på filterkontrollene.

## Spillernes valg [#what-players-choose]

| Valg | Hvor | Virkning |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (lagret som `ContentFilterLookalikes`) | Nobody, Friends eller Everyone (standard). Friends betyr at spilleren som bruker avataren, er på vennelisten din. Spillere som ikke omfattes av valget, vises med reservefiguren der deres Lookalike ellers ville blitt vist. Endringer i innstillingen eller vennelisten trer i kraft umiddelbart for alle i instansen. |
| Avatar Visibility | Quick Menu, på siden til en spiller | Force Hide, Force Lookalike, Use Content Filter (standard) eller Force Show. |
| Egenmoderering for en avatar | Avatarens innstilling for egenmoderering | Har det samme Lookalike-valget, som da gjelder alle som bruker avataren. Spillerens individuelle valg for en annen spiller går foran valget for avataren. |
| Avatar Distance Disabling | Settings, Content Filters | Avatarer som skjules av denne innstillingen, vises som Lookalikes. Med nye innstillinger er funksjonen på ved 25 m, også for venner (se [Skalering og skjuling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | En spillerinnstilling (`GeneralPlayerHighlightCapsule`, av som standard, alltid på for Android) | Når du peker på en spiller, fremheves en kapsel i stedet for avataren. For spillere som vises som en Lookalike eller reservefiguren, fremheves alltid kapselen. |

Force Lookalike viser alltid spillerens Lookalike med statusen Lookalike, også når Show Lookalikes for utelater spilleren. Klienten din laster aldri ned avataren i dette tilfellet. Vokseninnhold er unntaket. Hvis avataren er merket med `Explicit` eller `Gore` og du har slått av vokseninnhold, står det Mature på navneskiltet. Du ser da kopien bare hvis eieren har angitt at den genererte kopien er fri for avatarens innholdsmerker, og Show Lookalikes for omfatter spilleren. Ellers ser du reservefiguren. Force Hide viser reservefiguren med statusen Self Moderation, og Force Show legger til statusen Shown når avataren er lastet inn.

## Status på navneskiltet [#the-nameplate-status]

En kort statuslinje på spillerens navneskilt viser hvorfor avataren ikke vises, og hvor langt innlastingen har kommet. Linjen vises bare når selve navneskiltet er synlig, noe som krever at spilleren er i synsfeltet og innenfor 25 m. Hvis en spillers innlastede avatar er skjult på grunn av avstand, vises ingen status, med mindre du har valgt Force Show (Shown) eller kopien som vises i stedet, fortsatt lastes inn (Loading). Tekstene nedenfor er gjengitt slik spillet viser dem:

| Status | Når |
| --- | --- |
| Queued | Nedlastingen av avataren venter på tur, eller på at spilleren kommer innenfor rekkevidde igjen. |
| Downloading N% | Avataren lastes ned. |
| Loading | Avataren er lastet ned og klargjøres, eller kopien som vises i stedet, lastes fortsatt inn. |
| Waiting for wearer | Den lokale kopien er klar og venter på at klienten til spilleren som bruker avataren, har lastet den inn og sendt posituren og avatarinnstillingene (se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | ChilloutVRs tjenere behandler fortsatt avataren. |
| Processing paused | Behandlingen på tjeneren er satt på pause på grunn av vedlikehold. |
| Failed to load | Ressurspakken kunne ikke lastes inn, klargjøringen mislyktes (for eksempel fordi et Lua- eller WASM-skript ikke ble ferdig med oppsettet innen 30 sekunder), behandlingen på tjeneren mislyktes, eller klienten til spilleren som bruker avataren, meldte at den ikke kunne laste inn avataren. |
| Removed | Avataren er ikke lenger tilgjengelig. |
| Incompatible | Det finnes ingen brukbar versjon for spilleren som skal se avataren (feil plattform, versjon uten støtte eller ingen gyldig nøkkel), eller spilleren bruker en Build & Test-avatar eller forhåndsviser sin Lookalike. |
| Download size, Decompressed size | Avataren overskrider spillerens grense for nedlastingsstørrelse eller utpakket størrelse. |
| Mature | Avataren er merket med `Explicit` eller `Gore`, og spilleren som skal se den, har slått av vokseninnhold. |
| Lookalike | Spilleren som ser avataren, har valgt Force Lookalike. |
| Self Moderation | Spilleren har valgt Force Hide for den andre spilleren eller avataren. |
| Visibility | Spillerens Show Avatars for-innstilling skjuler avataren. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Et innholdsmerke spilleren filtrerer bort. |
| Shown | Spilleren har valgt Force Show, og avataren er lastet inn. |
| Not logged in | Ditt eget navneskilt i innloggingsrommet. |

Når flere grunner gjelder samtidig, viser statusen den første i rekkefølgen Self Moderation, Visibility og deretter innholdsmerkene i rekkefølgen ovenfor, med tillegget ` +`, for eksempel `Visibility +`.

## Dine Lookalike-innstillinger [#your-lookalike-settings]

Detaljsiden til hver av dine egne opplastede avatarer har et Lookalike-panel. Det finnes ikke for andres avatarer. Panelet viser kopien i hvilepositur på det mest detaljerte nivået spillet rakk å laste inn i løpet av omtrent 5 sekunder. Du kan rotere den ved å dra. Panelets to av/på-brytere lagres på ChilloutVRs tjenere for den aktuelle avataren. Etikettene nedenfor er de som brukes i den offisielle dokumentasjonen.

| Bryter | Virkning |
| --- | --- |
| Show my Lookalike to others | Bestemmer om andre spillere i det hele tatt får kopien av avataren din. Med bryteren av får de ingen kopi og ser derfor reservefiguren der kopien ellers ville blitt vist. |
| My Lookalike has none of my avatar's tags | Lar kopien vises for spillere som ellers ville fått reservefiguren på grunn av avatarens vokseninnhold eller innholdsmerkene Explicit, Suggestive, Violence, Gore eller Horror. Innstillingen gjelder én bestemt generert kopi. |

Ved lagring vises en av disse meldingene:

| Melding | Betydning |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Lagret. Spillere som allerede er i instansen din, får først endringen når du bytter avatar eller går inn i instansen på nytt. |
| This lookalike was replaced. Check the new preview before confirming. | En nyere generert kopi har erstattet den du så på. Panelet viser nå den nye kopien. |
| Could not save lookalike settings. | Lagringen mislyktes. |
| Unable to load your lookalike settings. Try again. | Panelet kunne ikke hente innstillingene dine. |

Selve spillet kan ikke be om å få generert en ny kopi. Den offisielle [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/)-siden forklarer hvordan tjenerne genererer kopiene, hvordan du ber om en ny kopi i Community Hub, og hvilke materialer som gir dårlige resultater ved generering.

## Bruk av egen Lookalike [#wearing-your-lookalike]

Wear Lookalike i panelet erstatter avataren du bruker, med en Lookalike på din egen klient, slik at du kan se den i et speil og bevege deg med den. Du må bruke en opplastet avatar som er ferdig innlastet. Spillet henter innstillingene dine på nytt, venter opptil 5 sekunder på det mest detaljerte nivået og bytter deretter avataren med kopien på en humanoidrigg som styres av IK (en Lookalike fra en generisk avatar brukes som en statisk modell). Spillet viser meldingen "Wearing lookalike locally".

| Melding | Betydning |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Du bruker ingen opplastet avatar, avataren lastes fortsatt inn, du bruker en Build & Test-avatar, eller du forhåndsviser allerede en kopi. |
| No owner preview is available for this avatar on this platform. | Spillet kunne ikke hente Lookalike-innstillingene dine, eller det finnes ingen Lookalike av denne avataren for plattformen din. |
| The lookalike changed. Review the new bake first. | Den genererte kopien er endret siden du åpnet panelet. Panelet viser nå den nye kopien. |
| Could not load the owner preview. | Det oppstod en feil ved oppstart av forhåndsvisningen. |
| Failed to wear the lookalike. | Filen kunne ikke lastes inn, eller riggen kunne ikke bygges. I det siste tilfellet lastes avataren din inn igjen. |

Under forhåndsvisningen ser andre spillere deg som under en lokal test, med reservefiguren i spillerfargene dine, statusen Incompatible og uten at de mottar noen av avatarinnstillingene dine. Reload Avatar avslutter forhåndsvisningen ved å laste inn avataren du brukte før. Bytte av avatar avslutter den også.

## Egen avatar under innlasting [#your-own-avatar-while-it-loads]

Mens din egen avatar lastes ned og inn, bruker du reservefiguren i spillerfargene dine som et hologram, med en humanoidrigg styrt av IK. Høyden du har valgt, beholdes ved byttet. Ditt eget navneskilt viser Queued, Downloading N% og Loading. Hvis avataren ikke kan lastes inn eller blokkeres på din egen klient, uansett årsak bortsett fra innloggingsrommet, bruker du reservefiguren som et rødt hologram. I innloggingsrommet vises den vanlige reservefiguren med statusen Not logged in. Spillet sjekker aldri din egen avatar mot dine egne størrelsesgrenser.

I skrivebordsmodus beholder visningen forskyvningen fra det gamle synspunktet mens du bruker figuren under innlasting. Når den nye avataren er lastet inn, glir visningen over til det nye synspunktet.

## Visuelle egenskaper ved den genererte kopien [#what-a-bake-can-show]

Utseendet til en Lookalike kommer utelukkende fra den genererte kopien, med én tekstur per detaljnivå gjengitt med spillets shader. Det som avhenger av dine shadere under kjøring, blendshapes eller animasjoner, kan ikke vises på kopien, og heller ikke partikler eller noe som tegnes av et skript. Generiske avatarer får også Lookalikes, som er statiske.

Bryteren for innholdsmerkene lagres per genererte kopi, slik at den gjelder kopien du så i panelet. Hvis kopien mangler, er utilgjengelig eller skadet, vises reservefiguren i stedet. Selv når avataren ikke finnes i en versjon for en spillers plattform, vises kopien for spilleren dersom den er tilgjengelig.

## Pekere, fremheving og skript [#pointers-highlighting-and-scripts]

På klienten din har en spiller som vises som Lookalike eller reservefiguren, ingen av avatarens collidere, pekere eller kontakter. Spillet legger heller ikke slike komponenter til erstatningsfiguren. Bare spillerkapselen gjenstår, så spillerens hender og hode kan ikke aktivere utløsere eller kontakter på klienten din før avataren vises. Reservefiguren du selv bruker mens avataren lastes inn, har en humanoidrigg og får derimot kontaktene spillet genererer.

Skript har ingen avatar å forholde seg til for en spiller hvis avataren ikke er lastet inn på den aktuelle klienten. I WASM returnerer `Player.GetWornAvatar()` verdien `null` mens avataren lastes inn, venter på klienten til spilleren som bruker den, er blokkert eller filtrert bort, vises som følge av Force Lookalike eller er fjernet fra minnet etter å ha vært skjult for lenge. For en spiller som vises som Lookalike bare fordi avstand eller rang skjuler avataren, returnerer metoden fortsatt avataren med inaktivt rotobjekt frem til den fjernes fra minnet (se [Animator-parametere](/avatars/animator-parameters#scripting-view)). Lua-hendelsene for innlasting og fjerning av avatarer utløses bare for selve avatarene, aldri for en Lookalike eller reservefiguren. En annen spillers synspunkt og stemmepunkt (WASM `Player.GetViewPoint()` og `GetVoicePoint()`) følger hodet på kopien mens denne vises.

## Logglinjer [#log-lines]

Disse linjene i `Player.log` (se [Spillogger](/logs/)) forklarer hvorfor en Lookalike ikke ble vist eller ikke kunne tas i bruk:

| Logglinje | Betydning |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Den nedlastede filen kunne ikke dekrypteres eller leses (hvis nedlastingen av kopien mislyktes, logges i stedet `Unable to finish download job for lookalike/<id>`). Mulige årsaker er blant annet `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` og `Lookalike file ended early`. Hvis det skjer første gang kopien lastes inn, viser klienten som logget feilen, reservefiguren. Hvis det skjer senere for det mest detaljerte nivået, beholdes de enklere nivåene. |
| `Lookalike for avatar <id> could not be created: <reason>` | Filen ble lest, men et detaljnivå kunne ikke klargjøres. Samme regel gjelder. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike mislyktes. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Riggen for Wear Lookalike kunne ikke bygges, for eksempel `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Forhåndsvisningen i Lookalike-panelet mislyktes. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Tjeneren varslet om en avatar som ikke kunne ferdigbehandles. Oppgi jobb-ID-en når du rapporterer feilen. |

## Testing [#testing]

1. Åpne detaljsiden til den opplastede avataren din, åpne Lookalike-panelet og roter forhåndsvisningen for å kontrollere den genererte kopien.
2. Trykk på Wear Lookalike og se deg selv i et speil mens du beveger deg for å se hvordan kopien bøyer seg.
3. Last inn avataren på nytt og gå deretter inn i en instans med en annen klient eller en venn. Sett Avatar Visibility til Force Lookalike for deg i den andre klientens Quick Menu og kontroller at den viser din Lookalike med statusen Lookalike. Gjør håndbevegelser i nærheten av den andre spilleren. Kopiens fingre følger avatarens fingre, mens ansiktet er ubevegelig.
4. Kontroller fra en konto som blokkerer avatarens innholdsmerker, hvis avataren har slike, før og etter at du endrer bryteren for merkene. Husk at andre spillere først mottar den lagrede endringen etter at du bytter avatar eller går inn i instansen på nytt.
5. Sett Avatar Visibility tilbake til Use Content Filter.

## Relaterte sider [#related]

[Skalering og skjuling](/avatars/scaling-and-culling) tar for seg skjuling på grunn av avstand og generiske avatarer, [Innholdsfiltrering](/cck/content-filtering) beskriver filtrene og kontrollrekkefølgen, og [Test- og ytelsesverktøy](/cck/testing-and-performance#local-test-avatars-and-other-players) forklarer hva andre spillere ser mens du tester.
