---
title: Förhandsbuilds av CCK 4.0.0
description: WASM-ändringar i CCK 4.0.0 från Preview.11.WASM.1 till Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Här följer ändringarna i de slutna testernas förhandsbuilds, från den första WASM-builden till den sista i `Preview.27`-serien. Den senaste står längst ned.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Det här var den första builden som den slutna testgruppen för WASM fick.

**Utvecklarnas inlägg**

Komponenten `CVRDataStore` lades till utan bindningar och var avsedd enbart för moddare. `TimeSinceAFK` tillkom i `CVRParameterStream` och `DisplayGroupDetailPage` i `CVRInteractable`. I byggpanelen tillkom en förhandsvisning av panoramat samtidigt som inspelningen av portalbilder anpassades till de nya panoramabilderna med djup. När världar byggs kontrolleras inte längre grafikminnesanvändningen.

Funktionen i `CVRInteractable` som automatiskt löser konflikter mellan nätverks-ID:n rättades. Servern rapporterar nu uppladdningsstatus per fil, och en ny slutpunkt stöder både variabeluppdateringar och partiella uppladdningar. Testläget gjordes om så att innehållet bearbetas innan livscykelhändelserna utlöses. Dessutom rättades ett fel i adaptern för den senaste versionen av LTCGI.

**WASM**

Testning i Play Mode fungerar igen. `CVRInteractable` kan nu anropa metoder i WASM via `TriggerScriptEvent` på skriptkomponenten `WasmBehaviour`. Anropet tar metodnamnet som argument och den metod som ska köras måste ha attributet `[ExternallyVisible]`. WASM-modulen hämtas automatiskt och packas upp i `%APPDATA%`, eller i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` i senare versioner.

**[Verifierat]** I denna build ingår Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) med plattformsspecifika bibliotek för Windows, Linux, macOS-x64 och macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Utvecklarnas inlägg**

Världar går åter att testa både lokalt och i Play Mode efter att ett fel där de ursprungliga scenerna togs ur minnet rättades. Ett nytt menyalternativ för WASM (`MenuItem`) skapar en `WasmBehaviour` utifrån en enkel mall.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Utvecklarnas inlägg**

WASM-modulen uppdaterades så att anrop från interaktiva objekt fungerar.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Gren WASM, build-ID **20022802**.

**Utvecklarnas inlägg**

`EnvConfig` senareläggs så att redigeraren inte kraschar om målplattformen byts medan den startar. Builden innehöll också en möjlig rättning av ett WASM-initieringsfel som drabbade världar vid både lokala tester och vanliga uppladdningar.

**[Verifierat]** Initieringen av `WasmScriptingBridge` återställdes, något som senare kod för händelser hänvisar till.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Gren WASM, build-ID **20023329**.

**Utvecklarnas inlägg**

Händelserna `OnBecameVisible` och `OnBecameInvisible` anslöts till WASM, och metoderna `LocalPlayer.GetPosition()` och `GetRotation()` tillkom.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Utvecklarnas inlägg**

Ett fel som gjorde att världsbyggen skadade målscenens ljuskartedata rättades, och WASM fick en projektbeskrivarkomponent. Builden kan även fungera på Linux, men det hade ännu inte testats.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Enligt arkivet släpptes WASM.7 aldrig offentligt.

**Utvecklarnas inlägg**

`CCKWasmProjectDescriptor` rättades. När komponenten läggs till på innehållets rotobjekt går det att aktivera felsökning, ange vilka skript som alltid ska ingå, ställa in projektets preprocessorsymboler och ange en extern projektmapp som ersätter standardmappen. Fler fel rättades för Linux, och alternativet Verbose Wasm Build tillkom.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Utvecklarnas inlägg**

Bindningsfilerna genererades om med den rättade `WasmBinder`, och WASM-modulen uppdaterades.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Tillfällig gren NAK, build-ID **20249206**.

**Utvecklarnas inlägg**

`LocalPlayer.Get/SetVelocity` tillkom tillsammans med egenskaperna `LocalPlayer.Get/Set` för position, rotation och hastighet.

Efter rättningar i kodgeneratorn för serialisering fungerar `WasmBehaviour` även i namnrymder, och serialiseraren hanterar nu automatiska instansegenskaper korrekt. Byggprocessen för AssetBundle-filer avbryts heller inte längre av fel om ”unserializable types” i den genererade skuggklassen.

**[Bakgrund]** Eftersom en ändring hade fått WASM-grenens byggkonfiguration att sluta fungera släpptes denna build tillfälligt på grenen `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

WASM.11 ingår inte i ändringsloggen.

**Utvecklarnas inlägg**

Två nya händelser tillkom, `OnPortalCreated(Portal portal)` och `OnPortalDestroyed(Portal portal)`, och bindningar lades till för `CustomRenderTexture`, `Texture2DArray` och `Texture3D`.

Initieringen, deserialiseringen och metodanropen för WasmBehaviour gjordes om så att **WASM-modulen klarar dem utan reflektion**. Om reflektion ändå behövs går den att aktivera med alternativet `Enable Reflection` i projektbeskrivaren.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Gren WASM, build-ID **20599241**.

