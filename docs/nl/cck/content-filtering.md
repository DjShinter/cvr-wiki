---
title: "Contentfilters"
description: "De filters die het spel toepast bij het laden van avatars, props en werelden, met geblokkeerde content, de vervangende avatar, shadervervanging, non-SPI-compatibiliteit en materiaalkopieën."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Het spel filtert elke avatar, prop en wereld voordat die in de scène verschijnt. Het verwijdert niet-toegestane componenten en onderdelen die de kijker heeft uitgezet, vervangt zo nodig shaders en kan laadexemplaren eigen materialen geven. Deze regels verklaren waarom onderdelen die in de editor werken soms in het spel verdwijnen.

## Laadvolgorde [#the-load-pipeline]

1. Vóór het downloaden van een avatar controleert het spel voor de speler die de avatar draagt de blokkeerredenen (zelfmoderatie, contenttags en zichtbaarheid) en de maximale downloadgrootte van de kijker. Een avatar die voor niemand in de instantie zichtbaar zou zijn, wordt niet gedownload. De speler krijgt de vervangende avatar.
2. Het spel koppelt de bundel. Het leest uit de API de compatibiliteitsversie en uit de bundelheader of de content met Unity 2019 is gebouwd. Beide bepalen welke correcties voor oudere content gelden.
3. De **broncontrole** draait eenmaal per bundel op de prefab. Het spel verwijdert elk componenttype waarvoor geen regel voor dit contenttype bestaat (zie [Toegestane componenten](/cck/allowed-components)), schakelt niet-toegestane UnityEvent-aanroepen uit, zet alle GameObject-tags op `Untagged`, corrigeert lagen en maakt waar nodig collidermeshes leesbaar.
4. Het spel maakt elk exemplaar inactief aan en voert de **exemplaarcontrole** uit. Daarbij gelden de filters van de kijker, telt het spel componenten voor de limieten per exemplaar, verplaatst het avatars naar de spelerslagen en kopieert het materialen. Het spel verdeelt dit werk over frames. Alle lopende laadbewerkingen delen een budget van 3 ms per frame.
5. Als de exemplaarcontrole een uitzondering geeft, toont het spel de vervangende avatar met `Error`. Geeft alleen het filteren van een component een uitzondering, dan verwijdert het spel die component en gaat het door.

Voor werelden voert het spel beide controles tegelijk uit op de scène, en opnieuw op elke prefab die de wereld later instantieert. De instellingen van de kijker gelden niet voor werelden. De onderstaande schakelaars verwijderen daar dus geen onderdelen.

## Filterinstellingen [#filter-settings]

Elke speler stelt de filters afzonderlijk in voor avatars en props. Elk filter heeft drie waarden, opgeslagen als geheel getal.

| Waarde | Betekenis |
|-------|---------|
| `0` | Verwijderd voor iedereen. |
| `1` | Verwijderd tenzij een vriend de avatar draagt of de prop heeft gespawnd. De eigen avatar en props tellen mee als content van een vriend. |
| `2` | Nooit verwijderd. |

De tabel vermeldt wat elk filter verwijdert, welke `Removable`-vlag in de componentregel hoort en wat de standaardwaarden zijn. De instellingssleutels zijn `ContentFilter<Name>` voor avatars en `ContentFilterProps<Name>` voor props, tenzij anders vermeld.

| Filter (`Name`) | `Removable`-vlag | Wat het filter verwijdert | Standaard voor avatars | Standaard voor props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), ook `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) en alle audiofilters | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unity-audiofilters (chorus, vervorming, echo, hoogdoorlaatfilter, laagdoorlaatfilter en galm) en `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Elke `AudioSource` met Spatial Blend lager dan `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, de bijbehorende renderer en krachtvelden | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`. Het spel schakelt ook de module Lights van deeltjessystemen uit. | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider en Mesh Collider, en op avatars ook Wheel Collider | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Op avatars alle colliders behalve triggers op de lokale avatar. Op props vaste colliders. Triggers en Wheel Colliders blijven behouden, maar botsen niet meer met de lokale speler. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Vaste colliders op de lokale avatar | alleen lokale avatar | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Botsingen tussen deeltjes en de lokale spelerslaag | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone en bone cloth en bone spring van Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh cloth van Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Colliders van Dynamic Bone en Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (gedeeld) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | alleen props | 1 |
| `WindZones` | `WindZone` (32768) | Windzones van Unity en Magica | alleen props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | alleen props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | alleen props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Het filter vervangt alleen shaders, zoals hieronder beschreven. | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua-scripts worden niet gestart. | 1 | 1 |

Wanneer een speler onder zelfmoderatie **Show** kiest voor een avatar, blijven camera’s, lichten, dynamische bones, dynamische meshes, dynamische colliders en scripts behouden, ook als het filter die zou verwijderen. De filters voor audio, deeltjes, colliders en shaders blijven van kracht.

