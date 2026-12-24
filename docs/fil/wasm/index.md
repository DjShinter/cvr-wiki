---
title: Pag-script sa WASM
description: Pagpapatakbo ng mga C# script sa ChilloutVR bilang WebAssembly sa sandbox ng Wasmtime, kasama ang mga gabay sa arkitektura, pagsulat ng script at mga pahintulot, pati ang reperensiya ng API at mga halimbawa.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

Pinapatakbo ng CVR ang mga C# script bilang mga WebAssembly module sa Wasmtime runtime na kasama sa laro. Kino-compile ng CCK ang mga script gamit ang NativeAOT toolchain ng .NET 10 preview at ang WASI SDK 25, at naglo-load ang client ng isang module sa bawat root ng content, kaya tig-isa ang bawat world, prop o avatar. Buong API ang magagamit sa world. Sa prop at avatar, hindi kasama sa API ang paggawa ng object, mga global na setting at mga serbisyo ng world.

Batay ang seksiyong ito sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) at sa build 27217775 ng public-scripting branch ng laro noong 2026-12-08, ang stable release na 2026.4.0 na may suporta sa scripting.

> Gumagana na ang WASM content sa public-scripting branch, na sumusunod sa stable release, at sa public-nightly. Nasa closed testing pa ang WASM CCK na ginagamit sa pag-build ng content na ito. Planong palitan ng WASM ang pag-script sa Lua sa CVR, at nagbabago pa ang saklaw ng API at ang toolchain sa pagitan ng mga release ng CCK.

