---
title: "Pag-filter ng Content"
description: "Pagproseso ng laro sa pag-load ng avatar, prop o world, kabilang ang mga filter ng manlalaro, naka-block na content, fallback avatar, pag-filter ng shader, non-SPI, legacy fix at material instancing."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Dumaraan sa content filter ng laro ang bawat avatar, prop at world bago lumitaw sa scene. Inaalis ng filter ang mga component na hindi pinapayagan o ini-off ng tumitinging manlalaro, pinapalitan ang mga shader kung kailangan, at kinokopya ang mga material para sa mga naka-load na kopya. Ipinapaliwanag nito kung bakit may gumagana sa editor pero nawawala sa laro at kung ano ang maaaring baguhin upang makita ng ibang manlalaro ang content ayon sa pagkakabuo nito.

## Mga yugto ng pag-load [#the-load-pipeline]

1. Bago mag-download ng avatar, suriin ang mga dahilan ng pag-block sa avatar (self moderation, mga tag ng content at visibility) at ang maximum na laki ng download na itinakda ng manlalaro. Laktawan ang pag-download kung walang manlalaro sa instance na magpapakita ng avatar at gamitin ang fallback avatar para sa gumagamit nito.
2. I-mount ang bundle. Basahin sa API ang compatibility version ng content at sa header ng bundle kung binuo ito gamit ang Unity 2019. Batay sa dalawa ang mga legacy fix na ilalapat.
3. Isagawa ang **source pass** nang isang beses bawat bundle sa prefab. Alisin ang mga type ng component na walang tuntunin para sa uri ng content (tingnan ang allowlist sa [Mga Pinapayagang Component](/cck/allowed-components)), i-disable ang mga UnityEvent call na hindi pinapayagan, i-reset sa `Untagged` ang tag ng bawat GameObject, ayusin ang layer at ihanda ang mga nababasang collider mesh.
4. Gumawa ng inactive na instance para sa bawat kopya at isagawa ang **instance pass**. Ilapat ang filter ng tumitinging manlalaro, bilangin ang mga component ayon sa limitasyon ng bawat kopya, ilipat ang avatar sa mga layer ng manlalaro at kopyahin ang mga material. Hatiin ang trabaho sa mga frame sa loob ng pinagsasaluhang budget na 3 ms bawat frame para sa lahat ng kasabay na pag-load.
5. Kapag naglabas ng exception ang instance pass, palitan ang avatar ng fallback avatar na may tekstong `Error`. Kapag isang component lamang ang naglabas ng exception habang fina-filter, alisin ang component na iyon at ipagpatuloy ang pagproseso ng iba.

Sabay na isinasagawa ang dalawang pass sa scene ng world, at inuulit ang mga ito sa bawat prefab na ginagawa nitong instance sa susunod. Hindi nalalapat sa world ang mga filter ng tumitinging manlalaro, kaya walang inaalis sa world ang mga toggle sa ibaba.

## Mga setting ng filter [#filter-settings]

Magkahiwalay ang mga filter na itinatakda ng bawat manlalaro para sa avatar at prop. May tatlong value ang bawat filter at integer ang gamit sa pag-store.

| Value | Kahulugan |
|-------|---------|
| `0` | Inaalis para sa lahat. |
| `1` | Inaalis maliban kung sa kaibigan ang content (avatar na ginagamit o prop na ini-spawn ng kaibigan). Itinuturing na sa kaibigan din ang sariling avatar at prop ng manlalaro. |
| `2` | Hindi kailanman inaalis. |

Nakalista ang inaalis ng bawat filter, ang flag na `Removable` na itinatakda nito sa tuntunin ng component, at ang mga default. Karaniwang `ContentFilter<Name>` ang key para sa avatar at `ContentFilterProps<Name>` para sa prop, maliban kung may ibang nakasaad sa talaan.

