---
title: Grenzwerte
description: Grenzen für Rechenzeit, Arbeitsspeicher, Speicherplatz und Bandbreite von WASM-Skripten in CVR, Beschränkungen für Unity-Aufrufe und deaktivierte WASM-Funktionen.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Für jeden Aufruf eines Skripts gilt ein Zeitlimit in Millisekunden, das sich aus dem Zeitvorrat der jeweiligen VM ergibt. Weltskripte erhalten pro Aufruf 10 bis 200 ms aus einem Vorrat von 10 s, bei Props und Avataren sind es 2 bis 50 ms aus einem Vorrat von 0,5 s. Überschreitet ein Aufruf das Zeitlimit, wird er durch einen Trap abgebrochen. Schutzklassen schränken außerdem Unity-Aufrufe ein, die mit größeren Risiken verbunden sind. Das Speicherkontingent beträgt standardmäßig 4 MB pro Welt, der Netzwerkverkehr ist auf 8 KB/s pro VM begrenzt.

## Rechenbudget [#compute-budget]

Die Zeitmessung ist in `WasmScripting.WasmVM` implementiert (`StartEpochTimer`, `StopEpochTimer`). Die CCK-Fassung dieser Klasse verwendet die in der Tabelle genannten lokalen Variablen.

Jede `WasmVM` führt einen Zeitvorrat in Millisekunden, den sie vor einem Aufruf entsprechend der seit dem letzten Aufruf verstrichenen Zeit bis zu seiner Kapazitätsgrenze auffüllt. Aus dem verfügbaren Vorrat ergibt sich das Rechenbudget des nächsten Aufrufs, für das ein Mindest- und ein Höchstwert gelten. Nach der Rückkehr aus dem Aufruf zieht die VM die tatsächlich verstrichene Zeit vom Vorrat ab.

| Einstellung | Welt-VM | VM für ein Prop oder einen Avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms pro Sekunde | 50 ms pro Sekunde |
| `minEpochTime` (Untergrenze pro Aufruf) | 10 ms | 2 ms |
| `maxEpochTime` (Obergrenze pro Aufruf) | 200 ms | 50 ms |

Von jeder Sekunde können Weltskripte im Mittel 200 ms (20 %) für ihre Ausführung nutzen, Prop- und Avatarskripte 50 ms (5 %). Beansprucht ein Skript mehr Zeit, als nachgefüllt wird, leert sich der Vorrat, bis spätere Aufrufe nur noch das Mindestbudget erhalten. Sobald der erste Frame abgeschlossen ist, liegt das Rechenbudget jedes einzelnen Aufrufs zwischen den genannten Grenzen. Der Mindestwert gilt auch bei leerem Vorrat.

Bis die erste Zustellung von `PostFixedUpdate` abgeschlossen ist, dient der gesamte verfügbare Zeitvorrat als Rechenbudget, ohne die sonst geltenden Grenzen pro Aufruf. Da eine neu gestartete VM mit vollem Vorrat beginnt, stehen für die Einrichtung (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) und die Ereignisse des ersten Frames bis zu 10 s bei einer Welt oder 0,5 s bei einem Prop oder Avatar zur Verfügung. Zum Rechenbudget zählt die gesamte Zeit vom Eintritt in den Gast bis zur Rückkehr, einschließlich der Zeit in Hostbindungen.

Die Zeitgrenze setzt der Thread `WasmEpochTimer` in `WasmManager` durch, indem er nach Ablauf des Rechenbudgets `Engine.IncrementEpoch()` aufruft. Da die Epochenfrist des Stores eine Epoche beträgt, löst der Gast bei der nächsten Epochenprüfung einen Trap aus.

### Auswirkungen eines Traps [#what-a-trap-does]

Die Folgen eines Traps hängen vom Zeitpunkt ab. Tritt er während der Einrichtung auf (`CreateInstance` oder `DeserializeInstance`), fängt die VM die `TrapException` ab, protokolliert sie und setzt `IsCrashed = true`. Eine so als abgestürzt markierte VM erhält keine weiteren Ereignisse.

Tritt der Trap bei der Zustellung eines Ereignisses auf (`Update`, Physikereignisse, Spielereignisse oder Skriptereignisse), fängt `WasmVM` ihn in diesem Spiel-Build nicht ab. Unity protokolliert die Ausnahme, während die VM weiterhin Ereignisse erhält. Ein Skript, das sein Rechenbudget in jedem Frame überschreitet, löst deshalb auch in jedem Frame einen Trap aus.

