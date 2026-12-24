---
title: API-Referenz
description: Die verfügbaren Aufrufe und Importnamen für WASM-Skripte in CVR sowie die Unterschiede zwischen den Bindungen für Welten, Props und Avatare.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C#-Skripte können auf Unity-Typen und eine kleine Auswahl von CVR-Typen zugreifen (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Beim Kompilieren entsteht aus jedem Aufruf ein WASM-Import, den das Spiel bei Weltskripten über den Welt-Linker und bei Prop- und Avatarskripten über den Prop-Linker auflöst. Der Welt-Linker enthält sämtliche Bindungen des Prop-Linkers. Zusätzlich erlaubt er das Erstellen von Objekten und den Zugriff auf den globalen Render- und Physikzustand, auf Compute-Funktionen, auf `Input` sowie auf die APIs World, WorldSettings, WorldPermissions und FileStorage.

Die Referenz beschreibt CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) in Verbindung mit dem Spiel-Build public-scripting vom 8. Dezember 2026 (Build 27217775). Dieser Build entspricht der stabilen Version 2026.4.0 mit Skripting.

## Übersicht der Referenzseiten [#pages-in-this-section]

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](bindings-surface.mdx) | Nach Namensraum geordnete Liste aller gebundenen Unity-Typen mit Angaben zur Verfügbarkeit in Welten und Props |
| [CVR-Hostfunktionen](cvr-bindings.md) | Sämtliche Importe des Moduls `CVR`, nach API gruppiert und mit den zugehörigen Zugriffsprüfungen |
| [LocalPlayer.CharacterController](character-controller.md) | Steuerung von Bewegung, Schwerkraft, Sprüngen und Teleportation des lokalen Spielers |
| [Umfang der UnityEngine-API](unity-surface.md) | Praxisübersicht über die wichtigsten Unity-Typen für Skripte |
| [Nicht verfügbare APIs](not-exposed.md) | Einschränkungen der Sandbox und verfügbare Alternativen |
| [Verfügbare Attribute](available-attributes.md) | Von der WASM-Toolchain unterstützte Attribute |
| [BufferReader und BufferWriter](buffer-reader-writer.md) | Hilfsfunktionen zum Packen von Binärdaten für Netzwerknachrichten und Dateiinhalte |
| [CVR-Eingabe](cvr-input.md) | Abfrage und Überschreiben der Eingaben des lokalen Spielers über `CVR.CVRInput` |
| [CVR-Kameras](cvr-camera.md) | Stubs für `CVR.CVRCamera` und deren Status im beschriebenen Build |
| [Welteinstellungen](world-settings.md) | Einstellungen für die lokale Sichtbarkeit von Props und Spielern über `CVR.WorldSettings` |

## Ablauf eines Aufrufs im Spiel [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Beim Kompilieren gegen die Shims im WASM-Modul des CCK wird der Zugriff auf ein API-Element von Unity oder CVR als WASM-Import umgesetzt, beispielsweise im Modul `UnityEngine` unter dem Namen `Transform_set_position_1`. Im Spiel übernimmt ein Hostdelegat im Welt- oder Prop-Linker die Ausführung. Vor dem eigentlichen Unity- oder CVR-Aufruf prüft er mit `WasmAccessManager.CheckAccess` die Besitzermaske, die Maske für den Geltungsbereich und den Geltungsbereich des Zielobjekts.

Die Shims für den Gast sind Teil des WASM-Moduls, das das CCK beim Build herunterlädt. Für die Hostseite wird pro Typ eine Klasse nach dem Muster `WasmScripting.Bindings.<Namespace>.<Type>Links` generiert, etwa `WasmScripting.Bindings.UnityEngine.TransformLinks`. Diese Klassen liegen sowohl im CCK als auch im Spiel in der jeweiligen `Assembly-CSharp.dll`. Einige Unity-Bindungen werden in `WasmScripting.Bindings.Manual` von Hand definiert, während die CVR-APIs in Binderklassen wie `WasmScripting.PlayerBindings` implementiert sind.

## Namen der Importe [#import-naming]

Der C#-Namensraum des gebundenen Typs bestimmt, zu welchem WASM-Modul ein Import gehört. Die Module heißen `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI` und `Unity.AI.Navigation` sowie `TMPro` und, für die CVR-APIs, `CVR`. Innerhalb der Module gilt das folgende Namensschema.

| Muster | Beispiel | Bedeutung |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Methode mit `<n>` als Nummer der Überladung |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter für eine Eigenschaft |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter für eine Eigenschaft |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

Bei verschachtelten Typen werden die Typnamen durch einen Unterstrich verbunden (`ParticleSystem_MainModule`). Da die Shims die Importnamen automatisch bilden, erscheinen sie nur in Build-Logs, in Meldungen zu WASM-Traps oder in den [Bindungsdaten](bindings-surface.mdx).

