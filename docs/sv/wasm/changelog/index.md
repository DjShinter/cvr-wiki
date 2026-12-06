---
title: Ändringslogg för WASM CCK
description: Historik över CVR:s WASM CCK från den första förhandsbuilden för testning till 4.0.3-Preview.2-WASM, kontrollerad mot de publicerade paketen.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Ändringsloggen omfattar alla builds av CVR:s WASM CCK som släpptes på grenen för slutna tester, från `Preview.N-WASM.M` och `Release-WASM.M` via `4.0.2 Preview.N` till `4.0.3`, där den senaste builden är `4.0.3-Preview.2-WASM`. Inför en uppgradering är posten om 4.0.2 Preview.3 viktig, eftersom den omskrivna bindningskoden gör att tidigare byggt innehåll slutar fungera.

Posterna återger utvecklarnas ändringsloggar och anger Steam-build-ID när det finns. Grennamn och build-ID:n anges, medan nycklarna till Steam-grenarna utelämnas. Beteckningarna **[Verifierat]** och **[Nämndes inte i inlägget]** markerar iakttagelser från jämförelsen mellan paketinnehållet och utvecklarnas chattinlägg.

## Versioner [#versions]

| Sida | Ingående versioner |
| --- | --- |
| [Builds av CCK 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (senaste builden) |
| [Builds av CCK 4.0.2](./4-0-2.md) | Preview.1 till Preview.3-Wasm.44 |
| [Builds av CCK 4.0.1](./4-0-1.md) | Release-WASM.35 till Release-WASM.38 |
| [Builds i Release-serien för CCK 4.0.0](./4-0-0-release.md) | Release-WASM.28 till Release-WASM.34 |
| [Förhandsbuilds av CCK 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 till Preview.27-WASM.27 |

## Viktigaste ändringar per version [#at-a-glance]

| Version | Build-ID | Viktigaste ändring |
| --- | --- | --- |
| Preview.11.WASM.1 | saknas | I den första builden hämtas WASM-modulen automatiskt, och metoder i modulen kan anropas via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | saknas | Lokala tester och tester i Play Mode rättades, och ett menyalternativ för att skapa WasmBehaviour lades till. |
| Preview.11-WASM.3 | saknas | Interactable och WASM kan nu anropa varandras metoder. |
| Preview.11-WASM.4 | 20022802 | Ändringarna från develop togs in samtidigt som initieringen av `WasmScriptingBridge` rättades. |
| Preview.11-WASM.5 | 20023329 | Händelserna `OnBecameVisible/Invisible` kopplades in, och LocalPlayer fick `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | saknas | Felet som förstörde ljuskartedata vid världsbyggen rättades. En projektbeskrivare lades till, liksom möjligt stöd för Linux. |
| Preview.12-WASM.8 | saknas | Komponenten `CCKWasmProjectDescriptor` ingår nu, tillsammans med ett alternativ för utförligare loggning när WASM-moduler byggs. |
| Preview.12-WASM.9 | saknas | Nya bindningsfiler genererades. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer fick `Get/Set`-egenskaper och fel i kodgeneratorn rättades. |
| Preview.12-WASM.12 | saknas | Portalhändelser tillkom tillsammans med bindningar för `CustomRenderTexture`, `Texture2DArray` och `Texture3D`. Initiering av WasmBehaviour sker nu utan reflektion. |
| Preview.12-WASM.13 | 20599241 | Fel vid serialisering av `List<Object>` och `List<WasmBehaviour>` rättades. |
| Preview.12-WASM.14 | 20599241 | **Nytt behörighetssystem.** Undantag från bindningar skickas vidare till den virtuella maskinen, och strukturer går att serialisera. |
| Preview.12-WASM.15 | saknas | Redigerarattribut följer bara med i WASM-modulen om preprocessorsymbolen `UNITY_EDITOR_ATTRIBUTES` är definierad. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` stöds nu av `Instantiate`, `AddComponent` och `GetComponent`. CVR fick ett API för insignaler och FileStorage skapar nu sin lagringsmapp. |
| Preview.13-WASM.17 | 20940079 | VR-insignalerna rättades, liksom felet som gjorde att FileStorage returnerade en fil med en nullpekare. |
| Preview.13-WASM.18 | 21097861 | Bindningar för `GraphicsBuffer`, `GeometryUtility` och `CVRCamera` samt preprocessorsymboler för skriptens innehållskontext. |
| Preview.13-WASM.18.1 | saknas | En konflikt mellan olika assemblyn för Newtonsoft.Json rättades. |
| Preview.16-WASM.18.1 | saknas | Felet vid uppladdning från versioner av Unity 2022 rättades. |
| Preview.16-WASM.19 | saknas | `Unity.Mathematics` lades till, och serialiserbara typer kan nu delas upp i flera partial-deklarationer. Skriptkomponenter fungerar utan reflektion. |
| Preview.16-WASM.20 | saknas | Stöd för arvskedjor som går tillbaka till WasmBehaviour. Anrop till `Object.Instantiate` fungerar nu korrekt utan reflektion. |
| Preview.16-WASM.20.1 | saknas | Fel i hanteringen av spelhändelser rättades. |
| Preview.16-WASM.20.2 | saknas | Hanteringen av samtliga WasmBehaviour-händelser rättades. |
| Preview.16-WASM.21 | saknas | Serialiseringen arbetades om och ett testramverk lades till. Unity-händelser på WasmBehaviour-komponenter går nu att serialisera. |
| Preview.22-WASM.22 | 22346714 | **API för `WorldPermissions`.** Åtkomst till Username och UserId kräver behörighet för användaridentitet. Hanteringen av handtag gjordes om, och epokavbrott ersatte bränsleräkningen. |
| Preview.27-WASM.23 | 22724834 | Nya API:er för undantag från kollisioner med valda lager på props. |
| Preview.27-WASM.24 | 22727107 | Det nya API:t `WasmUtils` kan slå upp kontext, och undantag från bindningar loggas nu på Unity-sidan. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer fick `IgnoreCollision`, `SetHeadHiddenCamera` och `Respawn`, samtidigt som WorldSettings fick ett API. Oanvända behörighetsstubbar i FileStorage togs bort. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer fick `SetPositionAndRotation` och `SignalDiscontinuity`, och Networking fick metoder för servertid. |
| Preview.27-WASM.27 | 22810120 | **Inkompatibel ändring.** Egenskaper i CVR:s API:er ersattes av `Get*()`-metoder. Bindningarna för `CVR.Avatar` aktiverades, och Username kan nu läsas utan behörighet för användaridentitet. |
| Release-WASM.28 | saknas | **Första WASM CCK med beteckningen Release.** Alla undantag omsluts av `ScriptException`, som anger källfil och radnummer, visar raden där felet uppstod och redovisar varje ram i anropsstacken. Körmiljömodulen uppdaterades från 0.0.65 till 0.0.66. |
| Release-WASM.29 | saknas | Undantagshanteringen fungerar nu även i projekt med mycket kod. Körmiljömodulen uppdaterades från 0.0.66 till 0.0.67. |
| Release-WASM.30 | saknas | Fel i Unitys matematiktyper rättades, och körmiljömodulen uppdaterades från 0.0.67 till 0.0.68. |
| Release-WASM.31 | 23402374 | **Första ändringen i utbudet av bindningar sedan .28.** Bindningar tillkom för `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` och attributet `RequireComponent`. Sättet att koppla om Unity-händelser för egenskaper på målkomponenten Behaviour gjordes om. Körmiljömodulen uppdaterades från 0.0.68 till 0.0.71. |
| Release-WASM.32 | saknas | **Ny basversion för CCK, från 4.0.0 till 4.0.1.** Den omskrivna serialiseraren hanterar Unitys skenbara nullvärden korrekt och lägger referenser i ett omslag med `.Value`. Ett nytt sätt att generera filnamn för förhandsbuilds använder `PreviewNumber`. Etiketten för `CVRLineRendererHelper` rättades i `[AddComponentMenu]`. Körmiljömodulen uppdaterades från 0.0.71 till 0.0.72. |
| Release-WASM.33 | saknas | **Snabbrättning.** Vid nullvärden har serialiserarens `return` ersatts av `continue`, eftersom listor tidigare kapades vid första nullvärdet och sparade data kunde skadas utan något felmeddelande. Byggprocessorn serialiserar varje `WasmBehaviour` en gång i förväg och sparar resultatet i en uppslagstabell. Tidigare gjordes det för varje målobjekt. Ändringen gäller bara CCK i redigeraren, och körmiljömodulen ligger kvar på 0.0.72. |
| Release-WASM.34 | saknas | Referenser till `AnimationCurve` och `Gradient` följer nu med när `WasmBehaviour` serialiseras. Körmiljömodulen uppdaterades från 0.0.72 till 0.0.73. |
| Release-WASM.35 | saknas | Filnamnet anger nu `4.0.1`. Byggprocessorn låter originalkomponenten ligga kvar medan referenserna kopplas om. Fältindexet för Unity-händelser rättades. |
| Release-WASM.36 | saknas | **Inkompatibel ändring i källkoden.** Funktionerna i `LocalPlayer` som styr spelarens rörelser flyttades till det nya API:t `LocalPlayer.CharacterController`, sammanlagt omkring 140 medlemmar. Körmiljömodulen är 0.0.75. |
| Release-WASM.38 | saknas | **Inkompatibel ändring i källkoden.** I samband med att `BufferReaderWriter` delades upp i `BufferReader` och `BufferWriter` infördes ett nytt överföringsformat. Nätverksbudgeten fyrdubblades, återanrop för kamerarendering lades till och `GetComponent(string)` togs bort. Körmiljömodulen är 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 fick filnamn med `CCK_WASM_` och bindningar för rullgardinsmeny och inmatningsfält i TMP samt `Selectable`, `Slider` och `Toggle` i UGUI. De äldre värdfunktionerna för `LocalPlayer` togs bort. `CVRContentPlacard` lades till och fillagringen fick bättre skydd. |
| 4.0.2 Preview.2 | 25082814 | Ändringarna gäller enbart CCK, där det nu går att bygga världar med andra serialiseringslägen än Force Text och att kopiera belysningsdata även för binära scener. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatibel ändring i bindningskoden.** Världar och props fick separata länkare, alla värdfunktioner bytte namn och strängarna överförs i UTF-8. Handtagen versionsmärks, och en beräkningsbudget, skyddskontroller och CVR:s egen Wasmtime-bindning infördes. Innehåll som redan laddats upp måste byggas om. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatibel ändring för props.** `GameObject.AddComponent` blir tillgänglig enbart i världar, där även `RenderParams` åter blir tillgänglig. Stödet för objektargument i `TriggerScriptEvent` rättades, och körmiljömodulen är 0.0.86. |
| 4.0.3-Preview.2-WASM | ej dokumenterat | Bindningarna i CCK 4.0.3 är oförändrade. Ansiktsspårning får uttrycksposter och validering, och CCK får en kontroll av Animator Update Mode, nya typer i Parameter Stream och striktare hantering av byggfel i WASM. Fillagringen har skrivits om enbart i CCK, och körmiljömodulen ligger kvar på 0.0.86. |

Alla builds i serien `Preview.27-WASM.2x` släpptes på Steam-grenen `feature_wasm`, dit testerna hade flyttats efter de tidigare versionerna. `Release-WASM.28` var den första builden utan prefixet `Preview.N` i filnamnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Förhandsbeteckningen försvann alltså medan API:erna fortfarande höll på att utformas. Från Release-WASM.35 anges `4.0.1` i filnamnet. I serien 4.0.2 kom förhandsbeteckningen tillbaka i `CCK_WASM_4.0.2_Preview.N.unitypackage` och senare i `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Eftersom utvecklarna inte publicerade några ändringsloggar från och med Release-WASM.34 bygger posterna från den versionen helt på paketinnehållet. Något paket för `Release-WASM.37` finns inte i arkivet.

## Klientbuilds utan nytt CCK-paket [#client-builds-without-a-cck]

När följande klientbuilds på `feature_wasm` presenterades följde inget nytt CCK-paket med. Kolumnen CCK anger vilket paket varje klientbuild var avsedd att användas med.

| Publiceringsdatum | Build-ID | CCK | Ändring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Loggen från initieringen av WasmVM blev tydligare, och stöd för experimentell inläsning av moduler från cache i Wine och Proton tillkom. Om en WasmBehaviour-komponent inte går att instansiera inaktiveras bara den komponenten, så resten av den virtuella maskinen kan fortsätta köra. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrayer, listor, uppräkningstyper och WasmBehaviour-komponenter serialiseras nu på samma sätt som i Unity. WasmBehaviour-komponenter behöver därför deklareras som `partial` och kompileras om. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | När `GetAllPlayers` lägger till den lokala spelaren i listan sker det nu korrekt. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Komponenter och Unity-händelser filtreras nu vid varje anrop till `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | En kraftig prestandaförsämring rättades i hanteringen som omsluter tusentals komponenter för att föra in dem i skriptkontexten. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Åtkomstomfånget kontrolleras nu för objekt som skickas som argument till metoder. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | När innehållet förstörs tas även Unity-objekt som skapats vid körning bort, oavsett om de skapades med en konstruktor eller med `Object.Instantiate`. En andra build samma dag utvidgade hanteringen till `.materials` och `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Det går att åsidosätta behörigheter för bindningar per medlem. Bindningarna för `GetComponent` rättades för ägarkontexten Any, och skrivskyddade bindningar för `Transform` och `Camera` blev tillgängliga med åtkomstomfånget Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Klienten uppdaterades till den senaste nattliga builden. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Klienten uppdaterades till den senaste nattliga builden. Den virtuella maskinen fick också snabbare uppslag av objektens index. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Klienten uppdaterades till den senaste stabila builden. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Klienten uppdaterades till den senaste stabila builden. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Klienten synkroniserades med den publika skriptgrenen. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Eftersom klienten byggdes med GS2 går det inte att ansluta till spelare på någon annan gren. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Klienten byggdes om med de senaste ändringarna från develop (GS2) och visar Unitys startbild. |
| 2026-11-24 | ej angivet | 4.0.2 Preview.3-Wasm.44 | Klienten synkroniserades med `public-scripting` för GS2. Innehåll som byggdes innan bindningskoden ändrades i 4.0.2 måste byggas om. |
| 2026-11-27 | ej angivet | 4.0.2 Preview.3-Wasm.44 | Klienten synkroniserades med den senaste nattliga builden och fick tillfälliga WASM-bindningar från Unity 2022 för funktioner som försvann vid uppgraderingen till Unity 6. |

## Källor [#notes]

Avsnitten märkta **Utvecklarnas inlägg** återger meddelandena från CVR:s slutna testkanal så som de publicerades när respektive build släpptes. Eftersom det saknas en officiell ändringslogg för WASM CCK i en separat fil är inläggen den enda sammanhängande historiken.

Beteckningarna **[Verifierat]**, **[Nämndes inte i inlägget]** och **[Rättelse]** används för uppgifter som kommer från granskningen av de publicerade paketen och den aktuella spelbuilden. Om ett inlägg och paketinnehållet skiljer sig åt anges skillnaden, och uppgifterna från paketet har företräde. Grennamnen (`WASM`, `NAK`, `feature_wasm`) och deras build-ID:n anges, medan nycklarna till Steam-grenarna avsiktligt utelämnas.

## Vidare läsning [#related]

[API-konventioner](../api-conventions.md) beskriver hur API:t fungerar efter omarbetningarna, och [Arkitektur](../architecture.md) visar hur körmiljön är uppbyggd i dag. [Skriptvalideraren](../validator.mdx) ger en interaktiv kontroll av skript mot ögonblicksbilden av de nuvarande bindningarna.
