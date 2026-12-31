---
title: "Mga Layer"
description: "Mga Unity layer na nakalaan sa ChilloutVR, mga layer na magagamit ng prop, ang nangyayari sa mga nakalaang layer sa pag-load ng world, collision matrix ng world at layer para lamang sa camera."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

May partikular na gamit sa ChilloutVR ang karamihan sa 32 layer ng Unity, at inililipat ng laro ang mga object na nasa layer na hindi pinapayagan sa uri ng content. Mahalagang malaman ito sa paggawa ng collision sa world, mga harang para lamang sa mga manlalaro, mga prop na dapat manatili sa espesyal na layer, o mga object na dapat makita lamang sa portable camera.

## Talaan ng mga layer [#the-layer-table]

Isinusulat ng CCK ang mga pangalan ng layer sa tag manager ng project. Palaging ibinabalik sa pangalan ng CCK ang layer 6 hanggang 15, at pinananatili sa layer 16 hanggang 31 ang anumang pangalang itinakda. Nakukuha ng mga script ang numero ng layer mula sa `CVRLayers` (`CVR.CVRLayers` sa Lua, `CVRLayers` sa namespace na `CVR` sa WASM). Magkaiba ang mga pangalan nito at ng CCK para sa layer 13 hanggang 15, kaya parehong nakalista.

| Index | Pangalan sa CCK project | Pangalan sa `CVRLayers` para sa mga script | Gamit | Pinapayagan sa prop |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Karaniwang geometry. Dito napupunta ang mga object na nasa layer na hindi pinapayagan. | Oo |
| 1 | `TransparentFX` | `TransparentFX` | Built-in na layer ng Unity. | Oo |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Hindi tinatamaan ng mga raycast. Nasa layer na ito ang mga trigger ng [Gravity Zone](/cck/components/gravity-zone). Hindi kailanman bumabangga rito ang mga particle sa avatar at prop. | Oo |
| 3 | (walang laman) | `Layer3` | Walang gamit sa laro. | Hindi |
| 4 | `Water` | `Water` | Nasa layer na ito ang mga trigger ng [Fluid Volume](/cck/components/fluid-volume). | Oo |
| 5 | `UI` | `UI` | UI ng world at prop. May hiwalay na toggle para rito ang portable camera. | Oo |
| 6 | `PassPlayer` | `PassPlayer` | Hinaharangan ang mga object sa `Default`, pero nakadaraan ang mga manlalaro. | Oo |
| 7 | `BlockPlayer` | `BlockPlayer` | Hinaharangan ang mga manlalaro, pero nakadaraan ang mga object sa `Default`. | Oo |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar ng lokal na manlalaro at collision ng lokal na manlalaro. | Hindi |
| 9 | `PlayerClone` | `PlayerClone` | Nakalaan sa laro. | Hindi |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Mga avatar ng iba pang manlalaro. | Hindi |
| 11 | `MirrorReflection` | `MirrorReflection` | Kasama sa preset na Reflect Players ng salamin. Nire-render din ito ng camera ng manlalaro. | Oo |
| 12 | `Camera Only` | `CameraOnly` | Nakikita sa portable camera pero hindi sa view ng manlalaro (tingnan sa ibaba). | Oo |
| 13 | `CVRReserved1` | `CVRReserved2` | Post-processing volume ng laro mismo. | Hindi |
| 14 | `CVRReserved2` | `CVRReserved3` | Mga salamin sa world, upang hindi magpakita ng repleksiyon ng isa't isa. | Hindi |
| 15 | `CVRReserved3` | `UIInternal` | Mga menu ng laro at iba pang panloob na UI. | Hindi |
| 16 hanggang 31 | `CVRContent1` hanggang `CVRContent16` | `CVRContent1` hanggang `CVRContent16` | Malayang magagamit sa mga world at sakop ng custom collision matrix. | Hindi |

Nakabatay sa mga physics setting ng laro ang pag-andar ng `PassPlayer` at `BlockPlayer`, at hindi sa component. Nakalalagos ang third-person camera sa `PassPlayer` at sa mga layer 2, 4 at 8 hanggang 14.

## Mga avatar [#avatars]

Walang pagpipilian sa layer ng avatar. Kapag fina-filter ang kopya ng avatar, inililipat ang lahat ng GameObject nito sa `PlayerLocal` (8) kung avatar ito ng lokal na manlalaro, o sa `PlayerNetwork` (10) kung avatar ito ng ibang manlalaro. Ito rin ang mga layer ng [Lookalike](/avatars/lookalikes) o fallback na pigurang ipinapakita bilang kapalit ng avatar. Ginagamit ang `PlayerLocal` (8) habang naglo-load ang lokal na avatar o habang naka-preview ang Lookalike na suot ng lokal na manlalaro, at `PlayerNetwork` (10) para sa mga avatar ng iba. Nasa `Camera Only` (12) ang preview ng avatar sa mga menu, at iyon lang ang layer na nire-render ng preview camera. Ganito rin ang preview ng Lookalike sa mga detalye ng avatar ng lokal na manlalaro.

## Mga prop [#props]

