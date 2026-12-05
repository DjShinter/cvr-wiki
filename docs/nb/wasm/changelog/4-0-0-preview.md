---
title: Forhåndsbygg av 4.0.0
description: WASM-bygg av CCK 4.0.0 fra Preview.11.WASM.1 til Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Dette er byggene fra den lukkede testingen, fra den første WASM-utgivelsen til det siste `Preview.27`-bygget. De nyeste oppføringene står nederst.

## 4.0.0-Preview.11.WASM.1

Det første bygget som ble delt med den lukkede testgruppen for WASM.

**Fra utviklerne**

Komponenten `CVRDataStore` ble lagt til, uten bindinger og bare for modutviklere. `TimeSinceAFK` ble lagt til i `CVRParameterStream`, og `DisplayGroupDetailPage` i `CVRInteractable`. Byggepanelet fikk en forhåndsvisning av panoramabildet, og bildeopptaket for portaler ble lagt om for de nye portalpanoramaene med dybde. Kontrollen av VRAM-bruk hoppes over for verdener.

Den automatiske rettingen av nettverks-ID-er i konflikt på `CVRInteractable` ble reparert. Opplastingen fikk noen justeringer. Tjeneren rapporterer status per fil, og et nytt endepunkt støtter oppdatering av variabler og delvis opplasting. Testmodusen ble lagt om slik at innholdet behandles før livssyklushendelsene. En feil i LTCGI-adapteren med nyeste LTCGI ble rettet.

**WASM**

Testing i Play Mode fungerer igjen. `CVRInteractable` kan kalle metoder i WASM. Kall `TriggerScriptEvent` på din `WasmBehaviour` med metodenavnet. Metodene må ha attributtet `[ExternallyVisible]`. WASM-modulen lastes nå ned og pakkes ut automatisk i `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` i senere versjoner).

**[bekreftet]** Leveres med Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) og plattformspesifikke biblioteker for Windows, Linux, macOS-x64 og macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Fra utviklerne**

Verdener kan igjen testes lokalt og i Play Mode. Feilen skyldtes at de opprinnelige scenene ble lastet ut. **WASM:** Et `MenuItem` oppretter en `WasmBehaviour` fra en enkel mal.

## 4.0.0-Preview.11-WASM.3

**Fra utviklerne**

**WASM:** Modulen ble oppdatert slik at kall via Interactable fungerer.

## 4.0.0-Preview.11-WASM.4

Gren WASM, bygg-ID **20022802**.

**Fra utviklerne**

`EnvConfig` utsettes for å unngå et krasj hvis du bytter byggemål mens editoren starter. **WASM:** En mulig rettelse for verdensbygg som ikke initialiserte WASM riktig ved lokal testing eller vanlig opplasting.

**[bekreftet]** Initialiseringen av `WasmScriptingBridge` ble gjenopprettet. Senere kode for hendelser viser til denne broen.

## 4.0.0-Preview.11-WASM.5

Gren WASM, bygg-ID **20023329**.

**Fra utviklerne**

`OnBecameVisible` og `OnBecameInvisible` er koblet til. `LocalPlayer.GetPosition()` og `GetRotation()` ble lagt til.

## 4.0.0-Preview.11-WASM.6

**Fra utviklerne**

Bygging av verdener ødelegger ikke lenger lyskartdataene i målscenen. **WASM:** Komponenten for prosjektbeskrivelsen ble lagt til. Linux kan fungere, men støtten er uprøvd.

## 4.0.0-Preview.12-WASM.8

Arkivet viser ingen offentlig utgivelse av bygg 7.

**Fra utviklerne**

**WASM:** `CCKWasmProjectDescriptor` ble reparert. Legg den på innholdsroten for å kunne slå på feilsøking, tvinge skript med i bygget, angi betingede kompileringssymboler for prosjektet og velge en ekstern prosjektmappe. Flere rettelser for Linux-støtte. Valget «Verbose Wasm Build» ble lagt til.

## 4.0.0-Preview.12-WASM.9

**Fra utviklerne**

**WASM:** Bindingene ble generert på nytt med den korrigerte `WasmBinder`. Modulversjonen ble oppdatert.

## 4.0.0-Preview.12-WASM.10

Midlertidig gren NAK, bygg-ID **20249206**.

**Fra utviklerne**

`LocalPlayer.Get/SetVelocity` og `LocalPlayer.Get/Set`-egenskapene for posisjon, rotasjon og hastighet ble lagt til.

Kildegeneratoren for serialisering ble rettet. `WasmBehaviour`-klasser i navnerom fungerer nå. Automatiske instansegenskaper håndteres riktig, og «unserializable types» i den genererte skyggeklassen får ikke lenger AssetBundle-byggingen til å feile.

**[bakgrunn]** Bygget ble midlertidig utgitt på grenen `NAK` fordi byggeoppsettet for WASM-grenen hadde sluttet å fungere.

## 4.0.0-Preview.12-WASM.12

Bygg 11 er hoppet over.

**Fra utviklerne**

Hendelsene `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)` ble lagt til. `CustomRenderTexture`, `Texture2DArray` og `Texture3D` fikk bindinger.