**Utvecklarnas inlägg**

Både `List<Object>` och `List<WasmBehaviour>` serialiseras nu korrekt.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Gren WASM, med återanvänt build-ID **20599241**.

**Utvecklarnas inlägg**

**Nytt behörighetssystem.** Vissa anrop slutade avsiktligt att fungera, till exempel `Instantiate` i props och avatarer. De flesta problemen var däremot oavsiktliga och berodde på att standardbehörigheterna ännu inte passade alla bindningar.

När en bindning kastar ett undantag skickas undantaget vidare och kastas på nytt i WASM-modulen, så att den virtuella maskinen kan fortsätta köras. Dessutom tillkom det tidigare förbisedda stödet för serialisering av strukturer, och ett fel i hanteringen av attributet `[SerializeField]` rättades.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Utvecklarnas inlägg**

Ett fel som hindrade serialisering av `sbyte` rättades. Attribut som bara används i Unity-redigeraren (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) tas numera bara med i WASM-modulen om preprocessorsymbolen `UNITY_EDITOR_ATTRIBUTES` anges.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Gren WASM, build-ID **20913710**.

**Utvecklarnas inlägg**

`WasmBehaviour` stöds nu av `Instantiate`, `AddComponent` och `GetComponent`. Ett fel i `GetComponent` rättades så att det returnerade objektets faktiska typ stämmer överens med den hämtade komponentens typ.

**Nytt API för insignaler, `CVRInput`.** Med WASM:s egen modul för insignaler kan världsskript och skript på den lokala spelarens egen avatar sätta insignalernas värden. Dessutom rättades ett fel som hindrade `FileStorage` från att skapa sina arbetsmappar.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Gren WASM, build-ID **20940079**.

**Utvecklarnas inlägg**

Modulen för insignaler i WASM hanterar nu även VR-insignaler korrekt. Ett fel som gjorde att `FileStorage` returnerade en fil med en nullpekare rättades också.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Gren WASM, build-ID **21097861**.

**Utvecklarnas inlägg**

