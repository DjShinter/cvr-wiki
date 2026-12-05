---
title: Pag-script gamit ang WASM
description: Paano pinapatakbo ng ChilloutVR ang mga C# script bilang WebAssembly sa sandbox ng Wasmtime, at saan makikita ang arkitektura, gabay sa pagsulat ng script, mga pahintulot, reperensiya ng API at mga halimbawa.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

Pinapatakbo ng CVR ang mga C# script mo bilang mga WebAssembly module sa loob ng Wasmtime runtime na kasama sa laro. Kino-compile ng CCK ang mga ito gamit ang .NET 10 preview NativeAOT toolchain at WASI SDK 25. Naglo-load ang client ng isang module bawat root ng content, kaya tig-isa ang bawat world, prop o avatar. Magagamit ng mga world ang buong API. Mas limitado ang API para sa mga prop at avatar. Wala rito ang paggawa ng object, mga global na setting at mga serbisyo ng world.

Ang buong seksiyong ito ay batay sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) at sa public-scripting na build ng laro noong 2026-11-28 (build 27001621).

> Gumagana na ang WASM content sa public-scripting branch, na sumusunod sa stable release, at sa public-nightly. Nasa closed testing pa ang WASM CCK na ginagamit para i-build ito. Planong palitan ng WASM ang pag-script sa Lua sa CVR. Nagbabago pa ang saklaw ng API at ang toolchain sa bawat release ng CCK.

## Mga script ng world, prop at avatar

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Host linker | World linker | Prop linker | Prop linker |
| Compute budget bawat tawag | 10 hanggang 200 ms | 2 hanggang 50 ms | 2 hanggang 50 ms |
| Paggawa ng object (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Oo | Hindi | Hindi |
| Mga global na setting sa pag-render, physics, oras at quality | Oo | Hindi | Hindi |
| `Input`, mga compute shader, `Graphics` | Oo | Hindi | Hindi |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Oo | Hindi | Hindi |
| Mga API ng Player, Prop, Portal, Networking at LocalPlayer | Oo | Oo | Mga miyembro lang na walang pagsusuri ng access (mga getter at `Networking`) |
| Mga miyembro ng Unity na may pagsusuri ng access (halos lahat, kasama ang `transform.position`) | Oo | Oo, kung pinapayagan ng pagsusuri ang target | Hindi, nagto-throw ang mga ito |
| Context ng may-ari | `Any` | `Self` para sa nag-spawn, `Other` sa iba | `None` sa build na ito |

Kahit mag-compile at mag-load ang tawag mula sa prop o avatar na para lang sa world, wala itong gagawin. Mas mahigpit pa sa avatar. Sa kasalukuyang build ng laro, magto-throw ang avatar script sa bawat miyembrong nagsusuri ng access. Sakop nito ang lahat ng miyembro ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Humigit-kumulang 137 miyembrong may binding ang gumagana sa avatar, at karamihan ay mga getter ng CVR. Nasa [Arkitektura ng WASM](architecture.md) at [Mga Pahintulot](permissions.md) ang mga detalye.

Kung gagawa ka ng prop script, magsimula sa [Gabay sa Pag-script ng Prop](/wasm/prop-scripting/). Saklaw nito kung ano ang puwedeng tawagin ng prop, kung paano tumutok at mag-raycast mula sa view ng manlalaro, kung paano basahin ang mga click, at kung aling mga tawag ang walang ginagawa at walang error.

## Bago ka magsulat ng code

May mga miyembro ng Unity na walang binding. Tuloy pa rin ang build kung gumamit ka ng miyembrong wala o para lang sa world. Puwede itong magbalik ng `0`, `false`, vector na puro zero o handle na hindi `null` pero papalya sa unang paggamit. Walang error sa log sa mga kasong ito. Bago ka umasa sa isang miyembro, tingnan ang page nito sa [Reperensiya ng mga Type](/wasm/api/types/) o sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/). Basahin din ang page para sa uri ng content mo, dahil puwedeng iba ang kilos nito sa nakasanayan mo sa Unity. Nasa table ang mga tanong na madalas masagot nang mali ng mga tao at AI assistant.

