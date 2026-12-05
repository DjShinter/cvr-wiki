---
title: Beispiele aus der Community
description: WASM-Projekte aus der CVR-Community mit Hinweisen dazu, was sie zeigen und welche Änderungen das aktuelle CCK erfordert.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Creator aus der CVR-Testcommunity haben diese WASM-Projekte geteilt. Hier siehst du, was jedes Projekt zeigt und welche Aufrufe du für das aktuelle CCK 4.0.3-Preview.2-WASM anpassen musst. Bei älteren Skripten sind meist dieselben Stellen betroffen. Aus Eigenschaften wurden Methoden (`Player.Username` heißt jetzt `GetUsername()`), `BufferReaderWriter` wurde in `BufferWriter` und `BufferReader` aufgeteilt und die Bewegung des lokalen Spielers steuerst du jetzt über `LocalPlayer.CharacterController`.

## Geänderte API-Aufrufe

| Früher | Heute |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` oder `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | dieselben Methoden auf `LocalPlayer.CharacterController` (`SetPosition` nimmt ein `updateGround`-Flag entgegen) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` und `Respawn()` bleiben auf `LocalPlayer`.

## GB Emulator

| Feld | Wert |
| --- | --- |
| Welt-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Quellcode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-Ordner | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Bedienung | Lege `.gb`-Dateien in den oben angegebenen Ordner. Drück im Spiel `Insert`, um zum nächsten gefundenen ROM zu wechseln. |

In WASM läuft hier ein vollständiger Game-Boy-Emulator. Er emuliert die CPU, rendert über eine nachgebildete PPU und unterstützt den MBC3-Mapper sowie die Zuordnung der Joypad-Eingaben. Daran siehst du, was sich mit der Laufzeit umsetzen lässt.

Der Emulator findet ROMs über `FileStorage.GetFiles()` und liest den Rohinhalt der Dateien. Das ist nur in Welten möglich und erfordert die Berechtigung `FileStorageReadRawFiles`. In `Update` wird die CPU in jedem Frame emuliert, ohne das Epoch-Budget pro Aufruf zu überschreiten (im aktuellen Spielbuild 50 ms für Welt-VMs). Das LCD-Bild landet in einer `Texture2D`.

Für die Zeitmessung verwendet der Emulator `System.Diagnostics.Stopwatch`. Der Validator führt `System.Diagnostics` wegen `Process` als verbotenen Namensraum. Wenn du daraus nur `Stopwatch` zur Zeitmessung verwendest, kannst du die Warnung ignorieren.

Geh vor dem Build die geänderten API-Aufrufe oben durch. Die Welt muss `FileStorageApiAllowed` und `FileStorageReadRawFiles` anfragen, und beide Berechtigungen müssen erteilt sein. Der Ordnername `Assets/test_UdonProgramSources/` im Repository stammt noch von einer älteren Udon-Portierung für VRChat, aus der die Skripte übernommen wurden.

## Optime GBA

Quellcode unter https://github.com/Exterrata/CVROptimeGBA

Dies ist eine Portierung des Optime-GBA-Emulators. Im eigenen Ordner `Proxies/` bringt sie ein von Hand geschriebenes `WasmBehaviour`, ein `ExternallyVisibleAttribute` und Typ-Shims (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`) mit. Sie entstanden, bevor es im CCK eigene Stubs gab.

Die enthaltene Datei `Proxies/WasmBehaviour.cs` leitet `TriggerScriptEvent` per Reflection zur Laufzeit weiter. Dafür braucht sie `CCKWasmProjectDescriptor.enableReflection = true`, wodurch die kompilierte `.wasm`-Datei deutlich größer wird.

Wenn du die Portierung an das aktuelle CCK anpasst, lösch `Proxies/` und überlass das Weiterleiten der Aufrufe dem Quellcodegenerator und den Stubs des CCK. So bleibt Reflection aus und das Modul wird kleiner. Ersetze den Shim `BufferReadWriter` durch `BufferWriter` und `BufferReader`. Stell im Emulatorcode die Zugriffe auf alte Eigenschaften wie `player.Username` auf die `Get*()`-Methoden um.

Der veröffentlichte Stand ist älter und lässt sich erst nach diesen Änderungen mit dem aktuellen CCK fehlerfrei bauen.

## Example Gimmicks World

| Feld | Wert |
| --- | --- |
| Welt-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Quellpaket | `WasmExamplesWorld.unitypackage` (benötigt ProBuilder, TextMeshPro und das neueste WASM CCK) |

Die Welt protokolliert die Spielerereignisse `join`, `leave` und `respawn` und hat einen Textchat übers Netzwerk. In einer Zone werden Props angehoben, gedreht und verkleinert, bevor `Prop.Destroy()` sie entfernt. Ein Spielerklon stellt den lokalen Spieler wie in einem Spiegel dar. Außerdem gibt es eine Miniaturwelt innerhalb der Welt mit einer Kamera, die den Maßstab ausgleicht, und ein paar einfache Beispiele fürs Logging.

