---
title: "Dynamics: Dynamic Bones, Magica Cloth at hangin"
description: "Secondary motion ng mga avatar at prop sa kasalukuyang build ng laro, kasama ang Dynamic Bones, Magica Cloth 1 at 2, intercollision, mga wind zone, naka-sync na gravity, pag-reset sa teleport at mga content filter na nag-aalis sa mga ito."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Secondary motion ang kusang pag-ugoy, pagtalbog o pagdaloy ng mga bahagi gaya ng buhok, buntot, tainga, palda at tela. Tatlong sistema ang ginagamit ng ChilloutVR para rito: Dynamic Bones, Magica Cloth 1 at Magica Cloth 2. Tinatalakay sa pahinang ito ang ginagawa ng laro sa mga sistema kapag na-load na ang avatar o prop, kabilang ang mga setting ng culling na pinapalitan nito, pagdikit ng kamay ng ibang manlalaro sa dynamics, epekto ng hangin at gravity, at mga bahaging inaalis ng content filter ng tumitinging manlalaro.

## Mga sinusuportahang sistema [#supported-systems]

Wala sa CCK ang alinman sa tatlong sistemang ito. I-import ang package mula sa Unity Asset Store sa project at gamitin ang mga component gaya ng karaniwan. Walang add-on module sa CCK para sa mga ito. May sariling kopya ang laro ng bawat sistema na ginagamit nito upang patakbuhin ang mga naka-save na component.

