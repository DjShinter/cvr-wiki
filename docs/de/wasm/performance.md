---
title: Performance
description: "ChilloutVR-WASM-Skripte optimieren: Kosten von Spielaufrufen, Zwischenspeicherung und Bündelung, Vermeidung von Speicherzuweisungen pro Frame und Messung."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Reiner C#-Code innerhalb eines Skripts läuft schnell. Zeit kostet vor allem jeder Aufruf, der aus dem Skript an Unity oder CVR geht. Daher lässt sich die Performance vor allem durch drei Maßnahmen verbessern: gelesene Werte zwischenspeichern, mehrere Einzelzugriffe in einem Aufruf bündeln und Speicherzuweisungen in Code vermeiden, der in jedem Frame läuft. Der gesamte Aufwand wird auf das unter [Grenzwerte](limits.md#compute-budget) beschriebene Zeitbudget angerechnet.

## Aufwand eines Spielaufrufs [#what-a-call-into-the-game-costs]

Das Skript läuft in einer eigenen Sandbox. Bei jedem Zugriff auf ein API-Element von Unity oder CVR, auch beim Lesen einer Eigenschaft wie `transform.position`, werden Daten über die Sandbox-Grenze übertragen. Das Spiel übernimmt die Argumente, prüft die Zugriffsrechte des Skripts auf das Objekt, führt den eigentlichen Unity-Aufruf aus und kopiert das Ergebnis zurück. Berechnungen mit `Vector3`, `Quaternion` und `Mathf`, Zeichenkettenoperationen sowie die Arbeit mit Collections und LINQ auf eigenen Daten laufen vollständig innerhalb des Skripts.

Ein Prop- oder Avatarskript erhält höchstens 50 ms pro Aufruf und etwa 50 ms pro Sekunde. Bei Weltskripten sind es 200 ms pro Aufruf und etwa 200 ms pro Sekunde. Verbraucht ein Skript mehr Rechenzeit, als nachgefüllt wird, erschöpft sich sein Zeitvorrat. Bis zur Erholung stehen dann nur noch 2 ms pro Aufruf, in Welten 10 ms, zur Verfügung.

## Zwischenspeicherung gelesener Werte [#cache-what-you-fetched]

Wird bei jeder Verwendung eine Eigenschaft erneut aus dem Spiel gelesen, fällt der Aufwand des Aufrufs jedes Mal an. Der Wert lässt sich einmal in eine lokale Variable einlesen und mehrfach verwenden.

### Wiederholte Spielaufrufe [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Zwischengespeicherter Transform [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Werte sollten so lange wie sinnvoll zwischengespeichert werden:

| Geltungsdauer | Geeignete Werte und Zugriffe |
|-------|---------------|
| Einmal in `Start` | Vom Skript verwendete Komponenten (`Rigidbody`, `Animator`, `TextMeshProUGUI`), der `transform` des eigenen Objekts und unveränderliche Werte. |
| Einmal pro Ereignis | Werte, die der jeweilige Ereignishandler mehrfach benötigt, etwa das `gameObject` eines Colliders oder der Avatar eines Spielers. |
| Außerhalb des Frame-Codes | Suchaufrufe mit `GameObject.Find` und `GetComponent` einmal ausführen und das Ergebnis speichern. |

Auch zwischengespeicherte Unity-Objekte können zwischenzeitlich zerstört werden. Vor der Verwendung empfiehlt sich eine Prüfung mit `== null` (oder `IsDestroyed()`). Veränderliche Referenzen sollten aktualisiert werden, etwa `Camera.main` beim Wechsel zwischen Desktop- und VR-Modus.

## Gebündelte Aufrufe [#use-calls-that-do-more-at-once]

Ein einziger Aufruf mit allen Daten verursacht weniger Aufwand als mehrere Einzelaufrufe, bei denen jeweils Daten zwischen Skript und Spiel übertragen werden.

| Einzelzugriffe | Gebündelter Zugriff |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | `a.position` einmal in einen lokalen `Vector3` einlesen. |
| `mesh.vertices[i]` in einer Schleife ändern (jeder Lesezugriff auf `mesh.vertices` kopiert das gesamte Array) | Ein eigenes `Vector3[]` oder eine eigene `List<Vector3>` vorhalten, im Skript ändern und einmal an `mesh.SetVertices(...)` übergeben. |
| `renderer.material.SetFloat(...)` bei vielen Renderern (jeder Zugriff auf `.material` erstellt eine Materialkopie) | Einen `MaterialPropertyBlock` vorhalten, dessen Werte setzen und ihn mit `renderer.SetPropertyBlock(block)` anwenden. |

## Verarbeitung innerhalb des Skripts [#push-the-work-into-your-script]

