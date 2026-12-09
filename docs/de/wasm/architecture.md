---
title: Architektur
description: Wasmtime in CVR mit Welt-Linker, Prop-Linker und einem Store pro Wurzelobjekt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

CVR richtet pro Sitzung eine gemeinsame Wasmtime-`Engine` und zwei `Linker` ein. Die Module von Welten werden mit dem Welt-Linker instanziiert, die von Props und Avataren mit dem Prop-Linker. Beide stellen dieselben Importe bereit, bis auf die Importe, die Welten vorbehalten sind. Jedes Wurzelobjekt mit einem kompilierten Modul erhält einen eigenen `Store` und eine eigene `Instance`. Sobald ein Aufruf sein in Millisekunden bemessenes Rechenbudget überschreitet, bricht Wasmtime ihn über den Epochenmechanismus ab. Die Architektur erklärt, warum sich derselbe Aufruf in einem Prop anders verhalten kann als in einer Welt und was ein Handle bezeichnet.

## Schichten der WASM-Laufzeitumgebung [#layers]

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
| WASM-Modul (Gast) | Das Modul importiert Funktionen aus `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` und `wasi_snapshot_preview1` und exportiert `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` sowie die Einstiegspunkte `scripting_call_*`. |
| Wasmtime-ABI | Werte der Typen `i32`, `i64`, `f32` und `f64` sowie der lineare Speicher des Moduls. |
| `WasmVM` (Host, eine VM pro Wurzelobjekt) | `Store`, `Module`, `Instance` und `VMData` für die jeweilige Welt, das jeweilige Prop oder den jeweiligen Avatar. |
| Welt- und Prop-Linker | `BindingManager.BindWorld` registriert die Bindungen für den Welt-Linker, den Welten verwenden. `BindingManager.BindProp` registriert die Bindungen für den Prop-Linker, den Props und Avatare verwenden. |
| `WasmManager` | Die prozessweit genutzte `Config` und `Engine` aus dem Wrapper `CVR.Wasmtime`. |

## Prozessweit genutzte Objekte in WasmManager [#shared-objects-wasmmanager]

`WasmManager` hält die Wasmtime-Objekte, die im gesamten Prozess gemeinsam genutzt werden.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` richtet die `Config` so ein, dass Epochenunterbrechung, Referenztypen, Mehrfachrückgaben, Bulk-Memory-Operationen, Debug-Informationen, SIMD und WASM-Ausnahmen aktiviert sind und WASM-Threads stets deaktiviert bleiben. Anschließend erzeugt die Methode die `Engine` und beide Linker, registriert die Ausnahmetabelle (`BindingManager.Initialize`) sowie die Bindungen für beide Linker und startet `WasmEpochTimer` in einem Hintergrundthread. Unter Windows setzt sie zusätzlich die Auflösung des Systemtimers auf 1 ms, damit sich das Rechenbudget mit der nötigen Genauigkeit überwachen lässt.

CVR kapselt Wasmtime in der eigenen Assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Die nativen Laufzeitumgebungen für `win-x64` und `android-aarch64` liegen unter `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Ältere CCK-Versionen enthielten stattdessen das Paket `Wasmtime.Dotnet` in Version 34.0.2.

## Welt-Linker und Prop-Linker [#two-linkers-world-and-prop]

Für die Registrierung der Bindungen in den Linkern ist `WasmScripting.BindingManager` zuständig. Das CCK enthält dieselbe Klasse.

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

`BindProp` richtet dieselben Stubs ein und beschränkt sich danach auf die Aufrufe von `RegisterBindings.RegisterProp` und `BindManualShared`. Über `BindManualShared` erhalten beide Linker die Bindungen für `Debug.Log*`, `Object.Destroy*` und `GameObject.GetComponent*` sowie die gemeinsamen CVR-APIs. Dazu zählen Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop und die Hilfsfunktionen von WasmUtils.

`WasmScriptingBridge` wählt den Linker für die jeweilige VM anhand des Inhaltstyps aus.

| Inhalt | Ladevorgang | Linker |
| --- | --- | --- |
| Welt | `SetupWasmInScene` nach dem Laden der Szene | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` als Teil der Aufgabe, die den Inhalt lädt | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` als Teil der Aufgabe, die den Inhalt lädt | `WasmManager.PropLinker` |

