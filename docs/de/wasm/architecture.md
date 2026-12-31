---
title: Skriptausführung
description: "Laufzeitumgebung von ChilloutVR-WASM-Skripten, gemeinsam genutzte Daten, Gründe für Handles als Objektverweise, Zeitbudget pro Aufruf und Ausnahmen."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Beim Build einer Welt, eines Props oder eines Avatars kompiliert das CCK alle zugehörigen Skripte in ein WebAssembly-Modul, das das Spiel in einer eigenen Sandbox neben dem Inhalt ausführt. Diese Seite erläutert, welche Daten Skripte gemeinsam nutzen, worauf sie zugreifen können, wie sich Objektverweise von denen in gewöhnlichem Unity-Code unterscheiden, wie lange ein Aufruf dauern darf und wie das Spiel auf Ausnahmen im Skript reagiert.

## Ein Modul pro Inhalt [#one-module-per-content]

Jede geladene Kopie einer Welt, eines Props oder eines Avatars erhält eine eigene laufende Kopie des zugehörigen Moduls.

| Inhalt | Laufende Kopien |
| --- | --- |
| Welt | Eine pro Client, solange die Welt geladen ist. |
| Prop | Eine pro gespawntem Prop auf jedem Client, der das Prop lädt und dessen Skripte ausführen lässt. Zwei Kopien desselben Props teilen keine Daten. |
| Avatar | Eine pro Spieler, der den Avatar trägt, auf jedem Client, der den Avatar dieses Spielers lädt und dessen Skripte ausführen lässt. |

Alle Skripte innerhalb eines Inhalts teilen sich das Modul. Sie können Verweise aufeinander in Feldern speichern, sich mit `GetComponent<T>()` gegenseitig finden, ihre öffentlichen Methoden aufrufen und `static`-Felder gemeinsam nutzen. Diese Aufrufe bleiben innerhalb des Moduls und verursachen daher keinen zusätzlichen Aufwand gegenüber anderen C#-Aufrufen. Skripte unterschiedlicher Inhalte haben keinen Zugriff aufeinander. Ein Prop kann kein Weltskript aufrufen und `GetComponent<T>()` findet bei einem Skripttyp nur Skripte des eigenen Inhalts.

