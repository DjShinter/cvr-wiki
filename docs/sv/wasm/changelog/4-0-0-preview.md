---
title: Förhandsbyggen av 4.0.0
description: CCK-byggen med WASM från 4.0.0 Preview.11.WASM.1 till Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Det här är förhandsbyggena från de slutna testerna, från den första WASM-utgåvan till det sista `Preview.27`-bygget. De senaste byggena står längst ned.

## 4.0.0-Preview.11.WASM.1

Det första bygget som den slutna testgruppen för WASM fick tillgång till.

**Utvecklarnas inlägg**

Komponenten `CVRDataStore` lades till utan bindningar och kunde bara användas av moddare. `TimeSinceAFK` lades till i `CVRParameterStream` och `DisplayGroupDetailPage` i `CVRInteractable`. Byggpanelen fick en förhandsvisning av panoramat. Portalbilderna började tas på ett nytt sätt för de nya portalpanoramabilderna med djup. Vid världsbyggen hoppas kontrollen av grafikminnesanvändning över.

Den automatiska rättningen av nätverks-ID:n som krockar i `CVRInteractable` rättades. Uppladdningen ändrades så att servern håller reda på status per fil. En ny slutpunkt för uppladdning fick stöd för variabeluppdateringar och partiella uppladdningar. Testläget gjordes om så att innehållet bearbetas före livscykelhändelserna. Ett fel i LTCGI-adaptern som uppstod med den senaste versionen av LTCGI rättades.

**WASM**

Testning i Play Mode fungerar igen. `CVRInteractable` kan anropa metoder i WASM. Anropa `TriggerScriptEvent` på din `WasmBehaviour` med metodnamnet. Metoden måste ha attributet `[ExternallyVisible]`. WASM-modulen hämtas nu automatiskt och packas upp i `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` i senare versioner).

**[Verifierat]** Bygget innehåller Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) med plattformsspecifika bibliotek för Windows, Linux, macOS-x64 och macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Utvecklarnas inlägg**

Lokala världstester och tester i Play Mode fungerar igen. Felet berodde på att de ursprungliga scenerna togs ur minnet. **WASM.** Ett `MenuItem` skapar en `WasmBehaviour` från en enkel mall.

## 4.0.0-Preview.11-WASM.3

**Utvecklarnas inlägg**

**WASM.** Modulen uppdaterades så att anrop via Interactable fungerar.

## 4.0.0-Preview.11-WASM.4

Gren WASM. Bygg-ID **20022802**.

**Utvecklarnas inlägg**

`EnvConfig` fördröjs för att förhindra en krasch om du ändrar målplattform medan redigeraren startar. **WASM.** En möjlig rättning för världsbyggen som inte initierade WASM korrekt vid lokala tester eller vanliga uppladdningar.

**[Verifierat]** Initieringen av `WasmScriptingBridge` återställdes. Senare kod för händelser refererar till den.

## 4.0.0-Preview.11-WASM.5

Gren WASM. Bygg-ID **20023329**.

**Utvecklarnas inlägg**

`OnBecameVisible` och `OnBecameInvisible` kopplades in. `LocalPlayer.GetPosition()` och `GetRotation()` lades till.

## 4.0.0-Preview.11-WASM.6

**Utvecklarnas inlägg**

Världsbyggen förstör inte längre målscenens ljuskartedata. **WASM.** Komponenten för projektbeskrivaren lades till. Bygget kan fungera på Linux, men det hade ännu inte testats.

## 4.0.0-Preview.12-WASM.8

Bygge 7 saknas här. Enligt arkivet släpptes det aldrig offentligt.

**Utvecklarnas inlägg**

**WASM.** `CCKWasmProjectDescriptor` rättades. Lägg till komponenten på innehållsroten om du vill slå på felsökning, uttryckligen ta med skript, ange preprocessorsymboler för projektet eller välja en extern projektmapp. Fler rättningar gjordes för Linux. Alternativet ”Verbose Wasm Build” lades till.

