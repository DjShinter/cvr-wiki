---
title: Performance
description: "CVR-WASM-Skripte laufen schneller, wenn sie seltener den Host aufrufen, gelesene Werte zwischenspeichern und Speicherzuweisungen pro Frame vermeiden."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Der größte Teil der Laufzeitkosten eines CVR-WASM-Skripts entsteht beim Wechsel zwischen Gast und Host, weil jeder Aufruf an Unity oder CVR das Marshalling in der Binder-Schicht durchläuft. Berechnungen mit `Mathf` oder `Vector3` und LINQ-Abfragen auf Collections im Gast benötigen im Vergleich wenig Rechenzeit. Der Aufwand lässt sich verringern, indem gelesene Werte zwischengespeichert, verfügbare APIs für gebündelte Aufrufe genutzt und Speicherzuweisungen in Code vermieden werden, der in jedem Frame läuft.

## Aufwand eines Hostaufrufs [#the-interop-cost-model]

Aufrufe von Unity- oder CVR-APIs durchlaufen im Wesentlichen die folgenden Schritte.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Dieser Aufwand fällt bei jedem Wechsel zum Host und zurück an und wird vollständig auf das Rechenbudget der VM angerechnet. Für Props und Avatare gelten Obergrenzen von 50 ms je Aufruf und 50 ms je Sekunde, für Welten jeweils 200 ms. Verbraucht das Skript schneller Rechenzeit, als die VM sie nachfüllt, erschöpft sich der Zeitvorrat. Danach bleibt pro Aufruf nur das Mindestbudget von 2 ms für Props und Avatare beziehungsweise 10 ms für Welten. Die Einzelheiten sind unter [Grenzwerte](limits.md#compute-budget) beschrieben.

## Zwischenspeicherung gelesener Werte [#cache-what-you-fetched]

Liest das Skript eine Eigenschaft bei jeder Verwendung erneut vom Host, fällt jedes Mal der volle Aufwand des Hostaufrufs an. Wird der Wert einmal in eine lokale Variable eingelesen, lässt er sich anschließend mehrfach verwenden.

### Wiederholte Hostzugriffe [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Zwischengespeicherter Transform [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Werte lassen sich so lange zwischenspeichern, wie sie für den jeweiligen Zweck gültig bleiben.

| Zeitpunkt | Geeignete Werte und Zugriffe |
|-------|---------------|
| Einmal beim Start | Referenzen auf die Komponenten des eigenen Inhalts (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` des eigenen Wurzelobjekts und die Startposition. |
| Einmal pro Ereignis | Referenzen, die nur im jeweiligen Ereignishandler benötigt werden, etwa das `gameObject` des Colliders oder das Handle für den Avatar eines Spielers. |
| Außerhalb von Update | Suchaufrufe wie `GameObject.Find` sollten nicht in jedem Frame ausgeführt werden. |

## APIs für gebündelte Aufrufe [#use-batched-apis]

Ein gebündelter Aufruf übergibt alle Werte auf einmal an den Host. Dadurch fällt der Aufwand für den Übergang zwischen Gast und Host nur einmal an, während er sich bei Einzelaufrufen für jeden Wert wiederholt.

| Einzelzugriffe | Gebündelter Zugriff |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Wiederholte Aufrufe von `Material.SetFloat` / `SetColor` / `SetVector` | Die Werte einmal in einem `MaterialPropertyBlock` zusammenstellen und diesen mit einem Aufruf von `Renderer.SetPropertyBlock` anwenden. |
| Einzelne Lese- oder Schreibzugriffe auf Elemente eines großen Arrays | Ein gebündelter Aufruf von `ReadBlock` / `WriteBlock` mit einem `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | `a.position` einmal lesen und als lokalen `Vector3` speichern. |

Vor dem Einsatz einzelner Eigenschaftszugriffe lässt sich in der [API-Referenz](/wasm/api/) prüfen, ob es eine Variante für den gebündelten Zugriff gibt.

## Berechnungen im Gast [#push-computation-into-the-guest]

Berechnungen, die Verarbeitung von Zeichenketten, Sortierung, Parsing und LINQ-Abfragen auf Collections im Gast lassen sich in reinem C# vollständig im WASM-Modul ausführen. Dieser Code benötigt keine Hostaufrufe und läuft so schnell wie AOT-kompilierter .NET-Code. Die benötigten Werte werden dazu einmal eingelesen und im Gast verarbeitet, bevor das Ergebnis einmal zurückgeschrieben wird.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Bei der folgenden Variante ist dagegen für jede Vektorkomponente ein erneuter Zugriff auf den Host nötig.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Speicherzuweisungen pro Frame [#watch-per-frame-allocations]

Jedes `new T[]`, jede Interpolation eines `string` und jeder LINQ-Aufruf von `.ToArray()` reserviert zusätzlichen Speicher. Da der Garbage Collector auf dem einzigen Thread des Gasts läuft, kann ein längerer Durchlauf dazu führen, dass ein Aufruf die Epochenfrist erreicht.

### Vermeidbare Speicherzuweisungen in `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Code | Aufwand |
|------|------|
| `$"{a} / {b}"` | Die Zeichenketteninterpolation benötigt neuen Speicher. Für das HUD sollte die Aktualisierungsrate auf etwa 10 Hz begrenzt werden (siehe [04: Rundenrennen](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Benötigt Speicher für das Ergebnis. |
| `new` bei einem Referenztyp | Reserviert Speicher für eine neue Instanz. Wo es möglich ist, sollten Structs verwendet werden, da sie Werttypen sind. |
| Closures mit Zugriff auf lokale Variablen (`() => localVar`) | Für die Closure wird eine eigene Instanz angelegt. |

Wird in jedem Frame temporärer Speicher benötigt, lässt sich einmal ein Puffer anlegen und im Behaviour wiederverwenden.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Auswahl der Ereignisse [#dont-subscribe-what-you-dont-need]

Beim Build wird für jeden gefundenen Namen einer Ereignismethode ein Bit gesetzt, damit der Host der VM das zugehörige Ereignis zustellt. Enthält ein Behaviour die Methode `OnPlayerTriggerEnter(Player)`, fällt der Aufwand für diese Zustellung jedes Mal an, wenn ein Spieler einen Triggerbereich unter dem Wurzelobjekt des Inhalts betritt. Das gilt auch dann, wenn das Behaviour gar keine Trigger benötigt. Selbst leere oder nicht mehr verwendete Ereignismethoden verursachen so Aufwand zur Laufzeit und sollten entfernt werden.

## Wahl der Update-Phase [#sample-at-the-right-phase]

| Phase | Einsatzbereich |
|-------|---------|
| `PostLateUpdate` | Abfrage der endgültigen Pose eines Spielers nach Avatar IK und Network IK. `Update` und `LateUpdate` sind dafür zu früh. |
| `FixedUpdate` | Aufgaben, die vom Physik-Tick abhängen. Da sich `Time.fixedDeltaTime` in CVR an die Bildwiederholrate von 30 Hz bis 144 Hz anpasst, lässt sich keine feste Frequenz von 50 Hz voraussetzen. |
| `Update` | Darstellung, Verarbeitung von Eingaben und Reaktionen ohne Bezug zur Physik. |

Bei 60 Hz verursachen 20 einfache Behaviours mit je zwei Hostaufrufen in `Update` insgesamt 2400 Hostaufrufe pro Sekunde, was unproblematisch ist. Bei 200 Behaviours mit je 20 Hostaufrufen in `Update` sind es bereits 240 000 Hostaufrufe pro Sekunde. Diese Last macht sich in Messungen bemerkbar.

## Profiling [#profiling]

Da es im Gast noch keinen Profiler gibt, wird die Laufzeit eines Codeabschnitts indirekt gemessen, etwa indem `Time.realtimeSinceStartup` vor und nach dem Abschnitt abgefragt wird. Pro Abfrage fällt ein Hostaufruf an, dessen Aufwand gegenüber dem gemessenen Codeabschnitt kaum ins Gewicht fällt. Für relative Zeitmessungen innerhalb eines Aufrufs lässt sich im Gast auch `System.Diagnostics.Stopwatch` einsetzen, da die Klasse die WASI-Uhr liest (`clock_time_get`, definiert in `WasmStubs`). Beim Profiling sollte `Debug.Log` sparsam zum Einsatz kommen, weil auch ein Eintrag ins Log einen Hostaufruf erfordert.

## Beispiel aus der offiziellen Empfehlung des CVR-Teams [#worked-example-official-pattern]

Im folgenden Beispiel zeigt das CVR-Team, wie sich Hostaufrufe beim Lesen und Setzen eines Transforms zusammenfassen lassen.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Der Code kommt mit vier Hostaufrufen aus und bleibt leichter lesbar als eine Umsetzung mit direkten Einzelzugriffen, die sechs oder mehr Hostaufrufe erfordert.

## Verwandte Themen [#related]

Die [Grenzwerte](limits.md) erläutern das Rechenbudget und wann es überschritten wird. Der [Laufzeitzyklus](runtime-lifecycle.md) zeigt, an welcher Stelle der Host Ereignisse zustellt. Die Seite [Ereignisse](events.md) beschreibt Ereignisse nach den Update-Phasen und ihre Ausführungsreihenfolge.
