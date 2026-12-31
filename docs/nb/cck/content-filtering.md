---
title: "Innholdsfiltrering"
description: "Innlasting av avatarer, propper og verdener i ChilloutVR: filterinnstillinger, størrelsesgrenser, blokkering, Lookalikes, tjenerbehandling og shaderfiltre."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Alle avatarer, propper og verdener går gjennom spillets innholdsfilter på vei inn i scenen. Spillet fjerner både komponenter som ikke er tillatt, og komponenter som spilleren som skal se innholdet, har slått av. Det erstatter shadere ved behov og kopierer materialer for hver innlastede kopi. Når du kjenner filterreglene, er det lettere å forstå hvorfor noe fungerer i editoren, men forsvinner i spillet, og å tilpasse innholdet slik at andre spillere ser det slik du bygde det.

## Filtrering ved innlasting [#what-happens-when-content-loads]

1. Hvis ChilloutVRs tjenere fortsatt behandler opplastingen, venter spillet til behandlingen er ferdig (se [Behandling på tjeneren](#server-processing)).
2. Før spillet laster ned en avatar, sjekker det om spilleren i det hele tatt skal se den. Det kontrollerer egenmoderering, innholdsmerker, innstillingen Show Avatars for og grensene for nedlastingsstørrelse og utpakket størrelse. Hvis avataren ikke skal vises, lastes den heller ikke ned. Spilleren ser i stedet en Lookalike av avataren eller reservefiguren, med årsaken som status på navneskiltet til spilleren som bruker avataren (se [Blokkert innhold, Lookalikes og status på navneskiltet](#blocked-content-lookalikes-and-the-nameplate-status)). Spillet laster alltid ned din egen avatar, uavhengig av dine størrelsesgrenser. Ved innlasting gjelder likevel din innstilling for vokseninnhold og, så lenge Filter Own Avatar er på, også filtrene for innholdsmerker (se [Vokseninnhold og innholdsmerker](#mature-content-and-content-tags)). Hvis innstillingene blokkerer avataren, bruker du reservefiguren som et rødt hologram.
3. Når ressurspakken lastes inn, sjekker spillet om opplastingen er merket som innhold uten SPI-støtte. Merkingen fører ikke lenger til endringer på avatarer eller propper. For verdener avgjør den bare om spillet bruker manuell gjengivelse med flere pass i VR (se [Shadere uten støtte for Single Pass Instanced](#shaders-without-single-pass-instanced-support)). Spillet utfører ikke lenger [kompatibilitetsrettelser](#legacy-content-fixes) på eldre pakker.
4. Én gang per ressurspakke fjerner spillet alle komponenttyper som ikke er tillatt for innholdstypen (se listene i [Tillatte komponenter](/cck/allowed-components)), deaktiverer Unity Event-kall som ikke er tillatt, tilbakestiller alle GameObject-tagger til `Untagged` og korrigerer lagene.
5. Spillet klargjør deretter hver kopi som opprettes, for spilleren som skal se den. Det bruker spillerens filterinnstillinger, teller komponenter med grenser per kopi, flytter avatarer til spillerlagene og kopierer materialer ved behov. Når mye innhold lastes inn samtidig, fordeler spillet arbeidet over flere bilder. Det kan derfor ta litt tid før innholdet vises.
6. Hvis klargjøringen av en kopi mislykkes, fjerner spillet avataren. Spillerne ser reservefiguren som et rødt hologram, med Failed to load på navneskiltet til spilleren som bruker avataren. Hvis feilen bare gjelder én komponent, fjerner spillet komponenten og fortsetter med resten.

For verdener utfører spillet trinn 4 og 5 samtidig ved innlasting av scenen, og deretter for hver prefab verdenen instansierer. Spillerens filterinnstillinger gjelder ikke for verdener, så ingen av innstillingene nedenfor fjerner noe fra en verden.

## Filterinnstillinger [#filter-settings]

Hver spiller velger filtre i Settings under fanen Content Filters, med én liste for avatarer og én for propper. Noen av kollisjonsinnstillingene for avatarer ligger under fanen Interactions. Hvert filter har tre valg:

| Valg | Betydning |
|--------|---------|
| Hide (Disable i kollisjonsinnstillingene) | Spillet fjerner komponentene for alle. |
| Friends | Spillet fjerner komponentene med mindre innholdet tilhører en venn (en avatar som en venn bruker, eller en prop som en venn har satt ut). Din egen avatar og dine egne propper behandles som innhold fra en venn. |
| Show (Everyone i kollisjonsinnstillingene) | Spillet fjerner aldri komponentene. |

Tabellen viser hva hver innstilling fjerner, og standardvalget. En tom celle i kolonnen med standardvalg for propper betyr at innstillingen ikke finnes for propper.

| Menyinnstilling | Hva filteret fjerner | Standard for avatarer | Standard for propper |
|--------------|-----------|----------------|--------------|
| Loud Audio | Alle `AudioSource`, alle [CVR Particle Sound](/cck/components/cvr-particle-sound) og alle lydfiltre, uansett lydstyrke | Show | Show |
| Audio Filters | Unitys lydfiltre (kor, forvrengning, ekko, høypass, lavpass og romklang) og `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Ingenting. Spillet merker i stedet `AudioSource` og [CVR Particle Sound](/cck/components/cvr-particle-sound) på avataren eller proppen som lyd med kort rekkevidde (se [Lyd](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, tilhørende gjengivelseskomponent og kraftfelt | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`. Spillet slår også av Lights-modulen i partikkelsystemer | Show | Show |
| Collider/Trigger (for propper, under Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider og Mesh Collider (også Wheel Collider på avatarer) | Show | Show |
| Enable Colliders (fanen Interactions for avatarer, Prop Physics Intercollision for propper) | Avatarer: alle collidere unntatt triggercollidere på din egen avatar. Propper: solide collidere, mens triggercollidere og Wheel Collider beholdes, men slutter å kollidere med deg | Everyone | Everyone |
| Enable Selfcollision (av/på-bryter under Interactions) | Solide collidere på din egen avatar når bryteren er av | On | |
| Enable Particle Collision (fanen Interactions for avatarer, Prop Physics Intercollision for propper) | Partikkelkollisjoner med den lokale spillerens lag | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone og Bone Cloth og Bone Spring fra Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh Cloth fra Magica Cloth | Show | Show |
| Dynamics Colliders | Collidere fra Dynamic Bone og Magica Cloth | Show | Show |
| Enable Movement Parent (fanen Interactions, felles innstilling for avatarer og propper) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Vindsoner fra Unity og Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Spillet erstatter shadere uten å fjerne komponenter (se nedenfor) | Show | Show |
| Scripts | Lua-skript starter ikke. På skriptgrenen fjerner spillet også WASM-skript | Friends | Friends |

Noen av verktøytipsene i menyen beskriver filtrene upresist. Loud Audio fjerner alle lydkilder uansett lydstyrke, mens Long Range Audio forkorter lydens rekkevidde uten å fjerne lydkildene.

På skriptgrenen (public-scripting) fjerner Scripts-filteret WASM-skript fra avatarer og propper. En spiller som har valgt å skjule skriptene, har dermed ingen kopi av dem på sin klient. Med standardinnstillingen kjører skriptene for spilleren som bruker avataren eller satte ut proppen, og for spillerens venner. Verdener omfattes aldri av filteret, så verdensskript kjører for alle.

I spillerlisten i Quick Menu har Avatar Visibility valgene Force Hide, Force Lookalike, Use Content Filter (standard) og Force Show, mens Prop Visibility har valgene Force Hide, Use Content Filter og Force Show. Når en spiller velger Force Show i egenmodereringen (for en annen spiller eller for selve avataren), beholder spillet kameraer, lys, dynamiske bein, dynamiske mesher, dynamikkcollidere og skript selv om filteret ellers ville fjernet dem. Filtrene for lyd, partikler, collidere og shadere gjelder fortsatt. På propper overstyrer Force Show ingen av disse komponentfiltrene.

Filter Own Avatar (på som standard) gjør at filtrene behandler din egen avatar som en venns avatar. Hvis du slår av innstillingen, behandler spillet avataren som om du hadde valgt Force Show for den. Husk dette når du tester, for hvilke funksjoner du ser på din egen avatar, avhenger av dine Friends-innstillinger.

På standardgrenen `public` er Lua- og WASM-skript ikke på tillatelseslisten, så spillet fjerner dem fra alle avatarer, propper og verdener. De kjører bare på skriptgrenen (public-scripting).

På avatarer får collidere som beholdes, en kinematisk `Rigidbody` uten tyngdekraft hvis de ikke allerede har en. På din egen avatar fjerner spillet alltid solide collidere under hoftebeinet, slik at de ikke kan skyve deg. Partikler på avatarer og propper kolliderer aldri med lag 2 (`Ignore Raycast`), og spillet begrenser colliderkraften til `1000000`.

Show Lookalikes for (Nobody, Friends eller Everyone, med Everyone som standard, lagret som `ContentFilterLookalikes`) fjerner ingenting. Innstillingen avgjør hvilke spilleres Lookalikes du ser når avatarene deres ikke vises. For spillere som ikke omfattes av valget, ser du reservefiguren (se [Lookalikes](/avatars/lookalikes)).

### Størrelsesgrenser [#size-limits]

Hver spiller kan også angi to størrelsesgrenser for avatarer og to for propper. Standardgrensen for nedlastingsstørrelse er `200` MB (`ContentFilterMaxDownloadSize` og `ContentFilterPropsMaxDownloadSize` for propper), og standardgrensen for utpakket størrelse er `500` MB (`ContentFilterMaxDecompressedSize` og `ContentFilterPropsMaxDecompressedSize`). Én MB tilsvarer her 1 048 576 byte. Nedlastingsstørrelsen er filstørrelsen. Utpakket størrelse er tallet ChilloutVRs tjenere oppgir for opplastingen, og som versjonsnotatene for 2026.6.0 omtaler som anslått minnebruk. Spillet sjekker nedlastingsstørrelsen først. En grense på `0` betyr ingen grense, og en opplasting uten oppgitt utpakket størrelse passerer alltid kontrollen for utpakket størrelse. Spillere som hadde satt en grense i den gamle innstillingen med bare én størrelsesgrense, beholder den som grense for nedlastingsstørrelse.

Spillet kontrollerer aldri størrelsen på din egen avatar, en Build & Test-avatar, en avatar eller prop som spilleren har valgt Force Show for i egenmodereringen, eller en verden. Dine egne propper må ligge innenfor dine størrelsesgrenser så lenge de omfattes av filtreringen (`PlayerLocalPropFiltering`, på som standard). Hvis du prøver å sette ut en prop som overskrider en grense, får du Prop spawn refused med "Over your max download size" eller "Over your max decompressed size". Hvis en for stor prop likevel kommer inn, fjerner spillet den med meldingen Your prop was removed.

## Grenser ved filtrering [#limits-applied-while-filtering]

Spillet teller enkelte komponenter per innlastede kopi og fjerner alle som overstiger grensen. Avatarer og propper kan ha høyst 100 lydkilder og 100 lydfiltre hver, og en prop kan ha én videospiller. Se [Innholdsgrenser](/cck/content-limits) for de øvrige grensene og de eksperimentelle grensene som spilleren kan aktivere med Advanced Safety.

## Lyd [#audio]

Når spillet klargjør en kopi, kobler det hver `AudioSource` til miksergruppen for avatarer, propper eller verdener og setter en startprioritet: 64 for verdener, 128 for avatarer og 192 for propper. Spillet setter prioriteten én gang ved innlasting og tilbakestiller den ikke senere.

Spillet aktiverer alltid romlig lyd for lydkilder på avatarer og propper, uansett verdi i Spatial Blend, og sender lyden gjennom spillets spatializer. Denne begrenser rekkevidden til 40 m for lydkilder på avatarer, 80 m for lydkilder på propper og 15 m for lydkilder med kort rekkevidde. Når Long Range Audio-innstillingen til spilleren som ser innholdet, skjuler lyd med lang rekkevidde for avataren eller proppen, får lydkilden kort rekkevidde og beholdes. Lydkilder i verdener beholder innstillingen Spatialize som du har valgt for dem. Lyd fra [CVR Particle Sound](/cck/components/cvr-particle-sound) følger de samme reglene ut fra om komponenten tilhører en avatar, prop eller verden.

## Blokkert innhold, Lookalikes og status på navneskiltet [#blocked-content-lookalikes-and-the-nameplate-status]

Når en avatar ikke kan eller skal lastes inn for en spiller, viser spillet nå en [Lookalike](/avatars/lookalikes) av avataren eller reservefiguren, spillets innebygde erstatningsfigur i spillerfargene til den som bruker avataren. Årsaken vises som en statuslinje på spillerens navneskilt, der den tidligere sto på reserveavataren. Hvis spilleren bruker en generisk avatar, erstatter spillet en humanoid Lookalike eller reservefiguren med spillets generiske erstatningsmodell.

Spillet bruker bare en Lookalike når alle grunnene til at avataren ikke vises, er blant følgende: inkompatibelt innhold, en Build & Test-avatar eller forhåndsvisning av Lookalike, en av størrelsesgrensene, innstillingen Show Avatars for, innholdsmerkene Flashing Effects, Screen Effects eller Jumpscare, behandling på tjeneren eller Force Lookalike. Hvis skaperen har angitt at kopien er fri for avatarens innholdsmerker, kan den også vises når avataren blokkeres på grunn av vokseninnhold eller merkene Explicit, Suggestive, Violence, Gore og Horror. Med unntak av Force Lookalike må innstillingen Show Lookalikes for hos den andre spilleren også omfatte spilleren som bruker avataren. En spiller som har valgt Force Hide, ser alltid reservefiguren. Det gjør også en spiller hvis kopi ikke kunne lastes inn, men da vises den som et rødt hologram.

De gamle tekstene på reserveavataren tilsvarer disse statusene på navneskiltet:

| Gammel tekst på reserveavataren | Status på navneskiltet |
|---------------------------------|------------------|
| Not Logged In | Not logged in, på ditt eget navneskilt i innloggingsrommet |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, som også omfatter mislykket behandling på tjeneren og tilfeller der klienten til spilleren som bruker avataren, ikke klarte å laste den inn |
| Content Incompatible | Incompatible, som også omfatter Build & Test-avatarer og nå også forhåndsvisning av Lookalike |
| Blocked by Max Size | Download size eller Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, som også vises ved Force Hide |
| Avatar Blocked by Visibility | Visibility, fra innstillingen Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | Navnet på innholdsmerket, etterfulgt av ` +` når flere grunner gjelder |

Nye statuser viser fremdrift og valg i egenmodereringen: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike og Shown. [Lookalikes](/avatars/lookalikes#the-nameplate-status) forklarer alle statusene.

Når din egen avatar ikke kan lastes inn, bruker du selv reservefiguren som et rødt hologram. Spillet verken filtrerer eller klargjør en Lookalike eller reservefiguren slik det gjør med en avatar. De gjengis likevel på de samme spillerlagene: `PlayerLocal` (8) for din egen figur og `PlayerNetwork` (10) for andres.

Propper har ingen reservemodell. Spillet lar være å sette ut propper som blokkeres. Hvis det er din egen prop, vises Your prop was removed i HUD med årsaken ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size" eller navnene på innholdsmerkene). Spillet hopper over synlighetsfilteret for dine egne propper og blokkerer aldri en prop som systemet setter ut.

## Vokseninnhold og innholdsmerker [#mature-content-and-content-tags]

Innholdsmerkene kommer fra metadataene som angis ved opplasting: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nakenhet), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` og `LongRangeAudio`. Spillet kontrollerer dem i denne rekkefølgen:

1. Hvis du har valgt Force Lookalike i egenmodereringen for en spiller eller en avatar, vises avatarens Lookalike (eller reservefiguren hvis det ikke finnes noen Lookalike) før de øvrige kontrollene, med statusen Lookalike. Hvis avataren er merket med `Explicit` eller `Gore` og du ikke har aktivert vokseninnhold, blokkeres den i stedet på grunn av vokseninnhold (status Mature). Force Lookalike gjelder aldri for din egen avatar.
2. Spillet blokkerer avatarer og propper som du har valgt Force Hide for. For avatarer vises statusen Self Moderation, og for propper vises meldingen Prop Blocked by Self Moderation.
3. Innhold merket med `Explicit` eller `Gore` regnes som vokseninnhold. Hvis spilleren ikke har aktivert vokseninnhold (kontoen må ha låst opp og slått på funksjonen), blokkerer spillet innholdet med statusen Mature (Prop Blocked for Mature Content for propper). Dette gjelder også når spilleren har valgt å vise innholdet i egenmodereringen.
4. Fra dette punktet vises innhold som spilleren har valgt Force Show for.
5. Hvert av merkene `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` og `Jumpscare` blokkerer innholdet hvis den tilsvarende innstillingen under Avatar Tag Blocking eller Prop Tag Blocking skjuler det for spilleren som bruker avataren eller satte ut proppen. Explicit og Gore, Death, Cruelty har Hide som standard, mens de øvrige har Show.
6. Spillet bruker innstillingen Show Avatars for eller Show Props for (status Visibility). Denne kontrollen hoppes over for din egen avatar og dine egne propper.
7. Avatarer og propper som passerer kontrollene, sjekkes først mot grensen for nedlastingsstørrelse og deretter mot grensen for utpakket størrelse, med unntak av din egen avatar og innhold som du har valgt Force Show for.

Trinn 5 og 6 kan begge gjelde samtidig. Statusen viser da Visibility først og legger til ` +`. For avatarer vises en Lookalike fortsatt i følgende tilfeller: Force Lookalike, Visibility, størrelsesgrensene og merkene Flashing Effects, Screen Effects og Jumpscare. Med unntak av Force Lookalike må innstillingen Show Lookalikes for også omfatte spilleren som bruker avataren. For vokseninnhold og de øvrige merkene vises kopien bare hvis skaperen har angitt at den er fri for avatarens innholdsmerker. Force Hide gir alltid reservefiguren. Se [Lookalikes](/avatars/lookalikes#content-tags-and-filters) for detaljer.

Merkene `LoudAudio` og `LongRangeAudio` blokkerer aldri en hel avatar eller prop. Lydfiltrene i tabellen ovenfor virker på komponentene uavhengig av merkene.

Med [Advanced Tagging](/cck/components/cvr-avatar) kan du merke enkelte GameObject-er på en avatar. Oppføringene gjelder bare når Enable Advanced Tagging (`enableAdvancedTagging`) er på. Med bryteren av ignorerer alle de følgende kontrollene listen, selv når den er fylt ut. Når spillet klargjør en kopi, fjerner det hver oppføring med merker spilleren filtrerer bort, og aktiverer oppføringens `fallbackGameObject`. Det fjerner også oppføringer med `Explicit` eller `Gore` når spilleren har slått av vokseninnhold, og allerede ved innlasting av ressurspakken hvis kontoen ikke har låst opp vokseninnhold.

## Behandling på tjeneren [#server-processing]

ChilloutVRs tjenere behandler opplastede avatarer, propper og verdener. Hvis API-et melder at en opplasting fortsatt behandles, venter spillet på at jobben skal bli ferdig før det laster ned filen, uten tidsgrense. Ifølge versjonsnotatene for 2026.6.0 tilpasser behandlingen innholdet til den gjeldende Unity-versjonen og retter shadere uten SPI-støtte slik at de gjengis i VR. En Build & Test-pakke lastes inn fra din egen disk og behandles aldri på tjeneren.

| Innhold | Under behandling | Behandlingen mislyktes | Behandlingen er satt på pause |
|---------|-----------------------|-------------------|-------------------|
| Verden | Innlastingsindikatoren viser Server Processing World. | HUD-varselet World unavailable, "Processing it failed, job <id>". Indikatoren viser Processing Failed. | HUD-varselet World unavailable, "Processing is paused for maintenance". Indikatoren viser Processing Paused. |
| Din avatar | Du bruker reservefiguren, og navneskiltet ditt viser Processing. | HUD-meldingen Avatar unavailable, "Processing it failed, job <id>", og du bruker reservefiguren som et rødt hologram. | HUD-meldingen Avatar unavailable, "Processing is paused for maintenance", og du bruker reservefiguren som et rødt hologram. |
| En annen spillers avatar | Spillerens status viser Processing, og du ser spillerens Lookalike eller reservefiguren. | Failed to load, reservefiguren som et rødt hologram | Processing paused, reservefiguren |
| Prop i en instans | Proppen forblir i innlastingstilstanden for alle og lastes inn når behandlingen er ferdig. | Spilleren som satte ut proppen, ser Your prop was removed, "Processing it failed, job <id>", og proppen slettes. | Proppen lastes ikke inn. |
| Prop satt ut frakoblet | HUD-meldingen Prop is being processed, "It spawns once it's ready". Proppen settes bare ut hvis du fortsatt er i samme verden. | HUD-meldingen Cannot spawn prop, "Processing it failed, job <id>". | HUD-meldingen Cannot spawn prop, "Processing is paused for maintenance". |

Avviste forsøk på å sette ut en prop kan også gi meldingen Prop spawn refused med "Prop is being processed", "Processing it failed" eller "Processing is paused for maintenance". Ved mislykket behandling av en verden skriver spillet `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>` i loggen, ved behandling som er satt på pause, `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`, og ved mislykket behandling av en prop, `Prop <prop id> (<instance id>) failed processing, job <id>`. Oppgi jobb-ID-en når du rapporterer en mislykket opplasting.

## Filtrering av egendefinerte shadere [#custom-shader-filtering]

Når Custom Shaders skjuler shaderne på en avatar eller prop, lager spillet en egen instans av hvert materiale i kopien og slår opp shaderen til hver materialinstans på nytt etter navn med `Shader.Find`. Hvis spillet finner en shader med det navnet, bruker materialet den. Ellers brukes Unitys `Standard`-shader. Spillet tar også med materialer som bare brukes ved animerte materialbytter, slik at animasjonene ikke kan hente tilbake den opprinnelige shaderen. Forhåndsvisningen av avatarer i menyene bruker bare partikkelfilteret og filteret for egendefinerte shadere.

Siden `Standard` beholder egenskaper med samme navn, vil et materiale som også lagrer hovedteksturen i `_MainTex` og fargen i `_Color`, se omtrent riktig ut etter shaderbyttet.

## Shadere uten støtte for Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR gjengir VR i stereo med Single Pass Instanced (SPI). Shadere utviklet for den eldre stereomodusen med dobbel bildebredde kan vises i bare ett øye. API-et kan fortsatt merke en opplasting som innhold uten SPI-støtte, men detaljsidene varsler ikke lenger om dette, og spillet erstatter ikke lenger shaderne på avatarer og propper uten SPI-støtte i noen verden. Ifølge versjonsnotatene for 2026.6.0 retter ChilloutVRs tjenere nå innhold uten SPI-støtte slik at det gjengis med SPI.

I en verden som spillet fortsatt regner som en verden uten SPI-støtte, bruker det manuell gjengivelse med flere pass i VR. Hvert øye gjengis med sitt eget kamera, og det globale shader-nøkkelordet `CVR_NON_SPI_HACK` er aktivt. I loggen står det `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Når du bytter til VR i en slik verden, trenger du ikke lenger å bekrefte byttet. Skrivebordsmodus påvirkes ikke, så test eldre innhold i VR.

## Kompatibilitetsrettelser for eldre innhold [#legacy-content-fixes]

Den gjeldende spillbuilden retter ikke lenger eldre ressurspakker ved innlasting. En `MeshCollider` med en mesh som Unity ikke kan lese, beholdes som den er. Innhold merket som innhold uten SPI-støtte beholder shaderne sine. Terrenggress i verdener fra Unity 2019 får ikke lenger tilbake shaderen for bølgende gress fra pakken. TextMeshPro-tekst i innhold bygd før Unity 6 får ikke lenger `keepGammaVertexColors`. Ifølge versjonsnotatene for 2026.6.0 tilpasser ChilloutVRs tjenere nå opplastingene til den gjeldende Unity-versjonen (se [Behandling på tjeneren](#server-processing)). For verdener bygd før Unity 6 slår spillet fortsatt opp shaderne til TextMeshPro-materialene på nytt etter navn.

Unity må kunne lese en mesh for å bygge en Mesh Collider fra den når collideren bruker andre Cooking Options enn standardinnstillingene, eller har ulik skala langs aksene. Aktiver derfor Read/Write for slike mesher. Spillet lager ikke lenger en lesbar kopi for deg.

## Materialinstanser [#material-instancing]

Avatarer og propper får ikke alltid egne kopier av alle materialer. Når Minimal Instancing er på (Settings, Experimental, Content Filter, på som standard), får en innlastet kopi bare en egen instans av materialer som har en rendertekstur. Spillet kopierer alle materialer hvis innholdet har et Lua- eller WASM-skript, hvis filteret for egendefinerte shadere erstatter shaderne, eller hvis spilleren slår av innstillingen. Ellers bruker alle innlastede kopier av samme avatar eller prop det delte materialet fra ressurspakken.

Spillet kopierer også renderteksturer som brukes av kopierte materialer, kameramål og videospillerutganger, og overtar oppdateringen av Custom Render Texture-ressurser som er satt til Realtime, fra Unity. Når spillet kopierer et materiale, kopierer det også Animator-kontrolleren, slik at animasjoner som bytter materialer, peker på kopiene. Verdener får aldri egne materialer per kopi.

I praksis endrer alt som skriver til et delt materiale, alle kopiene i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver til det delte materialet. Hvis hver avatar skal ha sitt eget utseende, kan du i stedet animere materialegenskapene på gjengivelseskomponenten. Da bruker Unity egenskapene per gjengivelseskomponent uten å endre selve materialressursen.

## Faste endringer ved filtrering [#other-things-the-filter-always-does]

| Innhold | Endring |
|----|--------|
| Alt innhold | Alle GameObject-tagger settes til `Untagged`. Spillet deaktiverer UnityEvent-kall uten mål, kall til typer eller metoder som ikke er tillatt for innholdstypen, og kall til objekter utenfor innholdet. |
| Avatarer og propper | Gjengivelseskomponenter får sorteringslag `0` og sorteringsrekkefølge på høyst `1`. Spillet fjerner `Camera` uten måltekstur og begrenser kameradybden til intervallet fra `1` til `99`. Det aktiverer romlig lyd for alle lydkilder (se [Lyd](#audio)). |
| Verdener | Spillet deaktiverer `Camera` uten måltekstur. Objekter på reserverte lag flyttes til `Default` (se [Lag](/cck/layers)). |
| Propper | Objekter på lag propper ikke kan bruke, flyttes til `Default` (se [Lag](/cck/layers)). |
| Avatarer | Alle objekter flyttes til laget for den lokale spilleren eller laget for spillere på andre klienter. |

## Innhold som tåler filtrering [#making-your-content-survive-the-filter]

| Område | Tilpasning |
|------------|---------|
| Lyd | Hold deg under 100 lydkilder, og utform lyden slik at den fungerer innenfor rekkevidden til spillets spatializer (se [Lyd](#audio)). Unngå å basere deg på Spatial Blend for å få lyden til å høres overalt. Unngå å gjøre innholdet avhengig av lydfiltre, siden de fleste spillere bare tillater dem for venner. |
| Kameraer og projektorer | Gi hvert kamera en rendertekstur som mål, og sørg for at innholdet fortsatt ser riktig ut når kameraene filtreres bort. |
| Egendefinerte shadere | Fyll ut `_MainTex` og `_Color` slik at reserveshaderen `Standard` gir et rimelig resultat, og bruk shadere med SPI-støtte. |
| Eldre opplastinger | Last opp på nytt med en gjeldende CCK-versjon. Spillet retter ikke lenger eldre innhold selv ved innlasting. |
| Mesh Collider | Aktiver Read/Write for mesher som brukes av en Mesh Collider med andre Cooking Options enn standardinnstillingene eller med ulik skala langs aksene. |
| Merkede deler | Merk avataren i samsvar med det den faktisk inneholder, og legg til Advanced Tagging-oppføringer med et `fallbackGameObject`, slik at deler som filtreres bort, får en erstatning. |
| Collidere, tøysimulering og lys | Sørg for at innholdet fungerer uten disse. Spilleren som skal se det, kan slå av hver av dem. |
| Skript | Sørg for at innholdet er brukbart når skriptene ikke kjører. Med standardinnstillingene starter Lua-skriptene bare for spilleren som bruker avataren eller satte ut proppen, og for spillerens venner. På skriptgrenen finnes også WASM-skriptene bare på disse spillernes klienter. Grenen public fjerner Lua- og WASM-skriptene helt. |
| Filstørrelse | Hold avatarer og propper under 200 MB ved nedlasting og 500 MB utpakket. Dette er grensene alle spillere har som utgangspunkt. Hold størrelsen enda lavere for spillere som senker grensene. |
| Utseende når avataren ikke vises | Kontroller avatarens [Lookalike](/avatars/lookalikes), som andre spillere ser når de filtrerer bort eller skjuler avataren din, eller ikke har lastet den inn ennå. |
| GameObject-tagger | Unngå å gjøre innholdet avhengig av taggene. Spillet setter alle til `Untagged`. |
| UnityEvents | Kall bare tillatte mål i ditt eget innhold. |
| Delte materialer | Regn med at materialendringer vises på alle kopier med mindre hver kopi har sin egen materialinstans (se ovenfor). |

## Kameraer som gjengir til en tekstur [#cameras-that-render-to-a-texture]

Når et kamera har gjengitt til en `targetTexture`, knytter spillet kameraet til kameraets GameObject. Hvis GameObject-et deaktiveres, deaktiverer spillet kameraet dersom det var aktivert. Når GameObject-et aktiveres igjen, aktiverer spillet også kameraet, selv om et skript eller en animasjon deaktiverte kameraet i mellomtiden. Hvis du slår av et slikt kamera ved å deaktivere komponenten mens GameObject-et er inaktivt, må du derfor regne med at kameraet slås på igjen når GameObject-et aktiveres.

## Relaterte sider [#related]

[Tillatte komponenter](/cck/allowed-components) viser hvilke komponenter hver innholdstype kan beholde, og hvordan du ser hva spillet har fjernet. [Innholdsgrenser](/cck/content-limits) viser grensene per innholdstype, [Lag](/cck/layers) beskriver lagreglene, og [Lookalikes](/avatars/lookalikes) forklarer hva spillere ser i stedet for en avatar de ikke viser. Sidene under [CCK-komponenter](/cck/components/) viser hvilken filterkategori hver komponent tilhører.
