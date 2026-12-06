---
title: WASM-Beispiele aus der Community
description: WASM-Projekte aus der CVR-Community mit Erläuterungen zu ihren Funktionen und den Anpassungen für einen Build mit dem aktuellen CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Die folgenden WASM-Projekte haben Creator in der CVR-Testcommunity geteilt. Zu jedem Projekt ist beschrieben, was es demonstriert und welche Aufrufe für das aktuelle CCK 4.0.3-Preview.2-WASM angepasst werden müssen. Bei älteren Skripten sind meist dieselben Aufrufe betroffen. Methoden ersetzen bisherige Eigenschaften (etwa `Player.Username` durch `GetUsername()`), `BufferReaderWriter` ist in `BufferWriter` und `BufferReader` aufgeteilt, und die API für die Bewegung des lokalen Spielers ist zu `LocalPlayer.CharacterController` gewechselt.

## API-Aufrufe im Versionsvergleich [#api-moves-to-check]

| Bisherige API | Aktuelle API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` oder `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | dieselben Methoden in `LocalPlayer.CharacterController` (bei `SetPosition` lässt sich das Flag `updateGround` übergeben) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` und `Respawn()` sind weiterhin über `LocalPlayer` verfügbar.

## GB Emulator [#gb-emulator]

| Angabe | Wert |
| --- | --- |
| Welt-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Quellcode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-Ordner | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Bedienung | Die `.gb`-Dateien im angegebenen Ordner ablegen. Im Spiel mit `Insert` zum jeweils nächsten erkannten ROM wechseln. |

Der vollständige Game-Boy-Emulator zeigt, wie weit die Möglichkeiten der WASM-Laufzeitumgebung reichen. Er emuliert die CPU, rendert das Bild über eine nachgebildete PPU und unterstützt sowohl den MBC3-Mapper als auch die Zuordnung der Joypad-Eingaben.

Der Emulator ermittelt die verfügbaren ROMs mit `FileStorage.GetFiles()` und liest sie als Rohdateien. Dieser Zugriff ist auf Welten beschränkt und setzt `FileStorageReadRawFiles` voraus. In `Update` emuliert das Skript die CPU in jedem Frame innerhalb des Epoch-Budgets pro Aufruf (50 ms für Welt-VMs im aktuellen Spiel-Build) und zeichnet das LCD-Bild in eine `Texture2D`.

Zur Zeitmessung verwendet der Emulator `System.Diagnostics.Stopwatch`. Der Validator meldet den Namensraum `System.Diagnostics` wegen `Process` als unzulässig. Wenn daraus ausschließlich `Stopwatch` zur Zeitmessung verwendet wird, handelt es sich um einen Fehlalarm.

Vor dem Build sind die Aufrufe mit der Tabelle der API-Änderungen abzugleichen. Die Welt muss sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles` anfragen, und beide Berechtigungen müssen erteilt werden. Der Ordnername `Assets/test_UdonProgramSources/` im Repository geht auf die frühere Udon-Portierung für VRChat zurück, an die diese Skripte angelehnt sind.

## Optime GBA [#optime-gba]

Der Quellcode liegt unter https://github.com/Exterrata/CVROptimeGBA

Die Portierung des Optime-GBA-Emulators entstand, bevor das CCK eigene Stubs enthielt. Daher enthält ihr Ordner `Proxies/` ein von Hand geschriebenes `WasmBehaviour`, ein `ExternallyVisibleAttribute` und Shims für die Typen `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` und `World`.

Weil `Proxies/WasmBehaviour.cs` den Aufruf von `TriggerScriptEvent` zur Laufzeit per Reflection weiterleitet, muss `CCKWasmProjectDescriptor.enableReflection = true` gesetzt sein. Dadurch wird die kompilierte `.wasm`-Datei deutlich größer.

Bei der Umstellung auf das aktuelle CCK wird `Proxies/` entfernt, damit der Quellcodegenerator und die Stubs des CCK die Aufrufe weiterleiten. Dadurch bleibt das Modul kleiner und Reflection kann deaktiviert bleiben. Der Shim `BufferReadWriter` wird durch `BufferWriter` und `BufferReader` ersetzt. Zugriffe auf bisherige Eigenschaften wie `player.Username` erfolgen im Emulatorcode dann über die entsprechenden `Get*()`-Methoden.

Für den älteren Stand der Portierung sind diese Änderungen erforderlich, damit der Build mit dem aktuellen CCK fehlerfrei durchläuft.

## Example Gimmicks World [#example-gimmicks-world]

| Angabe | Wert |
| --- | --- |
| Welt-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Quellpaket | `WasmExamplesWorld.unitypackage` (setzt ProBuilder, TextMeshPro und die neueste Version des WASM CCK voraus) |

Die Welt protokolliert die Spielerereignisse `join`, `leave` und `respawn` und bietet einen Textchat über das Netzwerk. In einer Zone werden Props angehoben, gedreht und verkleinert, bevor sie mit `Prop.Destroy()` entfernt werden. Ein Spielerklon stellt den lokalen Spieler wie in einem Spiegel dar. Zur Miniaturwelt innerhalb der Welt gehört eine Kamera, die den veränderten Maßstab ausgleicht. Das Paket enthält außerdem einige grundlegende Beispiele für die Protokollierung.

Für das aktuelle CCK sind an vier der sieben Skripte im Paket kleinere Anpassungen erforderlich.

### Skripte im Paket [#scripts-in-the-package]

