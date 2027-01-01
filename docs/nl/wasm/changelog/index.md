---
title: Wijzigingsoverzicht van de WASM CCK
description: De volledige geschiedenis van de CVR WASM CCK, van de eerste testpreview tot 4.0.3-Preview.2-WASM, gecontroleerd aan de hand van de uitgebrachte pakketten.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Dit overzicht volgt alle builds van de CVR WASM CCK op de besloten testbranch, vanaf de reeksen `Preview.N-WASM.M` en `Release-WASM.M` tot en met `4.0.2 Preview.N` en `4.0.3` (de meest recente build is `4.0.3-Preview.2-WASM`). In 4.0.2 Preview.3 is de code voor de bindings herschreven, waardoor eerder gebouwde content niet meer werkt. Lees de beschrijving van die versie voordat de CCK wordt bijgewerkt.

Per build is het door de ontwikkelaars gepubliceerde wijzigingsoverzicht opgenomen, waar beschikbaar met het bijbehorende Steam-build-ID. Sleutels voor Steam-branches zijn weggelaten, de branchnamen en build-ID's staan wel vermeld. De aanduidingen **[geverifieerd]** en **[niet aangekondigd]** verwijzen naar bevindingen uit vergelijking van de pakketten met de chatberichten van de ontwikkelaars.

## Versies [#versions]

