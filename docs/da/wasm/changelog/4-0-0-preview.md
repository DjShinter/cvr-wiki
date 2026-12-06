---
title: Preview-builds af CCK 4.0.0
description: CCK 4.0.0 med WASM fra Preview.11.WASM.1 til Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Oversigten dækker den lukkede test fra det første build med WASM til det sidste `Preview.27`-build, med de nyeste builds nederst.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Den lukkede WASM-testgruppe fik dette build som det første.

**Udvikleropslag**

CCK fik komponenten `CVRDataStore`, som udelukkende er beregnet til moddere og leveres uden bindinger. `TimeSinceAFK` kom med i `CVRParameterStream` og `DisplayGroupDetailPage` i `CVRInteractable`. Buildpanelet kan nu forhåndsvise panoramaet, og optagelsen til portaler blev lagt om, så den understøtter de nye portalpanoramaer med dybde. For verdener springer CCK kontrollen af VRAM-forbruget over.

I `CVRInteractable` virker den automatiske løsning af konflikter mellem netværks-id'er nu korrekt. Serveren registrerer status for hver fil under upload, og et nyt endepunkt til upload understøtter både opdatering af variabler og delvise uploads. I testtilstanden behandler CCK nu indholdet, før livscyklushændelserne udløses. Buildet retter også en fejl, der opstod i LTCGI-adapteren med den nyeste version af LTCGI.

**WASM**

Buildet retter test i Play Mode og gør det muligt for `CVRInteractable` at kalde WASM-metoder. Angiv navnet på metoden i kaldet til `TriggerScriptEvent` på din `WasmBehaviour`. Det kræver, at metoden har attributten `[ExternallyVisible]`. CCK henter og udpakker nu WASM-modulet automatisk i `%APPDATA%` (i senere versioner i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[verificeret]** Buildet indeholder Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) og de tilhørende platformspecifikke biblioteker til Windows, Linux, macOS-x64 og macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Udvikleropslag**

Buildet retter en fejl, hvor de oprindelige scener blev fjernet fra hukommelsen, så verdener hverken kunne testes lokalt eller i Play Mode. Til **WASM** kan et `MenuItem` nu oprette en `WasmBehaviour` ud fra en grundskabelon.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Udvikleropslag**

**WASM-modulet** er opdateret, så det fungerer sammen med Interactable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Build-id **20022802** på grenen WASM.

**Udvikleropslag**

CCK udskyder `EnvConfig` for at undgå nedbrud, hvis målplatformen skifter, mens editoren starter. Buildet indeholder desuden en mulig rettelse til initialiseringen af **WASM** ved lokal test og almindelig upload af verdener.

**[verificeret]** Initialiseringen af `WasmScriptingBridge` virker igen. Hændelseskoden i senere builds henviser til den.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Build-id **20023329** på grenen WASM.

**Udvikleropslag**

Buildet tilslutter hændelserne `OnBecameVisible` og `OnBecameInvisible` og tilføjer `LocalPlayer.GetPosition()` og `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Udvikleropslag**

Buildet retter en fejl, hvor et build af en verden kunne ødelægge målscenens lyskortdata. **WASM** fik desuden komponenten CCK Wasm Project Descriptor. Linux kan være understøttet, men det er endnu ikke afprøvet.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Oversigten springer build 7 over, fordi det ifølge arkivet aldrig blev udgivet offentligt.

**Udvikleropslag**

I **WASM** er `CCKWasmProjectDescriptor` rettet. Tilføj komponenten på indholdets rodobjekt for at slå fejlfinding til eller fra, medtage bestemte scripts i buildet, angive projektets præprocessorsymboler eller bruge en ekstern projektmappe i stedet for standardmappen. Buildet indeholder flere rettelser til Linux-understøttelsen og tilføjer indstillingen Verbose Wasm Build.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Udvikleropslag**

**WASM-modulet** er opdateret, og den rettede `WasmBinder` er brugt til at generere bindingerne på ny.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Build-id **20249206** på den midlertidige gren NAK.

**Udvikleropslag**

Buildet tilføjer `LocalPlayer.Get/SetVelocity` samt `LocalPlayer.Get/Set`-egenskaberne til at læse og ændre position, rotation og hastighed.

Den rettede kildegenerator til serialisering understøtter nu `WasmBehaviour`-klasser i navnerum og håndterer automatiske instansegenskaber korrekt. Buildet retter også den fejl, hvor et AssetBundle-build stoppede, fordi den genererede skyggeklasse indeholdt typer, der ikke kunne serialiseres.

**[baggrund]** Buildet udkom midlertidigt på en `NAK`-gren, fordi buildkonfigurationen på WASM-grenen ikke længere virkede.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Oversigten springer build 11 over.

**Udvikleropslag**

Buildet tilføjer hændelserne `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)` samt bindinger til `CustomRenderTexture`, `Texture2DArray` og `Texture3D`.

Initialisering, deserialisering og metodekald for WasmBehaviour er lagt om, så modulet **kan udføre dem uden refleksion**. Hvis der stadig er brug for refleksion, kan du slå den til med den nye indstilling `Enable Reflection` på CCK Wasm Project Descriptor.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Build-id **20599241** på grenen WASM.

**Udvikleropslag**

Buildet retter serialiseringen af `List<Object>` og `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Grenen WASM genbruger build-id **20599241**.

