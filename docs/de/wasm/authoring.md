---
title: Ein WASM-Skript schreiben
description: "So schreibst du ein WASM-Skript für CVR: Erstelle die C#-Datei, leite die Klasse von WasmBehaviour ab, binde Ereignisse ein und registriere das Skript im Projektdeskriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ein WASM-Skript ist eine C#-Klasse, die von `WasmBehaviour` erbt. Erstelle das Skript in einem Unity-Projekt mit dem CCK-WASM-Paket (`Assets > Create > CVR Wasm Behavior (C#)`). Häng einen `CCKWasmProjectDescriptor` an das Wurzelobjekt des Avatars, Props oder der Welt. Füge dann die Komponente einem beliebigen untergeordneten Objekt hinzu oder trag das Skript in die Liste `includedScripts` des Deskriptors ein. Methoden, deren Namen einem Wert der Enums `UnityEvents` oder `GameEvents` entsprechen, werden automatisch erkannt und zur Laufzeit aufgerufen.

## Voraussetzungen

Du brauchst eine Unity-Version, die zum CVR CCK passt, und das Paket `CVR.CCK.Wasm` in deinem Projekt. Für den ersten Build brauchst du eine Internetverbindung. Die Build-Pipeline lädt das .NET 10 Preview SDK, WASI SDK 25 und das CCK-WASM-Modul 0.0.86 nach `ChilloutVR/CVRBuildTools/` in deinem lokalen Anwendungsdatenordner (unter Windows `%LOCALAPPDATA%`).

## Ein Behaviour erstellen