| Filter (`Name`) | Flag na `Removable` | Mga inaalis | Default sa avatar | Default sa prop |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), pati `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) at lahat ng audio filter | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Mga audio filter ng Unity (chorus, distortion, echo, high pass, low pass, reverb) at `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Bawat `AudioSource` na mas mababa sa `1` ang Spatial Blend | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, ang renderer nito at mga force field | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`, at ino-off ang Lights module ng mga particle system | 2 | 2 |
| `Collider` | `Colliders` (64) | Mga box, capsule, sphere at mesh collider (pati mga wheel collider sa avatar) | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Sa avatar, lahat ng collider maliban sa trigger sa lokal na avatar. Sa prop, mga solid collider. Nananatili ang mga trigger at wheel collider pero hindi na bumabangga sa lokal na manlalaro. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Mga solid collider sa lokal na avatar | Lokal na avatar lamang | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Particle collision sa layer ng lokal na manlalaro | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone at mga bone cloth at bone spring ng Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mga mesh cloth ng Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Mga collider ng Dynamic Bone at Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (pinagsasaluhan) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | Sa mga prop lamang | 1 |
| `WindZones` | `WindZone` (32768) | Mga wind zone ng Unity at Magica | Sa mga prop lamang | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | Sa mga prop lamang | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | Sa mga prop lamang | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Pinapalitan ang mga shader (tingnan sa ibaba). Walang inaalis. | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Hindi nagsisimula ang mga Lua script | 1 | 1 |

Kapag pinili ng manlalaro ang **Show** para sa avatar sa self moderation, pinananatili ang mga camera, ilaw, Dynamic Bones, Dynamic Mesh, mga dynamics collider at mga script kahit aalisin sana ang mga iyon ng filter. Nalalapat pa rin ang pag-filter ng audio, mga particle, mga collider at mga shader.

Sa mga scripting branch lamang may epekto ang setting para sa mga script. Sa default na branch na `public`, walang tuntunin sa allowlist para sa mga Lua at WASM component, kaya inaalis ang mga ito sa bawat avatar, prop at world.

Sa avatar, nilalagyan ng kinematic na `Rigidbody` na walang gravity ang mga natitirang collider kung wala pa nito. Palaging inaalis ang mga solid collider sa ilalim ng hips bone ng lokal na avatar upang hindi maitulak ang lokal na manlalaro. Walang particle collision sa layer 2 (`Ignore Raycast`) sa avatar at prop, at nililimitahan sa `1000000` ang collider force.

## Mga limitasyon sa pag-filter [#limits-applied-while-filtering]

Binibilang ang ilang component sa bawat naka-load na kopya at inaalis ang lampas sa limitasyon. Hanggang 100 audio source at 100 audio filter sa bawat avatar o prop, at isang video player bawat prop. Nasa [Mga Limitasyon sa Content](/cck/content-limits) ang iba pang bilang at ang mga limitasyong maaaring i-on ng manlalaro sa eksperimental na Advanced Safety.

## Naka-block na content at fallback avatar [#blocked-content-and-the-fallback-avatar]

Kapag hindi maaaring i-load ang avatar, fallback avatar ng laro ang ginagamit ng manlalaro. Nakalagay sa mismong avatar ang dahilan, mula sa flag enum na `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Dahilan | Value | Text sa fallback avatar | Sanhi |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar ng manlalaro sa login room. |
| `AvatarRemoved` | 2 | Avatar Removed | Hindi na available ang avatar. |
| `LoadFailed` | 4 | Failed to load Avatar | Nabigo ang pag-spawn mula sa bundle. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Hindi na-load ang asset bundle. |
| `AsyncError` | 16 | Async Error | Nabigo ang setup task pagkatapos mag-filter. |
| `FilterError` | 32 | Error | Naglabas ng exception ang content filter. |
| `Incompatible` | 64 | Content Incompatible | Minarkahan ng API na hindi compatible ang avatar (maling platform, hindi suportadong bersiyon o walang valid key). |
| `MaxSize` | 128 | Blocked by Max Size | Mas malaki ang file kaysa sa `ContentFilterMaxDLSize` ng manlalaro (sa MB, `0` kung walang limitasyon). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Hinarang ng manlalaro ang gumagamit ng avatar o ang mismong avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Sadyang itinago ng manlalaro ang avatar. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | May tag na `Explicit` o `Gore` at naka-off ang mature content ng manlalaro. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Itinatago ng `ContentFilterVisibility` ng manlalaro ang mga avatar ng hindi kaibigan o ng lahat. |
| `Explicit` hanggang `Jumpscare` | 8192 hanggang 1048576 | Avatar Blocked by (mga pangalan ng tag) | May tag ang avatar na fina-filter ng manlalaro (tingnan sa ibaba). |

