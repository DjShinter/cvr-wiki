---
title: "Mga Layer"
description: "Mga Unity layer na nakalaan sa ChilloutVR, mga layer para sa prop, pagproseso sa mga nakalaang layer sa pag-load ng world, collision matrix ng world at layer para lamang sa camera."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

May takdang gamit sa ChilloutVR ang karamihan sa 32 layer ng Unity. Inililipat ng laro ang mga object mula sa mga layer na hindi pinapayagan sa uri ng content. Mahalaga ito sa pag-set up ng collision sa world, harang para sa manlalaro, prop na kailangang manatili sa isang partikular na layer, o object na dapat makita lamang sa portable camera.

## Talaan ng mga layer [#the-layer-table]

Isinusulat ng CCK ang mga pangalan ng layer sa tag manager ng project. Laging ibinabalik sa mga pangalan ng CCK ang layer 6 hanggang 15. Maaaring panatilihin ang anumang pangalan sa layer 16 hanggang 31. Bahagyang naiiba ang mga pangalan ng layer 13 hanggang 15 sa mga constant ng laro sa `ABI_RC.Core.CVRLayers`, kaya parehong nakalista.

| Index | Pangalan sa CCK project | Constant sa laro | Gamit | Pinapayagan sa prop |
|-------|-------------------------|------------------|-------|---------------------|
| 0 | `Default` | `Default` | Karaniwang geometry. Dito inililipat ang mga object mula sa layer na hindi pinapayagan. | Oo |
| 1 | `TransparentFX` | `TransparentFX` | Built-in na layer ng Unity. | Oo |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Hindi tinatamaan ng raycast. Narito ang mga trigger ng [Gravity Zone](/cck/components/gravity-zone). Hindi rin bumabangga rito ang mga particle sa avatar at prop. | Oo |
| 3 | (walang laman) | `Layer3` | Walang gamit sa laro. | Hindi |
| 4 | `Water` | `Water` | Narito ang mga trigger ng [Fluid Volume](/cck/components/fluid-volume). | Oo |
| 5 | `UI` | `UI` | UI ng world at prop. May sariling toggle para rito ang portable camera. | Oo |
| 6 | `PassPlayer` | `PassPlayer` | Humaharang sa `Default` pero nadaraanan ng mga manlalaro. | Oo |
| 7 | `BlockPlayer` | `BlockPlayer` | Humaharang sa mga manlalaro pero nadaraanan ng `Default`. | Oo |
| 8 | `PlayerLocal` | `PlayerLocal` | Lokal na avatar at collision ng lokal na manlalaro. | Hindi |
| 9 | `PlayerClone` | `PlayerClone` | Nakalaan sa laro. | Hindi |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Mga avatar ng ibang manlalaro. | Hindi |
| 11 | `MirrorReflection` | `MirrorReflection` | Bahagi ng preset na **Reflect Players** ng mirror. Nire-render din ito ng camera ng manlalaro. | Oo |
| 12 | `Camera Only` | `CameraOnly` | Nakikita sa portable camera at hindi sa view ng manlalaro (tingnan sa ibaba). | Oo |
| 13 | `CVRReserved1` | `CVRReserved2` | Sariling post-processing volume ng laro. | Hindi |
| 14 | `CVRReserved2` | `CVRReserved3` | Mga mirror ng world, upang hindi mag-reflect sa isa't isa. | Hindi |
| 15 | `CVRReserved3` | `UIInternal` | Mga menu at iba pang panloob na UI ng laro. | Hindi |
| 16 hanggang 31 | `CVRContent1` hanggang `CVRContent16` | `CVRContent1` hanggang `CVRContent16` | Malayang magagamit sa world at saklaw ng custom collision matrix. | Hindi |

Sa mga physics setting ng laro nakatakda ang kilos ng `PassPlayer` at `BlockPlayer`. Wala sa code ng laro ang mga setting na iyon, kaya release notes ang batayan dito. Mula 2024r174, bumabangga rin ang `PassPlayer` sa `Ignore Raycast`, at hindi na bumabangga ang mga menu ng laro sa alinman sa dalawang layer. Kaya hindi nakahahadlang sa mga menu ang harang sa mga iyon. Tumatagos ang third-person camera sa `PassPlayer` at sa layer 2, 4 at 8 hanggang 14.

## Mga avatar [#avatars]

Itinatakda ng laro ang layer ng avatar. Sa pag-filter ng kopya ng avatar, inililipat ang bawat GameObject sa `PlayerLocal` (8) para sa lokal na avatar at sa `PlayerNetwork` (10) para sa avatar ng ibang manlalaro. Sa parehong layer din napupunta ang fallback avatar para sa naka-block na avatar. Inilalagay sa `Camera Only` (12) ang preview ng avatar sa mga menu, at iyon lamang ang nire-render ng preview camera.

