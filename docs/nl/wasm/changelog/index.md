---
title: Wijzigingsoverzicht van de WASM CCK
description: Geschiedenis van de CVR WASM CCK, van de eerste testpreview tot 4.0.3-Preview.2-WASM, gecontroleerd aan de hand van de uitgebrachte pakketten.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Hier vind je elke build van de CVR WASM CCK die op de besloten testbranch is uitgebracht, van `Preview.N-WASM.M` en `Release-WASM.M` tot de builds `4.0.2 Preview.N` en `4.0.3` (de nieuwste is `4.0.3-Preview.2-WASM`). In 4.0.2 Preview.3 is de code voor de bindings herschreven, waardoor eerder gebouwde content niet meer werkt. Lees de opmerkingen bij die build voordat je de CCK bijwerkt.

Bij elke build staat het wijzigingsoverzicht van de ontwikkelaars, met het Steam-build-ID als dat bekend is. De sleutels voor Steam-branches zijn weggelaten. De branchnamen en build-ID's staan er wel bij. De labels **[geverifieerd]** en **[niet aangekondigd]** staan bij bevindingen uit de vergelijking van de pakketten met de chatberichten van de ontwikkelaars.

## Versies

| Pagina | Builds |
| --- | --- |
| [4.0.3-builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (de nieuwste) |
| [4.0.2-builds](./4-0-2.md) | Preview.1 tot en met Preview.3-Wasm.44 |
| [4.0.1-builds](./4-0-1.md) | Release-WASM.35 tot en met Release-WASM.38 |
| [4.0.0-releasebuilds](./4-0-0-release.md) | Release-WASM.28 tot en met Release-WASM.34 |
| [4.0.0-previewbuilds](./4-0-0-preview.md) | Preview.11.WASM.1 tot en met Preview.27-WASM.27 |

## In het kort

| Versie | Build-ID | Belangrijkste wijziging |
| --- | --- | --- |
| Preview.11.WASM.1 | geen | Eerste build. De Wasm-module wordt automatisch gedownload. Met `[ExternallyVisible]` kun je een methode in WASM aanroepen. |
| Preview.11-WASM.2 | geen | Lokaal testen en testen in Play Mode werkt weer. Nieuw menu-item om een WasmBehaviour aan te maken. |
| Preview.11-WASM.3 | geen | Methodeaanroepen tussen interactables en WASM werken nu in beide richtingen. |
| Preview.11-WASM.4 | 20022802 | Wijzigingen uit develop overgenomen. Initialisatie van `WasmScriptingBridge` hersteld. |
| Preview.11-WASM.5 | 20023329 | De gebeurtenissen `OnBecameVisible/Invisible` zijn gekoppeld. LocalPlayer krijgt `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | geen | Wereldbuilds beschadigen geen lightmapgegevens meer. Projectdescriptor toegevoegd, met mogelijk ondersteuning voor Linux. |
| Preview.12-WASM.8 | geen | De component `CCKWasmProjectDescriptor` wordt meegeleverd. Optie voor uitgebreid loggen bij Wasm-builds. |
| Preview.12-WASM.9 | geen | De koppelingen voor de bindings zijn opnieuw gegenereerd. |
| Preview.12-WASM.10 | (NAK 20249206) | `Get/Set`-eigenschappen op LocalPlayer. Correcties in de brongenerator. |
| Preview.12-WASM.12 | geen | Portalgebeurtenissen. Bindings voor `CustomRenderTexture`, `Texture2DArray` en `Texture3D`. Initialisatie van WasmBehaviour zonder reflectie. |
| Preview.12-WASM.13 | 20599241 | Serialisatie van `List<Object>` en `List<WasmBehaviour>` hersteld. |
| Preview.12-WASM.14 | 20599241 | **Nieuw systeem voor rechten.** Uitzonderingen in bindings worden doorgestuurd naar de VM. Serialisatie van structs. |
| Preview.12-WASM.15 | geen | Editorattributen blijven buiten de WASM-module, tenzij het definitiesymbool `UNITY_EDITOR_ATTRIBUTES` is ingesteld. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` met `Instantiate`, `AddComponent` en `GetComponent`. CVR Input-API. FileStorage maakt de opslagmap aan. |
| Preview.13-WASM.17 | 20940079 | Correcties voor VR-invoer en een null-bestandspointer in FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindings voor `GraphicsBuffer`, `GeometryUtility` en `CVRCamera`. Definitiesymbolen voor de contentcontext van scripts. |
| Preview.13-WASM.18.1 | geen | Conflict tussen Newtonsoft.Json-assemblies opgelost. |
| Preview.16-WASM.18.1 | geen | Uploaden werkt weer in Unity 2022-versies. |
| Preview.16-WASM.19 | geen | `Unity.Mathematics` toegevoegd. Typen die over meerdere partial-declaraties zijn verdeeld, kunnen worden geserialiseerd. Behaviours werken zonder reflectie. |
| Preview.16-WASM.20 | geen | Meerlaagse overerving van WasmBehaviour en correcties voor `Object.Instantiate` zonder reflectie. |
| Preview.16-WASM.20.1 | geen | Spelgebeurtenissen hersteld. |
| Preview.16-WASM.20.2 | geen | Alle gebeurtenissen voor WasmBehaviour hersteld. |
| Preview.16-WASM.21 | geen | Serialisatie herwerkt en een testframework toegevoegd. Serialisatie van UnityEvents op WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions`-API.** Username en UserId vereisen het recht User-Identity. De handlemanager is herwerkt. Epoch-onderbreking vervangt fuel. |
| Preview.27-WASM.23 | 22724834 | API's voor uitgesloten botsingslagen van props. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils`-API om de context op te vragen. Unity logt uitzonderingen in bindings. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer krijgt `IgnoreCollision`, `SetHeadHiddenCamera` en `Respawn`. WorldSettings-API. Ongebruikte stubs voor FileStorage-rechten verwijderd. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer krijgt `SetPositionAndRotation` en `SignalDiscontinuity`. Networking krijgt methoden voor de servertijd. |
| Preview.27-WASM.27 | 22810120 | **Niet-compatibele wijziging.** Eigenschappen in CVR-API's worden `Get*()`-methoden. De bindings voor `CVR.Avatar` werken. Username vereist het recht User-Identity niet meer. |
| Release-WASM.28 | geen | **Eerste WASM CCK met het label Release.** Elke uitzondering wordt verpakt in een `ScriptException` met het bronbestand, het regelnummer, een fragment van de betreffende regel en de aanroepstack per frame. De runtimemodule gaat van 0.0.65 naar 0.0.66. |
| Release-WASM.29 | geen | Afhandeling van uitzonderingen hersteld voor projecten met veel code. De runtimemodule gaat van 0.0.66 naar 0.0.67. |
| Release-WASM.30 | geen | De wiskundige typen van Unity werken weer. De runtimemodule gaat van 0.0.67 naar 0.0.68. |
| Release-WASM.31 | 23402374 | **Eerste wijziging aan de beschikbare bindings sinds .28.** Bindings voor `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` en het attribuut `RequireComponent`. De manier waarop Unity-gebeurtenissen naar eigenschappen op de doel-Behaviour worden omgeleid, is herwerkt. De runtimemodule gaat van 0.0.68 naar 0.0.71. |
| Release-WASM.32 | geen | **De basisversie van de CCK gaat van 4.0.0 naar 4.0.1.** De aangepaste serializer gaat correct om met Unity's fake null en verpakt referenties in een `.Value`-wrapper. Nieuwe generator voor bestandsnamen van previews (`PreviewNumber`). Het label van `CVRLineRendererHelper` in `[AddComponentMenu]` is hersteld. De runtimemodule gaat van 0.0.71 naar 0.0.72. |
| Release-WASM.33 | geen | **Hotfix.** Bij null is `return` in de serializer vervangen door `continue`. Eerder werden lijsten afgekapt bij een null-element, waardoor opslaggegevens ongemerkt beschadigd raakten. De buildprocessor serialiseert elke `WasmBehaviour` vooraf één keer in een dictionary, in plaats van tijdens de verwerking van elk doelobject. Dit geldt alleen in de CCK-editor. De runtimemodule blijft op 0.0.72. |
| Release-WASM.34 | geen | Verwijzingen naar `AnimationCurve` en `Gradient` blijven behouden bij serialisatie van `WasmBehaviour`. De runtimemodule gaat van 0.0.72 naar 0.0.73. |
| Release-WASM.35 | geen | De bestandsnaam vermeldt nu `4.0.1`. De buildprocessor behoudt de oorspronkelijke component tot alle verwijzingen zijn aangepast. De veldindex bij UnityEvent is gecorrigeerd. |
| Release-WASM.36 | geen | **Niet-compatibele wijziging in de broncode.** De leden voor beweging op `LocalPlayer` verhuizen naar de nieuwe API `LocalPlayer.CharacterController` (ongeveer 140 leden). Runtimemodule 0.0.75. |
| Release-WASM.38 | geen | **Niet-compatibele wijziging in de broncode.** `BufferReaderWriter` is gesplitst in `BufferReader` en `BufferWriter` met een nieuwe byte-indeling. Het netwerkbudget is verviervoudigd. Rendercallbacks voor camera's. `GetComponent(string)` is verwijderd. Runtimemodule 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 met `CCK_WASM_` in de bestandsnaam. Bindings voor het TMP-keuzemenu en -invoerveld en voor UGUI `Selectable`, `Slider` en `Toggle`. Oude `LocalPlayer`-hostfuncties verwijderd. `CVRContentPlacard`. Strengere controles voor FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Alleen wijzigingen in de CCK. Wereldbuilds vereisen geen serialisatie met Force Text meer. Belichtingsgegevens kunnen nu ook worden gekopieerd voor binaire scènes. |
| 4.0.2 Preview.3 | 25084587 | **Niet-compatibele wijziging. De code voor de bindings is herschreven.** Aparte wereld- en proplinkers, nieuwe namen voor alle hostfuncties, UTF-8-tekenreeksen, handles met versienummers, een rekenbudget in tijd, beveiligingscontroles en een door CVR gebouwde Wasmtime-binding. Bouw oude uploads opnieuw. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Niet-compatibele wijziging voor props.** `GameObject.AddComponent` is voortaan alleen beschikbaar voor werelden. `RenderParams` is terug, alleen voor werelden. `TriggerScriptEvent` met een objectargument is hersteld. Runtimemodule 0.0.86. |
| 4.0.3-Preview.2-WASM | niet vastgelegd | CCK 4.0.3 zonder wijzigingen aan bindings. Expressiekoppelingen en validatie voor gezichtstracking, controle op Update Mode van de Animator, nieuwe Parameter Stream-typen, strengere afhandeling van WASM-buildfouten en een herschreven FileStorage, alleen in de CCK. De runtimemodule blijft op 0.0.86. |

Alle `Preview.27-WASM.2x`-builds kwamen uit op de Steam-branch `feature_wasm`. Eerdere builds kwamen uit voordat de tests op die branch werden samengebracht. `Release-WASM.28` is de eerste build zonder het voorvoegsel `Preview.N` in de bestandsnaam (`CCK_4.0.0_Release-WASM.28.unitypackage`). Het label Preview verdween terwijl de API's nog in ontwikkeling waren. Vanaf Release-WASM.35 staat er `4.0.1` in de bestandsnaam. De 4.0.2-reeks kreeg het label Preview terug, eerst als `CCK_WASM_4.0.2_Preview.N.unitypackage` en daarna als `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Vanaf Release-WASM.34 hebben de ontwikkelaars geen wijzigingsoverzichten meer geplaatst. De beschrijvingen van die builds zijn volledig gebaseerd op de pakketten. In het archief zit geen pakket voor `Release-WASM.37`.

## Clientbuilds zonder CCK

Deze clientbuilds van `feature_wasm` zijn aangekondigd zonder nieuw CCK-pakket. De kolom CCK vermeldt het pakket dat bij de build hoort.

| Geplaatst | Build-ID | CCK | Wijziging |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Duidelijkere logging bij het instellen van WasmVM. Experimenteel laden van modules uit de cache onder Wine en Proton. Als een WasmBehaviour niet kan worden geïnstantieerd, wordt nu alleen die behaviour uitgeschakeld. De VM blijft draaien. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrays, lijsten, enums en WasmBehaviours worden net als in Unity geserialiseerd. WasmBehaviours moeten nu `partial` zijn en opnieuw worden gecompileerd. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` voegde de lokale speler verkeerd toe. Dit is hersteld. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Elke aanroep van `Object.Instantiate` filtert nu componenten en UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Grote vertraging verholpen bij het verpakken van duizenden componenten in wrappers binnen het scriptcontextsysteem. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | De scope van objecten die je als methodeparameters meegeeft, wordt nu gecontroleerd. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objecten die tijdens het uitvoeren worden gemaakt (via een constructor of `Object.Instantiate`) worden samen met de content vernietigd. Een tweede build die dag regelde dit ook voor `.materials` en `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Rechten voor bindings kunnen per lid worden overschreven. `GetComponent`-bindings zijn hersteld voor eigenaarscontext Any. Alleen-lezen bindings voor `Transform` en `Camera` zijn beschikbaar in scope Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Bijgewerkt naar de nieuwste nightly. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Bijgewerkt naar de nieuwste nightly. De VM vindt ook sneller de index bij een object. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Bijgewerkt naar de nieuwste stabiele build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Bijgewerkt naar de nieuwste stabiele build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Gesynchroniseerd met public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Gebouwd met GS2. Je kunt daardoor niet aansluiten bij spelers op andere branches. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Opnieuw gebouwd met de nieuwste wijzigingen uit develop (GS2). Toont het opstartscherm van Unity. |
| 2026-11-24 | niet vermeld | 4.0.2 Preview.3-Wasm.44 | Gesynchroniseerd met `public-scripting` voor GS2. Bouw content opnieuw als die dateert van vóór de wijziging aan de bindings in 4.0.2. |
| 2026-11-27 | niet vermeld | 4.0.2 Preview.3-Wasm.44 | Gesynchroniseerd met de nieuwste nightly. Tijdelijke WASM-bindings voor Unity 2022 vullen aan wat bij de overstap van de client naar Unity 6 is verwijderd. |

## Opmerkingen

Passages met **Ontwikkelaarsbericht** citeren de aankondigingen uit het besloten testkanaal van CVR zoals ze bij de builds verschenen. De ontwikkelaars houden geen officieel wijzigingsbestand bij voor de WASM CCK. Die berichten zijn de enige doorlopende bron.

De labels **[geverifieerd]**, **[niet aangekondigd]** en **[correctie]** geven aan dat een bevinding voortkomt uit inspectie van de uitgebrachte pakketten en de huidige build van het spel. Bij verschillen is de uitgebrachte build leidend en wordt vermeld wat er afwijkt van het bericht. Sleutels voor Steam-branches zijn bewust weggelaten. Branchnamen (`WASM`, `NAK`, `feature_wasm`) en build-ID's zijn behouden.

## Zie ook

[API-conventies](../api-conventions.md) beschrijft de API zoals die er na alle wijzigingen uitziet. [Architectuur](../architecture.md) laat zien hoe de runtime nu in elkaar zit. Met de [Scriptvalidator](../validator.mdx) kun je code toetsen aan de huidige momentopname van de beschikbare bindings.
