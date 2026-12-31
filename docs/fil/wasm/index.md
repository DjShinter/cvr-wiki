---
title: Pag-script sa WASM
description: "Pag-script sa WASM sa ChilloutVR, gamit ng script sa world, prop at avatar, karaniwang maling pagkaunawa at lokasyon ng mga gabay, API at halimbawa."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

Sa pag-script sa WASM, maaaring magdagdag ng mga C# script sa world, prop at avatar. Ang pagsulat ng `WasmBehaviour` ay halos katulad ng pagsulat ng `MonoBehaviour` sa Unity. Kino-compile ng CCK ang lahat ng script ng content sa isang WebAssembly module sa pag-build, at pinapatakbo ng laro ang module sa isang sandbox sa bawat client na naglo-load ng content.

Batay ang buong seksiyong ito sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) at sa public-scripting build ng laro noong 2026-12-31 (build 27800895).

> Status: Gumagana na ang WASM content sa public-scripting branch, na sumusunod sa stable release, at sa public-nightly. Nasa closed testing pa ang WASM CCK na ginagamit sa pag-build ng content na ito. Planong palitan ng WASM ang pag-script sa Lua sa CVR, at nagbabago pa ang API at toolchain sa pagitan ng mga release ng CCK.

## Mga script ng world, prop at avatar [#world-prop-and-avatar-scripts]

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Pinakamahabang tagal ng isang tawag | 200 ms | 50 ms | 50 ms |
| Pagbabago sa mga object sa loob ng sariling content | Oo | Oo | Hindi, naglalabas ng exception sa kasalukuyang build ng laro |
| Pagbasa ng ibang object, manlalaro at prop | Oo | Oo | Gamit lamang ang mga getter ng CVR na walang pagsusuri ng access |
| Paggawa ng object (`Instantiate`, `new GameObject`, `new Material`, Unity `AddComponent`) | Oo | Hindi | Hindi |
| Pagdagdag ng sariling mga class ng script gamit ang `AddComponent<T>()` | Hindi, naglalabas ng exception sa kasalukuyang build ng laro | Hindi, naglalabas ng exception | Hindi |
| Mga global na setting para sa rendering, physics, oras at quality, `Input`, mga compute shader | Oo | Hindi | Hindi |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oo | Hindi | Hindi |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Oo | Oo | Karamihan sa mga getter at `Networking` lamang |
| `WasmUtils.GetOwnerContext()` | `Any` sa bawat client | `Self` sa client ng nag-spawn, `Other` sa ibang client | `None` |

Kapag mula sa prop o avatar ang tawag na para lamang sa world, nako-compile at nalo-load ang code ngunit walang ginagawa ang tawag at default na value ang ibinabalik nito. Mas mahigpit pa ang mga limitasyon sa script ng avatar. Sa kasalukuyang build ng laro, naglalabas ng exception ang bawat member na may pagsusuri ng access, na kinabibilangan ng halos lahat ng member ng Unity, pati ang `transform.position` at `Time.deltaTime`. Ipinapaliwanag ang mga tuntunin sa [Pagpapatakbo ng mga script](architecture.md) at [Mga Pahintulot at Pagkontrol sa Access](permissions.md).

Para sa pagsulat ng script ng prop, magsimula sa [Gabay sa pag-script para sa mga prop](/wasm/prop-scripting/). Tinalakay roon kung ano ang maaaring tawagin ng prop, kung paano tumutok at mag-raycast mula sa view ng manlalaro, kung paano basahin ang mga click at kung aling mga tawag ang walang ginagawa o abiso.

## Mga dapat suriin bago magsulat ng code [#before-you-write-code]

