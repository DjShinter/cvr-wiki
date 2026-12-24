---
title: "Innehållsfiltrering"
description: "Spelets hantering när avatarer, props och världar läses in, med spelarfilter, blockerat innehåll, ersättningsavatar, shaderfiltrering, hantering utan SPI, äldre kompatibilitetsåtgärder och materialinstanser."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Alla avatarer, props och världar går genom spelets innehållsfilter innan de visas i scenen. Filtret tar bort otillåtna komponenter och sådana som betraktaren har stängt av, ersätter shaders vid behov och kan skapa materialinstanser för enskilda kopior. Därför kan innehåll som fungerar i redigeraren behöva anpassas för att återges på samma sätt hos andra spelare.

## Inläsningsförlopp [#the-load-pipeline]

1. Spelet kontrollerar blockeringsgrunder som individuell moderering, innehållstaggar och synlighet samt spelarens maximala nedladdningsstorlek innan avataren hämtas. Om ingen i instansen skulle visa avataren hämtas den inte, och bäraren får ersättningsavataren.
2. Paketet monteras. Spelet läser kompatibilitetsversionen från API:t och hämtar ur pakethuvudet uppgift om huruvida paketet byggdes med Unity 2019. Båda uppgifterna avgör vilka kompatibilitetsåtgärder som tillämpas.
3. **Källpasset** körs en gång per paket, på prefaben. Det tar bort alla komponenttyper som saknar en regel för innehållstypen enligt [tillåtna komponenter](/cck/allowed-components), stänger av otillåtna UnityEvent-anrop, återställer alla GameObject-taggar till `Untagged`, korrigerar lager och förbereder läsbara meshcolliders.
4. Varje kopia skapas inaktiv och går genom **instanspasset**. Då tillämpas betraktarens filter, komponentgränser räknas per kopia, avatarer flyttas till spelarlagren och material kopieras. Alla pågående inläsningar delar en tidsbudget på 3 ms per bildruta.
5. Om instanspasset kastar ett undantag visas ersättningsavataren med texten `Error`. Ett undantag vid filtrering av en enskild komponent förstör bara den komponenten, och inläsningen fortsätter.

Världar genomgår båda passen på scenen samtidigt, och på nytt för varje prefab som därefter skapas. Betraktarens filterinställningar tillämpas aldrig på världar, så ingen av växlarna nedan tar bort världsinnehåll.

## Filterinställningar [#filter-settings]

Varje spelare ställer in filtren separat för avatarer och props. Varje filter har tre lägen som lagras som ett heltal.

| Värde | Betydelse |
|-------|---------|
| `0` | Tas bort för alla. |
| `1` | Tas bort om innehållet inte tillhör en vän. För avatarer ska bäraren vara en vän och för props spelaren som spawnade propen. Den egna avataren och egna props behandlas som vänners innehåll. |
| `2` | Tas aldrig bort. |

Tabellen visar vad varje filter tar bort, vilken `Removable`-flagga som anges i komponentregeln och vilka standardvärden som gäller. Nycklarna för avatarer börjar med `ContentFilter<Name>` och nycklarna för props med `ContentFilterProps<Name>`, om inget annat anges.

| Filter (`Name`) | Flagga i `Removable` | Effekt | Standard för avatar | Standard för prop |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), även `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) och alla ljudfilter tas bort | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unitys ljudfilter för chorus, distorsion, eko, högpass, lågpass och efterklang samt `SteamAudioSource` tas bort | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Alla `AudioSource` med Spatial Blend under `1` tas bort | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, dess renderare och kraftfält tas bort | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light` tas bort och modulen Lights i partikelsystem stängs av | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider och Mesh Collider samt Wheel Collider på avatarer tas bort | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | På avatarer tas alla colliders bort utom utlösare på den egna avataren. På props tas solida colliders bort, medan utlösare och Wheel Collider behålls men slutar kollidera med den lokala spelaren | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Solida colliders på den egna avataren tas bort | bara den egna avataren | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Partikelkollisioner med den lokala spelarens lager tas bort | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone samt bone cloth och bone spring från Magica Cloth tas bort | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh cloth från Magica Cloth tas bort | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Colliders från Dynamic Bone och Magica Cloth tas bort | 2 | 2 |
| `InteractionMovementParentEnabled` (gemensamt) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | bara props | 1 |
| `WindZones` | `WindZone` (32768) | Vindzoner från Unity och Magica tas bort | bara props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | bara props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | bara props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Shaders ersätts enligt reglerna nedan. Inga komponenter tas bort | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua-skript startas inte | 1 | 1 |

