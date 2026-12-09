---
title: "Innholdsfiltrering"
description: "Behandling av avatarer, propper og verdener ved innlasting, med spillerfiltre, blokkert innhold, reserveavatar, shaderfiltrering, håndtering av innhold uten SPI-støtte, kompatibilitetsrettelser og materialinstanser."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Spillet filtrerer hver avatar, prop og verden før innholdet vises i scenen. Filteret fjerner komponenter som ikke er tillatt eller som spilleren har slått av, erstatter shadere ved behov og kan opprette materialkopier for hver innlastede kopi. Reglene forklarer hvorfor noe kan virke i editoren og forsvinne i spillet, og hva du kan endre for at andre spillere skal se innholdet slik du har bygd det.

## Innlasting [#the-load-pipeline]

1. Sjekk blokkeringer for spilleren som bruker avataren, og den maksimale nedlastingsstørrelsen til spilleren som skal se den, før nedlasting. Blokkeringene omfatter egne modereringsvalg, innholdstagger og synlighet. Hvis ingen i instansen ville vist avataren, hopper spillet over nedlastingen og viser reserveavataren for den som bruker den.
2. Monter pakken. Spillet leser kompatibilitetsversjonen fra API-et og sjekker pakkehodet for å se om pakken ble bygd med Unity 2019. Begge opplysningene avgjør hvilke kompatibilitetsrettelser spillet bruker (se nedenfor).
3. Kjør **kildefiltreringen** én gang på prefaben i hver pakke. Spillet fjerner komponenttyper som mangler en regel for innholdstypen (se listen i [Tillatte komponenter](/cck/allowed-components)), deaktiverer UnityEvent-kall som ikke er tillatt, setter alle GameObject-tagger til `Untagged`, korrigerer lag og klargjør lesbare collider-mesh.
4. Opprett hver kopi som inaktiv og kjør **instansfiltreringen**. Her bruker spillet spillerens filterinnstillinger, kontrollerer grensene per kopi, flytter avatarer til spillerlagene og kopierer materialer. Arbeidet fordeles over flere bilder, med et felles budsjett på 3 ms per bilde for alle innlastinger.
5. Erstatt avataren med reserveavataren merket `Error` hvis instansfiltreringen kaster et unntak. Hvis bare én komponent kaster et unntak under filtreringen, fjerner spillet den og fortsetter med resten.

For verdener kjører spillet begge filtreringsrundene samtidig på scenen og deretter på hver prefab verdenen oppretter. Spillet bruker ikke spillerens filterinnstillinger på verdener, så ingen av vekslevalgene nedenfor fjerner noe fra en verden.

## Filterinnstillinger [#filter-settings]

Hver spiller velger filtre separat for avatarer og propper. Spillet lagrer hvert av de tre valgene som et heltall.

| Verdi | Betydning |
|-------|---------|
| `0` | Spillet fjerner komponentene for alle. |
| `1` | Spillet fjerner komponentene med mindre en venn bruker avataren eller har satt ut proppen. Din egen avatar og dine egne propper regnes som innhold fra en venn. |
| `2` | Spillet fjerner aldri komponentene. |

Tabellen viser hva hvert filter fjerner, hvilket `Removable`-flagg det setter i komponentregelen, og standardverdiene. Nøklene er `ContentFilter<Name>` for avatarer og `ContentFilterProps<Name>` for propper hvis tabellen ikke oppgir noe annet.

| Filter (`Name`) | `Removable`-flagg | Hva filteret påvirker | Standard for avatar | Standard for prop |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), også `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) og alle lydfiltre | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unitys lydfiltre (kor, forvrengning, ekko, høypass, lavpass og romklang) og `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Alle `AudioSource` med Spatial Blend under `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, tilhørende renderer og kraftfelt | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`. Spillet slår også av Lights-modulen i partikkelsystemer. | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider og Mesh Collider (også Wheel Collider på avatarer) | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Avatarer mister alle collidere unntatt trigger-collidere på din egen avatar. Propper mister solide collidere. Trigger-collidere og Wheel Collider blir stående, men slutter å kollidere med deg. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Solide collidere på din egen avatar | bare egen avatar |  |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Partikkelkollisjoner med det lokale spillerlaget | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone og Bone Cloth og Bone Spring fra Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh Cloth fra Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Collidere fra Dynamic Bone og Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (felles) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | bare propper | 1 |
| `WindZones` | `WindZone` (32768) | Vindsoner fra Unity og Magica | bare propper | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | bare propper | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | bare propper | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Spillet erstatter shadere uten å fjerne komponenter (se nedenfor) | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua-skript starter ikke | 1 | 1 |

