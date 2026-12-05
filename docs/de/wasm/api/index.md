---
title: API-Referenz
description: Welche Aufrufe ein WASM-Skript in CVR machen kann, wie die Importe heißen und welche Bindungen für Welt-, Prop- und Avatarskripte verfügbar sind.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Dein C#-Skript verwendet Unity-Typen und einige CVR-Typen (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Beim Kompilieren wird aus jedem dieser Aufrufe ein WASM-Import. Das Spiel löst den Import über einen von zwei Linkern auf. Weltskripte verwenden den Welt-Linker, Prop- und Avatarskripte den Prop-Linker. Der Welt-Linker enthält alle Bindungen des Prop-Linkers und bietet zusätzlich Objekterstellung, Zugriff auf globale Render- und Physikeinstellungen, Compute-Funktionen, `Input` und die APIs World, WorldSettings, WorldPermissions und FileStorage.

Dieser Abschnitt gilt für CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) mit dem Spielbuild public-scripting vom 28.11.2026 (Build 27001621).

## Seiten in diesem Abschnitt

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](bindings-surface.mdx) | Alle gebundenen Unity-Typen nach Namensraum mit Angaben zur Verfügbarkeit in Welten und Props |
| [CVR-Hostfunktionen](cvr-bindings.md) | Alle Importe im Modul `CVR` nach API mit ihren Zugriffsprüfungen |
| [LocalPlayer.CharacterController](character-controller.md) | Bewegung, Schwerkraft, Sprünge und Teleportation des lokalen Spielers |
| [Umfang der UnityEngine-API](unity-surface.md) | Die Unity-Typen, die du in der Praxis brauchst |
| [Nicht verfügbare APIs](not-exposed.md) | Welche APIs in der Sandbox fehlen und was du stattdessen verwenden kannst |
| [Verfügbare Attribute](available-attributes.md) | Attribute, die die WASM-Toolchain erkennt |
| [BufferReader und BufferWriter](buffer-reader-writer.md) | Hilfsfunktionen zum Packen von Binärdaten für Netzwerknachrichten und Dateien |
| [CVR-Eingabe](cvr-input.md) | Mit `CVR.CVRInput` die Eingaben des lokalen Spielers lesen und überschreiben |
| [CVR-Kameras](cvr-camera.md) | Die Stubs für `CVR.CVRCamera` und ihr Stand in diesem Build |
| [Welteinstellungen](world-settings.md) | Mit `CVR.WorldSettings` die Sichtbarkeit von Props und Spielern auf dem eigenen Client ändern |

## Wie ein Aufruf das Spiel erreicht

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Beim Kompilieren verwendest du die Wrapper aus dem WASM-Modul des CCK. Sie machen aus dem Aufruf eines Unity- oder CVR-Members einen WASM-Import, etwa mit dem Modulnamen `UnityEngine` und dem Importnamen `Transform_set_position_1`. Im Spiel übernimmt ein Host-Delegat im Welt- oder Prop-Linker den Import. Er prüft mit `WasmAccessManager.CheckAccess` die Besitzermaske, die Maske für den Geltungsbereich und den Geltungsbereich des Ziels. Dann führt er den eigentlichen Unity- oder CVR-Aufruf aus.

Die Wrapper für den Gast gehören zum WASM-Modul, das das CCK beim Build herunterlädt. Für den Host gibt es pro Typ eine generierte Klasse nach dem Muster `WasmScripting.Bindings.<Namespace>.<Type>Links`, zum Beispiel `WasmScripting.Bindings.UnityEngine.TransformLinks`. Das CCK und das Spiel enthalten jeweils eine Kopie in `Assembly-CSharp.dll`. Einige Unity-Bindungen sind von Hand in `WasmScripting.Bindings.Manual` geschrieben. Die CVR-APIs liegen in Binderklassen wie `WasmScripting.PlayerBindings`.

## Namen der Importe

Jeder Import gehört zu einem WASM-Modul, das nach dem C#-Namensraum des gebundenen Typs benannt ist. Die Module heißen `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` und für die CVR-APIs `CVR`. Die Namen der Importe folgen diesem Schema.

