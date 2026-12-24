---
title: Umfang der UnityEngine-API
description: Generierung und Benennung der Bindungen für Unity und TMPro, Einschränkungen nach Inhaltstyp sowie Zugriffsprüfungen und Schutzklassen.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Greift ein WASM-Skript auf einen Unity-Typ zu, läuft der Aufruf über einen generierten Binder. Für jeden gebundenen Typ gibt es eine Klasse `<Type>Links`, deren Methoden `BindWorld` und `BindProp` die Bindungen in zwei getrennten Linkern registrieren. Weltskripte können rund 7.100 Unity-Funktionen aufrufen, Avatar- und Prop-Skripte rund 6.770. Die Differenz ergibt sich aus Funktionen zur Objekterstellung, zum Ändern des globalen Zustands, für GPU-Berechnungen und zum direkten Rendern, die Weltskripten vorbehalten sind. Bei jedem Aufruf wird der Geltungsbereich geprüft. Bei Aufrufen, die den Betrieb stärker beeinträchtigen können, begrenzen Schutzklassen zudem die übergebenen Werte oder weisen sie zurück.

Die [Bindungsübersicht](bindings-surface.mdx) führt alle gebundenen Typen auf. Im Folgenden ist beschrieben, wie diese Bindungen funktionieren.

## Namensräume der Binder [#where-the-binders-live]

| Umgebung | Namensraum (jeweils in `Assembly-CSharp.dll`) | Inhalt |
| --- | --- | --- |
| CCK und Spiel | `WasmScripting.Bindings.<Namespace>` (etwa `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Ein generierter Binder je Typ |
| CCK und Spiel | `WasmScripting.Bindings.Manual` | Manuell geschriebene Binder `DebugLinks`, `ObjectLinks`, `GameObjectLinks` und `GraphicsBufferLinks` |
| CCK und Spiel | `WasmScripting` | Schutzklassen |
| Nur im Spiel | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitätsimporte für Unity 2022, in beiden Linkern registriert |

`WasmScripting.Bindings.RegisterBindings` ruft alle Binder auf und ist im Dateikopf als automatisch generiert gekennzeichnet. Im Testmodus des Editors führt das CCK die Skripte mit einer eigenen Kopie aus, während der Client die Fassung des Spiels verwendet.

## Importmodule und Funktionsnamen [#import-modules-and-names]

Die Namen der WASM-Importmodule für Unity-Bindungen entsprechen den jeweiligen .NET-Namensräumen.

| Importmodul | Funktionen (Welt-Linker) |
| --- | --- |
| `UnityEngine` | rund 5.200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Die Zahlen beziehen sich auf die generierten Funktionen des Spiel-Builds einschließlich der [Kompatibilitätsimporte](#compatibility-imports). Über die manuell geschriebenen Binder kommen weitere Funktionen hinzu (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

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

Bei sieben Bindern ist die Methode `BindProp` leer. Dazu gehören `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` und `AvatarBuilder`. Auch die manuell gebundenen Methoden `GraphicsBuffer.SetData` und `GetData` sind nur in Welten verfügbar. Der Kompatibilitätsbinder registriert dieselben Funktionen in beiden Linkern und stellt dadurch zwei API-Elemente dieser Typen auch für Props bereit. Das sind die Überladung von `Graphics.DrawMeshInstanced` mit zwölf Argumenten (die letzten drei sind `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) und `RenderParams.lightProbeProxyVolume`. Damit sich diese Überladung von `DrawMeshInstanced` in einem Prop aufrufen lässt, müssen Mesh, Material, Eigenschaftsblock, Kamera und Probe-Volumen zum eigenen Inhalt gehören oder null sein. Für alle übrigen `Graphics`-Aufrufe sowie alle Konstruktoren von `RenderParams` stehen in Props nur Stubs zur Verfügung.

## API-Elemente mit Bindungen nur für Welten [#world-only-members]

Auch die gemeinsam genutzten Binder registrieren bestimmte API-Elemente nur im Welt-Linker. Betroffen sind die Objekterstellung, der globale Zustand und das direkte Rendern.

