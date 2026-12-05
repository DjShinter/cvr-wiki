---
title: Ändringslogg för WASM CCK
description: Historiken för CVR:s WASM CCK från första testbygget till 4.0.3-Preview.2-WASM, kontrollerad mot de utgivna paketen.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Här finns alla byggen av CVR:s WASM CCK som släpptes på den slutna testgrenen, från `Preview.N-WASM.M` och `Release-WASM.M` till byggena i serien `4.0.2 Preview.N` och `4.0.3` (senast `4.0.3-Preview.2-WASM`). I 4.0.2 Preview.3 gjordes bindningskoden om så att tidigare byggt innehåll slutar fungera. Läs posten om det bygget innan du uppgraderar.

Varje post återger ändringsloggen som utvecklarna publicerade och anger bygg-ID:t från Steam där det finns. Nycklarna till Steam-grenarna är utelämnade. Grennamnen och bygg-ID:n finns kvar. Poster märkta **[Verifierat]** eller **[Nämndes inte i inlägget]** bygger på en jämförelse mellan paketinnehållet och utvecklarnas chattinlägg.

## Versioner

| Sida | Omfattning |
| --- | --- |
| [Byggen av 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (senaste) |
| [Byggen av 4.0.2](./4-0-2.md) | Preview.1 till Preview.3-Wasm.44 |
| [Byggen av 4.0.1](./4-0-1.md) | Release-WASM.35 till Release-WASM.38 |
| [Utgåvebyggen av 4.0.0](./4-0-0-release.md) | Release-WASM.28 till Release-WASM.34 |
| [Förhandsbyggen av 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 till Preview.27-WASM.27 |

## Ändringar i korthet

| Version | Bygg-ID | Viktigaste ändring |
| --- | --- | --- |
| Preview.11.WASM.1 | saknas | Första bygget. WASM-modulen hämtas automatiskt och WASM-metoder kan anropas via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | saknas | Rättningar för lokala tester och tester i Play Mode. Nytt menyval för att skapa WasmBehaviour. |
| Preview.11-WASM.3 | saknas | Metodanrop mellan Interactable och WASM fungerar i båda riktningarna. |
| Preview.11-WASM.4 | 20022802 | Ändringar från develop togs in och initieringen av `WasmScriptingBridge` rättades. |
| Preview.11-WASM.5 | 20023329 | Händelserna `OnBecameVisible/Invisible` kopplades in. LocalPlayer fick `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | saknas | Världsbyggen förstör inte längre ljuskartedata. Projektbeskrivare tillkom, liksom möjligt stöd för Linux. |
| Preview.12-WASM.8 | saknas | Komponenten `CCKWasmProjectDescriptor` ingår. Ett reglage ger utförligare loggning av WASM-byggen. |
| Preview.12-WASM.9 | saknas | Bindningsfilerna genererades på nytt. |
| Preview.12-WASM.10 | (NAK 20249206) | `Get/Set`-egenskaper i LocalPlayer och rättningar i kodgeneratorn. |
| Preview.12-WASM.12 | saknas | Portalhändelser och bindningar för `CustomRenderTexture`, `Texture2DArray` och `Texture3D`. WasmBehaviour initieras utan reflektion. |
| Preview.12-WASM.13 | 20599241 | Serialiseringen av `List<Object>` och `List<WasmBehaviour>` rättades. |
| Preview.12-WASM.14 | 20599241 | **Behörighetssystemet infördes.** Undantag från bindningar skickas vidare till den virtuella maskinen. Strukturer kan serialiseras. |
| Preview.12-WASM.15 | saknas | Redigerarattribut utelämnas ur WASM-modulen om preprocessorsymbolen `UNITY_EDITOR_ATTRIBUTES` saknas. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` kan användas med `Instantiate`, `AddComponent` och `GetComponent`. API för CVR:s insignaler. FileStorage skapar lagringsmappen. |
| Preview.13-WASM.17 | 20940079 | Rättningar för VR-insignaler och nullptr-fil i FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindningar för `GraphicsBuffer`, `GeometryUtility` och `CVRCamera`. Preprocessorsymboler för innehållskontext. |
| Preview.13-WASM.18.1 | saknas | En konflikt med assemblyn Newtonsoft.Json rättades. |
| Preview.16-WASM.18.1 | saknas | Uppladdning i Unity 2022 rättades. |
| Preview.16-WASM.19 | saknas | `Unity.Mathematics` tillkom. Serialiserbara typer kan delas upp i flera partial-deklarationer. Skriptkomponenter fungerar utan reflektion. |
| Preview.16-WASM.20 | saknas | Stöd för arvskedjor till WasmBehaviour och rättningar för `Object.Instantiate` utan reflektion. |
| Preview.16-WASM.20.1 | saknas | Spelhändelser rättades. |
| Preview.16-WASM.20.2 | saknas | Alla WasmBehaviour-händelser rättades. |
| Preview.16-WASM.21 | saknas | Omskriven serialisering och nytt testramverk. UnityEvents på WasmBehaviour-komponenter kan serialiseras. |
| Preview.22-WASM.22 | 22346714 | **API för `WorldPermissions`.** Username och UserId kräver behörighet för användaridentitet. Hanteringen av handtag gjordes om. Bränsleräkning ersattes av epokavbrott. |
| Preview.27-WASM.23 | 22724834 | API:er för att undanta kollisionslager på props. |
| Preview.27-WASM.24 | 22727107 | API:t `WasmUtils` för uppslag av kontext. Undantag från bindningar loggas på Unity-sidan. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer fick `IgnoreCollision`, `SetHeadHiddenCamera` och `Respawn`. API för WorldSettings. Oanvända behörighetsstubbar för FileStorage togs bort. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer fick `SetPositionAndRotation` och `SignalDiscontinuity`. Networking fick metoder för servertid. |
| Preview.27-WASM.27 | 22810120 | **Inkompatibel ändring.** Egenskaper i CVR:s API:er blev `Get*()`-metoder. Bindningar för `CVR.Avatar` aktiverades. Username kräver inte längre behörighet för användaridentitet. |
| Release-WASM.28 | saknas | **Första WASM CCK märkt Release.** Alla undantag omsluts av `ScriptException` med namn på källfilen, radnummer, ett utdrag som visar raden med felet och varje anropsram i stacken. Körmiljömodulen gick från 0.0.65 till 0.0.66. |
| Release-WASM.29 | saknas | Undantagshanteringen rättades för projekt med mycket kod. Körmiljömodulen gick från 0.0.66 till 0.0.67. |
| Release-WASM.30 | saknas | Unitys matematiktyper rättades. Körmiljömodulen gick från 0.0.67 till 0.0.68. |
| Release-WASM.31 | 23402374 | **Första ändringen av tillgängliga bindningar sedan .28.** Bindningar för `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` och attributet `RequireComponent`. Omkoppling av Unity-händelser för egenskaper på målkomponenten Behaviour gjordes om. Körmiljömodulen gick från 0.0.68 till 0.0.71. |
| Release-WASM.32 | saknas | **CCK:s basversion gick från 4.0.0 till 4.0.1.** Serialiseraren gjordes om och hanterar nu Unitys skenbara nullvärden korrekt. Referenser får ett `.Value`-omslag. Ny generering av filnamn för förhandsbyggen (`PreviewNumber`). Etiketten i `CVRLineRendererHelper`s `[AddComponentMenu]` rättades. Körmiljömodulen gick från 0.0.71 till 0.0.72. |
| Release-WASM.33 | saknas | **Snabbrättning.** Serialiseraren bytte `return` mot `continue` vid nullvärden. Tidigare kapades listor vid det första nullvärdet, så sparade data kunde skadas utan att ett fel visades. Byggprocessorn serialiserar varje `WasmBehaviour` i förväg en gång i en uppslagstabell. Tidigare gjorde den det på plats för varje målobjekt. Ändringen gäller bara CCK i redigeraren. Körmiljömodulen ligger kvar på 0.0.72. |
| Release-WASM.34 | saknas | Referenser till `AnimationCurve` och `Gradient` bevaras när `WasmBehaviour` serialiseras. Körmiljömodulen gick från 0.0.72 till 0.0.73. |
| Release-WASM.35 | saknas | Filnamnet får `4.0.1`. Byggprocessorn behåller den ursprungliga komponenten tills referenserna har kopplats om. Fältindexet för UnityEvent rättades. |
| Release-WASM.36 | saknas | **Inkompatibel ändring i källkoden.** Medlemmar i `LocalPlayer` som styr rörelse flyttas till det nya API:t `LocalPlayer.CharacterController` (omkring 140 medlemmar). Körmiljömodulen är 0.0.75. |
| Release-WASM.38 | saknas | **Inkompatibel ändring i källkoden.** `BufferReaderWriter` delas upp i `BufferReader` och `BufferWriter` med ett nytt överföringsformat. Nätverksbudgeten fyrdubblades. Återanrop vid kamerarendering. `GetComponent(string)` togs bort. Körmiljömodulen är 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med `CCK_WASM_` i filnamnet. Bindningar för rullgardinsmenyn och inmatningsfältet i TMP samt `Selectable`, `Slider` och `Toggle` i UGUI. Gamla värdfunktioner för `LocalPlayer` togs bort. `CVRContentPlacard` tillkom. Säkrare fillagring. |
| 4.0.2 Preview.2 | 25082814 | Ändringar enbart i CCK. Världsbyggen kräver inte längre serialiseringsläget Force Text. Belysningsdata kan också kopieras i binära scener. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatibel ändring. Bindningskoden gjordes om.** Separata länkare för världar och props, nya namn på alla värdfunktioner, UTF-8-strängar, versionsmärkta handtag, beräkningsbudget, skyddskontroller och CVR:s egen Wasmtime-bindning. Tidigare uppladdat innehåll måste byggas om. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatibel ändring för props.** `GameObject.AddComponent` fungerar bara i världar. `RenderParams` är tillbaka, enbart för världar. `TriggerScriptEvent` med objektargument rättades. Körmiljömodulen är 0.0.86. |
| 4.0.3-Preview.2-WASM | ej dokumenterat | CCK 4.0.3 med samma bindningar som tidigare. Uttrycksposter och validering för ansiktsspårning, kontroll av Animator Update Mode, nya Parameter Stream-typer, striktare hantering av WASM-byggfel och omskriven fillagring enbart i CCK. Körmiljömodulen ligger kvar på 0.0.86. |

Alla `Preview.27-WASM.2x`-byggen släpptes på Steam-grenen `feature_wasm`. De tidigare byggena kom innan testerna samlades på den grenen. `Release-WASM.28` är det första bygget utan prefixet `Preview.N` i filnamnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Det började alltså kallas utgåva medan API:erna fortfarande höll på att utformas. Från Release-WASM.35 står det `4.0.1` i filnamnet. Serien 4.0.2 återgick till förhandsbeteckningen, först som `CCK_WASM_4.0.2_Preview.N.unitypackage` och sedan som `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Från och med Release-WASM.34 publicerades inga ändringsloggar av utvecklarna, så de posterna bygger helt på paketinnehållet. Arkivet innehåller inget paket för `Release-WASM.37`.

## Klientbyggen utan nytt CCK

De här klientbyggena på `feature_wasm` presenterades utan något nytt CCK-paket. I kolumnen CCK står vilket paket varje bygge var tänkt att användas med.

| Publicerat | Bygg-ID | CCK | Ändring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Tydligare loggning vid initiering av WasmVM. Experimentell laddning av moduler från cache i Wine och Proton. Om en WasmBehaviour-komponent inte kan instansieras inaktiveras nu bara den komponenten. Resten av den virtuella maskinen fortsätter köra. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrayer, listor, uppräkningstyper och WasmBehaviour-komponenter serialiseras som i Unity. WasmBehaviour-komponenter måste nu vara `partial` och kompileras om. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` lägger nu till den lokala spelaren korrekt. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Varje anrop till `Object.Instantiate` filtrerar nu komponenter och UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rättade en kraftig prestandaförsämring när tusentals komponenter omslöts för att omfattas av skriptkontexten. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objekt som skickas som metodparametrar kontrolleras nu mot rätt åtkomstomfång. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekt som skapas vid körtid (med en konstruktor eller `Object.Instantiate`) förstörs tillsammans med innehållet. I ett andra bygge samma dag började det också gälla `.materials` och `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Behörigheter för bindningar kan åsidosättas per medlem. Bindningarna för `GetComponent` rättades i ägarkontexten Any. Skrivskyddade bindningar för `Transform` och `Camera` öppnades för åtkomstomfånget Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Uppdaterades till det senaste nattbygget. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Uppdaterades till det senaste nattbygget och fick snabbare uppslag från objekt till index i den virtuella maskinen. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Uppdaterades till det senaste stabila bygget. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Uppdaterades till det senaste stabila bygget. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkroniserades med public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Byggdes med GS2, så du kan inte ansluta till spelare på andra grenar. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Byggdes om med de senaste ändringarna från develop (GS2). Visar Unitys startbild. |
| 2026-11-24 | ej angivet | 4.0.2 Preview.3-Wasm.44 | Synkroniserades med `public-scripting` för GS2. Innehåll som byggdes före ändringen av bindningskoden i 4.0.2 måste byggas om. |
| 2026-11-27 | ej angivet | 4.0.2 Preview.3-Wasm.44 | Synkroniserades med det senaste nattbygget. Tillfälliga WASM-bindningar från Unity 2022 för funktioner som försvann när klienten uppgraderades till Unity 6. |

## Om källorna

Avsnitten märkta **Utvecklarnas inlägg** återger utvecklarnas meddelanden från CVR:s slutna testkanal, så som de publicerades för respektive bygge. Det finns ingen officiell ändringslogg för WASM CCK i en separat fil. Inläggen är den enda sammanhängande historiken.

Taggarna **[Verifierat]**, **[Nämndes inte i inlägget]** och **[Rättelse]** markerar iakttagelser från granskningen av de utgivna byggena och det aktuella spelbygget. Om inlägget skiljer sig från vad bygget faktiskt innehåller anges skillnaden och uppgifterna från bygget gäller. Nycklarna till Steam-grenarna är utelämnade. Grennamnen (`WASM`, `NAK`, `feature_wasm`) och bygg-ID:n finns kvar.

## Läs också

[API-konventioner](../api-conventions.md) beskriver hur API:t fungerar efter ändringarna. [Arkitektur](../architecture.md) visar hur körmiljön ser ut idag. I [Skriptvalideraren](../validator.mdx) kan du kontrollera skript mot ögonblicksbilden av de aktuella bindningarna.
