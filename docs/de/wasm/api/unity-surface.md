---
title: Umfang der UnityEngine-API
description: Generierung und Benennung der Bindungen für Unity und TMPro, Einschränkungen nach Inhaltstyp sowie Zugriffsprüfungen und Schutzklassen.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Greift ein WASM-Skript auf einen Unity-Typ zu, läuft der Aufruf über einen generierten Binder. Für jeden gebundenen Typ gibt es eine Klasse `<Type>Links`, deren Methoden `BindWorld` und `BindProp` die Bindungen in zwei getrennten Linkern registrieren. Weltskripte können rund 6.970 Unity-Funktionen aufrufen, Avatar- und Prop-Skripte rund 6.640. Die Differenz ergibt sich aus Funktionen zur Objekterstellung, zum Ändern des globalen Zustands, für GPU-Berechnungen und zum direkten Rendern, die Weltskripten vorbehalten sind. Bei jedem Aufruf wird der Geltungsbereich geprüft. Bei Aufrufen, die den Betrieb stärker beeinträchtigen können, begrenzen Schutzklassen zudem die übergebenen Werte oder weisen sie zurück.

Die [Bindungsübersicht](bindings-surface.mdx) führt alle gebundenen Typen auf. Im Folgenden ist beschrieben, wie diese Bindungen funktionieren.

## Namensräume der Binder [#where-the-binders-live]