Når en spiller velger **Show** for en avatar i egne modereringsvalg, beholder spillet kameraer, lys, Dynamic Bones, dynamiske mesh, dynamikkcollidere og skript selv om filtrene ellers ville ha fjernet dem. Filtrene for lyd, partikler, collidere og shadere gjelder fortsatt.

Skript har bare betydning på spillgrenene med skriptstøtte. På standardgrenen `public` mangler Lua- og WASM-komponentene regler i tillatelseslisten. Spillet fjerner dem derfor fra alle avatarer, propper og verdener.

Spillet gir collidere som blir igjen på avatarer, en kinematisk `Rigidbody` uten tyngdekraft hvis de ikke allerede har en. På din egen avatar fjerner spillet alltid solide collidere under hoftebeinet, slik at de ikke kan skyve deg. Partikler på avatarer og propper kolliderer aldri med lag 2 (`Ignore Raycast`), og spillet begrenser colliderkraften til `1000000`.

## Grenser ved filtrering [#limits-applied-while-filtering]

Spillet teller enkelte komponenter per innlastede kopi og fjerner alt over grensen. Avatarer og propper kan ha 100 lydkilder og 100 lydfiltre hver, og en prop kan ha én videospiller. Se [Innholdsgrenser](/cck/content-limits) for de andre grensene og de eksperimentelle grensene en spiller kan aktivere med Advanced Safety.

## Blokkert innhold og reserveavataren [#blocked-content-and-the-fallback-avatar]

Når spillet ikke kan eller skal laste inn en avatar, viser det reserveavataren i stedet, med årsaken som tekst på avataren. Årsakene kommer fra flagg-enumen `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Årsak | Verdi | Tekst på reserveavataren | Forklaring |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avataren din i innloggingsrommet. |
| `AvatarRemoved` | 2 | Avatar Removed | Avataren er ikke lenger tilgjengelig. |
| `LoadFailed` | 4 | Failed to load Avatar | Spillet klarte ikke å opprette avataren fra pakken. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Spillet klarte ikke å laste inn pakken. |
| `AsyncError` | 16 | Async Error | En oppsettsoppgave mislyktes etter filtreringen. |
| `FilterError` | 32 | Error | Innholdsfilteret kastet et unntak. |
| `Incompatible` | 64 | Content Incompatible | API-et merker avataren som inkompatibel på grunn av feil plattform, en versjon uten støtte eller manglende gyldig nøkkel. |
| `MaxSize` | 128 | Blocked by Max Size | Filen overstiger spillerens `ContentFilterMaxDLSize` (i MB, der `0` betyr ingen grense). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Spilleren har blokkert deg eller denne avataren. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Spilleren har valgt å skjule avataren. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Avataren har taggen `Explicit` eller `Gore`, og spilleren har ikke aktivert voksent innhold. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Spillerens `ContentFilterVisibility` skjuler avatarene til ikke-venner eller til alle. |
| `Explicit` til `Jumpscare` | 8192 til 1048576 | Avatar Blocked by (tagnavn) | Avataren har en tagg som spilleren filtrerer bort (se nedenfor). |

Reserveavataren ligger på samme spillerlag som en vanlig avatar og går gjennom samme instansfiltrering. Propper har ingen reservemodell. Spillet lar være å sette ut en blokkert prop og viser årsaken i et HUD-varsel («Prop Blocked by Self Moderation», «Blocked by Max Size» eller tagnavnene). Størrelsessjekken for propper bruker `ContentFilterPropsMaxDLSize`. Spillet hopper over synlighetsfilteret for dine egne propper og blokkerer aldri en prop det selv setter ut.

## Voksent innhold og innholdstagger [#mature-content-and-content-tags]

Taggene kommer fra metadataene for innholdet, som du angir ved opplasting. Taggene er `Gore`, `Horror`, `Jumpscare`, `Explicit` (nakenhet), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` og `LongRangeAudio`. Spillet sjekker dem i denne rekkefølgen.

1. Blokker avatarer og propper som spilleren har valgt å skjule, med årsaken `Hidden`.
2. Behandle innhold med `Explicit` eller `Gore` som voksent innhold. Hvis spilleren ikke har aktivert voksent innhold, blokkerer spillet det som `MatureContent`, også når spilleren har valgt å vise det i modereringsvalgene. Kontoen må ha låst opp og aktivert voksent innhold.
3. Vis fra dette punktet innhold spilleren uttrykkelig har valgt å vise.
4. Blokker innhold med `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` eller `Jumpscare` hvis det tilsvarende filteret fjerner taggen for spilleren som bruker avataren eller satte ut proppen. `Explicit` og `Gore` har standardverdien `0`, og de andre har `2`.
5. Bruk synlighetsfilteret til slutt.

Taggene `LoudAudio` og `LongRangeAudio` blokkerer aldri en hel avatar eller prop. Lydfiltrene i tabellen ovenfor virker på komponentene uavhengig av taggene.