Scripts zijn alleen relevant op de scriptingbranches. Op de standaardbranch `public` hebben Lua- en WASM-componenten geen toelatingsregel en verdwijnen ze uit alle avatars, props en werelden.

Op avatars krijgen colliders die behouden blijven zo nodig een kinematische `Rigidbody` zonder zwaartekracht. Op de lokale avatar verwijdert het spel altijd vaste colliders onder de heupbone, zodat die de speler niet kunnen wegduwen. Deeltjes van avatars en props botsen nooit met laag 2 (`Ignore Raycast`) en de kracht op colliders is begrensd tot `1000000`.

## Limieten tijdens het filteren [#limits-applied-while-filtering]

Het spel telt bepaalde componenten per geladen exemplaar en verwijdert alles boven de limiet. Avatars en props mogen elk 100 audiobronnen en 100 audiofilters hebben. Props mogen één videospeler bevatten. Zie [Contentlimieten](/cck/content-limits) voor de overige waarden en de inschakelbare limieten van Advanced Safety.

## Geblokkeerde content en de vervangende avatar [#blocked-content-and-the-fallback-avatar]

Als een avatar niet kan of mag laden, gebruikt het spel de vervangende avatar. Daarop staat de reden als tekst. De redenen komen uit de vlaggenenum `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Reden | Waarde | Tekst op de vervangende avatar | Oorzaak |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar van de speler in de aanmeldruimte. |
| `AvatarRemoved` | 2 | Avatar Removed | De avatar is niet meer beschikbaar. |
| `LoadFailed` | 4 | Failed to load Avatar | Het spawnen vanuit de bundel is mislukt. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | De assetbundel kon niet worden geladen. |
| `AsyncError` | 16 | Async Error | Een initialisatietaak is na filtering mislukt. |
| `FilterError` | 32 | Error | Het contentfilter gaf een uitzondering. |
| `Incompatible` | 64 | Content Incompatible | De API markeert de avatar als incompatibel (verkeerd platform, niet-ondersteunde versie of geen geldige sleutel). |
| `MaxSize` | 128 | Blocked by Max Size | Het bestand overschrijdt `ContentFilterMaxDLSize` van de kijker, in MB (`0` betekent geen limiet). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | De kijker heeft de speler of de avatar geblokkeerd. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | De kijker heeft de avatar handmatig verborgen. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | De avatar heeft de tag `Explicit` of `Gore` en de kijker staat content voor volwassenen niet toe. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | `ContentFilterVisibility` van de kijker verbergt avatars van spelers buiten de vriendenlijst of van alle spelers. |
| `Explicit` tot `Jumpscare` | 8192 tot 1048576 | Avatar Blocked by (tagnamen) | De avatar heeft een tag die de kijker filtert, zoals hieronder beschreven. |

De vervangende avatar gebruikt dezelfde spelerslagen als een gewone avatar en ondergaat dezelfde exemplaarcontrole. Voor props is er geen vervangend model. Het spel spawnt een geblokkeerde prop niet en toont de reden op de HUD, bijvoorbeeld “Prop Blocked by Self Moderation”, “Blocked by Max Size” of de tagnamen. Bij props gebruikt de groottecontrole `ContentFilterPropsMaxDLSize`. Eigen props slaan het zichtbaarheidsfilter over en een prop die het systeem spawnt, wordt nooit geblokkeerd.

## Content voor volwassenen en contenttags [#mature-content-and-content-tags]

De tags komen uit de metadata die bij het uploaden wordt ingesteld: `Gore`, `Horror`, `Jumpscare`, `Explicit` (naaktheid), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` en `LongRangeAudio`. Het spel controleert ze in deze volgorde.

1. Een handmatig verborgen avatar of prop wordt geblokkeerd met `Hidden`.
2. Content met `Explicit` of `Gore` geldt als content voor volwassenen. Als die niet aanstaat voor de kijker, wordt de content geblokkeerd met `MatureContent`. De optie moet op het account ontgrendeld én ingeschakeld zijn. Handmatig weergeven via zelfmoderatie omzeilt dit niet.
3. Vanaf dit punt blijft handmatig weergegeven content zichtbaar.
4. Voor `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` en `Jumpscare` blokkeert het spel de content als het overeenkomstige filter die voor de betreffende speler verwijdert. `Explicit` en `Gore` staan standaard op `0`, de overige op `2`.
5. Tot slot past het spel het zichtbaarheidsfilter toe.

De tags `LoudAudio` en `LongRangeAudio` blokkeren nooit een hele avatar of prop. De audiofilters werken op de componenten, ongeacht de tags.

