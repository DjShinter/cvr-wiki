---
title: "Dynamics ng Avatar at Prop (Dynamic Bones, Magica Cloth at Hangin)"
description: "Secondary motion sa avatar at prop sa kasalukuyang build, kabilang ang Dynamic Bones, Magica Cloth 1 at 2, intercollision, CVRWindZone, gravity sa network, pag-reset sa teleport at pag-aalis ng content filter."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Secondary motion ang kusang pag-ugoy, pagtalbog o pagdaloy ng mga bahaging gaya ng buhok, buntot, tainga, palda at tela. Tatlong sistema ang ginagamit ng ChilloutVR para rito, ang Dynamic Bones, Magica Cloth 1 at Magica Cloth 2. Inilalarawan dito ang pagproseso ng laro sa mga ito pagkatapos mag-load ang avatar o prop, kabilang ang mga setting ng culling na pinapalitan, pagdikit ng kamay ng ibang manlalaro, hangin at gravity, at pag-aalis ng content filter.

## Mga sinusuportahang sistema [#supported-systems]

Hiwalay sa CCK ang tatlong sistemang ito. I-import ang package mula sa Unity Asset Store sa project at gamitin ang mga component gaya ng dati. Walang add-on module para sa mga ito sa CCK. May sariling kopya ang laro ng bawat sistema upang patakbuhin ang mga naka-serialize na component.