När spelaren väljer **Show** för en avatar i den individuella modereringen behålls kameror, ljus, dynamiska ben och meshar, dynamikcolliders och skript även om filtret annars skulle ta bort dem. Ljud, partiklar, colliders och shaders filtreras fortfarande.

Skript kan bara köras på grenarna med skriptstöd. På standardgrenen `public` saknar Lua- och WASM-komponenter regler i listan över tillåtna komponenter. De tas därför bort från alla avatarer, props och världar.

Colliders som behålls på avatarer får en kinematisk `Rigidbody` utan gravitation om ingen sådan finns. Solida colliders under höftbenet på den egna avataren tas alltid bort så att de inte kan knuffa spelaren. Partikelkollisioner på avatarer och props träffar aldrig lager 2 (`Ignore Raycast`), och colliderkraften begränsas till `1000000`.

## Gränser vid filtrering [#limits-applied-while-filtering]

Vissa komponenter räknas per inläst kopia. Överskjutande komponenter tas bort efter 100 ljudkällor och 100 ljudfilter på avatarer och props, och efter en videospelare per prop. Övriga gränser och gränserna i den experimentella inställningen Advanced Safety finns under [innehållsgränser](/cck/content-limits).

## Blockerat innehåll och ersättningsavatar [#blocked-content-and-the-fallback-avatar]

Om en avatar inte kan eller får läsas in får bäraren spelets ersättningsavatar, som visar orsaken som text. Orsakerna hämtas från flagguppräkningen `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Orsak | Värde | Text på ersättningsavataren | Förklaring |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar i inloggningsrummet. |
| `AvatarRemoved` | 2 | Avatar Removed | Avataren är inte längre tillgänglig. |
| `LoadFailed` | 4 | Failed to load Avatar | Paketet kunde inte användas för att spawna avataren. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Resurspaketet kunde inte läsas in. |
| `AsyncError` | 16 | Async Error | En konfigurationsuppgift misslyckades efter filtrering. |
| `FilterError` | 32 | Error | Innehållsfiltret kastade ett undantag. |
| `Incompatible` | 64 | Content Incompatible | API:t markerar avataren som inkompatibel på grund av fel plattform, en version som saknar stöd eller en ogiltig nyckel. |
| `MaxSize` | 128 | Blocked by Max Size | Filen är större än spelarens `ContentFilterMaxDLSize` (i MB, `0` betyder obegränsat). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Spelaren blockerade bäraren eller avataren. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Spelaren valde att dölja avataren. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Avataren är märkt med `Explicit` eller `Gore` och spelaren har inte aktiverat vuxeninnehåll. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Spelarens `ContentFilterVisibility` döljer avatarer för andra än vänner eller för alla. |
| `Explicit` to `Jumpscare` | 8192 to 1048576 | Avatar Blocked by (tag names) | Avataren har en tagg som spelaren filtrerar bort enligt reglerna nedan. |

Ersättningsavataren ligger på samma spelarlager som en vanlig avatar och går genom samma instanspass. Blockerade props spawnas inte. I stället visas orsaken i HUD, exempelvis ”Prop Blocked by Self Moderation”, ”Blocked by Max Size” eller taggnamnen. Storleksgränsen för props använder `ContentFilterPropsMaxDLSize`. Egna props omfattas inte av synlighetsfiltret och props som spawnas av systemet blockeras aldrig.

## Vuxeninnehåll och innehållstaggar [#mature-content-and-content-tags]

Taggarna hämtas från metadata som anges vid uppladdning. De tillgängliga taggarna är `Gore`, `Horror`, `Jumpscare`, `Explicit` (nakenhet), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` och `LongRangeAudio`. Spelet kontrollerar dem i följande ordning.

1. Spelet blockerar avatarer och props som spelaren valt att dölja med orsaken `Hidden`.
2. Spelet räknar innehåll märkt `Explicit` eller `Gore` som vuxeninnehåll. Om kontot inte har låst upp och aktiverat vuxeninnehåll blockeras det med orsaken `MatureContent`, även om spelaren valt att visa det via individuell moderering.
3. Spelet visar från och med detta steg allt innehåll som spelaren uttryckligen valt att visa.
4. Spelet kontrollerar `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` och `Jumpscare`. Varje tagg blockerar innehållet om motsvarande filter tar bort det för avatarens bärare eller spelaren som spawnade propen. `Explicit` och `Gore` har standardvärdet `0`, medan övriga har `2`.
5. Spelet tillämpar synlighetsfiltret sist.