På avatarer kan du merke enkeltobjekter med [Advanced Tagging](/cck/components/cvr-avatar). Ved instansfiltrering fjerner spillet hver oppføring med tagger spilleren filtrerer bort, og aktiverer oppføringens `fallbackGameObject`. Det fjerner også oppføringer med `Explicit` eller `Gore` når spilleren har slått av voksent innhold. Hvis kontoen ikke har låst opp voksent innhold, skjer dette allerede ved kildefiltreringen.

## Filtrering av egendefinerte shadere [#custom-shader-filtering]

Når `CustomShaders` filtreres for en avatar eller prop, lager spillet en egen instans av hvert materiale i kopien og slår opp shaderen til hver materialinstans på nytt etter navn med `Shader.Find`. Hvis spillet finner en shader med samme navn, bruker det den. Ellers bruker det Unitys `Standard`-shader. Spillet tar også med materialer som bare brukes ved animerte materialbytter, slik at animasjoner ikke kan hente tilbake den opprinnelige shaderen. Avatarforhåndsvisningen i menyene bruker bare partikkelfilteret og filteret for egendefinerte shadere.

`Standard` beholder egenskaper med samme navn. Et materiale som lagrer hovedteksturen i `_MainTex` og fargen i `_Color`, ser derfor omtrent riktig ut også med reserveshaderen.

## Shadere uten støtte for Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR gjengir VR i stereo med Single Pass Instanced (SPI). Shadere som er skrevet for den eldre stereomodusen med dobbel bildebredde, kan vises i bare ett øye. API-et gir hver avatar, prop og verden en kompatibilitetsversjon, og innhold merket `NotSpi` får rettelsen `ShaderReplacement`. Deretter avgjør `ABI_RC.Core.LegacyMitigation.NonSpiHelper` hvordan spillet håndterer innholdet i verdenen du er i.

| Gjeldende verden | Modus | Fremgangsmåte | Virkning |
|---------------|-----------|----------|--------|
| Uten SPI-støtte | VR eller Desktop | Manuell gjengivelse med flere pass | I VR tegner spillet hvert øye med sitt eget kamera og slår på det globale shader-nøkkelordet `CVR_NON_SPI_HACK`. Avatarer og propper uten SPI-støtte beholder shaderne. Spillet erstatter aldri shaderne på selve verdenen. |
| SPI | VR | Shadererstatning | Spillet slår opp shadere for avatarer og propper uten SPI-støtte på samme måte som filteret for egendefinerte shadere. |
| SPI | Desktop | Ingen | Spillet gjør ingen endringer. |

Når du bytter mellom Desktop og VR, velger spillet fremgangsmåte på nytt og erstatter shaderne som fortsatt venter på behandling. API-et kan også merke en pakke uten SPI-støtte slik at spillet hopper over kompatibilitetsrettelsene, for eksempel etter at serveren har behandlet den. Spillet behandler da pakken som moderne innhold. Desktop-modus trenger ingen av disse tiltakene, så test alltid innhold uten SPI-støtte i VR i en moderne verden.

## Kompatibilitetsrettelser for eldre innhold [#legacy-content-fixes]

Spillet tildeler hver pakke et sett med `ContentFixes` når den monteres.

| Rettelse | Verdi | Omfang | Virkning |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Alle pakker | Spillet gir en `MeshCollider` med et ulesbart mesh en lesbar kopi, med mindre collideren bruker standardinnstillingene for klargjøring og har lik skala langs alle aksene. |
| `ShaderReplacement` | 2 | Kompatibilitetsversjonen `NotSpi` | Tillater shadererstatningen beskrevet ovenfor. |
| `TerrainFoliage` | 4 | Pakker bygd med Unity 2019 | I terrengverdener bytter spillet gress som ble lastet inn med `Legacy Shaders/Diffuse`, tilbake til pakkens shader `Hidden/TerrainEngine/Details/WavingDoublePass`. |

For verdener bygd før Unity 6 slår spillet også opp shadernavnene for TextMeshPro-materialene på nytt.

## Materialinstanser [#material-instancing]

Avatarer og propper får egne kopier av materialer ved behov. Når den eksperimentelle innstillingen `ExperimentalContentFilterMinimalInstancing` er på, som er standard, får hver innlastede kopi normalt bare en egen instans av materialer med rendertekstur. Spillet kopierer alle materialer hvis innholdet har et Lua- eller WASM-skript, hvis shaderne erstattes av filteret for egendefinerte shadere eller på grunn av manglende SPI-støtte, eller hvis spilleren slår av innstillingen. Ellers bruker alle innlastede kopier av samme avatar eller prop materialet fra pakken i fellesskap.