Met [Advanced Tagging](/cck/components/cvr-avatar) kunnen afzonderlijke GameObjects op een avatar tags krijgen. Tijdens de exemplaarcontrole verwijdert het spel elk item waarvan de kijker de tags filtert en activeert het bijbehorende `fallbackGameObject`. Items met `Explicit` of `Gore` verdwijnen ook als de kijker content voor volwassenen heeft uitgezet. Als het account de optie nog niet heeft ontgrendeld, verdwijnen ze al bij de broncontrole.

## Filters voor aangepaste shaders [#custom-shader-filtering]

Wanneer `CustomShaders` voor een avatar of prop wordt gefilterd, krijgt elk materiaal van dat exemplaar een eigen kopie. Het spel zoekt de shader van de kopie opnieuw op naam met `Shader.Find` en gebruikt het gevonden resultaat. Als de shader ontbreekt, gebruikt het materiaal de `Standard`-shader van Unity. Materialen waar alleen animaties naartoe wisselen, worden ook verwerkt, zodat de oorspronkelijke shader niet kan terugkeren via zo’n wissel. Het avatarvoorbeeld in de menu’s past alleen de filters voor deeltjes en aangepaste shaders toe.

`Standard` behoudt eigenschappen met overeenkomstige namen. Als een materiaal de hoofdtextuur ook in `_MainTex` opslaat en de kleur in `_Color`, blijft het uiterlijk na vervanging ongeveer gelijk.

## Shaders zonder single pass instanced-ondersteuning [#shaders-without-single-pass-instanced-support]

ChilloutVR rendert VR met single pass instanced-stereo (SPI). Shaders die voor de oude dubbelbrede stereomodus zijn geschreven, kunnen maar in één oog zichtbaar zijn. De API kent aan elke avatar, prop en wereld een compatibiliteitsversie toe. Content met `NotSpi` krijgt de correctie `ShaderReplacement`. `ABI_RC.Core.LegacyMitigation.NonSpiHelper` kiest het verdere gedrag op basis van de huidige wereld.

| Huidige wereld | Modus | Strategie | Effect |
|---------------|-----------|----------|--------|
| Non-SPI | VR of Desktop | Handmatige multi-pass | In VR rendert elk oog met een eigen camera en staat het globale shadersleutelwoord `CVR_NON_SPI_HACK` aan. Non-SPI-avatars en -props behouden hun shaders. De shaders van de wereld worden nooit vervangen. |
| SPI | VR | Shadervervanging | Voor non-SPI-avatars en -props zoekt het spel shaders op dezelfde manier op naam als bij het filter voor aangepaste shaders. |
| SPI | Desktop | Geen | Er verandert niets. |

Bij het wisselen tussen Desktop en VR kiest het spel de strategie opnieuw en vervangt het shaders die daar nog op wachten. De API kan ook aangeven dat een non-SPI-bundel geen compatibiliteitscorrecties meer nodig heeft, bijvoorbeeld nadat de server de bundel heeft verwerkt. Het spel behandelt de bundel dan als moderne content. In Desktop zijn deze correcties niet nodig. Test non-SPI-content daarom altijd in VR in een moderne wereld.

## Correcties voor oudere content [#legacy-content-fixes]

Bij het koppelen van een bundel kent het spel een verzameling `ContentFixes` toe.

| Correctie | Waarde | Van toepassing op | Effect |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Elke bundel | Een `MeshCollider` met een niet-leesbare mesh krijgt een leesbare kopie, tenzij de standaard Cooking Options bij een uniforme schaal worden gebruikt. |
| `ShaderReplacement` | 2 | Compatibiliteitsversie `NotSpi` | Maakt de hierboven beschreven shadervervanging mogelijk. |
| `TerrainFoliage` | 4 | Bundels gebouwd met Unity 2019 | In werelden met terrein zet het spel gras dat met `Legacy Shaders/Diffuse` is geladen terug op de shader `Hidden/TerrainEngine/Details/WavingDoublePass` uit de bundel. |

Voor werelden die vóór Unity 6 zijn gebouwd, zoekt het spel ook de TextMeshPro-materialen opnieuw op shadernaam op.

## Materiaalkopieën [#material-instancing]

Als de experimentele instelling `ExperimentalContentFilterMinimalInstancing` aanstaat, zoals standaard het geval is, krijgt een geladen avatar of prop alleen een eigen kopie van materialen die een rendertextuur gebruiken. Het spel kopieert alle materialen als de content een Lua- of WASM-script bevat, als shaders worden vervangen (door het aangepaste shaderfilter of de non-SPI-correctie) of als de speler de instelling uitzet. Zonder die voorwaarden delen alle geladen exemplaren van dezelfde avatar of prop het materiaal uit de bundel.

Rendertexturen van gekopieerde materialen, cameradoelen en uitvoer van videospelers krijgen ook eigen kopieën. Het spel neemt het bijwerken van realtime Custom Render Textures van Unity over. Als een materiaal wordt gekopieerd, kopieert het spel ook de Animator Controller, zodat animaties die materialen wisselen naar de kopieën verwijzen. Werelden krijgen nooit materiaalkopieën per exemplaar.

