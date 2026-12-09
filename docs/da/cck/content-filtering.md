---
title: "Indholdsfiltrering"
description: "Spillets behandling af avatarer, props og verdener ved indlæsning, herunder spillerfiltre, blokering og erstatningsavatarer, shaderfiltrering, håndtering uden SPI, rettelser til ældre indhold og materialekopier."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Alle avatarer, props og verdener passerer spillets indholdsfilter på vej ind i scenen. Filteret fjerner både de komponenter, spillet ikke tillader, og dem, spilleren har slået fra. Det udskifter også shadere efter behov og kopierer materialer til indlæste instanser. Filteret kan forklare, hvorfor en komponent virker i editoren, men forsvinder i spillet, og hvad du kan ændre, så andre spillere ser indholdet som tiltænkt.

## Indlæsningsforløb [#the-load-pipeline]

1. Før download undersøger spillet bærerens blokeringsårsager (personlig moderation, indholdstags og synlighed) og spillerens downloadgrænse. Hvis ingen i instansen vil se avataren, springer spillet download over og giver bæreren en erstatningsavatar.
2. Spillet monterer bundlet og læser indholdets kompatibilitetsversion fra API’et og kontrollerer i bundle-headeren, om indholdet er bygget med Unity 2019. Begge oplysninger afgør, hvilke rettelser til ældre indhold der skal bruges.
3. Spillet kører **kildefilteret** én gang på bundlets prefab. Spillet fjerner komponenttyper uden en regel for indholdstypen (se [Tilladte komponenter](/cck/allowed-components)), slår ikke-tilladte UnityEvent-kald fra, nulstiller alle GameObject-tags til `Untagged`, retter lag og klargør læsbare collidermeshes.
4. Spillet opretter hver kopi som inaktiv og kører **instansfilteret**. Spillet anvender spillerens filterindstillinger, håndhæver grænser for den enkelte kopi, flytter avatarer til spillerlagene og kopierer materialer. Alle samtidige indlæsninger deler et budget på 3 ms pr. billede.
5. Spillet viser erstatningsavataren med `Error`, hvis instansfilteret kaster en undtagelse. Hvis en enkelt komponent kaster en undtagelse under filtreringen, fjerner spillet den og fortsætter med resten.

For verdener kører spillet begge gennemløb samlet på scenen og igen på hver prefab, som verdenen opretter senere. Spillets filtrering af verdener bruger ikke den enkelte spillers indstillinger, så kontakterne nedenfor fjerner intet fra en verden.

## Filterindstillinger [#filter-settings]

Hver spiller indstiller filtrene særskilt for avatarer og props. Hvert filter gemmer én af tre heltalsværdier.

| Værdi | Betydning |
|-------|---------|
| `0` | Spillet fjerner kategorien for alle. |
| `1` | Spillet fjerner kategorien, medmindre en ven bruger avataren eller har spawnet proppen. Spillet behandler din egen avatar og dine egne props som en vens. |
| `2` | Spillet fjerner aldrig kategorien. |

Tabellen viser, hvad hvert filter fjerner, det `Removable`-flag, som det sætter på komponentreglen, og standardværdierne. Nøglerne for avatarer hedder `ContentFilter<Name>` og for props `ContentFilterProps<Name>`, medmindre tabellen angiver andet.