| Muster | Beispiel | Bedeutung |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Methode, `<n>` nummeriert die Überladungen |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter einer Eigenschaft |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter einer Eigenschaft |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

Bei verschachtelten Typen trennt ein Unterstrich die Typnamen (`ParticleSystem_MainModule`). Die Wrapper setzen die Namen für dich zusammen. Du siehst sie daher nur im Build-Log, in einer WASM-Trap-Meldung oder in den [Bindungsdaten](bindings-surface.mdx).

## Welt-Linker und Prop-Linker

Beim Start erstellt `WasmManager` zwei `Linker`-Objekte für dieselbe `Engine`. `BindingManager.BindWorld` befüllt den Welt-Linker und `BindingManager.BindProp` den Prop-Linker. Beim Laden von Inhalten instanziiert `WasmScriptingBridge` das Weltmodul mit `WasmManager.WorldLinker` und jedes Avatar- oder Prop-Modul mit `WasmManager.PropLinker`.

| Bindungsgruppe | Weltskripte | Prop-Skripte | Avatarskripte |
| --- | --- | --- | --- |
| Generierte Unity-Bindungen (die meisten Typen) | Ja | Ja, mit Zugriffsprüfung | Löst eine Ausnahme aus (siehe Hinweis unten) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, die Konstruktoren von `RenderParams` und alle `Graphics`-Aufrufe | Ja | Nein (Stubs) | Nein (Stubs) |
| Member gemeinsam nutzbarer Typen, die nur in Welten verfügbar sind (Objektkonstruktoren, globale Setter, direktes Rendern) | Ja | Nein (Stubs) | Nein (Stubs) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuell gebunden) | Ja | Nein (Stubs) | Nein (Stubs) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuell gebunden, ohne Zugriffsprüfung) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (manuell gebunden) | Ja | Ja, mit Zugriffsprüfung | Löst eine Ausnahme aus |
| `CVR` mit Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (siehe Hinweis unten) |
| `CVR` mit World, WorldSettings, WorldPermissions, FileStorage | Ja (jeder Member von `World` löst `NotImplementedException` aus) | Nein (Stubs) | Nein (Stubs) |

Die nur in Welten verfügbaren Member gemeinsam nutzbarer Typen erstellen Unity-Objekte oder ändern den globalen Zustand. Dazu gehören `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle Setter von `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, die Setter für Schatten in `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` und die Methoden für Befehlspuffer. Die [Bindungsübersicht](bindings-surface.mdx) führt sie pro Typ auf.

Ein Prop- oder Avatar-Modul lässt sich auch laden, wenn es eine Funktion importiert, die nur in Welten verfügbar ist. Vor dem Instanziieren ersetzt `WasmVM.FillNonLinkedWithEmptyStubs` jeden nicht aufgelösten Import durch einen leeren Stub. Der Aufruf hat keine Wirkung, löst keine Ausnahme aus und liefert `0`, `false`, ein mit Nullen initialisiertes Struct oder eine leere Zeichenkette. Bei Aufrufen, die ein Objekt zurückgeben, bekommst du das Handle `0`. Das Modul verpackt es als Objekt, weil nur `-1` für null steht. Eine Nullprüfung erkennt daher nicht, dass du das angeforderte Objekt gar nicht bekommen hast.

In diesem Spielbuild erkennt `CVRScriptContext` nur `CVRSpawnable` (Prop) und `CVRWorld` (Welt) als Wurzelobjekte. Für das Wurzelobjekt eines Avatars ergibt sich daher sowohl im Objektkontext als auch im Besitzerkontext `None`. Für `CheckAccess` müssen sich die Besitzermaske und der Besitzerkontext des Skripts überschneiden. Bei `None` gibt es keine Überschneidung. Deshalb löst jede Bindung mit Zugriffsprüfung im Avatarskript `WasmAccessDeniedException` aus, auch wenn die Prüfung jedes Ziel akzeptiert. Das betrifft alle Unity-Member außer `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` und `Object.ToString` sowie alle CVR-Member, die Daten ändern. Ohne Zugriffsprüfung funktionieren die Getter von `Player`, `Avatar`, `AvatarPoint`, `Prop` und `Portal`, die Getter von `LocalPlayer.CharacterController`, `Networking.SendMessage` und die übrigen Aufrufe von `Networking` sowie `WasmUtils.GetOwnerContext`. Rund 137 der gebundenen Member funktionieren im Avatar. Die [Typreferenz](types/) kennzeichnet sie einzeln. Code, der ohne Hostaufruf auskommt, etwa Berechnungen mit `Vector3`, `Quaternion` und `Mathf`, läuft direkt im Modul und funktioniert überall.