Berechnungen, Zeichenkettenoperationen, Sortieren, Parsen und LINQ-Abfragen auf eigenen Collections laufen vollständig innerhalb des Skripts. Die benötigten Werte werden einmal gelesen, verarbeitet und das Ergebnis wird einmal zurückgeschrieben:

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Bei der folgenden Variante greift das Skript für jede Komponente des Vektors erneut auf das Spiel zu:

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Speicherzuweisungen pro Frame vermeiden [#keep-allocations-out-of-per-frame-code]

Jedes `new T[]`, jede Zeichenkettenverkettung oder -interpolation und jeder LINQ-Aufruf von `.ToArray()` weist Speicher zu. Der Garbage Collector läuft im selben Thread wie das Skript. Eine umfangreiche Speicherbereinigung kann dazu führen, dass ein Aufruf sein Zeitlimit überschreitet. Zusätzlich belegter Speicher wird erst wieder freigegeben, wenn der Inhalt entladen wird.

| Code in `Update` oder `FixedUpdate` | Aufwand |
|------|------|
| `$"{a} / {b}"` | Legt Speicher für eine Zeichenkette an. Texte sollten nur einige Male pro Sekunde aktualisiert werden (siehe [04: Rundenrennen](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Legt eine neue Collection an. |
| `new` für eine Klasse | Weist Speicher zu. Für kurzlebige Werte eignen sich vorzugsweise Structs. |
| Lambda-Ausdrücke mit Zugriff auf lokale Variablen (`() => localVar`) | Erzeugen jedes Mal eine Closure. |

Für temporäre Daten, die in jedem Frame benötigt werden, lässt sich einmalig ein Puffer im Behaviour anlegen. Da es sich um Laufzeitzustand handelt, ist kein `[WasmSerialized]` erforderlich:

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Regelmäßig ausgeführte Ereignisse [#what-runs-every-frame-anyway]

Solange ein Inhalt mindestens ein aktiviertes Behaviour enthält, ruft das Spiel in jedem Frame `Update`, `PostUpdate`, `LateUpdate` und `PostLateUpdate` sowie bei jedem Physikschritt `FixedUpdate` und `PostFixedUpdate` auf. Bei jedem Aufruf werden alle aktivierten Behaviours des Inhalts berücksichtigt, unabhängig davon, ob die jeweilige Methode definiert ist. Der Aufwand pro Behaviour ist gering, summiert sich jedoch bei mehreren Hundert Behaviours. Daher sollten Behaviours oder deren Objekte deaktiviert werden, wenn sie keine Aufgaben haben. Die in jedem Frame ausgeführte Logik lässt sich auf wenige Behaviours konzentrieren.

Andere Ereignisse werden nur an Behaviours zugestellt, die sie definieren. Dazu zählen Kollisions- und Trigger-Ereignisse (die Stay-Varianten bei jedem Physikschritt während eines Kontakts), `OnWillRenderObject` und `OnRenderObject` für jede Kamera, die das Objekt rendert, sowie Spieler- und Prop-Ereignisse. Auch leere Methoden wie `OnTriggerStay` oder `OnCollisionStay` werden bei jedem entsprechenden Physikschritt aufgerufen. Ungenutzte Ereignismethoden sollten daher entfernt werden.

## Geeignete Update-Phase [#sample-at-the-right-phase]

| Phase | Verwendung |
|-------|---------|
| `PostLateUpdate` | Erfassen der endgültigen Pose eines Spielers nach Avatar-IK und Netzwerk-IK. In `Update` und `LateUpdate` wurde die Pose noch nicht durch diese Systeme aktualisiert. |
| `FixedUpdate` | Physikberechnungen. Die Physikrate richtet sich nach der Bildwiederholrate des jeweiligen Spielers (30 bis 144 Schritte pro Sekunde), daher ist `Time.fixedDeltaTime` anstelle einer festen Rate von 50 Hz zu verwenden. |
| `Update` | Darstellung, Eingaben und andere Aufgaben außerhalb der Physik. |

Zur Einordnung des Aufwands: 20 einfache Behaviours mit `Update` und je zwei Spielaufrufen kommen bei 60 Hz auf 2400 Aufrufe pro Sekunde, was unproblematisch ist. Bei 200 Behaviours mit `Update` und je 20 Aufrufen sind es 240 000 Aufrufe pro Sekunde. In diesem Fall ist der Aufwand messbar.

## Laufzeitmessung [#measuring]

Für Skripte gibt es keinen Profiler. Die Laufzeit lässt sich daher mit Zeitmessungen bestimmen. Wird `Time.realtimeSinceStartup` am Anfang und Ende eines Codeabschnitts gelesen, kostet jede Messung einen Aufruf. Gegenüber dem gemessenen Aufwand ist das vernachlässigbar. Auch `System.Diagnostics.Stopwatch` funktioniert innerhalb des Skripts und benötigt keinen Unity-Aufruf. Während der Messung empfiehlt sich ein sparsamer Einsatz von `Debug.Log`, da jede Logzeile einen Aufruf erfordert und das Spiel sie in `Player.log` schreiben muss.

Gemessen wird im Spiel über Build & Test, wobei Enable Debugging am `CCKWasmProjectDescriptor` deaktiviert sein muss. Der CCK-Testmodus in Unity erstellt ebenso wie Enable Debugging stets ein Debug-Modul. Da dieses Modul nicht optimiert ist und für Fehlerberichte bei jeder Anweisung zusätzliche Daten erfasst, läuft es langsamer als die hochgeladene Version.

## Anwendungsbeispiel [#worked-example]

Das folgende Muster stammt aus den Empfehlungen des CVR-Teams:

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Diese Variante benötigt sechs Aufrufe. Die direkte Variante mit `transform.position = Camera.current.transform.position;` und einer entsprechenden Zeile für `rotation` benötigt zehn Aufrufe. Außerdem ist die gebündelte Variante leichter lesbar.

## Verwandte Themen [#related]

[Grenzwerte](limits.md) beschreibt das Rechenbudget und die Folgen einer Zeitüberschreitung, [Laufzeitzyklus eines WASM-Skripts](runtime-lifecycle.md) den Zeitpunkt der einzelnen Ereignisse und [Ereignisse](events.md) die Ereignisse nach den Update-Phasen sowie die Ausführungsreihenfolge.
