---
title: Architektur
description: Wie CVR Wasmtime einbettet, Hostbindungen auf einen Welt-Linker und einen Prop-Linker verteilt und pro Wurzelobjekt einen Store verwendet.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

CVR erstellt pro Sitzung eine gemeinsame Wasmtime-`Engine` und zwei `Linker`, den Welt-Linker und den Prop-Linker. CVR instanziiert Welten mit dem Welt-Linker und Props und Avatare mit dem Prop-Linker. Die Importe nur für Welten stehen ausschließlich im Welt-Linker bereit. Jedes Wurzelobjekt mit einem kompilierten Modul bekommt einen eigenen `Store` und eine eigene `Instance`. Überschreitet ein Aufruf sein Rechenbudget in Millisekunden, stoppt Wasmtime ihn über seinen Epochenmechanismus. Hier erfährst du, warum sich ein Aufruf in einem Prop anders verhalten kann als in einer Welt und wie Handles funktionieren.

## Schichten

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Schicht | Inhalt |
| --- | --- |
| Dein WASM-Modul (Gast) | Importe aus `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` und `wasi_snapshot_preview1`. Exporte sind `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` und die Einstiegspunkte `scripting_call_*`. |
| Wasmtime-ABI | Werte vom Typ `i32`, `i64`, `f32` und `f64` sowie der lineare Speicher des Moduls. |
| `WasmVM` (Host, einmal pro Wurzelobjekt) | `Store`, `Module`, `Instance` und `VMData` einer Welt, eines Props oder eines Avatars. |
| Welt- und Prop-Linker | `BindingManager.BindWorld` und `BindingManager.BindProp` registrieren die Bindungen. Welten verwenden den Welt-Linker, Props und Avatare den Prop-Linker. |
| `WasmManager` | Gemeinsame `Config` und `Engine` über den Wrapper `CVR.Wasmtime`. |

## Gemeinsame Objekte in WasmManager

`WasmManager` verwaltet die Wasmtime-Objekte, die der ganze Prozess gemeinsam nutzt.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` erstellt die `Config` mit aktivierter Epochenunterbrechung, Referenztypen, mehreren Rückgabewerten, Bulk-Memory-Operationen, Debug-Informationen, SIMD und WASM-Ausnahmen. WASM-Threads bleiben deaktiviert. Danach erstellt die Methode die `Engine` und beide Linker, registriert die Ausnahmetabelle (`BindingManager.Initialize`), richtet die Bindungen für beide Linker ein und startet `WasmEpochTimer` in einem Hintergrundthread. Unter Windows stellt sie außerdem die Auflösung des Systemtimers auf 1 ms, damit der Timer das Rechenbudget genau einhalten kann.

Als Wasmtime-Wrapper dient die CVR-eigene Assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Die nativen Laufzeiten für `win-x64` und `android-aarch64` liegen unter `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Ältere CCK-Versionen lieferten das Paket `Wasmtime.Dotnet` 34.0.2 mit.

## Welt-Linker und Prop-Linker

`WasmScripting.BindingManager` registriert die Bindungen in den Linkern. Dieselbe Klasse ist im CCK enthalten.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` richtet nur dieselben Stubs ein und ruft `RegisterBindings.RegisterProp` und `BindManualShared` auf. `BindManualShared` bindet `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` und die CVR-APIs, die beide Linker anbieten. Dazu gehören Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop und die Hilfsfunktionen von WasmUtils.

`WasmScriptingBridge` entscheidet, welchen Linker eine VM verwendet.

| Inhalt | Ladevorgang | Linker |
| --- | --- | --- |
| Welt | `SetupWasmInScene` nach dem Laden der Weltszene | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (Aufgabe des Content Loaders) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (Aufgabe des Content Loaders) | `WasmManager.PropLinker` |

Im Testmodus des CCK-Editors fällt dieselbe Entscheidung anhand von `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Nur im Welt-Linker verfügbar

| Gruppe | Member |
| --- | --- |
| Vollständige Binder | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objekterstellung | `Object.Instantiate*`, `GameObject.AddComponent` und Konstruktoren wie `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, außerdem `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale Schreibzugriffe | Setter von `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, Schatteneinstellungen in `QualitySettings`, `Random.InitState`, Daten und Registrierung von Links für `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Direktes Rendern | `Camera.Render*`, Befehlspuffer der Kamera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` und `GetData`. |
| CVR-APIs | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Die Listen nach Typ findest du in der [Bindungsübersicht](api/bindings-surface.mdx) und unter [Umfang der UnityEngine-API](api/unity-surface.md).

Auch wenn ein Prop- oder Avatarmodul eine Funktion importiert, die nur für Welten gebunden ist, kann der Linker das Modul laden. `WasmVM.FillNonLinkedWithEmptyStubs` ersetzt jeden unaufgelösten Funktionsimport durch einen Stub, der seine Rückgabewerte auf null setzt. Der Aufruf bleibt wirkungslos und liefert `0`, `false` oder `default`. Für ein Objektergebnis kommt das Handle `0` zurück. Da nur `-1` für null steht, verpackt das Modul das Handle als Objekt. Wenn du in einem Prop eine Funktion aufrufst, die nur für Welten gedacht ist, kann der Fehler deshalb erst beim Zugriff auf das zurückgegebene Objekt auffallen.

## Generierte und manuell geschriebene Bindungen

Die generierten Unity-Bindungen liegen pro Typ in einer eigenen Klasse unter `WasmScripting.Bindings.<Namespace>`. Sie stehen sowohl im Spiel als auch im CCK in `Assembly-CSharp.dll`. Beispiele sind `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` und `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Jede Klasse hat die Methoden `BindWorld` und `BindProp`. `WasmScripting.Bindings.RegisterBindings` ruft für jeden Typ die passende Methode auf.

