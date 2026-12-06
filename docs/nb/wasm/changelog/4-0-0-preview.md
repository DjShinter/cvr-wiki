---
title: Forhåndsbuilds av CCK 4.0.0
description: Endringer i WASM-buildene av CCK 4.0.0 fra Preview.11.WASM.1 til Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Endringsloggen følger den lukkede testingen i kronologisk rekkefølge, fra den første WASM-builden til den siste i `Preview.27`-serien.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Dette var den første builden som ble delt med den lukkede testgruppen for WASM.

**Fra utviklerne**

Den nye `CVRDataStore`-komponenten har ingen bindinger og er bare beregnet på modutviklere. `TimeSinceAFK` kom inn i `CVRParameterStream`, mens `DisplayGroupDetailPage` kom inn i `CVRInteractable`. Byggepanelet fikk forhåndsvisning av panoramabilder, og CCK la om bildeopptaket for portaler for å støtte de nye portalpanoramaene med dybdeinformasjon. For verdener hopper CCK over kontrollen av VRAM-bruk.

CCK retter nå automatisk opp nettverks-ID-er som er i konflikt på `CVRInteractable`. Ved opplasting gir tjeneren status for hver fil, og et nytt opplastingsendepunkt støtter både oppdatering av variabler og delvis opplasting. I testmodus behandler CCK nå innholdet før livssyklushendelsene inntreffer. En feil som oppsto da adapteren for LTCGI ble brukt med den nyeste LTCGI-versjonen, ble også rettet.

**WASM**

Testingen fungerer igjen i Play Mode. `CVRInteractable` kan nå kalle metoder i WASM. Kall `TriggerScriptEvent` på `WasmBehaviour`-komponenten med navnet på metoden, som må ha attributtet `[ExternallyVisible]`. CCK laster nå ned og pakker ut WASM-modulen automatisk i `%APPDATA%` (i `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` i senere versjoner).

**[bekreftet]** Builden leveres med Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) og plattformspesifikke biblioteker for Windows, Linux, macOS-x64 og macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Fra utviklerne**

Verdener kan igjen testes lokalt og i Play Mode etter at CCK rettet feilen som gjorde at de opprinnelige scenene ble lastet ut under testingen. **WASM.** Et menyvalg registrert med `MenuItem` oppretter en `WasmBehaviour` fra en enkel mal.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Fra utviklerne**

**WASM.** Oppdateringen av modulen gjør at metodekall via Interactable fungerer.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Gren WASM, build-ID **20022802**.

**Fra utviklerne**

CCK utsetter `EnvConfig` for å hindre at Unity-editoren krasjer hvis du bytter byggemål mens den starter. **WASM.** Denne builden kan ha rettet feilen som gjorde at CCK ikke initialiserte WASM riktig ved bygging av verdener for lokal testing eller vanlig opplasting.

**[bekreftet]** Initialiseringen av `WasmScriptingBridge` fungerer igjen. Koden som senere håndterer hendelser, viser til denne broen.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Gren WASM, build-ID **20023329**.

**Fra utviklerne**

Hendelsene `OnBecameVisible` og `OnBecameInvisible` er nå koblet til, og metodene `LocalPlayer.GetPosition()` og `GetRotation()` er lagt til.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Fra utviklerne**

CCK skader ikke lenger lyskartdataene i målscenen når den bygger en verden. **WASM.** Prosjektbeskrivelsen fikk en egen komponent, og Linux kan være støttet, men dette var ennå uprøvd.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Build 7 er utelatt fordi den ifølge arkivet aldri ble offentlig utgitt.

**Fra utviklerne**

**WASM.** Feilen i `CCKWasmProjectDescriptor` er rettet. Legg komponenten på innholdets rotobjekt for å kunne slå på feilsøking, tvinge bestemte skript med i builden, angi betingede kompileringssymboler og overstyre prosjektmappen med en ekstern mappe. Linux-støtten fikk flere rettelser, og byggeoppsettet fikk valget Verbose Wasm Build.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Fra utviklerne**

**WASM.** Bindingene ble generert på nytt med den rettede `WasmBinder`, og modulen fikk en ny versjon.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Midlertidig gren NAK, build-ID **20249206**.

**Fra utviklerne**

`LocalPlayer.Get/SetVelocity` ble lagt til sammen med `LocalPlayer.Get/Set`-egenskapene for posisjon, rotasjon og hastighet.

Etter rettelsene i kildekodegeneratoren for serialisering fungerer `WasmBehaviour`-klasser i navnerom, og serialiseringen håndterer nå automatiske instansegenskaper riktig. CCK kan igjen bygge AssetBundle-filer i tilfellene der «unserializable types» i den genererte skyggeklassen før fikk byggingen til å feile.

**[bakgrunn]** Builden kom midlertidig på grenen `NAK` fordi byggeoppsettet for WASM-grenen hadde sluttet å fungere etter en endring.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Build 11 er utelatt.

**Fra utviklerne**