**Udvikleropslag**

**Nyt tilladelsessystem.** Med det nye system blev enkelte funktioner bevidst begrænset, herunder `Instantiate` på props og avatarer. De fleste funktioner, der holdt op med at virke, blev dog ramt utilsigtet, fordi standardtilladelserne endnu ikke passede til alle bindinger.

Når en binding kaster en undtagelse, sender WASM den videre til gæsten, hvor den kastes uden at stoppe hele den virtuelle maskine. Buildet tilføjer også den hidtil oversete serialisering af structs og retter en fejl, der forhindrede attributten `[SerializeField]` i at fungere korrekt.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Udvikleropslag**

Buildet retter serialiseringen af `sbyte`. Attributter, der kun bruges i Unity-editoren (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), følger nu kun med i det færdige WASM-modul, hvis præprocessorsymbolet `UNITY_EDITOR_ATTRIBUTES` er angivet.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Build-id **20913710** på grenen WASM.

**Udvikleropslag**

`WasmBehaviour` understøttes nu af `Instantiate`, `AddComponent` og `GetComponent`. Desuden returnerer `GetComponent` nu et objekt, hvis type svarer til den fundne komponents faktiske type.

**Nyt API til input via `CVRInput`.** WASM har sit eget inputmodul, så verdensscripts og scripts på spillerens egen avatar kan angive input. Buildet retter også en fejl, der forhindrede `FileStorage` i at oprette sine arbejdsmapper.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Build-id **20940079** på grenen WASM.

**Udvikleropslag**

VR-input virker nu med WASM's inputmodul, og `FileStorage` returnerer ikke længere filer med en null-pointer.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Build-id **21097861** på grenen WASM.

**Udvikleropslag**