| Sistema | Pinapayagan sa | Mga detalye |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | mga avatar, prop at world | Sariling implementation ang ginagamit ng laro, kaya may ilang pagkakaiba sa bersiyon sa Asset Store. Inilalapat ng mga component na may maraming root ang mga distribution curve sa bawat root. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | mga avatar, prop at world | Gumagana ang mesh cloth, bone cloth at bone spring. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` at mga collider nito) | mga avatar, prop at world | Sa mga world lamang pinapayagan ang `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` at mga wind component ng Magica Cloth 1. |
| Unity `Cloth` | sa mga world lamang | Inaalis sa mga avatar at prop. |

May bayad ang Magica Cloth 2 at hiwalay itong binibili. Ginagamit ng laro ang karaniwang pangalan ng assembly na `MagicaClothV2`, kaya i-import ang package sa orihinal nitong anyo at huwag palitan ang pangalan ng assembly definition nito. Tingnan sa mga release note kung anong bersiyon ng Magica Cloth 2 ang kasama sa laro bago i-upgrade ang kopya sa project.

## Mga setting ng culling na ipinapatupad ng laro [#culling-settings-the-game-enforces]

Kapag nag-load ang avatar o prop, pinapalitan ng laro ang mga setting ng camera culling ng mga component ng Magica, kaya maaaring iba ang ginagamit sa laro kaysa sa itinakda sa Inspector.

| Component | Sariling avatar ng manlalaro | Lahat ng iba pang kopya (mga avatar ng ibang manlalaro at lahat ng prop) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera culling na `Off` | Camera culling na `Keep` (naka-pause habang nakatago), method na `ManualRenderer`, at ginagamit bilang mga culling renderer ang sariling mga source renderer ng cloth |
| Magica Cloth 2, bone cloth at bone spring | Camera culling na `Off` | Pinananatili ang itinakdang value |
| Magica Cloth 1, lahat ng cloth | Pinapalitan ang culling mode | Pinapalitan ang culling mode ng mesh cloth at pinananatili ang itinakdang value ng iba pang cloth |

Hindi kailanman naka-pause ang cloth ng sariling avatar ng manlalaro, kaya tuloy ang simulation habang nakatingin ang manlalaro sa ibang direksiyon o gumagamit ng salamin. Kung pinanatili ang default na culling mode na `AnimatorLinkage` ng bone cloth sa Magica Cloth 2, susunod ito sa `Animator` ng avatar. Itinatakda ng laro ang bawat `Animator` ng avatar sa Always Animate, pati sa mga kopya ng ibang manlalaro. Itinutumbas ito ng Magica sa culling na `Off`, kaya nagpapatuloy ang simulation ng bone cloth sa mga avatar ng ibang manlalaro kahit walang nakikita sa mga renderer nito. Dini-deactivate pa rin ng distance, view at rank culling ang buong avatar, pati ang cloth (tingnan ang [Pag-scale at Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Sa mga avatar, ino-off din ng laro ang sariling pagproseso ng Magica sa teleport (itinatakda sa none ang `teleportMode` ng Magica Cloth 2 at inaalis ang check sa `ResetAfterTeleport` ng Magica Cloth 1) dahil mismong laro ang nagre-reset ng cloth. Tingnan ang [Mga teleport](#teleports) sa ibaba.

## Intercollision [#intercollision]

Sa intercollision, maaaring itulak ng mga collider ng isang manlalaro ang Dynamic Bones at Magica Cloth 2 ng ibang manlalaro. Ganap itong nakadepende sa mga setting ng bawat tumitinging manlalaro sa Settings > Interactions > Dynamic Bone Interaction, kaya hindi ito sapilitang mai-on o mai-off mula sa avatar. Hindi kasali ang Magica Cloth 1 sa intercollision.

| Setting (key) | Mga value | Default | Kinokontrol |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | on, off | on | Pangunahing switch. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Kung kaninong dynamics ang maaaring madikitan ng mga collider ng lokal na manlalaro. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Kung kaninong mga collider ang maaaring dumikit sa dynamics ng lokal na manlalaro. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Collision sa pagitan ng dalawang ibang partido. Sa Friends, kailangang parehong kaibigan ng lokal na manlalaro ang dalawa. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Kung aling mga collider ang ibinabahagi, ayon sa humanoid bone na kinalalagyan ng mga ito. |

Ang pinakamalapit na humanoid bone ang batayan ng posisyon ng collider. Hinahanap ito pataas sa mga parent, hanggang 20 level. Sa Hands, ibinabahagi ang mga collider na nasa ilalim ng bone ng kaliwa o kanang kamay. Kasama rin sa HandAndFingers ang mga bone ng daliri, at sa Everything ay ibinabahagi ang lahat, pati ang mga collider na wala sa ilalim ng anumang humanoid bone.

Avatar lamang ng manlalaro ang direktang itinuturing ng laro na "sarili" o "kaibigan". Sa mga prop, sinusunod ang friend status ng nag-spawn sa mga ito, at ang prop na ini-spawn ng lokal na manlalaro ay hindi itinuturing na sarili o pag-aari ng kaibigan. Kaya sa default na ugnayang Friends, hindi dumidikit ang sariling mga kamay sa cloth ng sariling mga prop. Kailangan ang Everyone para rito.

### Mga default na collider ng kamay [#default-hand-colliders]

Para gumana ang mga kamay sa bawat avatar, naglalagay ang laro ng Dynamic Bone collider at capsule collider ng Magica Cloth 2 sa bone ng bawat kamay ng humanoid na avatar kung wala itong mahanap sa ilalim ng kamay na iyon. Nakabatay ang laki ng mga collider sa nasukat na haba ng mga bone ng kamay. Kung may collider na ng naturang type saanman sa ilalim ng kamay, iyon ang ginagamit at minamarkahan ng laro bilang hand collider sa halip na magdagdag pa. Maglagay ng sariling mga hand collider upang makontrol ang laki ng kamay na mararamdaman ng dynamics ng ibang manlalaro.

### Mga collider na ibinabahagi [#which-colliders-are-shared]

Hindi lahat ng collider ay kasali. Sa Dynamic Bones, nilalaktawan ang collider kung `Inside` ang `Bound` nito, kung plane collider ito, o kung higit sa `0.5` ang laki nito (pinakamalaking axis ng world scale na minumultiply sa pinakamalaki sa radius, ikalawang radius at height). Sa Magica Cloth 2, hindi kailanman ibinabahagi ang mga plane collider.

Upang hindi maibahagi ang isang Dynamic Bone collider, ilagay ang `NIC` sa loob ng square bracket sa pangalan ng GameObject nito, halimbawa `HandCollider [NIC]`. Sa pagsisimula ng collider, sinusuri ng laro kung tugma ang pangalan sa pattern na `\[.*NIC.*\]` (may pagkakaiba ang malaki at maliit na titik) at ino-off ang intercollision nito, kaya sa sariling mga bone pa rin ito may epekto pero wala sa mga bone ng iba. Walang ganitong tag sa pangalan para sa mga collider ng Magica Cloth 2.

### Global collision para sa Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Mula 2026.4.0, gumagamit ang intercollision ng Magica Cloth 2 ng pinagsasaluhang collider pool sa halip na idagdag ang bawat pinapayagang collider sa bawat cloth. Tumatanggap lamang ang bawat cloth ng mga collider mula sa mga avatar at prop na ang reference point ay nasa loob ng 3 m mula sa sariling reference point ng cloth. Nire-refresh ng laro ang pool nang humigit-kumulang isang beses kada segundo. Iniiwasan nito ang biglang pagbagal sa mataong instance kapag naka-enable ang Global Interaction. Walang ganitong limitasyon sa distansiya ang intercollision ng Dynamic Bone.

## Hangin [#wind]

Maglagay ng isang source ng hangin sa prop o world, maaaring Unity `WindZone` o `MagicaWindZone` ng Magica Cloth 2 (sa mga world lamang gumagana ang mga wind component ng Magica Cloth 1). Iihip ito sa lahat ng sistema: hangin ng Unity (mga puno sa terrain at iba pang gumagamit ng Unity Wind Zones), Magica Cloth 1, Magica Cloth 2 at Dynamic Bones. Kapag nag-load ang content, idinaragdag ng laro sa object na iyon ang katumbas na hangin para sa ibang sistema ayon sa mga setting sa talahanayan sa ibaba, kaya hindi na kailangang maglagay ng isa para sa bawat sistema. Iniikot din ng hangin mula sa Magica ang hangin ng Unity kasabay ng pag-ikot ng object.

Sa mga prop at world lamang pinapayagan ang mga source ng hangin. Hindi pinapayagan ang Unity Wind Zones at `MagicaWindZone` sa mga avatar, kaya hindi maaaring magpahangin ang avatar sa sarili nitong buhok. Wala na ang dating setting ng hangin para sa Dynamic Bone. Palaging may epekto ang hangin sa Dynamic Bones, at maaaring alisin ng tumitinging manlalarong ayaw nito ang mga wind zone sa prop gamit ang content filter na Wind Zones.

| Inilagay na component | Nagiging | Kinokopya mula sa component | Hindi kinokopya |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Global directional | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Ang direksiyon ay kung saan nakaharap ang object. | |
| Unity `WindZone`, Spherical | Sphere radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Laging `10` ang radius ng zone, at itinatakda rin ng laro sa `10` ang sariling Radius ng zone ng Unity. |
| `MagicaWindZone` | Parehong mode: global, sphere, box o sphere radial | Main, turbulence, mga anggulo ng direksiyon, attenuation, additive flag at radius o box size | Pulse magnitude at frequency |
| Directional wind ng Magica Cloth 1 | Global directional | Main, turbulence, frequency, direction | Pulse magnitude |
| Area wind ng Magica Cloth 1 | Box directional o sphere directional | Main, turbulence, frequency, direction, radius at size ng area | Attenuation |

Nananatili sa mga default ng laro ang mga value na hindi kinokopya: lakas na `5` (range na `0` hanggang `30`), turbulence na `1`, radius na `10`, box size na `10` sa bawat axis, mga anggulo ng direksiyon na `0`, pulse magnitude na `0.5`, pulse frequency na `0.5`, attenuation curve na unti-unting bumababa mula `1` sa gitna hanggang `0` sa gilid, at hindi additive. Sa Dynamic Bones, sinusukat ang sphere zone bilang radius nito na minultiply sa X scale ng object at ang box zone sa local space ng object, kaya nagbabago ang laki ng area kapag nag-scale ang object.

| Mode | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Global directional | Directional | Global | Directional wind |
| Sphere directional | Directional | Sphere | Area wind na may radius |
| Box directional | Directional | Box | Area wind na may box size |
| Sphere radial | Spherical | Sphere radial | Area wind na may radius |

### Pagsasama ng mga zone sa Dynamic Bones [#how-dynamic-bones-combine-zones]

Katulad ng Magica Cloth 2 ang paraan ng Dynamic Bones sa pagsasama ng hangin. Sa bawat frame, sinusukat ng laro ang hangin sa isang punto bawat set ng Dynamic Bones (ang gitna ng mga bone ng avatar o prop na iyon), sa halip na sa bawat bone:

1. Isinasama sa pagkalkula ang bawat zone na may kapansin-pansing puwersa sa puntong iyon. Itinuturing na walang hanggan ang laki ng global zone.
2. Sa mga non-additive na zone, ang may pinakamaliit na volume ang nagbibigay ng batayang puwersa, kaya napapalitan ng isang maliit na zone na may bugso ng hangin ang ihip na sumasaklaw sa buong world.
3. Idinaragdag ang puwersa ng hanggang tatlong additive zone ayon sa pagkakasunod ng pag-enable sa mga ito. Binabalewala ang iba pang additive zone.

## Gravity [#gravity]

Nakaaapekto rin sa bagsak ng dynamics ang mga gravity zone at ang pagbabago sa gravity ng world. Naka-sync sa network ang direksiyon ng gravity. Isinasama ng client ng gumagamit ng avatar sa data ng paggalaw ang gravity na inilalapat nito sa lokal na manlalaro, at inilalapat ng lahat ng ibang client ang direksiyong iyon sa Dynamic Bones, Magica Cloth 1 at Magica Cloth 2 sa kanilang kopya ng avatar, kaya pare-pareho ang nakikitang bagsak ng buhok ng manlalaro. Nasa [Gravity Zone](/cck/components/gravity-zone) ang mga detalye ng mismong mga zone.

## Mga teleport [#teleports]

Kapag nag-teleport nang walang interpolation ang manlalaro (halimbawa, sa pag-respawn), nire-reset ng sariling client nito at ng bawat remote na client ang Dynamic Bones, Magica Cloth 1 at Magica Cloth 2 sa avatar habang pinananatili ang kasalukuyang pose ng mga ito. Kaya agad na lumilipat ang buhok at tela sa bagong posisyon sa halip na maunat sa buong mapa o manginig. Dahil dito, ino-off ng laro ang sariling teleport detection ng Magica sa mga avatar.

## Pag-disable ng Dynamic Bones [#disabling-dynamic-bones]

Kapag na-disable ang isang `DynamicBone` na isinasailalim na ng laro sa simulation, halimbawa dahil sa animation na nagto-toggle sa component o sa GameObject nito, ibinabalik ng laro ang mga bone nito sa kanilang lokal na posisyon at rotation noong nag-set up ang component. Pinananatili ng root bone ang posisyon nito at ibinabalik lamang ang rotation nito kung hindi ito nagsasanga sa maraming child. Bago ang build 27541677 (2026-12-20), nananatili ang mga bone sa huling pose ng simulation.

## Mga content filter [#content-filters]

Maaaring alisin ng content filter ng tumitinging manlalaro ang dynamics sa avatar o prop bago ito lumitaw. Maaaring itakda sa Hide, Friends o Show ang bawat entry sa Removables sa Settings > Content Filters. Nakalista ang mga default sa [Pag-filter ng Content](/cck/content-filtering). Nasa ibaba ang mga bahaging inaalis ng bawat filter sa mga sistema ng dynamics.

| Filter | Mga inaalis |
|--------|---------|
| Bone Dynamics | `DynamicBone`, bone cloth at bone spring ng Magica Cloth 2, `MagicaBoneCloth` at `MagicaBoneSpring` ng Magica Cloth 1 |
| Cloth Dynamics | mesh cloth ng Magica Cloth 2, `MagicaMeshCloth` ng Magica Cloth 1 |
| Bone Dynamics at Cloth Dynamics nang magkasama | `MagicaMeshSpring`, `MagicaRenderDeformer` at `MagicaVirtualDeformer` ng Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` at lahat ng collider ng Magica Cloth 1 at 2 |
| Wind Zones (mga prop lamang) | Unity `WindZone` at `MagicaWindZone`, kasama ang hangin na idinagdag ng laro para sa mga ito |

Bago ang 2026.4.0, inaalis lamang ng filter na Cloth Dynamics ang mesh cloth ng Magica Cloth 2 kung naka-filter din ang Bone Dynamics. Ngayon, naaalis ng bawat filter ang sarili nitong uri ng cloth nang hiwalay.

Buuin ang avatar upang maayos pa rin ang hitsura kahit alisin ang dynamics. Ang paldang sa simulation lamang nagmumukhang palda ay magmumukhang sira para sa sinumang nag-filter nito. Para masuri ito, itakda sa Hide ang Bone Dynamics at Cloth Dynamics habang naka-on ang Filter Own Avatar (inilalapat nito ang mga filter sa sariling avatar at naka-on ito bilang default), i-load muli ang avatar at tingnan ito sa salamin.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Pag-scale at Culling](/avatars/scaling-and-culling) ang nangyayari sa dynamics ng mga remote na avatar na naka-cull. Ang [CVR Avatar](/cck/components/cvr-avatar) ang root component, at ipinaliliwanag sa [CVR Pointer](/cck/components/cvr-pointer) kung bakit hindi dapat nasa ilalim ng Magica Cloth ang mga pointer.
