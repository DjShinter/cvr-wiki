---
title: "Contentfilters"
description: "Laden van avatars, props en werelden in ChilloutVR: filterinstellingen, groottelimieten, blokkeren, Lookalikes, serververwerking en shaderfilters."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Elke avatar, prop en wereld passeert het contentfilter van het spel voordat de content in de scène verschijnt. Het spel verwijdert componenten die niet zijn toegestaan of die de kijker heeft uitgeschakeld, vervangt indien nodig shaders en kopieert materialen per geladen exemplaar. De werking van het filter verklaart waarom iets in de editor werkt maar in het spel verdwijnt, en welke aanpassingen ervoor zorgen dat andere spelers de content zien zoals die is ontworpen.

## Laadvolgorde [#what-happens-when-content-loads]

1. Als de servers van ChilloutVR de upload nog verwerken, wacht het spel eerst tot die verwerking klaar is (zie [Serververwerking](#server-processing)).
2. Voordat het spel een avatar downloadt, controleert het of de kijker deze mag zien op basis van zelfmoderatie, contenttags, de instelling Show Avatars for en de limieten voor de downloadgrootte en de uitgepakte grootte. Als de avatar niet mag worden weergegeven, downloadt het spel deze niet. De kijker ziet dan de Lookalike van de speler die de avatar draagt of de vervangende figuur, met de reden als status op diens naamplaatje (zie [Geblokkeerde content, Lookalikes en de status op het naamplaatje](#blocked-content-lookalikes-and-the-nameplate-status)). De lokale avatar wordt altijd gedownload en valt buiten de eigen groottelimieten. Bij het laden blijven de instelling voor content voor volwassenen en, zolang Filter Own Avatar aanstaat, de eigen tagfilters wel van toepassing (zie [Content voor volwassenen en contenttags](#mature-content-and-content-tags)). Als die de avatar blokkeren, gebruikt de lokale speler de vervangende figuur als rood hologram.
3. Bij het laden van de bundel leest het spel de markering die aangeeft of de upload non-SPI is. Deze markering heeft geen effect meer op avatars en props. Bij een wereld bepaalt de markering alleen of in VR de handmatige multi-passmodus als terugvaloptie wordt gebruikt (zie [Shaders zonder single pass instanced-ondersteuning](#shaders-without-single-pass-instanced-support)). Het spel past geen [correcties voor oudere content](#legacy-content-fixes) meer toe op oude bundels.
4. Eenmaal per bundel verwijdert het spel alle componenttypen die voor het betreffende contenttype niet zijn toegestaan (zie de lijsten onder [Toegestane componenten](/cck/allowed-components)). Het schakelt niet-toegestane UnityEvent-aanroepen uit, zet alle GameObject-tags op `Untagged` en corrigeert de lagen.
5. Het spel bereidt vervolgens elk exemplaar dat spawnt voor op weergave aan de kijker. Het past de filterinstellingen van die speler toe, telt componenten voor de limieten per exemplaar, verplaatst avatars naar de spelerslagen en kopieert waar nodig materialen. Wanneer veel content tegelijk laadt, verdeelt het spel dit werk over meerdere frames. Het kan daardoor even duren voordat de content verschijnt.
6. Als de voorbereiding van een exemplaar mislukt, verwijdert het spel de avatar en zien de kijkers de vervangende figuur als rood hologram, met de status Failed to load op het naamplaatje van de speler die de avatar draagt. Als de verwerking van slechts één component mislukt, verwijdert het spel die component en gaat het verder.

Voor werelden voert het spel stappen 4 en 5 tegelijk uit bij het laden van de scène, en opnieuw voor elke prefab waarvan de wereld later een exemplaar maakt. De filterinstellingen van de kijker gelden niet voor werelden. Geen van de onderstaande instellingen verwijdert dus onderdelen uit een wereld.

## Filterinstellingen [#filter-settings]

Elke speler stelt de filters in via het tabblad Content Filters onder Settings, met een aparte lijst voor avatars en props. Een aantal botsingsinstellingen voor avatars staat op het tabblad Interactions. Elk filter biedt drie keuzes.

| Keuze | Betekenis |
|--------|---------|
| Hide (Disable bij de botsingsinstellingen) | Verwijderd voor iedereen. |
| Friends | Verwijderd, behalve bij content van vrienden (avatars die vrienden dragen en props die vrienden hebben gespawnd). De eigen avatar en props tellen mee als content van vrienden. |
| Show (Everyone bij de botsingsinstellingen) | Nooit verwijderd. |

De tabel vermeldt wat elke instelling verwijdert en welke standaardwaarde geldt. Een lege cel bij de standaardwaarde voor props betekent dat de instelling voor props niet bestaat.

| Menu-instelling | Wat het filter verwijdert | Standaard voor avatars | Standaard voor props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Elke `AudioSource`, elke [CVR Particle Sound](/cck/components/cvr-particle-sound) en alle audiofilters, ongeacht het volume | Show | Show |
| Audio Filters | Unity-audiofilters (chorus, vervorming, echo, hoogdoorlaatfilter, laagdoorlaatfilter en galm) en `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Niets. Het spel markeert `AudioSource` en [CVR Particle Sound](/cck/components/cvr-particle-sound) op de avatar of prop als geluid met een kort bereik (zie [Audio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, de bijbehorende renderer en krachtvelden | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`. Het spel schakelt ook de module Lights van deeltjessystemen uit | Show | Show |
| Collider/Trigger (voor props onder Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider en Mesh Collider (en bij avatars Wheel Collider) | Show | Show |
| Enable Colliders (op het tabblad Interactions voor avatars, Prop Physics Intercollision voor props) | Avatars: alle colliders behalve triggers op de lokale avatar. Props: vaste colliders. Triggers en Wheel Colliders blijven behouden, maar botsen niet meer met de lokale speler | Everyone | Everyone |
| Enable Selfcollision (schakelaar op het tabblad Interactions) | Vaste colliders op de lokale avatar als de instelling uitstaat | On | |
| Enable Particle Collision (op het tabblad Interactions voor avatars, Prop Physics Intercollision voor props) | Botsingen van deeltjes met de lokale spelerslaag | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone en de bone cloth en bone spring van Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh cloth van Magica Cloth | Show | Show |
| Dynamics Colliders | Colliders van Dynamic Bone en Magica Cloth | Show | Show |
| Enable Movement Parent (op het tabblad Interactions, gedeelde instelling voor avatars en props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Windzones van Unity en Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Het spel vervangt shaders, zoals hieronder beschreven. Er worden geen onderdelen verwijderd | Show | Show |
| Scripts | Lua-scripts starten niet. Op de scriptingbranch worden ook WASM-scripts verwijderd | Friends | Friends |

Sommige tooltips in het menu omschrijven deze instellingen vrij ruim. Loud Audio verwijdert alle audiobronnen, ongeacht hun volume. Long Range Audio verkort het bereik van geluid en laat de bronnen intact.

Op de scriptingbranch (public-scripting) verwijdert het filter Scripts WASM-scripts uit avatars en props. Als de kijker scripts verbergt, heeft diens client dus helemaal geen exemplaar van het script. Standaard draaien de scripts alleen voor de speler die de avatar draagt of de prop heeft gespawnd en diens vrienden. Werelden vallen buiten deze filters, waardoor wereldscripts voor iedereen draaien.

In de spelerslijst van het Quick Menu biedt Avatar Visibility de opties Force Hide, Force Lookalike, Use Content Filter (standaard) en Force Show. Prop Visibility biedt Force Hide, Use Content Filter en Force Show. Als een speler via zelfmoderatie Force Show kiest voor een speler of diens avatar, blijven camera's, lichten, dynamische bones, dynamische meshes, colliders voor dynamics en scripts behouden, ook als een filter die zou verwijderen. De filters voor audio, deeltjes, colliders en shaders blijven van toepassing. Bij props houdt Force Show geen van deze onderdelen in stand.

Filter Own Avatar (standaard aan) past deze filters ook toe op de lokale avatar, met de instellingen voor vrienden. Als deze optie uitstaat, behandelt het spel de lokale avatar alsof Force Show is gekozen. Houd hier tijdens het testen rekening mee, want de eigen instellingen voor Friends bepalen mede hoe de lokale avatar eruitziet.

Op de standaardbranch `public` staan Lua- en WASM-scripts niet op de toelatingslijst. Het spel verwijdert ze daarom uit alle avatars, props en werelden. Ze draaien alleen op de scriptingbranch (public-scripting).

Colliders op avatars die het filter passeren krijgen een kinematische `Rigidbody` zonder zwaartekracht als die nog ontbreekt. Het spel verwijdert altijd de vaste colliders onder de heupbone van de lokale avatar, zodat die de speler niet kunnen wegduwen. Deeltjes van avatars en props botsen nooit met laag 2 (`Ignore Raycast`). De kracht op colliders is begrensd tot `1000000`.

Show Lookalikes for (Nobody, Friends of Everyone, standaard Everyone, opgeslagen als `ContentFilterLookalikes`) verwijdert geen onderdelen. De instelling bepaalt van welke spelers de kijker een Lookalike ziet wanneer hun avatar niet wordt weergegeven. Voor de overige spelers verschijnt de vervangende figuur (zie [Lookalikes](/avatars/lookalikes)).

### Groottelimieten [#size-limits]

Elke speler stelt ook twee groottelimieten in voor avatars en twee voor props. De maximale downloadgrootte is standaard `200` MB (`ContentFilterMaxDownloadSize` en voor props `ContentFilterPropsMaxDownloadSize`). De maximale uitgepakte grootte is standaard `500` MB (`ContentFilterMaxDecompressedSize` en `ContentFilterPropsMaxDecompressedSize`). Eén MB staat hier voor 1.048.576 bytes. De downloadgrootte is de bestandsgrootte. De uitgepakte grootte is de waarde die de servers van ChilloutVR voor de upload melden en die in de releaseopmerkingen van 2026.6.0 wordt omschreven als geschat geheugengebruik. Het spel controleert eerst de downloadgrootte. Bij een limiet van `0` geldt geen beperking. Een upload waarvoor geen uitgepakte grootte bekend is, passeert die controle altijd. De waarde uit de oude instelling met één groottelimiet blijft voor spelers die deze hadden ingesteld behouden als maximale downloadgrootte.

Het spel controleert de grootte nooit bij de lokale avatar, een Build & Test-avatar, een avatar of prop waarvoor de speler via zelfmoderatie Force Show kiest, of een wereld. Voor eigen props gelden de eigen limieten zolang het filter voor eigen props aanstaat (`PlayerLocalPropFiltering`, standaard aan). Bij een overschrijding weigert het spel de prop te spawnen met de melding Prop spawn refused, "Over your max download size" of "Over your max decompressed size". Als een prop toch binnenkomt en een limiet overschrijdt, verwijdert het spel deze met de melding Your prop was removed.

## Limieten tijdens het filteren [#limits-applied-while-filtering]

Het spel telt bepaalde componenten per geladen exemplaar en verwijdert alles boven het maximum: 100 audiobronnen en 100 audiofilters op avatars en props, en één videospeler per prop. Zie [Contentlimieten](/cck/content-limits) voor de overige waarden en de experimentele limieten die een speler via Advanced Safety kan inschakelen.

## Audio [#audio]

Bij de voorbereiding van elk exemplaar leidt het spel elke `AudioSource` naar de mixergroep voor avatars, props of werelden en stelt het de beginprioriteit in op 64 voor werelden, 128 voor avatars en 192 voor props. Het spel stelt deze prioriteit eenmaal in bij het laden en herstelt de waarde later niet.

Voor alle audiobronnen op avatars en props zet het spel Spatialize aan, ongeacht Spatial Blend, zodat het geluid via de spatializer van het spel gaat. De spatializer krijgt een bereiklimiet van 40 m voor avatarbronnen, 80 m voor propbronnen en 15 m voor bronnen met een kort bereik. Een bron krijgt een kort bereik wanneer de instelling Long Range Audio van de kijker geluid met een groot bereik verbergt voor die avatar of prop. De bron zelf blijft behouden. Audiobronnen in werelden behouden hun ingestelde waarde voor Spatialize. Voor geluiden uit [CVR Particle Sound](/cck/components/cvr-particle-sound) gelden dezelfde regels, afhankelijk van het contenttype waartoe de component behoort.

## Geblokkeerde content, Lookalikes en de status op het naamplaatje [#blocked-content-lookalikes-and-the-nameplate-status]

Wanneer een avatar voor een kijker niet kan of mag laden, verschijnt de reden niet meer als tekst op een vervangende avatar. De kijker ziet de [Lookalike](/avatars/lookalikes) van de speler die de avatar draagt, of de vervangende figuur, het ingebouwde vervangende model in de spelerskleuren van die speler. De reden staat als statusregel op diens naamplaatje. Als de speler een Generic-avatar draagt, vervangt het spel een Humanoid-Lookalike of de vervangende figuur door het generieke vervangende model.

De Lookalike verschijnt alleen als alle redenen binnen deze categorieën vallen: incompatibele content, een Build & Test-avatar of Lookalike-voorbeeld, een van beide groottelimieten, de instelling Show Avatars for, de tags Flashing Effects, Screen Effects of Jumpscare, serververwerking of Force Lookalike. Als de maker heeft aangegeven dat geen van de tags van de avatar op de Lookalike van toepassing is, kan deze ook verschijnen bij blokkades vanwege content voor volwassenen en de tags Explicit, Suggestive, Violence, Gore en Horror. Behalve bij Force Lookalike moet de instelling Show Lookalikes for van de kijker ook de speler omvatten die de avatar draagt. Een kijker die Force Hide voor de avatar heeft ingesteld, ziet altijd de vervangende figuur. Dat geldt ook voor een kijker bij wie het laden van de avatar mislukt, met de figuur als rood hologram.

De oude teksten op de vervangende avatar komen overeen met de volgende statussen op het naamplaatje.

| Oude tekst op de vervangende avatar | Status op het naamplaatje |
|---------------------------------|------------------|
| Not Logged In | Not logged in, op het eigen naamplaatje in de aanmeldruimte |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, ook bij mislukte serververwerking en als de client van de speler die de avatar draagt deze zelf niet kon laden |
| Content Incompatible | Incompatible, ook voor Build & Test-avatars en tegenwoordig Lookalike-voorbeelden |
| Blocked by Max Size | Download size of Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, ook bij Force Hide |
| Avatar Blocked by Visibility | Visibility, door de instelling Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tagnamen) | De tagnaam, gevolgd door ` +` als er meerdere redenen gelden |

Nieuwe statussen geven de voortgang en keuzes bij zelfmoderatie aan: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike en Shown. [Lookalikes](/avatars/lookalikes#the-nameplate-status) vermeldt alle statussen met hun betekenis.

Als de lokale avatar niet kan laden, krijgt de lokale speler zelf de vervangende figuur als rood hologram. Het spel filtert een Lookalike of vervangende figuur niet en voert daarop ook niet de gebruikelijke voorbereiding voor avatars uit. Het spel rendert de figuren op dezelfde spelerslagen: `PlayerLocal` (8) voor de lokale speler en `PlayerNetwork` (10) voor alle andere spelers.

Props hebben geen vervangend model. Een geblokkeerde prop spawnt niet. Bij een eigen prop toont de HUD Your prop was removed met de reden ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size", de tagnamen). Eigen props slaan het zichtbaarheidsfilter over en een prop die het systeem spawnt, wordt nooit geblokkeerd.

## Content voor volwassenen en contenttags [#mature-content-and-content-tags]

De tags komen uit de metadata die bij het uploaden van de content wordt ingesteld: `Gore`, `Horror`, `Jumpscare`, `Explicit` (naaktheid), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` en `LongRangeAudio`. Het spel voert de controles in deze volgorde uit.

1. Voor een avatar waarvoor via zelfmoderatie Force Lookalike is gekozen, op de speler of op die avatar zelf, toont het spel vóór alle andere controles de Lookalike (of de vervangende figuur als er geen Lookalike bestaat) met de status Lookalike. Als de avatar de tag `Explicit` of `Gore` heeft en de kijker content voor volwassenen niet heeft ingeschakeld, wordt de avatar om die reden geblokkeerd (status Mature). Force Lookalike geldt nooit voor de lokale avatar.
2. Het spel blokkeert avatars en props waarvoor Force Hide is gekozen. Bij een avatar verschijnt de status Self Moderation, bij een prop de melding Prop Blocked by Self Moderation.
3. Content met de tag `Explicit` of `Gore` geldt als content voor volwassenen. Als de speler die optie niet heeft ingeschakeld (de optie moet op het account ontgrendeld én aangezet zijn), blokkeert het spel de content met de status Mature (Prop Blocked for Mature Content bij een prop). Force Show via zelfmoderatie omzeilt deze blokkade niet.
4. Vanaf dit punt geeft het spel content weer waarvoor Force Show is gekozen.
5. Voor elk van de tags `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` en `Jumpscare` blokkeert het spel de content als de bijbehorende instelling onder Avatar Tag Blocking of Prop Tag Blocking deze verbergt voor de speler die de avatar draagt of de prop heeft gespawnd. Explicit en Gore, Death, Cruelty staan standaard op Hide, de overige op Show.
6. De instelling Show Avatars for of Show Props for wordt toegepast (status Visibility). De lokale avatar en eigen props slaan deze controle over.
7. Avatars en props die de controles passeren, worden eerst op downloadgrootte en vervolgens op uitgepakte grootte gecontroleerd, behalve de lokale avatar en content waarvoor Force Show geldt.

Stappen 5 en 6 kunnen beide van toepassing zijn. De status vermeldt dan eerst Visibility en voegt ` +` toe. Bij avatars verschijnt alsnog de Lookalike van de speler in de volgende gevallen: Force Lookalike, Visibility, de groottelimieten en de tags Flashing Effects, Screen Effects en Jumpscare. Behalve bij Force Lookalike moet de instelling Show Lookalikes for van de kijker de speler ook omvatten. Bij content voor volwassenen en de overige tags verschijnt de Lookalike alleen als de maker heeft aangegeven dat geen van de tags van de avatar op de Lookalike van toepassing is. Bij Force Hide verschijnt altijd de vervangende figuur. Zie [Lookalikes](/avatars/lookalikes#content-tags-and-filters) voor de details.

De tags `LoudAudio` en `LongRangeAudio` blokkeren nooit een volledige avatar of prop. De audiofilters uit de bovenstaande tabel werken rechtstreeks op de componenten, ongeacht de tags.

Met [Advanced Tagging](/cck/components/cvr-avatar) kunnen afzonderlijke GameObjects op een avatar tags krijgen. De items in de lijst tellen alleen mee wanneer Enable Advanced Tagging (`enableAdvancedTagging`) aanstaat. Als de optie uitstaat, negeren alle onderstaande controles de lijst, ook als deze is ingevuld. Bij de voorbereiding van een exemplaar vernietigt het spel elk getagd item waarvan de kijker de tags filtert en activeert het bijbehorende `fallbackGameObject`. Items met de tag `Explicit` of `Gore` verdwijnen ook als de kijker content voor volwassenen heeft uitgezet. Als het account die optie nog niet heeft ontgrendeld, verdwijnen ze al bij het laden van de bundel.

## Serververwerking [#server-processing]

De servers van ChilloutVR verwerken geüploade avatars, props en werelden. Als de API meldt dat de verwerking nog bezig is, wacht het spel zonder tijdslimiet tot de taak is voltooid voordat het bestand wordt gedownload. Volgens de releaseopmerkingen van 2026.6.0 past deze verwerking content aan voor de huidige Unity-versie en corrigeert ze non-SPI-shaders zodat deze in VR renderen. Een Build & Test-bundel laadt vanaf de lokale schijf en ondergaat nooit deze verwerking.

| Content | Tijdens de verwerking | Verwerking mislukt | Verwerking gepauzeerd |
|---------|-----------------------|-------------------|-------------------|
| Wereld | De laadindicator toont Server Processing World. | HUD-melding World unavailable, "Processing it failed, job <id>". De indicator toont Processing Failed. | HUD-melding World unavailable, "Processing is paused for maintenance". De indicator toont Processing Paused. |
| Lokale avatar | De lokale speler draagt de vervangende figuur en op het naamplaatje staat de status Processing. | HUD-melding Avatar unavailable, "Processing it failed, job <id>". De lokale speler draagt de vervangende figuur als rood hologram. | HUD-melding Avatar unavailable, "Processing is paused for maintenance". De lokale speler draagt de vervangende figuur als rood hologram. |
| Avatar van een andere speler | Op het naamplaatje staat Processing en de kijker ziet de Lookalike of de vervangende figuur. | Failed to load, vervangende figuur als rood hologram | Processing paused, vervangende figuur |
| Prop in een instantie | De prop blijft voor iedereen in de laadstatus en laadt zodra de verwerking is voltooid. | De speler die de prop heeft gespawnd krijgt de melding Your prop was removed, "Processing it failed, job <id>". Het spel verwijdert de prop. | De prop laadt niet. |
| Offline gespawnde prop | HUD-melding Prop is being processed, "It spawns once it's ready". De prop spawnt alleen als de speler zich nog in dezelfde wereld bevindt. | HUD-melding Cannot spawn prop, "Processing it failed, job <id>". | HUD-melding Cannot spawn prop, "Processing is paused for maintenance". |

Als het spel weigert een prop te spawnen, kan ook de melding Prop spawn refused verschijnen met "Prop is being processed", "Processing it failed" of "Processing is paused for maintenance". Bij mislukte verwerking van een wereld verschijnt in het logbestand `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, bij gepauzeerde verwerking van een wereld `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` en bij mislukte verwerking van een prop `Prop <prop id> (<instance id>) failed processing, job <id>`. Vermeld bij het melden van een mislukte upload het taak-ID.

## Filters voor aangepaste shaders [#custom-shader-filtering]

Als Custom Shaders de shaders van een avatar of prop verbergt, krijgt elk materiaal in dat exemplaar een eigen instantie. Het spel zoekt de shader van die instantie opnieuw op naam op met `Shader.Find`. Als er een shader met die naam bestaat, gebruikt het materiaal deze. Anders valt het terug op de `Standard`-shader van Unity. Ook materialen die uitsluitend via materiaalwissels in animaties worden gebruikt, worden verwerkt. Zo kan de oorspronkelijke shader niet via een materiaalwissel terugkeren. Het avatarvoorbeeld in de menu's past alleen de filters voor deeltjes en aangepaste shaders toe.

Omdat `Standard` eigenschappen met overeenkomstige namen behoudt, blijft een materiaal dat de hoofdtextuur ook in `_MainTex` en de kleur in `_Color` opslaat er na de vervanging ongeveer hetzelfde uitzien.

## Shaders zonder single pass instanced-ondersteuning [#shaders-without-single-pass-instanced-support]

ChilloutVR rendert VR met single pass instanced-stereo (SPI). Shaders die voor de oude dubbelbrede stereomodus zijn geschreven, zijn soms maar in één oog zichtbaar. De API kan een upload nog steeds als non-SPI markeren, maar op de detailpagina's verschijnt geen waarschuwing meer en het spel vervangt in geen enkele wereld nog de shaders van non-SPI-avatars en -props. Volgens de releaseopmerkingen van 2026.6.0 corrigeren de servers van ChilloutVR tegenwoordig non-SPI-content zodat deze met SPI rendert.

Een wereld die het spel nog als non-SPI behandelt, rendert in VR met de handmatige multi-passmodus als terugvaloptie. Elk oog wordt door een eigen camera gerenderd en het globale shaderkeyword `CVR_NON_SPI_HACK` staat aan. In het logbestand verschijnt `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Bij het overschakelen naar VR in zo'n wereld vraagt het spel niet langer om bevestiging. De desktopmodus ondervindt hier geen gevolgen van. Test oudere content daarom in VR.

## Correcties voor oudere content [#legacy-content-fixes]

De huidige build van het spel corrigeert oude bundels niet meer tijdens het laden. Een `MeshCollider` met een niet-leesbare mesh blijft zoals deze is. Content met de non-SPI-markering behoudt de eigen shaders. Gras op terrein in Unity 2019-werelden krijgt de shader voor wuivend gras uit de bundel niet meer terug. TextMeshPro-tekst in content die vóór Unity 6 is gebouwd, krijgt geen `keepGammaVertexColors` meer. Volgens de releaseopmerkingen van 2026.6.0 corrigeren de servers van ChilloutVR de uploads voor de huidige Unity-versie (zie [Serververwerking](#server-processing)). In werelden die vóór Unity 6 zijn gebouwd, zoekt het spel de TextMeshPro-materialen nog wel opnieuw op shadernaam op.

Unity moet een mesh kunnen lezen om er een Mesh Collider van te maken bij afwijkende Cooking Options of een niet-uniforme schaal. Zet daarom Read/Write aan voor die meshes, want het spel maakt geen leesbare kopie meer.

## Materiaalkopieën [#material-instancing]

Avatars en props krijgen slechts onder bepaalde omstandigheden een eigen kopie van elk materiaal. Met Minimal Instancing aan (Settings, Experimental, Content Filter, standaard ingeschakeld) krijgt een geladen exemplaar alleen een eigen materiaalinstantie als het materiaal een rendertextuur bevat. Het spel kopieert alle materialen als de content een Lua- of WASM-script bevat, als het filter voor aangepaste shaders de shaders vervangt of als de speler de instelling uitschakelt. In de overige gevallen blijft het materiaal uit de bundel gedeeld tussen alle geladen exemplaren van dezelfde avatar of prop.

Rendertexturen van gekopieerde materialen, renderdoelen van camera's en uitvoer van videospelers krijgen ook een eigen kopie. Het spel neemt het bijwerken van realtime Custom Render Textures over van Unity. Zodra het spel een materiaal kopieert, kopieert het ook de Animator Controller, zodat animaties die materialen wisselen naar de kopieën verwijzen. Werelden krijgen nooit afzonderlijke materialen per exemplaar.

Elke wijziging aan een gedeeld materiaal is op alle exemplaren in de instantie zichtbaar. [CVR Material Driver](/cck/components/cvr-material-driver) schrijft naar het gedeelde materiaal. Animeer voor een verschillend uiterlijk per avatar de materiaaleigenschappen op de renderer. Unity past die per renderer toe zonder de asset te wijzigen.

## Overige vaste filterbewerkingen [#other-things-the-filter-always-does]

| Content | Wijziging |
|----|--------|
| Alle content | Elk GameObject krijgt de tag `Untagged`. Het spel schakelt UnityEvent-aanroepen uit als ze geen doel hebben, een type of methode aanroepen die voor het contenttype niet is toegestaan, of objecten buiten de content aanroepen. |
| Avatars en props | Renderers krijgen sorteerlaag `0` en een sorteervolgorde van maximaal `1`. Het spel verwijdert een `Camera` zonder doeltextuur en begrenst de instelling Depth tot `1` à `99`. Voor elke audiobron zet het spel Spatialize aan (zie [Audio](#audio)). |
| Werelden | Het spel schakelt een `Camera` zonder doeltextuur uit. Objecten op gereserveerde lagen gaan naar `Default` (zie [Lagen](/cck/layers)). |
| Props | Objecten op lagen die props niet mogen gebruiken, gaan naar `Default` (zie [Lagen](/cck/layers)). |
| Avatars | Elk object gaat naar de laag voor de lokale speler of de laag voor andere spelers. |

## Content die bestand is tegen filtering [#making-your-content-survive-the-filter]

| Onderdeel | Aanpak |
|------------|---------|
| Audio | Blijf onder 100 bronnen en ontwerp geluiden voor de bereiklimieten van de spatializer (zie [Audio](#audio)), zonder erop te rekenen dat Spatial Blend het geluid overal hoorbaar maakt. Vermijd afhankelijkheid van audiofilters, omdat de meeste spelers die alleen voor vrienden toestaan. |
| Camera's en projectors | Geef elke camera een rendertextuur als doel en zorg dat de content er ook goed uitziet als camera's worden gefilterd. |
| Aangepaste shaders | Vul `_MainTex` en `_Color` in voor een bruikbaar resultaat als het spel terugvalt op `Standard` en gebruik shaders met SPI-ondersteuning. |
| Oudere uploads | Upload opnieuw met een actuele CCK. Het spel corrigeert oudere content niet meer tijdens het laden. |
| Meshcolliders | Zet Read/Write aan voor meshes van een Mesh Collider met afwijkende Cooking Options of een niet-uniforme schaal. |
| Onderdelen met tags | Geef avatars de tags die daadwerkelijk van toepassing zijn en voeg items aan Advanced Tagging toe met een `fallbackGameObject`, zodat gefilterde onderdelen een vervanger krijgen. |
| Colliders, cloth en lichten | Behandel deze onderdelen als optioneel. De kijker kan ze elk uitschakelen. |
| Scripts | Zorg dat de content ook bruikbaar blijft wanneer de scripts niet draaien. Standaard starten Lua-scripts alleen voor de speler die de avatar draagt of de prop heeft gespawnd en diens vrienden. WASM-scripts op de scriptingbranch bestaan alleen voor die spelers. De public-branch verwijdert Lua- en WASM-scripts volledig. |
| Bestandsgrootte | Houd avatars en props onder 200 MB voor de download en 500 MB uitgepakt, de standaardlimieten van elke speler. Houd de content nog kleiner voor spelers die hun limieten verlagen. |
| Uiterlijk bij verborgen avatars | Controleer de [Lookalike](/avatars/lookalikes) van de avatar. Andere spelers zien deze als ze de avatar filteren, verbergen of nog niet hebben geladen. |
| GameObject-tags | Zorg dat de werking niet van deze tags afhangt. Het spel zet ze allemaal op `Untagged`. |
| UnityEvents | Roep alleen toegestane doelen binnen dezelfde content aan. |
| Gedeelde materialen | Houd er rekening mee dat materiaalwijzigingen op alle exemplaren zichtbaar zijn, tenzij het materiaal een eigen instantie heeft (zie hierboven). |

## Camera's die naar een textuur renderen [#cameras-that-render-to-a-texture]

Zodra een camera naar een `targetTexture` heeft gerenderd, koppelt het spel de werking van de camera aan het GameObject waarop deze staat. Als het GameObject inactief wordt, schakelt het spel de camera uit als deze aanstond. Bij heractivering van het GameObject zet het spel de camera weer aan, zelfs als een script of animatie de camera in de tussentijd heeft uitgeschakeld. Wordt zo'n camera via de component uitgeschakeld terwijl het GameObject inactief is, dan gaat de camera dus weer aan zodra het GameObject actief wordt.

## Verwante onderwerpen [#related]

[Toegestane componenten](/cck/allowed-components) vermeldt welke componenten per contenttype behouden mogen blijven en hoe te zien is welke componenten zijn verwijderd. [Contentlimieten](/cck/content-limits) beschrijft de limieten per contenttype, [Lagen](/cck/layers) de laagregels en [Lookalikes](/avatars/lookalikes) wat spelers zien in plaats van een avatar die ze niet weergeven. De pagina's onder [CCK-componenten](/cck/components/) vermelden de filtercategorie van elke component.