Buildet retter bindingerne til `GraphicsBuffer`, som er nødvendige til compute-shadere, og tilføjer bindinger til `GeometryUtility` og `CVRCamera`. Der er også nye præprocessorsymboler for kørsel i konteksterne Avatar, Prop og World (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Udvikleropslag**

Buildet løser en konflikt mellem det `Newtonsoft.Json`-bibliotek, CCK leverer, og andre `Newtonsoft.Json`-biblioteker.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Udvikleropslag**

Upload fungerer igen i Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Udvikleropslag**

WASM-modulet indeholder nu `Unity.Mathematics`. Buildet retter en fejl, hvor serialiserbare typer med flere deldefinitioner fik modulet til at fejle, og fjerner kravet om refleksion fra flere dele af koden, der bruges under kørsel.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Udvikleropslag**

Scriptkomponenter, der nedarver indirekte fra `WasmBehaviour`, fungerer nu korrekt. `Object.Instantiate` har også fået de rettelser, der gør kørsel uden refleksion mulig.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Udvikleropslag**

Spilhændelser fungerer efter rettelsen igen.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Udvikleropslag**

Buildet retter den fejl, der forhindrede alle hændelser på `WasmBehaviour` i at fungere.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Udvikleropslag**

Serialiseringen blev lagt om, og der kom et testframework til at opdage regressioner. Det er nu muligt at serialisere `UnityEvent` på `WasmBehaviour`-komponenter, men **kun til brug i din egen kode**. Det er beregnet til prefabs, som brugere, der ikke arbejder med WASM, kan trække på plads og koble til. De `GetComponent`-metoder, der krævede refleksion, er også rettet.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Build-id **22346714** på grenen WASM.

**Udvikleropslag**

Buildet tilføjer hændelserne fra `ISerializableCallbackReceiver` (OnBeforeSerialize og OnAfterDeserialize).

**Nyt API til verdenstilladelser via `WorldPermissions`.** Verdensscripts kan læse de aktuelle tilladelser og anmode om ændringer én gang pr. session. Samtidig fik WasmBehaviour hændelsen `OnWorldPermissionsChanged`. **Adgang til `UserId` og `Username` kræver tilladelsen User Identity**, og adgangen til fillageret afhænger af File Storage, Read Raw Files og File Storage Limit. Verdenens fillager ligger nu i `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Verdenstilladelserne har fået deres egen brugerflade under Permissions i menuen World Details. En verden kan bede spilleren om tilladelser én gang pr. session via `WorldPermissions.RequestPermissions(...)`.

Spillere på netværket identificeres nu med deres DarkRift-klient-id, hvor de før blev identificeret med hashværdien af deres GUID. WASM's adgangsstyring har fået en ny måde at håndtere referencer på. **Den virtuelle maskine bruger nu Wasmtimes afbrydelse via epoker til at begrænse køretiden**, hvilket giver bedre ydeevne end den tidligere begrænsning med Wasmtimes brændstofbudget. En omlægning af serialiseringen forenkler koden og fjerner tal, hvis betydning ikke fremgik af koden.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Build-id **22724834** på grenen `feature_wasm`.

**Udvikleropslag**

Verdensscripts har adgang til tre nye metoder på **Prop**, nemlig `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`. Metoderne blev også lavet til avatarer, men bindingerne til dem virkede endnu ikke korrekt.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Build-id **22727107** på grenen `feature_wasm`.

**Udvikleropslag**

Det nye **API `WasmUtils`** har metoderne i tabellen nedenfor.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Når en binding kaster en undtagelse, skriver Unity navnet på bindingsklassen i loggen, så hvert gæstekald ikke længere behøver en try/catch-blok.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Build-id **22791065** på grenen `feature_wasm`.

**Udvikleropslag**

**LocalPlayer** har fået følgende medlemmer, som kun kan bruges i verdener.

| Medlem | Bemærkninger |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Bruger `Physics.IgnoreCollision` til at indstille, om kollision med den angivne collider ignoreres for hver af spillerens collidere. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Skjuler den lokale spillers hoved, når hændelsen `OnPreCull` udløses på det angivne kamera. |
| `Respawn()` | Ingen bemærkninger |

Det nye API **WorldSettings** kan kun bruges i verdener og tilføjer `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`, der har samme virkning som henholdsvis `CVRWorld.SetPlayerPropVisibility` og `SetPlayerRemotePlayerVisibility`. Samtidig er de ubrugte stubbe `CanUseFileStorage` og `RequestUseFileStorage` fjernet fra `FileStorage`.

**[verificeret]** Den nuværende CCK-adapter til `FileStorage` indeholder hverken `CanUseFileStorage` eller `RequestUseFileStorage`. Anmod om adgang med `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`, og kontrollér værdien af `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i `OnWorldPermissionsChanged`, før du bruger fillageret.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Build-id **22792582** på grenen `feature_wasm`.

**Udvikleropslag**

| API | Medlem | Bemærkninger |
| --- | --- | --- |
| **LocalPlayer** (kun i verdener) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Kaldet er mere effektivt og forudsigeligt end to separate kald til `SetPosition` og `SetRotation` lige efter hinanden. Angiv `updateGround = true` for at beregne spillerens kontakt med underlaget eller tilknytning til en platform på ny. |
| **LocalPlayer** (kun i verdener) | `SignalDiscontinuity()` | Kald metoden, efter at du har flyttet spilleren. Det får avatarens dynamik og interpoleringen på andre spilleres klienter til at springe bevægelsen mellem positionerne over, så både den lokale spiller og de øvrige spillere ser et direkte positionsskift. |
| **Networking** | `long GetServerStartTime()` | Tidspunktet, hvor serveren startede, som Unix-tidsstempel i millisekunder. |
| **Networking** | `long GetServerUptime()` | Den tid, serveren har kørt, i millisekunder. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Build-id **22810120** på grenen `feature_wasm`.

> *»Dette build indeholder flere ændringer, som bryder kompatibiliteten med eksisterende API'er. Som nævnt er vi stadig tidligt i design- og udviklingsarbejdet, så den slags ændringer vil forekomme ret ofte. Når et API ændres, skal koden som regel tilpasses og kompileres igen.«*

**Skiftet fra egenskaber til `Get*()`-metoder bryder kompatibiliteten.** Ifølge udviklerne skal metodenavnene gøre det tydeligt, at konvertering og overførsel af data har en omkostning. Ændringen gælder kun CVR's egne API'er, så API'er fra UnityEngine og andre biblioteker er undtaget. Udviklerne overvejer desuden at give alle CVR-API'er endelsen `Api` (for eksempel `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` og `CloneApi`) for at undgå navnesammenfald med `UnityEngine.Avatar` og komponenten `CVRAvatar`.

**Ændringer i Prop**

| Tidligere | Nu |
| --- | --- |
| Egenskaben `Spawner` | `GetSpawner()` |
| Egenskaben `RootObject` | `GetRootObject()` |
| Egenskaben `RootTransform` | `GetRootTransform()` |
| Egenskaben `Name` | `GetName()` |
| Egenskaben `ContentId` | `GetContentId()` |

**Ændringer i Player**

| Tidligere | Nu |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Ændringer i Avatar**

| Tidligere | Nu |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** har desuden fået metoderne `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`.

API'et `CVR.Avatar` er nu tilgængeligt, og bindingerne er koblet til, så de kan bruges i kode som `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Buildet retter de kontroller af levetid, der ikke havde virket korrekt, siden adgangsstyringen fik en ny måde at håndtere referencer på. **`Username` er ikke længere omfattet af verdenstilladelsen User Identity**, så `GetUsername()` kan kaldes uden `AccessUserIdentity`, mens `GetUserId()` stadig kræver tilladelsen. Bindingerne til Avatar, Prop og Player er også rettet, så undtagelser sendes mellem vært og gæst. Når en binding kaster en undtagelse, angiver loggen nu bindingsklassen.