| Umgebung | Namensraum (jeweils in `Assembly-CSharp.dll`) | Inhalt |
| --- | --- | --- |
| CCK und Spiel | `WasmScripting.Bindings.<Namespace>` (etwa `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Ein generierter Binder je Typ |
| CCK und Spiel | `WasmScripting.Bindings.Manual` | Manuell geschriebene Binder `DebugLinks`, `ObjectLinks`, `GameObjectLinks` und `GraphicsBufferLinks` |
| CCK und Spiel | `WasmScripting` | Schutzklassen |
| Nur im Spiel, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitätsimporte für Unity 2022, die der Build public-scripting nicht registriert |

`WasmScripting.Bindings.RegisterBindings` ruft alle Binder auf und ist im Dateikopf als automatisch generiert gekennzeichnet. Im Testmodus des Editors führt das CCK die Skripte mit einer eigenen Kopie aus, während der Client die Fassung des Spiels verwendet.

## Importmodule und Funktionsnamen [#import-modules-and-names]

Die Namen der WASM-Importmodule für Unity-Bindungen entsprechen den jeweiligen .NET-Namensräumen.

| Importmodul | Funktionen (Welt-Linker) |
| --- | --- |
| `UnityEngine` | rund 5.110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Die Zahlen beziehen sich auf die generierten Funktionen des Spiel-Builds. Über die manuell geschriebenen Binder kommen weitere Funktionen hinzu (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Die Funktionsnamen sind nach dem Muster `<Type>_<kind>_<Member>_<overload>` aufgebaut.

| Kennung | Beispiel | Bedeutung |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter einer Eigenschaft |
| `set` | `Transform_set_position_1` | Setter einer Eigenschaft |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Methode mit einer Nummer für die jeweilige Überladung am Ende des Namens |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

Bei verschachtelten Typen trennt ein Unterstrich die Typnamen im ersten Teil des Funktionsnamens (`ParticleSystem_MainModule_get_duration_1`). Die vom CCK heruntergeladene Gastlaufzeit (Modul 0.0.86) kapselt die Importnamen hinter der gewohnten Unity-API, sodass sie im Skript nicht angegeben werden müssen.

## Welt-Linker und Prop-Linker [#two-linkers]

`BindingManager` richtet beide Linker einmal pro Sitzung ein.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` beschränkt sich auf den Aufruf von `RegisterBindings.RegisterProp` und die gemeinsam genutzten, manuell geschriebenen Binder. Für Weltinhalte wird `WasmManager.WorldLinker` verwendet, für Avatare und Props `WasmManager.PropLinker` (`WasmScriptingBridge`). Da es für Avatare keine eigenen Bindungen gibt, haben Avatar- und Prop-Skripte denselben API-Umfang.

Eine fehlende Bindung verhindert das Laden des Moduls nicht, weil `WasmVM` vor dem Instanziieren jeden unaufgelösten Import mit einem Stub belegt, der Nullwerte zurückgibt. Ruft ein Prop-Skript eine Funktion auf, die nur in Welten gebunden ist, erhält es daher ohne Ausnahme `0`, `false`, ein Struct mit Nullwerten oder eine leere Zeichenkette. Wird ein Objekt als Ergebnis erwartet, liefert der Stub das Handle `0`. Da nur `-1` für null steht, erzeugt das Modul einen Wrapper, dessen Referenz nicht null ist und der nicht auf das angeforderte Objekt verweist. Wenn gemeinsam genutzter Code auch in einem Prop ausgeführt werden kann, sollte der Inhaltstyp geprüft werden, bevor der Code ein Ergebnis aus einem Aufruf voraussetzt, der nur in Welten funktioniert.

## Typen mit Bindungen nur für Welten [#world-only-types]

Bei sieben Bindern ist die Methode `BindProp` leer. Dazu gehören `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` und `AvatarBuilder`. Auch die manuell gebundenen Methoden `GraphicsBuffer.SetData` und `GetData` sind nur in Welten verfügbar. In älteren Builds stellte der Kompatibilitätsbinder für Unity 2022 zwei API-Elemente dieser Typen auch für Props bereit. Das waren die Überladung von `Graphics.DrawMeshInstanced` mit zwölf Argumenten (die letzten drei sind `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) und `RenderParams.lightProbeProxyVolume`. Da der aktuelle Spiel-Build den Binder nicht mehr registriert, fehlt für beide die Bindung, und alle `Graphics`-Aufrufe in Props werden über Stubs abgewickelt.

## API-Elemente mit Bindungen nur für Welten [#world-only-members]

Auch die gemeinsam genutzten Binder registrieren bestimmte API-Elemente nur im Welt-Linker. Betroffen sind die Objekterstellung, der globale Zustand und das direkte Rendern.

| Gruppe | API-Elemente |
| --- | --- |
| Objekterstellung | `Object.Instantiate` (alle vier Überladungen) und `GameObject.AddComponent` (manuell gebunden, `BindWorldOnly`) |
| Objekterstellung | Konstruktoren für `GameObject`, `Material`, `Mesh`, `Texture2D` (alle Überladungen), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` und `RenderParams`. Der Kompatibilitätsbinder stellte früher auch `new PhysicMaterial(...)` für Props bereit. Im aktuellen Spiel-Build gibt es für diesen Konstruktor bei keinem Inhaltstyp eine Bindung. |
| Objekterstellung | Erstellungs- und Hilfsmethoden `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` und `ReleaseTemporary` sowie `Texture2D.PackTextures` und `Collider2D.CreateMesh` |
| Globaler Zustand | Alle Setter von `RenderSettings` (Nebel, Umgebungsbeleuchtung, Skybox, Sonne, Reflexionen) |
| Globaler Zustand | `Shader.SetGlobal*` |
| Globaler Zustand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globaler Zustand | `Time.timeScale`, `Random.InitState` |
| Globaler Zustand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globaler Zustand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globaler Zustand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globaler Zustand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direktes Rendern | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` und die Methodenfamilie `AddCommandBuffer` / `RemoveCommandBuffer` |
| Direktes Rendern | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direktes Rendern | `Texture2D.ReadPixels` |

Die genannten Eigenschaften, etwa `RenderSettings.fogColor` oder `Time.timeScale`, lassen sich in allen Inhaltstypen lesen. Die Beschränkung auf Welten gilt nur für Schreibzugriffe.

## Zugriffsprüfungen [#access-checks]

Bevor eine generierte Funktion auf Unity zugreift, löst sie ihre Handles auf und ruft `CheckAccess` auf. Der folgende Setter zeigt diesen Ablauf.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Da der Linker bereits festlegt, welche Funktionen das Skript aufrufen kann, verwendet die Zugriffsprüfung kein Argument für den Inhaltstyp mehr. Sie prüft den Geltungsbereich der Handles und den Besitzerkontext des Skripts.

| Prüfung | Werte |
| --- | --- |
| Geltungsbereich der beim Aufruf verwendeten Handles | `Self` für Objekte im selben Inhalt wie das Skript, `ExternalContent` für alle anderen Objekte in der Szene einschließlich CVR-Objekten oder `None` für Prefab-Assets, auf die grundsätzlich kein Zugriff möglich ist |
| Besitzerkontext des laufenden Skripts | `Self` oder `Other` bei Props und `Any` bei Welten |

Die Maske für den Geltungsbereich richtet sich bei generierten Bindern nach der Art des API-Elements.

| Art des API-Elements | Maske für den Geltungsbereich | Wirkung |
| --- | --- | --- |
| Getter und rein lesende Methoden | `Self` oder `ExternalContent` | Lesezugriffe sind für alle Objekte in der Szene möglich, einschließlich Spielern und spieleigenen Objekten. Ausgenommen sind Prefab-Assets. |
| Setter und Methoden, die Objekte ändern | `Self` | Änderungen sind auf Objekte im selben Inhalt wie das Skript beschränkt. In die Prüfung gehen auch die als Argumente übergebenen Objekte ein. |
| Statische API-Elemente | `Self` oder `Self` / `ExternalContent` | Da der Geltungsbereich des Ziels als `Any` übergeben wird, ist diese Prüfung stets erfolgreich. Entscheidend ist allein die Prüfung des Besitzerkontexts. |

Alle generierten Binder übergeben `Any` als Besitzermaske. Im aktuellen Spiel-Build erkennt `CVRScriptContext` nur `CVRSpawnable` (Prop) und `CVRWorld` (Welt), sodass das Wurzelobjekt eines Avatars den Besitzerkontext `None` erhält. Da die Prüfung diesen Kontext selbst mit der Besitzermaske `Any` ablehnt, scheitert in Avatarskripten jeder Unity-Aufruf, der `CheckAccess` verwendet. Einzelheiten stehen unter [Berechtigungen](../permissions.md).

Eine fehlgeschlagene Zugriffsprüfung führt im Gast zu einer `WasmAccessDeniedException` mit einer Meldung wie `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Wird eine Bindung außerhalb des Hauptthreads aufgerufen, löst sie außerdem eine `InvalidOperationException` aus.

### Objekte aus Raycasts und Überlappungsabfragen [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` und vergleichbare Abfragen können Collider von Spielern, Avataren, anderen Props und vom Spiel selbst liefern. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` weist jedem vorhandenen Objekt in der Szene entweder `Self` (Objekt im selben Inhalt wie das Skript) oder `ExternalContent` (alle übrigen Objekte, einschließlich solcher mit dem Tag `ABI_INTERNAL_OBJECT`) als Geltungsbereich zu. Im aktuellen Spiel-Build erlaubt die Zugriffsprüfung deshalb, `transform`, `gameObject`, `parent` oder `position` eines solchen Colliders zu lesen. Das Enum des Spiels enthält außerdem `GameInternal`. Im Spiel wird dieser Wert keinem Objekt zugewiesen.

Eine Ausnahme tritt in drei Fällen auf. Das Handle hat den Geltungsbereich `None` (Prefab-Asset), das Objekt wurde seit dem Abruf des Handles zerstört (`WasmInvalidHandleException`, veraltetes Handle) oder ein Setter wird für ein Objekt aufgerufen, das nicht zum selben Inhalt wie das Skript gehört und deshalb den erforderlichen Geltungsbereich `Self` nicht hat. Wird der Geltungsbereich vor dem Durchlaufen der Hierarchie des getroffenen Objekts mit `WasmUtils.GetScopeContext(obj)` geprüft, lassen sich alle drei Fälle mit geringem Aufwand abfangen. Ein Anwendungsfall ist unter [Prop-Skripting](../prop-scripting.md#raycasting-from-a-prop) beschrieben.

## Schutzklassen [#guards]

Einige Bindungen greifen über Schutzklassen auf Unity zu. Diese Klassen heißen `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` und `WasmScripting.WasmInputGate`. Entsprechende Kopien enthält das CCK in seinem Namensraum `WasmScripting` (Assembly-CSharp.dll).

| Schutzklasse | Beschränkungen |
| --- | --- |
| `WasmTextureGuards` | Die Texturkonstruktoren und `RenderTexture.GetTemporary` lehnen Texturen ab, sobald eine Abmessung über 16384 liegt oder die Textur größer als 1 GiB ist. Bei der Erstellung ohne Initialisierung (`createUninitialized: true`) wird eine Ausnahme ausgelöst. Hat das Skript temporäre Texturen nicht freigegeben, übernimmt das Spiel dies beim Entladen der Welt. |
| `WasmShaderGuards` | `Shader.SetGlobal*` akzeptiert nur IDs, die `Shader.PropertyToID` aus Namen mit dem Präfix `_CCK`, `_AudioTexture` oder `_Udon` erzeugt hat. Die so gesetzten globalen Werte werden beim Entladen der Welt zurückgesetzt. |
| `WasmGlobalStateGuards` | Der Betrag der Schwerkraft muss endlich sein und darf höchstens 1000 betragen. Die Schutzklasse begrenzt die Schattendistanz auf 0 bis 10000 und die Trennwerte der Schattenkaskaden auf 0 bis 1. Für Layer- und Bereichsindizes sind Werte von 0 bis 31 zulässig. Die Schutzklasse erfasst die von Skripten hinzugefügten NavMesh-Daten, Links und Agenteneinstellungen. `RemoveSettings` entfernt ausschließlich die von dieser Welt angelegten Einstellungen. |
| `WasmEngineGuards` | Beim Schreiben von `Light.cullingMask` werden die Layer 13 bis 15 ausgefiltert (Maske `57344`). Für `AudioClip.Create` sind 1 bis 8 Kanäle, 1000 bis 192000 Hz und insgesamt höchstens 48.000.000 Samples zulässig. Die Audioausgabe von `AudioSource.PlayClipAtPoint` und `GameObject.AddComponent<AudioSource>` wird an die Audio-Mixer-Gruppe der Welt geleitet. `Destroy` entfernt das Objekt zusätzlich aus der Liste der Objekte, die beim Aufräumen des Inhalts gelöscht werden. |
| `WasmInputGate` | Solange CVR Eingaben blockiert, beispielsweise wenn ein Menü den Fokus hat, geben Lesezugriffe auf `Input` den Wert `0`, `false` oder eine leere Zeichenkette zurück. |

Beim Entladen der Welt stellt `WasmGlobalStateGuards.RestoreAll` den globalen Zustand wieder her. Die Methode setzt `Time.timeScale = 1`, setzt die Schwerkraft auf `(0, -9.81, 0)` zurück und stellt alle 2D-Layer-Kollisionsmasken, die Schattendistanz und die Schattenkaskaden wieder her. Außerdem werden wie oben beschrieben globale Shader-Werte zurückgesetzt, temporäre Texturen freigegeben und NavMesh-Daten bereinigt.

## Kompatibilitätsimporte [#compatibility-imports]

Frühere Spiel-Builds führten `Legacy2022Links.Register` am Ende von `RegisterWorld` und `RegisterProp` aus. Dabei durfte der Linker bestehende Definitionen durch gleichnamige Definitionen überlagern. Die Registrierung stellte rund 130 Importnamen aus dem älteren Binder für Unity 2022 bereit, sodass sich auch Module, die mit der früheren API erstellt worden waren, weiterhin linken ließen. Dazu gehörten Namen mit `PhysicMaterial_*` (in Unity 6 heißt der Typ `PhysicsMaterial`), `OffMeshLink_*` und `NavMeshLinkInstance_*` sowie Namen für ältere API-Elemente von `Physics2D` und `Rigidbody2D` und für mehrere API-Elemente von `TMP_Text`. Der Binder war ausschließlich im Spiel enthalten.

Der hier beschriebene Build public-scripting registriert den Binder nicht mehr, während public-nightly ihn weiterhin registriert. Da das CCK-WASM-Modul die Namen noch importiert, belegt das Spiel sie mit leeren Stubs. Dadurch lässt sich ein Skript, das einen dieser Namen verwendet, weiterhin kompilieren und laden. Der Aufruf bleibt wirkungslos und liefert einen Standardwert. Die betroffenen Namen und ihre Ersatzaufrufe stehen unter [Nicht verfügbare APIs](not-exposed.md#unity-2022-names-the-game-no-longer-binds).

## Verwandte Themen [#related]

Die [Bindungsübersicht](bindings-surface.mdx) führt alle gebundenen Typen auf und kennzeichnet die Typen, die nur in Welten verfügbar sind. Unter [Nicht verfügbare APIs](not-exposed.md) stehen die APIs ohne Bindung. [Berechtigungen](../permissions.md) erläutert sämtliche Regeln für Geltungsbereich und Besitzerkontext. Die [CVR-Hostfunktionen](cvr-bindings.md) dokumentieren das Importmodul `CVR`.
