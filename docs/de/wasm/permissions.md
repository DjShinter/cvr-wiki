---
title: Berechtigungen und Zugriffskontrolle
description: Wie CVR die Zugriffe eines WASM-Skripts über den Welt-Linker oder Prop-Linker, den Besitzerkontext, den Geltungsbereich und Zugriffsprüfungen in den Bindungen einschränkt.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Welche Zugriffe deinem WASM-Skript offenstehen, entscheidet sich auf zwei Ebenen. Zuerst bestimmt der Inhaltstyp den Linker. APIs, die Welten vorbehalten sind, stehen Props und Avataren dadurch gar nicht zur Verfügung. Innerhalb einer Bindung vergleicht `WasmAccessManager.CheckAccess` den Besitzerkontext des Skripts und den Geltungsbereich des Zielobjekts mit den fest in der Bindung hinterlegten Masken. Passt einer der beiden Werte nicht zur jeweiligen Maske, löst die Prüfung eine `WasmAccessDeniedException` aus.

## Erste Ebene (Linker)

Seit CCK 4.0.2 Preview.3 entfällt die Prüfung des Objektkontexts zur Laufzeit. VMs für Welten werden mit dem Welt-Linker instanziiert, die für Props und Avatare mit dem Prop-Linker (siehe [Architektur](architecture.md#two-linkers-world-and-prop)). Funktionen, die nur Welten zur Verfügung stehen, etwa `Object.Instantiate`, `FileStorage.WriteFile` oder `RenderSettings.fog = ...`, sind im Prop-Linker gar nicht definiert. Beim Laden ersetzt ein leerer Stub den Import. Rufst du die Funktion in einem Prop oder Avatar auf, erhältst du einen Standardwert, und es wird keine Ausnahme ausgelöst. Das kann beim ersten Versuch verwirren.

| Inhalt | Linker | Zugriff auf APIs für Welten |
| --- | --- | --- |
| Welt | Welt-Linker | Ja |
| Prop | Prop-Linker | Nein |
| Avatar | Prop-Linker | Nein |

Verwende die Präprozessorsymbole `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` und `CVR_SCRIPTING_CONTEXT_AVATAR`, wenn du je nach Kontext schon beim Kompilieren anderen Code einbinden willst (siehe [Ein WASM-Skript schreiben](authoring.md#compile-defines)).

## Zweite Ebene (Skriptkontext)

`CVRScriptContext` bestimmt den Kontext der VM anhand der Komponente `ICleanableContent` am Wurzelobjekt.

| Komponente am Wurzelobjekt | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, vom lokalen Spieler gespawnt | `Prop` | `Self` |
| `CVRSpawnable`, von einem anderen Spieler gespawnt | `Prop` | `Other` |
| Alles andere, einschließlich `CVRAvatar` | `None` | `None` |

Die Enums sind `CVRScriptObjectContext` und die zugehörigen Kontext-Enums. Im CCK gibt es Kopien davon, etwa `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` ist kein Wert von `CVRScriptObjectContext` mehr. Der Objektkontext bestimmt weiterhin das Rechenbudget (siehe [Grenzwerte](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
Für das Wurzelobjekt eines Avatars ergibt sich der Besitzerkontext `None`. Zu `None` passt keine Besitzermaske, auch `Any` greift hier nicht. Im Spielbuild public-scripting vom 28.11.2026 (Build 27001621) schlägt deshalb bei Avatar-Skripten jede Bindung fehl, die `CheckAccess` aufruft. Avatar-Skripte können weiterhin Bindungen ohne diese Prüfung aufrufen. Dazu zählen die meisten CVR-Getter wie `Player.GetAllPlayers` und `Avatar.GetWearer` sowie die Netzwerkaufrufe. Generierte Unity-Bindungen lösen selbst bei einfachen Gettern wie `Transform.position` eine `WasmAccessDeniedException` aus. Der Testmodus des CCK im Editor verwendet immer `Self` / `Any`. Du bemerkst das Verhalten daher erst beim Test im Client.
:::

## Geltungsbereich eines Zielobjekts

Wenn der Host ein Objekt als Handle bereitstellt, legt `WasmAccessManager.GetWrappedObjectScope` seinen Geltungsbereich nach der ersten zutreffenden Regel fest.

1. Teil eines Prefab-Assets: `None`. Keine Maske lässt diesen Wert zu.
2. CVR-internes Objekt (`ContentTools.IsInternalObject`): `ExternalContent`.
3. Die VM gehört zu einem Prop und das Objekt ist ein untergeordnetes Objekt des Prop-Wurzelobjekts: `Self`.
4. Die VM gehört zu einer Welt und das Objekt liegt in der Szene der Welt (außerhalb von `DontDestroyOnLoad`): `Self`.
5. Alles andere, etwa andere Spieler, Avatare und Props: `ExternalContent`.

Behaviour-Handles, die dein Skript erhält, haben immer den Geltungsbereich `Self`. `GameInternal` ist im Enum definiert und taucht in Fehlermeldungen auf, wird in diesem Build aber nirgends zugewiesen.

Im Skript fragst du mit `WasmUtils.GetScopeContext(obj)` den Geltungsbereich eines Objekts und mit `WasmUtils.GetOwnerContext()` deinen eigenen Besitzerkontext ab.

## CheckAccess

Die Prüfung steckt in `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Die Methode prüft zuerst den Geltungsbereich und löst eine Ausnahme aus, wenn `scopeContextMask & targetScopeContext` den Wert 0 ergibt. Danach prüft sie den Besitzerkontext und löst eine Ausnahme aus, wenn `ownerContextMask & OwnerContext` den Wert 0 ergibt. Eine fehlgeschlagene Prüfung des Geltungsbereichs meldet etwa `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`, eine fehlgeschlagene Prüfung des Besitzerkontexts etwa `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Die Bindungen rufen die Prüfung über `WasmBindingUtils.CheckAccess` auf. Die Bindung fängt die Ausnahme ab und leitet sie mit `WasmBindingUtils.RaiseException` an den Gast weiter. Dort kannst du sie mit `try`/`catch` abfangen. Der Host schreibt jede weitergeleitete Ausnahme zusätzlich als Fehler ins Log.

## Beispiele

### Transform.position

In `TransformLinks` verwenden Getter und Setter verschiedene Masken für den Geltungsbereich.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Du kannst also die Position jedes Transforms lesen, für das du ein Handle bekommst, mit Ausnahme von Prefab-Assets. Verschieben kannst du nur Transforms in deinem eigenen Inhalt.

### Prop.Destroy

`PropBindings` verlangt den Besitzerkontext `Self` und erlaubt jeden Geltungsbereich. Weltskripte mit Besitzerkontext `Any` dürfen die Methode aufrufen. Ein Prop darf sie nur auf dem Client des Spielers aufrufen, der es gespawnt hat.

### LocalPlayer.Respawn

`LocalPlayerBindings` prüft `(Any, Any, Any)`. Die Funktion ist in beiden Linkern verfügbar, sodass Welt- und Prop-Skripte den lokalen Spieler respawnen lassen können.

## Faustregeln

Die Tabelle gilt für die meisten generierten Bindungen. Einzelne Bindungen können davon abweichen.

| Art des Aufrufs | Besitzerkontext | Geltungsbereich |
| --- | --- | --- |
| Instanz-Getter | `Any` | `Self` oder `ExternalContent` |
| Instanz-Setter und Methoden, die den Zustand ändern | `Any` | `Self` |
| Als Handle übergebene Objektparameter | `Any` | Meist anhand derselben Maske geprüft wie das Ziel |
| Statische Hilfsfunktionen für Werttypen (`Vector3`, `Mathf`, `Quaternion`) | Keine Prüfung | Keine Prüfung, da sie im Gast laufen |
| CVR-Getter (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Meist keine Prüfung | Meist keine Prüfung |
| CVR-Methoden, die den Zustand ändern (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` bei `Prop.Destroy` | `Any` oder der Geltungsbereich des Ziels |

In der Regel kannst du frei lesen und nur in deinem eigenen Inhalt schreiben. Wenn ein Aufruf fehlschlägt, erkennst du am Verhalten, welche Prüfung ihn aufgehalten hat.

| Symptom | Ursache und Lösung |
| --- | --- |
| "requires Self scope" | Dein Aufruf greift auf ein Objekt außerhalb deines Wurzelobjekts zu. Verwende ein Objekt unter deinem eigenen Wurzelobjekt. |
| "requires Self owner context" | Der Aufruf funktioniert nur auf dem Client, dem der Inhalt gehört. Prüfe zuerst `WasmUtils.GetOwnerContext()`. |
| Keine Ausnahme, aber es passiert nichts | Die Funktion steht nur Welten zur Verfügung und dein Skript läuft in einem Prop oder Avatar. |

## Quelle

| Typ | Aufgabe |
| --- | --- |
| `CVRScriptContext` | Ermittelt den Objekt- und Besitzerkontext anhand der Komponente am Wurzelobjekt. |
| `WasmAccessManager` | Verwaltet die Handle-Tabelle und stellt `GetWrappedObjectScope` und `CheckAccess` bereit. |
| `WasmBindingUtils` | Kapselt `CheckAccess` und stellt `RaiseException` sowie die Namen für Geltungsbereich und Besitzerkontext bereit. |
| `WasmAccessDeniedException` | Ausnahmetyp. |
| `WasmScripting.CVRScriptContext` | Kopie im CCK mit den Ersatzwerten `Self` / `Any`, die nur im Editor gelten. |

## Siehe auch

[Weltberechtigungen](world-permissions.md) beschreibt die zusätzlichen Berechtigungen, denen Spieler zustimmen müssen. [Architektur](architecture.md) erklärt die Aufteilung auf zwei Linker. [CVR-Hostfunktionen](api/cvr-bindings.md) führt die Masken für jede Funktion auf.
