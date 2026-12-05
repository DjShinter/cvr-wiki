---
title: Performance
description: "Halte deine CVR-WASM-Skripte schnell, indem du Aufrufe über die VM-Grenze reduzierst, gelesene Werte zwischenspeicherst und Speicherzuweisungen pro Frame vermeidest."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Ein CVR-WASM-Skript verliert vor allem beim Wechsel zwischen Gast und Host Zeit. Jeder Aufruf an Unity oder CVR durchläuft das Marshalling in der Binder-Schicht. Berechnungen im Gast sind dagegen günstig, etwa mit `Mathf`, `Vector3` oder LINQ auf Collections im Gast. Speichere gelesene Werte zwischen, nutze APIs für gebündelte Aufrufe und vermeide Speicherzuweisungen in Code, der jeden Frame läuft.

## Was ein Hostaufruf kostet

Jeder Aufruf einer Unity- oder CVR-API folgt ungefähr diesem Ablauf.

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

Jeder Wechsel zum Host und zurück verursacht diesen Aufwand und zählt zum Rechenbudget der VM. Für Props und Avatare liegen die Obergrenzen bei 50 ms pro Aufruf und 50 ms pro Sekunde. Für Welten sind es 200 ms pro Aufruf und 200 ms pro Sekunde. Wenn dein Skript schneller Rechenzeit verbraucht, als sie nachgefüllt wird, leert sich sein Zeitvorrat. Danach steht pro Aufruf nur noch das Mindestbudget von 2 ms beziehungsweise 10 ms zur Verfügung. Die Details stehen unter [Grenzwerte](limits.md#compute-budget).

## Gelesene Werte zwischenspeichern

Wenn du eine Eigenschaft bei jeder Verwendung erneut vom Host liest, bezahlst du jedes Mal den vollen Aufwand für den Aufruf. Lies sie einmal in eine lokale Variable ein und verwende den Wert weiter.

### Ungünstig

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Besser

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Speichere Werte so lange zwischen, wie sie gültig bleiben.

| Geltungsbereich | Was du zwischenspeicherst |
|-------|---------------|
| Einmal pro Start | Referenzen auf eigene Komponenten des Skripts (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` des eigenen Wurzelobjekts und die Startposition. |
| Einmal pro Ereignis | Referenzen, die du nur für diesen Ereignishandler brauchst, etwa das `gameObject` des Colliders oder das Handle auf den Avatar eines Spielers. |
| Nie in Update | Führe Suchaufrufe wie `GameObject.Find` nicht in jedem Frame aus. |

## APIs für gebündelte Aufrufe verwenden

Ein Aufruf mit allen Werten ist günstiger als mehrere Aufrufe für Einzelwerte, die jeweils die Grenze zwischen Gast und Host überqueren.

| Einzelzugriffe | Gebündelter Zugriff |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| wiederholt `Material.SetFloat` / `SetColor` / `SetVector` | Erstelle einmal einen `MaterialPropertyBlock` und wende ihn einmal mit `Renderer.SetPropertyBlock` an |
| Elemente eines großen Arrays einzeln lesen oder schreiben | Ein Aufruf von `ReadBlock` / `WriteBlock` mit einem `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Lies `a.position` einmal in einen lokalen `Vector3` ein |

Schau in der [API-Referenz](/wasm/api/) nach, ob sich die Zugriffe bündeln lassen, bevor du Eigenschaften einzeln liest oder schreibst.

## Berechnungen in den Gast verlagern

Reiner C#-Code für Berechnungen, Zeichenkettenverarbeitung, Sortieren, Parsen oder LINQ auf Collections im Gast läuft vollständig im WASM-Modul. Dafür fällt kein Hostaufruf an, und der Code läuft so schnell wie AOT-kompiliertes .NET. Lies die benötigten Werte einmal ein, verarbeite sie im Gast und schreibe das Ergebnis einmal zurück.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Die folgende Variante greift für jede Komponente erneut auf den Host zu.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Speicherzuweisungen pro Frame im Blick behalten

Jedes `new T[]`, jede `string`-Interpolation und jeder LINQ-Aufruf von `.ToArray()` belegt neuen Speicher. Der Garbage Collector läuft auf dem einzigen Thread des Gasts. Ein größerer Durchlauf kann dazu führen, dass ein Aufruf die Epochenfrist erreicht.

### Speicherzuweisungen, die du in `Update` / `FixedUpdate` vermeiden solltest

| Code | Aufwand |
|------|------|
| `$"{a} / {b}"` | Zeichenketteninterpolation belegt Speicher. Begrenze HUD-Updates auf etwa 10 Hz (siehe [04: Rennsystem mit Runden](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Belegt Speicher. |
| `new` bei einem Referenztyp | Belegt Speicher. Verwende möglichst Structs als Werttypen. |
| Closures über lokale Variablen (`() => localVar`) | Belegt Speicher für eine Closure-Instanz. |

Wenn du in jedem Frame temporären Speicher brauchst, lege den Puffer einmal an und halte ihn im Behaviour vor.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Nur benötigte Ereignisse abonnieren

Beim Build setzt der Scanner für jeden gefundenen Namen einer Ereignismethode ein Flag. Für jedes gesetzte Flag leitet der Host das entsprechende Ereignis an deine VM weiter. Definierst du `OnPlayerTriggerEnter(Player)` in einem Behaviour, das keine Trigger braucht, fällt der Aufwand für die Weiterleitung trotzdem an, jedes Mal, wenn ein Spieler einen Triggerbereich unter dem Wurzelobjekt deines Inhalts betritt. Auch leere oder übrig gebliebene Ereignismethoden verursachen diesen Aufwand zur Laufzeit. Entferne die Methoden, die du nicht verwendest.

## Werte in der passenden Phase abfragen

| Phase | Wofür du sie verwendest |
|-------|---------|
| `PostLateUpdate` | Die endgültige Pose eines Spielers abfragen, nach Avatar IK und Network IK. Nutze dafür weder `Update` noch `LateUpdate`. |
| `FixedUpdate` | Aufgaben, die vom Physik-Tick abhängen. In CVR passt sich `Time.fixedDeltaTime` an die Bildwiederholrate an (30 Hz bis 144 Hz). Geh also nicht von 50 Hz aus. |
| `Update` | Darstellung, Eingaben und Reaktionen, die nicht von der Physik abhängen. |

20 einfache Behaviours mit `Update` bei 60 Hz und je zwei Hostaufrufen kommen auf 2400 Hostaufrufe pro Sekunde. Das ist problemlos. 200 Behaviours mit `Update` und je 20 Hostaufrufen kommen auf 240 000 Hostaufrufe pro Sekunde. Das macht sich bei Messungen bemerkbar.

## Profiling

Im Gast gibt es noch keinen Profiler. Miss die Laufzeit eines Codeabschnitts, indem du davor und danach `Time.realtimeSinceStartup` liest. Jede Abfrage kostet einen Hostaufruf. Verglichen mit dem gemessenen Abschnitt fällt dieser Aufwand kaum ins Gewicht. Für relative Zeitmessungen innerhalb eines Aufrufs funktioniert im Gast auch `System.Diagnostics.Stopwatch`. Die Klasse liest die WASI-Uhr (`clock_time_get`, definiert in `WasmStubs`). Setze `Debug.Log` beim Profiling sparsam ein, denn auch das Schreiben ins Log ist ein Hostaufruf.

## Beispiel aus der Empfehlung des CVR-Teams

Das CVR-Team empfiehlt dieses Muster.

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

Damit kommst du auf vier Hostaufrufe. Bei direkten Einzelzugriffen wären es sechs oder mehr. Außerdem lässt sich der Code leichter lesen.

## Siehe auch

Unter [Grenzwerte](limits.md) findest du das Rechenbudget und erfährst, wann es überschritten wird. [Laufzeitzyklus](runtime-lifecycle.md) zeigt, wann der Host Ereignisse weiterleitet. [Ereignisse](events.md) beschreibt die Ereignisse nach den Update-Phasen und ihre Ausführungsreihenfolge.