Vier der sieben Skripte im Paket brauchen kleine Änderungen für das aktuelle CCK.

### Skripte im Paket

| Skript | Status | Hinweise |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Funktioniert | Ein leeres Marker-Behaviour ohne API-Aufrufe. |
| `NetworkManager.cs` | Änderung nötig | Ersetze `sender.Username` durch `sender.GetUsername()`. Dafür brauchst du keine Berechtigung. `AccessUserIdentity` ist nur für `GetUserId()` nötig. |
| `PlayerClone.cs` | Änderung nötig | `LocalPlayer.GetPosition()` und `GetRotation()` liegen jetzt auf `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` ist unverändert. |
| `PropDestroyer.cs` | Änderung nötig | Ersetze `prop.RootTransform` durch `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Funktioniert weitgehend | `System.IO.Path.GetFileNameWithoutExtension(filePath)` verarbeitet nur eine Zeichenkette. Der Validator meldet `System.IO.Path` trotzdem als verboten. Eine kleine Hilfsfunktion mit `LastIndexOf` beseitigt die Warnung. |
| `SmallWorld.cs` | Funktioniert | Verwendet bereits `GetPlaySpaceScale()`. |
| `TextWall.cs` | Änderung nötig | `player.Username` steht an vier Stellen (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Ersetze es überall durch `player.GetUsername()`. |

### Nötige Änderungen für das aktuelle CCK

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

Die Zeilen zu `PlayerClone.cs` zeigen, wie der Aufruf aussieht. Die Variablennamen im Paket können abweichen. Wenn ein Skript auch Netzwerknachrichten mit `BufferReaderWriter` packt, übernimm dafür die Änderungen für Puffer aus der Tabelle am Seitenanfang.

### Prüfung mit dem Sandbox-Validator

Fügst du die unveränderte Datei `TextWall.cs` in den [Skriptvalidator](validator.mdx) ein, meldet er `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Nach der Änderung bleibt nur diese Infozeile zu den Ereignissen übrig.

## Einfache Positivliste

Mit diesem Muster machst du ein GameObject oder einen Rückruf von einer Liste mit Benutzer-IDs abhängig. So kannst du etwa Ausrüstung als Belohnung freischalten, Overlays fürs Admin-Team einblenden oder Debug-Panels für das Entwicklungsteam sichtbar machen.

### Ursprünglicher Code (veraltet)

Das ursprünglich veröffentlichte Beispiel verwendet noch die Eigenschaft `Player.UserId`. Mit dem aktuellen CCK kompiliert es deshalb nicht.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Die Eigenschaft wurde durch `GetUserId()` ersetzt. Die Methode setzt weiterhin die Weltberechtigung `AccessUserIdentity` voraus. Ohne diese Berechtigung gibt das Spiel eine GUID aus lauter Nullen (`00000000-0000-0000-0000-000000000000`) zurück. Damit du die echte ID erhältst, muss die Welt die Berechtigung zuerst anfragen.

### Korrigierte Fassung (aktuelles CCK)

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

Aus der Eigenschaft `UserId` ist die Methode `GetUserId()` geworden. Ein Aufruf von `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` genügt, um die Berechtigung anzufragen. Stimmen Spieler zu, liefert `GetUserId()` die echte ID und `OnWorldPermissionsChanged()` führt die Prüfung erneut aus. Bei einer Ablehnung gilt der Spieler ohne weitere Meldung als nicht in der Positivliste enthalten. Fehlt die ID, ist sie leer oder besteht sie nur aus Nullen, endet die Prüfung frühzeitig und ohne zusätzliche Logmeldungen.

### Verwendung in einem anderen Skript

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

`Whitelist.IsWhitelisted` speichert das Ergebnis der ersten Prüfung zwischen. Andere Skripte können es dadurch auslesen, ohne in jedem Frame eine Bindung aufzurufen.

## Berechtigungen

Von diesen Skriptmustern für Spielerabfragen braucht nur die Positivliste eine Berechtigung. `NetworkManager` und `TextWall` aus Example Gimmicks World rufen `GetUsername()` auf, was ohne Berechtigung funktioniert. Die Positivliste verwendet `GetUserId()`. Dafür muss die Welt `AccessUserIdentity` anfragen, sonst bekommst du eine GUID aus lauter Nullen. Unter [Weltberechtigungen](world-permissions.md) findest du den gesamten Ablauf von der Anfrage bis zur Zustimmung.

## Siehe auch

Füge eines der Skripte oben in den [Skriptvalidator](validator.mdx) ein, um zu sehen, welche Fehler es mit dem aktuellen CCK gibt. Die [API-Konventionen](api-conventions.md) erklären, warum aus Eigenschaften `Get*()`-Methoden wurden. Im [Versionsverlauf des CCK](changelog/index.md) siehst du, wann sich die APIs geändert haben. Unter [Ereignisse](events.md) sind die hier verwendeten Spieler-, Prop- und Netzwerkereignisse beschrieben.
