---
title: Berechtigungen und Zugriffskontrolle
description: Zugriffsregeln für WASM-Skripte in CVR, von der Auswahl des Welt- oder Prop-Linkers bis zur Prüfung von Besitzerkontext und Geltungsbereich in der jeweiligen Bindung.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

CVR begrenzt die Zugriffe eines WASM-Skripts auf zwei Ebenen. Zunächst bestimmt der Inhaltstyp den Linker, sodass APIs, die Welten vorbehalten sind, für Props und Avatare gar nicht erst bereitgestellt werden. Innerhalb der jeweiligen Bindung gleicht `WasmAccessManager.CheckAccess` anschließend den Besitzerkontext des Skripts und den Geltungsbereich des Zielobjekts mit den dort fest hinterlegten Masken ab. Lässt eine der beiden Masken den jeweiligen Wert nicht zu, löst die Prüfung eine `WasmAccessDeniedException` aus.

## Erste Ebene der Zugriffskontrolle (Linker) [#layer-1-the-linker]

Seit CCK 4.0.2 Preview.3 wird der Objektkontext zur Laufzeit nicht mehr geprüft. Die VMs für Welten werden mit dem Welt-Linker instanziiert, die VMs für Props und Avatare mit dem Prop-Linker (siehe [Architektur](architecture.md#two-linkers-world-and-prop)). Aufrufe wie `Object.Instantiate`, `FileStorage.WriteFile` oder `RenderSettings.fog = ...` sind Welten vorbehalten und im Prop-Linker daher nicht definiert. Weil beim Laden ein leerer Stub an die Stelle des Imports tritt, liefert der Aufruf in einem Prop oder Avatar einen Standardwert und löst keine Ausnahme aus. Dadurch ist beim ersten Aufruf möglicherweise nicht ersichtlich, dass die Funktion dort fehlt.

| Inhaltstyp | Linker | Zugriff auf APIs, die Welten vorbehalten sind |
| --- | --- | --- |
| Welt | Welt-Linker | Ja |
| Prop | Prop-Linker | Nein |
| Avatar | Prop-Linker | Nein |

Über die Präprozessorsymbole `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` und `CVR_SCRIPTING_CONTEXT_AVATAR` lässt sich schon beim Kompilieren auswählen, welcher Code für den jeweiligen Kontext eingebunden wird (siehe [WASM-Skripterstellung](authoring.md#compile-defines)).

## Zweite Ebene der Zugriffskontrolle (Skriptkontext) [#layer-2-the-script-context]

`CVRScriptContext` leitet den Objekt- und den Besitzerkontext der VM aus der Komponente `ICleanableContent` am Wurzelobjekt ab.

| Komponente am Wurzelobjekt | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, das der lokale Spieler gespawnt hat | `Prop` | `Self` |
| `CVRSpawnable`, das ein anderer Spieler gespawnt hat | `Prop` | `Other` |
| Alle übrigen Fälle, einschließlich `CVRAvatar` | `None` | `None` |

Die Kontextwerte sind in `CVRScriptObjectContext` und den zugehörigen Enums definiert. Das CCK enthält Kopien dieser Enums, darunter `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Der Wert `Avatar` ist aus `CVRScriptObjectContext` entfallen. Für die Auswahl des Rechenbudgets bleibt der Objektkontext maßgeblich (siehe [Grenzwerte](limits.md#compute-budget)).

:::caution[Avatar-Skripte im aktuellen Spiel-Build]
Beim Wurzelobjekt eines Avatars ergibt sich der Besitzerkontext `None`. Keine Besitzermaske lässt `None` zu, selbst `Any` nicht. Im Spiel-Build public-scripting vom 28.11.2026 (Build 27001621) schlagen deshalb alle Aufrufe aus Avatar-Skripten fehl, deren Bindung `CheckAccess` verwendet. Weiterhin möglich sind Aufrufe ohne diese Prüfung, etwa die meisten CVR-Getter wie `Player.GetAllPlayers` und `Avatar.GetWearer` sowie die Netzwerkaufrufe. Bei generierten Unity-Bindungen lösen selbst einfache Getter wie `Transform.position` eine `WasmAccessDeniedException` aus. Da der CCK-Testmodus im Editor stets `Self` / `Any` verwendet, zeigt sich dieses Verhalten erst beim Test im Spielclient.
:::

## Geltungsbereich eines Zielobjekts [#scope-of-a-target-object]

Sobald der Host ein Objekt als Handle bereitstellt, legt `WasmAccessManager.GetWrappedObjectScope` den Geltungsbereich nach der ersten zutreffenden Regel fest.

1. Objekten, die Teil eines Prefab-Assets sind, den Wert `None` zuweisen. Keine Maske lässt diesen Wert zu.
2. CVR-internen Objekten (`ContentTools.IsInternalObject`) den Wert `ExternalContent` zuweisen.
3. In einer Prop-VM Objekten unterhalb des Wurzelobjekts des Props den Wert `Self` zuweisen.
4. In einer Welt-VM Objekten in der Szene der Welt, die nicht zu `DontDestroyOnLoad` gehören, den Wert `Self` zuweisen.
5. Allen übrigen Objekten, etwa anderen Spielern, Avataren und Props, den Wert `ExternalContent` zuweisen.

Die Handles von Behaviours, die an das Skript übergeben werden, erhalten stets den Geltungsbereich `Self`. Der Wert `GameInternal` ist zwar im Enum definiert und kann in Fehlermeldungen erscheinen, wird in diesem Build jedoch auf keinem Codepfad zugewiesen.

Im Skript lässt sich mit `WasmUtils.GetScopeContext(obj)` der Geltungsbereich eines Objekts ermitteln. `WasmUtils.GetOwnerContext()` liefert den Besitzerkontext des Skripts selbst.

## CheckAccess [#checkaccess]

Die Prüfmethode ist in `WasmScripting.WasmAccessManager` definiert.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Die Methode prüft zuerst den Geltungsbereich und löst eine Ausnahme aus, falls `scopeContextMask & targetScopeContext` den Wert 0 ergibt. Anschließend prüft sie den Besitzerkontext und löst ebenfalls eine Ausnahme aus, wenn `ownerContextMask & OwnerContext` den Wert 0 ergibt. Bei einer fehlgeschlagenen Prüfung des Geltungsbereichs lautet die Meldung beispielsweise `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Eine fehlgeschlagene Prüfung des Besitzerkontexts meldet etwa `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Die Bindung ruft die Prüfung über `WasmBindingUtils.CheckAccess` auf. Tritt dabei eine Ausnahme auf, fängt die Bindung sie ab und leitet sie mit `WasmBindingUtils.RaiseException` an den Gast weiter, wo sie sich mit `try`/`catch` behandeln lässt. Der Host protokolliert jede weitergeleitete Ausnahme zusätzlich als Fehler.

## Beispiele [#worked-examples]

### Transform.position [#transformposition]

`TransformLinks` prüft den Geltungsbereich beim Getter und beim Setter anhand unterschiedlicher Masken.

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

Die Position eines Transforms lässt sich lesen, sofern ein Handle dafür vorliegt und der Transform nicht zu einem Prefab-Asset gehört. Verschieben lassen sich nur Transforms innerhalb des Inhalts, zu dem das Skript gehört.

### Prop.Destroy [#propdestroy]

`PropBindings` setzt beim Besitzerkontext die Maske `Self` voraus und lässt alle Geltungsbereiche zu. Weltskripte mit dem Besitzerkontext `Any` dürfen die Methode aufrufen, ebenso Prop-Skripte auf dem Client des Spielers, der das Prop gespawnt hat. Der Aufruf aus einer Kopie des Props auf einem anderen Client ist unzulässig.

### LocalPlayer.Respawn [#localplayerrespawn]

Da `LocalPlayerBindings` mit `(Any, Any, Any)` prüft und die Funktion in beiden Linkern verfügbar ist, lässt sich der Respawn des lokalen Spielers sowohl aus Welt- als auch aus Prop-Skripten auslösen.

## Typische Zugriffsregeln [#rules-of-thumb]

Die folgenden Regeln gelten für die meisten generierten Bindungen, wobei einzelne Bindungen davon abweichen können.

| Art des Aufrufs | Besitzerkontext | Geltungsbereich |
| --- | --- | --- |
| Instanz-Getter | `Any` | `Self` oder `ExternalContent` |
| Instanz-Setter und andere zustandsändernde Methoden | `Any` | `Self` |
| Objektparameter, die als Handles übergeben werden | `Any` | Üblicherweise dieselbe Maske wie für das Zielobjekt |
| Statische Hilfsfunktionen für Werttypen (`Vector3`, `Mathf`, `Quaternion`) | Keine Prüfung | Keine Prüfung wegen Ausführung im Gast |
| CVR-Getter (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Meist keine Prüfung | Meist keine Prüfung |
| Zustandsändernde CVR-Methoden (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` bei `Prop.Destroy` | `Any` oder der Geltungsbereich des Zielobjekts |

In der Regel sind Lesezugriffe auch auf fremde Inhalte möglich, während Schreibzugriffe auf den Inhalt des Skripts beschränkt bleiben. Das Fehlerbild zeigt, welche Prüfung einen Aufruf verhindert hat oder ob die Funktion im jeweiligen Linker fehlt.

| Symptom | Ursache und Lösung |
| --- | --- |
| "requires Self scope" | Das Zielobjekt liegt außerhalb der Hierarchie des Wurzelobjekts des Inhalts. Als Ziel eignet sich ein Objekt unterhalb dieses Wurzelobjekts. |
| "requires Self owner context" | Die Funktion lässt sich nur auf dem Client des Besitzers aufrufen. Der Besitzerkontext sollte zuerst mit `WasmUtils.GetOwnerContext()` geprüft werden. |
| Keine Wirkung und keine Ausnahme | Das Skript läuft in einem Prop oder Avatar, die Funktion ist jedoch Welten vorbehalten. |

## Quelle [#source]

| Typ | Aufgabe |
| --- | --- |
| `CVRScriptContext` | Ableitung des Objekt- und Besitzerkontexts aus der Komponente am Wurzelobjekt. |
| `WasmAccessManager` | Handle-Tabelle und Implementierung von `GetWrappedObjectScope` und `CheckAccess`. |
| `WasmBindingUtils` | Wrapper für `CheckAccess`, Weiterleitung mit `RaiseException` und Benennung von Geltungsbereich und Besitzerkontext. |
| `WasmAccessDeniedException` | Ausnahmetyp. |
| `WasmScripting.CVRScriptContext` | CCK-Kopie mit den ausschließlich im Editor verwendeten Ersatzwerten `Self` / `Any`. |

## Verwandte Themen [#related]

Unter [Weltberechtigungen](world-permissions.md) sind die zusätzlichen Berechtigungen beschrieben, die Spieler eigens freigeben müssen. Die [Architektur](architecture.md) erläutert, wie die API-Bindungen auf beide Linker verteilt sind. Die Seite [CVR-Hostfunktionen](api/cvr-bindings.md) führt die Masken der einzelnen Funktionen auf.
