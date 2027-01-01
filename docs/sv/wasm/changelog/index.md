---
title: Ändringslogg för WASM CCK
description: Hela historiken för CVR:s WASM CCK, från den första förhandsbuilden för testning till 4.0.3-Preview.2-WASM, kontrollerad mot de utgivna paketen.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Här finns alla builds av CVR:s WASM CCK som har getts ut på grenen för slutna tester, från serierna `Preview.N-WASM.M` och `Release-WASM.M` till `4.0.2 Preview.N` och `4.0.3` (senast `4.0.3-Preview.2-WASM`). Bindningskoden skrevs om i 4.0.2 Preview.3, vilket gör tidigare byggt innehåll inkompatibelt. Posten för den versionen bör därför läsas före en uppgradering.

Varje post innehåller utvecklarnas publicerade ändringslogg och Steam-build-ID där sådant finns. Nycklarna till Steam-grenarna har utelämnats, medan grennamn och build-ID:n har behållits. Markeringarna **[Verifierat]** och **[Nämndes inte i inlägget]** betecknar iakttagelser från en kontroll av paketinnehållet mot utvecklarnas chattinlägg.

## Versioner [#versions]

| Sida | Ingående versioner |
| --- | --- |
| [Builds av 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (senast) |
| [Builds av 4.0.2](./4-0-2.md) | Preview.1 till Preview.3-Wasm.44 |
| [Builds av 4.0.1](./4-0-1.md) | Release-WASM.35 till Release-WASM.38 |
| [Release-builds av 4.0.0](./4-0-0-release.md) | Release-WASM.28 till Release-WASM.34 |
| [Förhandsbuilds av 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 till Preview.27-WASM.27 |

## Viktigaste ändringar per version [#at-a-glance]

| Version | Build-ID | Huvudändring |
| --- | --- | --- |
| Preview.11.WASM.1 | saknas | Första utgåvan. Automatisk nedladdning av WASM-modulen och metodanrop in i WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | saknas | Rättning av lokal testning och testning i Play Mode. Nytt menyalternativ för att skapa WasmBehaviour. |
| Preview.11-WASM.3 | saknas | Metodanrop fungerar nu i båda riktningarna mellan Interactable och WASM. |
| Preview.11-WASM.4 | 20022802 | Ändringar från develop infördes och initieringen av `WasmScriptingBridge` rättades. |
| Preview.11-WASM.5 | 20023329 | Stöd för händelserna `OnBecameVisible/Invisible` och för `GetPosition/GetRotation` på LocalPlayer. |
| Preview.11-WASM.6 | saknas | Världsbyggen förstör inte längre ljuskartedata. Ny projektbeskrivare och eventuellt stöd för Linux. |
| Preview.12-WASM.8 | saknas | Komponenten `CCKWasmProjectDescriptor` ingår nu. Alternativ för utförlig loggning vid WASM-byggen. |
| Preview.12-WASM.9 | saknas | Bindningsfilerna genererades på nytt. |
| Preview.12-WASM.10 | (NAK 20249206) | Egenskaper med `Get/Set` på LocalPlayer. Rättningar i kodgeneratorn. |
| Preview.12-WASM.12 | saknas | Portalhändelser och bindningar för `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. WasmBehaviour kan initieras utan reflektion. |
| Preview.12-WASM.13 | 20599241 | Rättad serialisering av `List<Object>` och `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Behörighetssystemet infördes.** Den virtuella maskinen tar emot undantag från bindningar. Stöd för serialisering av strukturer. |
| Preview.12-WASM.15 | saknas | Redigerarattribut utelämnas ur WASM-modulen om inte preprocessorsymbolen `UNITY_EDITOR_ATTRIBUTES` är definierad. |
| Preview.13-WASM.16 | 20913710 | Stöd för `WasmBehaviour` med `Instantiate`/`AddComponent`/`GetComponent`. CVR-API för insignaler. FileStorage skapar lagringsmappen. |
| Preview.13-WASM.17 | 20940079 | Rättningar för VR-insignaler och FileStorage-filer med nullpekare. |
| Preview.13-WASM.18 | 21097861 | Bindningar för `GraphicsBuffer`, `GeometryUtility` och `CVRCamera`. Preprocessorsymboler för innehållstypen i skript. |
| Preview.13-WASM.18.1 | saknas | Rättad assemblykonflikt för Newtonsoft.Json. |
| Preview.16-WASM.18.1 | saknas | Rättning av uppladdning i olika versioner av Unity 2022. |
| Preview.16-WASM.19 | saknas | Stöd för `Unity.Mathematics` och serialiserbara typer uppdelade i flera partial-deklarationer. Skriptkomponenter utan reflektion. |
| Preview.16-WASM.20 | saknas | Stöd för arvskedjor med WasmBehaviour som basklass och rättningar för `Object.Instantiate` utan reflektion. |
| Preview.16-WASM.20.1 | saknas | Rättad hantering av spelhändelser. |
| Preview.16-WASM.20.2 | saknas | Rättad hantering av alla händelser på WasmBehaviour. |
| Preview.16-WASM.21 | saknas | Omarbetad serialisering och ett nytt testramverk. Serialisering av Unity-händelser på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **API:t `WorldPermissions`.** Username och UserId kräver behörighet för användaridentitet. Omarbetad handtagshantering. Epokavbrott ersatte bränsleräkningen. |
| Preview.27-WASM.23 | 22724834 | API:er för undantagna lager för kollisioner på props. |
| Preview.27-WASM.24 | 22727107 | API:t `WasmUtils` för att slå upp kontext. Loggning av undantag från bindningar på Unity-sidan. |
| Preview.27-WASM.25 | 22791065 | Nya metoder på LocalPlayer, `IgnoreCollision`, `SetHeadHiddenCamera` och `Respawn`. API för WorldSettings. Oanvända behörighetsstubbar i FileStorage togs bort. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` och `SignalDiscontinuity` på LocalPlayer. Metoder för servertid i Networking. |
| Preview.27-WASM.27 | 22810120 | **Inkompatibel ändring:** egenskaperna i CVR:s API:er ersattes med `Get*()`-metoder. Bindningarna för `CVR.Avatar` blev tillgängliga. Username kräver inte längre behörighet för användaridentitet. |
| Release-WASM.28 | saknas | **Första WASM CCK med Release-beteckning.** Alla undantag omsluts av `ScriptException` med källfil och radnummer, en förhandsvisning av felraden och en redovisning av anropsstackens alla ramar. Körmiljömodulen uppdaterades från 0.0.65 till 0.0.66. |
| Release-WASM.29 | saknas | Rättning av undantagshanteringen som slutade fungera i projekt med mycket kod. Körmiljömodulen uppdaterades från 0.0.66 till 0.0.67. |
| Release-WASM.30 | saknas | Rättning av Unitys matematiktyper. Körmiljömodulen uppdaterades från 0.0.67 till 0.0.68. |
| Release-WASM.31 | 23402374 | **Första ändringen av tillgängliga bindningar sedan .28.** Nya bindningar för `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` och attributet `RequireComponent`. Omarbetad omkoppling av Unity-händelser för egenskaper på den Behaviour-komponent som är målet. Körmiljömodulen uppdaterades från 0.0.68 till 0.0.71. |
| Release-WASM.32 | saknas | **CCK:s basversion ändrades från 4.0.0 till 4.0.1.** Omarbetad serialiserare som hanterar Unitys skenbara nullvärden korrekt och nu omsluter referenser med `.Value`. Ny generator för förhandsbuilds filnamn (`PreviewNumber`). Rättad etikett för `CVRLineRendererHelper` i `[AddComponentMenu]`. Körmiljömodulen uppdaterades från 0.0.71 till 0.0.72. |
| Release-WASM.33 | saknas | **Snabbrättning.** Vid nullvärden har serialiserarens `return` ersatts med `continue`. Tidigare kapades listor vid ett nullelement, vilket kunde skada spardata utan att något fel märktes. Byggprocessorn serialiserar varje `WasmBehaviour` en gång i förväg till en uppslagstabell i stället för direkt vid varje mål. Gäller bara CCK i redigeraren. Körmiljömodulen ligger kvar på 0.0.72. |
| Release-WASM.34 | saknas | Referenser till `AnimationCurve` och `Gradient` bevaras när `WasmBehaviour` serialiseras. Körmiljömodulen uppdaterades från 0.0.72 till 0.0.73. |
| Release-WASM.35 | saknas | Filnamnet övergår till `4.0.1`. Byggprocessorn behåller den ursprungliga komponenten tills referenserna har kopplats om. Rättat fältindex för Unity-händelser. |
| Release-WASM.36 | saknas | **Inkompatibel ändring på källkodsnivå:** medlemmar för rörelsestyrning på `LocalPlayer` flyttades till det nya API:t `LocalPlayer.CharacterController` (cirka 140 medlemmar). Körmiljömodul 0.0.75. |
| Release-WASM.38 | saknas | **Inkompatibel ändring på källkodsnivå:** `BufferReaderWriter` delades upp i `BufferReader` / `BufferWriter` med ett nytt överföringsformat. Fyrdubblad nätverksbudget. Återanrop vid kamerarendering. `GetComponent(string)` togs bort. Körmiljömodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med `CCK_WASM_` i filnamnet. Bindningar för rullgardinsmenyer och inmatningsfält i TMP samt `Selectable`/`Slider`/`Toggle` i UGUI. Äldre värdfunktioner för `LocalPlayer` togs bort. `CVRContentPlacard`. Förstärkt skydd i FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Gäller enbart CCK. Världsbyggen kräver inte längre serialiseringsläget Force Text. Kopiering av belysningsdata i binära scener. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatibel ändring: omskriven bindningskod.** Separat bindningshantering för världar och props, nya namn på alla värdfunktioner, UTF-8-strängar, versionsmärkta handtag, beräkningsbudget, skyddskontroller och en Wasmtime-bindning byggd av CVR. Redan uppladdat innehåll måste byggas om. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatibel ändring för props:** `GameObject.AddComponent` blir tillgänglig enbart i världar. `RenderParams` återinförs (bara i världar). Rättning av objektargument till `TriggerScriptEvent`. Körmiljömodul 0.0.86. |
| 4.0.3-Preview.2-WASM | ej dokumenterat | CCK 4.0.3 med oförändrade bindningar. Uttrycksposter och validering för ansiktsspårning, kontroll av Animator Update Mode, nya Parameter Stream-typer, striktare hantering av byggfel för WASM och omskriven FileStorage enbart i CCK:s kopia. Körmiljömodulen ligger kvar på 0.0.86. |

Samtliga builds i serien `Preview.27-WASM.2x` gavs ut på Steam-grenen `feature_wasm`. Tidigare builds kom innan testningen samlades på den grenen. `Release-WASM.28` var den första builden där prefixet `Preview.N` försvann ur filnamnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Därmed försvann förhandsbeteckningen trots att API:erna ännu var under utformning. Från och med Release-WASM.35 innehåller filnamnet `4.0.1`. I 4.0.2-serien återkom förhandsbeteckningen med namnen `CCK_WASM_4.0.2_Preview.N.unitypackage` och sedan `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Från Release-WASM.34 saknas publicerade ändringsloggar från utvecklarna. Posterna från den versionen bygger därför helt på paketinnehållet. Arkivet innehåller inget paket för `Release-WASM.37`.

## Klientbuilds utan nytt CCK-paket [#client-builds-without-a-cck]

Följande klientbuilds på `feature_wasm` presenterades utan att ett nytt CCK-paket släpptes. Kolumnen CCK anger vilket paket som var avsett för klientbuilden.

| Publiceringsdatum | Build-ID | CCK | Ändring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Tydligare loggning vid initiering av WasmVM. Experimentell laddning av moduler ur cache i Wine och Proton. Om WasmBehaviour inte går att instansiera inaktiveras bara den berörda skriptkomponenten i stället för hela den virtuella maskinen. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Stöd för serialisering av arrayer, listor, uppräkningstyper och WasmBehaviour-komponenter i nivå med Unity. WasmBehaviour-klasserna måste nu deklareras som `partial` och kompileras om. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rättat fel där `GetAllPlayers` lade till den lokala spelaren felaktigt sist i listan. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Filtrering av komponenter och Unity-händelser sker nu vid varje anrop till `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rättad kraftig prestandaförsämring när tusentals komponenter omsluts i skriptkontextsystemet. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objekt som skickas som metodargument kontrolleras nu så att de har rätt åtkomstomfång. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekt som skapats vid körning, med en konstruktor eller `Object.Instantiate`, förstörs tillsammans med innehållet. Ytterligare en build samma dag utökade detta till `.materials` och `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Behörigheter för bindningar kan åsidosättas för enskilda medlemmar. Rättade bindningar för `GetComponent` i ägarkontexten Any. Skrivskyddade bindningar för `Transform` och `Camera` öppnades för åtkomstomfånget Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Uppdaterad till den senaste nattliga builden. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Uppdaterad till den senaste nattliga builden, med snabbare uppslag från objekt till index i den virtuella maskinen. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Uppdaterad till den senaste stabila builden. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Uppdaterad till den senaste stabila builden. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkroniserad med den publika skriptgrenen. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Byggd med GS2, vilket gör att spelare inte kan ansluta till spelare på någon annan gren. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Ombyggd med de senaste ändringarna från develop (GS2). Visar Unitys startbild. |
| 2026-11-24 | ej publicerat | 4.0.2 Preview.3-Wasm.44 | Synkroniserad med `public-scripting` för GS2. Innehåll som byggdes före ändringen av bindningskoden i 4.0.2 måste byggas om. |
| 2026-11-27 | ej publicerat | 4.0.2 Preview.3-Wasm.44 | Synkroniserad med den senaste nattliga builden. Tillfälliga WASM-bindningar för de delar av Unity 2022 som togs bort vid uppgraderingen av klienten till Unity 6. |

## Klientbuilds på public-scripting [#public-scripting-client-builds]

Följande klientbuilds på `public-scripting` gavs ut utan något nytt CCK-paket eller inlägg från utvecklarna. Varje post beskriver därför de ändringar som märks i själva spelbuilden.

### 2027-01-01 [#2027-01-01]

Build 27823568 använder samma WASM-API och CCK 4.0.3-Preview.2-WASM. Se [ljudfixarna i 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, avsedd för CCK 4.0.3-Preview.2-WASM. Oförändrade bindningar. Innehållsfiltret Scripts tar nu bort WASM-skript från avatarer och props på klienter där skripten filtreras bort. Läsmetoderna för avatarens punkter följer en annan spelares Lookalike. Se [builds av 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, avsedd för CCK 4.0.3-Preview.2-WASM. Bindningen för `AudioSource.SetSpatializerFloat` har tagits bort, och det går bara att ändra värdena för `priority` och `spatialize` i världar. Se [builds av 4.0.3](./4-0-3.md#game-build-27542724).

## Källor [#notes]

Avsnitten **Utvecklarnas inlägg** citerar meddelanden från CVR:s slutna testkanal i den form de hade när respektive build gavs ut. Det finns ingen officiell ändringsloggsfil för WASM CCK, så meddelandena är den enda kronologiska dokumentationen.

Markeringarna **[Verifierat]**, **[Nämndes inte i inlägget]** och **[Rättelse]** avser iakttagelser från granskningen av de utgivna paketen och den aktuella spelbuilden. När ett inlägg och det utgivna paketet skiljer sig åt gäller paketinnehållet, och skillnaden anges. Nycklarna till Steam-grenarna utelämnas avsiktligt. Grennamn (`WASM`, `NAK`, `feature_wasm`) och build-ID:n har behållits.

## Vidare läsning [#related]

[API-konventioner](../api-conventions.md) beskriver det API som omarbetningarna har lett fram till. [Arkitektur](../architecture.md) visar hur körmiljön ser ut i dag, och med [Skriptvalideraren](../validator.mdx) går det att kontrollera skript interaktivt mot en ögonblicksbild av aktuella bindningar.
