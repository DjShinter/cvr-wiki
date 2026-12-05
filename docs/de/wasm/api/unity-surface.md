---
title: Umfang der UnityEngine-API
description: Wie das Spiel die Bindungen für Unity und TMPro erzeugt und benennt, welche davon Weltskripten vorbehalten sind und wie Zugriffsprüfungen und Schutzklassen sie einschränken.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Wenn dein Skript einen Unity-Typ verwendet, läuft der Aufruf über einen generierten Binder. Für jeden gebundenen Typ gibt es eine Klasse `<Type>Links` mit den Methoden `BindWorld` und `BindProp` für die Registrierung in zwei getrennten Linkern. Weltskripten stehen rund 6.970 Unity-Funktionen zur Verfügung, Avatar- und Prop-Skripten rund 6.640. Nur Weltskripte können Objekte erstellen, den globalen Zustand ändern, GPU-Berechnungen ausführen und direkt rendern. Bei jedem Aufruf wird der Geltungsbereich geprüft. Bei Aufrufen mit größerer Tragweite begrenzen Schutzklassen zusätzlich die übergebenen Werte oder lehnen sie ab.

Die vollständige Liste der gebundenen Typen findest du in der [Bindungsübersicht](bindings-surface.mdx). Hier erfährst du, wie die Bindungen funktionieren.

## Wo die Binder liegen