| Sistema | Pinapayagan sa | Mga detalye |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | mga avatar, prop at world | Pinapatakbo ng laro ang mga ito gamit ang sariling implementation na nakabatay sa mga job (`Zettai.DbJobsAvatarManager`). Inilalapat ng mga component na may maraming root ang mga distribution curve nito sa bawat root. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | mga avatar, prop at world | Sinusuportahan kahit walang CCK module. Gumagana ang mesh cloth, bone cloth at bone spring. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` at mga collider nito) | mga avatar, prop at world | Sa mga world lamang pinapayagan ang `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` at mga wind component ng Magica Cloth 1. |
| Unity `Cloth` | sa mga world lamang | Inaalis sa mga avatar at prop. |

Hiwalay na binibili ang Magica Cloth 2. Ginagamit ng laro ang karaniwang assembly name na `MagicaClothV2`, kaya i-import ang package sa orihinal nitong anyo at panatilihin ang pangalan ng assembly definition nito. Hindi nakatala sa kasalukuyang build ng laro kung aling bersiyon ng Magica Cloth 2 ang kasama, kaya tingnan ang mga release note bago i-upgrade ang kopya sa project.

## Mga setting ng culling na ipinapatupad ng laro [#culling-settings-the-game-enforces]

Kapag nag-load ang avatar o prop, muling isinusulat ng laro ang mga setting ng camera culling sa mga component ng Magica. Maaaring iba ang setting na umiiral sa laro sa nakalagay sa inspector.

| Component | Lokal na avatar | Iba pang kopya (avatar ng ibang manlalaro at lahat ng prop) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera culling `Off` | Camera culling na `Keep` (naka-pause habang nakatago), method na `ManualRenderer`, at ginagamit bilang mga culling renderer ang mga source renderer ng cloth |
| Magica Cloth 2, bone cloth at bone spring | Camera culling `Off` | Nananatili ang itinakdang value |
| Magica Cloth 1, lahat ng cloth | Pinapalitan ang culling mode | Pinapalitan ang culling mode ng mesh cloth. Nananatili ang itinakdang value ng ibang cloth. |

Hindi humihinto ang cloth ng lokal na avatar, kaya nagpapatuloy ang simulation kapag nakatingin sa ibang direksiyon ang manlalaro o gumagamit ng mirror. Kapag nanatili sa default na culling mode na `AnimatorLinkage` ang bone cloth ng Magica Cloth 2, sumusunod ito sa `Animator` ng avatar. Itinatakda ng laro sa Cull Update Transforms ang mga Animator ng remote na avatar. Katumbas ito ng `Reset`, kaya nagre-reset ang bone cloth ng avatar ng ibang manlalaro kapag walang nakikitang renderer nito.

Ino-off din ng laro ang sariling pagproseso ng Magica sa teleport para sa avatar. Itinatakda sa none ang `teleportMode` ng Magica Cloth 2 at inaalis ang `ResetAfterTeleport` ng Magica Cloth 1. Laro mismo ang nagre-reset ng cloth, gaya ng inilalarawan sa [Mga teleport](#teleports).

## Intercollision [#intercollision]

Sa intercollision, maaaring itulak ng mga collider ng isang manlalaro ang Dynamic Bones at Magica Cloth 2 ng iba. Pinangangasiwaan ito ng `CVRDynamicsManager` at nakasalalay sa setting ng bawat tumitinging manlalaro. Hindi maaaring sapilitang i-on o i-off ito mula sa avatar. Hindi saklaw ng intercollision ang Magica Cloth 1.

| Key ng setting | Mga value | Value pagkatapos ng migration ng mga setting | Kinokontrol |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | on, off | on | Pangunahing switch. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Kung kaninong dynamics ang maaaring madikitan ng mga collider ng lokal na manlalaro. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Kung kaninong collider ang maaaring dumikit sa dynamics ng lokal na manlalaro. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Collision sa pagitan ng dalawang ibang partido. Sa `Friends`, kailangang kaibigan ng lokal na manlalaro ang pareho. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Kung aling mga collider ang ibinabahagi, ayon sa humanoid bone na kinalalagyan ng mga ito. |

Ang pinakamalapit na humanoid bone ang batayan ng posisyon ng collider. Hinahanap ito sa mga parent hanggang 20 level pataas. Ibinabahagi ng `Hands` ang mga collider sa ilalim ng bone ng kaliwa o kanang kamay. Idinaragdag ng `HandAndFingers` ang mga bone ng daliri, at ibinabahagi ng `Everything` ang lahat, pati ang mga collider na wala sa ilalim ng humanoid bone.

Sa pag-uuri ng sarili at kaibigan, avatar lamang ang direktang iniuugnay sa manlalaro. Sa prop, ang friend status ng nag-spawn ang sinusunod. Ang prop na ini-spawn ng lokal na manlalaro ay hindi itinuturing na sarili o pag-aari ng kaibigan. Kaya sa default na ugnayang `Friends`, hindi dumidikit ang sariling kamay sa cloth sa sariling prop. Kailangan ang `Everyone` para rito.

### Mga default na collider ng kamay [#default-hand-colliders]

Upang gumana ang kamay sa bawat humanoid na avatar, nagdaragdag ang laro ng Dynamic Bone collider at capsule collider ng Magica Cloth 2 sa mga hand bone kung wala itong mahanap na ganoong collider sa ilalim ng kamay. Batay sa nasukat na haba ng hand bone ang laki. Kung mayroon nang collider ng type na iyon saanman sa ilalim ng kamay, iyon ang minamarkahan ng laro bilang hand collider. Maaaring maglagay ng sariling hand collider upang makontrol ang laking nadarama ng dynamics ng ibang manlalaro.

### Mga collider na ibinabahagi [#which-colliders-are-shared]

Sa Dynamic Bones, nilalaktawan ang collider kung `Inside` ang `Bound`, kung plane collider ito, o kung lampas sa `0.5` ang laki nito. Kinukuwenta ang laki bilang pinakamalaking axis ng world scale na minumultiply sa pinakamalaki sa radius, pangalawang radius at height. Sa Magica Cloth 2, hindi kailanman ibinabahagi ang plane collider.

Upang manatiling pribado ang Dynamic Bone collider, ilagay ang `NIC` sa loob ng square bracket sa pangalan ng GameObject, gaya ng `HandCollider [NIC]`. Sa pagsisimula ng collider, itinutugma ng laro ang pattern na `\[.*NIC.*\]` na may pagkakaiba ang malaki at maliit na titik. Ino-off nito ang intercollision para sa collider, kaya sa mga bone lamang ng parehong content ito may epekto. Walang ganitong tag sa pangalan para sa mga collider ng Magica Cloth 2.

### Global collision para sa Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Mula 2026.4.0, dumaraan ang intercollision ng Magica Cloth 2 sa pinagsasaluhang collider pool. Ang bawat cloth ay tumatanggap lamang ng mga collider mula sa avatar at prop na may reference point sa loob ng 3 m mula sa sarili nitong reference point. Nire-refresh ng laro ang pool nang humigit-kumulang isang beses kada segundo. Nakababawas ito sa biglang pagbagal sa mataong instance kapag naka-enable ang global relation. Walang ganitong limitasyon sa distansiya ang intercollision ng Dynamic Bone.

## Hangin [#wind]

Dumaraan ang lahat ng hangin sa laro sa iisang component, ang `ABI.CCK.Components.CVRWindZone` sa `Assembly-CSharp.dll`. Wala ito sa CCK. Kapag nag-load ang world o prop, nagdaragdag ang laro ng `CVRWindZone` sa tabi ng bawat Unity `WindZone`, `MagicaWindZone` ng Magica Cloth 2 at wind component ng Magica Cloth 1 na natagpuan. Kinokopya rito ang mga setting at ginagawa ang mga kulang na katumbas na component sa parehong object. Iisang zone ang sabay na kumokontrol sa hangin ng Unity (para sa mga puno sa terrain at iba pang gumagamit ng Unity Wind Zones), Magica Cloth 1, Magica Cloth 2 at Dynamic Bones.

Sa prop at world lamang pinapayagan ang mga source ng hangin. Hindi na pinapayagan sa avatar ang Unity Wind Zones, `MagicaWindZone` at `CVRWindZone`, kaya hindi maaaring magpahangin ang avatar sa sarili nitong buhok. Wala na ang dating setting ng hangin para sa Dynamic Bone. Palaging nalalapat ang hangin sa Dynamic Bones, at maaaring alisin ng tumitinging manlalaro ang mga wind zone sa prop gamit ang wind zone content filter.

| `CVRWindZone` na field | Default | Range | Mga detalye |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Nasa ibaba ang mga value. |
| `windMain` | `5` | `0` hanggang `30` | Lakas. |
| `windTurbulence` | `1` | `0` hanggang `1` | |
| `radius` | `10` | | Mga sphere mode. |
| `boxSize` | `(10, 10, 10)` | | Box mode. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` hanggang `180` | Direksiyon sa directional mode, relatibo sa object. |
| `windPulseMagnitude` | `0.5` | `0` hanggang `1` | Ipinapasa sa hangin ng Unity. |
| `windPulseFrequency` | `0.5` | `0` hanggang `10` | Ipinapasa sa hangin ng Unity at sa Magica Cloth 1. |
| `attenuation` | ease in out mula `1` hanggang `0` | | Paghina sa buong area, mula gitna hanggang gilid. |
| `isAddition` | `false` | | Additive zone, gaya ng nasa ibaba. |

