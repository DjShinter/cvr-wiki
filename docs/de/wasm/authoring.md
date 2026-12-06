---
title: WASM-Skripterstellung
description: "Erstellung eines WASM-Skripts für CVR mit einer von WasmBehaviour abgeleiteten C#-Klasse, Ereignismethoden und Registrierung im Projektdeskriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ein WASM-Skript ist eine C#-Klasse, die von `WasmBehaviour` erbt und sich in einem Unity-Projekt mit dem CCK-WASM-Paket anlegen lässt (`Assets > Create > CVR Wasm Behavior (C#)`). Am Wurzelobjekt des Avatars, des Props oder der Welt wird ein `CCKWasmProjectDescriptor` hinzugefügt. Anschließend lässt sich die Skriptkomponente einem beliebigen untergeordneten GameObject hinzufügen oder das Skript in die Liste `includedScripts` des Projektdeskriptors eintragen. Entspricht der Name einer Methode einem Wert in einem der Enums `UnityEvents` oder `GameEvents`, wird die Methode automatisch erkannt und zur Laufzeit aufgerufen.

## Voraussetzungen [#prerequisites]

Erforderlich sind die zum CVR CCK passende Unity-Version und das ins Projekt importierte Paket `CVR.CCK.Wasm`. Beim ersten Build ist außerdem eine Internetverbindung nötig, weil die Build-Pipeline das .NET 10 Preview SDK, das WASI SDK 25 und das CCK-WASM-Modul 0.0.86 lädt und unter `ChilloutVR/CVRBuildTools/` im lokalen Anwendungsdatenordner ablegt (unter Windows `%LOCALAPPDATA%`).

## Erstellung eines Behaviours [#create-a-behaviour]