| Ort | Namensraum (alle in `Assembly-CSharp.dll`) | Inhalt |
| --- | --- | --- |
| CCK und Spiel | `WasmScripting.Bindings.<Namespace>` (zum Beispiel `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | ein generierter Binder pro Typ |
| CCK und Spiel | `WasmScripting.Bindings.Manual` | manuell geschriebene Binder `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK und Spiel | `WasmScripting` | Schutzklassen |
| Nur im Spiel, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitätsimporte für Unity 2022, im Build public-scripting nicht registriert |

`WasmScripting.Bindings.RegisterBindings` ruft jeden Binder auf. Der Dateikopf kennzeichnet die Klasse als automatisch generiert. Das CCK hat eine eigene Kopie, damit Skripte im Testmodus des Editors laufen. Im Client kommt die Kopie des Spiels zum Einsatz.

## Importmodule und Namen

Die WASM-Importmodule für Unity-Bindungen heißen wie die entsprechenden .NET-Namensräume.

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

Die Tabelle zählt die generierten Funktionen im Spielbuild. Die manuell geschriebenen Binder ergänzen einige weitere (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Funktionsnamen folgen dem Muster `<Type>_<kind>_<Member>_<overload>`.

| Art | Beispiel | Bedeutung |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter einer Eigenschaft |
| `set` | `Transform_set_position_1` | Setter einer Eigenschaft |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Methode, die Zahl am Ende kennzeichnet die Überladung |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

Bei verschachtelten Typen steht im Typteil ein Unterstrich (`ParticleSystem_MainModule_get_duration_1`). Im Skript verwendest du die gewohnte Unity-API. Die Gastlaufzeit, die das CCK herunterlädt (Modul 0.0.86), kapselt die Importnamen für dich.

## Zwei Linker

`BindingManager` erstellt die Linker einmal pro Sitzung.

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

`BindProp` ruft nur `RegisterBindings.RegisterProp` und die gemeinsam genutzten manuellen Binder auf. Weltinhalte verwenden `WasmManager.WorldLinker`, Avatare und Props verwenden beide `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatar- und Prop-Skripte haben dadurch denselben API-Umfang.

Fehlt eine Funktion im Linker, lässt sich das Modul trotzdem laden. Vor dem Instanziieren ersetzt `WasmVM` jeden unaufgelösten Import durch einen Stub, der Nullwerte zurückgibt. Deshalb erhältst du in einem Prop-Skript beim Aufruf einer Funktion, die nur für Welten gebunden ist, `0`, `false`, ein Struct mit Nullwerten oder eine leere Zeichenkette. Der Aufruf löst keine Ausnahme aus. Bei einem Objektergebnis liefert der Stub das Handle `0`. Nur `-1` steht für null, daher erzeugt das Modul einen Wrapper, der selbst nicht null ist, aber nicht auf das angeforderte Objekt verweist. Wenn gemeinsam genutzter Code in einem Prop laufen kann, prüf den Inhaltstyp, bevor du dich auf einen Aufruf verlässt, der nur in Welten funktioniert.

## Typen nur für Welten

Bei sieben Bindern ist `BindProp` leer. Das betrifft `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` und `AvatarBuilder`. Auch die manuell gebundenen Methoden `GraphicsBuffer.SetData` und `GetData` stehen nur Welten zur Verfügung. In älteren Builds machte der Kompatibilitätsbinder für Unity 2022 zwei Aufrufe wieder für Props verfügbar. Das waren die Überladung von `Graphics.DrawMeshInstanced` mit zwölf Argumenten (die mit `Camera`, `LightProbeUsage`, `LightProbeProxyVolume` endet) und `RenderParams.lightProbeProxyVolume`. Der aktuelle Spielbuild registriert diesen Binder nicht mehr. Damit sind beide Aufrufe ungebunden und jeder `Graphics`-Aufruf in Props landet bei einem Stub.

## Member nur für Welten

Auch in gemeinsam genutzten Bindern fehlen dem Prop-Linker manche Member. Sie betreffen die Objekterstellung, den globalen Zustand und das direkte Rendern.

| Gruppe | Member |
| --- | --- |
| Objekterstellung | `Object.Instantiate` (alle vier Überladungen) und `GameObject.AddComponent` (manuell gebunden, `BindWorldOnly`) |
| Objekterstellung | Konstruktoren für `GameObject`, `Material`, `Mesh`, `Texture2D` (alle Überladungen), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` und `RenderParams`. Früher war `new PhysicMaterial(...)` über den Kompatibilitätsbinder für Props verfügbar. Im aktuellen Spielbuild ist der Konstruktor für keinen Inhaltstyp gebunden. |
| Objekterstellung | Factory-Methoden `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` und `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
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

Eigenschaften wie `RenderSettings.fogColor` oder `Time.timeScale` kannst du aus jedem Inhaltstyp lesen. Nur der Schreibzugriff ist Welten vorbehalten.

## Zugriffsprüfungen

Jede generierte Funktion löst ihre Handles auf und ruft `CheckAccess` auf, bevor sie auf Unity zugreift. Ein Setter sieht zum Beispiel so aus.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Der Linker legt bereits fest, was das Skript aufrufen kann. Die Zugriffsprüfung braucht deshalb kein Argument für den Inhaltstyp und vergleicht zwei Dinge.

| Prüfung | Werte |
| --- | --- |
| Geltungsbereich jedes Handles, das der Aufruf verwendet | `Self` (in deinen eigenen Inhalten), `ExternalContent` (alles andere in der Szene, auch CVR-Objekte) oder `None` (Prefab-Assets, auf die du nie zugreifen kannst) |
| Besitzer des laufenden Skripts | `Self` oder `Other` bei Props, `Any` bei Welten |

Die generierten Binder verwenden die folgenden Masken.

| Art des Members | Maske für den Geltungsbereich | Wirkung |
| --- | --- | --- |
| Getter und schreibgeschützte Methoden | `Self` oder `ExternalContent` | Du kannst Spieler, Objekte des Spiels und alles andere in der Szene lesen. Prefab-Assets sind ausgenommen. |
| Setter und Methoden, die Objekte ändern | `Self` | Du kannst nur Objekte in deinen eigenen Inhalten ändern. Die Prüfung gilt auch für Objekte, die du als Argumente übergibst. |
| Statische Member | `Self` oder `Self` / `ExternalContent` | Der Geltungsbereich des Ziels wird als `Any` übergeben. Damit besteht er die Prüfung immer und nur die Besitzerprüfung ist ausschlaggebend. |

Jeder generierte Binder übergibt `Any` als Besitzermaske. In diesem Spielbuild erkennt `CVRScriptContext` nur `CVRSpawnable` (Prop) und `CVRWorld` (Welt). Das Wurzelobjekt eines Avatars bekommt dadurch den Besitzerkontext `None`, der selbst mit der Besitzermaske `Any` abgelehnt wird. Für Avatarskripte scheitert deshalb jeder Unity-Aufruf mit `CheckAccess`. Siehe [Berechtigungen](../permissions.md).

Schlägt eine Prüfung fehl, löst sie im Gast eine `WasmAccessDeniedException` mit einer Meldung wie `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` aus. Jede Bindung löst außerdem eine `InvalidOperationException` aus, wenn du sie außerhalb des Hauptthreads aufrufst.

### Objekte aus Raycasts und Überlappungsabfragen

`Physics.Raycast`, `OverlapSphere` und andere Abfragen können Collider von Spielern, Avataren, anderen Props und dem Spiel selbst zurückgeben. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` weist jedem vorhandenen Szenenobjekt den Geltungsbereich `Self` (in deinen Inhalten) oder `ExternalContent` (alles andere, auch Objekte mit dem Tag `ABI_INTERNAL_OBJECT`) zu. In diesem Spielbuild besteht daher das Lesen von `transform`, `gameObject`, `parent` oder `position` eines solchen Colliders die Zugriffsprüfung. Das Enum im Spiel enthält auch `GameInternal`, doch der Wert wird keinem Objekt zugewiesen.

In drei Fällen löst der Aufruf eine Ausnahme aus. Das Handle hat den Geltungsbereich `None` (Prefab-Asset), das Objekt wurde seit dem Abruf des Handles zerstört (`WasmInvalidHandleException`, veraltetes Handle) oder du rufst einen Setter auf dem Objekt auf (erfordert den Geltungsbereich `Self`). Prüfe mit `WasmUtils.GetScopeContext(obj)` den Geltungsbereich, bevor du die Hierarchie eines Treffers durchläufst. Damit kannst du alle drei Fälle mit wenig Aufwand abfangen. Siehe [Prop-Skripting](../prop-scripting.md#raycasting-from-a-prop).

## Schutzklassen

Einige Bindungen führen ihre Unity-Aufrufe über Schutzklassen aus. Dazu gehören `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` und `WasmScripting.WasmInputGate`. Das CCK hat entsprechende Kopien im eigenen Namensraum `WasmScripting` (Assembly-CSharp.dll).

| Schutzklasse | Beschränkungen |
| --- | --- |
| `WasmTextureGuards` | Texturkonstruktoren und `RenderTexture.GetTemporary` lehnen Abmessungen über 16384 und Texturen über 1 GiB ab. Das Erstellen einer Textur ohne Initialisierung (`createUninitialized: true`) löst eine Ausnahme aus. Beim Entladen der Welt werden temporäre Texturen freigegeben, die das Skript noch nicht freigegeben hat. |
| `WasmShaderGuards` | `Shader.SetGlobal*` akzeptiert nur eine ID von `Shader.PropertyToID` für Namen, die mit `_CCK`, `_AudioTexture` oder `_Udon` beginnen. Beim Entladen der Welt werden die geänderten globalen Werte zurückgesetzt. |
| `WasmGlobalStateGuards` | Der Betrag der Schwerkraft muss endlich sein und ist auf 1000 begrenzt. Die Schattendistanz wird auf 0 bis 10000 begrenzt, die Trennwerte der Schattenkaskaden auf 0 bis 1. Layer- und Bereichsindizes müssen zwischen 0 und 31 liegen. Die Schutzklasse erfasst NavMesh-Daten, Links und Agenteneinstellungen, die Skripte hinzufügen. `RemoveSettings` entfernt nur Einstellungen, die diese Welt angelegt hat. |
| `WasmEngineGuards` | Schreibzugriffe auf `Light.cullingMask` lassen die Layer 13 bis 15 aus (Maske `57344`). `AudioClip.Create` braucht 1 bis 8 Kanäle, 1000 bis 192000 Hz und insgesamt höchstens 48.000.000 Samples. `AudioSource.PlayClipAtPoint` und `GameObject.AddComponent<AudioSource>` leiten die Ausgabe an die Audio-Mixer-Gruppe der Welt. `Destroy` streicht das Objekt auch aus der Liste der Objekte, die beim Aufräumen des Inhalts entfernt werden. |
| `WasmInputGate` | Lesezugriffe auf `Input` liefern `0`, `false` oder eine leere Zeichenkette, solange CVR Eingaben blockiert, etwa wenn ein Menü den Fokus hat. |

Beim Entladen der Welt setzt `WasmGlobalStateGuards.RestoreAll` den globalen Zustand zurück. Dazu gehören `Time.timeScale = 1`, die Schwerkraft auf `(0, -9.81, 0)`, alle 2D-Layer-Kollisionsmasken, die Schattendistanz und die Schattenkaskaden. Dabei werden auch Shader, Texturen und NavMesh-Daten wie oben beschrieben aufgeräumt.

## Kompatibilitätsimporte

Frühere Spielbuilds registrierten `Legacy2022Links.Register` am Ende von `RegisterWorld` und `RegisterProp`. Der Linker durfte dabei vorhandene Definitionen überdecken. Dadurch standen rund 130 Importnamen des älteren Unity-2022-Binders bereit, sodass sich auch Module mit der früheren API weiter linken ließen. Dazu gehörten die Namen mit `PhysicMaterial_*` (in Unity 6 heißt der Typ `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, ältere Member von `Physics2D` und `Rigidbody2D` sowie mehrere Member von `TMP_Text`. Diesen Binder gab es nur im Spiel.

Der hier beschriebene Build public-scripting registriert den Binder nicht mehr. Im Build public-nightly ist er weiterhin registriert. Das CCK-WASM-Modul importiert die Namen weiterhin, daher füllt das Spiel sie mit leeren Stubs. Ein Skript, das einen dieser Namen verwendet, lässt sich kompilieren und laden. Der Aufruf bleibt wirkungslos und gibt einen Standardwert zurück. Unter [Nicht verfügbare APIs](not-exposed.md#unity-2022-names-the-game-no-longer-binds) stehen die betroffenen Namen und ihre Alternativen.

## Verwandte Seiten

In der [Bindungsübersicht](bindings-surface.mdx) findest du alle gebundenen Typen. Typen, die nur für Welten verfügbar sind, sind dort markiert. Unter [Nicht verfügbare APIs](not-exposed.md) steht, wofür Bindungen fehlen. [Berechtigungen](../permissions.md) beschreibt alle Regeln für Besitzer und Geltungsbereich, und [CVR-Hostfunktionen](cvr-bindings.md) dokumentiert das Importmodul `CVR`.
