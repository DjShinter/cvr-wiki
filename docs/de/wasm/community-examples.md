---
title: WASM-Beispiele aus der Community
description: WASM-Projekte von CVR-Creators mit Erläuterungen zu den gezeigten Funktionen und den erforderlichen Anpassungen für das aktuelle CCK.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Die hier vorgestellten WASM-Projekte stammen von Creators aus der CVR-Testcommunity. Zu jedem Projekt ist beschrieben, welche Funktionen es demonstriert und welche Aufrufe für das aktuelle CCK 4.0.3-Preview.2-WASM geändert werden müssen. In älteren Skripten betreffen die Inkompatibilitäten meist dieselben API-Elemente. Aus Eigenschaften wurden Methoden (aus `Player.Username` beispielsweise `GetUsername()`), `BufferReaderWriter` wurde in `BufferWriter` und `BufferReader` aufgeteilt, und die Bewegung des lokalen Spielers wird jetzt über `LocalPlayer.CharacterController` gesteuert.

## Geänderte API-Aufrufe [#api-moves-to-check]

| Alte API | Aktuelle API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` oder `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Dieselben Methoden in `LocalPlayer.CharacterController` (`SetPosition` akzeptiert das Flag `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` und `Respawn()` sind weiterhin über `LocalPlayer` verfügbar.

## GB Emulator [#gb-emulator]

| Angabe | Wert |
| --- | --- |
| Welt-ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Quellcode | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM-Ordner | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` im aktuellen Spiel-Build. Die Schaltfläche Open Storage Folder auf der Berechtigungsseite der Welt öffnet diesen Ordner. |
| Bedienung | `.gb`-Dateien im obigen Ordner ablegen. Mit der Taste `Insert` im Spiel zum nächsten erkannten ROM wechseln. |

Der vollständige Game-Boy-Emulator läuft innerhalb der WASM-Skriptumgebung. Er emuliert die CPU, rendert das Bild über eine PPU und unterstützt den MBC3-Mapper sowie die Zuordnung der Joypad-Eingaben. Damit veranschaulicht er die Leistungsfähigkeit der Laufzeitumgebung.

Die ROMs werden mit `FileStorage.GetFiles()` ermittelt und als Dateien des Spielers gelesen. Dieser Zugriff ist nur in Welten möglich und setzt die Berechtigung Read User Files (`FileStorageReadRawFiles`) voraus. In `Update` wird die CPU in jedem Frame emuliert, wobei der Emulator das Zeitlimit für Welten von höchstens 200 ms pro Aufruf und etwa 200 ms pro Sekunde einhält (siehe [Grenzwerte](limits.md#compute-budget)). Das LCD-Bild wird in eine `Texture2D` gezeichnet.

Zur Zeitmessung dient `System.Diagnostics.Stopwatch`, das sich in einem Skript erfolgreich kompilieren und ausführen lässt. Der Validator meldet jedoch für `using System.Diagnostics;` weiterhin den Fehler `CVR0002`, sodass die Prüfung fehlschlägt. Wird `System.Diagnostics.Stopwatch` vollständig ausgeschrieben und auf das `using` verzichtet, entfällt diese Fehlermeldung.

Vor dem Build sind die Aufrufe anhand der obigen Tabelle zu prüfen. Die Welt muss `FileStorageApiAllowed` und `FileStorageReadRawFiles` anfragen, und beide Berechtigungen müssen erteilt werden. Der Ordnername `Assets/test_UdonProgramSources/` im Repository hat historische Gründe. Die Skripte wurden aus einer früheren Udon-Portierung (VRChat) übernommen und angepasst.

## Optime GBA [#optime-gba]

Quellcode unter https://github.com/Exterrata/CVROptimeGBA

Diese Portierung des Optime-GBA-Emulators bringt ein eigenes Verzeichnis `Proxies/` mit. Es enthält ein von Hand geschriebenes `WasmBehaviour`, ein `ExternallyVisibleAttribute` sowie Shims für die Typen (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Sie stammen aus der Zeit, bevor das CCK eigene Stubs bereitstellte.

Die mitgelieferte Datei `Proxies/WasmBehaviour.cs` leitet `TriggerScriptEvent` zur Laufzeit per Reflection weiter und benötigt deshalb die Einstellung `CCKWasmProjectDescriptor.enableReflection = true`. Dadurch wächst die kompilierte `.wasm`-Datei erheblich.

Bei der Umstellung auf das aktuelle CCK wird `Proxies/` entfernt, damit der Quellcodegenerator und die Stubs des CCK die Aufrufweiterleitung übernehmen. Das Modul wird dadurch kleiner und Reflection kann deaktiviert bleiben. Der Shim `BufferReadWriter` wird durch `BufferWriter` und `BufferReader` ersetzt. Zugriffe auf bisherige Eigenschaften im Emulatorcode (beispielsweise `player.Username`) erfolgen über die entsprechenden `Get*()`-Methoden.

Der hier vorliegende ältere Stand der Portierung muss für einen fehlerfreien Build mit dem aktuellen CCK entsprechend überarbeitet werden.

## Example Gimmicks World [#example-gimmicks-world]

| Angabe | Wert |
| --- | --- |
| Welt-ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Quellpaket | `WasmExamplesWorld.unitypackage` (benötigt ProBuilder, TextMeshPro und die neueste Version des WASM CCK) |

Die Welt protokolliert die Spielerereignisse `join`, `leave` und `respawn` und bietet einen Textchat über das Netzwerk. In einem Bereich zum Zerstören von Props werden diese angehoben, gedreht und verkleinert, bevor `Prop.Destroy()` aufgerufen wird. Ein Spielerklon stellt den lokalen Spieler wie in einem Spiegel dar. Außerdem gibt es eine Miniaturwelt (eine maßstäblich verkleinerte Welt innerhalb der Welt, deren Kamera den Maßstab ausgleicht) und einige einfache Beispiele für die Protokollierung.

Vier der sieben enthaltenen Skripte benötigen geringfügige Anpassungen für das aktuelle CCK.

### Skripte im Paket [#scripts-in-the-package]

| Skript | Status | Hinweise |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Kompatibel | Leeres Behaviour, das als Markierung dient und keine betroffenen Aufrufe enthält. |
| `NetworkManager.cs` | Anpassung erforderlich | `sender.Username` wird durch `sender.GetUsername()` ersetzt. Dafür ist keine Berechtigung erforderlich. Nur `GetUserId()` benötigt `AccessUserIdentity`. |
| `PlayerClone.cs` | Anpassung erforderlich | `LocalPlayer.GetPosition()` und `GetRotation()` sind zu `LocalPlayer.CharacterController` gewechselt. `GetPlaySpaceScale()` bleibt unverändert. |
| `PropDestroyer.cs` | Anpassung erforderlich | `prop.RootTransform` wird durch `prop.GetRootTransform()` ersetzt. |
| `SimpleLogger.cs` | Weitgehend kompatibel | `System.IO.Path.GetFileNameWithoutExtension(filePath)` verarbeitet nur die Zeichenkette und lässt sich kompilieren, allerdings meldet der Validator für `System.IO.Path` den Fehler `CVR0003`. Durch eine kleine Hilfsfunktion mit `LastIndexOf` lässt sich der Fehler beseitigen. |
| `SmallWorld.cs` | Kompatibel | Verwendet bereits `GetPlaySpaceScale()`. |
| `TextWall.cs` | Anpassung erforderlich | `player.Username` kommt an vier Stellen vor (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`) und wird jeweils durch `player.GetUsername()` ersetzt. |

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

