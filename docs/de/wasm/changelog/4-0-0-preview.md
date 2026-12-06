---
title: Preview-Builds des CCK 4.0.0
description: Änderungen an den WASM-Builds des CCK von 4.0.0 Preview.11.WASM.1 bis Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Die Preview-Builds für den geschlossenen Test reichen von der ersten WASM-Version bis zum letzten Build von `Preview.27`. Die Einträge sind chronologisch geordnet und beginnen mit der ältesten Version.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Diesen Build erhielt die geschlossene WASM-Testgruppe als ersten.

**Entwicklerbeitrag**

Die neue Komponente `CVRDataStore` ist ausschließlich für Modder vorgesehen und hat keine Bindungen. `TimeSinceAFK` wurde in `CVRParameterStream` ergänzt, `DisplayGroupDetailPage` in `CVRInteractable`. Das Build-Panel enthält nun eine Panoramavorschau, und die Portalaufnahme wurde an die neuen Tiefenpanoramen angepasst. Bei Welten wird der VRAM-Verbrauch nicht mehr geprüft.

Die automatische Korrektur von Netzwerk-ID-Konflikten in `CVRInteractable` funktioniert wieder. Beim überarbeiteten Upload meldet der Server den Status für jede Datei. Ein neuer Upload-Endpunkt unterstützt außerdem die Aktualisierung von Variablen und Teil-Uploads. Der Testmodus verarbeitet Inhalte nun, bevor Lebenszyklusereignisse ausgelöst werden. Ein Fehler, der im LTCGI-Adapter mit der neuesten LTCGI-Version auftrat, wurde behoben.

**WASM**

Tests im Play Mode funktionieren wieder. Für WASM-Methodenaufrufe aus `CVRInteractable` wird `TriggerScriptEvent` auf dem betreffenden `WasmBehaviour` aufgerufen und der Methodenname übergeben. Die Zielmethode muss mit `[ExternallyVisible]` gekennzeichnet sein. Das WASM-Modul wird automatisch heruntergeladen und in `%APPDATA%` entpackt, in späteren Versionen in `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`.

**[Bestätigt]** Zum Build gehört Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) mit nativen Bibliotheken für Windows, Linux, macOS-x64 und macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Entwicklerbeitrag**

Welten lassen sich wieder lokal und im Play Mode testen. Zuvor scheiterten beide Testarten daran, dass die ursprünglichen Szenen entladen wurden. **WASM.** Über ein `MenuItem` lässt sich aus einer einfachen Vorlage ein `WasmBehaviour` erstellen.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Entwicklerbeitrag**

**WASM.** Das aktualisierte Modul unterstützt die Aufrufe über Interactable jetzt korrekt.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Branch WASM, Build-ID **20022802**.

**Entwicklerbeitrag**

`EnvConfig` wird später initialisiert, um einen Absturz zu vermeiden, wenn beim Start des Editors das Build-Ziel gewechselt wird. **WASM.** Die Änderung könnte die fehlerhafte WASM-Initialisierung bei Welt-Builds beheben, sowohl bei lokalen Tests als auch bei regulären Uploads.

**[Bestätigt]** Die Initialisierung von `WasmScriptingBridge` ist wieder aktiv. Später hinzugekommener Code für Ereignisse verweist darauf.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Branch WASM, Build-ID **20023329**.

**Entwicklerbeitrag**

Die Ereignisse `OnBecameVisible` und `OnBecameInvisible` sind nun angebunden. Zusätzlich stehen `LocalPlayer.GetPosition()` und `GetRotation()` zur Verfügung.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Entwicklerbeitrag**

Ein Fehler, durch den Welt-Builds die Lightmapping-Daten der Zielszene beschädigten, wurde behoben. **WASM.** Der CCK Wasm Project Descriptor wurde als Komponente ergänzt. Linux wird möglicherweise unterstützt, wurde für diesen Build jedoch nicht getestet.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Die Chronik überspringt Build 7, da er laut Archiv nie öffentlich ausgeliefert wurde.

**Entwicklerbeitrag**

**WASM.** Ein Fehler in `CCKWasmProjectDescriptor` wurde korrigiert. Wenn die Komponente auf dem Wurzelobjekt des Inhalts liegt, lassen sich Debugging ein- und ausschalten, bestimmte Skripte fest in den Build aufnehmen und Präprozessorsymbole für das Projekt festlegen. Außerdem lässt sich dort ein externer Projektordner vorgeben. Weitere Korrekturen betreffen die Linux-Unterstützung. Hinzu kommt die Option „Verbose Wasm Build“.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Entwicklerbeitrag**