## 4.0.0-Preview.12-WASM.9

**Utvecklarnas inlägg**

**WASM.** Bindningarna genererades om med den rättade `WasmBinder`. Modulversionen uppdaterades.

## 4.0.0-Preview.12-WASM.10

Gren NAK (tillfällig). Bygg-ID **20249206**.

**Utvecklarnas inlägg**

`LocalPlayer.Get/SetVelocity` och egenskaperna `LocalPlayer.Get/Set` för position, rotation och hastighet lades till.

Kodgeneratorn för serialisering rättades. `WasmBehaviour` fungerar nu i namnrymder och automatiska instansegenskaper hanteras korrekt. AssetBundle-bygget kunde tidigare misslyckas med ”unserializable types” i den genererade skuggklassen. Det felet är rättat.

**[Bakgrund]** Bygget släpptes tillfälligt på grenen `NAK` eftersom byggkonfigurationen på WASM-grenen hade slutat fungera.

## 4.0.0-Preview.12-WASM.12

Bygge 11 saknas här.

**Utvecklarnas inlägg**

Händelserna `OnPortalCreated(Portal portal)` och `OnPortalDestroyed(Portal portal)` lades till. `CustomRenderTexture`, `Texture2DArray` och `Texture3D` fick bindningar.

Initiering, deserialisering och metodanrop för WasmBehaviour gjordes om. **Modulen behöver inte längre använda reflektion** för dem. Om du ändå behöver reflektion kan du slå på `Enable Reflection` i projektbeskrivaren.

## 4.0.0-Preview.12-WASM.13

Gren WASM. Bygg-ID **20599241**.

**Utvecklarnas inlägg**

Serialiseringen av `List<Object>` och `List<WasmBehaviour>` rättades.

## 4.0.0-Preview.12-WASM.14

Gren WASM. Bygg-ID **20599241** (återanvänt).

**Utvecklarnas inlägg**

**Behörighetssystemet infördes.** Vissa anrop begränsades avsiktligt, till exempel `Instantiate` i props och avatarer. De flesta problem var oavsiktliga och berodde på att standardbehörigheterna ännu inte passade alla bindningar.

Undantag från bindningar skickas vidare till WASM-modulen och kastas där. Tidigare stängde de ned hela den virtuella maskinen. Serialisering av strukturer lades till eftersom det stödet saknades. Attributet `[SerializeField]` rättades också.

## 4.0.0-Preview.12-WASM.15

**Utvecklarnas inlägg**

Serialiseringen av `sbyte` rättades. Attribut som bara används i Unity-redigeraren (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) utelämnas från WASM-modulen som standard. Om du vill ha med dem kan du ange preprocessorsymbolen `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Gren WASM. Bygg-ID **20913710**.

**Utvecklarnas inlägg**

Stöd för `WasmBehaviour` lades till i `Instantiate`, `AddComponent` och `GetComponent`. Objektet som `GetComponent` returnerar har nu samma faktiska typ som den hämtade komponenten.

**API:t `CVRInput` lades till.** WASM har en egen modul för insignaler. Världsskript och skript på din egen avatar kan sätta insignaler. `FileStorage` skapar nu sina arbetsmappar.

## 4.0.0-Preview.13-WASM.17

Gren WASM. Bygg-ID **20940079**.

**Utvecklarnas inlägg**

VR-insignaler fungerar nu med WASM:s modul för insignaler. Ett fel där `FileStorage` returnerade en fil med en nollpekare rättades.

## 4.0.0-Preview.13-WASM.18

Gren WASM. Bygg-ID **21097861**.

**Utvecklarnas inlägg**

Bindningarna för `GraphicsBuffer` rättades. De behövs för beräkningsshaders. `GeometryUtility` och `CVRCamera` fick bindningar. Preprocessorsymboler lades till för avatar-, prop- och världskontext (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Utvecklarnas inlägg**

CCK:s medföljande `Newtonsoft.Json`-assembly krockar inte längre med andra `Newtonsoft.Json`-assemblyn.

## 4.0.0-Preview.16-WASM.18.1

**Utvecklarnas inlägg**

Uppladdning fungerar igen i Unity 2022-versionerna.

## 4.0.0-Preview.16-WASM.19

**Utvecklarnas inlägg**

`Unity.Mathematics` lades till i WASM-modulen. Serialiserbara typer med flera partiella definitioner får inte längre modulen att sluta fungera. Kravet på att slå på reflektion togs bort för flera kodvägar vid körtid.

## 4.0.0-Preview.16-WASM.20

**Utvecklarnas inlägg**

Skriptkomponenter med indirekt arv från `WasmBehaviour` fungerar nu. Rättningarna för körning utan reflektion gäller nu även `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Utvecklarnas inlägg**