Wähle in Unity Assets > Create > CVR Wasm Behavior (C#). Die neue Datei basiert auf dieser Vorlage.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Die Klasse muss direkt oder über eine andere Klasse von `WasmBehaviour` erben. Damit du sie an GameObjects hängen kannst, muss sie konkret sein. `WasmBuildProcessor` überspringt außerdem abstrakte Typen in der Liste des Deskriptors.

Behalte das Schlüsselwort `partial` bei. Das gilt für deine von `WasmBehaviour` abgeleitete Klasse und für jede eigene Klasse mit `[WasmSerialized]`. Die Build-Pipeline erzeugt den zweiten Teil der Klasse, der sie mit dem Serializer verbindet. Eine von `WasmBehaviour` abgeleitete Klasse ohne `partial` lässt sich zwar kompilieren, wird aber nicht korrekt serialisiert. Beim Build fällt der Fehler deshalb leicht durch.

Du kannst einen dateibezogenen Namensraum oder einen einzelnen Typ auf oberster Ebene pro Datei verwenden. Die CCK-Pipeline kompiliert nur Dateien, deren Pfade sie erfasst, und lässt den Rest der Unity-`asmdef` außen vor.

## Auf Ereignisse reagieren

Der Build-Prozessor erkennt Ereignisfunktionen am Methodennamen. Gib einer öffentlichen oder privaten Methode den Namen eines Werts aus einem der beiden Enums. Sie wird dann automatisch aufgerufen.

### Unity-Ereignisse (Auswahl)

Hier sind die häufigsten Unity-Ereignisse. Die vollständige Liste findest du unter [Ereignisse](./events.md).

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

### Spielereignisse

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` wird nur bei einem Besitzerwechsel ausgelöst. `Networking.GetInstanceOwner()` gibt im aktuellen Spielbuild keinen echten Spieler zurück. Damit kannst du den aktuellen Besitzer aus einem Skript nicht ermitteln. Soll ein Spieler den gemeinsamen Zustand verwalten, verwende das Muster mit der kleinsten Netzwerk-ID aus [Netzwerk](networking.md#authority-patterns).

### Gesperrte Unity-Ereignisse

`WasmBehaviour` enthält Stubs für `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` und `OnApplicationPause(bool)`. Die Methoden laufen auch dann nicht, wenn du sie definierst. Die Stubs stehen im Block `#if !CVR_SCRIPTING_ENVIRONMENT` von `WasmScripting.WasmBehaviour`.

## Zustand serialisieren

Öffentliche Felder werden standardmäßig serialisiert. Mit den Attributen aus `WasmScripting` kannst du das pro Feld ändern.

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

Ohne Attribut werden grundlegende C#-Typen (`int`, `bool`, `string`, `float`, ...), Referenzen auf `UnityEngine.Object`, Arrays, `IList<T>` und `IDictionary<K,V>` standardmäßig serialisiert (Quelle: `WasmScripting.allow`). Die vollständigen Regeln stehen unter [Serialisierung](serialization.md).

## Skript am Wurzelobjekt einrichten

Das oberste GameObject des Avatars, Props oder der Welt braucht einen `CCKWasmProjectDescriptor`. Füge ihn im Inspector über `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` hinzu. Die Felder gehören zu `WasmScripting.CCKWasmProjectDescriptor`.

| Feld | Zweck |
| --- | --- |
| `enableDebugging` | Baut mit der Konfiguration `Debug`. Das dauert länger und schließt Debugsymbole ein. Im Play Mode wird die Option auch automatisch umgeschaltet. |
| `enableReflection` | Lässt `<IlcDisableReflection>true</IlcDisableReflection>` in der generierten csproj-Datei weg. Das aktiviert Reflection zur Laufzeit, vergrößert die `.wasm` aber deutlich. |
| `includedScripts[]` | C#-Skripte, die auch ohne zugehörige Komponente in der Hierarchie ins Modul kompiliert werden. Jeder Eintrag enthält `isActive` und eine `MonoScript`-Referenz. |
| `projectDefines[]` | Eigene Präprozessorsymbole (`isActive` und `define`). Die Namen werden automatisch in gültige Bezeichner umgewandelt. |
| `externalProjectPath` | Pfad zu deiner eigenen `.csproj`. Ist ein Pfad gesetzt, führt die Pipeline `dotnet publish` direkt für diese Datei aus, überspringt die Erzeugung der csproj-Datei und übernimmt die Ausgabe als Modul. |

Die Pipeline kann dein Skript auf zwei Wegen finden. Normalerweise ziehst du deine von `WasmBehaviour` abgeleitete Klasse auf ein GameObject in der Hierarchie des Wurzelobjekts. Der Build-Prozessor durchsucht diese Hierarchie automatisch. Für Hilfstypen oder Rückrufe, die du dynamisch aufrufst und nie als Komponente hinzufügst, trag das `MonoScript` in `includedScripts` ein.

## Präprozessorsymbole beim Kompilieren

Die generierte csproj-Datei definiert passend zum Inhaltstyp genau eines der Symbole `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` oder `CVR_SCRIPTING_CONTEXT_WORLD`. Dazu kommen die eigenen Symbole aus `projectDefines`.

Das Symbol für den Inhaltstyp spielt inzwischen eine größere Rolle. Seit CCK 4.0.2 Preview.3 nutzt ein Weltmodul den Welt-Linker. Prop- und Avatarmodule verwenden den Prop-Linker. Ihm fehlen Objekterstellung, globale Render- und Physikeinstellungen, `Input`, Compute-Funktionen, `World`, `WorldSettings`, `WorldPermissions` und `FileStorage`. Solche Aufrufe in Props und Avataren kompilieren, bleiben zur Laufzeit aber wirkungslos. Schließe Code, der nur in Welten laufen soll, daher mit `#if CVR_SCRIPTING_CONTEXT_WORLD` ein. Wie die Bindungen aufgeteilt sind, erfährst du im [Linker-Abschnitt unter Berechtigungen](permissions.md#layer-1-the-linker).

In der Skriptumgebung ist auch `CVR_SCRIPTING_ENVIRONMENT` definiert (`WasmScripting.WasmBehaviour` verwendet es am Anfang der Datei). Damit kannst du Unity-Werkzeuge für den Editor vom Code für WASM trennen. Schließe Typen, die nur im Editor verfügbar sind, zum Beispiel mit `#if !CVR_SCRIPTING_ENVIRONMENT` ein.

## Methoden aufrufen

Innerhalb deines Skripts verwendest du normale C#-Methodenaufrufe. Aufrufe aus dem `UnityEvent`-System von Unity (etwa über `Button.onClick`) leitet der Build-Prozessor für dich um. Er schreibt die dauerhaft hinterlegten Aufrufe so um, dass sie über `TriggerScriptEvent(...)` laufen. Unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) steht, wie das funktioniert.

## Aktuelle Einschränkungen

Jede von `WasmBehaviour` abgeleitete Klasse und jede eigene Klasse mit `[WasmSerialized]` muss als `partial` deklariert sein. Der Generator für die Serialisierung braucht dieses Schlüsselwort.

Das CCK nimmt Skripte auf Prefabs außerhalb der Hauptszene nicht in das WASM-Modul auf. Platziere die benötigten Objekte in der Hauptszene, lass sie bis zum Einsatz inaktiv und instanziiere sie von dort aus. Auch beim Durchsuchen der Hierarchie eines Prefabs außerhalb der Szene treten Berechtigungsfehler auf. Die Ermittlung des Geltungsbereichs stuft den Inhalt solcher Prefabs als `CVRScriptScopeContext.None` ein, und jede Zugriffsprüfung lehnt diesen Wert ab.

Avatarskripte scheitern im aktuellen Client an den Zugriffsprüfungen. Für das Wurzelobjekt eines Avatars ergibt sich der Besitzerkontext `None`. Deshalb löst jede Bindung, die `CheckAccess` aufruft, eine Ausnahme aus. Den Hintergrund findest du im [Abschnitt zum Skriptkontext unter Berechtigungen](permissions.md#layer-2-the-script-context).

Felder vom Typ `ScriptableObject` werden nicht unterstützt. Speichere gemeinsam genutzte Daten in serialisierten Feldern auf einer `WasmBehaviour`-Komponente.

`[DefaultExecutionOrder]` ändert die Ausführungsreihenfolge deiner Skripte gegenüber den eingebauten Systemen von Unity und CVR nicht. Auch auf die Reihenfolge der Behaviours in derselben VM solltest du dich nicht verlassen. Soll etwas nach allen anderen Aufrufen laufen, verwende `PostUpdate`, `PostLateUpdate` oder `PostFixedUpdate` (siehe [Ausführungsreihenfolge unter Ereignisse](events.md#execution-order)).

Ein `Animator` kann keine Felder eines `WasmBehaviour` animieren. Steuere diesen Zustand über Methodenaufrufe im Skript.

`StartCoroutine` und asynchrone Aufrufe laufen auf dem einzigen WASM-Thread und geben die Kontrolle zwischen Wartepunkten nicht an Unity zurück. Erledige regelmäßig anfallende Aufgaben in `Update` oder `FixedUpdate`.

## Vor dem Build

Prüf, ob das Wurzelobjekt einen `CCKWasmProjectDescriptor` hat und jeder über `MonoScript` referenzierte Typ von `WasmBehaviour` erbt und als `partial` deklariert ist. Meide APIs wie `Application`, `System.IO` und `System.Net`, die in WASM fehlen. Verwende in Props und Avataren nur die dort verfügbaren APIs ([Nicht verfügbare APIs](api/not-exposed.md) enthält die Liste) und meide die oben genannten gesperrten Unity-Ereignisse.

Zustand, den du ins Spiel übernehmen willst, gehört in Felder, für die die Standardregeln der Serialisierung gelten oder die mit `[WasmSerialized]` markiert sind. Jedes GameObject, das du zur Laufzeit instanziierst, muss bereits in der Hauptszene liegen. Es darf deaktiviert sein. Verwende in deinem `WasmBehaviour` keine Felder vom Typ `ScriptableObject`.

## Quelle

| Quelle | Inhalt |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Die von `MonoBehaviour` abgeleitete Basisklasse für WASM-Skripte. Sie enthält auch leere Stubs für `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` und `OnConnectedToServer`. |
| Namensraum `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Felder des Deskriptors (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Die Vorlage für `Assets > Create > CVR Wasm Behavior (C#)`. |

## Verwandte Seiten

Unter [Ereignisse](events.md) findest du alle Ereignisse samt Signaturen. [Berechtigungen](permissions.md) erklärt, warum ein Aufruf eine `WasmAccessDeniedException` auslösen kann. Die [Build-Pipeline](build-pipeline.md) beschreibt, was passiert, wenn du den Build im CCK startest.