| Filter (`Name`) | Flag i `Removable` | Virkning | Standard for avatarer | Standard for props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), også `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) og alle lydfiltre | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unitys lydfiltre (chorus, distorsion, ekko, højpas, lavpas og rumklang) og `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Alle `AudioSource`-komponenter med Spatial Blend under `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, dens renderer og kraftfelter | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | Fjerner `Light` og slår Lights-modulet i partikelsystemer fra | 2 | 2 |
| `Collider` | `Colliders` (64) | Kasse-, kapsel-, kugle- og meshcollidere samt hjulcollidere på avatarer | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | På avatarer fjernes alle collidere undtagen triggere på din egen avatar. På props fjernes solide collidere. Triggere og hjulcollidere bevares, men holder op med at kollidere med dig. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Solide collidere på din egen avatar | Kun din egen avatar |  |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Partikelkollision med den lokale spillers lag | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone samt bone cloth og bone spring fra Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh cloth fra Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Collidere fra Dynamic Bone og Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (delt) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | Kun props | 1 |
| `WindZones` | `WindZone` (32768) | Vindzoner fra Unity og Magica | Kun props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | Kun props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | Kun props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Spillet udskifter shadere uden at fjerne komponenter. Se nedenfor. | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua-scripts starter ikke | 1 | 1 |

Når en spiller vælger **Show** for en avatar i personlig moderation, beholder spillet kameraer, lys, dynamiske knogler, dynamiske meshes, dynamikcollidere og scripts, selv hvis filteret ellers ville fjerne dem. Filtrering af lyd, partikler, collidere og shadere gælder stadig.

Scripts har kun betydning på scriptinggrene. På standardgrenen `public` har Lua- og WASM-komponenter ingen regel på tilladelseslisten, så spillet fjerner dem fra alle avatarer, props og verdener.

Collidere, som spillet beholder på avatarer, får en kinematisk `Rigidbody` uden tyngdekraft, hvis de ikke allerede har en. Spillet fjerner altid solide collidere under hofteknoglen på din egen avatar, så de ikke kan skubbe dig. Partikelkollisioner på avatarer og props rammer aldrig lag 2 (`Ignore Raycast`), og spillet begrænser colliderkraften til `1000000`.

## Filtreringsgrænser [#limits-applied-while-filtering]

Spillet tæller visse komponenter pr. indlæst kopi og fjerner dem, der overstiger grænsen. Avatarer og props må hver have 100 lydkilder og 100 lydfiltre, og props må desuden have én videoafspiller. [Indholdsgrænser](/cck/content-limits) gennemgår de øvrige grænser og de eksperimentelle Advanced Safety-grænser, som spilleren kan slå til.

## Blokeret indhold og erstatningsavatar [#blocked-content-and-the-fallback-avatar]

Hvis spillet ikke kan eller må indlæse en avatar, får bæreren spillets erstatningsavatar, som viser årsagen på selve avataren. Årsagerne kommer fra flagtypen `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Årsagskode | Værdi | Tekst på erstatningsavataren | Årsag |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Din avatar i loginrummet. |
| `AvatarRemoved` | 2 | Avatar Removed | Avataren er ikke længere tilgængelig. |
| `LoadFailed` | 4 | Failed to load Avatar | Spillet kunne ikke oprette avataren fra bundlet. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Spillet kunne ikke indlæse asset-bundlet. |
| `AsyncError` | 16 | Async Error | En opsætningsopgave mislykkedes efter filtrering. |
| `FilterError` | 32 | Error | Indholdsfilteret kastede en undtagelse. |
| `Incompatible` | 64 | Content Incompatible | API’et markerer avataren som inkompatibel på grund af forkert platform, manglende versionsunderstøttelse eller manglende gyldig nøgle. |
| `MaxSize` | 128 | Blocked by Max Size | Filen er større end spillerens `ContentFilterMaxDLSize` (i MB, hvor `0` betyder ingen grænse). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Spilleren har blokeret dig eller avataren. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Spilleren har skjult avataren manuelt. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Avataren har tagget `Explicit` eller `Gore`, og spilleren har ikke slået voksenindhold til. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Spillerens `ContentFilterVisibility` skjuler avatarer fra spillere, der ikke er venner, eller fra alle. |
| `Explicit` til `Jumpscare` | 8192 til 1048576 | Avatar Blocked by (tagnavne) | Avataren har et tag, som spilleren filtrerer fra. Se nedenfor. |

Spillet bruger samme spillerlag og samme instansfilter for erstatningsavatarer som for almindelige avatarer. Blokerede props har ingen erstatningsmodel. Spillet undlader at spawne proppen og viser årsagen i HUD, f.eks. »Prop Blocked by Self Moderation«, »Blocked by Max Size« eller de pågældende tagnavne. Spillet bruger `ContentFilterPropsMaxDLSize` som størrelsesgrænse for props. Det springer synlighedsfilteret over for dine egne props og blokerer aldrig props, som systemet har spawnet.

## Voksenindhold og indholdstags [#mature-content-and-content-tags]