| Pagina | Versiebereik |
| --- | --- |
| [4.0.3-builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (meest recent) |
| [4.0.2-builds](./4-0-2.md) | Preview.1 t/m Preview.3-Wasm.44 |
| [4.0.1-builds](./4-0-1.md) | Release-WASM.35 t/m Release-WASM.38 |
| [4.0.0-releasebuilds](./4-0-0-release.md) | Release-WASM.28 t/m Release-WASM.34 |
| [4.0.0-previewbuilds](./4-0-0-preview.md) | Preview.11.WASM.1 t/m Preview.27-WASM.27 |

## Belangrijkste wijzigingen per build [#at-a-glance]

| Versie | Build-ID | Belangrijkste wijziging |
| --- | --- | --- |
| Preview.11.WASM.1 | geen | Eerste uitgave. De WASM-module wordt automatisch gedownload en via `[ExternallyVisible]` zijn methoden in WASM aanroepbaar. |
| Preview.11-WASM.2 | geen | Correcties voor lokaal testen en testen in Play Mode, plus een menu-item om een WasmBehaviour aan te maken. |
| Preview.11-WASM.3 | geen | Methodeaanroepen tussen interactables en WASM werken in beide richtingen. |
| Preview.11-WASM.4 | 20022802 | Bevat de wijzigingen uit develop en een correctie voor de initialisatie van `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Ondersteuning voor de gebeurtenissen `OnBecameVisible/Invisible` en de methoden `GetPosition/GetRotation` op LocalPlayer. |
| Preview.11-WASM.6 | geen | Wereldbuilds beschadigen de lightmapgegevens niet meer. Nieuwe projectdescriptor, met mogelijk ondersteuning voor Linux. |
| Preview.12-WASM.8 | geen | Introductie van de component `CCKWasmProjectDescriptor` en een schakelaar voor uitgebreide logmeldingen bij WASM-builds. |
| Preview.12-WASM.9 | geen | De koppelingen voor de bindings zijn opnieuw gegenereerd. |
| Preview.12-WASM.10 | (NAK 20249206) | Nieuwe eigenschappen met `Get/Set` voor LocalPlayer en correcties in de brongenerator. |
| Preview.12-WASM.12 | geen | Portalgebeurtenissen en bindings voor `CustomRenderTexture`, `Texture2DArray` en `Texture3D`. WasmBehaviour initialiseert zonder reflectie. |
| Preview.12-WASM.13 | 20599241 | Correctie voor de serialisatie van `List<Object>` en `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introductie van het rechtenmodel.** Uitzonderingen uit bindings worden doorgegeven aan de VM. Ondersteuning voor de serialisatie van structs. |
| Preview.12-WASM.15 | geen | Attributen voor de editor blijven buiten de WASM-module, tenzij het preprocessorsymbool `UNITY_EDITOR_ATTRIBUTES` is ingesteld. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` ondersteunt `Instantiate`, `AddComponent` en `GetComponent`. API voor CVR-invoer en het aanmaken van mappen via FileStorage. |
| Preview.13-WASM.17 | 20940079 | Correcties voor VR-invoer en een null-pointer bij een bestand in FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindings voor `GraphicsBuffer`, `GeometryUtility` en `CVRCamera`. Preprocessorsymbolen waarmee scripts onderscheid maken tussen contenttypen. |
| Preview.13-WASM.18.1 | geen | Verhelpt een conflict tussen Newtonsoft.Json-assemblies. |
| Preview.16-WASM.18.1 | geen | Uploaden werkt weer in Unity 2022. |
| Preview.16-WASM.19 | geen | Toevoeging van `Unity.Mathematics` en serialisatie van typen met meerdere partial-declaraties. Scriptinstanties werken zonder reflectie. |
| Preview.16-WASM.20 | geen | Ondersteuning voor overervingsketens van WasmBehaviour en correcties voor `Object.Instantiate` zonder reflectie. |
| Preview.16-WASM.20.1 | geen | Correctie voor spelgebeurtenissen. |
| Preview.16-WASM.20.2 | geen | Correctie voor alle WasmBehaviour-gebeurtenissen. |
| Preview.16-WASM.21 | geen | Herziene serialisatie en een testframework. Ondersteuning voor de serialisatie van UnityEvents op WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **API voor `WorldPermissions`.** Username en UserId vereisen het recht User-Identity. Herziene verwerking van handles. Onderbreking op basis van epochs vervangt fuel. |
| Preview.27-WASM.23 | 22724834 | API's voor uitgesloten botsingslagen van props. |
| Preview.27-WASM.24 | 22727107 | Nieuwe `WasmUtils`-API om de context op te vragen. Unity logt uitzonderingen afkomstig uit bindings. |
| Preview.27-WASM.25 | 22791065 | Uitbreiding van LocalPlayer met `IgnoreCollision`, `SetHeadHiddenCamera` en `Respawn`. Nieuwe WorldSettings-API en verwijdering van ongebruikte stubs voor FileStorage-rechten. |
| Preview.27-WASM.26 | 22792582 | Nieuwe methoden `SetPositionAndRotation` en `SignalDiscontinuity` op LocalPlayer en methoden voor servertijd op Networking. |
| Preview.27-WASM.27 | 22810120 | **Niet-compatibele wijziging.** Eigenschappen in CVR-API's worden `Get*()`-methoden. De bindings voor `CVR.Avatar` zijn beschikbaar en voor Username vervalt de eis van het recht User-Identity. |
| Release-WASM.28 | geen | **Eerste WASM CCK met Release in de naam.** Alle uitzonderingen komen in een `ScriptException` terecht, met bronbestand en regelnummer, een weergave van de regel waarop de fout optrad en de aanroepstack per frame. De runtimemodule is bijgewerkt van 0.0.65 naar 0.0.66. |
| Release-WASM.29 | geen | Correctie voor falende afhandeling van uitzonderingen in projecten met veel code. De runtimemodule gaat van 0.0.66 naar 0.0.67. |
| Release-WASM.30 | geen | De wiskundige typen van Unity werken weer. De runtimemodule gaat van 0.0.67 naar 0.0.68. |
| Release-WASM.31 | 23402374 | **Eerste wijziging in de beschikbare API sinds .28.** Nieuwe bindings voor `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` en het attribuut `RequireComponent`. Gewijzigde omleiding van UnityEvents voor eigenschappen op de Behaviour waarop ze gericht zijn. De runtimemodule gaat van 0.0.68 naar 0.0.71. |
| Release-WASM.32 | geen | **De CCK-basisversie gaat van 4.0.0 naar 4.0.1.** De vernieuwde serializer houdt correct rekening met Unity's fake null en geeft referenties een `.Value`-wrapper. Nieuwe generatie van bestandsnamen voor previews (`PreviewNumber`). Correctie van het label van `CVRLineRendererHelper` in `[AddComponentMenu]`. De runtimemodule gaat van 0.0.71 naar 0.0.72. |
| Release-WASM.33 | geen | **Hotfix.** Bij null is in de serializer `return` vervangen door `continue`. Voorheen werden lijsten bij een null-element afgekapt, waardoor opgeslagen gegevens ongemerkt beschadigd raakten. De buildprocessor serialiseert iedere `WasmBehaviour` eenmalig vooraf naar een dictionary, in plaats van tijdens de verwerking van elk doel. Alleen de CCK-editor is gewijzigd, de runtimemodule behoudt versie 0.0.72. |
| Release-WASM.34 | geen | Referenties naar `AnimationCurve` en `Gradient` blijven behouden bij de serialisatie van `WasmBehaviour`. De runtimemodule gaat van 0.0.72 naar 0.0.73. |
| Release-WASM.35 | geen | De bestandsnaam bevat nu `4.0.1`. De buildprocessor behoudt de oorspronkelijke component totdat de referenties zijn omgezet. Correctie van de veldindex voor UnityEvents. |
| Release-WASM.36 | geen | **Niet-compatibele wijziging voor broncode.** API-elementen voor beweging worden verplaatst van `LocalPlayer` naar de nieuwe API `LocalPlayer.CharacterController` (ongeveer 140 API-elementen). Runtimemodule 0.0.75. |
| Release-WASM.38 | geen | **Niet-compatibele wijziging voor broncode.** `BufferReaderWriter` wordt opgesplitst in `BufferReader` en `BufferWriter`, met een nieuwe byte-indeling voor netwerkberichten. Viermaal het netwerkbudget. Rendercallbacks voor camera's. `GetComponent(string)` is verwijderd. Runtimemodule 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 met `CCK_WASM_` in de bestandsnaam. Bindings voor Dropdown en Input Field van TMP en voor `Selectable`, `Slider` en `Toggle` van UGUI. De oude hostfuncties van `LocalPlayer` zijn verwijderd. Introductie van `CVRContentPlacard` en aangescherpte beveiliging van FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Wijzigingen uitsluitend in de CCK. Wereldbuilds vereisen geen Force Text-serialisatie meer. Belichtingsgegevens kunnen ook uit binaire scènes worden gekopieerd. |
| 4.0.2 Preview.3 | 25084587 | **Niet-compatibele wijziging door herziening van de bindings.** Aparte wereld- en proplinkers, nieuwe namen voor alle hostfuncties, tekenreeksen in UTF-8, handles met versienummers, een rekenbudget, beveiligingsklassen en een door CVR gebouwde Wasmtime-binding. Bouw oude uploads opnieuw. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Niet-compatibele wijziging voor props.** `GameObject.AddComponent` werkt voortaan uitsluitend in werelden. `RenderParams` is opnieuw beschikbaar, eveneens alleen in werelden. Correctie voor `TriggerScriptEvent` met een object als argument. Runtimemodule 0.0.86. |
| 4.0.3-Preview.2-WASM | niet vastgelegd | CCK 4.0.3 zonder wijzigingen in de bindings. Expressiekoppelingen en validatie voor gezichtstracking, controle van Update Mode op de Animator, nieuwe typen voor Parameter Stream en strengere afhandeling van WASM-buildfouten. Alleen de CCK-versie van FileStorage is herschreven. De runtimemodule behoudt versie 0.0.86. |

De volledige reeks `Preview.27-WASM.2x` verscheen op de Steam-branch `feature_wasm`. Voordien waren de tests nog niet op deze branch samengebracht. Met `Release-WASM.28` verdwijnt het voorvoegsel `Preview.N` voor het eerst uit de bestandsnaam (`CCK_4.0.0_Release-WASM.28.unitypackage`). De naam draagt daarmee geen previewlabel meer, hoewel de API's nog in ontwikkeling zijn. Sinds Release-WASM.35 bevat de bestandsnaam `4.0.1`. In de 4.0.2-reeks keert het previewlabel terug met `CCK_WASM_4.0.2_Preview.N.unitypackage` en vervolgens met `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Vanaf Release-WASM.34 ontbreken wijzigingsoverzichten van de ontwikkelaars. De beschrijvingen zijn vanaf die versie volledig gebaseerd op de inhoud van de pakketten. In het archief is geen pakket `Release-WASM.37` aanwezig.

## Clientbuilds zonder nieuw CCK-pakket [#client-builds-without-a-cck]

Voor de volgende aangekondigde clientbuilds op `feature_wasm` verscheen geen nieuw CCK-pakket. De kolom CCK vermeldt het pakket dat bij de clientbuild hoort.

| Publicatiedatum | Build-ID | CCK | Wijziging |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Overzichtelijkere logmeldingen bij de initialisatie van WasmVM. Experimenteel laden van modules uit de cache onder Wine en Proton. Als het aanmaken van een WasmBehaviour mislukt, blijft de rest van de VM actief en wordt alleen die scriptinstantie uitgeschakeld. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialisatie van arrays, lijsten, enums en WasmBehaviours zoals in Unity. WasmBehaviours moeten voortaan `partial` zijn en opnieuw worden gecompileerd. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Het toevoegen van de lokale speler door `GetAllPlayers` verloopt weer correct. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Elke aanroep van `Object.Instantiate` filtert nu de componenten en UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Een ernstig prestatieprobleem bij het aanmaken van duizenden componentwrappers binnen het scriptcontextsysteem is opgelost. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Bij objecten die methoden als argument ontvangen, wordt voortaan de scope gecontroleerd. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Bij het vernietigen van content worden ook Unity-objecten vernietigd die tijdens de uitvoering zijn aangemaakt (via een constructor of `Object.Instantiate`). Vanaf een tweede build op dezelfde dag geldt dat eveneens voor `.materials` en `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Rechten voor bindings zijn per API-element te overschrijven. Correcties voor bindings van `GetComponent` in de eigenaarscontext Any. Alleen-lezen bindings van `Transform` en `Camera` zijn beschikbaar in scope Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Bijgewerkt tot de recentste nightly. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Bijgewerkt tot de recentste nightly, met bovendien een snellere koppeling van objecten aan hun index in de VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Bijgewerkt tot de recentste stabiele versie. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Bijgewerkt tot de recentste stabiele versie. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Gelijkgetrokken met public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Gebouwd met GS2, waardoor aansluiten bij spelers op andere branches niet mogelijk is. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Opnieuw gebouwd met de recentste wijzigingen uit develop (GS2). Het startscherm van Unity wordt getoond. |
| 2026-11-24 | niet gepubliceerd | 4.0.2 Preview.3-Wasm.44 | Voor GS2 gelijkgetrokken met `public-scripting`. Content uit de periode vóór de wijziging van de bindings in 4.0.2 moet opnieuw worden gebouwd. |
| 2026-11-27 | niet gepubliceerd | 4.0.2 Preview.3-Wasm.44 | Gelijkgetrokken met de recentste nightly. Tijdelijke WASM-bindings voor Unity 2022 vervangen de onderdelen die bij het bijwerken van de client naar Unity 6 zijn verwijderd. |

## Clientbuilds op public-scripting [#public-scripting-client-builds]

Deze clientbuilds op `public-scripting` verschenen zonder nieuw CCK-pakket of bericht van de ontwikkelaars. De beschrijvingen geven aan welke veranderingen in het spel zelf zijn vastgesteld.

### 2027-01-01 [#2027-01-01]

Build 27823568 gebruikt dezelfde WASM-API en CCK 4.0.3-Preview.2-WASM. Zie de [audioverbeteringen in 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895 hoort bij CCK 4.0.3-Preview.2-WASM. De bindings zijn gelijk gebleven. Het contentfilter Scripts verwijdert nu WASM-scripts van avatars en props op clients waarop dat filter actief is. De getters voor avatarpunten volgen de Lookalike van een andere speler. Zie [4.0.3-builds](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724 hoort bij CCK 4.0.3-Preview.2-WASM. De binding voor `AudioSource.SetSpatializerFloat` is vervallen, en de setters voor `priority` en `spatialize` werken alleen nog in werelden. Zie [4.0.3-builds](./4-0-3.md#game-build-27542724).

## Verantwoording [#notes]

De rubrieken **Ontwikkelaarsbericht** citeren de aankondigingen in het besloten testkanaal van CVR ten tijde van de uitgave. Voor de WASM CCK bestaat geen officieel wijzigingsbestand. Alleen deze berichten vormen een chronologisch verslag van de wijzigingen.

De aanduidingen **[geverifieerd]**, **[niet aangekondigd]** en **[correctie]** markeren bevindingen uit onderzoek van de uitgebrachte pakketten en de huidige spelbuild, buiten de berichten van de ontwikkelaars om. Bij een afwijking tussen een bericht en de uitgebrachte build is de build leidend en staat het verschil vermeld. Steam-branchsleutels zijn bewust weggelaten. De branchnamen (`WASM`, `NAK`, `feature_wasm`) en build-ID's staan wel vermeld.

## Verwante onderwerpen [#related]

[API-conventies](../api-conventions.md) beschrijft de API zoals die er na de herzieningen uitziet, [Architectuur](../architecture.md) behandelt de huidige runtime en de interactieve [Scriptvalidator](../validator.mdx) controleert scripts aan de hand van de huidige momentopname van de beschikbare API.
