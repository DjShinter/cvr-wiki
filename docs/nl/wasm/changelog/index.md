---
title: Wijzigingsoverzicht van de WASM CCK
description: De volledige geschiedenis van de CVR WASM CCK, van de eerste testpreview tot 4.0.3-Preview.2-WASM, getoetst aan de uitgebrachte pakketten.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Dit overzicht bevat alle builds van de CVR WASM CCK die op de besloten testbranch zijn uitgebracht, van `Preview.N-WASM.M` en `Release-WASM.M` tot de reeksen `4.0.2 Preview.N` en `4.0.3`. De nieuwste build is `4.0.3-Preview.2-WASM`. Lees vóór het bijwerken de beschrijving van 4.0.2 Preview.3, want door de herschreven code voor de bindings werkt eerder gebouwde content vanaf die versie niet meer.

Bij elke build staat het wijzigingsoverzicht dat de ontwikkelaars hebben gepubliceerd, met het Steam-build-ID voor zover dat bekend is. De branchnamen en build-ID's zijn opgenomen. De sleutels voor de Steam-branches zijn weggelaten. De labels **[geverifieerd]** en **[niet aangekondigd]** markeren bevindingen uit de vergelijking van de pakketinhoud met de chatberichten van de ontwikkelaars.

## Versieoverzicht [#versions]