Für Aufrufe mit besonderer Datenübergabe oder Zugriffsbeschränkung gibt es manuelle Bindungen in den Klassen unter `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Alle CVR-Bindungen sind von Hand geschrieben (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` und weitere). Das CCK enthält entsprechende Kopien.

Bei Unity-Aufrufen, die zusätzliche Prüfungen brauchen, prüfen und begrenzen Schutzklassen die Argumente (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Die Liste steht im [Abschnitt zu Schutzklassen unter Grenzwerte](limits.md#guards).

Frühere Builds registrierten außerdem `Legacy2022Links` in beiden Linkern, um die Kompatibilität mit Unity 2022 zu erhalten. Im aktuellen Spielbuild landen diese älteren Importnamen bei leeren Stubs. Die Liste findest du unter [Nicht verfügbare APIs](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Importnamen folgen dem Muster `<Type>_<kind>_<Member>_<overload>`, etwa `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` und `GameObject_ctor_2`. Die CVR-APIs verwenden das Importmodul `CVR` (`Player_fn_GetUserId_1`). Bei Unity-APIs heißt das Importmodul wie der Namensraum (`UnityEngine`, `TMPro`, ...).

## Laufzeit pro Wurzelobjekt mit WasmVM

Jedes Wurzelobjekt mit `WasmVMAnchor` bekommt genau eine `WasmVM`-Komponente (`WasmVM`). Die VM verwaltet ein `Module`, das sie bei passendem Hashwert der Modulbytes aus dem Cache auf der Festplatte lädt, und einen `Store`, den sie mit der gemeinsamen `Engine` erstellt. Dazu kommen die `Instance` aus dem Aufruf `linker.Instantiate(store, module)` und ein `VMData` mit dem `WasmAccessManager`, dem Gastspeicher `memory`, den Gastexporten `scripting_alloc` und `scripting_raise_exception` sowie einem Rückverweis auf die VM.

`VMData.Current` ist ein statisches Feld pro Thread, das jede Bindung liest. Die VM setzt es vor jedem Aufruf in den Gast. Läuft eine Bindung außerhalb des Hauptthreads, löst sie eine `InvalidOperationException` aus (`WasmBindingUtils.ThrowIfNotMainThread`).

## Aufrufe bei Zeitüberschreitung abbrechen

`WasmVM.StartEpochTimer` berechnet aus dem verfügbaren Rechenbudget der VM ein Zeitlimit in Millisekunden und ruft `WasmManager.StartEpochTimer(store, budgetMs)` auf. Die Methode setzt die Epochenfrist des Stores auf 1 und weckt den Timerthread. Läuft der Gastaufruf nach Ablauf des Zeitlimits noch, ruft der Thread `Engine.IncrementEpoch()` auf. Das löst einen Trap aus und bricht den Gastaufruf ab. Welten erhalten mehr Rechenbudget als Props und Avatare. Die Werte stehen im [Abschnitt zum Rechenbudget unter Grenzwerte](limits.md#compute-budget).

## Objekt-Handles

Hostobjekte werden über die ABI als 64-Bit-Handles übergeben, die `WasmAccessManager` erzeugt. Die unteren 32 Bit enthalten den Index des Slots, die oberen 32 Bit die Version. `-1` ist das Null-Handle. Jeder Slot speichert auch den Geltungsbereich des Objekts (`Self`, `ExternalContent`, ...) zum Zeitpunkt der Kapselung. Verwendest du ein Handle auf ein zerstörtes oder ersetztes Objekt, löst der Aufruf eine `WasmInvalidHandleException` aus ("Handle ... is stale").

## Ablauf beim Build

Wenn du mit dem CCK baust, sammelt `WasmBuildProcessor` alle `WasmBehaviour`-Komponenten und die in `CCKWasmProjectDescriptor` eingetragenen Skripte. Der Build-Prozessor erzeugt `WasmModule.csproj`, führt `dotnet publish` aus und hinterlegt `Assets/WasmModule.wasm` auf dem `WasmVMAnchor` des Wurzelobjekts. Die [Build-Pipeline](build-pipeline.md) beschreibt die einzelnen Schritte.

## Quelle

| Typ | Zuständigkeit |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, beide Linker und der Timerthread für die Epochen. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrierung über `BindWorld` und `BindProp` für jeden Typ. |
| `WasmVM` | Store, Modulcache, Rechenbudget und Stubs für unaufgelöste Importe. |
| `WasmAccessManager` | Handle-Tabelle und Ermittlung des Geltungsbereichs. |
| `WasmScriptingBridge` | Auswahl des Linkers nach Inhaltstyp. |

## Verwandte Seiten

Der [Laufzeitzyklus](runtime-lifecycle.md) zeigt, was mit einem Modul vom Laden bis zum Entladen passiert. Unter [Berechtigungen](permissions.md) findest du die Prüfungen von Besitzer und Geltungsbereich in den Bindungen. Die [Grenzwerte](limits.md) beschreiben Rechenbudget, Schutzklassen und Kontingente.