Spillet kopierer også renderteksturer som kopierte materialer bruker, og renderteksturer for kameramål og videoutgang. Spillet overtar oppdateringen av Custom Render Texture-ressurser satt til Realtime fra Unity. Når spillet kopierer et materiale, kopierer det også Animator Controller, slik at animerte materialbytter peker på kopiene. Verdener får aldri separate materialer per kopi.

Alt som skriver til et delt materiale, endrer alle kopier i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver til det delte materialet. Animer materialegenskapene på gjengivelseskomponenten hvis hver avatar skal ha sitt eget utseende. Unity bruker da egenskapene per renderer.

## Faste endringer ved filtrering [#other-things-the-filter-always-does]

| Innhold | Endring |
|----|--------|
| Alt innhold | Spillet setter alle GameObject-tagger til `Untagged`. Det deaktiverer UnityEvent-kall uten mål, kall til typer eller metoder som innholdstypen ikke tillater, og kall til objekter utenfor innholdet. |
| Avatarer og propper | Gjengivelseskomponenter får sorteringslag `0` og sorteringsrekkefølge på høyst `1`. Spillet fjerner `Camera` uten måltekstur og begrenser kameradybden til `1` til `99`. Lydkilder med Spatial Blend på `1` bruker romlig lyd. |
| Verdener | Spillet deaktiverer `Camera` uten måltekstur. Objekter på reserverte lag flyttes til `Default` (se [Lag](/cck/layers)). I en scene uten `CVRWorld` deaktiverer spillet alle UnityEvent-kall. |
| Propper | Spillet flytter objekter fra lag propper ikke kan bruke, til `Default` (se [Lag](/cck/layers)). |
| Avatarer | Spillet flytter hvert objekt til spillerlaget for den lokale avataren eller andre spilleres avatarer. |

## Innhold som tåler filtrering [#making-your-content-survive-the-filter]

| Område | Tilpasning |
|------------|---------|
| Lyd | Sett Spatial Blend til `1` med mindre lyden faktisk skal høres overalt, og hold deg under 100 lydkilder. Unngå å gjøre innholdet avhengig av lydfiltre, siden de fleste spillere bare tillater dem for venner. |
| Kameraer og projektorer | Gi hvert kamera en rendertekstur som mål, og sørg for at innholdet fortsatt ser riktig ut når spilleren filtrerer bort kameraer. |
| Egendefinerte shadere | Fyll ut `_MainTex` og `_Color` slik at `Standard` gir et rimelig resultat ved erstatning, og bruk shadere med SPI-støtte. |
| Eldre opplastinger | Last opp på nytt med en nyere CCK. Innhold uten SPI-støtte eller innhold bygd med Unity 2019 går gjennom kompatibilitetsrettelsene ovenfor. |
| Merkede deler | Merk avataren etter hva den faktisk inneholder, og legg til Advanced Tagging-oppføringer med et `fallbackGameObject`, slik at filtrerte deler får en erstatning. |
| Collidere, stoff og lys | Bygg innholdet slik at det fungerer uten dem. Spilleren kan slå av hver av dem. |
| Skript | Sørg for at innholdet virker uten skript. Som standard kjører de bare for venner, og den stabile grenen fjerner dem. |
| Filstørrelse | Hold pakken liten, siden spillere kan sette en maksimal nedlastingsstørrelse. |
| GameObject-tagger | Unngå å gjøre innholdet avhengig av taggene. Spillet setter alle til `Untagged`. |
| UnityEvents | Kall bare tillatte mål i ditt eget innhold. |
| Delte materialer | Regn med at materialendringer vises på alle kopier, med mindre hver kopi har sin egen materialinstans (se ovenfor). |

## Kameraer som gjengir til en tekstur [#cameras-that-render-to-a-texture]

Første gang et kamera gjengir til en `targetTexture`, legger spillet `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (i `Assembly-CSharp.dll`) på kameraets GameObject. Når GameObject-et deaktiveres, deaktiverer komponenten kameraet hvis det var aktivert. Når GameObject-et aktiveres igjen, aktiverer den kameraet selv om et skript eller en animasjon deaktiverte det i mellomtiden. Hvis du slår av et slikt kamera ved å deaktivere selve komponenten mens GameObject-et er inaktivt, slår spillet derfor på kameraet igjen når GameObject-et aktiveres.

## Relaterte emner [#related]

[Tillatte komponenter](/cck/allowed-components) viser komponentene som hver innholdstype kan beholde. [Innholdsgrenser](/cck/content-limits) viser grensene per innholdstype, og [Lag](/cck/layers) beskriver lagreglene. Sidene under [CCK-komponenter](/cck/components/) viser hvilken filterkategori hver komponent tilhører.

## Kilde [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` og `ABI_RC.Core.LegacyMitigation.NonSpiHelper` i `Assembly-CSharp.dll`.
