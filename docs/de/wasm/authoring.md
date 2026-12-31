---
title: Erstellung eines WASM-Skripts
description: "ChilloutVR-WASM-Skripte erstellen: Regeln für Skriptklassen, Aufrufe zwischen Skripten, Hinzufügen zur Laufzeit und fehlende C#-Funktionen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Ein WASM-Skript ist eine C#-Klasse, die von `WasmBehaviour` erbt und als Komponente an einem Objekt in einer Welt, einem Prop oder einem Avatar hängt. Der Aufbau ähnelt einem Unity-`MonoBehaviour`, wobei durch die Kompilierung zu einem Modul in einer Sandbox einige zusätzliche Regeln gelten. Diese Seite beschreibt diese Regeln und die Möglichkeiten der Zusammenarbeit zwischen Skripten.

## Behaviour erstellen [#create-a-behaviour]

Über Create > CVR Wasm Behavior (C#) im Project-Fenster erstellt Unity die Datei `NewWasmBehavior.cs` aus der folgenden Vorlage. Der Klassenname entspricht dem Dateinamen:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Das Skript wird einem beliebigen Objekt innerhalb des Inhalts als Komponente hinzugefügt. Anschließend kann der Build erstellt werden. Das CCK erfasst alle Skriptkomponenten des Inhalts automatisch, auch auf inaktiven Objekten. Weitere Einstellungen sind daher nicht erforderlich. Der CCK Wasm Project Descriptor ist optional und enthält ausschließlich Build-Einstellungen (siehe [Build erstellen](build-pipeline.md#project-descriptor)).

## Regeln für Skriptklassen [#rules-for-script-classes]

| Regel | Folgen bei Abweichung |
| --- | --- |
| Direkt oder über eine eigene Basisklasse von `WasmBehaviour` erben. | Bei einer Klasse, die von `MonoBehaviour` erbt, scheitert die Kompilierung des Moduls mit `CS7036`. Das Skript läuft nicht im Spiel. |
| Die Klasse als `partial` deklarieren. | Der Build ergänzt den zweiten Teil der Klasse und scheitert mit `CS0260`. |
| Einen öffentlichen Konstruktor ohne Parameter beibehalten oder auf einen eigenen Konstruktor verzichten. | Ein Konstruktor mit Parametern führt zum Build-Fehler `CS7036` in einer generierten Datei. Ein parameterloser Konstruktor mit `private` oder `protected` führt zu `WASM0001`. Die Initialisierung sollte stattdessen in `Awake` oder `Start` erfolgen. |
| Pro Datei eine Skriptklasse mit dem Namen der Datei definieren. | Unity setzt bei Komponenten übereinstimmende Namen voraus. Eine zusätzliche Skriptklasse in derselben Datei kann außerdem dazu führen, dass das Spiel das falsche Skript instanziiert, da der Build die Skriptklassen anhand ihrer Namen nummeriert. |
| Jede Skriptklasse über Namensräume hinweg eindeutig benennen. | Der Build unterscheidet Skriptklassen ausschließlich anhand ihrer Namen. Zwei gleichnamige Klassen führen deshalb auch in unterschiedlichen Namensräumen zum Build-Fehler: Auf die Warnung `CS8785` über einen nicht eindeutigen generierten Dateinamen folgt `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Ereignismethoden in gemeinsamen Basisklassen als `protected` deklarieren. | Eine mit `private` deklarierte Ereignismethode in einer Basisklasse führt zum Build-Fehler `CS0122`. |
| Öffentliche Felder ohne `readonly` deklarieren. | Der Build scheitert mit `CS0192` (siehe [Serialisierung](serialization.md#which-fields-are-included)). |

Abstrakte Basisklassen sind zulässig, sofern die als Komponenten verwendeten Klassen selbst nicht abstrakt sind. Auch dateiweite Namensraumdeklarationen werden unterstützt.

## Zusammenarbeit zwischen Skripten [#how-scripts-work-together]

Alle Skripte eines Inhalts laufen im selben Modul und können daher wie Unity-Skripte zusammenarbeiten. Ein Feld mit einer eigenen Skriptklasse als Typ erscheint im Inspector und enthält im Spiel eine Referenz auf das andere Skriptobjekt. Mit `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` und den entsprechenden Varianten für mehrere Komponenten lassen sich Skripte desselben Inhalts anhand ihrer Klasse finden. `static`-Felder werden von allen Skripten des Inhalts gemeinsam genutzt. Methoden anderer Skripte lassen sich ohne zusätzlichen Aufwand über einen regulären C#-Aufruf ausführen.

Diese beiden Skripte funktionieren in Welten und Props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

Über `[ExternallyVisible]` lässt sich `Hit` von einer Schaltfläche oder einem CVR Interactable aufrufen (siehe [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md)). Skripte fremder Inhalte sind nicht zugänglich. Ein Prop kann beispielsweise weder ein Weltskript finden noch aufrufen. Über das [Netzwerk](networking.md) lassen sich Nachrichten an die Kopien desselben Inhalts auf anderen Clients senden.

## Skripte zur Laufzeit hinzufügen [#adding-scripts-at-run-time]

`AddComponent<T>()` lässt sich mit einer eigenen Skriptklasse kompilieren und funktioniert im Testmodus des CCK im Editor, löst aber im aktuellen Spiel-Build in Welt- und Prop-Skripten eine Ausnahme aus. Stattdessen wird das Skript bereits in Unity am Objekt angelegt und über das Kontrollkästchen der Komponente deaktiviert. Aus einem anderen Skript lassen sich die Felder setzen und die Komponente mit `enabled = true` aktivieren. In diesem Moment läuft `OnEnable`, während `Start` vor dem nächsten `Update` ausgeführt wird. Diese beiden Skripte funktionieren in Welten und Props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Unity-Komponenten wie ein `Light` lassen sich nur in Welten hinzufügen (siehe [Aufrufe, die nur Weltskripten zur Verfügung stehen](architecture.md#what-only-world-scripts-can-call)). Avatarskripte können im aktuellen Spiel-Build überhaupt keine Komponenten hinzufügen.

## Präprozessorsymbole [#compile-defines]

Der Build definiert genau ein Präprozessorsymbol für den jeweiligen Inhaltstyp. Dadurch lässt sich Code von der Kompilierung ausschließen, der für den betreffenden Inhaltstyp nicht geeignet ist:

| Präprozessorsymbol | Wird gesetzt beim Build für |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Eine Welt |
| `CVR_SCRIPTING_CONTEXT_PROP` | Ein Prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Einen Avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Jeden WASM-Build, jedoch nie bei der Unity-eigenen Kompilierung |

Aufrufe, die nur in Welten verfügbar sind, werden mit `#if CVR_SCRIPTING_CONTEXT_WORLD` eingeschlossen. In einem Prop oder Avatar ließen sie sich zwar kompilieren, blieben aber wirkungslos. Mit `#if !CVR_SCRIPTING_ENVIRONMENT` lässt sich Code auf Unity beschränken, etwa Hilfsfunktionen für den Editor oder Attribute, die dem Modul fehlen. Eigene Präprozessorsymbole werden im Projektdeskriptor unter Project Defines festgelegt.

Dieses Beispiel ist für eine Welt oder ein Prop vorgesehen. In einem Avatar löst `lamp.enabled = true` im aktuellen Spiel-Build eine Ausnahme aus (siehe [Avatarskripte](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Nicht verfügbare Funktionen [#what-is-not-available]

| Nicht verfügbar | Alternative |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Diese Aufrufe lassen sich nicht kompilieren. Die verstrichene Zeit lässt sich in `Update` erfassen. |
| Threads und wartender `async`-Code | Das Modul verfügt über keine Threads, und wartende Methoden werden nicht fortgesetzt (siehe [Skriptausführung](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` und andere APIs außerhalb der Sandbox | Unter [Nicht verfügbare APIs](api/not-exposed.md) sind Alternativen aufgeführt, etwa der [Dateispeicher](file-storage.md) in Welten. |
| Reflection (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Stattdessen `switch` oder Delegates verwenden oder Enable Reflection aktivieren (siehe [Build erstellen](build-pipeline.md#reflection)). |
| `OnMouseDown` und die übrigen Mausereignisse, `OnGUI` | Eine Schaltfläche, ein CVR Interactable oder `CVRInput` verwenden (siehe [Ereignisse](events.md#mouse-events)). |
| `Debug.DrawLine` und `Debug.DrawRay` | Die Aufrufe lassen sich kompilieren, zeichnen aber nichts. |
| Daten in eigenen ScriptableObject-Assets | Gemeinsam genutzte Daten in Feldern eines Skripts ablegen. |
| Skripte auf Prefab-Assets außerhalb der Szene | Das Objekt in der Szene oder im Prop platzieren, bei Bedarf deaktivieren und mit `Instantiate` kopieren (nur in Welten). |
| Animation von Skriptfeldern durch einen `Animator` | Werte aus dem Code steuern oder Animator-Parameter auslesen. |

## Prüfungen vor dem Build [#before-you-build]

Vor dem Build ist zu prüfen, ob alle als Komponenten eingesetzten Klassen von `WasmBehaviour` erben und als `partial` deklariert sind, ob nur in Welten verfügbare Aufrufe in gemeinsam genutzten Skripten mit `#if CVR_SCRIPTING_CONTEXT_WORLD` eingeschlossen sind und ob jede über eine Schaltfläche aufgerufene Methode mit `[ExternallyVisible]` versehen ist. Der [Skriptvalidator](validator.mdx) prüft ein Skript bereits vor dem Build in Unity auf die Einhaltung dieser Regeln.

## Verwandte Themen [#related]

Unter [Ereignisse](events.md) sind alle Ereignisse mit ihrer Signatur aufgeführt. Die [Serialisierung](serialization.md) beschreibt, welche Felder ins Spiel gelangen. Die Seite zu den [Zugriffsrechten von Skripten](permissions.md) erläutert, warum Aufrufe verweigert werden können. Der Abschnitt [Build erstellen](build-pipeline.md) erklärt den Build-Ablauf.