Taggarna `LoudAudio` och `LongRangeAudio` blockerar aldrig en hel avatar eller prop. Ljudfiltren i tabellen verkar på komponenterna oberoende av taggarna.

Med [Advanced Tagging](/cck/components/cvr-avatar) kan enskilda GameObject på avatarer märkas. I instanspasset förstörs alla poster med en tagg som betraktaren filtrerar bort. Deras `fallbackGameObject` aktiveras då. Poster märkta `Explicit` eller `Gore` tas också bort när betraktaren har stängt av vuxeninnehåll och redan i källpasset om kontot inte har låst upp det.

## Filtrering av anpassade shaders [#custom-shader-filtering]

När `CustomShaders` filtreras för en avatar eller prop får varje material i kopian en egen instans. Spelet söker på nytt upp instansens shader efter namn med `Shader.Find`. Om en shader med det namnet hittas används den, annars används Unitys `Standard`. Även material som bara används av animerade materialbyten omfattas, så ett byte kan inte återinföra den ursprungliga shadern. Förhandsvisningen i menyn använder bara filtren för partiklar och anpassade shaders.

Eftersom `Standard` behåller egenskaper med samma namn återges materialet ungefär som tidigare om huvudtexturen ligger i `_MainTex` och färgen i `_Color`.

## Shaders utan stöd för single pass instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderar VR i stereo med single pass instanced (SPI). Shaders för det äldre bredbildsläget för stereo kan visas i bara ett öga. API:t anger en kompatibilitetsversion för varje avatar, prop och värld, och innehåll märkt `NotSpi` kan åtgärdas med `ShaderReplacement`. Nästa steg beror på världen och hanteras av `ABI_RC.Core.LegacyMitigation.NonSpiHelper`.

| Aktuell värld | Läge | Metod | Effekt |
|---------------|-----------|----------|--------|
| Utan SPI | VR eller skrivbord | Manuella renderingspass | I VR renderas varje öga av en egen kamera och det globala shadernyckelordet `CVR_NON_SPI_HACK` är aktivt. Avatarer och props utan SPI behåller sina shaders. Världens egna shaders ersätts aldrig. |
| SPI | VR | Shaderersättning | Shaders på avatarer och props utan SPI söks upp efter namn på samma sätt som i filtret för anpassade shaders. |
| SPI | Skrivbord | Ingen | Inga ändringar. |

Vid växling mellan skrivbordsläge och VR väljs metoden på nytt och shaders som ännu väntar på ersättning byts ut. API:t kan också markera ett paket utan SPI för att hoppa över kompatibilitetsåtgärderna, exempelvis efter serverbearbetning. Spelet behandlar då paketet som modernt innehåll. Skrivbordsläget behöver inte åtgärderna, så innehåll utan SPI behöver provas i VR i en modern värld.

## Kompatibilitetsåtgärder för äldre innehåll [#legacy-content-fixes]

Varje paket tilldelas en uppsättning `ContentFixes` när det monteras.

| Åtgärd | Värde | Gäller | Effekt |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Alla paket | En `MeshCollider` vars mesh inte kan läsas får en läsbar kopia, utom när den använder standardinställningarna för Cooking Options vid likformig skala. |
| `ShaderReplacement` | 2 | Kompatibilitetsversion `NotSpi` | Tillåter shaderersättningen som beskrivs ovan. |
| `TerrainFoliage` | 4 | Paket byggda med Unity 2019 | I världar med terräng återställs gräs som lästs in som `Legacy Shaders/Diffuse` till paketets shader `Hidden/TerrainEngine/Details/WavingDoublePass`. |

För världar som byggts före Unity 6 slås shadernamnet för TextMeshPro-material också upp på nytt.

## Materialinstanser [#material-instancing]

Avatarer och props får inte alltid en egen kopia av varje material. Med den experimentella inställningen `ExperimentalContentFilterMinimalInstancing` aktiverad, vilket är standard, får varje inläst kopia bara egna materialinstanser för material som använder en renderingstextur. Alla material kopieras om innehållet har ett Lua- eller WASM-skript, om shaders ersätts av filtret eller för att de saknar SPI, eller om spelaren stänger av inställningen. Övriga material delas mellan alla inlästa kopior av samma avatar eller prop och hämtas från paketet.