Bindningarna för `GraphicsBuffer`, som behövs för beräkningsshaders, rättades, och `GeometryUtility` och `CVRCamera` fick bindningar. Det tillkom också preprocessorsymboler för körning i avatar-, prop- och världskontext (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Utvecklarnas inlägg**

Ett fel rättades som gjorde att den assembly för `Newtonsoft.Json` som ingår i CCK kom i konflikt med andra `Newtonsoft.Json`-assemblyn.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Utvecklarnas inlägg**

Ett fel som hindrade uppladdning i versioner av Unity 2022 rättades.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Utvecklarnas inlägg**

`Unity.Mathematics` lades till i WASM-modulen. En rättning gör att serialiserbara typer med flera partiella definitioner inte längre får modulen att sluta fungera, och flera kodvägar kan nu köras utan att reflektion är aktiverad.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Utvecklarnas inlägg**

Efter rättningen fungerar även skriptkomponenter som ärver indirekt från `WasmBehaviour`. Ändringarna för körning utan reflektion infördes också i `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Utvecklarnas inlägg**

Ett fel som hindrade spelhändelser från att fungera rättades.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Utvecklarnas inlägg**

Ett fel som hindrade samtliga händelser för `WasmBehaviour` från att fungera rättades.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Utvecklarnas inlägg**

Serialiseringen gjordes om och fick ett testramverk för att upptäcka regressioner. Det går nu att serialisera `UnityEvent` på `WasmBehaviour`. Händelserna är avsedda för prefabs som andra kan dra in och koppla upp utan WASM, men går **bara att använda i den egna skriptkoden**. Även de varianter av `GetComponent` som ännu saknade rättningen för körning utan reflektion åtgärdades.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Gren WASM, build-ID **22346714**.

**Utvecklarnas inlägg**

Återanropen i `ISerializableCallbackReceiver` tillkom (OnBeforeSerialize och OnAfterDeserialize).

**Nytt API för världsbehörigheter, `WorldPermissions`.** Med API:t går det att läsa av gällande behörigheter och begära ändringar en gång per session. WasmBehaviour fick händelsen `OnWorldPermissionsChanged`. **`UserId` och `Username` kräver behörigheten User Identity.** Fillagring omfattas av behörigheterna File Storage, Read Raw Files och File Storage Limit, och världens fillagring flyttades till `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. I menyn World Details tillkom alternativet Permissions, som öppnar gränssnittet för världsbehörigheter. Världen kan be om behörighet en gång per session via `WorldPermissions.RequestPermissions(...)`.

Spelare på nätverket identifieras nu med DarkRifts klient-ID i stället för ett hashvärde av spelarens GUID, och hanteringen av handtag i WASM:s åtkomsthanterare gjordes om. **Wasmtime begränsar nu den virtuella maskinens körning med epokavbrott**, vilket ger bättre prestanda än att räkna förbrukat bränsle. Serialiseringskoden arbetades om för att förenkla implementationen och ta bort hårdkodade tal vars betydelse inte framgick.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Gren `feature_wasm`, build-ID **22724834**.

**Utvecklarnas inlägg**

Tre nya metoder i **Prop** gjordes tillgängliga för världsskript. Det gäller `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` och `ResetCollisionExcludeLayers()`. Metoderna byggdes även för avatarer, men bindningarna fungerade ännu inte där.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Gren `feature_wasm`, build-ID **22727107**.

**Utvecklarnas inlägg**

Det nya API:t **`WasmUtils`** innehåller följande metoder.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Om en bindning kastar ett undantag visar Unitys logg vilken bindningsklass det gäller. Det räcker därför att läsa loggen för att identifiera klassen, utan att lägga try/catch runt varje anrop från WASM-modulen.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Gren `feature_wasm`, build-ID **22791065**.

**Utvecklarnas inlägg**

Följande metoder tillkom i **LocalPlayer** och kan bara anropas från världar.

| Medlem | Funktion |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Använder `Physics.IgnoreCollision` med den angivna collidern för var och en av spelarens colliders. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | När `OnPreCull` utlöses för den angivna kameran döljer spelet den lokala spelarens huvud. |
| `Respawn()` | Ingen anmärkning |

Det nya API:t **WorldSettings** är tillgängligt enbart i världar. Metoderna `SetPropVisibility(bool)` och `SetPlayerVisibility(bool)` har samma effekt som `CVRWorld.SetPlayerPropVisibility` respektive `SetPlayerRemotePlayerVisibility`. Samtidigt togs de oanvända stubbarna `CanUseFileStorage` och `RequestUseFileStorage` bort från `FileStorage`.

**[Verifierat]** I CCK:s nuvarande adapter för `FileStorage` finns varken hjälpfunktionen `CanUseFileStorage` eller `RequestUseFileStorage`. Begär behörigheten med `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` och använd fillagringen bara om `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` är sann när `OnWorldPermissionsChanged` utlöses.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Gren `feature_wasm`, build-ID **22792582**.

**Utvecklarnas inlägg**

| API | Medlem | Funktion |
| --- | --- | --- |
| **LocalPlayer** (fungerar bara i världar) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Ger effektivare och mer förutsägbar uppdatering än två anrop i följd till `SetPosition` och `SetRotation`. Med `updateGround = true` räknas markkontakten och kopplingen till plattformen om. |
| **LocalPlayer** (fungerar bara i världar) | `SignalDiscontinuity()` | Anropas efter att spelaren har flyttats. Eftersom avatarens dynamik och interpoleringen för andra spelare hoppar över rörelsen mellan positionerna ser både den lokala spelaren och andra spelare en omedelbar förflyttning. |
| **Networking** | `long GetServerStartTime()` | Tidpunkten för serverns start som Unix-tidsstämpel i millisekunder. |
| **Networking** | `long GetServerUptime()` | Serverns drifttid i millisekunder. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Gren `feature_wasm`, build-ID **22810120**.

> *”Den här builden innehåller flera inkompatibla ändringar i befintliga API:er. Som tidigare nämnts befinner vi oss fortfarande i ett tidigt skede av utformningen och utvecklingen, så sådana ändringar kommer ganska ofta. När ett API ändras behöver koden vanligen justeras och kompileras om.”*

**Inkompatibel ändring. Egenskaper ersattes av `Get*()`-metoder.** Enligt teamet gör ändringen det tydligare att dataöverföringen mellan värden och WASM-modulen har en kostnad. Konventionen gäller enbart CVR:s egna API:er, så API:erna i UnityEngine och andra bibliotek berörs inte. Teamet övervägde också suffixet `Api` på alla CVR-API:er (till exempel `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` och `CloneApi`) för att undvika namnkonflikter med `UnityEngine.Avatar` och komponenten `CVRAvatar`.

**Egenskaper och ersättande metoder i Prop**

| Tidigare egenskap | Ny metod |
| --- | --- |
| Egenskapen `Spawner` | `GetSpawner()` |
| Egenskapen `RootObject` | `GetRootObject()` |
| Egenskapen `RootTransform` | `GetRootTransform()` |
| Egenskapen `Name` | `GetName()` |
| Egenskapen `ContentId` | `GetContentId()` |

**Egenskaper och ersättande metoder i Player**

| Tidigare egenskap | Ny metod |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Egenskaper och ersättande metoder i Avatar**

| Tidigare egenskap | Ny metod |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Även **Avatar** fick metoderna `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` och `ResetCollisionExcludeLayers()`.

När API:t `CVR.Avatar` och dess bindningar kopplats in går det exempelvis att hämta den lokala spelarens avatar med `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Kontrollerna av objektens livslängd fungerar åter efter en rättning som följde på ändringen av handtagen i åtkomsthanteraren. **`Username` omfattas inte längre av världsbehörigheten User Identity.** Ett anrop till `GetUsername()` kräver därför inte `AccessUserIdentity`, som däremot fortfarande krävs för `GetUserId()`. Bindningarna för Avatar, Prop och Player kan nu föra undantag vidare mellan värden och modulen, och felloggen anger vilken bindningsklass som kastade undantaget.