Die Bridge übergibt den ausgewählten Linker an `WasmVM.Setup`. Der Testmodus im CCK trifft dieselbe Auswahl anhand von `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Exklusive Bindungen des Welt-Linkers [#what-only-the-world-linker-has]

| Gruppe | API-Elemente |
| --- | --- |
| Vollständige Binder | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Über die Kompatibilitätsimporte stehen eine Überladung von `Graphics.DrawMeshInstanced` und `RenderParams.lightProbeProxyVolume` auch im Prop-Linker zur Verfügung. |
| Objekterstellung | `Object.Instantiate*`, `GameObject.AddComponent` und Konstruktoren wie `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (alle Überladungen mit einer Ausnahme), `new RenderTexture`, außerdem `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Schreibzugriffe auf den globalen Zustand | Setter von `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, Schatteneinstellungen in `QualitySettings`, `Random.InitState`, Daten und Link-Registrierung für `NavMesh` sowie `NavMeshSurface.BuildNavMesh`. |
| Direktes Rendern | `Camera.Render*`, Befehlspuffer der Kamera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` sowie `GraphicsBuffer.SetData` und `GetData`. |
| CVR-APIs | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Die Bindungen sind in der [Bindungsübersicht](api/bindings-surface.mdx) und unter [Umfang der UnityEngine-API](api/unity-surface.md) nach Typ aufgeführt.

Ein Prop- oder Avatarmodul lässt sich auch dann mit dem Prop-Linker verbinden, wenn es eine Funktion importiert, die nur in Welten verfügbar ist. `WasmVM.FillNonLinkedWithEmptyStubs` hinterlegt für jeden unaufgelösten Funktionsimport einen Stub, der die Rückgabewerte mit Nullen belegt. Der Aufruf bleibt wirkungslos und liefert `0`, `false` oder `default`. Soll der Aufruf ein Objekt zurückgeben, liefert der Stub das Handle `0`. Da nur `-1` für null steht, kapselt das Modul dieses Handle als Objekt, dessen Referenz nicht null ist. Beim Aufruf einer solchen Funktion in einem Prop kann der Fehler deshalb erst beim späteren Zugriff auf das zurückgegebene Objekt auftreten.

## Generierte und manuell geschriebene Bindungen [#generated-and-hand-written-bindings]

Für jeden Unity-Typ wird eine eigene Bindungsklasse im Namensraum `WasmScripting.Bindings.<Namespace>` generiert. Die Klassen liegen im Spiel wie im CCK in `Assembly-CSharp.dll`. Beispiele dafür sind `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` und `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Jede Klasse stellt `BindWorld` und `BindProp` bereit, von denen `WasmScripting.Bindings.RegisterBindings` für jeden Typ die zum Linker passende Methode aufruft.