Een wijziging aan een gedeeld materiaal is op elk exemplaar in de instantie zichtbaar. [CVR Material Driver](/cck/components/cvr-material-driver) schrijft naar het gedeelde materiaal. Animeer voor verschillen per avatar de materiaaleigenschappen op de renderer. Unity past die per renderer toe zonder het materiaalasset te wijzigen.

## Vaste filterbewerkingen [#other-things-the-filter-always-does]

| Content | Wijziging |
|----|--------|
| Alle content | Elk GameObject krijgt de tag `Untagged`. Het spel schakelt UnityEvent-aanroepen uit als ze geen doel hebben, een niet-toegestaan type of niet-toegestane methode gebruiken, of een object buiten de content aanroepen. |
| Avatars en props | Renderers krijgen sorteerlaag `0` en een sorteervolgorde van maximaal `1`. Het spel verwijdert een `Camera` zonder doeltextuur en begrenst de camera-instelling Depth tot `1` à `99`. Audiobronnen met Spatial Blend `1` krijgen ruimtelijk geluid. |
| Werelden | Het spel schakelt een `Camera` zonder doeltextuur uit. Objecten op gereserveerde lagen gaan naar `Default` (zie [Lagen](/cck/layers)). In een scène zonder `CVRWorld` worden alle UnityEvent-aanroepen uitgeschakeld. |
| Props | Objecten op lagen die props niet mogen gebruiken, gaan naar `Default` (zie [Lagen](/cck/layers)). |
| Avatars | Elk object gaat naar de lokale spelerslaag of de laag voor andere spelers. |

## Content die geschikt blijft voor filtering [#making-your-content-survive-the-filter]

| Onderdeel | Aanpak |
|------------|---------|
| Audio | Stel Spatial Blend in op `1` tenzij het geluid overal hoorbaar moet zijn, en blijf onder 100 bronnen. Vermijd afhankelijkheid van audiofilters, omdat de meeste spelers die alleen voor vrienden toelaten. |
| Camera’s en projectors | Geef elke camera een doeltextuur en zorg dat de content er ook goed uitziet als camera’s worden gefilterd. |
| Aangepaste shaders | Vul `_MainTex` en `_Color` in voor een bruikbaar resultaat met `Standard` als vervanging en gebruik shaders met SPI-ondersteuning. |
| Oudere uploads | Upload opnieuw met een actuele CCK. Voor content met de non-SPI-markering of gebouwd met Unity 2019 gelden de bovenstaande compatibiliteitscorrecties. |
| Onderdelen met tags | Kies passende tags voor de avatar en voeg Advanced Tagging-items met een `fallbackGameObject` toe, zodat gefilterde onderdelen een vervanger krijgen. |
| Colliders, cloth en lichten | Behandel ze als optioneel. De kijker kan elk van deze onderdelen uitschakelen. |
| Scripts | Zorg dat de content ook zonder scripts bruikbaar blijft. Standaard draaien scripts alleen voor vrienden en de stabiele branch verwijdert ze. |
| Bestandsgrootte | Houd de bundel klein, omdat spelers een maximale downloadgrootte kunnen instellen. |
| GameObject-tags | Vermijd afhankelijkheid van tags. Het spel zet ze allemaal op `Untagged`. |
| UnityEvents | Roep alleen toegestane doelen binnen dezelfde content aan. |
| Gedeelde materialen | Houd er rekening mee dat wijzigingen op elk exemplaar zichtbaar zijn, tenzij het materiaal een eigen instantie heeft. |

## Camera’s die naar een textuur renderen [#cameras-that-render-to-a-texture]

De eerste keer dat een camera naar een `targetTexture` rendert, voegt het spel `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (in `Assembly-CSharp.dll`) aan het GameObject van de camera toe. Zodra dat GameObject inactief wordt, schakelt de bewaker de camera uit als die aanstond. Bij heractivering zet de bewaker de camera weer aan, ook als een script of animatie de camera in de tussentijd heeft uitgeschakeld. Een camera die via de component wordt uitgeschakeld terwijl het GameObject inactief is, kan daardoor weer aangaan zodra het GameObject actief wordt.

## Verwante onderwerpen [#related]

[Toegestane componenten](/cck/allowed-components) geeft aan welke componenten per contenttype behouden blijven. [Contentlimieten](/cck/content-limits) beschrijft de vaste limieten en [Lagen](/cck/layers) de laagregels. De pagina’s onder [CCK-componenten](/cck/components/) vermelden de filtercategorie per component.

## Bron [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` en `ABI_RC.Core.LegacyMitigation.NonSpiHelper` in `Assembly-CSharp.dll`.