Die Zeilen aus `PlayerClone.cs` veranschaulichen das Aufrufmuster. Die Variablennamen im Paket können abweichen. Wenn ein Skript außerdem Netzwerknachrichten mit `BufferReaderWriter` in einen Puffer schreibt, sind die zugehörigen Zeilen in der Tabelle am Seitenanfang zu beachten.

### Prüfung mit dem Sandbox-Validator [#cross-reference-against-the-sandbox-validator]

Beim Einfügen der unveränderten Datei `TextWall.cs` in den [Skriptvalidator](validator.mdx) schlägt die Kompilierung an allen vier Aufrufstellen mit dem Fehler `CS1061` ('Player' does not contain a definition for 'Username') fehl. Zusätzlich erscheint die Hinweismeldung `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Nach der Korrektur bleibt nur noch dieser Hinweis auf die Ereignisse.

## Einfache Positivliste [#simple-whitelist]

Mit diesem Muster lässt sich die Aktivierung eines GameObject oder die Ausführung eines Callbacks auf eine Liste von Benutzer-IDs beschränken. Beispiele sind Ausrüstung als Belohnung, Overlays für Administratoren oder Debug-Panels, die nur dem Entwicklungsteam angezeigt werden sollen.

### Ursprüngliches Skriptfragment (veraltet) [#original-snippet-outdated]

Das ursprünglich veröffentlichte Fragment greift auf die alte Eigenschaft `Player.UserId` zu und lässt sich daher mit dem aktuellen CCK nicht kompilieren.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Die Eigenschaft wurde durch die Methode `GetUserId()` ersetzt, die weiterhin die Weltberechtigung `AccessUserIdentity` voraussetzt. Ohne diese Berechtigung liefert das Spiel eine GUID aus Nullen (`00000000-0000-0000-0000-000000000000`) anstelle der tatsächlichen ID. Die Welt muss die Berechtigung deshalb zuerst anfragen.

### Korrigierte Fassung für das aktuelle CCK [#fixed-version-current-cck]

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

Gegenüber der ursprünglichen Fassung ist `UserId` jetzt die Methode `GetUserId()`. Nach einmaliger Anfrage über `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` liefert `GetUserId()` bei erteilter Berechtigung die tatsächliche ID anstelle der GUID aus Nullen. Sobald der Spieler die Anfrage bestätigt, setzt `OnWorldPermissionsChanged()` die Prüfung für den nächsten Frame an, da `GetUserId()` innerhalb dieses Aufrufs noch das Ergebnis der vorherigen Auswahl zurückgibt. Bei einer Ablehnung gilt der Spieler ohne weitere Meldung als nicht freigegeben. Bei einer fehlenden oder leeren ID oder einer GUID aus Nullen endet die Prüfung vorzeitig, ohne wiederholt Logmeldungen zu erzeugen.

### Zugriff aus einem anderen Skript [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` hält das Prüfergebnis fest. Andere Skripte können es dadurch mit geringem Aufwand in jedem Frame abfragen, bis die Antwort vorliegt.