Denne builden innførte hendelsene `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)` og ga `CustomRenderTexture`, `Texture2DArray` og `Texture3D` egne bindinger.

Etter omleggingen av initialisering, deserialisering og metodekall for WasmBehaviour kan modulen **utføre dette uten refleksjon**. Hvis du likevel trenger refleksjon, kan du slå den på med det nye valget `Enable Reflection` i prosjektbeskrivelsen.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Gren WASM, build-ID **20599241**.

**Fra utviklerne**

Serialiseringen håndterer nå `List<Object>` og `List<WasmBehaviour>` riktig.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Gren WASM, build-ID **20599241** (samme som forrige build).

**Fra utviklerne**

**Nytt tillatelsessystem.** Enkelte operasjoner ble sperret med vilje, som `Instantiate` i propper og avatarer. De fleste bruddene var utilsiktede og skyldtes at standardtillatelsene ennå ikke passet for alle bindingene.

Når en binding kaster et unntak, sendes det nå videre til gjestemodulen, som kaster det der. Den virtuelle maskinen fortsetter å kjøre. Serialisering fikk støtte for strukturer, som tidligere var oversett, og en feil i håndteringen av attributtet `[SerializeField]` ble rettet.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Fra utviklerne**

Serialisering av `sbyte` fungerer igjen. Attributtene som bare brukes i Unity-editoren (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip` og `Header`), følger nå bare med i den ferdige WASM-modulen hvis du angir det betingede kompileringssymbolet `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Gren WASM, build-ID **20913710**.

**Fra utviklerne**

Støtten for `WasmBehaviour` omfatter nå `Instantiate`, `AddComponent` og `GetComponent`. Metoden `GetComponent` returnerer nå et objekt som faktisk har samme type som komponenten den fant.

**Nytt `CVRInput`-API.** WASM får en egen inndatamodul som verdensskript og skript på den lokale spillerens egen avatar kan bruke til å angi inndata. Feilen som hindret `FileStorage` i å opprette arbeidsmappene sine, er rettet.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Gren WASM, build-ID **20940079**.

**Fra utviklerne**

WASM-inndatamodulen håndterer nå inndata fra VR, og `FileStorage` returnerer ikke lenger en fil med nullpeker.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Gren WASM, build-ID **21097861**.

**Fra utviklerne**

Compute-shadere trenger bindingene for `GraphicsBuffer`, som nå er rettet. Typene `GeometryUtility` og `CVRCamera` fikk bindinger, og det kom betingede kompileringssymboler for skript som kjører i avatarer, propper og verdener (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Fra utviklerne**

Konflikten mellom `Newtonsoft.Json`-biblioteket i CCK-pakken og andre `Newtonsoft.Json`-biblioteker er rettet.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Fra utviklerne**

Feilen som hindret opplasting fra Unity 2022, er rettet.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Fra utviklerne**

WASM-modulen omfatter nå `Unity.Mathematics` og håndterer serialiserbare typer med flere deldefinisjoner. Flere kodebaner kan dessuten kjøres uten at refleksjon er slått på.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Fra utviklerne**

Skriptkomponenter med indirekte arv fra `WasmBehaviour` fungerer nå, og `Object.Instantiate` fikk rettelsene som trengs for å fungere uten refleksjon.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Fra utviklerne**

Feilen i håndteringen av spillhendelser er rettet.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Fra utviklerne**

Støtten for alle hendelsene på `WasmBehaviour` er gjenopprettet.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Fra utviklerne**

Serialiseringen ble lagt om og fikk et testrammeverk for å fange opp regresjoner. CCK kan nå serialisere `UnityEvent` på `WasmBehaviour`-komponenter. Disse hendelsene er **bare tilgjengelige i din egen kode** og er ment for prefaber som andre kan dra inn og koble til uten å bruke WASM selv. Rettelsen for kjøring uten refleksjon kom også på plass i de `GetComponent`-metodene som manglet den.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Gren WASM, build-ID **22346714**.

**Fra utviklerne**

Denne builden la til hendelsene for `ISerializableCallbackReceiver` (OnBeforeSerialize og OnAfterDeserialize).

**Nytt `WorldPermissions`-API.** Skript kan lese gjeldende tillatelser og be om endringer én gang per økt. WasmBehaviour fikk også hendelsen `OnWorldPermissionsChanged`. **`UserId` og `Username` krever tillatelsen User Identity.** Tillatelsene File Storage, Read Raw Files og File Storage Limit styrer tilgangen til fillagring, som for verdener er flyttet til `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Åpne World Details og velg Permissions for å se det nye grensesnittet World Permissions. Verdener kan be om tillatelser én gang per økt via `WorldPermissions.RequestPermissions(...)`.

Nettverkskoden bruker nå DarkRift-klientens ID i stedet for hashverdien av spillerens GUID til å identifisere spillere, og håndteringen av håndtak i WASMs tilgangskontroll er lagt om. **Den virtuelle maskinen går over fra Wasmtimes instruksjonsbudsjett (fuel) til epokeavbrudd** for å begrense kjøringen med bedre ytelse. Omleggingen av serialiseringen forenkler koden og fjerner tallkonstanter med uforklart betydning.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Gren `feature_wasm`, build-ID **22724834**.

**Fra utviklerne**

Verdensskript får tilgang til tre nye metoder på **Prop**. Det gjelder `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`. Metodene ble også laget for avatarer, men bindingene der fungerte ennå ikke som de skulle.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Gren `feature_wasm`, build-ID **22727107**.

**Fra utviklerne**

**Nytt `WasmUtils`-API**

| Metodesignatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Når en binding kaster et unntak, viser Unity-loggen hvilken bindingsklasse unntaket kom fra. Dermed trenger du ikke legge hvert gjestekall i en try/catch-blokk.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Gren `feature_wasm`, build-ID **22791065**.

**Fra utviklerne**

Disse nye metodene på **LocalPlayer** er bare tilgjengelige i verdener.

| Medlem | Merknader |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Bruker `Physics.IgnoreCollision` mot alle colliderne til spilleren. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Når `OnPreCull` utløses på kameraet som ble sendt inn, skjuler systemet hodet til den lokale spilleren. |
| `Respawn()` | Ingen merknad. |

I det nye API-et **WorldSettings**, som bare er tilgjengelig i verdener, har `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)` samme virkning som henholdsvis `CVRWorld.SetPlayerPropVisibility` og `SetPlayerRemotePlayerVisibility`. De ubrukte stubbene `CanUseFileStorage` og `RequestUseFileStorage` er fjernet fra `FileStorage`.

**[bekreftet]** Mellomlaget for `FileStorage` i gjeldende CCK mangler hjelpefunksjonene `CanUseFileStorage` og `RequestUseFileStorage`. Kall `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` og bruk `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` som vilkår i `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Gren `feature_wasm`, build-ID **22792582**.

**Fra utviklerne**

| API | Medlem | Merknader |
| --- | --- | --- |
| **LocalPlayer** (bare i verdener) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Gir mer effektiv og forutsigbar forflytning enn å kalle `SetPosition` og `SetRotation` etter hverandre. Sett `updateGround = true` hvis spillerens tilknytning til bakken eller en plattform skal beregnes på nytt. |
| **LocalPlayer** (bare i verdener) | `SignalDiscontinuity()` | Kall metoden etter at du har flyttet spilleren. Avatarens dynamikk og interpoleringen på andre klienter hopper da over bevegelsen mellom posisjonene, slik at avataren skifter posisjon momentant både for den lokale spilleren og for andre. |
| **Networking** | `long GetServerStartTime()` | Tidspunktet da tjeneren startet, som et Unix-tidsstempel i millisekunder. |
| **Networking** | `long GetServerUptime()` | Hvor lenge tjeneren har kjørt, i millisekunder. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Gren `feature_wasm`, build-ID **22810120**.

> *«Denne builden inneholder flere endringer som bryter kompatibiliteten med eksisterende API-er. Som nevnt er vi fortsatt i den første fasen av arbeidet med å utforme og utvikle dem, så slike endringer vil komme ganske ofte. Når API-ene endres, må du som regel justere koden og kompilere den på nytt.»*

**Endring som bryter kompatibiliteten. Egenskapene er erstattet av `Get*()`-metoder.** Utviklerne begrunnet endringen med at kostnaden ved å klargjøre data for overføring skulle bli synlig. Navnekonvensjonen gjelder bare API-er fra CVR. API-er fra UnityEngine og andre biblioteker følger den ikke. Utviklerne vurderer også å gi alle CVR-API-er endelsen `Api` (for eksempel `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` og `CloneApi`) for å unngå navnekonflikter med `UnityEngine.Avatar` og komponenten `CVRAvatar`.

**Endringer i Prop-API-et**

| Før | Nå |
| --- | --- |
| Egenskapen `Spawner` | `GetSpawner()` |
| Egenskapen `RootObject` | `GetRootObject()` |
| Egenskapen `RootTransform` | `GetRootTransform()` |
| Egenskapen `Name` | `GetName()` |
| Egenskapen `ContentId` | `GetContentId()` |

**Endringer i Player-API-et**

| Før | Nå |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Endringer i Avatar-API-et**

| Før | Nå |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

På **Avatar** kom også metodene `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` og `ResetCollisionExcludeLayers()`.

API-et `CVR.Avatar` og de tilhørende bindingene virker nå, for eksempel `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Levetidskontrollene fungerer igjen etter at omleggingen av håndtak i tilgangskontrollen satte dem ut av funksjon. **`Username` er tatt ut av kontrollen for verdenstillatelsen User Identity.** Dermed kan `GetUsername()` kalles uten `AccessUserIdentity`, som fortsatt kreves av `GetUserId()`. Bindingene for Avatar, Prop og Player omfattes nå av unntakshåndteringen mellom vert og gjest, og feilloggen oppgir bindingsklassen når en binding kaster et unntak.