Über Assets > Create > CVR Wasm Behavior (C#) legt Unity eine Datei mit dem folgenden Inhalt an.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Die Klasse muss direkt oder indirekt von `WasmBehaviour` erben. Damit sich Instanzen der Klasse als Komponenten zu GameObjects hinzufügen lassen, darf sie nicht abstrakt sein. Auch in der Liste des Projektdeskriptors überspringt `WasmBuildProcessor` abstrakte Typen.

Das Schlüsselwort `partial` ist sowohl für die von `WasmBehaviour` abgeleitete Klasse als auch für jede eigene Klasse mit dem Attribut `[WasmSerialized]` erforderlich. Die Build-Pipeline generiert den Teil der Klassendefinition, der die Klasse mit dem Serializer verbindet. Eine von `WasmBehaviour` abgeleitete Klasse ohne `partial` lässt sich zwar kompilieren, wird aber nicht korrekt serialisiert, sodass der Fehler beim Build leicht unbemerkt bleibt.

Ein dateibezogener Namensraum ist ebenso möglich wie ein einzelner Typ auf oberster Ebene pro Datei. Die Build-Pipeline des CCK kompiliert nur die Dateien, deren Pfade sie erfasst, und damit nicht die gesamte über eine Unity-`asmdef` definierte Assembly.

## Ereignismethoden [#hook-events]

Der Build-Prozessor erkennt Ereignisfunktionen am Namen der Methode. Stimmt der Name einer öffentlichen oder privaten Methode mit einem Wert in einem der beiden Enums überein, wird die Methode automatisch aufgerufen.

### Unity-Ereignisse (Auswahl) [#unity-events-subset]

Die häufigsten Unity-Ereignisse sind im folgenden Beispiel aufgeführt. Die vollständige Liste steht unter [Ereignisse](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Spielereignisse [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` wird nur bei einem Besitzerwechsel ausgelöst, und `Networking.GetInstanceOwner()` liefert im aktuellen Spiel-Build keinen tatsächlichen Spieler. Der aktuelle Besitzer lässt sich daher mit keiner der beiden APIs aus einem Skript ermitteln. Soll ein Spieler die Zuständigkeit für den gemeinsamen Zustand übernehmen, lässt er sich nach dem unter [Netzwerk](networking.md#authority-patterns) beschriebenen Muster anhand der kleinsten Netzwerk-ID bestimmen.

### Gesperrte Unity-Ereignisse [#disallowed-unity-events]

`WasmBehaviour` enthält Stubs für `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` und `OnApplicationPause(bool)`. Diese Ereignismethoden werden selbst dann nicht ausgeführt, wenn sie im Skript definiert sind. Die Stubs befinden sich im Block `#if !CVR_SCRIPTING_ENVIRONMENT` von `WasmScripting.WasmBehaviour`.

## Serialisierung des Zustands [#serialize-state]

Öffentliche Felder werden standardmäßig serialisiert, sofern das Verhalten für das jeweilige Feld nicht durch ein Attribut aus `WasmScripting` geändert wird.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Auch ohne Attribut erfasst die Serialisierung Felder mit grundlegenden C#-Typen (`int`, `bool`, `string`, `float`, ...), Referenzen auf `UnityEngine.Object`, Arrays, `IList<T>` und `IDictionary<K,V>` (gemäß `WasmScripting.allow`). Die vollständigen Regeln sind unter [Serialisierung](serialization.md) beschrieben.

## Skripteinbindung am Wurzelobjekt [#attach-to-a-content-root]

Das Wurzelobjekt des Avatars, des Props oder der Welt muss einen `CCKWasmProjectDescriptor` tragen, der sich im Inspector über `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` hinzufügen lässt. Die folgenden Felder sind in `WasmScripting.CCKWasmProjectDescriptor` definiert.

| Feld | Zweck |
| --- | --- |
| `enableDebugging` | Erstellt mit der Konfiguration `Debug` einen Build mit Debugsymbolen, was mehr Zeit in Anspruch nimmt. Im Play Mode wird die Einstellung auch automatisch umgeschaltet. |
| `enableReflection` | Lässt `<IlcDisableReflection>true</IlcDisableReflection>` in der generierten csproj-Datei weg, sodass Reflection zur Laufzeit verfügbar ist. Die `.wasm`-Datei wird dadurch deutlich größer. |
| `includedScripts[]` | C#-Skripte, die selbst dann ins Modul kompiliert werden, wenn in der Hierarchie keine Komponente vorhanden ist, die sie verwendet. Pro Eintrag sind `isActive` und eine Referenz auf ein `MonoScript` hinterlegt. |
| `projectDefines[]` | Benutzerdefinierte Präprozessorsymbole mit `isActive` und `define` pro Eintrag. Die Namen werden automatisch so angepasst, dass gültige Bezeichner entstehen. |
| `externalProjectPath` | Pfad zu einer eigenen `.csproj`. Ist der Pfad angegeben, führt die Build-Pipeline `dotnet publish` direkt für diese Datei aus, ohne eine csproj-Datei zu generieren, und übernimmt die Ausgabe als WASM-Modul. |

Die Build-Pipeline erfasst Skripte auf zwei Wegen. Üblicherweise wird die von `WasmBehaviour` abgeleitete Klasse als Komponente auf ein beliebiges GameObject in der Hierarchie des Wurzelobjekts gezogen, da der Build-Prozessor diese Hierarchie durchsucht. Für Hilfstypen oder dynamisch aufgerufene Callbacks, die nie als Komponente hinzugefügt werden, wird das `MonoScript` in `includedScripts` eingetragen.

## Präprozessorsymbole beim Kompilieren [#compile-defines]

Die generierte csproj-Datei definiert je nach Inhaltstyp genau eines der Symbole `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` oder `CVR_SCRIPTING_CONTEXT_WORLD` sowie alle benutzerdefinierten Symbole aus `projectDefines`.

Das Symbol für den Inhaltstyp ist seit CCK 4.0.2 Preview.3 wichtiger, weil Weltmodule den Welt-Linker verwenden und Prop- und Avatarmodule den Prop-Linker. Dem Prop-Linker fehlen die Bindungen für Objekterstellung, globale Render- und Physikeinstellungen, `Input`, GPU-Berechnungen, `World`, `WorldSettings`, `WorldPermissions` und `FileStorage`. Entsprechende Aufrufe lassen sich in Prop- und Avatarskripten kompilieren, bleiben zur Laufzeit aber wirkungslos. Code für Funktionen, die nur in Welten verfügbar sind, sollte deshalb mit `#if CVR_SCRIPTING_CONTEXT_WORLD` auf diesen Inhaltstyp beschränkt werden. Die Aufteilung ist im [Linker-Abschnitt unter Berechtigungen](permissions.md#layer-1-the-linker) beschrieben.

Die Skriptumgebung definiert zusätzlich `CVR_SCRIPTING_ENVIRONMENT` (`WasmScripting.WasmBehaviour` verwendet das Symbol am Dateianfang). Damit lassen sich Unity-Werkzeuge für den Editor von dem Code trennen, der für WASM kompiliert wird. Typen, die nur im Editor verfügbar sind, lassen sich beispielsweise mit `#if !CVR_SCRIPTING_ENVIRONMENT` vom WASM-Build ausschließen.

## Methodenaufrufe [#invoke-and-call]

Innerhalb eines Skripts genügen gewöhnliche C#-Methodenaufrufe. Wird eine Methode des Behaviours über das `UnityEvent`-System von Unity aufgerufen, etwa über `Button.onClick`, schreibt der Build-Prozessor die persistenten Aufrufe so um, dass sie über `TriggerScriptEvent(...)` laufen. Der Ablauf ist unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) beschrieben.

## Aktuelle Einschränkungen [#current-limitations]

Damit der Generator den Code für die Serialisierung erzeugen kann, muss jede von `WasmBehaviour` abgeleitete Klasse und jede eigene Klasse mit `[WasmSerialized]` als `partial` deklariert sein.

Skripte auf Prefabs außerhalb der Hauptszene werden aufgrund einer Einschränkung des CCK nicht in das WASM-Modul aufgenommen. Die benötigten Objekte werden deshalb in der Hauptszene platziert, bleiben bis zum Einsatz inaktiv und werden von dort aus instanziiert. Auch beim Durchsuchen der Hierarchie eines Prefabs außerhalb der Szene treten Berechtigungsfehler auf, weil die Objekte darin den Geltungsbereich `CVRScriptScopeContext.None` erhalten und jede Zugriffsprüfung diesen Wert ablehnt.

Im aktuellen Client scheitern Avatarskripte an den Zugriffsprüfungen, weil das Wurzelobjekt eines Avatars den Besitzerkontext `None` erhält. Deshalb löst bei Avataren jede Bindung, die `CheckAccess` aufruft, eine Ausnahme aus. Einzelheiten stehen im [Abschnitt zum Skriptkontext unter Berechtigungen](permissions.md#layer-2-the-script-context).

Da Felder vom Typ `ScriptableObject` nicht unterstützt werden, sollten gemeinsam genutzte Daten in serialisierten Feldern einer `WasmBehaviour`-Komponente gespeichert werden.

`[DefaultExecutionOrder]` hat keinen Einfluss darauf, wann die Skripte im Verhältnis zu den eingebauten Systemen von Unity und CVR ausgeführt werden. Auch die Reihenfolge der Behaviours innerhalb derselben VM sollte nicht vorausgesetzt werden. Soll Code nach allen anderen Aufrufen laufen, stehen dafür `PostUpdate`, `PostLateUpdate` oder `PostFixedUpdate` zur Verfügung (siehe [Ausführungsreihenfolge unter Ereignisse](events.md#execution-order)).

Ein `Animator` kann die Felder eines `WasmBehaviour` nicht animieren. Der Zustand wird daher über Methodenaufrufe im Skript gesteuert.

`StartCoroutine` und asynchrone Abläufe laufen auf dem einzigen WASM-Thread und geben die Kontrolle zwischen den Wartepunkten nicht an Unity zurück. Für regelmäßig wiederkehrende Aufgaben eignen sich `Update` oder `FixedUpdate`.

## Prüfung vor dem Build [#before-you-build]

Vor dem Build ist zu prüfen, ob das Wurzelobjekt einen `CCKWasmProjectDescriptor` trägt und jeder über `MonoScript` referenzierte Typ von `WasmBehaviour` erbt und als `partial` deklariert ist. Das Skript sollte weder auf fehlende APIs wie `Application`, `System.IO` und `System.Net` noch in Props oder Avataren auf APIs zugreifen, die nur für Welten verfügbar sind (siehe [Nicht verfügbare APIs](api/not-exposed.md)). Es sollte außerdem nicht von den oben genannten gesperrten Unity-Ereignissen abhängen.

Zustand, der ins Spiel übernommen werden soll, muss in Feldern liegen, die nach den Standardregeln serialisiert werden oder mit `[WasmSerialized]` gekennzeichnet sind. Jedes GameObject, das zur Laufzeit instanziiert werden soll, muss bereits in der Hauptszene vorhanden sein, wobei es dort deaktiviert sein darf. Ein `WasmBehaviour` darf keine Felder vom Typ `ScriptableObject` enthalten.

## Quelle [#source]

| Quelle | Inhalt |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Von `MonoBehaviour` abgeleitete Basisklasse für WASM-Skripte mit leeren Stubs für `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` und `OnConnectedToServer`. |
| Namensraum `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Felder des Projektdeskriptors (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Die Vorlage für `Assets > Create > CVR Wasm Behavior (C#)`. |

## Verwandte Themen [#related]

Unter [Ereignisse](events.md) sind alle Ereignisse mit ihren Signaturen aufgeführt. Die Seite [Berechtigungen](permissions.md) erläutert, wann ein Aufruf eine `WasmAccessDeniedException` auslösen kann. Die [Build-Pipeline](build-pipeline.md) beschreibt den Ablauf, der über die Build-Schaltfläche im CCK gestartet wird.
