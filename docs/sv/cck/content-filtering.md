---
title: "Innehållsfiltrering"
description: "Inläsning av avatarer, props och världar i ChilloutVR: filterinställningar, storleksgränser, blockering, Lookalikes, serverbearbetning och shaderfilter."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Alla avatarer, props och världar passerar spelets innehållsfilter innan de visas i scenen. Spelet tar bort otillåtna komponenter och komponenter som betraktaren har stängt av, byter vid behov ut shaders och kopierar material för varje inläst exemplar. Filtreringen förklarar varför något kan fungera i Unity-redigeraren men försvinna i spelet och vilka anpassningar som behövs för att andra spelare ska se innehållet så som det byggdes.

## Inläsningsförlopp [#what-happens-when-content-loads]

1. Om ChilloutVR:s servrar fortfarande bearbetar uppladdningen väntar spelet tills bearbetningen är klar (se [Serverbearbetning](#server-processing)).
2. Innan en avatar laddas ner kontrollerar spelet om betraktaren över huvud taget skulle visa den, utifrån individuell moderering, innehållstaggar, inställningen Show Avatars for samt gränserna för nedladdningsstorlek och dekomprimerad storlek. Om avataren inte ska visas laddas den inte ner. Betraktaren ser i stället en Lookalike av avataren eller reservfiguren, och orsaken visas som en status på bärarens namnskylt (se [Blockerat innehåll, Lookalikes och status på namnskylten](#blocked-content-lookalikes-and-the-nameplate-status)). Den egna avataren laddas alltid ner och kontrolleras aldrig mot de egna storleksgränserna. När den läses in gäller fortfarande spelarens inställning för vuxeninnehåll och, om Filter Own Avatar är aktiverat, spelarens taggfilter (se [Vuxeninnehåll och innehållstaggar](#mature-content-and-content-tags)). Om avataren blockeras får spelaren bära reservfiguren i form av ett rött hologram.
3. När paketet läses in kontrollerar spelet om uppladdningen är märkt som innehåll utan SPI. Märkningen påverkar inte längre avatarer eller props. För världar avgör den bara om spelet i VR ska använda separata renderingspass som reservlösning (se [Shaders utan stöd för single pass instanced](#shaders-without-single-pass-instanced-support)). Spelet tillämpar inte längre [kompatibilitetsåtgärder för äldre innehåll](#legacy-content-fixes) på gamla paket.
4. En gång per paket tar spelet bort alla komponenttyper som inte är tillåtna för innehållstypen (se listorna under [Tillåtna komponenter](/cck/allowed-components)), stänger av otillåtna anrop till Unity-händelser, återställer alla GameObject-taggar till `Untagged` och korrigerar lager.
5. Varje exemplar som spawnas förbereds sedan för betraktaren. Spelet tillämpar betraktarens filterinställningar, kontrollerar gränserna för antalet komponenter per exemplar, flyttar avatarer till spelarlagren och kopierar material vid behov. När mycket innehåll läses in samtidigt fördelar spelet arbetet över flera bildrutor, så det kan dröja en stund innan innehållet visas.
6. Om förberedelsen av ett exemplar misslyckas tas avataren bort och betraktarna ser reservfiguren som ett rött hologram, med statusen Failed to load på bärarens namnskylt. Om bara en komponent orsakar fel tas den bort och inläsningen fortsätter.

För världar utförs steg 4 och 5 tillsammans när scenen läses in och på nytt för varje prefab som skapas senare. Betraktarens filterinställningar tillämpas aldrig på världar, så ingen av inställningarna nedan tar bort världsinnehåll.

## Filterinställningar [#filter-settings]

Varje spelare ställer in filtren i Settings på fliken Content Filters, med separata listor för avatarer och props. Några kollisionsinställningar för avatarer finns på fliken Interactions. Varje filter har tre alternativ.

| Alternativ | Betydelse |
|--------|---------|
| Hide (Disable i kollisionsinställningarna) | Tas bort för alla. |
| Friends | Tas bort utom för innehåll som tillhör en vän (avatarer som bärs av en vän och props som spawnats av en vän). Den egna avataren och egna props räknas som vänners innehåll. |
| Show (Everyone i kollisionsinställningarna) | Tas aldrig bort. |

Tabellen visar vad varje inställning tar bort och vilket standardvärde den har. Ett tomt standardvärde för props innebär att motsvarande inställning saknas för props.

| Menyinställning | Vad som tas bort | Standard för avatarer | Standard för props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Alla `AudioSource`, alla [CVR Particle Sound](/cck/components/cvr-particle-sound) och alla ljudfilter, oavsett ljudstyrka | Show | Show |
| Audio Filters | Unitys ljudfilter (chorus, distorsion, eko, högpass, lågpass och efterklang) samt `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Ingenting. `AudioSource` och [CVR Particle Sound](/cck/components/cvr-particle-sound) på avataren eller propen märks i stället som ljudkällor med kort räckvidd (se [Ljud](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, dess renderare och kraftfält | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light` tas bort och modulen Lights i partikelsystem stängs av | Show | Show |
| Collider/Trigger (för props, under Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider och Mesh Collider (samt Wheel Collider på avatarer) | Show | Show |
| Enable Colliders (fliken Interactions för avatarer, Prop Physics Intercollision för props) | Avatarer: alla colliders utom utlösare på den egna avataren. Props: solida colliders. Utlösare och Wheel Collider behålls men slutar kollidera med den lokala spelaren | Everyone | Everyone |
| Enable Selfcollision (av/på-knapp på fliken Interactions) | Solida colliders på den egna avataren om inställningen är avstängd | On | |
| Enable Particle Collision (fliken Interactions för avatarer, Prop Physics Intercollision för props) | Partikelkollisioner med den lokala spelarens lager | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone samt bone cloth och bone spring från Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh cloth från Magica Cloth | Show | Show |
| Dynamics Colliders | Colliders från Dynamic Bone och Magica Cloth | Show | Show |
| Enable Movement Parent (fliken Interactions, gemensam inställning för avatarer och props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Vindzoner från Unity och Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Inga komponenter tas bort. Shaders byts ut (se nedan) | Show | Show |
| Scripts | Lua-skript startas inte. På grenen med skriptstöd tas även WASM-skript bort | Friends | Friends |

Vissa verktygstips i menyn beskriver filtren ganska oprecist. Loud Audio tar bort alla ljudkällor oavsett ljudstyrka, medan Long Range Audio begränsar ljudens räckvidd utan att ta bort dem.

På grenen med skriptstöd (public-scripting) tar filtret Scripts bort WASM-skript från avatarer och props, så att en betraktare vars inställning döljer dem inte får någon kopia av skriptet alls. Med standardinställningen körs skripten hos spelaren som bär avataren eller spawnade propen och hos spelarens vänner. Världar filtreras aldrig på det sättet, så världsskript körs hos alla.

I spelarlistan i Quick Menu har Avatar Visibility alternativen Force Hide, Force Lookalike, Use Content Filter (standard) och Force Show. Prop Visibility har alternativen Force Hide, Use Content Filter och Force Show. Om en spelare väljer Force Show i den individuella modereringen (för spelaren eller den aktuella avataren) behålls kameror, ljus, dynamiska ben och meshar, dynamikcolliders och skript även om filtret annars skulle ta bort dem. Filter för ljud, partiklar, colliders och shaders gäller fortfarande. För props gör Force Show inget av dessa undantag.

Filter Own Avatar (aktiverat som standard) tillämpar filtren på den egna avataren och behandlar den som en väns avatar. När inställningen är avstängd behandlas den egna avataren som om Force Show hade valts för den. Vid testning beror alltså utseendet på den egna avataren på spelarens Friends-inställningar.

På standardgrenen `public` finns Lua- och WASM-skript inte med i listan över tillåtna komponenter och tas därför bort från alla avatarer, props och världar. De körs bara på grenen med skriptstöd (public-scripting).

Colliders som finns kvar på avatarer får en kinematisk `Rigidbody` utan gravitation om de saknar en sådan. Solida colliders under höftbenet på den egna avataren tas alltid bort så att de inte kan knuffa spelaren. Partikelkollisioner på avatarer och props träffar aldrig lager 2 (`Ignore Raycast`), och colliderkraften begränsas till `1000000`.

Show Lookalikes for (Nobody, Friends eller Everyone, med Everyone som standard och inställningen sparad som `ContentFilterLookalikes`) tar inte bort något. Inställningen avgör vilka spelares Lookalikes som visas i stället för avatarer som inte visas. För övriga spelare visas reservfiguren (se [Lookalikes](/avatars/lookalikes)).

### Storleksgränser [#size-limits]

Varje spelare anger också två storleksgränser för avatarer och två för props. Gränsen för nedladdningsstorlek är som standard `200` MB (`ContentFilterMaxDownloadSize`, respektive `ContentFilterPropsMaxDownloadSize` för props) och gränsen för dekomprimerad storlek är `500` MB (`ContentFilterMaxDecompressedSize` respektive `ContentFilterPropsMaxDecompressedSize`). En MB motsvarar här 1 048 576 byte. Nedladdningsstorleken är filstorleken. Den dekomprimerade storleken är värdet som ChilloutVR:s servrar rapporterar för uppladdningen och som versionsinformationen för 2026.6.0 beskriver som uppskattad minnesanvändning. Spelet kontrollerar nedladdningsstorleken först. Gränsvärdet `0` betyder obegränsad storlek, och uppladdningar utan rapporterad dekomprimerad storlek godkänns alltid vid den kontrollen. Spelare som hade valt en gräns i den tidigare gemensamma storleksinställningen behåller den som gräns för nedladdningsstorleken.

Den egna avataren storlekskontrolleras aldrig. Detsamma gäller Build & Test-avatarer, avatarer och props som spelaren valt Force Show för i den individuella modereringen samt världar. De egna storleksgränserna gäller för egna props så länge filtrering av egna props är aktiverad (`PlayerLocalPropFiltering`, på som standard). Försök att spawna en prop som överskrider en gräns avvisas med Prop spawn refused, "Over your max download size" eller "Over your max decompressed size". Om en prop ändå anländer och överskrider en gräns tas den bort med meddelandet Your prop was removed.

## Gränser vid filtrering [#limits-applied-while-filtering]

Vissa komponenter räknas per inläst exemplar och överskjutande komponenter tas bort. Gränserna är 100 ljudkällor och 100 ljudfilter på avatarer och props samt en videospelare per prop. Övriga gränsvärden och de experimentella gränserna i Advanced Safety, som spelaren kan aktivera, beskrivs under [Innehållsgränser](/cck/content-limits).

## Ljud [#audio]

När varje exemplar förbereds kopplas varje `AudioSource` till mixergruppen för avatarer, props eller världar och får en startprioritet. Prioriteten är 64 för världar, 128 för avatarer och 192 för props. Spelet anger prioriteten en gång vid inläsning och återställer den inte senare.

Ljudkällor på avatarer och props får alltid rumsligt ljud oavsett värdet på Spatial Blend och går genom spelets spatialiserare. Spelet begränsar spatialiserarens räckvidd till 40 m för ljudkällor på avatarer, 80 m för ljudkällor på props och 15 m för ljudkällor med kort räckvidd. En ljudkälla får kort räckvidd när betraktarens inställning Long Range Audio döljer ljud med lång räckvidd för avataren eller propen. Själva ljudkällan finns kvar. Ljudkällor i världar behåller den angivna inställningen för rumsligt ljud. Ljud från [CVR Particle Sound](/cck/components/cvr-particle-sound) följer samma regler för avatarer, props eller världar beroende på vilket innehåll de tillhör.

## Blockerat innehåll, Lookalikes och status på namnskylten [#blocked-content-lookalikes-and-the-nameplate-status]

När en avatar inte kan eller får läsas in för en betraktare visar spelet inte längre en ersättningsavatar med orsaken skriven direkt på den. Betraktaren ser bärarens [Lookalike](/avatars/lookalikes) eller reservfiguren, spelets inbyggda ersättningsfigur i bärarens spelarfärger, och orsaken visas som en statusrad på bärarens namnskylt. Om bäraren använder en generisk avatar ersätts en humanoid Lookalike eller reservfiguren av spelets generiska ersättningsmodell.

En Lookalike används bara om samtliga orsaker finns bland följande: inkompatibelt innehåll, en Build & Test-avatar eller förhandsvisning av en Lookalike, någon av storleksgränserna, inställningen Show Avatars for, taggarna Flashing Effects, Screen Effects eller Jumpscare, serverbearbetning eller Force Lookalike. Om skaparen har angett att kopian saknar alla avatarens taggar tillåts den även vid blockering av vuxeninnehåll eller taggarna Explicit, Suggestive, Violence, Gore och Horror. Utom vid Force Lookalike måste betraktarens inställning Show Lookalikes for omfatta bäraren. En betraktare som valt Force Hide för avataren får alltid se reservfiguren. Detsamma gäller om betraktarens exemplar inte kunde läsas in, då visas reservfiguren som ett rött hologram.

De gamla texterna på ersättningsavataren motsvarar följande statusar på namnskylten.

| Tidigare text på ersättningsavataren | Status på namnskylten |
|---------------------------------|------------------|
| Not Logged In | Not logged in, på den egna namnskylten i inloggningsrummet |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, vilket också omfattar misslyckad serverbearbetning och att bärarens egen klient inte kunde läsa in avataren |
| Content Incompatible | Incompatible, vilket också omfattar Build & Test-avatarer och numera även förhandsvisningar av Lookalikes |
| Blocked by Max Size | Download size eller Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, visas även vid Force Hide |
| Avatar Blocked by Visibility | Visibility, enligt inställningen Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | Taggens namn, följt av ` +` om flera orsaker gäller |

Nya statusar visar förlopp och individuell moderering: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike och Shown. Under [Lookalikes](/avatars/lookalikes#the-nameplate-status) finns en lista över alla statusar och deras betydelser.

När den egna avataren inte kan läsas in får spelaren själv bära reservfiguren som ett rött hologram. Lookalikes och reservfiguren genomgår inte samma filtrering eller förberedelser som en avatar. De ritas på samma spelarlager, `PlayerLocal` (8) för den egna avataren och `PlayerNetwork` (10) för andra spelares avatarer.

Props saknar ersättningsmodell. En blockerad prop spawnas helt enkelt inte. För en egen prop visas Your prop was removed i HUD tillsammans med orsaken ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size" eller taggnamnen). Egna props omfattas inte av synlighetsfiltret och props som spawnas av systemet blockeras aldrig.

## Vuxeninnehåll och innehållstaggar [#mature-content-and-content-tags]

Taggarna hämtas från innehållets metadata som anges vid uppladdning: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nakenhet), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` och `LongRangeAudio`. Spelet kontrollerar dem i följande ordning.

1. Om betraktaren valt Force Lookalike i den individuella modereringen för spelaren eller den aktuella avataren visas avatarens Lookalike (eller reservfiguren om en Lookalike saknas) före alla andra kontroller, med statusen Lookalike. Om avataren är märkt med `Explicit` eller `Gore` och betraktaren inte har aktiverat vuxeninnehåll blockeras den i stället som vuxeninnehåll (status Mature). Force Lookalike tillämpas aldrig på den egna avataren.
2. Avatarer och props som betraktaren valt Force Hide för blockeras. För avatarer visas statusen Self Moderation och för props meddelandet Prop Blocked by Self Moderation.
3. Innehåll märkt med `Explicit` eller `Gore` räknas som vuxeninnehåll. Om spelaren inte har aktiverat vuxeninnehåll (kontot måste äga upplåsningen och ha funktionen aktiverad) blockeras innehållet med statusen Mature (Prop Blocked for Mature Content för props), även om spelaren valt att visa det i den individuella modereringen.
4. Från och med detta steg visas innehåll som betraktaren valt Force Show för.
5. Var och en av taggarna `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` och `Jumpscare` blockerar innehållet om motsvarande inställning under Avatar Tag Blocking eller Prop Tag Blocking döljer det för spelaren som bär avataren eller spawnade propen. Explicit och Gore, Death, Cruelty har Hide som standard, medan övriga har Show.
6. Inställningen Show Avatars for eller Show Props for tillämpas (status Visibility). Den egna avataren och egna props undantas.
7. Avatarer och props som klarar kontrollerna kontrolleras först mot gränsen för nedladdningsstorlek och sedan mot gränsen för dekomprimerad storlek. Den egna avataren och innehåll som betraktaren valt Force Show för undantas.

Steg 5 och 6 kan båda gälla samtidigt. Då visas Visibility först i statusen, följt av ` +`. För avatarer visas bärarens Lookalike fortfarande vid Force Lookalike, Visibility, storleksgränserna och taggarna Flashing Effects, Screen Effects och Jumpscare. Utom vid Force Lookalike krävs även att betraktarens inställning Show Lookalikes for omfattar bäraren. Vid vuxeninnehåll och övriga taggar visas en Lookalike bara om skaparen har angett att den saknar alla avatarens taggar. Vid Force Hide visas alltid reservfiguren. Mer information finns under [Lookalikes](/avatars/lookalikes#content-tags-and-filters).

Taggarna `LoudAudio` och `LongRangeAudio` blockerar aldrig en hel avatar eller prop. Ljudfiltren i tabellen ovan verkar på komponenterna oavsett vilka taggar som angetts.

Med [Advanced Tagging](/cck/components/cvr-avatar) går det att märka enskilda GameObject på avatarer. Posterna gäller bara när Enable Advanced Tagging (`enableAdvancedTagging`) är aktiverat. Om inställningen är avstängd ignoreras även en ifylld lista vid alla kontroller nedan. När ett exemplar förbereds förstörs varje objekt vars taggar betraktaren filtrerar bort och dess `fallbackGameObject` aktiveras. Poster märkta med `Explicit` eller `Gore` tas även bort när betraktaren har stängt av vuxeninnehåll, och redan när paketet läses in om kontot saknar upplåsningen.

## Serverbearbetning [#server-processing]

ChilloutVR:s servrar bearbetar uppladdade avatarer, props och världar. Om API:t rapporterar att en uppladdning fortfarande bearbetas väntar spelet tills jobbet är klart innan filen laddas ner, utan tidsgräns. Enligt versionsinformationen för 2026.6.0 reparerar bearbetningen innehåll för den aktuella Unity-versionen och modifierar shaders utan SPI så att de kan renderas i VR. Ett Build & Test-paket läses in från den lokala disken och bearbetas aldrig.

| Innehåll | Under bearbetning | Misslyckad bearbetning | Pausad bearbetning |
|---------|-----------------------|-------------------|-------------------|
| Värld | Förloppsindikatorn visar Server Processing World. | HUD visar World unavailable, "Processing it failed, job <id>". Indikatorn visar Processing Failed. | HUD visar World unavailable, "Processing is paused for maintenance". Indikatorn visar Processing Paused. |
| Egen avatar | Spelaren bär reservfiguren och namnskylten visar statusen Processing. | HUD visar Avatar unavailable, "Processing it failed, job <id>", och spelaren bär reservfiguren som ett rött hologram. | HUD visar Avatar unavailable, "Processing is paused for maintenance", och spelaren bär reservfiguren som ett rött hologram. |
| En annan spelares avatar | Namnskylten visar Processing och betraktaren ser spelarens Lookalike eller reservfiguren. | Failed to load, reservfiguren som ett rött hologram | Processing paused, reservfiguren |
| Prop i en instans | Propen förblir i inläsningsläget för alla och läses in när bearbetningen är klar. | Spelaren som spawnade propen ser Your prop was removed, "Processing it failed, job <id>", och propen tas bort. | Propen läses inte in. |
| Prop som spawnas offline | HUD visar Prop is being processed, "It spawns once it's ready". Propen spawnas bara om spelaren fortfarande befinner sig i samma värld. | HUD visar Cannot spawn prop, "Processing it failed, job <id>". | HUD visar Cannot spawn prop, "Processing is paused for maintenance". |

När en prop inte får spawnas kan meddelandet Prop spawn refused även visas med "Prop is being processed", "Processing it failed" eller "Processing is paused for maintenance". I spelloggen anges misslyckad bearbetning av en värld som `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, pausad bearbetning som `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` och misslyckad bearbetning av en prop som `Prop <prop id> (<instance id>) failed processing, job <id>`. Ange jobb-ID vid rapportering av en misslyckad uppladdning.

## Filtrering av anpassade shaders [#custom-shader-filtering]

När inställningen Custom Shaders döljer shaders på en avatar eller prop får varje material i exemplaret en egen instans. Spelet söker på nytt efter instansens shader utifrån namnet med `Shader.Find`. Om en shader med samma namn hittas används den av materialet. Annars används Unitys shader `Standard`. Även material som enbart används vid animerade materialbyten omfattas, så ett materialbyte kan inte återinföra den ursprungliga shadern. Förhandsvisningen av avatarer i menyerna tillämpar bara filtren för partiklar och anpassade shaders.

Eftersom `Standard` behåller egenskaper med samma namn återges materialet ungefär som avsett efter bytet om huvudtexturen lagras i `_MainTex` och färgen i `_Color`.

## Shaders utan stöd för single pass instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderar VR i stereo med single pass instanced (SPI). Shaders som skrivits för det äldre bredbildsläget för stereo kan visas i bara ett öga. API:t kan fortfarande märka uppladdningar som innehåll utan SPI, men detaljsidorna varnar inte längre för det och spelet ersätter inte längre shaders på avatarer och props utan SPI, oavsett värld. Enligt versionsinformationen för 2026.6.0 modifierar ChilloutVR:s servrar numera innehåll utan SPI så att det renderas med SPI.

En värld som spelet fortfarande behandlar som en värld utan SPI renderas i VR med separata renderingspass som reservlösning. Varje öga renderas av en egen kamera och det globala shadernyckelordet `CVR_NON_SPI_HACK` är aktiverat. I spelloggen står `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Vid växling till VR i en sådan värld krävs inte längre någon bekräftelse. Skrivbordsläget påverkas inte, så testa äldre innehåll i VR.

## Kompatibilitetsåtgärder för äldre innehåll [#legacy-content-fixes]

Den aktuella spelbuilden reparerar inte längre äldre paket vid inläsning. En `MeshCollider` vars mesh inte kan läsas lämnas som den är. Innehåll märkt som utan SPI behåller sina shaders. Gräs på terräng i världar byggda med Unity 2019 får inte längre tillbaka paketets shader för vajande gräs. TextMeshPro-text i innehåll som byggts före Unity 6 får inte längre `keepGammaVertexColors`. Enligt versionsinformationen för 2026.6.0 reparerar ChilloutVR:s servrar i stället uppladdningar för den aktuella Unity-versionen (se [Serverbearbetning](#server-processing)). För världar byggda före Unity 6 slås TextMeshPro-materialens shaders fortfarande upp på nytt utifrån shadernamnet.

Unity måste kunna läsa en mesh för att bygga en Mesh Collider från den om collidern har andra inställningar än standardvärdena i Cooking Options eller om skalan är olikformig. Aktivera därför Read/Write för sådana meshar, eftersom spelet inte längre skapar en läsbar kopia.

## Materialinstanser [#material-instancing]

Avatarer och props får inte alltid en egen kopia av varje material. När Minimal Instancing (Settings, Experimental, Content Filter, aktiverat som standard) är aktiverat får ett inläst exemplar bara egna instanser av material som använder en renderingstextur. Alla material kopieras om innehållet har ett Lua- eller WASM-skript, om filtret för anpassade shaders ersätter innehållets shaders eller om spelaren stänger av inställningen. I övriga fall används paketets delade material av alla inlästa exemplar av samma avatar eller prop.

Renderingstexturer som används av kopierade material, kamerors renderingsmål och videospelarnas utdata får också egna kopior. Anpassade renderingstexturer i realtid uppdateras av spelet i stället för Unity. Om något material kopieras, kopieras även resursen av typen Animator Controller så att animationer för materialbyten pekar på kopiorna. Världar får aldrig separata material per exemplar.

I praktiken påverkar varje skrivning till ett delat material alla exemplar i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver till det delade materialet. För att ge enskilda avatarer olika utseenden kan materialegenskaper i stället animeras på renderaren, där Unity tillämpar egenskaperna per renderare utan att ändra själva resursen.

## Övriga ändringar som filtret alltid gör [#other-things-the-filter-always-does]

| Innehåll | Ändring |
|----|--------|
| Allt innehåll | Varje GameObject får taggen `Untagged`. Anrop till Unity-händelser stängs av om de saknar mål, anropar en otillåten typ eller metod för innehållstypen eller riktar sig till objekt utanför innehållet. |
| Avatarer och props | Renderare får sorteringslager `0` och högst `1` i sorteringsordning. En `Camera` utan måltextur tas bort och kamerans Depth begränsas till `1` till `99`. Alla ljudkällor får rumsligt ljud (se [Ljud](#audio)). |
| Världar | En `Camera` utan måltextur inaktiveras. Objekt på reserverade lager flyttas till `Default` (se [Lager](/cck/layers)). |
| Props | Objekt på lager som props inte får använda flyttas till `Default` (se [Lager](/cck/layers)). |
| Avatarer | Varje objekt flyttas till lagret för den lokala spelaren eller andra spelare. |

## Anpassning till innehållsfiltret [#making-your-content-survive-the-filter]

| Egenskap | Anpassning |
|------------|---------|
| Ljud | Håll antalet ljudkällor under 100 och anpassa ljuden till spatialiserarens räckviddsgränser (se [Ljud](#audio)), eftersom Spatial Blend inte kan göra dem hörbara överallt. Undvik också beroenden till ljudfilter, eftersom de flesta spelare bara tillåter dem för vänner. |
| Kameror och projektorer | Tilldela varje kamera en renderingstextur som mål och kontrollera att innehållet fortfarande ser rätt ut när kameror filtreras bort. |
| Anpassade shaders | Fyll i `_MainTex` och `_Color` så att materialet ser rimligt ut när `Standard` används som reservshader. Använd shaders med SPI-stöd. |
| Äldre uppladdningar | Ladda upp innehållet på nytt med aktuellt CCK. Spelet åtgärdar inte längre äldre innehåll vid inläsning. |
| Meshcolliders | Aktivera Read/Write för meshar som används av en Mesh Collider med andra inställningar än standardvärdena i Cooking Options eller med olikformig skala. |
| Taggade delar | Märk avataren efter dess faktiska innehåll och lägg till poster i Advanced Tagging med ett `fallbackGameObject` så att filtrerade delar får en ersättning. |
| Colliders, tyg och ljus | Behandla dem som valfria. Betraktaren kan stänga av var och en av dem. |
| Skript | Gör innehållet användbart även när skripten inte körs. Med standardinställningarna startas Lua-skript bara hos spelaren som bär avataren eller spawnade propen och hos spelarens vänner. På grenen med skriptstöd är WASM-skripten också tillgängliga enbart hos dessa spelare. På grenen public tas Lua- och WASM-skript bort helt. |
| Filstorlek | Håll avatarer och props under 200 MB vid nedladdning och 500 MB dekomprimerat, de gränser som varje spelare har från början. Använd ännu mindre storlekar för spelare som sänker gränserna. |
| Utseende när avataren inte visas | Kontrollera avatarens [Lookalike](/avatars/lookalikes), som spelare ser när de filtrerar eller döljer avataren eller ännu inte har läst in den. |
| GameObject-taggar | Undvik beroenden till dem. Alla återställs till `Untagged`. |
| Unity-händelser | Anropa bara tillåtna mål inom det egna innehållet. |
| Delade material | Räkna med att materialändringar visas på alla exemplar om materialet inte har en egen instans (se ovan). |

## Kameror som renderar till en textur [#cameras-that-render-to-a-texture]

När en kamera har renderat till en `targetTexture` kopplar spelet kameran till dess GameObject. När objektet inaktiveras stängs kameran av om den var på. När objektet aktiveras igen slås kameran på, även om ett skript eller en animation stängde av den under tiden. En kamera som stängs av genom att kamerakomponenten inaktiveras medan dess GameObject är inaktivt slås därför på igen när objektet aktiveras.

## Vidare läsning [#related]

[Tillåtna komponenter](/cck/allowed-components) listar vilka komponenter varje innehållstyp får behålla och hur borttagna komponenter kan identifieras, [Innehållsgränser](/cck/content-limits) anger gränser per innehållstyp, [Lager](/cck/layers) beskriver lagerreglerna och [Lookalikes](/avatars/lookalikes) förklarar vad spelare ser i stället för en avatar som inte visas. Sidorna under [CCK:s komponentreferens](/cck/components/) anger vilken filterkategori varje komponent tillhör.