Indholdets metadata får tags ved upload. Mulighederne er `Gore`, `Horror`, `Jumpscare`, `Explicit` (nøgenhed), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` og `LongRangeAudio`. Spillet kontrollerer dem i denne rækkefølge.

1. Spillet blokerer avatarer og props, som spilleren manuelt har skjult, med årsagen `Hidden`.
2. Spillet behandler indhold med `Explicit` eller `Gore` som voksenindhold. Hvis spilleren ikke har slået voksenindhold til, blokerer spillet indholdet som `MatureContent`. Kontoen skal både have låst adgangen op og have indstillingen slået til. Valget om at vise indholdet manuelt kan ikke tilsidesætte blokeringen.
3. Fra dette trin viser spillet indhold, som spilleren manuelt har valgt at vise.
4. Spillet blokerer indhold med `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` eller `Jumpscare`, hvis det tilsvarende filter fjerner indhold fra den spiller, der bruger avataren eller spawnede proppen. `Explicit` og `Gore` har standardværdien `0`, og de øvrige har `2`.
5. Spillet anvender til sidst synlighedsfilteret.

Taggene `LoudAudio` og `LongRangeAudio` blokerer aldrig en hel avatar eller prop. Lydfiltrene i tabellen virker på komponenterne uanset indholdets tags.

På avatarer kan du mærke enkelte GameObjects med [Advanced Tagging](/cck/components/cvr-avatar). Instansfilteret fjerner hver post med tags, som spilleren filtrerer, og aktiverer dens `fallbackGameObject`. Spillet fjerner også poster med `Explicit` eller `Gore`, hvis spilleren har slået voksenindhold fra. Hvis kontoen ikke har låst adgangen op, sker det allerede i kildefilteret.

## Filtrering af brugerdefinerede shadere [#custom-shader-filtering]

Når `CustomShaders` er filtreret fra på en avatar eller prop, giver spillet hvert materiale sin egen instans og slår instansens shader op igen efter navn med `Shader.Find`. Materialet bruger den fundne shader eller Unitys `Standard`-shader, hvis opslaget ikke finder en. Filteret omfatter også materialer, der kun indsættes via animation, så et skift ikke kan gendanne den oprindelige shader. Avatarforhåndsvisningen i menuerne bruger kun partikel- og shaderfiltrene.

`Standard` bevarer egenskaber med samme navne. Et materiale, som gemmer hovedteksturen i `_MainTex` og farven i `_Color`, ser derfor omtrent ud som før, når spillet bruger reserveshaderen.

## Shadere uden single pass instanced-understøttelse [#shaders-without-single-pass-instanced-support]

ChilloutVR renderer VR med single pass instanced-stereo (SPI). Shadere skrevet til den ældre stereometode med dobbelt bredde kan blive vist i kun ét øje. API’et angiver kompatibilitetsversionen for hver avatar, prop og verden, og spillet bruger rettelsen `ShaderReplacement` til indhold mærket `NotSpi`. `ABI_RC.Core.LegacyMitigation.NonSpiHelper` vælger håndteringen efter den aktuelle verden.

| Aktuel verden | Spiltilstand | Håndtering | Virkning |
|---------------|-----------|----------|--------|
| Uden SPI | VR eller desktop | Manuel rendering med flere gennemløb | I VR renderer et separat kamera hvert øje, og det globale shader-keyword `CVR_NON_SPI_HACK` er slået til. Avatarer og props uden SPI beholder deres shadere. Spillet udskifter aldrig selve verdens shadere. |
| SPI | VR | Udskiftning af shadere | Spillet slår shadere på avatarer og props uden SPI op efter navn som ved filtrering af brugerdefinerede shadere. |
| SPI | Desktop | Ingen | Spillet ændrer intet. |

Spillet vælger håndteringen igen ved skift mellem Desktop og VR og udskifter shadere for indhold, der stadig venter på behandling. API’et kan også markere et bundle uden SPI, så spillet springer rettelser til ældre indhold over, f.eks. efter behandling på serveren. Spillet behandler derefter bundlet som moderne indhold. Desktop-tilstand kræver ikke denne håndtering, så test altid indhold uden SPI i VR i en moderne verden.

## Rettelser til ældre indhold [#legacy-content-fixes]

Spillet tildeler hvert bundle et sæt `ContentFixes`, når det monterer det.

| Rettelse | Værdi | Omfang | Virkning |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Alle bundles | En `MeshCollider` med et ulæsbart mesh får en læsbar kopi, medmindre den bruger standardindstillinger for cooking og ens skalering langs alle akser. |
| `ShaderReplacement` | 2 | Kompatibilitetsversion `NotSpi` | Tillader udskiftning af shadere som beskrevet ovenfor. |
| `TerrainFoliage` | 4 | Bundles bygget med Unity 2019 | I verdener med terræn ændrer spillet græs, der blev indlæst med `Legacy Shaders/Diffuse`, tilbage til bundlets shader `Hidden/TerrainEngine/Details/WavingDoublePass`. |

For verdener bygget før Unity 6 slår spillet også TextMeshPro-materialernes shadere op igen efter navn.

## Materialeinstanser [#material-instancing]

Avatarer og props får kun deres egne materialekopier i visse tilfælde. Med standardindstillingen `ExperimentalContentFilterMinimalInstancing` slået til får en indlæst kopi kun sin egen instans af et materiale, der bruger en rendertekstur. Spillet kopierer alle materialer, hvis indholdet har et Lua- eller WASM-script, hvis det udskifter shaderne på grund af shaderfilteret eller manglende SPI, eller hvis spilleren slår indstillingen fra. Alle øvrige materialer deles af indlæste kopier af samme avatar eller prop og kommer fra bundlet.

Spillet kopierer også renderteksturer, som bruges af kopierede materialer, kameramål og videoafspillerudgange. Spillet opdaterer selv Custom Render Texture i realtid frem for at lade Unity gøre det. Når spillet kopierer et materiale, kopierer det også Animator Controller, så animerede materialeskift bruger kopierne. Verdener får aldrig materialer pr. kopi.

Skrivninger til et delt materiale ændrer alle kopier i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver til det delte materiale. Animér materialeegenskaber på rendereren, hvis hver avatar skal have sit eget udseende. Unity anvender da egenskaberne pr. renderer.

## Øvrige faste filterændringer [#other-things-the-filter-always-does]

| Omfang | Ændring |
|----|--------|
| Alt indhold | Spillet sætter alle GameObject-tags til `Untagged`. Det slår UnityEvent-kald fra, hvis de mangler et mål, bruger en type eller metode, der ikke er tilladt for indholdstypen, eller har mål uden for indholdet. |
| Avatarer og props | Spillet sætter renderernes sorteringslag til `0` og sorteringsrækkefølgen til højst `1`. Det fjerner en `Camera` uden måltekstur og begrænser kameraets Depth til `1` til `99`. Spillet rumliggør lydkilder med Spatial Blend på `1`. |
| Verdener | Spillet slår en `Camera` uden måltekstur fra og flytter objekter på reserverede lag til `Default`. Se [Lag](/cck/layers). Det slår alle UnityEvent-kald fra i en scene uden `CVRWorld`. |
| Props | Spillet flytter objekter på lag, som props ikke må bruge, til `Default`. Se [Lag](/cck/layers). |
| Avatarer | Spillet flytter alle objekter til den lokale eller den anden spillers lag. |

## Opsætning af indhold til filtrering [#making-your-content-survive-the-filter]

| Område | Opsætning |
|------------|---------|
| Lyd | Sæt Spatial Blend til `1`, medmindre lyden skal kunne høres overalt, og hold antallet under 100 lydkilder. Undgå at være afhængig af lydfiltre, da de fleste spillere kun tillader dem for venner. |
| Kameraer og projektorer | Giv hvert kamera en måltekstur, og kontrollér, at indholdet stadig ser rigtigt ud, når filteret fjerner kameraerne. |
| Brugerdefinerede shadere | Udfyld `_MainTex` og `_Color`, så `Standard`-reserveshaderen viser materialet nogenlunde som tiltænkt, og brug shadere med SPI-understøttelse. |
| Ældre uploads | Upload igen med en aktuel CCK-version. Spillet bruger håndteringen ovenfor for indhold uden SPI eller bygget med Unity 2019. |
| Mærkede dele | Mærk avataren retvisende, og tilføj Advanced Tagging-poster med et `fallbackGameObject`, så spillet kan erstatte dele, filteret fjerner. |
| Collidere, stof og lys | Gør dem valgfrie. Spilleren kan filtrere dem alle fra. |
| Scripts | Gør indholdet brugbart uden scripts. Standardindstillingen tillader dem kun for venner, og den stabile gren fjerner dem. |
| Filstørrelse | Hold bundlet lille, da spillere kan angive en maksimal downloadstørrelse. |
| GameObject-tags | Undgå afhængighed af tags. Spillet nulstiller dem alle til `Untagged`. |
| UnityEvents | Kald kun tilladte mål i dit eget indhold. |
| Delte materialer | Forvent, at ændringer vises på alle kopier, medmindre materialet har sin egen instans som beskrevet ovenfor. |

## Kameraer med tekstur som mål [#cameras-that-render-to-a-texture]

Første gang et kamera renderer til en `targetTexture`, føjer spillet `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` i `Assembly-CSharp.dll` til kameraets GameObject. Når GameObject deaktiveres, slår komponenten kameraet fra, hvis det var aktivt. Når GameObject genaktiveres, slår komponenten kameraet til igen, også hvis et script eller en animation i mellemtiden har slået det fra. Et kamera kan derfor tænde igen, hvis du slår kamerakomponenten fra, mens dens GameObject er inaktivt.

## Relaterede sider [#related]

[Tilladte komponenter](/cck/allowed-components) viser, hvilke komponenter hver indholdstype kan beholde. [Indholdsgrænser](/cck/content-limits) gennemgår grænserne pr. indholdstype, og [Lag](/cck/layers) beskriver lagreglerne. Siderne under [CCK-komponenter](/cck/components/) angiver den enkelte komponents filterkategori.

## Kilde [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` og `ABI_RC.Core.LegacyMitigation.NonSpiHelper` i `Assembly-CSharp.dll`.