Zum gezielten Anhalten einer VM lässt sie sich mit `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) als abgestürzt markieren.

### Clientabhängige FixedUpdate-Rate [#variable-fixedupdate-rate]

Da sich `Time.fixedDeltaTime` in CVR nach der Bildwiederholrate des jeweiligen Displays richtet, kann der Wert je nach Client variieren. Maßgeblich ist daher der aus `Time.fixedDeltaTime` ausgelesene Wert, der vom Unity-Standardwert `0.02` abweichen kann.

## Einstellungen für WASM-Funktionen [#wasm-feature-flags]

`WasmManager.Awake()` konfiguriert die folgenden WASM-Funktionen.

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

## Arbeitsspeicher [#memory]

Da weder eine Speicherobergrenze noch eine Ressourcenbegrenzung für den Store konfiguriert ist, gelten die Standardeinstellungen von Wasmtime. Ein unkontrolliertes Anwachsen des Speichers durch `memory.grow` wird daher nur durch die Grenzen von Wasmtime und des Hostprozesses beschränkt.

## Schutzklassen [#guards]

Die generierten Bindungen leiten Zugriffe auf mehrere Elemente der Unity-API über Schutzklassen im Namensraum `WasmScripting`, die auch im CCK enthalten sind. Schlägt eine der Schutzprüfungen fehl, löst sie eine `InvalidOperationException` aus, die das Skript als gewöhnliche Ausnahme erhält.

| Schutzklasse | Prüfungen und Beschränkungen |
| --- | --- |
| `WasmTextureGuards` | Texturen und Render-Texturen dürfen pro Achse höchstens 16384 Pixel messen und jeweils höchstens 1 GiB belegen. Das Erstellen von Texturen ohne Initialisierung (`createUninitialized: true`) wird abgewiesen. Die Schutzklasse erfasst die von `RenderTexture.GetTemporary` zurückgegebenen Texturen und gibt sie beim Entladen der Welt frei. |
| `WasmShaderGuards` | `Shader.SetGlobal*` akzeptiert ausschließlich IDs, die `Shader.PropertyToID` für Eigenschaftsnamen zurückgibt, die mit `_CCK`, `_AudioTexture` oder `_Udon` beginnen. Auf diese Weise gesetzte globale Shader-Eigenschaften werden beim Entladen der Welt zurückgesetzt. |
| `WasmGlobalStateGuards` | Die Schutzklasse begrenzt den Betrag von `Physics.gravity` und `Physics2D.gravity` auf 1000, die Schattendistanz auf 0 bis 10000 und die Grenzen der Schattenkaskaden auf 0 bis 1. Die Werte müssen endlich sein. Außerdem erfasst sie die von Skripten erzeugten NavMesh-Daten, NavMesh-Links und Einstellungen für NavMesh-Agenten. |
| `WasmEngineGuards` | Bei `Light.cullingMask` werden die Layer 13 bis 15 stets aus der Layermaske entfernt (Bitmaske `57344`). `AudioClip.Create` erlaubt 1 bis 8 Kanäle und 1000 bis 192000 Hz, wobei das Produkt aus Samplezahl und Kanalzahl höchstens 48.000.000 betragen darf. `AddComponent<AudioSource>` weist die Audioquelle der SFX-Mixergruppe der Welt zu. `Destroy` streicht das Objekt aus der Liste für die Bereinigung beim Entladen des Inhalts. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` und vergleichbare Aufrufe liefern ihre Standardwerte, solange die Eingabe über `WasmInputGate.BlockInput` gesperrt ist. |

Wenn eine Welt entladen wird, ruft `WorldManager` die Methode `WasmGlobalStateGuards.RestoreAll()` auf, die `Time.timeScale` auf 1 und die Schwerkraft auf `(0, -9.81, 0)` zurücksetzt. Die Methode stellt außerdem die Layermasken für 2D-Kollisionen und die Schatteneinstellungen wieder her und entfernt sämtliche vom Skript erzeugten NavMesh-Daten, NavMesh-Links und Einstellungen für NavMesh-Agenten.

