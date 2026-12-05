---
title: Preview-builds af 4.0.0
description: Builds af CCK med WASM fra 4.0.0 Preview.11.WASM.1 til Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Her finder du de builds, der blev brugt til lukket test, fra det første build med WASM til det sidste `Preview.27`-build. De nyeste poster står nederst.

## 4.0.0-Preview.11.WASM.1

Det første build, som den lukkede WASM-testgruppe fik.

**Udvikleropslag:**

Tilføjede komponenten `CVRDataStore`, som er uden bindinger og kun beregnet til moddere. `TimeSinceAFK` blev tilføjet til `CVRParameterStream` og `DisplayGroupDetailPage` til `CVRInteractable`. Buildpanelet fik en forhåndsvisning af panoramaet, og portaloptagelsen blev lagt om til de nye portalpanoramaer med dybde. Kontrollen af VRAM-forbrug springes over for verdener.

Rettede den automatiske rettelse af modstridende netværks-id'er i `CVRInteractable`. Uploadforløbet fik status pr. fil på serveren og et nyt uploadendepunkt, der understøtter opdatering af variabler og delvise uploads. Testtilstanden blev lagt om, så indholdet behandles før livscyklushændelserne. Rettede en fejl i LTCGI-adapteren med den nyeste version af LTCGI.

**WASM:**

Rettede test i Play Mode. `CVRInteractable` kan nu kalde WASM-metoder. Kald `TriggerScriptEvent` på din `WasmBehaviour` med navnet på metoden. Metoden skal have attributten `[ExternallyVisible]`. WASM-modulet hentes nu automatisk og pakkes ud i `%APPDATA%` (i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` i senere versioner).

**[verificeret]** Indeholder Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) med platformspecifikke biblioteker til Windows, Linux, macOS-x64 og macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Udvikleropslag:**

Rettede en fejl, hvor de oprindelige scener blev fjernet fra hukommelsen, så verdener hverken kunne testes lokalt eller i Play Mode. **WASM:** Et `MenuItem` opretter en `WasmBehaviour` ud fra en enkel skabelon.

## 4.0.0-Preview.11-WASM.3

**Udvikleropslag:**

**WASM:** Opdaterede modulet, så Interactable fungerer.

## 4.0.0-Preview.11-WASM.4

Gren: WASM · Build-id: **20022802**.

**Udvikleropslag:**

Udskød `EnvConfig` for at undgå nedbrud ved skift af målplatform under opstart af editoren. **WASM:** Mulig rettelse af et problem, hvor builds af verdener ikke initialiserede WASM korrekt ved lokal test og almindelig upload.

**[verificeret]** Gendannede initialiseringen af `WasmScriptingBridge`, som bruges af hændelseskoden i senere builds.

## 4.0.0-Preview.11-WASM.5

Gren: WASM · Build-id: **20023329**.

**Udvikleropslag:**

`OnBecameVisible` og `OnBecameInvisible` er koblet til. `LocalPlayer.GetPosition()` og `GetRotation()` blev tilføjet.

## 4.0.0-Preview.11-WASM.6

**Udvikleropslag:**

Rettede en fejl, hvor builds af verdener ødelagde målscenens lyskortdata. **WASM:** Tilføjede komponenten til projektbeskrivelsen. Mulig understøttelse af Linux (ikke testet).

## 4.0.0-Preview.12-WASM.8

Build 7 springes over. Ifølge arkivet blev det aldrig udgivet offentligt.

**Udvikleropslag:**

**WASM:** Rettede `CCKWasmProjectDescriptor`. Tilføj komponenten på indholdets rodobjekt for at slå fejlfinding til og fra, tvinge scripts med i buildet, sætte præprocessorsymboler for projektet og angive en ekstern projektmappe. Flere rettelser til understøttelsen af Linux. Tilføjede indstillingen "Verbose Wasm Build".

## 4.0.0-Preview.12-WASM.9

**Udvikleropslag:**

**WASM:** Genererede bindingerne på ny med den rettede `WasmBinder`. Opdaterede modulversionen.

## 4.0.0-Preview.12-WASM.10

Gren: NAK (midlertidig) · Build-id: **20249206**.

**Udvikleropslag:**

Tilføjede `LocalPlayer.Get/SetVelocity` og `LocalPlayer.Get/Set`-egenskaberne for position, rotation og hastighed.

Rettede kildegeneratoren til serialisering. `WasmBehaviour`-klasser i navnerum virker nu, og automatiske instansegenskaber håndteres korrekt. Rettede også en fejl, hvor buildet af en AssetBundle fejlede på grund af "unserializable types" i den genererede skyggeklasse.

**[baggrund]** Buildet blev midlertidigt udgivet på en `NAK`-gren, fordi buildkonfigurationen på WASM-grenen var gået i stykker.

## 4.0.0-Preview.12-WASM.12

Build 11 springes over.

**Udvikleropslag:**

Tilføjede hændelserne `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)`. Tilføjede bindinger til `CustomRenderTexture`, `Texture2DArray` og `Texture3D`.

Lagde initialisering, deserialisering og metodekald for WasmBehaviour om, så modulet **ikke længere kræver refleksion** til det. Tilføjede indstillingen `Enable Reflection` i projektbeskrivelsen, så du stadig kan slå refleksion til efter behov.

## 4.0.0-Preview.12-WASM.13

Gren: WASM · Build-id: **20599241**.

**Udvikleropslag:**

Rettede serialisering af `List<Object>` og `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Gren: WASM · Build-id: **20599241** (genbrugt).