Spelhändelser fungerar igen.

## 4.0.0-Preview.16-WASM.20.2

**Utvecklarnas inlägg**

Alla händelser för `WasmBehaviour` fungerar igen.

## 4.0.0-Preview.16-WASM.21

**Utvecklarnas inlägg**

Serialiseringen gjordes om och fick ett testramverk som kan fånga upp regressioner. Du kan nu serialisera `UnityEvent` på `WasmBehaviour`. Händelserna går **bara att använda i din egen kod** och är tänkta för prefabs som andra kan dra in och koppla upp utan att själva skriva WASM-skript. Rättningarna för körning utan reflektion gäller nu även de återstående `GetComponent`-metoderna.

## 4.0.0-Preview.22-WASM.22

Gren WASM. Bygg-ID **22346714**.

**Utvecklarnas inlägg**

`ISerializableCallbackReceiver`-händelserna (OnBeforeSerialize / OnAfterDeserialize) lades till.

**API:t `WorldPermissions` lades till.** Du kan läsa av gällande behörigheter och begära ändringar en gång per session. Händelsen `OnWorldPermissionsChanged` lades till för WasmBehaviour. **`UserId` och `Username` kräver behörigheten User Identity.** Fillagring styrs av behörigheterna File Storage, Read Raw Files och File Storage Limit. Världens fillagring flyttades till `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Ett gränssnitt för världsbehörigheter lades till under Permissions på menyn World Details. En värld kan visa en behörighetsfråga en gång per session via `WorldPermissions.RequestPermissions(...)`.

Nätverksspelare identifieras nu med DarkRifts klient-ID. Tidigare användes ett hashvärde av spelarens GUID. WASM:s åtkomsthanterare fick ny hantering av handtag. **Den virtuella maskinens körning begränsas nu med epokavbrott** i Wasmtime. Det ger bättre prestanda än den tidigare bränsleräkningen. Serialiseringskoden förenklades och hårdkodade tal utan förklaring togs bort.

## 4.0.0-Preview.27-WASM.23

Gren `feature_wasm`. Bygg-ID **22724834**.

**Utvecklarnas inlägg**

Tre nya metoder i **Prop** kan användas från världar. De heter `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` och `ResetCollisionExcludeLayers()`. Metoderna infördes även för avatarer, där bindningarna ännu inte fungerade korrekt.

## 4.0.0-Preview.27-WASM.24

Gren `feature_wasm`. Bygg-ID **22727107**.

**Utvecklarnas inlägg**

**API:t `WasmUtils`** lades till.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

När en bindning kastar ett undantag anger Unitys logg vilken bindningsklass det gäller. Du behöver därför inte använda try/catch runt varje anrop från WASM-modulen.

## 4.0.0-Preview.27-WASM.25

Gren `feature_wasm`. Bygg-ID **22791065**.

**Utvecklarnas inlägg**

De här metoderna lades till i **LocalPlayer** och fungerar bara i världar.

| Medlem | Anmärkningar |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Anropar `Physics.IgnoreCollision` för alla spelarens colliders. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Döljer den lokala spelarens huvud när `OnPreCull` utlöses för kameran du skickade in. |
| `Respawn()` | Inga anmärkningar |

Det nya API:t **WorldSettings**, som bara fungerar i världar, fick `SetPropVisibility(bool)` och `SetPlayerVisibility(bool)`. De har samma effekt som `CVRWorld.SetPlayerPropVisibility` och `SetPlayerRemotePlayerVisibility`. De oanvända stubbarna `CanUseFileStorage` och `RequestUseFileStorage` togs bort från `FileStorage`.

**[Verifierat]** CCK:s aktuella `FileStorage`-adapter saknar hjälpfunktionerna `CanUseFileStorage` och `RequestUseFileStorage`. Anropa `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` och kontrollera `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i `OnWorldPermissionsChanged` innan du använder fillagringen.