Aufrufe, die ein besonderes Marshalling oder eine eigene Zugriffsbeschränkung benötigen, werden über die manuell geschriebenen Klassen in `WasmScripting.Bindings.Manual` gebunden (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Auch sämtliche CVR-Bindungen sind manuell geschrieben (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` und weitere) und liegen in entsprechenden Kopien im CCK vor.

Unity-Aufrufe, bei denen problematische Argumente den Betrieb beeinträchtigen können, laufen über Schutzklassen, die Argumente auf zulässige Werte begrenzen und ihre Gültigkeit prüfen (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Die Klassen sind im [Abschnitt zu Schutzklassen unter Grenzwerte](limits.md#guards) aufgeführt.

Das Spiel enthält außerdem den Kompatibilitätsbinder für Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Sowohl `RegisterWorld` als auch `RegisterProp` rufen ihn zum Schluss auf. Dabei dürfen bestehende Bindungen im Linker durch gleichnamige Bindungen ersetzt werden. Der Binder leitet Aufrufe über die älteren Importnamen, die das CCK-Modul weiterhin verwendet (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` und rund 130 weitere), in beiden Linkern an die entsprechenden API-Elemente von Unity 6 weiter. Die Namen sind unter [Kompatibilitätsimporte](api/unity-surface.md#compatibility-imports) aufgeführt.

Importnamen sind nach dem Muster `<Type>_<kind>_<Member>_<overload>` aufgebaut, etwa `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` und `GameObject_ctor_2`. Funktionen der CVR-APIs werden aus dem Modul `CVR` importiert (`Player_fn_GetUserId_1`), bei den Unity-APIs richtet sich der Modulname nach dem Namensraum (`UnityEngine`, `TMPro`, ...).

## WasmVM als Laufzeitumgebung pro Wurzelobjekt [#per-root-runtime-wasmvm]

Jedes Wurzelobjekt, das einen `WasmVMAnchor` trägt, erhält genau eine `WasmVM`-Komponente (`WasmVM`). Die VM lädt ihr `Module` aus dem Cache auf der Festplatte, wenn der Hashwert der Modulbytes übereinstimmt, und erzeugt den `Store` mit der gemeinsamen `Engine`. Außerdem verwaltet sie die `Instance`, die `linker.Instantiate(store, module)` erzeugt, sowie `VMData`. Darin liegen der `WasmAccessManager`, der Gastspeicher `memory`, die Gastexporte `scripting_alloc` und `scripting_raise_exception` sowie ein Rückverweis auf die VM.

`VMData.Current` ist ein threadlokales statisches Feld, das die VM vor jedem Aufruf einer Gastfunktion setzt und das jede Bindung liest. Wird eine Bindung außerhalb des Hauptthreads aufgerufen, löst sie eine `InvalidOperationException` aus (`WasmBindingUtils.ThrowIfNotMainThread`).

## Abbruch bei Zeitüberschreitung [#preemption]

`WasmVM.StartEpochTimer` ermittelt aus dem Zeitvorrat der jeweiligen VM das Rechenbudget in Millisekunden und ruft `WasmManager.StartEpochTimer(store, budgetMs)` auf. Diese Methode setzt die Epochenfrist des Stores auf 1 und weckt den Timerthread. Läuft der Gastaufruf bei Ablauf des Budgets noch, ruft der Thread `Engine.IncrementEpoch()` auf, wodurch der Gastaufruf mit einem Trap abbricht. Der Zeitvorrat ist für Welten größer als für Props und Avatare. Die Werte stehen im [Abschnitt zum Rechenbudget unter Grenzwerte](limits.md#compute-budget).

## Objekt-Handles [#object-handles]

`WasmAccessManager` erzeugt für Hostobjekte 64-Bit-Handles, die über die ABI übergeben werden. Die unteren 32 Bit enthalten den Slot-Index, die oberen 32 Bit die Versionsnummer. Der Wert `-1` steht für das Null-Handle. Im Slot wird außerdem der Geltungsbereich des Objekts (`Self`, `ExternalContent`, ...) zum Zeitpunkt der Kapselung festgehalten. Ein Zugriff über das Handle eines zerstörten oder ersetzten Objekts löst eine `WasmInvalidHandleException` mit der Meldung „Handle ... is stale“ aus.

## Ablauf beim Build [#build-time-summary]

Bei einem Build mit dem CCK erfasst `WasmBuildProcessor` sämtliche `WasmBehaviour`-Komponenten und die in `CCKWasmProjectDescriptor` eingetragenen Skripte. Anschließend erzeugt der Build-Prozessor `WasmModule.csproj`, führt `dotnet publish` aus und hinterlegt `Assets/WasmModule.wasm` am `WasmVMAnchor` des Wurzelobjekts. Die einzelnen Schritte sind unter [Build-Pipeline](build-pipeline.md) beschrieben.

## Quelle [#source]

| Typ | Zuständigkeit |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, beide Linker und der Timerthread für die Epochenunterbrechung. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrierung der Bindungen jedes Typs über `BindWorld` oder `BindProp`. |
| `WasmVM` | Store, Modulcache, Zeitvorrat und Stubs für unaufgelöste Importe. |
| `WasmAccessManager` | Handle-Tabelle und Ermittlung des Geltungsbereichs. |
| `WasmScriptingBridge` | Auswahl des Linkers nach Inhaltstyp. |

## Verwandte Themen [#related]

Der [Laufzeitzyklus](runtime-lifecycle.md) beschreibt den Ablauf vom Laden bis zum Abbau eines Moduls. Unter [Berechtigungen](permissions.md) sind die Prüfungen von Besitzerkontext und Geltungsbereich in den einzelnen Bindungen erläutert. Die [Grenzwerte](limits.md) behandeln Rechenbudget, Schutzklassen und Kontingente.