| Pagina | Builds |
| --- | --- |
| [4.0.3-builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (nieuwste build) |
| [4.0.2-builds](./4-0-2.md) | Preview.1 tot en met Preview.3-Wasm.44 |
| [4.0.1-builds](./4-0-1.md) | Release-WASM.35 tot en met Release-WASM.38 |
| [4.0.0-releasebuilds](./4-0-0-release.md) | Release-WASM.28 tot en met Release-WASM.34 |
| [4.0.0-previewbuilds](./4-0-0-preview.md) | Preview.11.WASM.1 tot en met Preview.27-WASM.27 |

## Belangrijkste wijzigingen per build [#at-a-glance]

| Versie | Build-ID | Belangrijkste wijziging |
| --- | --- | --- |
| Preview.11.WASM.1 | geen | In deze eerste build wordt de WASM-module automatisch gedownload. Het attribuut `[ExternallyVisible]` maakt methoden in WASM aanroepbaar. |
| Preview.11-WASM.2 | geen | Lokaal testen en testen in Play Mode zijn hersteld. Een nieuw menu-item maakt een WasmBehaviour aan. |
| Preview.11-WASM.3 | geen | Methodeaanroepen werken nu zowel van interactables naar WASM als in de omgekeerde richting. |
| Preview.11-WASM.4 | 20022802 | De wijzigingen uit develop zijn overgenomen en de initialisatie van `WasmScriptingBridge` is hersteld. |
| Preview.11-WASM.5 | 20023329 | De gebeurtenissen `OnBecameVisible/Invisible` zijn aangesloten en LocalPlayer krijgt de methoden `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | geen | Bij een wereldbuild raken de lightmapgegevens niet meer beschadigd. Een projectdescriptor is toegevoegd, mogelijk met ondersteuning voor Linux. |
| Preview.12-WASM.8 | geen | Het pakket bevat de component `CCKWasmProjectDescriptor` en biedt een instelling voor uitgebreidere logmeldingen bij WASM-builds. |
| Preview.12-WASM.9 | geen | De bindings zijn opnieuw gegenereerd. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer krijgt eigenschappen met `Get/Set` en de brongenerator bevat enkele correcties. |
| Preview.12-WASM.12 | geen | Gebeurtenissen voor portals en bindings voor `CustomRenderTexture`, `Texture2DArray` en `Texture3D` zijn beschikbaar. De initialisatie van WasmBehaviour werkt zonder reflectie. |
| Preview.12-WASM.13 | 20599241 | De serialisatie van `List<Object>` en `List<WasmBehaviour>` werkt weer. |
| Preview.12-WASM.14 | 20599241 | **Nieuw rechtenmodel.** De VM ontvangt nu uitzonderingen uit bindings. Ook structs kunnen worden geserialiseerd. |
| Preview.12-WASM.15 | geen | Editorattributen komen alleen in de WASM-module terecht als het preprocessorsymbool `UNITY_EDITOR_ATTRIBUTES` is ingesteld. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` biedt `Instantiate`, `AddComponent` en `GetComponent`. De API voor CVR-invoer is beschikbaar en FileStorage maakt de opslagmap aan. |
| Preview.13-WASM.17 | 20940079 | Problemen met VR-invoer en een null-pointer voor een bestand in FileStorage zijn verholpen. |
| Preview.13-WASM.18 | 21097861 | Er zijn bindings voor `GraphicsBuffer`, `GeometryUtility` en `CVRCamera`, en preprocessorsymbolen voor de contentcontext van scripts. |
| Preview.13-WASM.18.1 | geen | De Newtonsoft.Json-assemblies veroorzaken geen conflict meer. |
| Preview.16-WASM.18.1 | geen | Uploaden is hersteld voor Unity 2022-versies. |
| Preview.16-WASM.19 | geen | Deze build voegt `Unity.Mathematics` toe en kan typen met meerdere partial-declaraties serialiseren. WasmBehaviours functioneren zonder reflectie. |
| Preview.16-WASM.20 | geen | Overerving van WasmBehaviour wordt over meerdere niveaus ondersteund, en problemen met `Object.Instantiate` zonder reflectie zijn verholpen. |
| Preview.16-WASM.20.1 | geen | De spelgebeurtenissen werken weer. |
| Preview.16-WASM.20.2 | geen | Alle gebeurtenissen voor WasmBehaviour werken weer. |
| Preview.16-WASM.21 | geen | De serialisatie is herzien en er is een testframework toegevoegd. Ook UnityEvents op WasmBehaviours kunnen worden geserialiseerd. |
| Preview.22-WASM.22 | 22346714 | **API voor `WorldPermissions`.** Voor Username en UserId is het recht User-Identity vereist. De handlemanager is herzien en epochonderbreking vervangt fuel. |
| Preview.27-WASM.23 | 22724834 | Props krijgen API's om botsingslagen uit te sluiten. |
| Preview.27-WASM.24 | 22727107 | Met de `WasmUtils`-API is de context op te vragen. Unity schrijft uitzonderingen uit bindings naar het logbestand. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer krijgt `IgnoreCollision`, `SetHeadHiddenCamera` en `Respawn`. De WorldSettings-API is beschikbaar en ongebruikte stubs voor FileStorage-rechten vervallen. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer biedt nu `SetPositionAndRotation` en `SignalDiscontinuity`. Networking krijgt methoden voor de servertijd. |
| Preview.27-WASM.27 | 22810120 | **Niet-compatibele wijziging.** In de CVR-API's maken eigenschappen plaats voor `Get*()`-methoden. De bindings voor `CVR.Avatar` zijn actief en Username is voortaan beschikbaar zonder het recht User-Identity. |
| Release-WASM.28 | geen | **Eerste WASM CCK met het label Release.** Elke uitzondering wordt verpakt in een `ScriptException` met het bronbestand, het regelnummer, een fragment van de betreffende regel en de aanroepstack per frame. De runtimemodule gaat van versie 0.0.65 naar 0.0.66. |
| Release-WASM.29 | geen | Ook bij projecten met veel code werkt de afhandeling van uitzonderingen weer. De runtimemodule gaat van versie 0.0.66 naar 0.0.67. |
| Release-WASM.30 | geen | Het probleem met de wiskundige typen van Unity is verholpen. De runtimemodule gaat van versie 0.0.67 naar 0.0.68. |
| Release-WASM.31 | 23402374 | **Eerste wijziging aan de beschikbare API sinds .28.** Er zijn bindings voor `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` en het attribuut `RequireComponent`. De omleiding van UnityEvents naar eigenschappen van de Behaviour waarop de aanroep is gericht, is herzien. De runtimemodule gaat van versie 0.0.68 naar 0.0.71. |
| Release-WASM.32 | geen | **Nieuwe CCK-basisversie 4.0.1, voorheen 4.0.0.** De herziene serializer verwerkt Unity's fake null correct en verpakt referenties in een `.Value`-wrapper. Een nieuwe generator bepaalt de bestandsnamen van previews (`PreviewNumber`). Het label voor `CVRLineRendererHelper` in `[AddComponentMenu]` is gecorrigeerd. De runtimemodule gaat van versie 0.0.71 naar 0.0.72. |
| Release-WASM.33 | geen | **Hotfix.** De serializer vervangt `return` bij null door `continue`. Daardoor worden lijsten niet meer afgekapt bij een null-element, wat eerder ongemerkt opgeslagen gegevens kon beschadigen. De buildprocessor serialiseert elke `WasmBehaviour` vooraf één keer in een dictionary, zodat die bewerking niet voor elk doelobject hoeft te worden herhaald. De wijziging geldt alleen voor de CCK-editor. De runtimemodule blijft op versie 0.0.72. |
| Release-WASM.34 | geen | Verwijzingen naar `AnimationCurve` en `Gradient` blijven voortaan behouden wanneer `WasmBehaviour` wordt geserialiseerd. De runtimemodule gaat van versie 0.0.72 naar 0.0.73. |
| Release-WASM.35 | geen | In de bestandsnaam staat voortaan `4.0.1`. De buildprocessor bewaart de oorspronkelijke component tot alle verwijzingen zijn omgezet. De veldindex voor UnityEvents is gecorrigeerd. |
| Release-WASM.36 | geen | **Niet-compatibele wijziging voor bestaande broncode.** De API-elementen voor beweging verhuizen van `LocalPlayer` naar de nieuwe API `LocalPlayer.CharacterController`, die ongeveer 140 API-elementen omvat. De runtimemodule krijgt versie 0.0.75. |
| Release-WASM.38 | geen | **Niet-compatibele wijziging voor bestaande broncode.** `BufferReaderWriter` maakt plaats voor `BufferReader` en `BufferWriter`, met een nieuwe byte-indeling. Het netwerkbudget is vier keer zo groot en camera's krijgen rendercallbacks. De methode `GetComponent(string)` vervalt. De runtimemodule krijgt versie 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | De bestandsnaam voor CCK 4.0.2 begint met `CCK_WASM_`. Er zijn nieuwe bindings voor het TMP-keuzemenu en -invoerveld en voor UGUI `Selectable`, `Slider` en `Toggle`. De oude hostfuncties van `LocalPlayer` vervallen. De CCK krijgt `CVRContentPlacard` en FileStorage krijgt strengere controles. |
| 4.0.2 Preview.2 | 25082814 | De wijzigingen zitten uitsluitend in de CCK. Serialisatie met Force Text is niet meer vereist voor wereldbuilds, en ook bij binaire scènes zijn de belichtingsgegevens te kopiëren. |
| 4.0.2 Preview.3 | 25084587 | **Niet-compatibele wijziging door herschreven code voor de bindings.** De build introduceert aparte wereld- en proplinkers, nieuwe namen voor alle hostfuncties, tekenreeksen in UTF-8, handles met versienummers, een budget voor rekentijd, beveiligingsklassen en een door CVR gebouwde binding voor Wasmtime. Bouw eerder geüploade content opnieuw. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Niet-compatibele wijziging voor props.** `GameObject.AddComponent` is voortaan alleen beschikbaar voor werelden. Ook `RenderParams` is daar weer beschikbaar. Aanroepen van `TriggerScriptEvent` met een objectargument zijn hersteld. De runtimemodule krijgt versie 0.0.86. |
| 4.0.3-Preview.2-WASM | niet vastgelegd | De bindings van CCK 4.0.3 blijven gelijk. De CCK krijgt expressiekoppelingen en validatie voor gezichtstracking, een controle op Update Mode van de Animator, nieuwe typen voor Parameter Stream en een strengere afhandeling van WASM-buildfouten. De herschreven FileStorage zit alleen in de CCK. De versie van de runtimemodule blijft 0.0.86. |

Alle `Preview.27-WASM.2x`-builds verschenen op de Steam-branch `feature_wasm`. De eerdere builds dateren van vóór de bundeling van de tests op die branch. Bij `Release-WASM.28` verdween voor het eerst het voorvoegsel `Preview.N` uit de bestandsnaam (`CCK_4.0.0_Release-WASM.28.unitypackage`), terwijl de onderliggende API's nog in ontwikkeling waren. Vanaf Release-WASM.35 vermeldt de bestandsnaam `4.0.1`. Voor de 4.0.2-reeks keerde het label Preview terug, eerst in `CCK_WASM_4.0.2_Preview.N.unitypackage` en later in `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Omdat de ontwikkelaars vanaf Release-WASM.34 geen wijzigingsoverzichten meer plaatsten, zijn de beschrijvingen van die builds volledig op de pakketinhoud gebaseerd. Het pakket voor `Release-WASM.37` ontbreekt in het archief.

## Clientbuilds zonder nieuw CCK-pakket [#client-builds-without-a-cck]

De aankondigingen van deze clientbuilds op `feature_wasm` gingen niet vergezeld van een nieuw CCK-pakket. In de kolom CCK staat welk pakket bij elke build hoort.

| Aankondiging | Build-ID | CCK | Wijziging |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | De initialisatie van WasmVM levert duidelijkere logmeldingen op. Onder Wine en Proton kunnen modules bij wijze van proef uit de cache worden geladen. Mislukt het aanmaken van een WasmBehaviour, dan wordt alleen die WasmBehaviour uitgeschakeld en blijft de VM draaien. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | De serialisatie van arrays, lijsten, enums en WasmBehaviours werkt zoals in Unity. Declareer WasmBehaviours voortaan als `partial` en compileer ze opnieuw. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` voegt de lokale speler nu correct toe aan de lijst. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | De filtering van componenten en UnityEvents vindt voortaan plaats bij elke aanroep van `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Een grote vertraging bij het aanmaken van wrappers voor duizenden componenten binnen het scriptcontextsysteem is verholpen. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | De client controleert voortaan of objecten die als argument aan methoden worden doorgegeven, binnen de vereiste scope vallen. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objecten die tijdens het uitvoeren via een constructor of `Object.Instantiate` zijn aangemaakt, worden samen met de content vernietigd. In een tweede build op dezelfde dag geldt dit ook voor `.materials` en `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | De rechten voor bindings zijn per API-element te overschrijven. De bindings voor `GetComponent` werken weer met eigenaarscontext Any. De alleen-lezen bindings voor `Transform` en `Camera` zijn nu ook beschikbaar met scope Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | De build is afgestemd op de nieuwste nightly. |
| 2026-05-25 | 23391138 | Release-WASM.30 | De build is afgestemd op de nieuwste nightly en de VM kan de index van een object sneller opzoeken. |
| 2026-06-19 | 23814647 | Release-WASM.34 | De build is afgestemd op de nieuwste stabiele versie. |
| 2026-06-30 | 23975742 | Release-WASM.34 | De build is afgestemd op de nieuwste stabiele versie. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | De build is gesynchroniseerd met public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Doordat deze build met GS2 is gebouwd, kunnen spelers op deze branch niet aansluiten bij spelers op een andere branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | De client is opnieuw gebouwd met de nieuwste wijzigingen uit develop (GS2) en toont het opstartscherm van Unity. |
| 2026-11-24 | niet vermeld | 4.0.2 Preview.3-Wasm.44 | De build is voor GS2 gesynchroniseerd met `public-scripting`. Bouw content opnieuw als die is gebouwd voordat de code voor de bindings in 4.0.2 werd herschreven. |
| 2026-11-27 | niet vermeld | 4.0.2 Preview.3-Wasm.44 | De build is gesynchroniseerd met de nieuwste nightly. Tijdelijke WASM-bindings voor Unity 2022 vervangen wat bij de overstap van de client naar Unity 6 is verwijderd. |

## Verantwoording [#notes]

Onder **Ontwikkelaarsbericht** staan citaten uit de aankondigingen in het besloten testkanaal van CVR, zoals die bij het uitbrengen van de builds zijn verschenen. Er is geen officieel wijzigingsbestand voor de WASM CCK, waardoor deze berichten de enige doorlopende bron zijn.

De labels **[geverifieerd]**, **[niet aangekondigd]** en **[correctie]** markeren bevindingen uit inspectie van de uitgebrachte pakketten en de huidige spelbuild. Ze komen uit de builds zelf. Als die afwijken van een aankondiging, is de uitgebrachte build leidend en wordt het verschil vermeld. De sleutels voor Steam-branches zijn bewust weggelaten. De branchnamen (`WASM`, `NAK`, `feature_wasm`) en build-ID's zijn opgenomen.

## Verwante onderwerpen [#related]

De pagina [API-conventies](../api-conventions.md) beschrijft de API zoals die er na de herzieningen uitziet. Bij [Architectuur](../architecture.md) staat hoe de huidige runtime werkt, en de interactieve [Scriptvalidator](../validator.mdx) toetst code aan de huidige momentopname van de beschikbare bindings.