## Welt-Linker und Prop-Linker [#world-linker-versus-prop-linker]

Beim Start legt `WasmManager` zwei `Linker`-Objekte an, die sich eine `Engine` teilen. `BindingManager.BindWorld` registriert die Bindungen für den Welt-Linker, `BindingManager.BindProp` die für den Prop-Linker. Sobald Inhalte geladen werden, instanziiert `WasmScriptingBridge` das Weltmodul über `WasmManager.WorldLinker` und die Module für Avatare und Props über `WasmManager.PropLinker`.

| Bindungsgruppe | Weltskripte | Prop-Skripte | Avatarskripte |
| --- | --- | --- | --- |
| Generierte Bindungen für die meisten Unity-Typen | Ja | Ja, mit Zugriffsprüfung | Ausnahme beim Aufruf (siehe Hinweis zu Avataren) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, die Konstruktoren von `RenderParams` und alle `Graphics`-Aufrufe mit Ausnahme der Überladung von `DrawMeshInstanced` mit zwölf Argumenten | Ja | Nein (Stubs) | Nein (Stubs) |
| Nur in Welten verfügbare API-Elemente von Typen, die in beiden Linkern gebunden sind (Objektkonstruktoren, globale Setter, direktes Rendern) | Ja | Nein (Stubs) | Nein (Stubs) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuell gebunden) | Ja | Nein (Stubs) | Nein (Stubs) |
| Kompatibilitätsimporte für Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` und weitere, siehe [Kompatibilitätsimporte](unity-surface.md#compatibility-imports)) | Ja | Ja, mit Zugriffsprüfung | Ausnahme beim Aufruf |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuell gebunden, ohne Zugriffsprüfung) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (manuell gebunden) | Ja | Ja, mit Zugriffsprüfung | Ausnahme beim Aufruf |
| `CVR` mit Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (siehe Hinweis zu Avataren) |
| `CVR` mit World, WorldSettings, WorldPermissions, FileStorage | Ja (jeder Aufruf eines API-Elements von `World` löst `NotImplementedException` aus) | Nein (Stubs) | Nein (Stubs) |

Auch bei Unity-Typen, die in beiden Linkern gebunden sind, steht das Erstellen von Objekten oder das Ändern des globalen Zustands nur Weltskripten offen. Dazu zählen `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (alle Überladungen mit einer Ausnahme), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, sämtliche Setter von `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, die Setter für Schatteneinstellungen in `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` sowie die Methoden für Befehlspuffer. Die [Bindungsübersicht](bindings-surface.mdx) ordnet diese API-Elemente den jeweiligen Typen zu.

Auch wenn ein Prop- oder Avatar-Modul eine Funktion importiert, die nur in Welten verfügbar ist, lässt es sich laden. Vor der Instanziierung hinterlegt `WasmVM.FillNonLinkedWithEmptyStubs` für jeden nicht aufgelösten Import einen leeren Stub, der ohne weitere Wirkung oder Ausnahme `0`, `false`, ein mit Nullen initialisiertes Struct oder eine leere Zeichenkette zurückgibt. Bei einem Objektrückgabewert liefert der Stub das Handle `0`, das vom Modul in einem Objekt gekapselt wird, da nur `-1` für null steht. Eine Prüfung auf null erkennt daher nicht, dass der Aufruf das angeforderte Objekt nicht geliefert hat.

**Hinweis zu Avataren.** Im beschriebenen Spiel-Build erkennt `CVRScriptContext` nur Wurzelobjekte mit `CVRSpawnable` (Prop) oder `CVRWorld` (Welt). Bei Avataren ergibt sich deshalb sowohl für den Objektkontext als auch für den Besitzerkontext der Wert `None`. Damit `CheckAccess` den Aufruf zulässt, muss sich die Besitzermaske mit dem Besitzerkontext des Skripts überschneiden, was bei `None` ausgeschlossen ist. Jede Bindung mit Zugriffsprüfung löst daher in einem Avatarskript `WasmAccessDeniedException` aus, selbst wenn die Prüfung jedes Zielobjekt zulässt. Betroffen sind alle Unity-API-Elemente mit Ausnahme von `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` und `Object.ToString` sowie sämtliche CVR-API-Elemente, die Daten ändern. Bindungen ohne Zugriffsprüfung bleiben nutzbar. Dazu zählen die Getter von `Player`, `Avatar`, `AvatarPoint`, `Prop` und `Portal`, die Getter von `LocalPlayer.CharacterController`, `Networking.SendMessage` und die übrigen Aufrufe von `Networking` sowie `WasmUtils.GetOwnerContext`. Die [Typreferenz](types/) kennzeichnet jedes der rund 137 gebundenen API-Elemente, die sich in Avatarskripten tatsächlich nutzen lassen. Berechnungen mit `Vector3`, `Quaternion` und `Mathf` laufen beispielsweise ohne Hostaufruf direkt im Modul. Solcher Code funktioniert in allen Inhaltstypen.

## Zugriffsprüfungen [#access-checks]

`CheckAccess` prüft den Zugriff anhand von drei Argumenten, nämlich der erforderlichen Besitzermaske, der erforderlichen Maske für den Geltungsbereich und dem Geltungsbereich des Zielobjekts. Der Objektkontext geht bereits aus der Wahl des Linkers hervor und wird deshalb nicht gesondert geprüft.

| Kriterium | Werte | Ermittlung |
| --- | --- | --- |
| Besitzerkontext | `Self`, `Other`, `Any` | Ein Prop erhält auf dem Client des Spielers, der es gespawnt hat, den Wert `Self`, auf allen anderen Clients den Wert `Other`. Für Welten gilt `Any`, für Avatare `None`. |
| Geltungsbereich | `Self`, `ExternalContent`, `GameInternal`, `Any` | Der Wert wird je Handle bestimmt. Für eigene Inhalte gilt `Self`, für fremde Inhalte `ExternalContent` und für Prefab-Assets `None`. |

Getter von Unity-Eigenschaften verlangen in der Regel den Geltungsbereich `Self | ExternalContent`, Setter dagegen üblicherweise `Self`. So lassen sich auch fremde Inhalte lesen, während Änderungen auf eigene Inhalte beschränkt bleiben. Bei statischen API-Elementen und API-Elementen von Werttypen fehlt meist ein Zielobjekt, sodass die Zugriffsprüfung in diesen Fällen nur den Besitzerkontext berücksichtigt. Der Aufruf ist damit in allen Welt- und Prop-Skripten zulässig, löst in Avatarskripten jedoch weiterhin eine Ausnahme aus. In der Typreferenz sind solche API-Elemente mit „beliebiges Ziel“ gekennzeichnet. Die Seite zu [Berechtigungen](../permissions.md) beschreibt die Zugriffsprüfung im Detail.

## Tabellenangaben und Signaturen [#reading-the-tables]

| Spalte | Bedeutung |
| --- | --- |
| Import | Importname innerhalb des Moduls `CVR` ohne Modulpräfix. |
| Besitzer / Geltungsbereich | An `CheckAccess` übergebene Masken. Steht hier `none`, ruft die Bindung `CheckAccess` nicht auf. |

Die Signaturen sind in WASM-Typen angegeben. Der 32-Bit-Typ `i32` dient unter anderem für Pointer in den Gastspeicher und für Längen, der 64-Bit-Typ `i64` für Objekt-Handles. Die Typen `f32` und `f64` stehen für Gleitkommawerte.

## Handles und Speicher [#handles-and-memory]

Objekte des Hosts werden über die Grenze zum Gast als 64-Bit-Handles übergeben. Ein Handle speichert den Slotindex in den unteren 32 Bits und die Versionsnummer in den oberen 32 Bits. `WasmAccessManager` verwaltet die Zuordnungstabelle.

Handles sind keine Pointer und dürfen weder als Rechenwerte verwendet noch dauerhaft gespeichert werden. Bei der Freigabe eines Slots ändert sich seine Versionsnummer, sodass die Verwendung des alten Handles `WasmInvalidHandleException` auslöst („Handle ... is stale“). Der Wert `-1` steht für das Null-Handle.

Für Rückgabewerte variabler Länge, etwa Zeichenketten oder Arrays, reserviert der Host über den Gastexport `scripting_alloc(size)` einen Puffer. Nachdem er die Daten hineingeschrieben hat, gibt er einen Pointer und die Länge zurück. Da Hostausnahmen über `scripting_raise_exception` im Gast ausgelöst werden, lassen sie sich in C# mit `try` und `catch` abfangen.

## Typen und Zuständigkeiten [#source]

| Typ | Relevante API-Elemente oder Zuständigkeit |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Auswahl des Linkers je nach Inhaltstyp. |
| `CVRScriptContext` | Bestimmung von Objekt- und Besitzerkontext. |
| `WasmAccessManager` | Handle-Verwaltung, Bestimmung des Geltungsbereichs und `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` und `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Registriert die Kompatibilitätsimporte für Unity 2022 in beiden Linkern. |

## Verwandte Themen [#related]

Ergänzende Referenzseiten sind [Architektur](../architecture.md), [Berechtigungen](../permissions.md) und [Grenzwerte](../limits.md).
