---
title: Preview-Builds von 4.0.0
description: WASM-Builds des CCK von 4.0.0 Preview.11.WASM.1 bis Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Hier findest du die Builds für den geschlossenen Test, von der ersten WASM-Version bis zum letzten Build von `Preview.27`. Die neuesten Einträge stehen unten.

## 4.0.0-Preview.11.WASM.1

Erster Build für die geschlossene WASM-Testgruppe.

**Entwicklerbeitrag**

Die Komponente `CVRDataStore` kam hinzu. Sie hat keine Bindungen und ist nur für Modder gedacht. `TimeSinceAFK` kam zu `CVRParameterStream` hinzu und `DisplayGroupDetailPage` zu `CVRInteractable`. Das Build-Panel bekam eine Panoramavorschau. Die Portalaufnahme wurde für die neuen Portale mit Tiefenpanorama überarbeitet. Bei Welten entfällt die Prüfung des VRAM-Verbrauchs.

Die automatische Korrektur kollidierender Netzwerk-IDs in `CVRInteractable` wurde repariert. Beim Upload meldet der Server nun den Status jeder Datei. Ein neuer Upload-Endpunkt unterstützt das Aktualisieren von Variablen und Teil-Uploads. Im überarbeiteten Testmodus werden Inhalte vor den Ereignissen des Lebenszyklus verarbeitet. Ein Fehler im LTCGI-Adapter mit der neuesten LTCGI-Version wurde behoben.

**WASM**

