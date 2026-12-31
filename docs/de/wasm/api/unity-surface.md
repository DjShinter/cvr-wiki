---
title: Umfang der UnityEngine-API
description: "Unity-API in ChilloutVR-WASM: API-Elemente nur für Welten, Sicherheitsgrenzen für Texturen, Shader, Physik und Audio sowie Bezeichner aus Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

WASM-Skripte verwenden die gewöhnliche Unity-API: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` und `UnityEngine.EventSystems`. Der größte Teil verhält sich genauso wie in Unity. Diese Seite beschreibt die Unterschiede bei den veränderbaren Objekten, den ausschließlich Weltskripten vorbehaltenen Funktionen, den vom Spiel vorgegebenen Grenzen einzelner Aufrufe und den zu verwendenden älteren Unity-Bezeichnern. Die [Übersicht der API-Bindungen](bindings-surface.mdx) führt alle gebundenen API-Elemente auf. Für jeden Typ gibt es eine Seite in der [Typreferenz](/wasm/api/types/).

## Lesen und Ändern von Objekten [#reading-and-changing-objects]

Lesende API-Elemente (Getter und Methoden, die lediglich einen Wert zurückgeben) akzeptieren eigene und fremde Inhalte in der Szene. Schreibende API-Elemente (Setter und Methoden wie `SetActive`, `AddForce` oder `Play`) erfordern eigene Inhalte. Die als Argumente übergebenen Objekte unterliegen derselben Prüfung, sodass bei `renderer.sharedMaterial = material` sowohl der Renderer als auch das Material zum eigenen Inhalt gehören müssen. Statische API-Elemente wie `Physics.Raycast`, `Time.time` oder `Camera.main` haben kein Zielobjekt und funktionieren in allen Welt- und Prop-Skripten. Die [API-Referenz](index.md#your-own-content) erläutert, was als eigener Inhalt gilt.

Assets, auf die das Skript über seine Felder verweist (Materialien, Meshes, Texturen, Audioclips), zählen zum eigenen Inhalt. Bei einem Asset, das über ein anderes Objekt gelesen wird, richtet sich die Zuordnung nach diesem Objekt. Ein Material, das über den Renderer eines anderen Props gelesen wird, zählt zu fremden Inhalten. Seine Eigenschaften lassen sich deshalb lesen, das Material lässt sich jedoch weder ändern noch eigenen Renderern zuweisen.

Ein verweigerter Aufruf löst eine Ausnahme mit einer Meldung wie `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` aus. In Avatarskripten löst im aktuellen Spiel-Build jedes API-Element mit Zugriffsprüfung eine Ausnahme aus, auch beim Lesen. Dort funktionieren lediglich `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` und `Object.GetHashCode`.

### Bei Raycasts und Überlappungsabfragen gefundene Objekte [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` und die übrigen Abfragen können Collider von Spielern, Avataren, anderen Props und dem Spiel selbst zurückgeben. `transform`, `gameObject`, `parent` und `position` eines solchen Colliders lassen sich unabhängig von dessen Zugehörigkeit lesen. Ein Aufruf löst eine Ausnahme aus, wenn eine Änderung an einem solchen Objekt versucht wird (es zählt zu fremden Inhalten) oder wenn das Objekt seit der Abfrage zerstört wurde. Vor Änderungen an getroffenen Objekten muss der Geltungsbereich mit `WasmUtils.GetScopeContext(hit.collider)` geprüft werden. Der [Leitfaden für Prop-Skripting](../prop-scripting.md) enthält ein vollständiges Raycast-Beispiel.

## Nur in Welten verfügbare Typen [#world-only-types]

Alle API-Elemente dieser Typen funktionieren ausschließlich in Weltskripten. In Props und Avataren lassen sie sich kompilieren, bleiben aber wirkungslos.