**WASM.** Mit dem korrigierten `WasmBinder` wurden die Bindungen neu generiert. Auch die Modulversion wurde aktualisiert.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Branch NAK (vorübergehend), Build-ID **20249206**.

**Entwicklerbeitrag**

Neu sind `LocalPlayer.Get/SetVelocity` und die Eigenschaften `LocalPlayer.Get/Set` für Position, Rotation und Geschwindigkeit.

Der korrigierte Quellcodegenerator des Serializers verarbeitet jetzt `WasmBehaviour`-Typen in Namensräumen und automatische Instanzeigenschaften korrekt. Außerdem behebt die Änderung den AssetBundle-Build-Fehler „unserializable types“, der durch die generierte Schattenklasse ausgelöst wurde.

**[Kontext]** Weil die Build-Konfiguration des WASM-Branches nach einer Änderung nicht mehr funktionierte, erschien der Build vorübergehend auf dem Branch `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Build 11 ist in dieser Reihe ausgelassen.

**Entwicklerbeitrag**

Zu den neuen Ereignissen gehören `OnPortalCreated(Portal portal)` und `OnPortalDestroyed(Portal portal)`. Außerdem gibt es Bindungen für `CustomRenderTexture`, `Texture2DArray` und `Texture3D`.

Nach der Überarbeitung von Initialisierung, Deserialisierung und Methodenaufrufen für WasmBehaviours ist **auf Modulseite keine Reflection mehr erforderlich**. Falls ein Projekt sie weiterhin benötigt, lässt sie sich im CCK Wasm Project Descriptor über die Option `Enable Reflection` einschalten.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Branch WASM, Build-ID **20599241**.

**Entwicklerbeitrag**

`List<Object>` und `List<WasmBehaviour>` werden jetzt korrekt serialisiert.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Branch WASM, Build-ID **20599241** (wiederverwendet).

**Entwicklerbeitrag**

**Einführung des Berechtigungssystems.** Einige zuvor mögliche Aufrufe wurden absichtlich unterbunden, zum Beispiel `Instantiate` in Props und Avataren. Die meisten Ausfälle waren unbeabsichtigt, da die Standardberechtigungen noch nicht für alle Bindungen geeignet waren.

Ausnahmen in Bindungen bringen die VM nicht mehr zum Abbruch, da sie jetzt an den Gast weitergereicht und dort ausgelöst werden. Außerdem wurde die bislang fehlende Serialisierung von Structs ergänzt und ein Fehler beim Attribut `[SerializeField]` behoben.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Entwicklerbeitrag**

Ein Fehler bei der Serialisierung von `sbyte` wurde behoben. Attribute, die ausschließlich für den Unity-Editor bestimmt sind (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), werden nur noch dann in das WASM-Modul übernommen, wenn das Präprozessorsymbol `UNITY_EDITOR_ATTRIBUTES` gesetzt ist.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Branch WASM, Build-ID **20913710**.

**Entwicklerbeitrag**

`WasmBehaviour`-Komponenten werden jetzt von `Instantiate`, `AddComponent` und `GetComponent` berücksichtigt. `GetComponent` liefert nun ein Objekt, dessen tatsächlicher Typ mit dem Typ der gefundenen Komponente übereinstimmt.

**Neue `CVRInput`-API.** WASM hat ein eigenes Eingabemodul, über das Skripte in Welten und im eigenen Avatar Eingaben setzen können. Außerdem legt `FileStorage` nun die eigenen Arbeitsordner an.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Branch WASM, Build-ID **20940079**.

**Entwicklerbeitrag**

Das WASM-Eingabemodul verarbeitet jetzt auch VR-Eingaben korrekt. Außerdem wurde ein Fehler behoben, bei dem `FileStorage` eine Datei mit einem Nullzeiger zurückgab.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Branch WASM, Build-ID **21097861**.

**Entwicklerbeitrag**

Für Compute-Shader wurden die `GraphicsBuffer`-Bindungen korrigiert. Neu sind Bindungen für `GeometryUtility` und `CVRCamera` sowie Präprozessorsymbole für die Ausführung in Avataren, Props und Welten (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Entwicklerbeitrag**

Ein Konflikt zwischen der im CCK enthaltenen Assembly `Newtonsoft.Json` und anderen `Newtonsoft.Json`-Assemblies wurde behoben.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Entwicklerbeitrag**

Der Fehler beim Hochladen aus Versionen von Unity 2022 wurde behoben.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Entwicklerbeitrag**

Das WASM-Modul enthält jetzt `Unity.Mathematics`. Serialisierbare Typen lassen sich nun auch mit mehreren partiellen Definitionen verwenden, ohne dass das Modul fehlschlägt. In mehreren Codepfaden zur Laufzeit entfällt außerdem die Voraussetzung „reflection must be enabled“.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Entwicklerbeitrag**

Behaviours laufen jetzt auch dann, wenn sie nur indirekt von `WasmBehaviour` erben. Die Korrekturen für die Ausführung ohne Reflection gelten nun auch für `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Entwicklerbeitrag**

