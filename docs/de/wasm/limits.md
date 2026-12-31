---
title: Grenzwerte
description: Zeit, Arbeitsspeicher, Speicherplatz und Bandbreite für WASM-Skripte in CVR, die Folgen einer Überschreitung, beschränkte Unity-Aufrufe und Möglichkeiten zur Einhaltung der Grenzwerte.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

Für jedes Skript gelten mehrere Grenzen. Dazu gehören ein Zeitlimit pro Aufruf des Skriptcodes, Schutzprüfungen für riskante Unity-Aufrufe, ein Speicherkontingent pro Welt und ein Versandbudget pro Inhalt. Diese Seite beschreibt die Grenzwerte, die sichtbaren Folgen einer Überschreitung und Möglichkeiten, innerhalb der Grenzen zu bleiben.

## Rechenbudget [#compute-budget]

Jede geladene Kopie eines Inhalts (die Welt, jedes gespawnte Prop, jeder Avatar) hat einen Zeitvorrat, den sich alle zugehörigen Behaviours teilen. Jeder Aufruf von Skriptcode beansprucht diesen Vorrat, etwa ein `Update`, ein Physik-Callback, ein Spielerereignis oder eine empfangene Nachricht. Gemessen wird die tatsächlich verstrichene Zeit vom Eintritt in den Skriptcode bis zur Rückkehr daraus, einschließlich der Zeit für darin ausgeführte Unity- und CVR-Aufrufe.

| Einstellung | Welt | Prop oder Avatar |
| --- | --- | --- |
| Voller Zeitvorrat | 10000 ms | 500 ms |
| Auffüllrate | 200 ms pro Sekunde | 50 ms pro Sekunde |
| Mindestzeitbudget pro Aufruf | 10 ms | 2 ms |
| Höchstzeitbudget pro Aufruf | 200 ms | 50 ms |

Vor jedem Aufruf wird der Zeitvorrat entsprechend der seit dem letzten Aufruf verstrichenen Zeit bis zu seiner Kapazitätsgrenze aufgefüllt. Der Aufruf darf so lange laufen, wie der Vorrat reicht, wobei stets das Mindestzeitbudget zur Verfügung steht und das Höchstzeitbudget die Obergrenze bildet. Anschließend wird die verbrauchte Zeit abgezogen. In der Praxis stehen einem Weltskript damit etwa 200 ms Rechenzeit pro Sekunde (20 %) zur Verfügung, einem Prop- oder Avatarskript etwa 50 ms (5 %). Bei höherem Verbrauch leert sich der Vorrat, sodass jeder weitere Aufruf nur noch das Mindestzeitbudget erhält.

Der erste Frame bildet eine Ausnahme. Bis zum Abschluss des ersten Physik-Frames des Inhalts kann ein Aufruf den gesamten Zeitvorrat ohne Obergrenze beanspruchen. Für die Erstellung der Behaviours, die Wiederherstellung ihrer Feldwerte und die ersten Ereignisse stehen damit bis zu 10 s in einer Welt bzw. 0,5 s in einem Prop oder Avatar zur Verfügung.

### Folgen einer Zeitüberschreitung [#what-a-call-that-runs-over-does]

Das Spiel bricht den Aufruf an der aktuellen Stelle ab und meldet im Log eine `TrapException`. Die weiteren Folgen hängen vom Zeitpunkt des Abbruchs ab.

| Zeitpunkt | Auswirkung |
| --- | --- |
| Während der Erstellung der Behaviours und der Wiederherstellung ihrer gespeicherten Feldwerte | Im Log erscheint `WasmVM threw a trap exception:` mit der Ursache. Die Skripte des Inhalts werden als abgestürzt markiert und keines seiner Behaviours erhält weitere Ereignisse. |
| Bei einem späteren Ereignis | Im Log erscheint eine `TrapException`. Das Spiel ruft den Inhalt weiterhin auf, doch ein mitten im Skriptcode unterbrochenes Modul kann den Betrieb nicht wieder aufnehmen. Jeder weitere Aufruf schlägt sofort mit einer weiteren `TrapException` fehl, sodass keines der Skripte bis zum erneuten Laden des Inhalts ausgeführt wird. Änderungen aus dem unterbrochenen Aufruf bleiben unvollständig. |