May mga member ng Unity na hindi magagamit, at sa dalawang paraan nagkakaroon ng problema. Kung wala sa module ng CCK ang member, nabibigo ang build, karaniwang may error na `CS1061`, `CS0117`, `CS0103` o `CS0246`. Kung nako-compile ang member pero hindi gumagana sa uri ng content na gumagamit nito, gaya ng tawag na para lamang sa world mula sa prop, nabibigo ang tawag nang walang abiso. Maaaring ibalik nito ang `0`, `false`, vector na zero ang bawat component, `null`, o reference sa object na hindi `null` ngunit hindi gagana sa unang paggamit. Walang isinusulat na error sa log sa alinman sa mga kasong ito. Bago umasa sa isang member, suriin ang kaukulang pahina sa [Reperensiya ng mga type](/wasm/api/types/) o sa [Saklaw ng mga binding](/wasm/api/bindings-surface/). Nasa talahanayan ang mga tanong na madalas mali ang sagot ng mga tao at AI assistant.

| Tanong | Sagot sa kasalukuyang build ng laro |
| --- | --- |
| Mababasa ba ng prop ang input mula sa mouse o keyboard? | Hindi sa pamamagitan ng `UnityEngine.Input`, dahil sa world lamang ito magagamit. Basahin ang `CVR.CVRInput`. Sa desktop, katumbas ng `InteractRight` ang kaliwang button ng mouse at katumbas ng `GripRight` ang kanan. Tingnan ang [CVR Input](/wasm/api/cvr-input/). |
| Nangyayari ba ang `OnMouseDown` at iba pang event na `OnMouse*`? | Hindi, sa anumang uri ng content. Tingnan ang [Mga Event](/wasm/events/#mouse-events). |
| Makapag-ra-raycast ba ang prop? | Oo. May binding para sa prop ang bawat query ng `Physics`, kabilang ang mga overload na gumagamit ng `Ray` at `QueryTriggerInteraction`. Sa world lamang maaaring itakda ang `Physics.gravity`. |
| Saan nakabatay ang pagtutok ng prop? | Sa `Camera.main` (mababasa ngunit hindi mababago), o sa `LocalPlayer.PlayerObject.GetViewPoint()` bilang fallback. |
| Aling client ang nagpapatakbo ng code para sa input? | Bawat client na nagpapatakbo ng script. Sa world, lahat ng client iyon. Sa prop, ang mga client lamang na pinapayagan ito ng kanilang Scripts content filter. Sa prop, iproseso lamang ang input kung natutupad ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, na totoo lamang sa client ng nag-spawn. Sa world, ibinabalik ng `GetOwnerContext()` ang `Any` sa bawat client, kaya hayaang basahin ng bawat client ang input ng sarili nitong manlalaro at ipadala sa ibang client ang kailangan nilang data. |
| Makagagawa ba ang prop ng object o makapagdaragdag ng component? | Hindi makagagawa ng object ng Unity. Walang ginagawa sa prop ang `Instantiate`, `AddComponent` para sa mga component ng Unity, `new GameObject()`, `new Material(...)`, `new Mesh()` at mga constructor ng texture. Isama sa prop ang lahat ng kakailanganin at i-toggle ang mga ito. Gumagana ang maliliit na value object gaya ng `new MaterialPropertyBlock()` at `new Keyframe(...)`, pati ang `new PhysicMaterial()` at ang `new Texture2D(...)` na may walong argument. Naglalabas din ng exception ang pagdagdag ng sariling class ng script gamit ang `AddComponent<T>()` sa kasalukuyang build ng laro (sa test mode lamang ng CCK sa editor ito gumagana), kaya ilagay ang script sa object sa Unity, naka-disable kung kailangan, at i-enable ito gamit ang `enabled`. |
| Aling mga member ang maaaring tawagin ng script ng avatar? | Mga member lamang na walang pagsusuri ng access, gaya ng mga getter ng CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` at mga getter ng `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` at `Debug.Log*`. Naglalabas ng exception ang lahat ng iba pa, kabilang ang `transform.position`, `SetActive`, `Time.deltaTime` at `Player.GetUsername()`. Ilagay sa nakakabit na prop ang logic na may nakikitang resulta o gumagamit ng networking. Tingnan ang [Mga script ng avatar](/wasm/permissions/#avatar-scripts) at [Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/). |
| Maaari bang saluhin ang `WasmAccessDeniedException`? | Hindi. Dumarating sa script ang bawat error mula sa laro bilang `WasmScripting.WasmRemoteException` na may mensahe ng laro. Saluhin ang `Exception` at basahin ang mensahe. Tingnan ang [Mga exception sa script](/wasm/architecture/#when-your-script-throws). |
| Pinananatili ba ng `[WasmSerialized]` ang value sa pagitan ng mga session? | Hindi. Dinadala lamang nito ang value mula sa editor papunta sa build. Walang nase-save sa mga pagbabagong ginagawa ng script sa runtime. Maaaring mag-save ng data ang world gamit ang `FileStorage`. Tingnan ang [Serialization](/wasm/serialization/). |
| Gumagana ba ang `Rigidbody.velocity`? | Oo, sa world at prop, gamit ang pangalan nito sa Unity 2022. Gamitin ang `velocity`, `drag` at `angularDrag`. Wala sa module ng CCK ang mga pangalan sa Unity 6 na `linearVelocity`, `linearDamping` at `angularDamping`, kaya nagkakaroon ng error na `CS1061`. Ipinapasa ng laro sa mga katumbas na member sa Unity 6 ang mga tawag gamit ang lumang pangalan. Ganito rin gumagana ang `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` at humigit-kumulang 60 pang member. Tulad sa anumang setter, kailangang nasa loob ng sariling content ang target upang makapagsulat sa mga ito. Tingnan ang [Mga API na Hindi Available](/wasm/api/not-exposed/#unity-2022-names). |
| Makokontrol ba ng script ang CVR Wheel Hub Controller? | Hindi nang direkta, dahil walang WASM binding ang mga component ng CCK para sa sasakyan. Kontrolin ang mga input nito gamit ang animator, basahin ang bilis gamit ang CVR Parameter Stream, o direktang kontrolin ang `WheelCollider`. Tingnan ang [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Sa `AudioSource`, maitatakda ba ng prop ang `priority` o `spatialize`? | Hindi. Para lamang sa world ang parehong setter at wala itong ginagawa sa prop, bagaman mababasa ang mga value. Walang ginagawa ang `SetSpatializerFloat` sa anumang uri ng content at ibinabalik nito ang `false`. Gamitin ang `spatialBlend`, `spread`, `minDistance` at `maxDistance` upang ayusin ang tunog ng prop. Tingnan ang [Mga API na Hindi Available](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Makapagse-save ba ng file ang world? | Oo, gamit ang `FileStorage` kapag pinayagan na ng manlalaro ang `FileStorageApiAllowed`. Sa kasalukuyang build ng laro, kailangan din ang `FileStorageReadRawFiles` sa paggawa ng file. Mas bagong code para sa storage ang ginagamit sa test mode ng editor kaya hindi roon lumilitaw ang problema. Tingnan ang [Storage ng file](/wasm/file-storage/#differences-in-the-current-game-build). |
| Natatanggap ba ng mga manlalarong sumali kalaunan ang mga naunang mensahe sa network? | Hindi. Hingin sa client na namamahala ang kasalukuyang state sa `Start`. Tingnan ang [Networking](/wasm/networking/). |

## Mga pahina sa plain text [#reading-these-pages-as-plain-text]

May kopya sa Markdown ang bawat pahina sa address nito na dinagdagan ng `.md`, gaya ng https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. Parehong kopya ang ibinabalik kung gagamitin ang karaniwang address na may `Accept: text/markdown` sa kahilingan. Nasa https://cvr.wiki/llms.txt ang talaan ng lahat ng pahina, at pinagsasama sa tig-isang file sa https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt ang buong nilalaman ng mga seksiyon. Magagamit ang mga ito kapag buod lamang ng nakikitang pahina ang ibinabalik ng isang tool o nawawala ang mga code block.

## Nilalaman ng seksiyon [#how-this-section-is-organized]

### Pagsisimula [#start-here]

Sa [Mabilisang pagsisimula](/wasm/quickstart/), makapagpapatakbo ng script na "Hello, world!" sa loob ng ilang minuto. Para sa tulong ng AI sa pagsulat ng script, basahin ang [Pagsulat ng Script sa Tulong ng AI](/wasm/ai-assisted-authoring/) at gamitin ang [Paggawa ng prompt](/wasm/prompt-builder/).

### Mga konsepto [#concepts]

| Pahina | Saklaw |
| --- | --- |
| [Mga Convention ng API](/wasm/api-conventions/) | Mga method para sa pagkuha at pagtatakda ng value, mga namespace na i-import, mga listahang kopya lamang at mga member na pinalitan ang pangalan. |
| [Pagpapatakbo ng mga script](/wasm/architecture/) | Isang module sa bawat content, mga reference sa object, budget sa oras at mga exception. |
| [Lifecycle ng runtime](/wasm/runtime-lifecycle/) | Pagkakasunod-sunod ng pag-load, mga event sa bawat frame, mga client na nagpapatakbo ng code, pag-alis at muling pag-load. |
| [Paggawa ng WASM script](/wasm/authoring/) | Mga tuntunin para sa mga class ng script, pagtutulungan ng mga script at mga define sa pag-compile. |
| [Mga Event](/wasm/events/) | Bawat event, kasama ang signature, oras ng pag-trigger at mga client kung saan ito nangyayari. |
| [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) | Sariling content, tawag na para lamang sa may-ari, mga tawag na hindi pinapayagan at mga limitasyon sa avatar. |
| [Mga pahintulot sa world](/wasm/world-permissions/) | Prompt kung saan pinapayagan ng mga manlalaro ang mga user ID, storage ng file at mga web request. |
| [Serialization](/wasm/serialization/) | Mga value sa Inspector na nakararating sa mga field ng script, mga sinusuportahang type at mga field na UnityEvent. |
| [Mga limitasyon](/wasm/limits/) | Budget sa oras, mga guard at quota. |
| [Pag-redirect ng mga UnityEvent](/wasm/unity-events-rewiring/) | Pagtawag ng mga button, toggle, slider at CVR Interactable sa mga method ng script. |

Kapag may problema, sangguniin ang [Pag-aayos ng problema](/wasm/troubleshooting/), [Mga error ng compiler at pag-debug](/wasm/errors-and-debugging/) at ang [Validator](/wasm/validator/). Para sa paglipat mula sa VRChat, basahin ang [Pagtutugma ng mga feature ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/).

### Pag-build [#build]

Ipinapaliwanag sa [Pag-build](/wasm/build-pipeline/) ang nangyayari kapag pinindot ang Build & Test o Build & Upload, ang ini-install sa unang build, kung paano basahin ang mga error sa build at ang mga setting ng project descriptor.

### Input at output [#io]

Tinalakay sa [Networking](/wasm/networking/) ang `SendType`, batching, mga budget at probe, at sa [Storage ng file](/wasm/file-storage/) ang mga file at quota ng bawat world.

### Performance [#performance]

Tinalakay sa [Bilis ng mga WASM script](/wasm/performance/) ang gastos ng mga tawag sa laro, pag-cache, batching at pagbabawas ng mga allocation.

### Reperensiya ng API [#api-reference]

Magsimula sa [Reperensiya ng API](/wasm/api/).

| Pahina | Saklaw |
| --- | --- |
| [Saklaw ng mga binding](/wasm/api/bindings-surface/) | Bawat type ng Unity na may binding, na may marka para sa mga type na magagamit lamang sa world. |
| [API ng CVR](/wasm/api/cvr-bindings/) | Bawat tawag sa CVR API, ang mga uri ng content kung saan ito gumagana at ang tuntunin sa access nito. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paggalaw ng lokal na manlalaro at ang physics na namamahala rito. |
| [Saklaw ng UnityEngine](/wasm/api/unity-surface/) | Mga member ng Unity na may binding at mga member na para lamang sa world. |
| [Mga API na Hindi Available](/wasm/api/not-exposed/) | Mga hindi magagamit sa sandbox at ang mga maaaring gamitin bilang kapalit. |

### Mga halimbawa [#examples]

Nasa [Mga halimbawa ng WASM](/wasm/examples/) ang mga pangkat ng halimbawa ayon sa context para sa [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) at [world](/wasm/examples/world/), pati ang mga [port mula sa UdonSharp](/wasm/examples/ports/). Tinipon sa [Mga halimbawa mula sa komunidad](/wasm/community-examples/) ang mga script na isinulat ng ibang creator.