Ein Fehler, durch den Spielereignisse ausblieben, wurde behoben.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Entwicklerbeitrag**

Die Ereignisse von `WasmBehaviour` werden wieder ausgelöst, nachdem sie zuvor sämtlich ausgefallen waren.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Entwicklerbeitrag**

Die Serialisierung wurde überarbeitet und lässt sich mit einem Testframework auf Regressionen prüfen. Neu ist die Serialisierung von `UnityEvent`-Feldern in `WasmBehaviour`-Komponenten. Diese Felder sind **nur innerhalb des eigenen Codes** nutzbar und für Prefabs vorgesehen, deren Ereignisse sich auch ohne WASM-Kenntnisse per Drag-and-drop verknüpfen lassen. Die betroffenen `GetComponent`-Methoden funktionieren jetzt ebenfalls ohne Reflection.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Branch WASM, Build-ID **22346714**.

**Entwicklerbeitrag**

Neu sind die Ereignisse aus `ISerializableCallbackReceiver` (OnBeforeSerialize und OnAfterDeserialize).

**Neue `WorldPermissions`-API.** Mit der API lassen sich die aktuellen Berechtigungen abfragen und einmal pro Sitzung Änderungen anfordern. WasmBehaviours erhalten dafür das Ereignis `OnWorldPermissionsChanged`. **Der Zugriff auf `UserId` und `Username` setzt die Berechtigung User Identity voraus.** Für den Dateispeicher gelten die Berechtigungen File Storage, Read Raw Files und File Storage Limit. Der Dateispeicher einer Welt liegt nun unter `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. In World Details öffnet Permissions die neue Oberfläche für Weltberechtigungen. Welten können mit `WorldPermissions.RequestPermissions(...)` einmal pro Sitzung eine Berechtigungsabfrage anzeigen.

Spieler im Netzwerk werden anhand ihrer DarkRift-Client-ID zugeordnet, die den bisher verwendeten Hashwert der Spieler-GUID ablöst. Die Handle-Verwaltung des WASM-Zugriffsmanagers wurde neu aufgebaut. **Die VM wird nun per Epochenunterbrechung begrenzt**, was schneller ist als der bisherige Fuel-Mechanismus von Wasmtime. Die überarbeitete Serialisierung ist einfacher implementiert und kommt ohne fest eingetragene Zahlenwerte aus, deren Bedeutung aus dem Code nicht hervorgeht.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Branch `feature_wasm`, Build-ID **22724834**.

**Entwicklerbeitrag**

In Welten lassen sich drei neue **Prop-Methoden** aufrufen, nämlich `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` und `ResetCollisionExcludeLayers()`. Für Avatare waren die Methoden ebenfalls implementiert, die Bindungen funktionierten dort aber noch nicht korrekt.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Branch `feature_wasm`, Build-ID **22727107**.

**Entwicklerbeitrag**

**Neue `WasmUtils`-API.** Die API umfasst die folgenden Methoden.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Wenn eine Bindung eine Ausnahme auslöst, nennt das Unity-Log die zuständige Bindungsklasse. Dadurch erübrigt sich ein try/catch-Block um jeden einzelnen Aufruf aus dem Gast.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Branch `feature_wasm`, Build-ID **22791065**.

**Entwicklerbeitrag**

**Neue Methoden in LocalPlayer**, die nur in Welten verfügbar sind.

| Methode | Beschreibung |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Ruft `Physics.IgnoreCollision` für den übergebenen Collider in Kombination mit jedem Collider des Spielers auf. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Das System blendet den Kopf des lokalen Spielers aus, sobald für die übergebene Kamera `OnPreCull` ausgelöst wird. |
| `Respawn()` | Keine weiteren Angaben. |

Die neue, nur in Welten verfügbare API **WorldSettings** ergänzt `SetPropVisibility(bool)` und `SetPlayerVisibility(bool)`. Die Methoden wirken genauso wie `CVRWorld.SetPlayerPropVisibility` beziehungsweise `SetPlayerRemotePlayerVisibility`. Die ungenutzten Stubs `CanUseFileStorage` und `RequestUseFileStorage` entfallen in `FileStorage`.

**[Bestätigt]** Der aktuelle `FileStorage`-Shim des CCK enthält die Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` nicht mehr. Die Berechtigung wird mit `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` angefordert. Ob sie erteilt wurde, wird anhand von `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` im Ereignishandler für `OnWorldPermissionsChanged` geprüft.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Branch `feature_wasm`, Build-ID **22792582**.