| Mode | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` na may `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` na may `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` na may `radius` |

Sa pag-convert ng mga kasalukuyang component, nagiging `GlobalDirectional` ang Unity Wind Zone na Directional at `SphereRadial` ang Spherical. Pinananatili ang strength, turbulence at parehong pulse value. Pinananatili ng `MagicaWindZone` ang mode, strength, turbulence, direction, attenuation, size at additive flag. Nagiging `GlobalDirectional` ang directional wind ng Magica Cloth 1, at `BoxDirectional` o `SphereDirectional` ang area wind. Nananatili sa mga default sa itaas ang mga value na wala sa source.

### Pagsasama ng mga zone sa Dynamic Bones [#how-dynamic-bones-combine-zones]

Ginagamit ng Dynamic Bones ang paraan ng Magica Cloth 2 sa pagsasama ng puwersa ng hangin. Sa bawat frame, sinusukat ng laro ang hangin sa isang punto bawat set ng Dynamic Bones, sa gitna ng mga bone ng avatar o prop.

1. Isaalang-alang ang bawat zone na may kapansin-pansing puwersa sa puntong iyon. Ituring na walang hanggan ang laki ng global zone.
2. Gamitin bilang batayang puwersa ang non-additive na zone na may pinakamaliit na volume. Kaya maaaring manaig ang maliit na zone ng bugso sa loob ng hangin na sumasaklaw sa buong world.
3. Idagdag ang puwersa ng hanggang tatlong additive zone ayon sa pagkakasunod ng pag-enable sa mga ito. Laktawan ang iba pang additive zone.

## Gravity [#gravity]

Naaapektuhan din ang dynamics ng mga gravity zone at ng pagbabago sa gravity ng world. Isinasama ng client sa movement packet ang direksiyon ng gravity na inilalapat nito sa lokal na manlalaro. Inilalapat ng ibang client ang direksiyong iyon sa Dynamic Bones, Magica Cloth 1 at Magica Cloth 2 sa kanilang kopya ng avatar. Hindi na kailangang magsukat ng gravity ang bawat client para sa lahat ng avatar sa instance at pareho ang bagsak ng buhok na nakikita ng lahat. Nasa [Gravity Zone](/cck/components/gravity-zone) ang mga detalye ng zone.

## Mga teleport [#teleports]

Kapag nag-teleport nang walang interpolation, gaya ng sa respawn, dinaragdagan ng lokal na client ang continuity counter na kasama sa movement packet. Nire-reset ng lokal at remote na client ang Dynamic Bones, Magica Cloth 1 at Magica Cloth 2 ng avatar habang pinananatili ang kasalukuyang pose. Kaya agad na lumilipat ang buhok at tela sa bagong posisyon nang hindi nauunat sa buong mapa o nanginginig. Dahil dito, ino-off ng laro ang sariling teleport detection ng Magica sa avatar.

## Mga content filter [#content-filters]

Maaaring alisin ng content filter ng tumitinging manlalaro ang dynamics sa avatar o prop bago ito lumitaw. Nakalista ang mga filter at default sa [Pag-filter ng Content](/cck/content-filtering). Nasa ibaba ang mga bahagi ng dynamics na inaalis ng bawat filter.

| `Removable` na flag | Mga inaalis |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Magica Cloth 2 bone cloth at bone spring, Magica Cloth 1 `MagicaBoneCloth` at `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2 mesh cloth, Magica Cloth 1 `MagicaMeshCloth` |
| `DynamicBones` at `DynamicMesh` nang magkasama | Magica Cloth 1 `MagicaMeshSpring`, `MagicaRenderDeformer` at `MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` at lahat ng collider ng Magica Cloth 1 at 2 |
| `WindZone` | Unity `WindZone`, `MagicaWindZone` at `CVRWindZone` sa mga prop |

Bago ang 2026.4.0, inaalis lamang ng filter na Dynamic Mesh ang mesh cloth ng Magica Cloth 2 kung naka-filter din ang Dynamic Bones. Ngayon, hiwalay na inaalis ng bawat filter ang sarili nitong uri ng cloth.

Buuin ang avatar upang maayos pa rin ang hitsura kahit alisin ang dynamics. Halimbawa, kung sa simulation lamang nagmumukhang palda ang tela, magmumukha itong sira para sa manlalarong nag-filter nito.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Pag-scale at Culling](/avatars/scaling-and-culling) ang nangyayari sa dynamics ng mga naka-cull na remote na avatar. Ang [CVR Avatar](/cck/components/cvr-avatar) ang root component. Ipinaliliwanag sa [CVR Pointer](/cck/components/cvr-pointer) kung bakit hindi dapat nasa ilalim ng Magica Cloth ang pointer.
