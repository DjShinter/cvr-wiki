---
title: Grenzwerte
description: Wie viel Zeit, Arbeitsspeicher, Speicherplatz und Bandbreite ein WASM-Skript in CVR bekommt, welche Unity-Aufrufe begrenzt werden und welche WASM-Funktionen deaktiviert sind.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Jeder Skriptaufruf erhält ein Zeitlimit in Millisekunden aus dem Zeitvorrat seiner VM. Bei einer Welt sind es pro Aufruf 10 bis 200 ms aus einem Vorrat von 10 s, bei Props und Avataren 2 bis 50 ms aus einem Vorrat von 0,5 s. Überschreitet ein Aufruf das Zeitlimit, bricht ihn ein Trap ab. Schutzklassen begrenzen außerdem riskantere Unity-Aufrufe. Der Dateispeicher hat standardmäßig ein Speicherkontingent von 4 MB pro Welt, und der Netzwerkverkehr ist auf 8 KB/s pro VM begrenzt.

## Rechenbudget

Die Logik steht in `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). Die Kopie der Klasse im CCK verwendet die unten aufgeführten lokalen Variablen.

Jede `WasmVM` verwaltet einen Zeitvorrat in Millisekunden. Vor einem Aufruf füllt die VM den Vorrat entsprechend der seit dem letzten Aufruf verstrichenen Zeit bis zur Obergrenze auf. Als Budget für den Aufruf nimmt sie den aktuellen Vorrat und begrenzt ihn auf einen Mindest- und einen Höchstwert. Nach der Rückkehr zieht sie die tatsächlich verbrauchte Zeit vom Vorrat ab.

| Einstellung | VM einer Welt | VM eines Props oder Avatars |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms pro Sekunde | 50 ms pro Sekunde |
| `minEpochTime` (Mindestwert pro Aufruf) | 10 ms | 2 ms |
| `maxEpochTime` (Höchstwert pro Aufruf) | 200 ms | 50 ms |

In der Praxis kann ein Weltskript im Schnitt 200 ms Rechenzeit pro Sekunde nutzen (20 %), ein Prop- oder Avatarskript 50 ms pro Sekunde (5 %). Verbrauchst du mehr, leert sich der Vorrat und spätere Aufrufe bekommen nur noch den Mindestwert. Nach dem ersten Frame bleibt jeder einzelne Aufruf innerhalb dieser Grenzen. Selbst bei leerem Vorrat bekommt er den Mindestwert.

Für den ersten Frame gelten die Grenzen noch nicht. Bis zur ersten vollständig abgeschlossenen Zustellung von `PostFixedUpdate` steht der gesamte Vorrat als Budget zur Verfügung. Eine frisch gestartete VM beginnt mit vollem Vorrat, sodass die Einrichtung (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) und die Ereignisse des ersten Frames bis zu 10 s bei einer Welt oder 0,5 s bei einem Prop oder Avatar nutzen können. Für das Budget zählt die tatsächlich verstrichene Zeit vom Eintritt in den Gast bis zur Rückkehr. Auch die Zeit in Hostbindungen geht davon ab.

Der Thread `WasmEpochTimer` in `WasmManager` wartet, bis das Budget abgelaufen ist, und ruft dann `Engine.IncrementEpoch()` auf. Die Epochenfrist des Stores beträgt 1 Epoche, deshalb löst der Gast bei seiner nächsten Epochenprüfung einen Trap aus.

### Was bei einem Trap passiert

Die Folgen hängen davon ab, wann der Trap auftritt. Während der Einrichtung (`CreateInstance` oder `DeserializeInstance`) fängt die VM die `TrapException` ab, schreibt sie ins Log und setzt `IsCrashed = true`. Danach bekommt die VM keine weiteren Ereignisse.

Bei der Zustellung von Ereignissen (`Update`, Physikereignisse, Spielereignisse und Skriptereignisse) fängt `WasmVM` den Trap in diesem Spielbuild nicht ab. Die Ausnahme landet im Unity-Log und die VM erhält weiterhin Ereignisse. Überschreitet ein Skript in jedem Frame das Budget, löst es also auch in jedem Frame einen Trap aus.

Wenn du eine VM gezielt stoppen willst, markierst du sie mit `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) als abgestürzt.