| Tanong | Sagot sa kasalukuyang build ng laro |
| --- | --- |
| Puwede bang basahin ng prop ang input ng mouse o keyboard? | Para lang sa world ang `UnityEngine.Input`. Gamitin ang `CVR.CVRInput`. Sa desktop, `InteractRight` ang kaliwang button ng mouse at `GripRight` ang kanan. Tingnan ang [CVR Input](/wasm/api/cvr-input/). |
| Tumatakbo ba ang `OnMouseDown` at ang iba pang `OnMouse*` event? | Hindi, sa anumang uri ng content. Tingnan ang [Mga Event](/wasm/events/). |
| Puwede bang mag-raycast ang prop? | Oo. May binding sa prop ang lahat ng query ng `Physics`, kasama ang mga overload na gumagamit ng `Ray` at `QueryTriggerInteraction`. Ang pag-set lang ng `Physics.gravity` ang para lang sa world. |
| Saan dapat ibatay ang pagtutok ng prop? | Sa `Camera.main`, na puwede mong basahin lang, o sa `LocalPlayer.PlayerObject.GetViewPoint()` bilang fallback. |
| Sino ang nagpapatakbo ng code para sa input? | Pinapatakbo ng bawat client ang script. Iproseso lang ang input kapag true ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, na nangyayari lang para sa nag-spawn. |
| Puwede bang gumawa ng object o magdagdag ng component ang prop? | Hindi. Mga stub lang sa prop ang `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` at lahat ng constructor ng texture. Isama ang lahat ng kailangan mo sa prop at i-toggle ang mga ito. Gumagana ang maliliit na value object gaya ng `new MaterialPropertyBlock()` at `new Keyframe(...)`. |
| Ano ang puwedeng tawagin ng avatar script? | Mga miyembro lang na walang pagsusuri ng access ang puwede. Kasama rito ang mga getter ng CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, at mga getter ng `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` at `Debug.Log*`. Magto-throw ng `WasmAccessDeniedException` ang iba pa, kasama ang `transform.position` at `SetActive`, sa kasalukuyang build ng laro. `None` ang ibinabalik ng `GetOwnerContext()`, at hindi nakakarating sa ibang client ang mga mensahe mula sa kopya ng nagsusuot. Ilagay sa nakakabit na prop ang logic na dapat makita ng iba o gumagamit ng network. Tingnan ang [Pag-toggle ng Accessory](/wasm/examples/avatar/accessory-toggle/). |
| Gumagana ba ang `Rigidbody.velocity`? | Hindi. Inalis ng kasalukuyang build ng laro ang mga pangalan sa Unity 2022 na nasa CCK module pa rin (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` at humigit-kumulang 110 pa). Wala ring binding ang mga pangalan sa Unity 6 gaya ng `linearVelocity`. Nagko-compile ang mga tawag, pero wala silang ginagawa at nagbabalik lang ng mga default na value, kahit sa world. Basahin ang velocity gamit ang `rb.GetPointVelocity(rb.worldCenterOfMass)` at baguhin ito gamit ang `AddForce(..., ForceMode.VelocityChange)`. Tingnan ang [Mga API na Hindi Available](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Puwede bang kontrolin ng script ang CVR Wheel Hub Controller? | Hindi direkta dahil walang WASM binding ang mga component ng CCK para sa sasakyan. Kontrolin ang mga input nito sa pamamagitan ng Animator, basahin ang bilis gamit ang CVR Parameter Stream, o ikaw mismo ang kumontrol sa `WheelCollider`. Tingnan ang [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Puwede bang mag-save ng file ang world? | Oo, gamit ang `FileStorage` kapag ibinigay na ng user ang pahintulot na `FileStorageApiAllowed`. Sa kasalukuyang build ng laro, kailangan din ng `FileStorageReadRawFiles` para gumawa ng file. Mas bagong storage code ang pinapatakbo ng test mode sa editor, kaya hindi mo makikita roon ang problema. Tingnan ang [Storage ng File](/wasm/file-storage/#differences-in-the-current-game-build). |
| Natatanggap ba ng mga nahuling sumali ang mga naunang mensahe sa network? | Hindi. Hingin sa may-ari ang kasalukuyang state sa `Start`. Tingnan ang [Networking](/wasm/networking/). |

## Pagbasa ng mga page bilang plain text

May Markdown na kopya ang bawat page sa address nito na dinagdagan ng `.md`, gaya ng https://cvr.wiki/wasm/events.md o https://cvr.wiki/wasm/prop-scripting.md. Makukuha mo ang parehong kopya kapag ni-request mo ang regular na address gamit ang `Accept: text/markdown`. Nakalista ang lahat ng page sa https://cvr.wiki/llms.txt at makukuha mo ang buong seksiyon sa iisang file sa https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt. Magagamit mo ang mga ito kapag buod lang ng page ang ibinibigay ng tool o kapag inaalis nito ang mga code block.

## Nilalaman ng seksiyong ito

### Magsimula rito

Sa [Mabilis na Pagsisimula](/wasm/quickstart/), mapapatakbo mo ang isang "Hello, world!" script sa loob ng limang minuto. Kung gusto mong gumamit ng AI tool, basahin ang [Paggawa ng Script sa Tulong ng AI](/wasm/ai-assisted-authoring/) at gamitin ang [Tool sa Pagbuo ng Prompt](/wasm/prompt-builder/).

### Mga konsepto

| Page | Saklaw |
| --- | --- |
| [Mga Convention ng API](/wasm/api-conventions/) | API na gumagamit ng mga method, mga namespace at pagpapangalan. |
| [Arkitektura ng WASM](/wasm/architecture/) | Pagkakabit ng Wasmtime, mga linker ng world at prop, at tig-isang Store bawat root ng content. |
| [Lifecycle ng Runtime](/wasm/runtime-lifecycle/) | Pag-load, paggawa ng instance, pag-dispatch ng event at paglilinis. |
| [Pagsulat ng WASM Script](/wasm/authoring/) | Paggawa ng subclass ng `WasmBehaviour`, pagtukoy ng event at `CCKWasmProjectDescriptor`. |
| [Mga Event](/wasm/events/) | Mga event ng Unity, physics at laro. |
| [Mga Pahintulot](/wasm/permissions/) | Pagkakahati ng mga linker at pagsusuri ng may-ari at saklaw. |
| [Mga Pahintulot ng World](/wasm/world-permissions/) | Mga kakayahang aprubado ng user (identity, storage, mga HTTP domain). |
| [Serialization](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` at mga default na value. |
| [Mga Limitasyon](/wasm/limits/) | Compute budget, mga guard at mga quota. |
| [Pag-redirect ng mga Event ng Unity](/wasm/unity-events-rewiring/) | Paano nakakarating sa script mo ang `Button.onClick`. |

Kapag may pumalya, tingnan ang [Pag-aayos ng Problema](/wasm/troubleshooting/), [Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/) at ang [Validator](/wasm/validator/). Kung galing ka sa VRChat, basahin ang [Pagtutumbas mula sa UdonSharp](/wasm/udonsharp-mapping/).

### Pag-build

Sa [Build Pipeline](/wasm/build-pipeline/), makikita mo ang paliwanag sa awtomatikong ginagawang `WasmModule.csproj`, sa hakbang na `dotnet publish` at sa pag-install ng mga tool kapag kailangan na ang mga ito.

### Input at output

Nasa [Networking](/wasm/networking/) ang paliwanag sa `SendType`, batching, mga budget at mga probe. Nasa [Storage ng File](/wasm/file-storage/) naman ang paliwanag sa mga key-value file at quota ng bawat world.

### Performance

Saklaw ng [Performance](/wasm/performance/) ang gastos ng interop, caching, batching at pagbabawas ng mga allocation.

### Reperensiya ng API

Magsimula sa [Pangkalahatang Paliwanag sa API](/wasm/api/).

| Page | Saklaw |
| --- | --- |
| [Saklaw ng mga Binding](/wasm/api/bindings-surface/) | Lahat ng type ng Unity na may binding, na may marka ang mga para lang sa world. |
| [Mga Host Function ng CVR](/wasm/api/cvr-bindings/) | Ang import module na `CVR` (`Player_fn_GetUserId_1` at iba pa). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paggalaw at physics ng lokal na manlalaro. |
| [Saklaw ng mga Binding ng UnityEngine](/wasm/api/unity-surface/) | Paano ginagawa, hinahati at binabantayan ng mga guard ang mga binding ng Unity. |
| [Mga API na Hindi Available](/wasm/api/not-exposed/) | Ano ang wala sa sandbox at ano ang puwede mong gamitin bilang kapalit. |

### Mga halimbawa

Nasa [Talaan ng mga Halimbawa](/wasm/examples/) ang mga context pack para sa mga [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) at [world](/wasm/examples/world/), pati ang mga [port mula sa UdonSharp](/wasm/examples/ports/). Nasa [Mga Halimbawa mula sa Komunidad](/wasm/community-examples/) ang mga script na isinulat ng ibang creator.

## Mga pinagkunan

Sa laro, nasa namespace na `WasmScripting` ng `Assembly-CSharp.dll` ang host runtime (ang VM, mga binding at mga guard). Nasa `ABI_RC.Systems.WasmScripting` ang bahaging nag-uugnay sa pag-load ng content at ang page ng mga pahintulot. Nasa `WasmScripting.Bindings.*` ang mga awtomatikong ginawang binding ng Unity.

Sa CCK, kino-compile ang code ng editor at build sa `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Ang katumbas na runtime, mga attribute, enum, stub at binding ay kino-compile sa `Assembly-CSharp.dll`, karamihan sa mga namespace na `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` at `CVR`.

Kasama ang Wasmtime sa CCK sa `Assets/CVR.CCK.Wasm/Wasmtime/` bilang `CVR.Wasmtime.dll` at mga native runtime para sa `win-x64` at `android-aarch64`.