## Mga script ng world, prop at avatar [#world-prop-and-avatar-scripts]

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Linker sa host | World linker | Prop linker | Prop linker |
| Compute budget bawat tawag | 10 hanggang 200 ms | 2 hanggang 50 ms | 2 hanggang 50 ms |
| Paggawa ng object (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` at karamihan sa mga overload ng `new Texture2D`) | Oo | Hindi | Hindi |
| Mga global na setting para sa rendering, physics, oras at quality | Oo | Hindi | Hindi |
| `Input`, mga compute shader, `Graphics` (maliban sa isang overload ng `DrawMeshInstanced`) | Oo | Hindi | Hindi |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oo | Hindi | Hindi |
| Mga API ng Player, Prop, Portal, Networking at LocalPlayer | Oo | Oo | Mga member lamang na walang pagsusuri ng access (mga getter at `Networking`) |
| Mga member ng Unity na may pagsusuri ng access (halos lahat, kabilang ang `transform.position`) | Oo | Oo, kung pumasa ang target sa pagsusuri | Hindi, naglalabas ng exception ang tawag |
| Context ng may-ari | `Any` | `Self` sa client ng nag-spawn, `Other` sa ibang client | `None` sa build na ito |

Kapag galing sa prop o avatar ang tawag na para lamang sa world, maiko-compile at malo-load pa rin ang code, pero walang epekto ang tawag. Mas mahigpit ang limitasyon sa avatar sa kasalukuyang build ng laro dahil naglalabas ng exception ang avatar script sa pagtawag sa anumang member na may pagsusuri ng access. Kabilang dito ang lahat ng member ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Humigit-kumulang 137 member na may binding ang gumagana sa avatar, at karamihan sa mga ito ay getter ng CVR. Tinalakay ang mga detalye sa [Arkitektura ng WASM](architecture.md) at [Mga Pahintulot at Pagkontrol ng Access](permissions.md).

Para sa pagsulat ng script ng prop, magsimula sa [Gabay sa pag-script ng prop](/wasm/prop-scripting/). Tinatalakay doon kung ano ang maaaring tawagin ng prop, kung paano tumutok at mag-raycast mula sa view ng manlalaro, kung paano basahin ang mga click, at kung aling mga tawag ang walang epekto o abiso.

## Mga dapat suriin bago magsulat ng code [#before-you-write-code]

May mga member ng Unity na walang binding, pero magtatagumpay pa rin ang build kung tatawag sa member na walang binding o para lamang sa world. Sa runtime, maaaring ibalik ng tawag ang `0`, `false`, vector na zero ang bawat component o handle na hindi `null` ngunit hindi gagana sa unang paggamit. Walang isinusulat na error sa log sa alinman sa mga kasong ito. Bago umasa sa isang member, suriin ang pahina nito sa [Reperensiya ng mga type](/wasm/api/types/) o sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/). Basahin din ang pahina para sa kaukulang uri ng content dahil maaaring iba ang kilos ng member kaysa sa karaniwang kilos nito sa Unity. Nasa talahanayan ang mga tanong na madalas masagot nang mali ng mga tao at ng mga AI assistant.

| Tanong | Sagot sa kasalukuyang build ng laro |
| --- | --- |
| Mababasa ba ng prop ang input mula sa mouse o keyboard? | Sa world lamang magagamit ang `UnityEngine.Input`. Para sa prop, basahin ang `CVR.CVRInput`. Sa desktop, katumbas ng `InteractRight` ang kaliwang button ng mouse at katumbas ng `GripRight` ang kanan. Tingnan ang [CVR Input](/wasm/api/cvr-input/). |
| Nati-trigger ba ang `OnMouseDown` at ang iba pang event na `OnMouse*`? | Walang uri ng content na nakatatanggap ng mga event na ito. Tingnan ang [Mga Event](/wasm/events/). |
| Makakapag-raycast ba ang prop? | Oo, dahil may binding sa prop ang bawat query ng `Physics`, kabilang ang mga overload na gumagamit ng `Ray` at `QueryTriggerInteraction`. Sa world lamang maaaring itakda ang `Physics.gravity`. |
| Ano ang pinagmumulan ng pagtutok ng prop? | Read-only ang `Camera.main` at maaari itong gamiting batayan ng pagtutok. Kung hindi ito magagamit, gamitin ang `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Aling client ang nagpapatakbo ng code para sa input? | Tumatakbo ang script sa bawat client, kaya iproseso lamang ang input kung natutupad ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Natutupad lamang ito sa client ng nag-spawn. |
| Makakagawa ba ang prop ng object o makapagdaragdag ng component? | Sa prop, walang ginagawa ang mga stub na `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` at ang mga constructor ng texture. Maaaring isama ang mga kailangang object sa prop at i-toggle ang mga ito sa runtime. Gumagana pa rin ang maliliit na value object gaya ng `new MaterialPropertyBlock()` at `new Keyframe(...)`. Magagamit din ang `new PhysicMaterial()` at ang overload ng `new Texture2D(...)` na may walong argument dahil inirerehistro rin ng laro ang mga import na ito para sa compatibility sa Unity 2022 sa prop linker. |
| Aling mga member ang maaaring tawagin ng script ng avatar? | Maaaring tawagin ang mga member na walang pagsusuri ng access, kabilang ang mga getter ng CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` at mga getter ng `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` at `Debug.Log*`. Sa iba pang member, kabilang ang `transform.position` at `SetActive`, naglalabas ang tawag ng `WasmAccessDeniedException` sa kasalukuyang build ng laro. `None` ang ibinabalik ng `GetOwnerContext()` at hindi nakararating sa ibang client ang mga mensahe mula sa kopya ng script ng gumagamit ng avatar, kaya ilagay sa nakakabit na prop ang logic na may resultang makikita ng iba o gumagamit ng networking. Tingnan ang [Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/). |
| Magagamit ba ang `Rigidbody.velocity`? | Oo, sa world at prop. Inirerehistro ng laro sa parehong linker ang mga import para sa compatibility sa Unity 2022, kaya naipapasa sa mga katumbas na member ng Unity 6 ang mga tawag na gumagamit ng mga pangalang nasa CCK module. Binabasa at itinatakda ng `velocity` ang `linearVelocity`, habang tumutugma ang `drag` sa `linearDamping` at ang `angularDrag` sa `angularDamping`. Ganito rin gumagana ang `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` at humigit-kumulang 60 pang member. Tulad ng ibang setter, kailangan na nasa mismong content na nagpapatakbo ng script ang target kapag nagtatakda ng value. Ganoon din ang kailangan ng `GetInstanceID`. Sa avatar, naglalabas ang mga ito ng exception gaya ng ibang tawag na dumaraan sa pagsusuri ng access. Tingnan ang [Mga API na Hindi Available](/wasm/api/not-exposed/#unity-2022-names). |
| Makokontrol ba ng script ang CVR Wheel Hub Controller? | Walang WASM binding ang mga component ng CCK para sa sasakyan, kaya hindi direktang makokontrol ng script ang component. Gamitin ang Animator upang kontrolin ang mga input nito, ang CVR Parameter Stream upang basahin ang bilis, o direktang kontrolin ang `WheelCollider`. Tingnan ang [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Makakapag-save ba ng file ang world? | Magagamit ang `FileStorage` kapag inaprubahan na ng user ang `FileStorageApiAllowed`. Kailangan din ang `FileStorageReadRawFiles` para lumikha ng file sa kasalukuyang build ng laro. Gumagamit ang test mode sa editor ng mas bagong code para sa storage, kaya hindi lumilitaw roon ang problemang ito. Tingnan ang [Storage ng file](/wasm/file-storage/#differences-in-the-current-game-build). |
| Natatanggap ba ng mga manlalarong sumali kalaunan ang mga naunang mensahe sa network? | Hindi ipinadadala sa kanila ang mga naunang mensahe, kaya hingin sa may-ari ang kasalukuyang state sa `Start`. Tingnan ang [Networking](/wasm/networking/). |

## Mga pahina sa plain text [#reading-these-pages-as-plain-text]

Makukuha ang kopya ng bawat pahina sa Markdown sa pamamagitan ng pagdaragdag ng `.md` sa address nito, gaya ng https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. Pareho ang makukuhang kopya kung gagamitin ang karaniwang address na may `Accept: text/markdown` sa request. Nasa https://cvr.wiki/llms.txt ang talaan ng lahat ng pahina, habang pinagsasama sa tig-isang file sa https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt ang buong nilalaman ng kani-kanilang seksiyon. Magagamit ang mga kopyang ito kapag buod lamang ng nakikitang pahina ang ibinabalik ng isang tool o kapag nawawala sa ibinabalik nito ang mga code block.

## Nilalaman ng seksiyon [#how-this-section-is-organized]

### Pagsisimula [#start-here]

Sundin ang [Mabilisang pagsisimula](/wasm/quickstart/) upang makapagpatakbo ng script na "Hello, world!" sa loob ng limang minuto. Para sa pagsulat ng script gamit ang AI tool, basahin ang [Paggawa ng Script sa Tulong ng AI](/wasm/ai-assisted-authoring/) at gamitin ang [Paggawa ng Prompt](/wasm/prompt-builder/).

### Mga konsepto [#concepts]

| Pahina | Saklaw |
| --- | --- |
| [Mga Convention ng API](/wasm/api-conventions/) | Mga method sa API, mga namespace at mga tuntunin sa pagpapangalan. |
| [Arkitektura ng WASM](/wasm/architecture/) | Integrasyon ng Wasmtime, mga linker para sa world at prop, at tig-isang Store sa bawat root ng content. |
| [Lifecycle ng runtime](/wasm/runtime-lifecycle/) | Pag-load at paggawa ng instance, kasunod ang pag-dispatch ng mga event at paglilinis. |
| [Pagsulat ng WASM Script](/wasm/authoring/) | Pagbuo ng subclass mula sa `WasmBehaviour`, pagtukoy sa mga event at paggamit ng `CCKWasmProjectDescriptor`. |
| [Mga Event](/wasm/events/) | Mga event mula sa Unity, physics at mismong laro. |
| [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/) | Pagkakahati sa mga linker at mga pagsusuri sa may-ari at saklaw. |
| [Mga pahintulot sa world](/wasm/world-permissions/) | Mga kakayahang kailangan ng pahintulot ng user (pagkakakilanlan, storage at mga HTTP domain). |
| [Serialization](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` at mga default na value. |
| [Mga limitasyon](/wasm/limits/) | Compute budget, mga guard at mga quota. |
| [Pag-redirect ng mga Event ng Unity](/wasm/unity-events-rewiring/) | Paraan ng pagpapasa ng `Button.onClick` sa script. |

Para matukoy ang sanhi ng problema, sangguniin ang [Pag-aayos ng problema](/wasm/troubleshooting/), [Mga error ng compiler at pag-debug ng mga script](/wasm/errors-and-debugging/) at [Validator ng Script](/wasm/validator/). Para sa paglipat mula sa VRChat, basahin ang [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/).

### Pag-build [#build]

Ipinapaliwanag sa [Build pipeline ng WASM](/wasm/build-pipeline/) kung paano nalilikha ang `WasmModule.csproj`, ano ang ginagawa ng hakbang na `dotnet publish` at paano ini-install ang mga tool kapag kailangan na ang mga ito.

### Input at output [#io]

Tinalakay sa [Networking](/wasm/networking/) ang `SendType`, batching, mga budget at mga probe. Nasa [Storage ng file](/wasm/file-storage/) ang paliwanag sa mga file na nagsisilbing key-value store at sa quota ng bawat world.

### Performance [#performance]

Tinalakay sa [Performance](/wasm/performance/) ang gastos ng interop at kung paano mag-cache, gumamit ng batching at magbawas ng mga allocation.

### Reperensiya ng API [#api-reference]

Nasa [Reperensiya ng API](/wasm/api/) ang pangkalahatang paliwanag.

| Pahina | Saklaw |
| --- | --- |
| [Saklaw ng mga Binding](/wasm/api/bindings-surface/) | Talaan ng lahat ng type ng Unity na may binding, kasama ang mga markang tumutukoy kung alin ang para lamang sa world. |
| [Mga Host Function ng CVR](/wasm/api/cvr-bindings/) | Mga function sa import module na `CVR` (`Player_fn_GetUserId_1` at iba pa). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paggalaw ng lokal na manlalaro at ang physics na namamahala rito. |
| [Saklaw ng mga Binding ng UnityEngine](/wasm/api/unity-surface/) | Pagbuo at paghahati sa mga binding ng Unity, at ang mga limitasyong ipinapatupad ng mga guard. |
| [Mga API na Hindi Available](/wasm/api/not-exposed/) | Mga API na wala sa sandbox at ang mga maaaring gamitin bilang kapalit. |

### Mga halimbawa [#examples]

Makikita sa [Mga halimbawa ng WASM](/wasm/examples/) ang mga context pack para sa [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) at [world](/wasm/examples/world/), pati ang mga [port mula sa UdonSharp](/wasm/examples/ports/). Tinipon sa [Mga halimbawa mula sa komunidad](/wasm/community-examples/) ang mga script na isinulat ng ibang creator.

## Mga pinagmulan ng reperensiya [#reference-sources]

Sa laro, nasa namespace na `WasmScripting` ng `Assembly-CSharp.dll` ang VM, mga binding at mga guard ng host runtime, habang nasa `ABI_RC.Systems.WasmScripting` ang bahaging nag-uugnay sa pag-load ng content at ang pahina ng mga pahintulot. Nakapaloob sa `WasmScripting.Bindings.*` ang mga awtomatikong binuong binding ng Unity.

Sa CCK, napupunta sa `Assembly-CSharp-Editor.dll` ang na-compile na code ng editor at build (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Sa `Assembly-CSharp.dll` naman napupunta ang katumbas na runtime, mga attribute, enum, stub at binding, na karamihan ay nasa mga namespace na `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` at `CVR`.

Kasama sa CCK ang Wasmtime. Nasa `Assets/CVR.CCK.Wasm/Wasmtime/` ang `CVR.Wasmtime.dll` at ang mga native runtime para sa `win-x64` at `android-aarch64`.