### Variable FixedUpdate-Rate

In CVR richtet sich `Time.fixedDeltaTime` nach der Bildwiederholrate des Benutzers. Der Wert kann daher von Client zu Client variieren. Lies `Time.fixedDeltaTime` aus, denn der Unity-Standardwert `0.02` gilt hier nicht allgemein.

## WASM-Funktionsflags

`WasmManager.Awake()` legt diese Einstellungen fest.

| Funktion | Einstellung |
| --- | --- |
| Epochenunterbrechung | Aktiviert |
| Referenztypen | Aktiviert |
| Mehrere Rückgabewerte | Aktiviert |
| Bulk-Memory-Operationen | Aktiviert |
| Debug-Informationen | Aktiviert |
| SIMD | Aktiviert |
| WASM-Ausnahmen | Aktiviert (`WithWasmExceptions(true)` in der Konfiguration von `CVR.Wasmtime`) |
| Threads | Nicht aktiviert |

## Arbeitsspeicher

Es ist weder ein Speicherlimit noch ein Limiter für den Store konfiguriert. Es gelten die Standardwerte von Wasmtime. Wenn `memory.grow` unkontrolliert Speicher anfordert, setzen nur Wasmtime selbst und der Hostprozess Grenzen.

## Schutzklassen

Die generierten Bindungen leiten mehrere Unity-Member über Schutzklassen im Namensraum `WasmScripting` (das CCK liefert Kopien davon mit). Bei einem Verstoß lösen sie eine `InvalidOperationException` aus, die dein Skript als gewöhnliche Ausnahme empfängt.