## 4.0.0-Preview.27-WASM.26

Gren `feature_wasm`. Bygg-ID **22792582**.

**Utvecklarnas inlägg**

| API | Medlem | Anmärkningar |
| --- | --- | --- |
| **LocalPlayer** (fungerar bara i världar) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Effektivare och mer förutsägbart än att anropa `SetPosition` och `SetRotation` direkt efter varandra. Sätt `updateGround = true` för att räkna om markkontakten och kopplingen till plattformen. |
| **LocalPlayer** (fungerar bara i världar) | `SignalDiscontinuity()` | Anropa när du har flyttat spelaren. Avatardynamiken och interpoleringen för fjärrspelare hoppar över rörelsen mellan positionerna, så att både du och andra ser spelaren flyttas direkt. |
| **Networking** | `long GetServerStartTime()` | Unix-tidsstämpeln (ms) för när servern startade. |
| **Networking** | `long GetServerUptime()` | Serverns drifttid (ms). |

## 4.0.0-Preview.27-WASM.27

Gren `feature_wasm`. Bygg-ID **22810120**.

> *”Det här bygget innehåller flera inkompatibla ändringar i befintliga API:er. Som vi har nämnt tidigare är vi fortfarande i början av arbetet med att utforma och utveckla API:erna. Sådana ändringar kommer därför ganska ofta, och när ett API ändras behöver du vanligen justera koden och kompilera om.”*

**Inkompatibel ändring. Egenskaper blev `Get*()`-metoder.** Teamet ville göra kostnaden för dataöverföringen mellan värden och WASM-modulen tydlig. Namnkonventionen gäller bara CVR:s egna API:er. Teamet diskuterade också om alla CVR-API:er ska få suffixet `Api` (till exempel `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) för att undvika namnkrockar med `UnityEngine.Avatar` och komponenten `CVRAvatar`.

**Ändringar i Prop**

| Tidigare | Nu |
| --- | --- |
| Egenskapen `Spawner` | `GetSpawner()` |
| Egenskapen `RootObject` | `GetRootObject()` |
| Egenskapen `RootTransform` | `GetRootTransform()` |
| Egenskapen `Name` | `GetName()` |
| Egenskapen `ContentId` | `GetContentId()` |

**Ändringar i Player**

| Tidigare | Nu |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Ändringar i Avatar**

| Tidigare | Nu |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

I **Avatar** lades även `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` och `ResetCollisionExcludeLayers()` till.

API:t `CVR.Avatar` och dess bindningar fungerar nu. Du kan till exempel skriva `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Livslängdskontrollerna fungerar igen efter ändringen av åtkomsthanterarens handtag. **`Username` omfattas inte längre av världsbehörigheten User Identity.** `GetUsername()` kan anropas utan `AccessUserIdentity`, som fortfarande krävs för `GetUserId()`. Bindningarna för Avatar, Prop och Player fick stöd för att föra undantag vidare mellan värden och modulen. Felloggen anger nu bindningsklassen när en bindning kastar ett undantag.