Die meisten API-Elemente mit Schutzprüfung sind nur in Welten verfügbar. Welche das sind, ist unter [Architektur](architecture.md#what-only-the-world-linker-has) aufgeführt.

## Dateispeicher [#file-storage]

Die vollständige API ist unter [Dateispeicher](file-storage.md) dokumentiert. Für ihre Nutzung gelten die folgenden Grenzen.

| Grenze | Wert |
| --- | --- |
| Standardkontingent | Pro Welt sind `4194304` Byte (4 MB) vorgesehen (`WorldPermissions.FileStorageStorageLimit`). Auf der Seite für Weltberechtigungen kann der Benutzer das Speicherkontingent ändern. |
| Berechtigung | Die API ist nur im Welt-Linker gebunden und setzt die Weltberechtigung `FileStorageApiAllowed` voraus. Zum Anlegen einer Datei ist im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles` erforderlich. |
| Länge der Dateinamen und Anzahl der Dateien | `MaxFileNameCharacterLimit` begrenzt Dateinamen auf 100 Zeichen und `MaxFileLimit` die Anzahl auf 1000 Dateien (`FileStorageManager`). Vor der Längenprüfung werden die von `Path.GetInvalidFileNameChars()` gemeldeten Zeichen entfernt. |

## Netzwerk [#networking]

Die folgenden Konstanten sind in `WasmNetworkManager` definiert. Wie sie die Warteschlange und das Bündeln von Nachrichten steuern, ist unter [Netzwerk](networking.md) beschrieben.

| Konstante | Wert | Bedeutung |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Dauerhaft mögliche Senderate pro VM. Der Zähler für gesendete Bytes wird mit dieser Rate heruntergezählt. |
| `MaxBytesSendSpike` | 32768 | Ein Nachrichtenbündel bleibt in der Warteschlange, solange sein Versand den Zähler über diese Grenze anheben würde. |
| `MaxBytesQueued` | 262144 | Eine Nachricht wird verworfen, wenn sie die Warteschlange der VM über diese Grenze anwachsen ließe. |
| `MaxBatchBytes` | 8128 | Maximale Größe eines Nachrichtenbündels. Da eine einzelne Nachricht mitsamt 15 Byte für die Header in das Bündel passen muss, werden Nachrichten mit mehr als 8113 Byte Nutzdaten verworfen. |

## Aufwand beim ersten Build und Laden [#startup-cost]

Beim ersten CCK-Build auf einem Rechner werden das .NET SDK, das WASI SDK und das WASM-Modul des CCK in den Ordner für die CVR-Build-Werkzeuge heruntergeladen, damit sie für spätere Builds verfügbar sind. Auch der Client verwendet bereits erstellte Daten erneut. Beim ersten Laden kompiliert er das Modul und legt eine serialisierte Kopie im Cache ab, die er bei weiteren Ladevorgängen deutlich schneller deserialisieren kann.

## Typische Ursachen für hohe Skriptlast [#things-to-avoid]

| Vorgehensweise | Auswirkungen und Alternativen |
| --- | --- |
| Lange Schleifen bei einem einzelnen Ereignis | Ein Aufruf in einem Prop oder Avatar erhält höchstens 50 ms. Bei leerem Zeitvorrat sinkt das Rechenbudget auf 2 ms. |
| Neue große Arrays in jedem Frame | Der Gastspeicher kann wachsen, wird aber nicht wieder kleiner. |
| Viele Hostaufrufe je Frame und Behaviour | Da jeder Aufruf einen Wechsel zum Host erfordert, empfiehlt es sich, Werte zwischenzuspeichern und Arbeitsschritte zu bündeln. |
| Abfrage aller Spieler in jedem Frame | Eine eigene Spielerliste lässt sich mit `OnPlayerJoined` und `OnPlayerLeft` aktuell halten. |

## Referenztypen [#source]

| Typ | Zuständigkeit |
| --- | --- |
| `WasmVM` | Verwaltung des Zeitvorrats und Behandlung von Traps |
| `WasmManager` | Einstellungen für WASM-Funktionen und Thread für den Epochentimer |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Schutzklassen für Zugriffe auf die Unity-API |
| `WasmNetworkManager` | Konstanten für die Nachrichtenübertragung |
| `FileStorageManager` | Grenzen für die Anzahl der Dateien und die Länge ihrer Namen |

## Verwandte Themen [#related]

Die Seite [Architektur](architecture.md) ordnet den Timer und die Linker in die Laufzeitumgebung ein. Unter [Laufzeitzyklus](runtime-lifecycle.md) ist aufgeführt, welche Aufrufe den Zeitvorrat beanspruchen. Die Seite [Performance](performance.md) beschreibt, wie sich das Rechenbudget einhalten lässt.