| Schutzklasse | Was sie prüft und begrenzt |
| --- | --- |
| `WasmTextureGuards` | Pro Achse sind höchstens 16384 Pixel erlaubt. Eine Textur oder Render-Textur darf höchstens 1 GiB belegen. Das Erstellen uninitialisierter Texturen (`createUninitialized: true`) wird abgewiesen. Texturen aus `RenderTexture.GetTemporary` werden erfasst und beim Entladen der Welt freigegeben. |
| `WasmShaderGuards` | `Shader.SetGlobal*` akzeptiert nur Eigenschafts-IDs aus `Shader.PropertyToID`, deren Namen mit `_CCK`, `_AudioTexture` oder `_Udon` beginnen. Gesetzte globale Shader-Eigenschaften werden beim Entladen der Welt zurückgesetzt. |
| `WasmGlobalStateGuards` | Der Betrag von `Physics.gravity` und `Physics2D.gravity` ist auf 1000 begrenzt. Die Schattendistanz liegt zwischen 0 und 10000, die Grenzen der Schattenkaskaden zwischen 0 und 1. Die Werte müssen endlich sein. Von Skripten erzeugte NavMesh-Daten, Links und Agenteneinstellungen werden erfasst. |
| `WasmEngineGuards` | `Light.cullingMask` entfernt immer die Layer 13 bis 15 (Maske `57344`). `AudioClip.Create` verlangt 1 bis 8 Kanäle, 1000 bis 192000 Hz und höchstens 48.000.000 Samples multipliziert mit der Kanalzahl. `AddComponent<AudioSource>` leitet die Audioquelle an die SFX-Mixergruppe der Welt weiter. `Destroy` entfernt das Objekt aus der Liste der Objekte, die beim Entladen des Inhalts aufgeräumt werden. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` und ähnliche Aufrufe geben Standardwerte zurück, solange `WasmInputGate.BlockInput` gesetzt ist. |

Beim Entladen einer Welt ruft `WorldManager` die Methode `WasmGlobalStateGuards.RestoreAll()` auf. Dadurch wird `Time.timeScale` auf 1 und die Schwerkraft auf `(0, -9.81, 0)` zurückgesetzt. Die Methode stellt auch die 2D-Layer-Kollisionsmasken und die Schatteneinstellungen wieder her und entfernt alle vom Skript erzeugten NavMesh-Daten, Links und Agenteneinstellungen.

Die meisten dieser Member sind ohnehin nur für Welten verfügbar. Die Liste findest du unter [Architektur](architecture.md#what-only-the-world-linker-has).

## Dateispeicher

Die vollständige API findest du unter [Dateispeicher](file-storage.md). Die folgenden Grenzen gelten für die Nutzung.

| Grenze | Wert |
| --- | --- |
| Standardkontingent | `4194304` Byte (4 MB) pro Welt (`WorldPermissions.FileStorageStorageLimit`). Der Benutzer kann das Speicherkontingent auf der Seite für Weltberechtigungen ändern. |
| Berechtigung | Erfordert die Weltberechtigung `FileStorageApiAllowed`. Die API ist nur im Welt-Linker verfügbar. Zum Anlegen einer Datei brauchst du im aktuellen Spielbuild zusätzlich `FileStorageReadRawFiles`. |
| Dateinamen und Dateianzahl | `MaxFileNameCharacterLimit` beträgt 100 Zeichen und `MaxFileLimit` 1000 Dateien (`FileStorageManager`). Zeichen aus `Path.GetInvalidFileNameChars()` werden vor der Längenprüfung entfernt. |

## Netzwerk

Die Konstanten stammen aus `WasmNetworkManager`. Unter [Netzwerk](networking.md) liest du, wie die Warteschlange und das Bündeln von Nachrichten sie nutzen.

| Konstante | Wert | Bedeutung |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Dauerhafte Senderate pro VM. Der Zähler für gesendete Bytes sinkt mit dieser Rate. |
| `MaxBytesSendSpike` | 32768 | Ein Nachrichtenbündel wird zurückgehalten, solange es den Zähler über diesen Wert treiben würde. |
| `MaxBytesQueued` | 262144 | Nachrichten werden verworfen, wenn die Warteschlange der VM dadurch diesen Wert überschreiten würde. |
| `MaxBatchBytes` | 8128 | Maximale Größe eines Nachrichtenbündels. Eine einzelne Nachricht muss mit 15 Byte Headern hineinpassen. Nutzdaten über 8113 Byte werden daher verworfen. |

## Aufwand beim ersten Start

Beim ersten CCK-Build auf einem Rechner lädt das CCK das .NET SDK, das WASI SDK und das WASM-Modul des CCK in den Ordner für die CVR-Build-Werkzeuge. Spätere Builds verwenden diese Dateien wieder. Der Client geht ähnlich vor. Beim ersten Laden kompiliert er das Modul und legt eine serialisierte Kopie im Cache ab. Bei späteren Ladevorgängen deserialisiert er diese Kopie, was deutlich schneller geht.

## Was du vermeiden solltest

| Vermeide | Warum und was du stattdessen tun kannst |
| --- | --- |
| Lange Schleifen in einem einzelnen Ereignis | Props und Avatare bekommen höchstens 50 ms pro Aufruf. Ist der Zeitvorrat leer, bleiben dir 2 ms. |
| Große Arrays in jedem Frame anlegen | Der Gastspeicher wächst und schrumpft nie. |
| Viele Hostaufrufe pro Frame und Behaviour | Jeder Aufruf wechselt zum Host. Halte Werte im Cache und bündle die Arbeit. |
| Jeden Spieler in jedem Frame abfragen | Führe mit `OnPlayerJoined` und `OnPlayerLeft` eine eigene Liste. |

## Quelle

| Typ | Zuständigkeit |
| --- | --- |
| `WasmVM` | Zeitvorrat und Umgang mit Traps. |
| `WasmManager` | Funktionsflags und der Thread für den Epochentimer. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Schutzklassen. |
| `WasmNetworkManager` | Netzwerkkonstanten. |
| `FileStorageManager` | Grenzen für Dateianzahl und Dateinamen. |

## Siehe auch

Unter [Architektur](architecture.md) erfährst du, wo der Timer und die Linker sitzen. Der [Laufzeitzyklus](runtime-lifecycle.md) zeigt, welche Aufrufe Rechenzeit aus dem Vorrat verbrauchen. Unter [Performance](performance.md) findest du Hinweise, wie du im Budget bleibst.