**Entwicklerbeitrag**

| API | Methode | Beschreibung |
| --- | --- | --- |
| **LocalPlayer** (nur in Welten verfügbar) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Effizienter und berechenbarer als unmittelbar aufeinanderfolgende Aufrufe von `SetPosition` und `SetRotation`. Mit `updateGround = true` wird neu berechnet, ob der Spieler Kontakt zum Boden hat oder einer Plattform folgt. |
| **LocalPlayer** (nur in Welten verfügbar) | `SignalDiscontinuity()` | Die Methode wird nach dem Versetzen des Spielers aufgerufen. Die Avatar-Dynamik und die Interpolation auf anderen Clients überspringen dann die Bewegung zwischen den beiden Positionen, sodass der Avatar sowohl für den lokalen Spieler als auch für andere Spieler direkt an der neuen Position erscheint. |
| **Networking** | `long GetServerStartTime()` | Zeitpunkt des Serverstarts als Unix-Zeitstempel in Millisekunden. |
| **Networking** | `long GetServerUptime()` | Bisherige Laufzeit des Servers in Millisekunden. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Branch `feature_wasm`, Build-ID **22810120**.

> *„Dieser Build enthält mehrere inkompatible Änderungen an bestehenden APIs. Wie bereits erwähnt, befinden sich Entwurf und Entwicklung noch in einer frühen Phase, in der solche Änderungen häufiger vorkommen. Ändert sich eine API, muss der betroffene Code in der Regel angepasst und neu kompiliert werden.“*

**Inkompatible Änderung durch `Get*()`-Methoden anstelle von Eigenschaften.** Laut Entwicklerteam soll der Methodenaufruf den Aufwand für das Marshalling sichtbar machen. Die Konvention gilt ausschließlich für die von CVR bereitgestellten APIs. APIs von UnityEngine und anderen Bibliotheken sind ausgenommen. Außerdem erwägt das Team, alle CVR-APIs mit dem Suffix `Api` zu versehen, etwa `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` und `CloneApi`. So ließen sich Namenskonflikte mit `UnityEngine.Avatar` und der Komponente `CVRAvatar` vermeiden.

**Umbau der Prop-API**

| Alt | Neu |
| --- | --- |
| Eigenschaft `Spawner` | `GetSpawner()` |
| Eigenschaft `RootObject` | `GetRootObject()` |
| Eigenschaft `RootTransform` | `GetRootTransform()` |
| Eigenschaft `Name` | `GetName()` |
| Eigenschaft `ContentId` | `GetContentId()` |

**Umbau der Player-API**

| Alt | Neu |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Umbau der Avatar-API**

| Alt | Neu |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Die **Avatar-API** erhält außerdem `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` und `ResetCollisionExcludeLayers()`.

Die API `CVR.Avatar` ist jetzt einschließlich ihrer Bindungen nutzbar, etwa mit `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Die Prüfungen der Objektlebensdauer, die seit dem Umbau der Handle-Verwaltung fehlerhaft waren, funktionieren wieder. **Für `Username` entfällt die Prüfung der Weltberechtigung User Identity.** `GetUsername()` lässt sich ohne `AccessUserIdentity` aufrufen, während `GetUserId()` diese Berechtigung weiterhin voraussetzt. Ausnahmen in Avatar-, Prop- und Player-Bindungen werden nun zwischen Host und Gast weitergereicht. Die zugehörigen Logeinträge nennen jetzt die Bindungsklasse.
