---
title: Changelog ng WASM CCK
description: Kasaysayan ng CVR WASM CCK mula sa unang preview para sa testing hanggang 4.0.3-Preview.2-WASM, batay sa paghahambing sa mga inilabas na package.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Saklaw ng talang ito ang lahat ng build ng CVR WASM CCK na inilabas sa branch para sa closed testing, mula sa mga build na `Preview.N-WASM.M` at `Release-WASM.M` hanggang sa mga build na `4.0.2 Preview.N` at `4.0.3`. Pinakabago ang `4.0.3-Preview.2-WASM`. Dahil hindi na gagana sa bagong binder ng 4.0.2 Preview.3 ang content na na-build sa mga naunang bersiyon, basahin muna ang tala para sa build na iyon bago mag-upgrade.

Kasama sa bawat tala ang changelog na inilathala ng mga developer at, kung mayroon, ang Steam Build ID. Inalis ang mga key ng Steam branch, habang pinanatili ang mga pangalan ng branch at ang mga Build ID. Ang mga talang may tag na **[nakumpirma]** o **[wala sa anunsiyo]** ay batay sa paghahambing ng laman ng mga package sa mga anunsiyo ng developer sa chat.

## Mga bersiyon [#versions]

| Pahina | Mga build na saklaw |
| --- | --- |
| [Mga build ng 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (pinakabagong build) |
| [Mga build ng 4.0.2](./4-0-2.md) | Mula Preview.1 hanggang Preview.3-Wasm.44 |
| [Mga build ng 4.0.1](./4-0-1.md) | Mula Release-WASM.35 hanggang Release-WASM.38 |
| [Mga release build ng 4.0.0](./4-0-0-release.md) | Mula Release-WASM.28 hanggang Release-WASM.34 |
| [Mga preview build ng 4.0.0](./4-0-0-preview.md) | Mula Preview.11.WASM.1 hanggang Preview.27-WASM.27 |

## Mga pangunahing pagbabago [#at-a-glance]

| Bersiyon | Build ID | Pangunahing pagbabago |
| --- | --- | --- |
| Preview.11.WASM.1 | walang tala | Unang inilabas na build, na awtomatikong nagda-download ng Wasm module at sumusuporta sa pagtawag sa mga method sa WASM gamit ang `[ExternallyVisible]`. |
| Preview.11-WASM.2 | walang tala | Mga pagwawasto sa lokal na testing at sa testing sa Play Mode, at opsyon sa menu para gumawa ng WasmBehaviour. |
| Preview.11-WASM.3 | walang tala | Gumagana na sa magkabilang direksiyon ang mga tawag sa method sa pagitan ng Interactable at WASM. |
| Preview.11-WASM.4 | 20022802 | Naipasok ang mga pagbabago mula sa develop at naitama ang pag-initialize ng `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Pagkonekta sa mga event na `OnBecameVisible/Invisible` at pagdagdag ng `GetPosition/GetRotation` sa LocalPlayer. |
| Preview.11-WASM.6 | walang tala | Naitama ang pag-build ng world na dating sumisira sa lightmap data. Nagdagdag din ng project descriptor, na may posibleng suporta sa Linux. |
| Preview.12-WASM.8 | walang tala | Unang pagsama ng component na `CCKWasmProjectDescriptor` at ng toggle para sa mas detalyadong output ng Wasm build. |
| Preview.12-WASM.9 | walang tala | Muling pagbuo ng mga link ng binder. |
| Preview.12-WASM.10 | (NAK 20249206) | Mga property na `Get/Set` sa LocalPlayer at mga pagwawasto sa source generator. |
| Preview.12-WASM.12 | walang tala | Mga event ng portal at mga binding para sa `CustomRenderTexture`, `Texture2DArray` at `Texture3D`. Nai-initialize na ang WasmBehaviour nang walang reflection. |
| Preview.12-WASM.13 | 20599241 | Pagwawasto sa pag-serialize ng `List<Object>` at `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Bagong sistema ng mga pahintulot.** Ipinapasa na sa VM ang mga exception ng binding at puwede nang mag-serialize ng mga struct. |
| Preview.12-WASM.15 | walang tala | Isinasama lamang sa WASM module ang mga attribute ng editor kung nakatakda ang define na `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` na may `Instantiate`, `AddComponent` at `GetComponent`, kasama ang CVR Input API at suporta sa paggawa ng folder sa FileStorage. |
| Preview.13-WASM.17 | 20940079 | Mga pagwawasto sa VR input at sa paghawak ng FileStorage sa file na may nullptr. |
| Preview.13-WASM.18 | 21097861 | Mga binding para sa `GraphicsBuffer`, `GeometryUtility` at `CVRCamera`, at mga define sa pag-script ayon sa context ng content. |
| Preview.13-WASM.18.1 | walang tala | Paglutas sa pagsasalungatan ng mga assembly na may kinalaman sa Newtonsoft.Json. |
| Preview.16-WASM.18.1 | walang tala | Pagwawasto sa pag-upload gamit ang mga bersiyon ng Unity 2022. |
| Preview.16-WASM.19 | walang tala | Nadagdag ang `Unity.Mathematics` at nase-serialize na ang mga type na may higit sa isang partial na deklarasyon. Gumagana na rin ang behaviour nang walang reflection. |
| Preview.16-WASM.20 | walang tala | Mga inheritance chain na umaabot sa WasmBehaviour at mga pagwawasto sa `Object.Instantiate` para gumana nang walang reflection. |
| Preview.16-WASM.20.1 | walang tala | Pagwawasto sa mga event ng laro. |
| Preview.16-WASM.20.2 | walang tala | Pagwawasto sa lahat ng event ng WasmBehaviour. |
| Preview.16-WASM.21 | walang tala | Binago ang serialization at nagdagdag ng framework para sa testing. Nase-serialize na rin ang UnityEvent sa mga WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API.** Kailangan na ang pahintulot na User-Identity para ma-access ang Username at UserId. Binago rin ang handle manager at pinalitan ng epoch interruption ang fuel. |
| Preview.27-WASM.23 | 22724834 | Mga API para sa pagtatakda ng mga layer na hindi kasama sa collision ng prop. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils` API para sa mga query sa context, at pag-log ng mga exception ng binding sa Unity. |
| Preview.27-WASM.25 | 22791065 | Mga method na `IgnoreCollision`, `SetHeadHiddenCamera` at `Respawn` sa LocalPlayer, pati ang WorldSettings API. Inalis ang mga stub para sa mga pahintulot sa FileStorage na wala nang gamit. |
| Preview.27-WASM.26 | 22792582 | Mga method na `SetPositionAndRotation` at `SignalDiscontinuity` sa LocalPlayer at mga method ng Networking para sa oras ng server. |
| Preview.27-WASM.27 | 22810120 | **Breaking change.** Pinalitan ng mga method na `Get*()` ang mga property ng mga CVR API. Gumagana na rin ang mga binding ng `CVR.Avatar` at hindi na kailangan ang pahintulot na User-Identity para ma-access ang Username. |
| Release-WASM.28 | walang tala | **Unang WASM CCK na may label na Release.** Binabalot ang lahat ng exception sa `ScriptException`, kasama ang source file, numero at preview ng linyang may error, at call stack sa bawat frame. Na-update ang runtime module mula 0.0.65 hanggang 0.0.66. |
| Release-WASM.29 | walang tala | Naitama ang dating pagpalya sa paghawak ng exception sa mga project na maraming code. Na-update ang runtime module mula 0.0.66 hanggang 0.0.67. |
| Release-WASM.30 | walang tala | Naitama ang mga math type ng Unity na dating hindi gumagana. Na-update ang runtime module mula 0.0.67 hanggang 0.0.68. |
| Release-WASM.31 | 23402374 | **Unang pagbabago sa saklaw ng mga binding mula noong .28.** Nagkaroon ng mga binding ang `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` at ang attribute na `RequireComponent`. Binago ang pag-redirect ng mga event ng Unity para sa mga property ng target na Behaviour. Na-update ang runtime module mula 0.0.68 hanggang 0.0.71. |
| Release-WASM.32 | walang tala | **Itinaas mula 4.0.0 sa 4.0.1 ang base version ng CCK.** Binago ang serializer para tama ang paghawak sa fake null ng Unity, at nilalagyan na ng wrapper na `.Value` ang mga reference. May bagong generator ng pangalan ng file para sa mga preview (`PreviewNumber`), at naitama ang label ng `CVRLineRendererHelper` sa `[AddComponentMenu]`. Na-update ang runtime module mula 0.0.71 hanggang 0.0.72. |
| Release-WASM.33 | walang tala | **Hotfix.** Pinalitan ng serializer ang `return` ng `continue` para sa mga null na element, dahil dati ay napuputol ang listahan sa unang null at nasisira ang naka-save na data nang walang abiso. Bago iproseso ang mga target, sine-serialize na ng build processor sa isang dictionary ang bawat `WasmBehaviour` nang isang beses. Dati, inuulit ang serialization para sa bawat target. Sa editor lamang ng CCK ang pagbabago at nananatiling 0.0.72 ang runtime module. |
| Release-WASM.34 | walang tala | Nananatili ang mga reference sa `AnimationCurve` at `Gradient` sa pag-serialize ng `WasmBehaviour`. Na-update ang runtime module mula 0.0.72 hanggang 0.0.73. |
| Release-WASM.35 | walang tala | Lumipat sa `4.0.1` ang bersiyon sa pangalan ng file. Pinananatili ng build processor ang orihinal na component hanggang maitalaga muli ang mga reference. Naitama rin ang field index ng UnityEvent. |
| Release-WASM.36 | walang tala | **Breaking change sa source code.** Inilipat ang mga member ng `LocalPlayer` para sa paggalaw (humigit-kumulang 140 member) sa bagong API na `LocalPlayer.CharacterController`. Bersiyong 0.0.75 ang runtime module. |
| Release-WASM.38 | walang tala | **Breaking change sa source code.** Hinati ang `BufferReaderWriter` sa `BufferReader` at `BufferWriter`, na may bagong format ng data sa network. Naging apat na ulit ang budget sa network at nadagdag ang mga callback para sa pag-render ng camera. Inalis ang `GetComponent(string)`. Bersiyong 0.0.81 ang runtime module. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 na may `CCK_WASM_` sa pangalan ng file. Nadagdag ang mga binding para sa dropdown at input field ng TMP at sa `Selectable`, `Slider` at `Toggle` ng UGUI. Inalis ang mga lumang host function ng `LocalPlayer`, idinagdag ang `CVRContentPlacard` at hinigpitan ang mga pagsusuri sa FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Mga pagbabago sa CCK lamang. Hindi na kailangang naka-Force Text ang serialization sa pag-build ng world, at nakokopya na ang lighting data sa mga binary na scene. |
| 4.0.2 Preview.3 | 25084587 | **Breaking change dahil sa pagpapalit ng binder.** Magkahiwalay na ang mga linker para sa world at prop. Bago na ang mga pangalan ng lahat ng host function, UTF-8 na ang mga string, may bersiyon na ang mga handle at nakabatay na sa oras ang compute budget. Nadagdag din ang mga guard at ang binding ng Wasmtime na binuo ng CVR. Kailangang i-build muli ang mga naunang na-upload na content. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Breaking change para sa mga prop.** Sa world na lamang magagamit ang `GameObject.AddComponent`. Ibinalik ang `RenderParams` para sa world lamang at itinama ang `TriggerScriptEvent` na may object bilang argument. Bersiyong 0.0.86 ang runtime module. |
| 4.0.3-Preview.2-WASM | walang tala | CCK 4.0.3, na may kaparehong mga binding. Nadagdag ang mga expression entry at validation para sa face tracking, pagsusuri sa Animator Update Mode, at mga bagong type ng Parameter Stream. Mas mahigpit na ang paghawak sa mga error sa pag-build ng WASM, at pinalitan ang pagpapatupad ng FileStorage sa kopya lamang ng CCK. Nananatiling 0.0.86 ang runtime module. |

Lahat ng build na `Preview.27-WASM.2x` ay inilabas sa Steam branch na `feature_wasm`. Lumabas ang mga naunang build bago naging iisa ang branch para sa mga release na ito. Unang inalis sa `Release-WASM.28` ang prefix na `Preview.N` sa pangalan ng file (`CCK_4.0.0_Release-WASM.28.unitypackage`). Sa puntong iyon, inalis na ang label na preview kahit dinidisenyo pa ang mga API. Mula sa Release-WASM.35, `4.0.1` na ang bersiyon sa pangalan ng file. Ibinalik ang label na preview sa serye ng 4.0.2, una sa `CCK_WASM_4.0.2_Preview.N.unitypackage` at pagkatapos sa `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Dahil walang inilathalang changelog ang mga developer mula Release-WASM.34, sa laman lamang ng mga package nagmula ang mga tala para sa mga build na iyon. Walang package na `Release-WASM.37` sa archive.

## Mga build ng client na walang bagong CCK [#client-builds-without-a-cck]

Walang kasamang bagong CCK package ang mga anunsiyo para sa mga build na ito ng client ng `feature_wasm`. Nasa kolum na CCK ang package na itinakdang gamitin sa bawat build.

| Petsa ng anunsiyo | Build ID | CCK | Pagbabago |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Nilinaw ang mga log sa pag-set up ng WasmVM at sinubukan ang pag-load ng module mula sa cache sa Wine at Proton. Kapag hindi nakagawa ng instance ng isang WasmBehaviour, ang behaviour na iyon lamang ang dini-disable sa halip na ang buong VM. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Nase-serialize na ang mga array, list, enum at WasmBehaviour gaya sa Unity. Kailangang ideklara na bilang `partial` ang mga WasmBehaviour at i-compile muli ang mga ito. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Naitama ang maling pagsama ng `GetAllPlayers` sa lokal na manlalaro sa dulo ng listahan. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Sinasala na ang mga component at UnityEvent sa tuwing tinatawag ang `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Naitama ang matinding pagbagal sa paglalagay ng wrapper sa libo-libong component sa sistema ng script context. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Sinusuri na kung nasa tamang saklaw ang bawat object na ipinapasa bilang parameter ng method. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Kapag dini-destroy ang content, kasama na ang mga Unity object na ginawa sa runtime sa pamamagitan ng constructor o ng `Object.Instantiate`. Isinama rin ang `.materials` at `.mesh` sa ikalawang build noong araw na iyon. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Puwede nang i-override ang pahintulot ng binding sa bawat member. Naitama ang mga binding ng `GetComponent` sa context ng may-ari na Any, at magagamit na sa saklaw na Any ang mga read-only na binding ng `Transform` at `Camera`. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Pag-sync sa pinakabagong nightly build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Pag-sync sa pinakabagong nightly build at mas mabilis na pagtutugma ng mga object sa index ng mga ito sa VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Pag-sync sa pinakabagong stable build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Pag-sync sa pinakabagong stable build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Pag-sync sa public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Binuo gamit ang GS2, kaya hindi makakasama sa laro ang mga manlalarong nasa ibang branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Muling binuo gamit ang pinakabagong mga pagbabago sa develop (GS2). Lumalabas ang splash screen ng Unity. |
| 2026-11-24 | hindi inilathala | 4.0.2 Preview.3-Wasm.44 | Pag-sync sa `public-scripting` para sa GS2. Kailangang i-build muli ang content na na-build bago pinalitan ang binder sa 4.0.2. |
| 2026-11-27 | hindi inilathala | 4.0.2 Preview.3-Wasm.44 | Pag-sync sa pinakabagong nightly build. May mga pansamantalang WASM binding ng Unity 2022 para sa mga API na inalis nang lumipat sa Unity 6 ang client. |

## Mga tala [#notes]

Sinisipi sa mga seksyong **Tala ng developer** ang mga anunsiyo sa channel ng CVR para sa closed testing, gaya ng pagkakalathala sa paglabas ng mga build. Dahil walang opisyal na changelog file ang WASM CCK mula sa mga developer, ang mga anunsiyo lamang ang tala sa pagkakasunod-sunod ng mga pagbabago.

Tinutukoy ng mga tag na **[nakumpirma]**, **[wala sa anunsiyo]** at **[pagwawasto]** ang mga obserbasyong nagmula sa pagsusuri sa mga inilabas na build at sa kasalukuyang build ng laro. Kung magkaiba ang nakasaad sa anunsiyo at ang nasa build, ang build ang sinusunod at tinutukoy sa tala ang pagkakaiba. Sadyang inalis ang mga key ng Steam branch, habang pinanatili ang mga pangalan ng branch (`WASM`, `NAK`, `feature_wasm`) at mga Build ID.

## Mga kaugnay na pahina [#related]

Inilalarawan ng [Mga Convention ng API](../api-conventions.md) ang kasalukuyang anyo ng API matapos ang mga pagbabago, samantalang nasa [Arkitektura ng WASM](../architecture.md) ang paliwanag sa kasalukuyang ayos ng runtime. Sa [Validator ng Script](../validator.mdx), puwedeng suriin ang code batay sa kasalukuyang tala ng mga binding.