Nasa parehong mga layer ng manlalaro ang fallback avatar at dumaraan din ito sa parehong instance pass. Walang fallback model ang prop. Nilalaktawan ang pag-spawn sa naka-block na prop at ipinapakita sa HUD ang dahilan, gaya ng “Prop Blocked by Self Moderation”, “Blocked by Max Size” o ang pangalan ng mga tag. Ginagamit ang `ContentFilterPropsMaxDLSize` sa pagsusuri ng maximum na laki ng prop. Nilalaktawan ang visibility filter para sa sariling prop ng manlalaro, at hindi kailanman bina-block ang prop na ini-spawn ng system.

## Mature content at mga tag ng content [#mature-content-and-content-tags]

Mula sa metadata ng content ang mga tag na itinakda sa pag-upload, kabilang ang `Gore`, `Horror`, `Jumpscare`, `Explicit` (kahubaran), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` at `LongRangeAudio`. Sinusuri ng laro ang mga ito sa ganitong pagkakasunod.

1. I-block bilang `Hidden` ang avatar o prop na sadyang itinago.
2. Ituring na mature content ang may tag na `Explicit` o `Gore`. I-block ito bilang `MatureContent` kung hindi naka-enable ang mature content. Kailangang may unlock ang account at naka-on ito. Hindi napapawalang-bisa ang block sa pagpili ng Show sa self moderation.
3. Ipakita mula sa puntong ito ang content na piniling sapilitang ipakita.
4. Para sa bawat isa sa `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` at `Jumpscare`, i-block ang content kung inaalis ito ng katugmang filter para sa gumagamit ng avatar o nag-spawn ng prop. `0` ang default ng `Explicit` at `Gore`, at `2` sa iba.
5. Ilapat sa huli ang visibility filter.

Hindi kailanman bina-block ng tag na `LoudAudio` o `LongRangeAudio` ang buong avatar o prop. Sa mga component nalalapat ang mga audio filter sa itaas anuman ang mga tag.

Sa avatar, maaaring mag-tag ng indibidwal na GameObject gamit ang [Advanced Tagging](/cck/components/cvr-avatar). Sa instance pass, inaalis ang bawat entry na may tag na fina-filter ng tumitinging manlalaro at ino-on ang `fallbackGameObject` nito. Inaalis din ang mga entry na may tag na `Explicit` o `Gore` kapag naka-off ang mature content ng manlalaro. Kung hindi pa ito naa-unlock ng account, sa source pass pa lamang inaalis na ang mga entry.

## Pag-filter ng custom shader [#custom-shader-filtering]

Kapag naka-filter ang `CustomShaders` para sa avatar o prop, gumagawa ng sariling instance ng bawat material sa kopya at muling hinahanap ang shader ayon sa pangalan gamit ang `Shader.Find`. Kung makakita ng shader na may ganoong pangalan, iyon ang ginagamit ng material. Kung wala, ginagamit ang `Standard` shader ng Unity. Kasama ang mga material na ginagamit lamang sa pagpapalit ng material sa animation, kaya hindi maibabalik ng animation ang orihinal na shader. Mga filter lamang para sa particle at custom shader ang ginagamit sa preview ng avatar sa menu.

Pinananatili ng `Standard` ang mga property na may kaparehong pangalan. Kung nasa `_MainTex` din ang pangunahing texture ng material at nasa `_Color` ang kulay, halos pareho pa rin ang hitsura sa fallback shader.

## Mga shader na walang suporta sa single pass instanced [#shaders-without-single-pass-instanced-support]

Gumagamit ang ChilloutVR ng single pass instanced (SPI) stereo sa pag-render ng VR. Maaaring lumabas sa isang mata lamang ang mga shader para sa lumang double-wide stereo. Binibigyan ng API ng compatibility version ang bawat avatar, prop at world, at nakatatanggap ng fix na `ShaderReplacement` ang may markang `NotSpi`. Ang kasalukuyang world ang batayan ng susunod na hakbang, sa pamamagitan ng `ABI_RC.Core.LegacyMitigation.NonSpiHelper`.

| Kasalukuyang world | Mode | Paraan | Epekto |
|---------------|-----------|----------|--------|
| Non-SPI | VR o desktop | Manual na multi-pass | Sa VR, may sariling camera ang bawat mata at naka-on ang global na shader keyword na `CVR_NON_SPI_HACK`. Pinananatili ng non-SPI na avatar at prop ang sariling shader. Hindi pinapalitan ang shader ng mismong world. |
| SPI | VR | Pagpapalit ng shader | Parehong paghahanap ayon sa pangalan gaya ng custom shader filter ang ginagamit sa mga non-SPI na avatar at prop. |
| SPI | Desktop | Wala | Walang pagbabago. |

Sa paglipat sa pagitan ng desktop at VR, muling pinipili ang paraan at pinapalitan ang mga shader na naghihintay nito. Maaari ring markahan ng API ang non-SPI bundle upang laktawan ang mga legacy na pag-aangkop, halimbawa kapag naproseso na ito sa server. Itinuturing ito ng laro na modernong content. Hindi kailangan sa desktop mode ang pag-aangkop na ito, kaya subukan lagi ang non-SPI content sa VR sa modernong world.

## Mga pagwawasto para sa lumang content [#legacy-content-fixes]

Nakatatanggap ang bawat bundle ng set ng `ContentFixes` sa pag-mount.

| Fix | Value | Saklaw | Gamit |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Bawat bundle | Binibigyan ng nababasang kopya ang `MeshCollider` na may mesh na hindi nababasa, maliban kung default ang cooking option at pantay ang scale sa bawat axis. |
| `ShaderReplacement` | 2 | Compatibility version na `NotSpi` | Pinapayagan ang pagpapalit ng shader na inilalarawan sa itaas. |
| `TerrainFoliage` | 4 | Mga bundle na binuo gamit ang Unity 2019 | Sa world na may terrain, ibinabalik sa shader na `Hidden/TerrainEngine/Details/WavingDoublePass` ng bundle ang damong na-load bilang `Legacy Shaders/Diffuse`. |

Para sa mga world na binuo bago ang Unity 6, muling hinahanap ang mga material ng TextMeshPro ayon sa pangalan ng shader.

## Material instancing [#material-instancing]

Hindi palaging may sariling kopya ng bawat material ang mga avatar at prop. Kapag naka-on ang eksperimental na `ExperimentalContentFilterMinimalInstancing`, gaya ng default, sariling instance lamang ng material na may render texture ang makukuha ng naka-load na kopya. Kinokopya ang bawat material kung may Lua o WASM script ang content, kung pinapalitan ang mga shader nito dahil sa custom shader filter o non-SPI replacement, o kung ini-off ng manlalaro ang setting. Nananatiling shared material mula sa bundle ang iba at ginagamit iyon ng bawat naka-load na kopya ng parehong avatar o prop.

Nagkakaroon din ng sariling kopya ang mga render texture na ginagamit ng mga kinopyang material, mga target ng camera at mga output ng video player. Ang laro mismo ang nag-a-update sa realtime na custom render texture. Kapag may kinopyang material, kinokopya rin ang Animator Controller upang sa mga kopya nakaturo ang mga animation na nagpapalit ng material. Hindi gumagawa ng material na hiwalay sa bawat kopya para sa world.

Ang anumang sumusulat sa shared material ay nagbabago sa lahat ng kopya sa instance. Sa shared material sumusulat ang [CVR Material Driver](/cck/components/cvr-material-driver). Para sa hitsurang hiwalay sa bawat avatar, i-animate ang mga material property sa renderer upang mailapat ng Unity sa renderer mismo ang mga ito.

## Iba pang laging binabago ng filter [#other-things-the-filter-always-does]

| Saklaw | Pagbabago |
|----|--------|
| Lahat ng content | Nagiging `Untagged` ang tag ng bawat GameObject. Ino-off ang mga UnityEvent call na walang target, tumatawag sa type o method na hindi pinapayagan sa uri ng content, o may target na object sa labas ng content. |
| Mga avatar at prop | Itinatakda sa sorting layer na `0` at sorting order na hanggang `1` ang mga renderer. Inaalis ang `Camera` na walang target texture at nililimitahan ang camera depth sa `1` hanggang `99`. Ginagawang spatialized ang audio source na may Spatial Blend na `1`. |
| Mga world | Dini-disable ang `Camera` na walang target texture. Inililipat sa `Default` ang object sa nakalaang layer (tingnan ang [Mga Layer](/cck/layers)). Dini-disable ang lahat ng UnityEvent call ng scene na walang `CVRWorld`. |
| Mga prop | Inililipat sa `Default` ang object sa layer na hindi magagamit ng prop (tingnan ang [Mga Layer](/cck/layers)). |
| Mga avatar | Inililipat ang bawat object sa layer ng lokal o remote na manlalaro. |

## Paghahanda ng content para sa filter [#making-your-content-survive-the-filter]

| Ginagamit | Paghahanda |
|------------|---------|
| Audio | Itakda sa `1` ang Spatial Blend maliban kung kailangang marinig ang tunog saanman, at gumamit ng mas kaunti sa 100 source. Iwasang umasa sa audio filter dahil para lamang sa mga kaibigan ito pinapayagan ng karamihan sa mga manlalaro. |
| Mga camera at projector | Magtalaga ng target render texture sa bawat camera at tiyaking maayos pa rin ang hitsura ng content kapag na-filter ang mga camera. |
| Mga custom shader | Punan ang `_MainTex` at `_Color` upang manatiling angkop ang hitsura sa fallback na `Standard`, at gumamit ng mga shader na sumusuporta sa SPI. |
| Mga lumang upload | I-upload muli gamit ang kasalukuyang CCK. Dumaraan sa mga legacy na hakbang sa itaas ang content na non-SPI o binuo gamit ang Unity 2019. |
| Mga bahaging may tag | Lagyan ng angkop na tag ang avatar at magdagdag ng mga Advanced Tagging entry na may `fallbackGameObject` para may kapalit ang mga bahaging na-filter. |
| Mga collider, cloth at ilaw | Ituring ang mga ito na opsyonal dahil maaaring i-off ng tumitinging manlalaro ang bawat isa. |
| Mga script | Tiyaking magagamit ang content kahit hindi tumatakbo ang mga script. Para sa mga kaibigan lamang ang default at inaalis ang mga script sa stable branch. |
| Laki ng file | Panatilihing maliit ang bundle dahil maaaring magtakda ang mga manlalaro ng maximum na laki ng download. |
| Mga tag ng GameObject | Iwasang umasa sa mga ito dahil nire-reset ang lahat sa `Untagged`. |
| UnityEvents | Tumawag lamang sa mga pinapayagang target sa loob ng parehong content. |
| Mga shared material | Asahang makikita sa bawat kopya ang pagbabago sa material kung walang hiwalay na instance nito (tingnan sa itaas). |

## Mga camera na nagre-render sa texture [#cameras-that-render-to-a-texture]

Sa unang pag-render ng anumang camera sa `targetTexture`, idinaragdag ng laro ang `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (sa `Assembly-CSharp.dll`) sa GameObject ng camera. Kapag na-deactivate ang GameObject, dini-disable ng guard ang camera kung naka-enable ito. Muli nitong ine-enable ang camera kapag na-activate ang GameObject, kahit dinisable ng script o animation ang camera sa pagitan. Kaya kung i-disable ang camera component habang inactive ang GameObject, muli itong mag-o-on sa pag-activate ng GameObject.

## Mga kaugnay na pahina [#related]

Nasa [Mga Pinapayagang Component](/cck/allowed-components) ang mga component na maaaring manatili sa bawat uri ng content, nasa [Mga Limitasyon sa Content](/cck/content-limits) ang mga limitasyon bawat uri, at nasa [Mga Layer](/cck/layers) ang mga tuntunin sa layer. Nakasaad sa mga pahina ng [Mga Component ng CCK](/cck/components/) ang kategorya ng filter para sa bawat component.

## Pinagmulan [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` at `ABI_RC.Core.LegacyMitigation.NonSpiHelper` sa `Assembly-CSharp.dll`.