**Udvikleropslag:**

**Indførte et tilladelsessystem.** Nogle funktioner holdt med vilje op med at virke, f.eks. `Instantiate` på props og avatarer. De fleste ændringer i adfærden var utilsigtede, fordi standardtilladelserne endnu ikke passede til alle bindinger.

Undtagelser fra bindinger afslutter ikke længere den virtuelle maskine. De sendes videre til gæsten og kastes dér. Tilføjede den hidtil oversete serialisering af structs. Rettede en fejl i attributten `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Udvikleropslag:**

Rettede en fejl ved serialisering af `sbyte`. Attributter, der kun bruges i Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), medtages nu kun i det byggede WASM-modul, hvis du angiver præprocessorsymbolet `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Gren: WASM · Build-id: **20913710**.

**Udvikleropslag:**

Tilføjede håndtering af `WasmBehaviour` i `Instantiate`, `AddComponent` og `GetComponent`. Rettede `GetComponent`, så typen på det returnerede objekt svarer til den hentede komponents faktiske type.

**Tilføjede API'et `CVRInput`.** WASM har sit eget inputmodul. Verdensscripts og scripts på din egen avatar kan angive input. Rettede en fejl, hvor `FileStorage` ikke oprettede sine arbejdsmapper.

## 4.0.0-Preview.13-WASM.17

Gren: WASM · Build-id: **20940079**.

**Udvikleropslag:**

Rettede en fejl, hvor VR-input ikke virkede med WASM-inputmodulet. Rettede `FileStorage`, så den ikke længere returnerer en fil med en null-pointer.

## 4.0.0-Preview.13-WASM.18

Gren: WASM · Build-id: **21097861**.

**Udvikleropslag:**

Rettede bindingerne til `GraphicsBuffer`, som bruges til compute-shadere. Tilføjede bindinger til `GeometryUtility` og `CVRCamera`. Tilføjede præprocessorsymboler for kørsel i konteksterne Avatar, Prop og World (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Udvikleropslag:**

Rettede en konflikt mellem det medfølgende `Newtonsoft.Json`-bibliotek i CCK og andre `Newtonsoft.Json`-biblioteker.

## 4.0.0-Preview.16-WASM.18.1

**Udvikleropslag:**

Rettede upload i Unity 2022-versioner.

## 4.0.0-Preview.16-WASM.19

**Udvikleropslag:**

Tilføjede `Unity.Mathematics` til WASM-modulet. Rettede en fejl, hvor serialiserbare typer med flere deldefinitioner fik modulet til at fejle. Fjernede kravet om at slå refleksion til for flere dele af koden, der bruges under kørsel.

## 4.0.0-Preview.16-WASM.20

**Udvikleropslag:**

Rettede en fejl, hvor scriptkomponenter, der ikke nedarver direkte fra `WasmBehaviour`, ikke virkede. Overførte rettelserne til kørsel uden refleksion til `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Udvikleropslag:**

Rettede en fejl, hvor spilhændelser ikke virkede.

## 4.0.0-Preview.16-WASM.20.2

**Udvikleropslag:**

Rettede en fejl, hvor ingen `WasmBehaviour`-hændelser virkede.

## 4.0.0-Preview.16-WASM.21

**Udvikleropslag:**

Lagde serialiseringen om og indførte et testframework til at fange regressioner. Tilføjede `UnityEvent`-serialisering på `WasmBehaviour`-komponenter. Den kan **kun bruges i din egen kode** og er beregnet til prefabs, som brugere uden WASM-erfaring kan trække på plads og koble til. Rettede også de `GetComponent`-metoder, der endnu ikke virkede uden refleksion.

## 4.0.0-Preview.22-WASM.22

Gren: WASM · Build-id: **22346714**.

**Udvikleropslag:**

Tilføjede hændelserne fra `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize).

**Tilføjede API'et `WorldPermissions`.** Du kan hente de aktuelle tilladelser og anmode om ændringer én gang pr. session. Hændelsen `OnWorldPermissionsChanged` blev tilføjet til WasmBehaviour. **`UserId` og `Username` kræver tilladelsen User Identity.** Fillageret er underlagt tilladelserne File Storage, Read Raw Files og File Storage Limit. Stien til verdens fillager blev flyttet til `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Der kom en brugerflade til verdenstilladelser under Permissions i menuen World Details. Verdener kan anmode om tilladelser én gang pr. session via `WorldPermissions.RequestPermissions(...)`.