Initialisering, deserialisering og metodekall for WasmBehaviour ble lagt om. Modulen **trenger ikke lenger refleksjon** for dette. Du kan fortsatt slå refleksjon på med `Enable Reflection` i prosjektbeskrivelsen.

## 4.0.0-Preview.12-WASM.13

Gren WASM, bygg-ID **20599241**.

**Fra utviklerne**

Serialisering av `List<Object>` og `List<WasmBehaviour>` ble rettet.

## 4.0.0-Preview.12-WASM.14

Gren WASM, bygg-ID **20599241** (gjenbrukt).

**Fra utviklerne**

**Systemet for tillatelser ble innført.** Noe sluttet å fungere med vilje, som `Instantiate` på rekvisitter og avatarer. De fleste bruddene var utilsiktede fordi standardtillatelsene ennå ikke passet for alle bindingene.

Unntak fra bindinger stopper ikke lenger den virtuelle maskinen. De sendes videre til gjesten og kastes der. Støtte for serialisering av strukturer ble lagt til etter å ha blitt oversett. En feil i håndteringen av attributtet `[SerializeField]` ble rettet.

## 4.0.0-Preview.12-WASM.15

**Fra utviklerne**

Serialisering av `sbyte` fungerer igjen. Attributter som bare brukes i Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) tas nå bare med i den ferdige WASM-modulen hvis du angir det betingede kompileringssymbolet `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Gren WASM, bygg-ID **20913710**.

**Fra utviklerne**

Støtte for `WasmBehaviour` ble lagt til i `Instantiate`, `AddComponent` og `GetComponent`. `GetComponent` returnerer nå et objekt med samme faktiske type som komponenten den fant.

**API-et `CVRInput` ble lagt til.** WASM har en egen inndatamodul. Verdensskript og skript på din egen avatar kan sette inndata. `FileStorage` oppretter nå arbeidsmappene sine.

## 4.0.0-Preview.13-WASM.17

Gren WASM, bygg-ID **20940079**.

**Fra utviklerne**

VR-inndata fungerer nå med WASM-inndatamodulen. En feil der `FileStorage` returnerte en fil med en nullpeker, ble rettet.

## 4.0.0-Preview.13-WASM.18

Gren WASM, bygg-ID **21097861**.

**Fra utviklerne**

Bindingene for `GraphicsBuffer`, som trengs for compute-shadere, ble rettet. `GeometryUtility` og `CVRCamera` fikk bindinger. Det ble lagt til betingede kompileringssymboler for kjøring i avatar-, rekvisitt- og verdenskontekst (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Fra utviklerne**

Konflikten mellom `Newtonsoft.Json`-biblioteket som følger med CCK, og andre `Newtonsoft.Json`-biblioteker ble rettet.

## 4.0.0-Preview.16-WASM.18.1

**Fra utviklerne**

Opplasting fungerer igjen i Unity 2022-versjonene.

## 4.0.0-Preview.16-WASM.19

**Fra utviklerne**

`Unity.Mathematics` ble lagt til i WASM-modulen. Serialiserbare typer med flere deldefinisjoner får ikke lenger modulen til å feile. Flere kodebaner under kjøring krever ikke lenger at refleksjon er aktivert.

## 4.0.0-Preview.16-WASM.20

**Fra utviklerne**

Skriptkomponenter som arver indirekte fra `WasmBehaviour`, fungerer nå. Rettelsene for kjøring uten refleksjon ble også tatt i bruk i `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Fra utviklerne**

Spillhendelser fungerer igjen.

## 4.0.0-Preview.16-WASM.20.2

**Fra utviklerne**

Alle hendelser på `WasmBehaviour` fungerer igjen.

## 4.0.0-Preview.16-WASM.21

**Fra utviklerne**

Serialiseringen ble lagt om, med et testrammeverk som skal fange opp regresjoner. Du kan nå serialisere `UnityEvent` på `WasmBehaviour`-komponenter. Hendelsene kan bare brukes **i din egen kode** og er ment for prefaber som andre kan dra inn og koble opp uten å bruke WASM selv. `GetComponent`-metodene som manglet rettelsen for kjøring uten refleksjon, fikk den også.

## 4.0.0-Preview.22-WASM.22

Gren WASM, bygg-ID **22346714**.

**Fra utviklerne**

Hendelsene for `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize) ble lagt til.

**API-et `WorldPermissions` ble lagt til.** Du kan lese gjeldende tillatelser og be om endringer én gang per økt. Hendelsen `OnWorldPermissionsChanged` ble lagt til i WasmBehaviour. **`UserId` og `Username` krever tillatelsen User Identity.** Fillagring styres av tillatelsene File Storage, Read Raw Files og File Storage Limit. Verdens fillagring ble flyttet til `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Grensesnittet World Permissions ble lagt til. Du finner det ved å åpne World Details og velge Permissions. Verdener kan be om tillatelse én gang per økt med `WorldPermissions.RequestPermissions(...)`.

