---
title: Changelog ng WASM CCK
description: Buong kasaysayan ng CVR WASM CCK mula sa unang test preview hanggang sa 4.0.3-Preview.2-WASM, na sinuri batay sa mga inilabas na package.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Nakatala rito ang bawat build ng CVR WASM CCK na inilabas sa branch para sa closed testing, mula sa mga build na `Preview.N-WASM.M` at `Release-WASM.M` hanggang sa mga build na `4.0.2 Preview.N` at `4.0.3` (pinakabago ang `4.0.3-Preview.2-WASM`). Pinalitan ang pagpapatupad ng binder sa 4.0.2 Preview.3, kaya hindi na gumagana ang mga content na na-build bago nito. Basahin ang tala para sa bersiyong iyon bago mag-upgrade.

Nasa bawat tala ang changelog na inilathala ng mga developer at ang Steam build ID kung mayroon nito. Inalis ang mga key ng Steam branch at pinanatili ang mga pangalan ng branch at mga build ID. Ang mga tala na may tag na **[nakumpirma]** o **[wala sa anunsiyo]** ay mga obserbasyon mula sa paghahambing ng laman ng mga package at ng mga anunsiyo ng developer sa chat.

## Mga bersiyon [#versions]

| Pahina | Saklaw |
| --- | --- |
| [Mga build ng 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (pinakabago) |
| [Mga build ng 4.0.2](./4-0-2.md) | Preview.1 hanggang Preview.3-Wasm.44 |
| [Mga build ng 4.0.1](./4-0-1.md) | Release-WASM.35 hanggang Release-WASM.38 |
| [Mga release build ng 4.0.0](./4-0-0-release.md) | Release-WASM.28 hanggang Release-WASM.34 |
| [Mga preview build ng 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 hanggang Preview.27-WASM.27 |

## Pangunahing pagbabago sa bawat bersiyon [#at-a-glance]

| Bersiyon | Build ID | Pangunahing pagbabago |
| --- | --- | --- |
| Preview.11.WASM.1 | wala | Unang release. Awtomatikong dina-download ang WASM module at puwedeng tumawag ng method sa WASM gamit ang `[ExternallyVisible]`. |
| Preview.11-WASM.2 | wala | Naayos ang lokal na testing at testing sa Play Mode. Nadagdag ang menu item para sa paggawa ng WasmBehaviour. |
| Preview.11-WASM.3 | wala | Gumagana na ang mga tawag ng method mula sa Interactable papuntang WASM at pabalik. |
| Preview.11-WASM.4 | 20022802 | Isinama ang mga pagbabago mula sa develop at naayos ang initialization ng `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Gumagana na ang mga event na `OnBecameVisible/Invisible` at nadagdag ang `GetPosition/GetRotation` sa LocalPlayer. |
| Preview.11-WASM.6 | wala | Naayos ang pagkasira ng lightmap data kapag nagbi-build ng world. Nadagdag ang project descriptor at posibleng suporta sa Linux. |
| Preview.12-WASM.8 | wala | Kasama na ang component na `CCKWasmProjectDescriptor`. Nadagdag ang toggle para sa detalyadong log ng WASM build. |
| Preview.12-WASM.9 | wala | Muling binuo ang mga link ng binder. |
| Preview.12-WASM.10 | (NAK 20249206) | Mga property na `Get/Set` ng LocalPlayer at mga pag-aayos sa source generator. |
| Preview.12-WASM.12 | wala | Mga event ng portal at mga binding ng `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Initialization ng WasmBehaviour nang walang reflection. |
| Preview.12-WASM.13 | 20599241 | Naayos ang serialization ng `List<Object>` at `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Nagdagdag ng sistema ng mga pahintulot.** Ipinapasa na sa VM ang mga exception mula sa mga binding. Serialization ng mga struct. |
| Preview.12-WASM.15 | wala | Hindi isinasama ang mga attribute ng editor sa WASM module maliban kung nakatakda ang define na `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` na may suporta sa `Instantiate`/`AddComponent`/`GetComponent`. CVR Input API. Paggawa ng folder sa FileStorage. |
| Preview.13-WASM.17 | 20940079 | Naayos ang mga VR input at ang problema sa nullptr na file sa FileStorage. |
| Preview.13-WASM.18 | 21097861 | Mga binding ng `GraphicsBuffer`, `GeometryUtility` at `CVRCamera`. Mga define para sa scripting ayon sa context ng content. |
| Preview.13-WASM.18.1 | wala | Naayos ang conflict ng Newtonsoft.Json assembly. |
| Preview.16-WASM.18.1 | wala | Naayos ang pag-upload sa mga bersiyon ng Unity 2022. |
| Preview.16-WASM.19 | wala | Nadagdag ang `Unity.Mathematics`. Mga serializable type na may maraming partial na deklarasyon. Behaviour na hindi gumagamit ng reflection. |
| Preview.16-WASM.20 | wala | Mga inheritance chain hanggang sa WasmBehaviour at mga pag-aayos para magamit ang `Object.Instantiate` nang walang reflection. |
| Preview.16-WASM.20.1 | wala | Naayos ang mga event ng laro. |
| Preview.16-WASM.20.2 | wala | Naayos ang lahat ng event ng WasmBehaviour. |
| Preview.16-WASM.21 | wala | Binago ang serialization at nagdagdag ng test framework. Serialization ng UnityEvent sa mga WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API.** Nangangailangan na ng pahintulot sa pagkakakilanlan ng user ang Username at UserId. Binago ang pamamahala ng mga handle. Epoch na ang batayan ng paghinto ng execution mula sa dating fuel. |
| Preview.27-WASM.23 | 22724834 | Mga API para sa pagbubukod ng mga layer sa collision ng prop. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils` API (pagsusuri ng context). Pag-log sa Unity ng mga exception mula sa mga binding. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` at `Respawn` sa LocalPlayer. WorldSettings API. Inalis ang mga stub ng pahintulot sa FileStorage na wala nang gamit. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` at `SignalDiscontinuity` sa LocalPlayer. Mga method ng networking para sa oras ng server. |
| Preview.27-WASM.27 | 22810120 | **Breaking change:** Pinalitan ng mga method na `Get*()` ang mga property ng CVR API. Gumagana na ang mga binding ng `CVR.Avatar`. Hindi na kailangan ng pahintulot sa pagkakakilanlan ng user para sa Username. |
| Release-WASM.28 | wala | **Unang WASM CCK na may label na Release.** Lahat ng exception ay nakapaloob na sa `ScriptException`, kasama ang source file at numero ng linya, sipi ng linyang nagdulot ng error at call stack ng bawat frame. Mula 0.0.65 naging 0.0.66 ang runtime module. |
| Release-WASM.29 | wala | Naayos ang paghawak sa mga exception sa mga project na maraming code. Mula 0.0.66 naging 0.0.67 ang runtime module. |
| Release-WASM.30 | wala | Naayos ang mga math type ng Unity. Mula 0.0.67 naging 0.0.68 ang runtime module. |
| Release-WASM.31 | 23402374 | **Unang pagbabago sa saklaw ng API mula .28.** Nadagdag ang mga binding ng `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` at ng attribute na `RequireComponent`. Binago ang pag-redirect ng mga UnityEvent para sa mga property sa target na Behaviour. Mula 0.0.68 naging 0.0.71 ang runtime module. |
| Release-WASM.32 | wala | **Mula 4.0.0 naging 4.0.1 ang base na bersiyon ng CCK.** Binago ang serializer upang maayos ang paghawak sa fake-null ng Unity at magkaroon ng wrapper na `.Value` ang mga reference. Bagong generator ng pangalan ng preview file (`PreviewNumber`). Naayos ang label ng `CVRLineRendererHelper` sa `[AddComponentMenu]`. Mula 0.0.71 naging 0.0.72 ang runtime module. |
| Release-WASM.33 | wala | **Hotfix.** Pinalitan ng `continue` ang `return` ng serializer kapag null ang value. Dati, napuputol ang mga list sa unang null na element, kaya nasisira ang naka-save na data nang walang abiso. Isang beses nang sine-serialize ng build processor ang bawat `WasmBehaviour` sa isang dictionary bago iproseso ang mga target. Sa CCK editor lamang ang pagbabago at nananatiling 0.0.72 ang runtime module. |
| Release-WASM.34 | wala | Napananatili ang mga reference sa `AnimationCurve` at `Gradient` pagkatapos ng serialization ng `WasmBehaviour`. Mula 0.0.72 naging 0.0.73 ang runtime module. |
| Release-WASM.35 | wala | `4.0.1` na ang bersiyon sa pangalan ng file. Pinapanatili ng build processor ang orihinal na component hanggang mailipat ang mga reference. Naayos ang field index ng UnityEvent. |
| Release-WASM.36 | wala | **Breaking change sa source code:** Inilipat sa bagong API na `LocalPlayer.CharacterController` ang mga member ng `LocalPlayer` para sa paggalaw (humigit-kumulang 140 member). Bersiyong 0.0.75 ang runtime module. |
| Release-WASM.38 | wala | **Breaking change sa source code:** Hinati ang `BufferReaderWriter` sa `BufferReader` / `BufferWriter`, na may bagong format ng data sa network. Naging apat na ulit ng dati ang network budget. Nadagdag ang mga callback para sa pag-render ng camera. Inalis ang `GetComponent(string)`. Bersiyong 0.0.81 ang runtime module. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, na may `CCK_WASM_` sa pangalan ng file. Mga binding ng dropdown at input field ng TMP at ng `Selectable`/`Slider`/`Toggle` ng UGUI. Inalis ang mga lumang host function ng `LocalPlayer`. `CVRContentPlacard`. Pinahusay ang seguridad ng FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Sa CCK lamang ang pagbabago. Hindi na kailangan ng Force Text serialization sa pag-build ng world. Puwede nang kopyahin ang lighting data sa mga binary scene. |
| 4.0.2 Preview.3 | 25084587 | **Breaking change: bagong pagpapatupad ng binder.** Magkahiwalay na ang mga binding para sa world at prop, pinalitan ang lahat ng pangalan ng host function, at gumagamit na ng UTF-8 na mga string, mga handle na may bersiyon at compute budget na batay sa oras. Nadagdag ang mga guard at binding ng Wasmtime na binuo ng CVR. Kailangang i-build muli ang mga naunang na-upload na content. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Breaking change para sa mga prop:** Sa world na lamang magagamit ang `GameObject.AddComponent`. Ibinalik ang `RenderParams` para sa world lamang. Naayos ang `TriggerScriptEvent` na may object bilang argument. Bersiyong 0.0.86 ang runtime module. |
| 4.0.3-Preview.2-WASM | walang tala | CCK 4.0.3, na walang pagbabago sa mga binding. Nadagdag ang mga expression entry at validation para sa face tracking, pagsusuri sa Animator Update Mode at mga bagong type ng Parameter Stream. Mas mahigpit na ang paghawak sa mga error sa pag-build ng WASM at pinalitan ang pagpapatupad ng FileStorage sa kopya lamang ng CCK. Nananatiling 0.0.86 ang runtime module. |

Lahat ng build na `Preview.27-WASM.2x` ay inilabas sa Steam branch na `feature_wasm`. Nauna ang ibang mga build bago pinag-isa ang mga release sa branch na ito. Sa `Release-WASM.28` unang inalis ang prefix na `Preview.N` sa pangalan ng file (`CCK_4.0.0_Release-WASM.28.unitypackage`). Inalis ang label na preview kahit patuloy pa ang pagdidisenyo ng mga API. Mula sa Release-WASM.35, `4.0.1` na ang bersiyon sa pangalan ng file. Bumalik sa label na preview ang serye ng 4.0.2, una bilang `CCK_WASM_4.0.2_Preview.N.unitypackage` at pagkatapos bilang `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Walang inilathalang changelog ang mga developer mula Release-WASM.34, kaya mula lamang sa laman ng mga package ang mga tala para sa mga build na iyon. Walang package na `Release-WASM.37` sa archive.

## Mga build ng client na walang bagong CCK [#client-builds-without-a-cck]

Inanunsiyo ang mga build na ito ng client ng `feature_wasm` nang walang bagong CCK package. Nasa kolum na CCK ang package na itinakdang gamitin sa bawat build.

| Petsa ng anunsiyo | Build ID | CCK | Pagbabago |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Mas malinaw ang mga log sa pag-set up ng WasmVM. Sinusubukan ang pag-load ng module mula sa cache sa Wine at Proton. Kapag nabigong gumawa ng instance ng WasmBehaviour, ang behaviour na iyon lamang ang dini-disable sa halip na ang buong VM. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Katulad na ng sa Unity ang serialization ng mga array, list, enum at WasmBehaviour. Kailangang ideklara na bilang `partial` ang mga WasmBehaviour at i-compile muli ang mga ito. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Naayos ang `GetAllPlayers`, na dating maling nagdaragdag ng lokal na manlalaro sa dulo ng listahan. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Sinasala na ang mga component at UnityEvent sa bawat tawag sa `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Naayos ang matinding pagbagal kapag nilalagyan ng wrapper ang libo-libong component sa sistema ng script context. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Sinusuri na kung nasa tamang saklaw ang mga object na ipinapasa bilang parameter ng method. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Kapag dini-destroy ang content, kasama na ang mga Unity object na ginawa sa runtime (gamit ang constructor o `Object.Instantiate`). Isinama rin ang `.materials` at `.mesh` sa prosesong ito sa ikalawang build noong araw na iyon. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Puwede nang i-override ang pahintulot ng binding sa bawat member. Naayos ang mga binding ng `GetComponent` sa context ng may-ari na Any. Magagamit na sa saklaw na Any ang mga read-only na binding ng `Transform` at `Camera`. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Iniayon sa pinakabagong nightly build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Iniayon sa pinakabagong nightly build at pinabilis ang pagtutugma ng mga object sa mga index ng mga ito sa VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Iniayon sa pinakabagong stable build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Iniayon sa pinakabagong stable build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Ini-sync sa public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Binuo gamit ang GS2, kaya hindi makakasama sa laro ang mga manlalarong nasa ibang branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Muling binuo gamit ang pinakabagong mga pagbabago sa develop (GS2). Lumalabas ang splash screen ng Unity. |
| 2026-11-24 | hindi inilathala | 4.0.2 Preview.3-Wasm.44 | Ini-sync sa `public-scripting` para sa GS2. Kailangang i-build muli ang content na na-build bago ang pagbabago sa binder sa 4.0.2. |
| 2026-11-27 | hindi inilathala | 4.0.2 Preview.3-Wasm.44 | Ini-sync sa pinakabagong nightly build. May mga pansamantalang WASM binding ng Unity 2022 para sa mga API na inalis nang lumipat sa Unity 6 ang client. |

## Mga build ng client sa public-scripting [#public-scripting-client-builds]

Inilabas ang mga build na ito ng client ng `public-scripting` nang walang bagong CCK package at walang anunsiyo mula sa mga developer, kaya ang bawat tala ay naglalarawan ng mga pagbabago sa mismong build ng laro.

### 2027-01-01 [#2027-01-01]

Pareho pa rin ang WASM API at ang CCK 4.0.3-Preview.2-WASM sa build 27823568. Tingnan ang [mga pag-aayos sa audio sa 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, na ginagamit kasama ng CCK 4.0.3-Preview.2-WASM. Walang pagbabago sa mga binding. Inaalis na ng content filter na Scripts ang mga WASM script sa mga avatar at prop sa mga client na gumagamit ng filter na iyon. Sumusunod na rin sa Lookalike ng remote na manlalaro ang mga getter ng avatar point. Tingnan ang [Mga build ng 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, na ginagamit kasama ng CCK 4.0.3-Preview.2-WASM. Wala nang binding para sa `AudioSource.SetSpatializerFloat` at sa world na lamang magagamit ang mga setter na `priority` at `spatialize`. Tingnan ang [Mga build ng 4.0.3](./4-0-3.md#game-build-27542724).

## Mga tala [#notes]

Sinisipi sa mga seksyong **Tala ng developer** ang mga anunsiyo sa channel ng CVR para sa closed testing, gaya ng pagkakalathala nang ilabas ang mga build. Walang opisyal na changelog file para sa WASM CCK mula sa mga developer, kaya ang mga anunsiyong ito lamang ang tala sa pagkakasunod-sunod ng mga pagbabago.

Ang mga tag na **[nakumpirma]**, **[wala sa anunsiyo]** at **[pagwawasto]** ay tumutukoy sa mga obserbasyon mula sa pagsusuri ng mga inilabas na build at ng kasalukuyang build ng laro na wala sa mga anunsiyo ng developer. Kung may pagkakaiba sa anunsiyo at sa mismong build, ang build ang sinusunod at binabanggit sa tala ang pagkakaiba. Sadyang inalis ang mga key ng Steam branch. Pinanatili ang mga pangalan ng branch (`WASM`, `NAK`, `feature_wasm`) at mga build ID.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Mga Convention ng API](../api-conventions.md) ang kasalukuyang API matapos ang mga pagbabago. Nasa [Arkitektura ng WASM](../architecture.md) ang paliwanag sa kasalukuyang ayos ng runtime, at sa [Validator ng Script](../validator.mdx) puwedeng suriin ang code batay sa kasalukuyang saklaw ng API.