Spillere på netværket identificeres nu med deres DarkRift-klient-id frem for hashværdien af spillerens GUID. Håndteringen af referencer i WASM's adgangsstyring blev lagt om. **Den virtuelle maskine bruger nu epoker til at afbryde kørsel frem for Wasmtimes brændstofbudget**, hvilket giver bedre ydeevne. Serialiseringen blev forenklet, og tal uden forklaring i koden blev fjernet.

## 4.0.0-Preview.27-WASM.23

Gren: `feature_wasm` · Build-id: **22724834**.

**Udvikleropslag:**

Tre nye **Prop**-metoder er tilgængelige for verdener: `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`. Metoderne blev også lavet til avatarer, hvor bindingerne endnu ikke virkede korrekt.

## 4.0.0-Preview.27-WASM.24

Gren: `feature_wasm` · Build-id: **22727107**.

**Udvikleropslag:**

Tilføjede **API'et `WasmUtils`**.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Når en binding kaster en undtagelse, angiver Unitys log, hvilken bindingsklasse fejlen kom fra. Du behøver derfor ikke pakke hvert gæstekald ind i try/catch.

## 4.0.0-Preview.27-WASM.25

Gren: `feature_wasm` · Build-id: **22791065**.

**Udvikleropslag:**

Tilføjet til **LocalPlayer** (kun i verdener):

| Medlem | Bemærkninger |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Kalder `Physics.IgnoreCollision` for alle spillerens collidere. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Systemet skjuler den lokale spillers hoved, når det angivne kameras `OnPreCull` udløses. |
| `Respawn()` | Ingen |

Det nye **WorldSettings**-API (kun i verdener) tilføjer `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`. De har samme virkning som `CVRWorld.SetPlayerPropVisibility` og `SetPlayerRemotePlayerVisibility`. Fjernede de ubrugte stubbe `CanUseFileStorage` og `RequestUseFileStorage` fra `FileStorage`.

**[verificeret]** Den nuværende CCK-adapter til `FileStorage` har ingen hjælpemetoder med navnene `CanUseFileStorage` og `RequestUseFileStorage`. Kald `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`, og kontrollér `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i `OnWorldPermissionsChanged`, før du bruger fillageret.

## 4.0.0-Preview.27-WASM.26

Gren: `feature_wasm` · Build-id: **22792582**.

**Udvikleropslag:**

| API | Medlem | Bemærkninger |
| --- | --- | --- |
| **LocalPlayer** (kun i verdener) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Mere effektiv og forudsigelig end at kalde `SetPosition` og `SetRotation` lige efter hinanden. Sæt `updateGround = true` for at beregne spillerens kontakt med underlaget eller tilknytning til en platform igen. |
| **LocalPlayer** (kun i verdener) | `SignalDiscontinuity()` | Kald metoden, når du har flyttet spilleren. Avatarens dynamik og interpoleringen af andre spilleres bevægelser springer mellempositionerne over. Både du og de andre spillere ser derfor et øjeblikkeligt positionsskift. |
| **Networking** | `long GetServerStartTime()` | Unix-tidsstempel (ms) for serverens start. |
| **Networking** | `long GetServerUptime()` | Serverens oppetid (ms). |

## 4.0.0-Preview.27-WASM.27

Gren: `feature_wasm` · Build-id: **22810120**.

> *"Dette build indeholder en række ændringer, der bryder kompatibiliteten med eksisterende API'er. Som nævnt er vi stadig tidligt i design- og udviklingsfasen. Den slags ændringer vil derfor komme ret ofte, og du vil som regel skulle tilpasse og kompilere din kode igen, når et API ændres."*

**Ændring, der bryder kompatibiliteten: Egenskaber blev til `Get*()`-metoder.** Ifølge udviklerne skal det gøre det tydeligt, hvad det koster at konvertere og overføre data. Det gælder kun CVR's egne API'er. Udviklerne overvejer også at give alle CVR-API'er endelsen `Api` (f.eks. `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) for at undgå navnesammenfald med `UnityEngine.Avatar` og komponenten `CVRAvatar`.

**Omlægning af Prop:**

| Før | Nu |
| --- | --- |
| Egenskaben `Spawner` | `GetSpawner()` |
| Egenskaben `RootObject` | `GetRootObject()` |
| Egenskaben `RootTransform` | `GetRootTransform()` |
| Egenskaben `Name` | `GetName()` |
| Egenskaben `ContentId` | `GetContentId()` |

**Omlægning af Player:**

| Før | Nu |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Omlægning af Avatar:**

| Før | Nu |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

På **Avatar** blev der også tilføjet `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`.

API'et `CVR.Avatar` og dets bindinger er nu koblet til (f.eks. `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Rettede de levetidskontroller, der ikke havde virket korrekt siden omlægningen af referencer i adgangsstyringen. **`Username` er ikke længere omfattet af verdenstilladelsen User Identity.** `GetUsername()` kræver ikke længere `AccessUserIdentity`, mens `GetUserId()` stadig gør det. Rettede også bindingerne til Avatar, Prop og Player, så undtagelser overføres mellem vært og gæst. Loggen angiver nu bindingsklassen, når en binding kaster en undtagelse.