| Skript | Status | Befund |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Kompatibel | Das leere Behaviour dient als Markierung und enthält keine Aufrufe, die angepasst werden müssten. |
| `NetworkManager.cs` | Anpassung erforderlich | `sender.Username` wird durch `sender.GetUsername()` ersetzt. Die Berechtigung `AccessUserIdentity` ist nur für `GetUserId()` erforderlich. |
| `PlayerClone.cs` | Anpassung erforderlich | Die Aufrufe `LocalPlayer.GetPosition()` und `GetRotation()` erfolgen jetzt über `LocalPlayer.CharacterController`, während `GetPlaySpaceScale()` unverändert bleibt. |
| `PropDestroyer.cs` | Anpassung erforderlich | Anstelle von `prop.RootTransform` wird `prop.GetRootTransform()` verwendet. |
| `SimpleLogger.cs` | Weitgehend kompatibel | Obwohl `System.IO.Path.GetFileNameWithoutExtension(filePath)` lediglich eine Zeichenkette verarbeitet und nicht auf das Dateisystem zugreift, meldet der Validator `System.IO.Path` als unzulässig. Die Warnung entfällt, wenn stattdessen eine kleine Hilfsfunktion mit `LastIndexOf` verwendet wird. |
| `SmallWorld.cs` | Kompatibel | Das Skript ruft bereits `GetPlaySpaceScale()` auf. |
| `TextWall.cs` | Anpassung erforderlich | An allen vier Stellen mit `player.Username` (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`) wird stattdessen `player.GetUsername()` aufgerufen. |

### Erforderliche Anpassungen für das aktuelle CCK [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

Der Ausschnitt zu `PlayerClone.cs` zeigt das Aufrufmuster, wobei die Variablennamen im Paket abweichen können. Wenn ein Skript außerdem Netzwerknachrichten mit `BufferReaderWriter` in einen Puffer schreibt, gelten dafür die entsprechenden Zeilen in der Tabelle der API-Änderungen.

### Prüfung mit dem Sandbox-Validator [#cross-reference-against-the-sandbox-validator]

Wird der unveränderte Inhalt von `TextWall.cs` in den [Skriptvalidator](validator.mdx) eingefügt, meldet dieser an vier Stellen `` `Player.Username` not found `` und schlägt `GetUsername` als ähnlichsten Namen vor. Außerdem erscheint der Hinweis `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, der nach der Anpassung als einzige Meldung übrig bleibt.

## Positivliste für Benutzer-IDs [#simple-whitelist]

Mit diesem Muster lässt sich ein GameObject nur für Benutzer mit eingetragener ID aktivieren oder ein Callback nur für diese Benutzer ausführen. So lassen sich beispielsweise Ausrüstung als Belohnung freischalten, Overlays für das Admin-Team einblenden oder Debug-Panels ausschließlich dem Entwicklungsteam anzeigen.

### Ursprüngliches Skriptfragment (veraltet) [#original-snippet-outdated]

Da das ursprünglich veröffentlichte Beispiel auf die alte Eigenschaft `Player.UserId` zugreift, lässt es sich mit dem aktuellen CCK nicht kompilieren.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

An die Stelle der Eigenschaft tritt die Methode `GetUserId()`, die weiterhin die Weltberechtigung `AccessUserIdentity` voraussetzt. Die Welt muss diese Berechtigung zuerst anfragen, da das Spiel ohne sie anstelle der tatsächlichen ID eine GUID aus Nullen (`00000000-0000-0000-0000-000000000000`) zurückgibt.

### Angepasste Fassung für das aktuelle CCK [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Die angepasste Fassung ersetzt die Eigenschaft `UserId` durch die Methode `GetUserId()` und fragt die Berechtigung einmalig mit `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` an. Sobald der Spieler zustimmt, liefert `GetUserId()` die tatsächliche ID anstelle der GUID aus Nullen, und `OnWorldPermissionsChanged()` führt die Prüfung erneut aus. Lehnt der Spieler die Anfrage ab, gilt er ohne weitere Meldung als nicht freigegeben. Bei einer fehlenden oder leeren ID oder einer GUID aus Nullen endet die Prüfung vorzeitig, ohne weitere Logmeldungen zu erzeugen.

### Zugriff aus einem anderen Skript [#consuming-from-another-script]

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` hält das Ergebnis der ersten Prüfung fest, sodass andere Skripte es auslesen können, ohne in jedem Frame eine Bindung aufzurufen.

## Berechtigungen für Benutzerdaten [#permissions-reminder]

Von den gezeigten Abfragen zu Benutzerdaten setzt nur die Positivliste eine Berechtigung voraus. `NetworkManager` und `TextWall` aus Example Gimmicks World kommen ohne Berechtigung aus, weil sie `GetUsername()` aufrufen. Die Positivliste verwendet dagegen `GetUserId()`, das ohne `AccessUserIdentity` eine GUID aus Nullen liefert. Die Welt muss diese Berechtigung daher anfragen. Der gesamte Ablauf von der Anfrage bis zur Zustimmung ist unter [Weltberechtigungen](world-permissions.md) beschrieben.

## Verwandte Themen [#related]

Im [Skriptvalidator](validator.mdx) lassen sich die gezeigten Skripte darauf prüfen, welche Fehler sie mit dem aktuellen CCK auslösen. Die [API-Konventionen](api-conventions.md) erläutern, warum `Get*()`-Methoden die bisherigen Eigenschaften ablösen. Der [Versionsverlauf des CCK](changelog/index.md) führt auf, in welchen Builds sich die API geändert hat. Die hier verwendeten Spieler-, Prop- und Netzwerkereignisse sind unter [Ereignisse](events.md) dokumentiert.