Eine unbehandelte Ausnahme im Skriptcode fängt das Spiel am Ende des Ereignisses ab, protokolliert sie und setzt die Ausführung fort (siehe [Compilerfehler und Debugging](errors-and-debugging.md#exceptions-in-your-script)). Die Skripte eines Inhalts lassen sich gezielt mit `CVRUtils.CrashVM()` aus dem Namensraum `CVR` anhalten. Im Log erscheint `Purposely crashing the WasmVM.` und keines der Behaviours dieses Inhalts erhält weitere Ereignisse. `CVRUtils` existiert nur im WASM-Build und fehlt in der CCK-Fassung der API, gegen die Unity die Skripte kompiliert. Der Aufruf muss daher innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` stehen.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Physikrate [#physics-rate]

`FixedUpdate` läuft mit einer von den üblichen 50 Schritten pro Sekunde in Unity abweichenden Rate. Das Spiel setzt `Time.fixedDeltaTime` im VR-Modus anhand der Bildwiederholrate des Headsets und im Desktop-Modus anhand des Bildratenlimits (144 ohne Limit) auf einen Wert für 30 bis 144 Schritte pro Sekunde. Bei längeren Frame-Zeiten senkt das Spiel die Rate stufenweise. Sie kann sich zwischen Spielern unterscheiden und während des Spielbetriebs ändern. Daher sollte das Skript `Time.fixedDeltaTime` auslesen und keinen festen Wert voraussetzen.

## Threads und Arbeitsspeicher [#threads-and-memory]

Skripte laufen in einem einzigen Thread. Da keine Worker-Threads verfügbar sind und `async`-Code im selben Thread weiterläuft, ermöglicht `await` keine parallele Verarbeitung.

Das Spiel legt kein eigenes Arbeitsspeicherlimit für Skripte fest. Speicher, den ein Skript zuweist, wird erst beim Entladen des Inhalts zurückgegeben, selbst wenn der Garbage Collector ihn innerhalb des Skripts freigibt. Ein einmal zugewiesenes großes Array belegt diesen Speicher somit während der gesamten Sitzung.

## Schutzprüfungen [#guards]

Das Spiel prüft die Argumente bestimmter Unity-Aufrufe, die das Spiel oder andere Inhalte beeinträchtigen könnten. Ein abgelehnter Aufruf löst im Skript eine Ausnahme mit der unten genannten Meldung aus (im Log als `InvalidOperationException` bezeichnet, siehe [Ausnahmen im Skript](errors-and-debugging.md#exceptions-in-your-script) zum Abfangen der Ausnahme). Begrenzt das Spiel einen Wert, wird er ohne Fehlermeldung angepasst. Die meisten dieser Aufrufe sind ohnehin nur in Welten verfügbar.

| Aufrufe | Grenzwert | Meldung bei Ablehnung |
| --- | --- | --- |
| Erstellen von Texturen und Render-Texturen | Höchstens 16384 Pixel pro Seite und 1 GiB pro Textur | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` oder `RenderTexture size is too large: ...` |
| Erstellen von Texturen mit `createUninitialized: true` | Nicht zulässig | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Nur IDs, die `Shader.PropertyToID` für einen Namen zurückgegeben hat, der mit `_CCK`, `_AudioTexture` oder `_Udon` beginnt | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Setzen von `Physics.gravity` oder `Physics2D.gravity` | Betrag endlich und höchstens 1000 | `Physics.gravity magnitude is capped at 1000.` (oder `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, Kosten von NavMesh-Bereichen und `NavMesh.avoidancePredictionTime` | Werte müssen endlich sein. Die Schattendistanz wird auf 0 bis 10000, die Kaskadengrenzen auf 0 bis 1 und die Vorhersagezeit auf 0 bis 60 begrenzt. | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Layer- oder Bereichsindex 0 bis 31 | `Layer index must be 0..31.` oder `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Nur Agenteneinstellungen, die von Skripten derselben Welt erstellt wurden | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Die Layer 13 bis 15 werden stets aus der Maske entfernt. | Keine, der Wert wird angepasst. |
| `AudioClip.Create` | 1 bis 8 Kanäle, 1000 bis 192000 Hz, mindestens ein Sample und höchstens 48.000.000 als Produkt aus Sampleanzahl und Kanalanzahl | `AudioClip.Create: invalid length/channels/frequency.` oder `AudioClip.Create: clip is too large to be created at runtime.` |

Audioquellen, die ein Skript mit `AddComponent` hinzufügt, werden über den Mixer des Spiels für Soundeffekte der Welt ausgegeben. `AudioSource.PlayClipAtPoint` zählt in Weltskripten als Weltaudio, in anderen Skripten als Prop-Audio.

Beim Entladen einer Welt setzt das Spiel die globalen Änderungen der Weltskripte zurück. `Time.timeScale` erhält wieder den Wert 1, die Schwerkraft den Wert `(0, -9.81, 0)` und die 2D-Layer-Kollisionsmasken sowie die Schatteneinstellungen ihre Standardwerte. Geänderte globale Shader-Eigenschaften werden zurückgesetzt, noch gehaltene temporäre Render-Texturen freigegeben und erstellte NavMesh-Daten, Links und Agenteneinstellungen entfernt.

## Dateispeicher [#file-storage]

Die vollständige API ist unter [Dateispeicher](file-storage.md) beschrieben.

| Grenzwert | Wert |
| --- | --- |
| Speicherkontingent | Der auf der Berechtigungsseite vom Spieler gewählte Wert. Bei Annahme des angeforderten Standardwerts sind es 4 MB, ohne Antwort 0. Jede gespeicherte Datei beansprucht die Größe ihrer Daten zuzüglich 129 Byte und der Länge ihres Namens. Ein Schreibzugriff über das Kontingent hinaus löst eine Ausnahme aus und schreibt keine Daten. |
| Dateien | 1000 pro Welt, einschließlich der spieleigenen Indexdatei. |
| Dateinamen | Höchstens 100 ASCII-Zeichen, ohne die in Windows-Dateinamen unzulässigen Zeichen. |
| Verfügbarkeit | Nur Weltskripte nach Freigabe von File Storage durch den Spieler. Zum Erstellen einer Datei ist im aktuellen Spiel-Build zusätzlich Read User Files erforderlich. |

## Netzwerk [#networking]

Unter [Netzwerk](networking.md) ist beschrieben, wie sich die Grenzwerte auf die Warteschlange und die Nachrichtenbündelung auswirken. Jede geladene Kopie eines Inhalts hat ein eigenes Versandbudget.

| Grenzwert | Wert | Folge bei Überschreitung |
| --- | --- | --- |
| Nachrichtengröße | 8113 Byte Nutzdaten | Die Nachricht wird beim Aufruf von `SendMessage` ohne Fehlermeldung verworfen. |
| Dauerhafte Senderate | 8 KB pro Sekunde | Nachrichten verbleiben in der Warteschlange. |
| Kurzzeitlimit | 32 KB | Nachrichten warten, bis wieder Versandbudget verfügbar ist. |
| Warteschlange | 256 KB | Neue Nachrichten werden ohne Fehlermeldung verworfen. |

## Aufwand beim ersten Build und Laden [#startup-cost]

Beim ersten CCK-Build auf einem Rechner werden das .NET SDK, das WASI SDK und das WASM-Modul des CCK in den Ordner für die CVR-Build-Werkzeuge heruntergeladen und bei späteren Builds wiederverwendet. Auch das Spiel kompiliert beim erstmaligen Laden eines Inhalts das Modul und speichert das Ergebnis im Cache. Weitere Ladevorgänge greifen auf den Cache zu und sind deutlich schneller.

## Einhaltung der Grenzwerte [#staying-inside-the-limits]

| Zu vermeiden | Auswirkungen und Alternativen |
| --- | --- |
| Lange Schleifen bei einem einzelnen Ereignis | Bei Props und Avataren beträgt die absolute Obergrenze pro Aufruf 50 ms. Bei leerem Zeitvorrat stehen 2 ms zur Verfügung. Die Arbeit sollte auf mehrere Frames verteilt werden. |
| Zuweisung großer Arrays in jedem Frame | Der Speicherverbrauch wächst und der Speicher wird nicht zurückgegeben. Arrays sollten einmal zugewiesen und wiederverwendet werden. |
| Viele Unity- oder CVR-Aufrufe je Frame und Behaviour | Jeder Aufruf erfordert einen Wechsel vom Skriptcode zum Spiel. Werte sollten zwischengespeichert und Arbeitsschritte gebündelt werden (siehe [Performance](performance.md)). |
| Abfrage aller Spieler in jedem Frame | Eine eigene Spielerliste lässt sich mit `OnPlayerJoined` und `OnPlayerLeft` aktuell halten. |
| Zustandsübertragung in jedem Frame | Der Zustand sollte bei Änderungen gesendet werden. Häufige Nachrichten sollten möglichst klein bleiben. |

## Verwandte Themen [#related]

Die Seite [Performance](performance.md) beschreibt, wie sich das Rechenbudget einhalten lässt. Unter [Laufzeitzyklus eines WASM-Skripts](runtime-lifecycle.md) ist aufgeführt, welche Aufrufe dieses Budget beanspruchen. Die Seite [Compilerfehler und Debugging](errors-and-debugging.md) zeigt die Logmeldungen bei Überschreitung der Grenzwerte.