Der Inhaltsfilter Scripts eines Spielers bestimmt, ob die Skripte eines Avatars oder Props auf seinem Client überhaupt ausgeführt werden. Standardmäßig führt der Client nur Skripte des eigenen Avatars und der eigenen Props sowie der Avatare und Props von Freunden aus (siehe [Ausführung auf den Clients](runtime-lifecycle.md#who-runs-your-code)). Weltskripte werden immer ausgeführt.

Da jeder Client seine eigene Kopie ausführt, läuft `Start` auf jedem Client einmal, Zufallszahlen unterscheiden sich zwischen den Clients und Änderungen an einem Feld wirken sich nur auf dem ausführenden Client aus. Deshalb muss festgelegt werden, welcher Client zuständig ist (siehe [Lebenszyklus von Skripten](runtime-lifecycle.md#who-runs-your-code)). Über das [Netzwerk](networking.md) lassen sich die übrigen Clients informieren.

## Zugriffsrechte von Skripten [#what-a-script-can-reach]

Ob ein Aufruf erfolgreich ist, hängt von drei Regeln ab.

Der Inhaltstyp bestimmt den verfügbaren API-Umfang. Weltskripte können alle APIs verwenden. Bei Prop- und Avatarskripten fehlen die unten aufgeführten APIs für die Objekterstellung, globale Einstellungen, Eingaben und Weltdienste. Ein entsprechender Aufruf in einem Prop oder Avatar lässt sich kompilieren und laden, bleibt jedoch wirkungslos.

Die Besitzverhältnisse bestimmen, welche Objekte sich ändern lassen. Die meisten Getter funktionieren bei jedem Objekt, für das eine Referenz verfügbar ist. Setter und Methoden, die Änderungen vornehmen, funktionieren dagegen nur bei Objekten innerhalb des eigenen Inhalts. Unter [Zugriffsrechte von Skripten](permissions.md) sind diese Regel und die bei einem Verstoß ausgelöste Ausnahme beschrieben.

Avatarskripte bilden im aktuellen Spiel-Build einen Sonderfall. Bei ihnen löst jedes API-Element mit einer Prüfung der Besitzverhältnisse eine Ausnahme aus. Das betrifft fast alle Unity-API-Elemente. Siehe [Avatarskripte](permissions.md#avatar-scripts).

### Ausschließlich in Weltskripten verfügbare Aufrufe [#what-only-world-scripts-can-call]

| Gruppe | API-Elemente |
| --- | --- |
| Eingaben und GPU-Operationen | `Input`, `Graphics` (Props behalten die Überladung von `Graphics.DrawMeshInstanced` mit zwölf Argumenten, deren letzte drei `Camera`, `LightProbeUsage` und `LightProbeProxyVolume` sind), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objekterstellung | `Object.Instantiate`, `GameObject.AddComponent` für Unity-Komponenten und Konstruktoren wie `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, die meisten Überladungen von `new Texture2D`, außerdem `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale Einstellungen | Setter von `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, die Schatteneinstellungen von `QualitySettings`, `Random.InitState`, NavMesh-Daten und -Verbindungen, `NavMeshSurface.BuildNavMesh`. |
| Rendern auf Abruf | `Camera.Render` und seine Varianten, Befehlspuffer der Kamera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` und `GetData`. |
| CVR-Dienste | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Wird ein eigenes Skript mit `gameObject.AddComponent<MyScript>()` hinzugefügt, löst der Aufruf im aktuellen Spiel-Build in Welt- und Prop-Skripten eine Ausnahme aus. Im Log erscheint `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Stattdessen lässt sich das Skript bereits in Unity am Objekt anbringen, bei Bedarf deaktivieren und später per Code aktivieren. Die Einzelheiten zu den Typen stehen in der [Übersicht der API-Bindungen](api/bindings-surface.mdx).

Ein Aufruf, der nur in Welten verfügbar ist, gibt in einem Prop oder Avatar einen Standardwert wie `0`, `false`, einen Nullvektor oder `null` zurück. Bei einer Objektrückgabe ist die Referenz nicht `null`, verweist aber auf kein brauchbares Objekt. Der erste Aufruf an diesem Objekt schlägt daher fehl oder wirkt auf das falsche Objekt. Solche Aufrufe sollten mit `#if CVR_SCRIPTING_CONTEXT_WORLD` (siehe [Skripterstellung](authoring.md#compile-defines)) aus Prop- und Avatar-Builds ausgeschlossen werden, anstatt das Ergebnis zu prüfen.

## Handles als Objektverweise [#object-references-are-handles]

Ein `GameObject`, `Transform`, `Player` oder anderes Spielobjekt wird im Skript durch ein kleines Handle repräsentiert, das das Spiel bei jedem Aufruf auflöst. Daraus ergeben sich drei Folgen.

`obj == null` und `if (obj)` fragen das Spiel ab, ob das Objekt noch existiert. Wurde das Objekt zerstört, ist `obj == null` wie in Unity wahr und `if (obj)` falsch. `obj is null`, `obj?.Member` und `obj ?? other` prüfen lediglich die C#-Referenz und erkennen ein zerstörtes Objekt daher nicht. Jeder Vergleich mit `== null` bei einem Spielobjekt verursacht einen Aufruf an das Spiel und sollte daher nicht Tausende Male pro Frame erfolgen.

Zwei Referenzen auf dasselbe Objekt ergeben beim Vergleich mit `==` auch dann Gleichheit, wenn sie aus unterschiedlichen Aufrufen stammen. `ReferenceEquals` eignet sich dafür nicht.

Ein Handle ist nur innerhalb des laufenden Moduls gültig, das es erhalten hat. Es darf daher weder über `FileStorage` gespeichert noch in einer Netzwerknachricht übertragen werden. Auf einem anderen Client und nach erneutem Laden auf demselben Client gelten andere Handles. Für die Übertragung eignen sich stabile Werte wie `player.GetNetworkId()`, der Index eines untergeordneten Objekts oder ein Index in einem Array-Feld.

Das folgende Prop- oder Weltskript speichert während der Ausführung einen `Player` und sendet lediglich dessen Netzwerk-ID.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Ein Thread, jeweils ein Aufruf [#one-thread-one-call-at-a-time]

Das Spiel ruft das Modul aus dem Hauptthread von Unity auf und führt dabei jeweils einen Aufruf aus. Das Modul besitzt keine eigenen Threads. Eine Sperre ist daher nicht erforderlich, allerdings kann ein Aufruf auch nicht auf etwas warten. `StartCoroutine`, `Invoke` und `InvokeRepeating` existieren nicht und lassen sich nicht kompilieren. Muss eine `async`-Methode bei einem `await` warten, wird sie später nicht fortgesetzt, da das Spiel das Modul nur bei der Zustellung eines Ereignisses ausführt. Arbeit lässt sich stattdessen über eigene Timer in `Update` auf mehrere Frames verteilen.

Jeder gebundene Aufruf prüft, ob er im Hauptthread ausgeführt wird, und löst andernfalls eine `InvalidOperationException` mit der Meldung `<member> must be called from the main thread.` aus. Bei gewöhnlichem Code in Ereignishandlern tritt diese Ausnahme nicht auf.

## Zeitbudget [#the-time-budget]

Jeder Aufruf des Moduls, etwa ein gemeinsames `Update` für alle Skripte oder ein Trigger-Ereignis, unterliegt einem Zeitlimit. Dieses richtet sich nach einem Budget, das sich mit der Zeit wieder auffüllt.

| | Welt | Prop oder Avatar |
| --- | --- | --- |
| Längster Einzelaufruf | 200 ms | 50 ms |
| Kürzestes Zeitlimit bei ausgeschöpftem Budget | 10 ms | 2 ms |
| Auffüllung des Budgets | 200 ms pro Sekunde | 50 ms pro Sekunde |
| Gesamtbudget | 10 s | 0,5 s |

Im Durchschnitt kann ein Weltskript somit 20 % der realen Zeit beanspruchen, ein Prop- oder Avatarskript 5 %. Bis zur Ausführung des ersten Frames des Inhalts darf ein Aufruf das gesamte Budget beanspruchen. Dadurch bleibt beim Laden und für die ersten `Start`-Aufrufe mehr Zeit. Gemessen wird die gesamte Dauer vom Eintritt des Spiels in das Modul bis zur Rückkehr. Die Zeit innerhalb von Aufrufen an das Spiel zählt somit ebenfalls. Einzelheiten stehen unter [Grenzwerte](limits.md#compute-budget).

Überschreitet ein Aufruf sein Zeitlimit, bricht das Spiel ihn sofort ab. Danach wird kein weiterer Code ausgeführt, auch kein `catch` oder `finally`. Skripte, die innerhalb dieses Aufrufs noch nicht an der Reihe waren, werden übergangen. Das Spiel protokolliert eine `TrapException` und sendet weiterhin Ereignisse, doch ein mitten in der Skriptausführung angehaltenes Modul kann sich nicht erholen. Jeder spätere Aufruf an diesen Inhalt schlägt sofort mit einer weiteren `TrapException` fehl, sodass keines seiner Skripte bis zum erneuten Laden des Inhalts wieder ausgeführt wird. Das Zeitlimit ist daher als feste Obergrenze zu behandeln, da eine Überschreitung weitreichendere Folgen hat als ein ausgelassener Frame. Wird das Limit bereits bei der Erstellung der Skripte und der Übernahme ihrer Inspector-Werte erreicht, stellt das Spiel auch die Zustellung von Ereignissen ein (siehe unten).

## Ausnahmen in Skripten [#when-your-script-throws]

Die Auswirkungen einer nicht abgefangenen Ausnahme hängen davon ab, wo sie ausgelöst wird.

| Ort der Ausnahme | Auswirkung |
| --- | --- |
| Einzelnes Ereignis wie `Start`, `OnTriggerEnter` oder eine von einer Schaltfläche aufgerufene Methode | Der Aufruf endet, das Modul protokolliert die Ausnahme als Fehler und das Skript läuft weiter. |
| Frame-Ereignis wie `Update`, `LateUpdate`, `FixedUpdate` oder ein `Post`-Ereignis oder ein an alle Skripte gerichtetes Ereignis wie `OnPlayerJoined`, `OnPropSpawned` oder `OnInputReady` | Der Aufruf endet für alle Skripte zugleich. Skripte, die noch nicht an der Reihe waren, erhalten dieses Ereignis für den aktuellen Frame nicht (siehe [Ausführungsreihenfolge](events.md#execution-order)). Beim nächsten Aufruf werden wieder alle Skripte ausgeführt. |
| Konstruktor, Feldinitialisierung oder `OnAfterDeserialize` | Das gesamte Modul hält an. Im Log erscheint `WasmVM threw a trap exception:`. Kein Skript dieses Inhalts erhält weitere Ereignisse, bis der Inhalt erneut geladen wird. |

Die Komponenten bleiben in allen Fällen aktiviert und Spieler sehen keine Meldung. Fehleranfälliger Code sollte mit `try` und `catch` abgesichert werden. Konstruktoren und Feldinitialisierungen sollten nur einfache Aufgaben enthalten. Die eigentliche Einrichtung erfolgt in `Awake` oder `Start`.

Schlägt ein Aufruf an das Spiel fehl, etwa beim Schreiben auf ein Objekt außerhalb des eigenen Inhalts, protokolliert das Spiel `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` und löst anschließend eine Ausnahme im Skript aus. Im aktuellen Spiel-Build handelt es sich unabhängig von der im Spiel ausgelösten Ausnahme stets um eine `WasmScripting.WasmRemoteException`. Daher kann `catch (WasmAccessDeniedException)` die Ausnahme nie abfangen. Zudem lässt sich der Code nicht kompilieren, da diese Klasse im WASM-Build nicht im Namensraum `WasmScripting` liegt und der CCK-Build daher mit `CS0246` fehlschlägt. `WasmRemoteException` wiederum existiert nur im Modul, sodass die Verwendung des Namens bei der Kompilierung in Unity fehlschlägt. Stattdessen lässt sich `Exception` abfangen und die Meldung des Spiels auslesen, etwa `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` In einem Debug-Build erreicht jede Ausnahme innerhalb eines `try`-Blocks den zugehörigen `catch` in einer weiteren Ausnahme verpackt (siehe [Build-Vorgang](build-pipeline.md#debug-and-release-builds)). Mit `e.GetBaseException()` lässt sich deshalb in beiden Build-Varianten dieselbe Ausnahme auslesen.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Mit `CVR.CVRUtils.CrashVM()` lässt sich das Modul gezielt anhalten. Das Spiel protokolliert `Purposely crashing the WasmVM.` und sendet keine weiteren Ereignisse an den Inhalt. Da die Klasse ausschließlich im Modul existiert und im Unity-Editor fehlt, muss der Aufruf innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` stehen.

## Deaktivierte Reflection [#reflection-is-off]

Beim Build entfernt das CCK die Reflection-Metadaten aus dem Modul, um dessen Größe gering zu halten. Code, der zur Laufzeit Typen oder API-Elemente anhand ihres Namens abfragt, etwa `Type.GetType`, `GetMethod` oder `Activator.CreateInstance`, funktioniert daher nicht. Als Alternative eignet sich ein `switch` oder eine Tabelle mit Delegaten. Mit Enable Reflection am Projektdeskriptor lässt sich Reflection aktivieren, wodurch das Modul allerdings deutlich größer wird (siehe [Build-Vorgang](build-pipeline.md#project-descriptor)).

## Verwandte Themen [#related]

Der [Lebenszyklus von Skripten](runtime-lifecycle.md) beschreibt, wann welche Skriptteile ausgeführt werden. Unter [Zugriffsrechte von Skripten](permissions.md) sind die Regeln zu Besitzverhältnissen erläutert, unter [Ereignisse](events.md) sämtliche empfangbaren Ereignisse und unter [Grenzwerte](limits.md) die Werte für Zeitbudget, Speicher und Netzwerk.
