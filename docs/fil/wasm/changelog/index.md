---
title: Changelog ng WASM CCK
description: Buong kasaysayan ng CVR WASM CCK mula sa unang test preview hanggang 4.0.3-Preview.2-WASM, na sinuri laban sa mga inilabas na package.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Nakatala rito ang bawat build ng CVR WASM CCK na inilabas sa branch para sa closed testing. Saklaw nito ang mga build na `Preview.N-WASM.M` at `Release-WASM.M` hanggang sa mga build na `4.0.2 Preview.N` at `4.0.3` (pinakabago ang `4.0.3-Preview.2-WASM`). Muling ginawa ang binder sa 4.0.2 Preview.3 kaya hindi na gagana ang content na na-build dati. Basahin ang entry na iyon bago ka mag-upgrade.

Makikita sa bawat entry ang changelog na ipinost ng mga developer at ang Steam Build ID kung mayroon. Tinanggal ang mga key ng Steam branch at pinanatili ang mga pangalan ng branch at mga Build ID. Ang mga entry na may **[nakumpirma]** o **[wala sa anunsiyo]** ay mula sa paghahambing ng laman ng mga package at mga post ng dev sa chat.

## Mga bersiyon

| Page | Saklaw |
| --- | --- |
| [Mga build ng 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (pinakabago) |
| [Mga build ng 4.0.2](./4-0-2.md) | Preview.1 hanggang Preview.3-Wasm.44 |
| [Mga build ng 4.0.1](./4-0-1.md) | Release-WASM.35 hanggang Release-WASM.38 |
| [Mga release build ng 4.0.0](./4-0-0-release.md) | Release-WASM.28 hanggang Release-WASM.34 |
| [Mga preview build ng 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 hanggang Preview.27-WASM.27 |

## Mga pangunahing pagbabago

| Bersiyon | Build ID | Pagbabago |
| --- | --- | --- |
| Preview.11.WASM.1 | wala | Unang labas. Awtomatikong dina-download ang Wasm module. Puwede nang tumawag ng method sa WASM gamit ang `[ExternallyVisible]`. |
| Preview.11-WASM.2 | wala | Inayos ang lokal na testing at pag-test sa Play Mode. May menu item na para gumawa ng WasmBehaviour. |
| Preview.11-WASM.3 | wala | Gumagana na ang pagtawag ng method sa pagitan ng Interactable at WASM. |
| Preview.11-WASM.4 | 20022802 | Isinama ang mga pagbabago sa develop at inayos ang initialization ng `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Ikinonekta ang mga event na `OnBecameVisible/Invisible` at idinagdag ang `GetPosition/GetRotation` sa LocalPlayer. |
| Preview.11-WASM.6 | wala | Inayos ang pagkakasira ng lightmap data tuwing nagbi-build ng world. May project descriptor na at posibleng suporta sa Linux. |
| Preview.12-WASM.8 | wala | Kasama na ang component na `CCKWasmProjectDescriptor`. May toggle para sa mas detalyadong output ng Wasm build. |
| Preview.12-WASM.9 | wala | Muling ginawa ang mga link ng binder. |
| Preview.12-WASM.10 | (NAK 20249206) | Mga property na `Get/Set` sa LocalPlayer at mga pag-aayos sa source generator. |
| Preview.12-WASM.12 | wala | Mga event ng portal at binding para sa `CustomRenderTexture`, `Texture2DArray` at `Texture3D`. Hindi na kailangan ng reflection para i-initialize ang WasmBehaviour. |
| Preview.12-WASM.13 | 20599241 | Inayos ang serialization ng `List<Object>` at `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Idinagdag ang sistema ng mga pahintulot.** Ipinapasa sa VM ang mga exception ng binding. Puwede nang mag-serialize ng struct. |
| Preview.12-WASM.15 | wala | Inaalis sa WASM module ang mga attribute ng editor maliban kung naka-set ang define na `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` na may `Instantiate`, `AddComponent` at `GetComponent`. Idinagdag ang CVR Input API at ang paggawa ng folder ng FileStorage. |
| Preview.13-WASM.17 | 20940079 | Inayos ang mga VR input at ang problema ng FileStorage sa file na nullptr. |
| Preview.13-WASM.18 | 21097861 | Mga binding ng `GraphicsBuffer`, `GeometryUtility` at `CVRCamera`. Mga define sa pag-script para sa context ng content. |
| Preview.13-WASM.18.1 | wala | Inayos ang conflict sa assembly ng Newtonsoft.Json. |
| Preview.16-WASM.18.1 | wala | Inayos ang pag-upload sa mga bersiyon ng Unity 2022. |
| Preview.16-WASM.19 | wala | Idinagdag ang `Unity.Mathematics`. Nasi-serialize na ang mga type na hinati sa ilang partial na deklarasyon. Gumagana ang behaviour nang walang reflection. |
| Preview.16-WASM.20 | wala | Mga inheritance chain hanggang WasmBehaviour at mga pag-aayos sa `Object.Instantiate` para gumana nang walang reflection. |
| Preview.16-WASM.20.1 | wala | Inayos ang mga event sa laro. |
| Preview.16-WASM.20.2 | wala | Inayos ang lahat ng event ng WasmBehaviour. |
| Preview.16-WASM.21 | wala | Binago ang serialization at nagdagdag ng test framework. Nasi-serialize na ang UnityEvent sa mga WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API.** Kailangan ng pahintulot sa User-Identity para sa Username/UserId. Binago ang handle manager. Pinalitan ang fuel ng epoch interruption. |
| Preview.27-WASM.23 | 22724834 | Mga API para sa mga layer na hindi kasali sa collision ng prop. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils` API (mga query sa context). Nila-log na sa Unity ang mga exception ng binding. |
| Preview.27-WASM.25 | 22791065 | Mga method ng LocalPlayer na `IgnoreCollision`, `SetHeadHiddenCamera` at `Respawn`. WorldSettings API. Inalis ang mga stub ng pahintulot sa FileStorage na walang gamit. |
| Preview.27-WASM.26 | 22792582 | Mga method ng LocalPlayer na `SetPositionAndRotation` at `SignalDiscontinuity`. Mga method ng Networking para sa oras ng server. |
| Preview.27-WASM.27 | 22810120 | **Breaking change.** Naging mga `Get*()` method ang mga property ng CVR API. Gumagana na ang mga binding ng `CVR.Avatar`. Hindi na kailangan ng pahintulot sa User-Identity para sa Username. |
| Release-WASM.28 | wala | **Unang WASM CCK na may label na Release.** Bina-wrap sa `ScriptException` ang lahat ng exception, kasama ang source file, numero at preview ng linyang may error, at call stack ng bawat frame. Mula 0.0.65 naging 0.0.66 ang runtime module. |
| Release-WASM.29 | wala | Inayos ang pag-handle ng exception sa mga project na maraming code. Mula 0.0.66 naging 0.0.67 ang runtime module. |
| Release-WASM.30 | wala | Inayos ang mga math type ng Unity. Mula 0.0.67 naging 0.0.68 ang runtime module. |
| Release-WASM.31 | 23402374 | **Unang pagbabago sa saklaw ng mga binding mula noong .28.** Idinagdag ang mga binding ng `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` at ang attribute na `RequireComponent`. Binago ang pag-redirect ng mga event ng Unity para sa mga property ng target na Behaviour. Mula 0.0.68 naging 0.0.71 ang runtime module. |
| Release-WASM.32 | wala | **Mula 4.0.0 naging 4.0.1 ang base version ng CCK.** Binago ang serializer para maayos na ma-handle ang fake null ng Unity. May wrapper na `.Value` na ang mga reference. May bagong generator ng filename para sa preview (`PreviewNumber`). Inayos ang label ng `CVRLineRendererHelper` sa `[AddComponentMenu]`. Mula 0.0.71 naging 0.0.72 ang runtime module. |
| Release-WASM.33 | wala | **Hotfix.** Pinalitan ng serializer ang `return` ng `continue` kapag null ang element. Dati, napuputol ang listahan sa unang null at nasisira ang naka-save na data nang walang error. Isang beses nang sine-serialize ng build processor ang bawat `WasmBehaviour` sa dictionary bago iproseso ang mga target, na dati ay inuulit sa bawat target. Sa editor lang ng CCK ang pagbabago. 0.0.72 pa rin ang runtime module. |
| Release-WASM.34 | wala | Napapanatili ang mga reference sa `AnimationCurve` at `Gradient` kapag sine-serialize ang `WasmBehaviour`. Mula 0.0.72 naging 0.0.73 ang runtime module. |
| Release-WASM.35 | wala | `4.0.1` na ang nasa pangalan ng file. Pinapanatili ng build processor ang orihinal na component hanggang matapos ilipat ang mga reference. Inayos ang field index ng UnityEvent. |
| Release-WASM.36 | wala | **Breaking change sa source.** Lumipat ang mga miyembro ng `LocalPlayer` para sa paggalaw sa bagong API na `LocalPlayer.CharacterController` (mga 140 miyembro). 0.0.75 ang runtime module. |
| Release-WASM.38 | wala | **Breaking change sa source.** Hinati ang `BufferReaderWriter` sa `BufferReader` at `BufferWriter` na may bagong wire format. Apat na beses na mas malaki ang budget sa network. May mga callback na sa pag-render ng camera. Inalis ang `GetComponent(string)`. 0.0.81 ang runtime module. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 na may `CCK_WASM_` sa pangalan ng file. Mga binding ng TMP dropdown at input field at ng UGUI na `Selectable`, `Slider` at `Toggle`. Inalis ang mga lumang host function ng `LocalPlayer`. Idinagdag ang `CVRContentPlacard`. Mas mahigpit na ang mga pagsusuri sa FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Sa CCK lang ang pagbabago. Hindi na kailangan ng Force Text serialization sa pag-build ng world. Puwede nang kopyahin ang lighting data ng binary na scene. |
| 4.0.2 Preview.3 | 25084587 | **Breaking change dahil sa bagong binder.** Hiwalay na linker para sa world at prop, pinalitang pangalan ng lahat ng host function, UTF-8 na string, mga handle na may bersiyon, compute budget na nakabatay sa oras, mga guard at Wasmtime binding na binuo ng CVR. Kailangang i-build ulit ang mga lumang upload. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Breaking change para sa mga prop.** Para lang sa world ang `GameObject.AddComponent`. Bumalik ang `RenderParams` (para lang sa world). Inayos ang `TriggerScriptEvent` na may object na argument. 0.0.86 ang runtime module. |
| 4.0.3-Preview.2-WASM | walang tala | CCK 4.0.3 na may parehong mga binding. Mga expression entry at validation ng face tracking, pagsusuri ng Animator Update Mode, mga bagong type ng Parameter Stream, mas mahigpit na pag-handle ng mga error sa WASM build at bagong bersiyon ng FileStorage sa kopya lang ng CCK. 0.0.86 pa rin ang runtime module. |

Lahat ng build na `Preview.27-WASM.2x` ay inilabas sa Steam branch na `feature_wasm`. Nauna ang mga lumang build bago pinag-isa ang mga ito sa branch na iyon. Ang `Release-WASM.28` ang unang build na nag-alis ng prefix na `Preview.N` sa pangalan ng file (`CCK_4.0.0_Release-WASM.28.unitypackage`). Inalis ang label na preview kahit dinidisenyo pa ang mga API. Mula Release-WASM.35, `4.0.1` na ang nasa pangalan ng file. Bumalik sa label na preview ang mga build ng 4.0.2, una bilang `CCK_WASM_4.0.2_Preview.N.unitypackage` at pagkatapos ay `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Walang ipinost na changelog ang mga developer mula Release-WASM.34, kaya mula lahat sa laman ng mga package ang mga entry na iyon. Walang package na `Release-WASM.37` sa archive.

## Mga client build na walang bagong CCK

Inanunsiyo ang mga client build na ito ng `feature_wasm` nang walang bagong CCK package. Nasa column na CCK ang package na dapat mong gamitin sa bawat build.

| Petsa ng post | Build ID | CCK | Pagbabago |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Mas malinaw ang mga log sa setup ng WasmVM. Sinubukan ang pag-load ng module mula sa cache sa Wine at Proton. Kapag hindi makagawa ng instance ng WasmBehaviour, ang behaviour na iyon lang ang dini-disable. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Nasi-serialize na ang mga array, list, enum at WasmBehaviour gaya sa Unity. Kailangan nang gawing `partial` ang mga WasmBehaviour at i-compile ulit ang mga ito. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Inayos ang maling pagdagdag ng `GetAllPlayers` sa lokal na manlalaro. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Bawat tawag sa `Object.Instantiate` ay nagpapatakbo na ng pag-filter ng mga component at UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Inayos ang matinding pagbagal kapag nilalagyan ng wrapper ang libo-libong component sa ilalim ng sistema ng script context. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Sinusuri na kung nasa tamang saklaw ang mga object na ipinapasa bilang parameter ng method. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Kasabay nang dini-destroy ng content ang mga Unity object na ginawa sa runtime (sa constructor o sa `Object.Instantiate`). Isinama rito ang `.materials` at `.mesh` sa pangalawang build noong araw na iyon. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Puwedeng i-override ang pahintulot ng binding sa bawat miyembro. Inayos ang mga binding ng `GetComponent` sa context ng may-ari na Any. Puwede na sa saklaw na Any ang mga read-only na binding ng `Transform` at `Camera`. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Naka-sync sa pinakabagong nightly build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Naka-sync sa pinakabagong nightly build at mas mabilis na ang pag-map mula object papuntang index sa VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Naka-sync sa pinakabagong stable build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Naka-sync sa pinakabagong stable build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Na-sync sa public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Ginawa gamit ang GS2 kaya hindi ka makakasali sa mga manlalaro sa ibang branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Na-build ulit gamit ang pinakabagong pagbabago sa develop (GS2). Ipinapakita ang splash screen ng Unity. |
| 2026-11-24 | hindi ipinost | 4.0.2 Preview.3-Wasm.44 | Na-sync sa `public-scripting` para sa GS2. Kailangang i-build ulit ang content na ginawa bago nagbago ang binder sa 4.0.2. |
| 2026-11-27 | hindi ipinost | 4.0.2 Preview.3-Wasm.44 | Na-sync sa pinakabagong nightly build. May pansamantalang WASM binding mula sa Unity 2022 para sa mga inalis nang lumipat ang client sa Unity 6. |

## Mga tala

Sinisipi sa mga seksyong **Post ng dev** ang mga anunsiyo ng developer mula sa channel ng CVR para sa closed testing, gaya ng pagkakapost sa mga ito noong inilabas ang mga build. Walang opisyal na changelog file mula sa mga developer para sa WASM CCK. Ang mga post lang ang tala sa pagkakasunod-sunod ng mga build.

Minamarkahan ng mga tag na **[nakumpirma]**, **[wala sa anunsiyo]** at **[pagwawasto]** ang mga obserbasyon mula sa pagsusuri sa mga inilabas na build at sa kasalukuyang build ng laro. Kapag magkaiba ang sinasabi ng post at ang nasa build, sinusunod ang nasa build at tinutukoy ang pagkakaiba. Sadyang inalis ang mga key ng Steam branch. Pinanatili ang mga pangalan ng branch (`WASM`, `NAK`, `feature_wasm`) at mga Build ID.

## Kaugnay na mga page

Inilalarawan ng [Mga Convention ng API](../api-conventions.md) ang kasalukuyang API matapos ang mga pagbabago. Ipinapakita ng [Arkitektura](../architecture.md) kung paano gumagana ang runtime ngayon. Puwede mong subukan ang code mo sa [Validator](../validator.mdx) gamit ang kasalukuyang tala ng mga binding.