| Typ | Verwendung |
| --- | --- |
| `Input` | Abfragen von Tastatur, Maus und Tasten (siehe [Input](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-Puffer und Ausführung von Compute Shadern, einschließlich `GraphicsBuffer.SetData` und `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` und `BuildGenericAvatar` |
| `Graphics` | Direktes Zeichnen und `Blit`. Eine Überladung ist auch in Props verfügbar: `DrawMeshInstanced` mit zwölf Argumenten, deren letzte drei `Camera`, `LightProbeUsage`, `LightProbeProxyVolume` sind. In Props müssen Mesh, Material, Property Block, Kamera und Probe Volume zum eigenen Inhalt gehören oder `null` sein |
| `RenderParams` | Alle Konstruktoren und Eigenschaften außer `lightProbeProxyVolume`, das auch in Props verfügbar ist |

## Nur in Welten verfügbare API-Elemente [#world-only-members]

Die folgenden API-Elemente von gemeinsam verfügbaren Typen funktionieren ausschließlich in Weltskripten. Sie erstellen Objekte, ändern den von der gesamten Instanz gemeinsam genutzten Zustand oder rendern direkt. In Props und Avataren lassen sie sich kompilieren, bleiben aber wirkungslos.

| Gruppe | API-Elemente |
| --- | --- |
| Objekterstellung | `Object.Instantiate` (alle Überladungen) und `GameObject.AddComponent` |
| Objekterstellung | Konstruktoren von `GameObject`, `Material`, `Mesh`, `Texture2D` (alle Überladungen außer `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Objekterstellung | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` und `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Gemeinsam genutzter Zustand | Alle Setter von `RenderSettings` (Nebel, Umgebungslicht, Skybox, Sonne, Reflexionen) |
| Gemeinsam genutzter Zustand | `Shader.SetGlobal*` |
| Gemeinsam genutzter Zustand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Gemeinsam genutzter Zustand | `Time.timeScale`, `Random.InitState` |
| Gemeinsam genutzter Zustand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Gemeinsam genutzter Zustand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` und der Setter von `avoidancePredictionTime` |
| Gemeinsam genutzter Zustand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Gemeinsam genutzter Zustand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direktes Rendern | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` sowie `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direktes Rendern | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direktes Rendern | `Texture2D.ReadPixels` |
| Audioeinstellungen | Die Setter von `AudioSource.priority` und `AudioSource.spatialize` |

Die Eigenschaften lassen sich weiterhin in Props lesen, etwa `RenderSettings.fogColor`, `Time.timeScale` oder `AudioSource.priority`. Nur Schreibzugriffe sind auf Welten beschränkt. Zwei API-Elemente mit älteren Bezeichnern aus Unity 2022 funktionieren in Props, obwohl ihre Gruppe Welten vorbehalten ist: `new PhysicMaterial(...)` und der Konstruktor von `Texture2D` mit acht Argumenten. Auch Konstruktoren für Werte wie `new MaterialPropertyBlock()`, `new Gradient()` oder `new Keyframe(...)` funktionieren in Props.

`AudioSource.SetSpatializerFloat` bleibt bei allen Inhaltstypen wirkungslos und gibt `false` zurück (siehe [Nicht verfügbare APIs](not-exposed.md#in-the-module-but-not-callable)).

## Grenzwerte und Sicherheitsregeln [#limits-and-safety-rules]

Das Spiel prüft bei einigen Aufrufen die Werte oder begrenzt sie auf den zulässigen Bereich. Werte außerhalb der Grenzen lösen entweder eine Ausnahme mit der angegebenen Meldung aus (das Spiel protokolliert sie als `InvalidOperationException`) oder werden ohne Meldung begrenzt.

| Bereich | Regel | Folge einer Überschreitung |
| --- | --- | --- |
| Texturgröße | Breite, Höhe und Tiefe von 1 bis 16384, höchstens 1 GiB pro Textur oder Render-Textur (einschließlich aller Mip-Stufen) | Ausnahme mit `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` oder bei einer Render-Textur `RenderTexture size is too large: ...` |
| Nicht initialisierte Texturen | `createUninitialized: true` wird verweigert | Ausnahme mit `Uninitialized texture creation is not allowed ...` |
| Globale Shader-Eigenschaften | `Shader.SetGlobal*` akzeptiert nur eine ID aus `Shader.PropertyToID` für Namen, die mit `_CCK`, `_AudioTexture` oder `_Udon` beginnen. Es existieren nur die Überladungen mit ID | Ausnahme mit `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Schwerkraft | `Physics.gravity` und `Physics2D.gravity` müssen endlich sein und dürfen einen Betrag von höchstens 1000 haben | Ausnahme mit `Physics.gravity magnitude is capped at 1000.` oder `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` und `Physics2D.gravity must be a finite number.` bei `Physics2D.gravity`) |
| Schatten | `QualitySettings.shadowDistance` wird auf 0 bis 10000 begrenzt, die Kaskadenaufteilung auf 0 bis 1 | Wert wird begrenzt |
| Layer und Bereiche | Layer bei `Physics2D.SetLayerCollisionMask` und Bereiche bei `NavMesh.SetAreaCost` von 0 bis 31 | Ausnahme mit `Layer index must be 0..31.` oder `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` wird auf 0 bis 60 begrenzt. `NavMesh.RemoveSettings` entfernt nur Agenteneinstellungen, die von der eigenen Welt erstellt wurden | Wert wird begrenzt oder Ausnahme mit `Only agent settings created by this world's scripts can be removed.` |
| Lichtquellen | `Light.cullingMask` entfernt die Layer 13, 14 und 15, die dem Spiel vorbehalten sind | Die entsprechenden Bits werden gelöscht |
| Audioclips | `AudioClip.Create` erfordert 1 bis 8 Kanäle, 1000 bis 192000 Hz und höchstens 48.000.000 Samples über alle Kanäle hinweg | Ausnahme mit `AudioClip.Create: invalid length/channels/frequency.` oder `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` gibt den Clip vollständig räumlich in 3D über den Ausgang für Weltsoundeffekte wieder, wobei die Lautstärke auf 0 bis 1 begrenzt wird. Je nach Inhaltstyp des aufrufenden Skripts richtet das Spiel Priorität und räumliche Wiedergabe wie bei eigenen Welt- oder Prop-Geräuschen ein. Eine `AudioSource`, die ein Weltskript mit `AddComponent` hinzufügt, verwendet ebenfalls den Ausgang für Weltsoundeffekte.

Das folgende Weltskript setzt eine globale Shader-Eigenschaft, die jedes Material in der Welt als `_CCKPulse` lesen kann.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Zurücksetzen beim Entladen der Welt [#what-resets-when-the-world-unloads]

Wenn der Spieler die Welt verlässt, setzt das Spiel den gemeinsam genutzten Zustand zurück, damit er sich nicht auf die nächste Welt auswirkt. `Time.timeScale` wird auf 1 gesetzt, die Schwerkraft in 3D und 2D auf `(0, -9.81, 0)`, jede 2D-Layer-Kollisionsmaske auf alle Layer und die Schattendistanz auf 50 mit vier Kaskaden und der Standardaufteilung. Globale Shader-Eigenschaften, die Skripte gesetzt haben, werden gelöscht, noch nicht freigegebene temporäre Render-Texturen werden freigegeben und von Skripten hinzugefügte NavMesh-Daten, Verbindungen und Agenteneinstellungen werden entfernt. Auch die Bewegungseinstellungen des lokalen Spielers werden zurückgesetzt, siehe [LocalPlayer.CharacterController](character-controller.md). Innerhalb der Welt erfolgt kein automatisches Zurücksetzen. Nach Ende einer skriptgesteuerten Szene müssen die Einstellungen daher per Skript wiederhergestellt werden.

## Input [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` und die übrigen API-Elemente) funktioniert nur in Weltskripten. Im aktuellen Spiel-Build werden diese Eingaben nicht unterdrückt. Ein Tastendruck während der Nutzung eines Menüs erreicht daher auch das Skript. Falls dies unerwünscht ist, müssen Tastendrücke im Skript ignoriert werden, solange die eigene Benutzeroberfläche nicht in Benutzung ist. Da `Input` keine brauchbaren Informationen zu VR-Controllern liefert und in Props und Avataren ganz fehlt, sind [CVR-Eingabe](cvr-input.md) meist die bessere Wahl.

## Bezeichner aus Unity 2022 [#unity-2022-names]

Das WASM-Modul des CCK basiert auf Unity 2022, während das Spiel Unity 6 verwendet, wo mehrere API-Elemente umbenannt wurden. Skripte müssen die Namen aus Unity 2022 verwenden, die das Spiel an die entsprechenden API-Elemente von Unity 6 weiterleitet. Sie funktionieren in Welten und Props nach den üblichen Regeln für eigene Inhalte und lösen in Avataren wie alle API-Elemente mit Zugriffsprüfung Ausnahmen aus.

| Bezeichner im Skript | Entsprechung im Spiel |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` und die entsprechenden Eigenschaften an `Rigidbody2D`, `AreaEffector2D` und `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, seine Konstruktoren und alle Eigenschaften | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (nur lesbar) | `Physics2D.bounceThreshold` |

Auch die folgenden API-Elemente funktionieren in ihrer Form aus Unity 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` und `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` und `GetPhysicsShapePointCount`, `Physics.BakeMesh`, die Getter von `Physics` und `Physics2D` für `autoSyncTransforms`, die Abfragen von `Physics2D` namens `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` und `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` und `valid`, `NavMeshLink.costModifier` (im Skript ein `int`), der Konstruktor von `GlobalKeyword`, `Create`, `name` und `ToString` sowie die Keyword-Methoden von `CommandBuffer`, die ein solches Keyword entgegennehmen, die API-Elemente von `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` und `TMP_CharacterInfo` wie `TMP_Text.enableWordWrapping` und `enableKerning` sowie die Überladungen `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` und `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situation | Auswirkung |
| --- | --- |
| Verwendung eines Bezeichners aus Unity 6 wie `linearVelocity`, `linearDamping`, `textWrappingMode` oder `PhysicsMaterial` | Der Build schlägt fehl, da das Modul kein solches API-Element enthält |
| `Object.GetInstanceID`, die Getter von `TMP_Asset` für `hashCode`, `instanceID` und `materialHashCode`, `TMP_FontAsset.version` oder `TMP_SpriteAsset.version` bei fremden Inhalten | Ausnahme, da diese Lesezugriffe eigene Inhalte erfordern. Objekte lassen sich stattdessen mit `==` vergleichen oder über `GetHashCode()` einen Hashwert abfragen |
| `TMP_TextInfo.Clear` oder `ClearLineInfo` | Lassen sich ausführen, löschen aber nichts |

## Verwandte Themen [#related]

Die [Übersicht der API-Bindungen](bindings-surface.mdx) führt alle gebundenen Typen und API-Elemente auf. Unter [Nicht verfügbare APIs](not-exposed.md) sind fehlende APIs beschrieben und unter [CVR-API](cvr-bindings.md) die ChilloutVR-Typen.