Spillere på nettverket identifiseres nå med DarkRift-klient-ID fremfor hashverdien av spillerens GUID. Håndteringen av håndtak for WASM-tilgangskontrollen ble lagt om. **Kjøringen i den virtuelle maskinen begrenses nå med epokeavbrudd i Wasmtime. Det erstatter Wasmtimes instruksjonsbudsjett (fuel).** Det gir bedre ytelse. En omarbeiding av serialiseringen forenkler implementasjonen og fjerner uforklarte tallkonstanter.

## 4.0.0-Preview.27-WASM.23

Gren `feature_wasm`, bygg-ID **22724834**.

**Fra utviklerne**

Verdensskript får tilgang til tre nye API-er på **Prop**. Det er `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`. De ble også laget for avatarer, men bindingene der var ennå ikke på plass.

## 4.0.0-Preview.27-WASM.24

Gren `feature_wasm`, bygg-ID **22727107**.

**Fra utviklerne**

**API-et `WasmUtils` ble lagt til.**

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Når en binding kaster et unntak, viser loggen i Unity hvilken bindingsklasse det gjelder. Du slipper dermed å pakke inn hvert gjestekall i try/catch.

## 4.0.0-Preview.27-WASM.25

Gren `feature_wasm`, bygg-ID **22791065**.

**Fra utviklerne**

Disse metodene ble lagt til i **LocalPlayer** og er bare tilgjengelige for verdener.

| Medlem | Merknader |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Kaller `Physics.IgnoreCollision` for alle spillerens kolliderere. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Skjuler hodet til den lokale spilleren når `OnPreCull` utløses på kameraet du sender inn. |
| `Respawn()` | Ingen. |

Det nye API-et **WorldSettings**, som bare er tilgjengelig for verdener, legger til `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`. De har samme virkning som `CVRWorld.SetPlayerPropVisibility` og `SetPlayerRemotePlayerVisibility`. De ubrukte stubbene `CanUseFileStorage` og `RequestUseFileStorage` ble fjernet fra `FileStorage`.

**[bekreftet]** Mellomlaget for `FileStorage` i gjeldende CCK har ikke hjelpefunksjonene `CanUseFileStorage` og `RequestUseFileStorage`. Kall `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` og sjekk `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` i `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26

Gren `feature_wasm`, bygg-ID **22792582**.

**Fra utviklerne**

| API | Medlem | Merknader |
| --- | --- | --- |
| **LocalPlayer** (bare verdener) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Mer effektiv og forutsigbar enn å kalle `SetPosition` og `SetRotation` rett etter hverandre. Sett `updateGround = true` for å beregne spillerens kontakt med bakken eller en plattform på nytt. |
| **LocalPlayer** (bare verdener) | `SignalDiscontinuity()` | Kall metoden etter at du har flyttet spilleren. Avatarens dynamikk og interpoleringen hos andre spillere hopper over bevegelsen mellom posisjonene, slik at forflytningen ser umiddelbar ut både lokalt og for andre spillere. |
| **Networking** | `long GetServerStartTime()` | Unix-tidsstempel (ms) for når tjeneren startet. |
| **Networking** | `long GetServerUptime()` | Tjenerens oppetid (ms). |

## 4.0.0-Preview.27-WASM.27

Gren `feature_wasm`, bygg-ID **22810120**.

> *«Dette bygget inneholder flere endringer som bryter kompatibiliteten med eksisterende API-er. Som nevnt er vi fortsatt tidlig i arbeidet med å utforme og utvikle dem. Slike endringer vil derfor komme ganske ofte, og når API-ene endres, må du som regel justere koden og kompilere den på nytt.»*

**Endring som bryter kompatibiliteten: Egenskaper ble til `Get*()`-metoder.** Utviklerne ville gjøre det tydelig at det koster å overføre verdier mellom gjest og vert. Navnekonvensjonen gjelder bare API-er fra CVR. Teamet vurderer også å legge til `Api` på slutten av navnene til alle CVR-API-er (for eksempel `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) for å unngå navnekonflikter med `UnityEngine.Avatar` og komponenten `CVRAvatar`.

**Endringer i Prop**

| Før | Nå |
| --- | --- |
| Egenskapen `Spawner` | `GetSpawner()` |
| Egenskapen `RootObject` | `GetRootObject()` |
| Egenskapen `RootTransform` | `GetRootTransform()` |
| Egenskapen `Name` | `GetName()` |
| Egenskapen `ContentId` | `GetContentId()` |

**Endringer i Player**

| Før | Nå |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Endringer i Avatar**

| Før | Nå |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** fikk også `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`.

API-et `CVR.Avatar` og bindingene er nå koblet til. Du kan for eksempel bruke `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Levetidskontrollene fungerer igjen etter omleggingen av håndtakene for tilgangskontroll. **`Username` krever ikke lenger verdenstillatelsen User Identity.** `GetUsername()` krever ikke lenger `AccessUserIdentity`, som fortsatt kreves for `GetUserId()`. Unntak fra bindingene for Avatar, Prop og Player håndteres nå på tvers av vert og gjest. Feilloggen for unntak fra bindinger viser nå bindingsklassen.