| Gruppe | API-Elemente |
| --- | --- |
| Objekterstellung | `Object.Instantiate` (alle vier Überladungen) und `GameObject.AddComponent` (manuell gebunden, `BindWorldOnly`) |
| Objekterstellung | Konstruktoren für `GameObject`, `Material`, `Mesh`, `Texture2D` (alle Überladungen außer `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` und `RenderParams`. Der Kompatibilitätsbinder registriert `new PhysicMaterial(...)` und den Konstruktor von `Texture2D` mit acht Argumenten in beiden Linkern, sodass sich beide auch in Props aufrufen lassen. |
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

Das WASM-Modul des CCK wurde für Unity 2022 generiert, während das Spiel mit Unity 6 läuft. Dort haben sich bei mehreren dieser API-Elemente die Namen oder Signaturen geändert. `RegisterBindings.RegisterWorld` und `RegisterBindings.RegisterProp` rufen jeweils zum Schluss `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` auf. Dabei dürfen bestehende Bindungen durch gleichnamige Bindungen ersetzt werden, sodass im Welt- und im Prop-Linker dieselben 134 Funktionen registriert werden. Der Binder ist ausschließlich im Spiel enthalten und wird sowohl von public-scripting als auch von public-nightly registriert.

Die meisten dieser Funktionen bedienen Importe, für die kein Binder aus Unity 6 eine Bindung definiert, und leiten den Aufruf an das umbenannte API-Element weiter.

| Name im CCK-Modul | Ziel im Spiel |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (auch bei `Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (Konstruktoren und sämtliche Eigenschaften) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (nur lesbar) | `Physics2D.bounceThreshold` |

Die restlichen Funktionen rufen das jeweilige gleichnamige API-Element auf. Dazu gehören `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` und `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` und `GetPhysicsShapePointCount` sowie `Physics.BakeMesh`. Ebenfalls dazu zählen die Getter in `Physics` und `Physics2D` für `autoSyncTransforms`, die Abfragen in `Physics2D` mit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` und `LinecastNonAlloc` sowie vier Überladungen von `RaycastNonAlloc` und zwei von `GetRayIntersectionNonAlloc`. Hinzu kommen `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` und `valid`, die API-Elemente von `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` und `TMP_CharacterInfo` sowie einige Überladungen (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, der Konstruktor von `Texture2D` mit acht Argumenten und `BaseMeshEffect.ModifyMesh(Mesh)`). `TMP_TextInfo.Clear` und `ClearLineInfo` sind gebunden, führen jedoch nur die Zugriffsprüfung aus und löschen keine Daten.

Neun Funktionen ersetzen Bindungen der generierten Binder, weil das Modul sie mit einer anderen Signatur aufruft. Betroffen sind `NavMeshLink.costModifier` (eine Ganzzahl im Modul und eine Gleitkommazahl in Unity 6), die Überladungen in `CommandBuffer` für `EnableKeyword`, `DisableKeyword` und `SetKeyword`, die ein `GlobalKeyword` entgegennehmen, sowie der Konstruktor von `GlobalKeyword` und dessen API-Elemente `Create`, `name` und `ToString`. Im Modul wird `GlobalKeyword` als Handle dargestellt, das die Kompatibilitätsfunktionen in dieser Form akzeptieren.

Für alle Kompatibilitätsfunktionen gelten der Besitzerkontext `Any` und die üblichen Masken für den Geltungsbereich. Die meisten Getter akzeptieren Ziele in `Self` oder `ExternalContent`, während Setter und Methoden, die den Zustand ändern, `Self` erfordern. Einige Lesezugriffe setzen ebenfalls `Self` voraus. Dazu zählen `Object.GetInstanceID`, die Getter in `TMP_Asset` für `hashCode`, `instanceID` und `materialHashCode` sowie `TMP_FontAsset.version` und `TMP_SpriteAsset.version`. Ein Aufruf von `GetInstanceID` für ein Objekt eines anderen Spielers oder Props löst daher eine Ausnahme aus. In Avatarskripten lösen sämtliche dieser Funktionen wie alle Aufrufe mit Zugriffsprüfung eine Ausnahme aus.

## Verwandte Themen [#related]

Die [Bindungsübersicht](bindings-surface.mdx) führt alle gebundenen Typen auf und kennzeichnet die Typen, die nur in Welten verfügbar sind. Unter [Nicht verfügbare APIs](not-exposed.md) stehen die APIs ohne Bindung. [Berechtigungen](../permissions.md) erläutert sämtliche Regeln für Geltungsbereich und Besitzerkontext. Die [CVR-Hostfunktionen](cvr-bindings.md) dokumentieren das Importmodul `CVR`.