Tests im Play Mode funktionieren wieder. Mit `CVRInteractable` kannst du WASM-Methoden aufrufen. Rufe dazu `TriggerScriptEvent` auf deinem `WasmBehaviour` mit dem Methodennamen auf. Die Methode muss mit `[ExternallyVisible]` markiert sein. Das WASM-Modul wird jetzt automatisch heruntergeladen und in `%APPDATA%` entpackt (in späteren Versionen in `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[Bestätigt]** Der Build enthält Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) mit nativen Bibliotheken für Windows, Linux, macOS-x64 und macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Entwicklerbeitrag**

Welten lassen sich wieder lokal und im Play Mode testen. Zuvor wurden die ursprünglichen Szenen entladen. **WASM:** Ein `MenuItem` erstellt ein `WasmBehaviour` aus einer einfachen Vorlage.

## 4.0.0-Preview.11-WASM.3

**Entwicklerbeitrag**

**WASM:** Das Modul wurde aktualisiert, damit Interactable funktioniert.

## 4.0.0-Preview.11-WASM.4

Branch WASM, Build-ID **20022802**.

**Entwicklerbeitrag**

`EnvConfig` wird später initialisiert, damit der Editor beim Wechsel des Build-Ziels während des Starts nicht abstürzt. **WASM:** Die fehlerhafte WASM-Initialisierung beim Bauen von Welten wurde möglicherweise behoben. Das betrifft lokale Tests und normale Uploads.

**[Bestätigt]** Die Initialisierung von `WasmScriptingBridge` wurde wieder aktiviert. Späterer Ereigniscode greift darauf zu.

## 4.0.0-Preview.11-WASM.5

Branch WASM, Build-ID **20023329**.

**Entwicklerbeitrag**

`OnBecameVisible` und `OnBecameInvisible` sind jetzt angebunden. `LocalPlayer.GetPosition()` und `GetRotation()` kamen hinzu.

## 4.0.0-Preview.11-WASM.6

**Entwicklerbeitrag**

Builds von Welten beschädigen die Lightmapping-Daten der Zielszene nicht mehr. **WASM:** Die Komponente CCK Wasm Project Descriptor kam hinzu. Linux wird möglicherweise unterstützt, wurde aber noch nicht getestet.

## 4.0.0-Preview.12-WASM.8

Build 7 wurde laut Archiv nie öffentlich ausgeliefert.

**Entwicklerbeitrag**

**WASM:** `CCKWasmProjectDescriptor` wurde repariert. Füge die Komponente dem Wurzelobjekt deines Inhalts hinzu. Dort kannst du Debugging einschalten, Skripte ausdrücklich in den Build aufnehmen, Präprozessorsymbole für das Projekt setzen und einen externen Projektordner vorgeben. Weitere Fehler in der Linux-Unterstützung wurden behoben. Die Option „Verbose Wasm Build“ kam hinzu.

## 4.0.0-Preview.12-WASM.9

**Entwicklerbeitrag**

**WASM:** Die Bindungen wurden mit dem korrigierten `WasmBinder` neu generiert. Die Modulversion wurde aktualisiert.

## 4.0.0-Preview.12-WASM.10

Branch NAK (vorübergehend), Build-ID **20249206**.

**Entwicklerbeitrag**

`LocalPlayer.Get/SetVelocity` und die Eigenschaften `LocalPlayer.Get/Set` für Position, Rotation und Geschwindigkeit kamen hinzu.

Der Quellcodegenerator für den Serializer wurde korrigiert. `WasmBehaviour`-Typen in Namensräumen funktionieren jetzt, automatische Instanzeigenschaften werden korrekt verarbeitet und der AssetBundle-Build scheitert nicht mehr an „unserializable types“ in der generierten Schattenklasse.

**[Kontext]** Der Build erschien vorübergehend auf dem Branch `NAK`, weil die Build-Konfiguration des WASM-Branches nach einer Änderung nicht mehr funktionierte.

## 4.0.0-Preview.12-WASM.12

Build 11 ist hier ausgelassen.

**Entwicklerbeitrag**

Die Ereignisse `OnPortalCreated(Portal portal)` und `OnPortalDestroyed(Portal portal)` kamen hinzu. Die Typen `CustomRenderTexture`, `Texture2DArray` und `Texture3D` wurden angebunden.

Initialisierung, Deserialisierung und Methodenaufrufe für WasmBehaviour wurden überarbeitet. Auf Modulseite **brauchen sie keine Reflection mehr**. Falls dein Skript weiterhin Reflection braucht, kannst du sie über `Enable Reflection` im CCK Wasm Project Descriptor einschalten.

## 4.0.0-Preview.12-WASM.13

Branch WASM, Build-ID **20599241**.

**Entwicklerbeitrag**

Die Serialisierung von `List<Object>` und `List<WasmBehaviour>` wurde korrigiert.

## 4.0.0-Preview.12-WASM.14

Branch WASM, Build-ID **20599241** (erneut verwendet).

**Entwicklerbeitrag**

**Das Berechtigungssystem kam hinzu.** Einige bisher mögliche Aufrufe wurden absichtlich gesperrt, etwa `Instantiate` für Props und Avatare. Die meisten Ausfälle waren unbeabsichtigt, weil die Standardberechtigungen noch nicht zu allen Bindungen passten.

Ausnahmen aus Bindungen werden jetzt an den Gast weitergereicht und dort ausgelöst. Die VM läuft dabei weiter. Die bisher fehlende Serialisierung von Structs kam hinzu. Ein Fehler beim Attribut `[SerializeField]` wurde behoben.

## 4.0.0-Preview.12-WASM.15

**Entwicklerbeitrag**

Die Serialisierung von `sbyte` wurde korrigiert. Attribute, die nur für den Unity-Editor gedacht sind (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), landen nur noch im WASM-Modul, wenn du das Präprozessorsymbol `UNITY_EDITOR_ATTRIBUTES` setzt.

## 4.0.0-Preview.13-WASM.16

Branch WASM, Build-ID **20913710**.

**Entwicklerbeitrag**

Der Umgang mit `WasmBehaviour` in `Instantiate`, `AddComponent` und `GetComponent` wurde angepasst. `GetComponent` gibt jetzt ein Objekt zurück, dessen tatsächlicher Typ zur gefundenen Komponente passt.

**Die `CVRInput`-API kam hinzu.** WASM hat ein eigenes Eingabemodul. Skripte in Welten und im eigenen Avatar können Eingaben setzen. `FileStorage` legt jetzt seine Arbeitsordner an.

## 4.0.0-Preview.13-WASM.17

Branch WASM, Build-ID **20940079**.

**Entwicklerbeitrag**

VR-Eingaben funktionieren jetzt mit dem WASM-Eingabemodul. Ein Fehler, bei dem `FileStorage` eine Datei mit einem Nullpointer zurückgab, wurde behoben.

## 4.0.0-Preview.13-WASM.18

Branch WASM, Build-ID **21097861**.

**Entwicklerbeitrag**

Die für Compute-Shader nötigen `GraphicsBuffer`-Bindungen wurden repariert. Bindungen für `GeometryUtility` und `CVRCamera` kamen hinzu. Für die Kontexte Avatar, Prop und Welt gibt es jetzt Präprozessorsymbole (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Entwicklerbeitrag**

Die im CCK mitgelieferte Assembly `Newtonsoft.Json` gerät nicht mehr mit anderen `Newtonsoft.Json`-Assemblies in Konflikt.

## 4.0.0-Preview.16-WASM.18.1

**Entwicklerbeitrag**

Uploads aus Unity 2022 funktionieren wieder.

## 4.0.0-Preview.16-WASM.19

**Entwicklerbeitrag**

`Unity.Mathematics` kam ins WASM-Modul. Serialisierbare Typen mit mehreren partiellen Definitionen machen das Modul nicht mehr unbrauchbar. Mehrere Codepfade benötigen zur Laufzeit keine Reflection mehr. Zuvor meldeten sie „reflection must be enabled“.

## 4.0.0-Preview.16-WASM.20

**Entwicklerbeitrag**

Behaviours funktionieren jetzt auch dann, wenn sie indirekt von `WasmBehaviour` erben. Die Korrekturen für den Betrieb ohne Reflection greifen nun auch bei `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Entwicklerbeitrag**

Spielereignisse funktionieren wieder.

## 4.0.0-Preview.16-WASM.20.2

**Entwicklerbeitrag**

Alle `WasmBehaviour`-Ereignisse funktionieren wieder.

## 4.0.0-Preview.16-WASM.21

**Entwicklerbeitrag**

Die Serialisierung wurde überarbeitet. Ein Testframework soll erkennen, wenn behobene Fehler wieder auftreten. `UnityEvent`-Felder in `WasmBehaviour`-Komponenten lassen sich jetzt serialisieren. Du kannst sie **nur in deinem eigenen Code** verwenden. Sie sind für Prefabs gedacht, die sich auch ohne WASM-Kenntnisse per Drag-and-drop verdrahten lassen. Die betroffenen `GetComponent`-Methoden funktionieren jetzt auch ohne Reflection.

## 4.0.0-Preview.22-WASM.22

Branch WASM, Build-ID **22346714**.

**Entwicklerbeitrag**

Die Ereignisse von `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize) kamen hinzu.

**Die `WorldPermissions`-API kam hinzu.** Du kannst die aktuellen Berechtigungen abfragen und einmal pro Sitzung Änderungen anfordern. WasmBehaviour bekam das Ereignis `OnWorldPermissionsChanged`. **`UserId` und `Username` setzen die Berechtigung User Identity voraus.** Der Dateispeicher hängt von den Berechtigungen File Storage, Read Raw Files und File Storage Limit ab. Der Dateispeicher einer Welt liegt jetzt in `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Die Weltberechtigungen haben eine eigene Oberfläche unter Permissions im Menü World Details. Welten können einmal pro Sitzung mit `WorldPermissions.RequestPermissions(...)` eine Abfrage anzeigen.

Spieler im Netzwerk werden jetzt über ihre DarkRift-Client-ID zugeordnet. Zuvor wurde der Hashwert ihrer Spieler-GUID verwendet. Die Handle-Verwaltung des WASM-Zugriffsmanagers wurde neu aufgebaut. **Die VM wird jetzt per Epochenunterbrechung begrenzt.** Das ist schneller als der bisherige Fuel-Mechanismus von Wasmtime. Die überarbeitete Serialisierung vereinfacht die Implementierung und kommt ohne unbenannte Zahlenkonstanten aus.

## 4.0.0-Preview.27-WASM.23

Branch `feature_wasm`, Build-ID **22724834**.

**Entwicklerbeitrag**

In Welten stehen drei neue **Prop**-Methoden zur Verfügung, nämlich `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` und `ResetCollisionExcludeLayers()`. Die Methoden waren auch für Avatare implementiert, aber noch nicht korrekt angebunden.

## 4.0.0-Preview.27-WASM.24

Branch `feature_wasm`, Build-ID **22727107**.

**Entwicklerbeitrag**

Die **`WasmUtils`-API** kam hinzu.

| Signatur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Löst eine Bindung eine Ausnahme aus, nennt das Unity-Log die Bindungsklasse. Dadurch musst du nicht jeden Gastaufruf in try/catch einschließen.

## 4.0.0-Preview.27-WASM.25

Branch `feature_wasm`, Build-ID **22791065**.

**Entwicklerbeitrag**

**LocalPlayer** bekam diese Methoden für Welten.

| Member | Hinweise |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Wendet `Physics.IgnoreCollision` auf alle Collider des Spielers an. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Blendet den Kopf des lokalen Spielers aus, wenn das Ereignis `OnPreCull` der übergebenen Kamera ausgelöst wird. |
| `Respawn()` | Keine Hinweise. |

Die neue API **WorldSettings** stellt für Welten `SetPropVisibility(bool)` und `SetPlayerVisibility(bool)` bereit. Sie haben dieselbe Wirkung wie `CVRWorld.SetPlayerPropVisibility` und `SetPlayerRemotePlayerVisibility`. Die ungenutzten Stubs `CanUseFileStorage` und `RequestUseFileStorage` wurden aus `FileStorage` entfernt.

**[Bestätigt]** Der aktuelle `FileStorage`-Shim im CCK enthält die Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` nicht mehr. Rufe `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` auf und prüfe den Wert von `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` im Ereignishandler für `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26

Branch `feature_wasm`, Build-ID **22792582**.

**Entwicklerbeitrag**

| API | Member | Hinweise |
| --- | --- | --- |
| **LocalPlayer** (nur für Welten) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Effizienter und berechenbarer als zwei aufeinanderfolgende Aufrufe von `SetPosition` und `SetRotation`. Setze `updateGround = true`, um den Kontakt zu Boden oder Plattform neu zu berechnen. |
| **LocalPlayer** (nur für Welten) | `SignalDiscontinuity()` | Rufe die Methode auf, nachdem du den Spieler versetzt hast. Die Avatar-Dynamik und die Interpolation auf anderen Clients überspringen die Bewegung dazwischen. Für dich und andere Spieler springt der Avatar direkt an die neue Position. |
| **Networking** | `long GetServerStartTime()` | Unix-Zeitstempel des Serverstarts in Millisekunden. |
| **Networking** | `long GetServerUptime()` | Laufzeit des Servers in Millisekunden. |

## 4.0.0-Preview.27-WASM.27

Branch `feature_wasm`, Build-ID **22810120**.

> *„Dieser Build bringt einige inkompatible Änderungen an bestehenden APIs mit. Wie schon erwähnt, stehen wir bei Entwurf und Entwicklung noch am Anfang. Solche Änderungen werden häufiger vorkommen. Wenn sich APIs ändern, musst du deinen Code meist anpassen und neu kompilieren.“*

**Inkompatible Änderung. Aus Eigenschaften wurden `Get*()`-Methoden.** Laut dem Team soll damit der Aufwand für das Marshalling sichtbar werden. Die Konvention gilt ausschließlich für APIs von CVR. Außerdem steht zur Diskussion, allen CVR-APIs das Suffix `Api` zu geben, etwa `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` und `CloneApi`. Das würde Namenskonflikte mit `UnityEngine.Avatar` und der Komponente `CVRAvatar` vermeiden.

**Änderungen an Prop**

| Alt | Neu |
| --- | --- |
| Eigenschaft `Spawner` | `GetSpawner()` |
| Eigenschaft `RootObject` | `GetRootObject()` |
| Eigenschaft `RootTransform` | `GetRootTransform()` |
| Eigenschaft `Name` | `GetName()` |
| Eigenschaft `ContentId` | `GetContentId()` |

**Änderungen an Player**

| Alt | Neu |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Änderungen an Avatar**

| Alt | Neu |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Für **Avatar** kamen außerdem `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` und `ResetCollisionExcludeLayers()` hinzu.

Die API `CVR.Avatar` und ihre Bindungen sind jetzt angebunden. Ein Beispiel ist `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Die seit dem Umbau der Handle-Verwaltung fehlerhaften Lebensdauerprüfungen funktionieren wieder. **`Username` ist nicht mehr an die Weltberechtigung User Identity gebunden.** `GetUsername()` funktioniert ohne `AccessUserIdentity`, während `GetUserId()` die Berechtigung weiterhin voraussetzt. Ausnahmen aus Bindungen für Avatar, Prop und Player werden jetzt über die Grenze zwischen Host und Gast weitergereicht. Das Fehlerlog zu Ausnahmen nennt nun die Bindungsklasse.