## Zugriffsprüfungen

`CheckAccess` erhält drei Argumente. Das sind die erforderliche Besitzermaske, die erforderliche Maske für den Geltungsbereich und der Geltungsbereich des Zielobjekts. Der Objektkontext ist bereits durch den jeweiligen Linker festgelegt.

| Kriterium | Werte | Woher der Wert kommt |
| --- | --- | --- |
| Besitzer | `Self`, `Other`, `Any` | Bei Props `Self` auf dem Client des Spielers, der das Prop gespawnt hat, sonst `Other`. Bei Welten `Any`, bei Avataren `None` |
| Geltungsbereich | `Self`, `ExternalContent`, `GameInternal`, `Any` | Pro Handle gilt für eigene Inhalte `Self`, für fremde Inhalte `ExternalContent` und für Prefab-Assets `None` |

Unity-Getter verlangen in der Regel `Self | ExternalContent` als Geltungsbereich. Setter verlangen üblicherweise `Self`. Du kannst damit auch fremde Inhalte lesen, aber nur deine eigenen ändern. Statische Member und Member von Werttypen haben meist kein Zielobjekt. In diesem Fall zählt bei der Zugriffsprüfung nur der Besitzerkontext. Sie lässt den Aufruf in Welt- und Prop-Skripten zu und löst in Avatarskripten weiterhin eine Ausnahme aus. In der Typreferenz sind diese Member mit „beliebiges Ziel“ gekennzeichnet. Siehe [Berechtigungen](../permissions.md).

## Die Tabellen lesen

| Spalte | Bedeutung |
| --- | --- |
| Import | Der Name im Modul `CVR` ohne Modulpräfix. |
| Besitzer / Geltungsbereich | Die Masken, die die Bindung an `CheckAccess` übergibt. Bei `none` entfällt der Aufruf von `CheckAccess`. |

Die Signaturen verwenden WASM-Typen. `i32` ist ein 32-Bit-Wert, der auch für Pointer in den Gastspeicher und für Längen verwendet wird. `i64` ist ein 64-Bit-Wert für Objekt-Handles. `f32` und `f64` sind Gleitkommatypen.

## Handles und Speicher

Objekte des Hosts werden als 64-Bit-Handles übergeben. Die unteren 32 Bits eines Handles enthalten den Slotindex, die oberen 32 Bits die Version. Die Zuordnungstabelle liegt in `WasmAccessManager`.

Behandle Handles als undurchsichtige Werte. Verwende sie nicht für Berechnungen oder zur dauerhaften Speicherung. Sobald ein Slot freigegeben wird, ändert sich seine Version. Wenn du das alte Handle verwendest, löst das `WasmInvalidHandleException` aus („Handle ... is stale“). `-1` ist das Null-Handle.

Für Rückgabewerte variabler Länge wie Zeichenketten oder Arrays ruft der Host den Gastexport `scripting_alloc(size)` auf. Er schreibt in den zugewiesenen Puffer und gibt einen Pointer sowie die Länge zurück. Ausnahmen des Hosts werden über `scripting_raise_exception` im Gast ausgelöst. In C# kannst du sie mit `try` und `catch` abfangen.

## Quelle

| Typ | Relevante Member |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Wählt den Linker für den jeweiligen Inhaltstyp aus. |
| `CVRScriptContext` | Ermittelt den Objekt- und den Besitzerkontext. |
| `WasmAccessManager` | Verwaltet Handles, ermittelt den Geltungsbereich und stellt `CheckAccess` bereit. |
| `RegisterBindings` | `RegisterWorld` und `RegisterProp`. |

## Siehe auch

Siehe [Architektur](../architecture.md), [Berechtigungen](../permissions.md) und [Grenzwerte](../limits.md).