## Mga prop [#props]

Layer 0, 1, 2, 4, 5, 6, 7, 11 at 12 lamang ang maaaring gamitin ng prop (mask na `6391` sa `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Kapag na-filter ang bundle, inililipat sa `Default` ang bawat object na nasa ibang layer. Minsan itong tumatakbo sa prefab, kaya saklaw ang lahat ng bahagi ng prop.

Kasama ang `MirrorReflection` sa listahan sa kasalukuyang build ng laro, kahit hindi ito nakalista sa mga lumang release note.

## Mga world [#worlds]

Maaaring gamitin ng world ang lahat ng layer maliban sa apat na panloob na layer ng laro, ang 9 (`PlayerClone`), 13, 14 at 15. Para lamang sa mga ito nagbabalik ng `true` ang `CVRLayers.IsInternalLayer`. Sa pag-load ng world, inililipat sa `Default` ang bawat object na nasa alinman sa mga layer na iyon, nasa scene man, sa mga prefab na isa-spawn ng world sa ibang pagkakataon, o sa mga tree prototype ng terrain. Ang mirror component mismo ang naglalagay ng mga mirror ng world sa layer 14 (tingnan ang [CVR Mirror](/cck/components/cvr-mirror)).

Pareho ang tuntunin sa Lua sa runtime. Naglalabas ng `InternalLayerUsedException` ang pagtatakda ng `GameObject.layer` sa panloob na layer. Maaaring itakda mula sa Lua ang anumang ibang layer, pati sa prop at avatar, dahil sa pag-load lamang sinusuri ang mga layer ng prop at avatar.

## Collision matrix [#the-collision-matrix]

Binabago lamang ng laro ang collision na may kinalaman sa kahit isang content layer (16 hanggang 31). Laging nakabatay sa sariling physics setting ng laro ang collision sa pagitan ng layer 0 hanggang 15 at hindi ito maaaring baguhin.

Kung walang custom matrix, bumabangga sa layer 16 hanggang 31 ang bawat layer maliban sa `UI` (5) at `UIInternal` (15). Kapag naka-on ang **Use Advanced Settings** at **Use Custom Collision Matrix** sa [CVR World](/cck/components/cvr-world), ginagamit ng laro ang `collisionMatrix` para sa mga pares na iyon. Kinukuha ito ng CCK sa Physics settings ng project gamit ang Capture Collision Matrix. I-set up muna ang matrix sa Project Settings ng Unity at i-capture ito bago mag-upload.

| Row ng matrix | Epekto sa laro |
|---------------|----------------|
| Anumang layer laban sa 16 hanggang 31 | Itinatakda ang `Physics.IgnoreLayerCollision` mula sa nakatalang matrix. |
| `PlayerLocal` (8) laban sa 16 hanggang 31 | Batayan din kung bumabangga ang lokal na player controller at third-person camera sa content layer na iyon. |
| Mga pares sa 0 hanggang 15 | Nilalaktawan. Nananatili ang mga setting ng laro. |

Itinatakda ang matrix sa pag-load ng world at ibinabalik sa default sa pag-load ng world na walang advanced settings.

## Mga camera at layer na Camera Only [#cameras-and-the-camera-only-layer]

Kung may reference camera ang world, binabalewala ng laro ang culling mask nito. Nire-render ng camera ng manlalaro ang lahat ng layer maliban sa 12 (`Camera Only`), 13 at 15. Kung walang reference camera, ginagamit ang default mask na hindi rin kasama ang tatlong iyon. Palaging kasama sa post-processing ng camera ng manlalaro ang volume ng laro sa layer 13 at hindi nito binabasa ang mga volume sa layer 12.

Batay sa mask ng camera ng manlalaro ang portable camera. Idinaragdag nito ang layer 12 at inaalis ang 15. May sarili itong mga toggle para sa `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) at `PlayerNetwork` (10), at binabasa nito ang mga post-processing volume sa layer 12. Idinaragdag din ng path camera ang layer 12 at inaalis ang 5 at 15.

Sa portable camera at sa path mode lamang nito nakikita ang nasa `Camera Only`, gaya ng mga nakatagong helper, backdrop para sa larawan o post-processing volume na para lamang sa mga larawan. Nire-reflect lamang ito ng mga mirror kung kasama ito sa reflect mask. Nagbibigay ng babala ang CCK kapag kasama ito sa isang mirror.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Pag-filter ng Content](/cck/content-filtering) ang mga yugto ng pag-load na naglilipat ng mga object sa ibang layer. Nasa [CVR Mirror](/cck/components/cvr-mirror) ang pagproseso sa layer ng mirror.

## Pinagmulan [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` at `ABI_RC.Systems.Camera.PortableCamera` sa `Assembly-CSharp.dll`.