## Erforderliche Berechtigungen [#permissions-reminder]

Nur die Positivliste setzt eine Berechtigung voraus. Die Skripte `NetworkManager` und `TextWall` aus Example Gimmicks World rufen `GetUsername()` auf, wofür keine Berechtigung erforderlich ist. Die Positivliste verwendet `GetUserId()`, das `AccessUserIdentity` benötigt. Ohne diese Berechtigung liefert die Methode eine GUID aus Nullen, weshalb die Welt das entsprechende Flag anfragen muss. Unter [Weltberechtigungen](world-permissions.md) sind die Anzeige für den Spieler, die Möglichkeit zur teilweisen Zustimmung und das erneute Testen der Anfrage beschrieben.

## Verwandte Themen [#related]

Im [Skriptvalidator](validator.mdx) lassen sich die oben gezeigten Skripte darauf prüfen, welche Fehler mit dem aktuellen CCK auftreten. Die [API-Konventionen](api-conventions.md) erläutern, warum aus Eigenschaften `Get*()`-Methoden wurden. Der [Versionsverlauf des CCK](changelog/index.md) zeigt den Zeitpunkt der jeweiligen API-Änderungen. Die oben verwendeten Spieler-, Prop- und Netzwerkereignisse sind unter [Ereignisse](events.md) beschrieben.