Mga layer 0, 1, 2, 4, 5, 6, 7, 11 at 12 lang ang magagamit sa prop. Sa pag-load ng prop, inililipat sa `Default` ang lahat ng object na nasa ibang layer. Isang beses lang ito nangyayari sa prop ayon sa pagkakagawa nito, kaya hindi na muling sinusuri ang layer na itinakda ng script kalaunan.

Pinapayagan ang `MirrorReflection` sa kasalukuyang build ng laro kahit hindi ito nabanggit sa mga naunang release note.

## Mga world [#worlds]

Magagamit sa world ang lahat ng layer maliban sa apat na itinuturing na panloob ng laro, ang 9 (`PlayerClone`), 13, 14 at 15. Sa mga script, nagbabalik ang `CVRLayers.IsInternalLayer(layer)` ng `true` para lamang sa apat na ito. Sa pag-load ng world, inililipat sa `Default` ang lahat ng object na nasa mga layer na iyon, nasa scene man, sa mga prefab na isa-spawn ng world kalaunan, o sa mga tree prototype ng terrain. Ang component mismo ng salamin ang naglalagay ng mga salamin sa world sa layer 14 (tingnan ang [CVR Mirror](/cck/components/cvr-mirror)).

Ganito rin ang tuntunin sa Lua sa runtime. Kapag itinakda ang `GameObject.layer` sa panloob na layer, naglalabas ito ng `InternalLayerUsedException`. Magagamit ang Lua sa pagtatakda ng anumang ibang layer, pati sa mga prop at avatar, dahil sa pag-load lang ng content sinusuri ang mga layer ng prop at avatar. Walang ganitong pagsusuri sa setter ng `GameObject.layer` sa WASM script. Sa mga script ng world at prop, gumagana ito sa mga object na bahagi ng content mismo at tumatanggap ng anumang layer, kaya suriin muna ito gamit ang `CVRLayers.IsInternalLayer` bago itakda. Sa script ng avatar, naglalabas ng exception ang setter, gaya ng lahat ng tawag na may pagsusuri ng access (tingnan ang [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions#avatar-scripts)).

## Collision matrix [#the-collision-matrix]

Collision na kinasasangkutan ng kahit isang content layer (16 hanggang 31) lang ang binabago ng laro. Laging batay sa sariling physics setting ng laro ang collision sa pagitan ng mga layer 0 hanggang 15 at hindi ito mababago.

Kung walang custom matrix, may collision ang lahat ng layer sa mga layer 16 hanggang 31, maliban sa `UI` (5) at `UIInternal` (15). Kapag naka-on ang Use Advanced Settings at Use Custom Collision Matrix sa [CVR World](/cck/components/cvr-world), ang nakatakdang `collisionMatrix` ang ginagamit ng laro para sa mga pares na iyon. Kinukuha ng CCK ang matrix mula sa Physics settings ng project gamit ang Capture Collision Matrix. Ihanda muna ang matrix sa Project Settings ng Unity at gamitin ang Capture Collision Matrix bago mag-upload.

| Hanay ng matrix | Epekto sa laro |
|------------|----------------|
| Anumang layer na ipinares sa 16 hanggang 31 | May collision o wala, depende sa nakasaad sa matrix. |
| `PlayerLocal` (8) na ipinares sa 16 hanggang 31 | Tinutukoy rin kung may collision ang lokal na player controller at third-person camera sa naturang content layer. |
| Mga pares sa 0 hanggang 15 | Nilalaktawan. Nananatili ang mga setting ng laro. |

Itinatakda ang matrix sa pag-load ng world, at bumabalik ito sa default kapag nag-load ng world na walang advanced settings.

## Mga camera at layer na Camera Only [#cameras-and-the-camera-only-layer]

Kapag may reference camera ang world, hindi ginagamit ng laro ang culling mask nito. Nire-render ng camera ng manlalaro ang lahat ng layer maliban sa 12 (`Camera Only`), 13 at 15. Kung walang reference camera, default na mask ang ginagamit at hindi pa rin kasama ang tatlong layer na iyon. Palaging kasama sa post-processing ng camera ng manlalaro ang volume ng laro sa layer 13 at hindi kailanman binabasa ang mga volume sa layer 12.

Ginagamit na batayan ng portable camera ang mask ng camera ng manlalaro, saka idinaragdag ang layer 12 at inaalis ang layer 15. May sarili itong mga toggle para sa `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) at `PlayerNetwork` (10), at binabasa rin nito ang mga post-processing volume sa layer 12. Idinaragdag din ng path camera ang layer 12 at inaalis ang 5 at 15.

Kaya sa portable camera at path mode nito lang nakikita ang anumang nasa `Camera Only`, gaya ng nakatagong mga helper, backdrop para sa mga larawan, o post-processing volume na para lamang sa mga larawan. Makikita sa mga salamin ang repleksiyon nito kung kasama ito sa reflect mask, at nagpapakita ng warning ang CCK kapag ganito ang isang salamin.

## Mga kaugnay na pahina [#related]

Nasa [Pag-filter ng Content](/cck/content-filtering) ang mga pagsusuri sa pag-load na naglilipat ng mga object sa ibang layer, at nasa [CVR Mirror](/cck/components/cvr-mirror) ang paggamit ng layer ng salamin.