Renderingstexturer som används av kopierade material samt måltexturer för kameror och videospelare får också egna kopior. Spelet uppdaterar anpassade renderingstexturer i realtid i stället för Unity. Om något material kopieras, kopieras även Animator Controller så att animerade materialbyten pekar på kopiorna. Världar får aldrig separata material per kopia.

En skrivning till ett delat material påverkar alla kopior i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver till det delade materialet. För ett utseende som skiljer sig mellan avatarer kan materialegenskaperna animeras på renderaren, där Unity tillämpar dem per renderare utan att ändra materialresursen.

## Övriga ändringar som filtret alltid gör [#other-things-the-filter-always-does]

| Innehåll | Ändring |
|----|--------|
| Allt innehåll | Varje GameObject får taggen `Untagged`. UnityEvent-anrop stängs av om de saknar mål, anropar en otillåten typ eller metod för innehållstypen eller pekar på objekt utanför innehållet. |
| Avatarer och props | Renderare får sorteringslager `0` och högst `1` i sorteringsordning. En `Camera` utan måltextur tas bort och kamerans Depth begränsas till `1` till `99`. Ljudkällor med Spatial Blend `1` får rumsligt ljud. |
| Världar | En `Camera` utan måltextur inaktiveras. Objekt på reserverade lager flyttas till `Default`, se [lager](/cck/layers). Alla UnityEvent-anrop i en scen utan `CVRWorld` stängs av. |
| Props | Objekt på lager som props inte får använda flyttas till `Default`, se [lager](/cck/layers). |
| Avatarer | Varje objekt flyttas till lagret för den egna eller andra spelares avatarer. |

## Anpassning till innehållsfiltret [#making-your-content-survive-the-filter]

| Egenskap | Anpassning |
|------------|---------|
| Ljud | Ange Spatial Blend till `1` utom för ljud som måste höras överallt och håll antalet ljudkällor under 100. De flesta spelare tillåter bara ljudfilter för vänner, så innehållet behöver fungera även utan dem. |
| Kameror och projektorer | Tilldela varje kamera en måltextur och kontrollera utseendet med kamerafiltret aktivt. |
| Anpassade shaders | Fyll i `_MainTex` och `_Color` så att materialet fungerar med `Standard` som reserv och använd shaders med SPI-stöd. |
| Äldre uppladdningar | Ladda upp innehållet på nytt med aktuellt CCK. Innehåll märkt som utan SPI eller byggt med Unity 2019 omfattas av kompatibilitetsåtgärderna ovan. |
| Taggade delar | Märk avataren efter dess faktiska innehåll och använd en `fallbackGameObject` i poster för Advanced Tagging så att filtrerade delar får en ersättning. |
| Colliders, tyg och ljus | Planera för att betraktaren kan stänga av var och en av dem. |
| Skript | Gör innehållet användbart utan skript. Som standard körs skript bara för vänner och på den stabila grenen tas de bort. |
| Filstorlek | Håll paketet litet eftersom spelare kan ange maximal nedladdningsstorlek. |
| GameObject-taggar | Undvik beroenden till taggar. Alla återställs till `Untagged`. |
| UnityEvents | Anropa bara tillåtna mål inom samma innehåll. |
| Delade material | Räkna med att materialändringar visas på alla kopior om materialet inte har en egen instans. |

## Kameror som renderar till en textur [#cameras-that-render-to-a-texture]

Första gången en kamera renderar till en `targetTexture` lägger spelet till `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (i `Assembly-CSharp.dll`) på kamerans GameObject. När objektet inaktiveras stänger komponenten av kameran om den var på. När objektet aktiveras igen slås kameran på, även om ett skript eller en animation stängde av kameran under tiden. En kamera som stängs av genom att kamerakomponenten inaktiveras medan objektet är inaktivt kan därför slås på när objektet aktiveras.

## Vidare läsning [#related]

[Tillåtna komponenter](/cck/allowed-components) listar vad varje innehållstyp får behålla. [Innehållsgränser](/cck/content-limits) anger gränser per innehållstyp och [lager](/cck/layers) beskriver lagerreglerna. Sidorna i [CCK:s komponentreferens](/cck/components/) visar vilken filterkategori som gäller för respektive komponent.

## Källa [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` and `ABI_RC.Core.LegacyMitigation.NonSpiHelper` in `Assembly-CSharp.dll`.
