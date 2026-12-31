---
title: Nicht verfügbare APIs
description: "Nicht verfügbare APIs für ChilloutVR-WASM-Skripte, Folgen eines Aufrufs (Build-Fehler, wirkungslose Aufrufe oder Ausnahmen) und Alternativen."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

WASM-Skripte können ausschließlich die gebundenen Unity-Typen, die ChilloutVR-API und gewöhnliches C# nutzen. Die folgenden Abschnitte beschreiben häufige Lücken im API-Umfang, die jeweiligen Auswirkungen und verfügbare Alternativen.

## Verhalten bei fehlenden APIs [#how-a-missing-api-behaves]

Unity kompiliert das Skript gegen die vollständige Unity-API, sodass der Editor auch Aufrufe akzeptiert, die im Spiel fehlen. Das weitere Verhalten hängt von der Art der Einschränkung ab.

| Einschränkung | Verhalten |
| --- | --- |
| Der Typ oder das API-Element fehlt in der API des Builds (`Application`, `StartCoroutine`, `FindObjectOfType` und die übrigen auf dieser Seite beschriebenen Elemente) | Der Build scheitert mit CS0103, CS0117, CS0246 oder CS1061, obwohl Unity das Skript kompiliert hat |
| Ein API-Element ist nur in Welten verfügbar und wird in einem Prop- oder Avatarskript verwendet | Der Aufruf lässt sich kompilieren, bleibt aber ohne Wirkung. Er liefert 0, `false`, ein mit Nullen initialisiertes Struct, `null` (auch für Zeichenketten und Arrays aus Unity-API-Elementen) oder ein Objekt ohne gültiges Gegenstück im Spiel |
| Das API-Element existiert, wird aber vom Spiel nicht unterstützt | Der Aufruf löst in allen Inhaltstypen eine Ausnahme aus oder bleibt ohne Wirkung, siehe [Im Modul vorhanden, aber nicht nutzbar](#in-the-module-but-not-callable) |

Die [API-Referenz](index.md#when-a-call-does-not-work-where-you-are) beschreibt die einzelnen Fehlerfälle und die Fehlermeldungen.

## Application, Screen, PlayerPrefs und das Laden von Daten [#application-screen-playerprefs-and-loading]

Für diese APIs fehlen die Bindungen. Code, der sie verwendet, lässt sich daher nicht für den Build kompilieren.

| API | Alternative |
| --- | --- |
| `Application.platform`, `version`, `productName` | Beim Build mit `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` oder `_AVATAR` nach Inhaltstyp unterscheiden oder `WasmUtils.GetObjectContext()` aufrufen |
| `Application.Quit`, `OpenURL` | Nicht möglich, da das Spiel den Prozess verwaltet |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Dateispeicher](../file-storage.md) in Welten. Für Props und Avatare gibt es keinen Speicher |
| `Screen`, `Cursor` | Nicht verfügbar, da das Spiel das Fenster verwaltet |
| `Resources.Load`, `AssetBundle` | Assets in Skriptfeldern referenzieren. Inhalte können nur Assets laden, die Bestandteil ihres Uploads waren |
| `SceneManager`, `Scene` | Nicht verfügbar. Das Spiel lädt die Weltszenen selbst |

## Objektsuche [#finding-objects]

`GameObject.Find(string)` funktioniert in Welten und Props und durchsucht die aktiven Objekte sämtlicher geladener Szenen. Die Methode kann daher auch Objekte fremder Inhalte zurückgeben, die sich nur lesen lassen. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` und `DontDestroyOnLoad` fehlen im Build. Benötigte Objekte lassen sich in Feldern referenzieren oder mit `Transform.Find` und `GetComponentsInChildren<T>()` unterhalb des eigenen Wurzelobjekts suchen.

## Eingaben in Props und Avataren [#input-in-props-and-avatars]

`UnityEngine.Input` ist nur in Welten verfügbar. In Props und Avataren lässt sich jeder Lesezugriff kompilieren und liefert `0`, `false` oder `null` im Fall von `Input.inputString`. Die Spielereingaben lassen sich über die in allen Inhaltstypen verfügbare [CVR-Eingabe](cvr-input.md) abfragen oder über Interaktionskomponenten mit UnityEvents erfassen (siehe [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md)).

## Audiomixer und AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` und `AudioListener` sind nicht gebunden. `AudioMixerGroup` kommt nur als Wert von `AudioSource.outputAudioMixerGroup` vor. Die Eigenschaft lässt sich nur setzen, wenn Audioquelle und Mixergruppe beide zum eigenen Inhalt gehören. Eine von einem Weltskript zur Laufzeit hinzugefügte `AudioSource` wird ebenso wie die von `AudioSource.PlayClipAtPoint` verwendete Audioquelle der Soundeffektausgabe der Welt zugeordnet.

## Coroutinen und Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` und die `WaitFor*`-Typen fehlen im Build. Zeitgesteuerte Abläufe lassen sich mit einem eigenen Timer in `Update` oder einem kleinen Zustandsautomaten steuern, der dort weiterschaltet.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Eingeschränkter Umfang von UnityEngine.Rendering [#most-of-unityenginerendering]

Aus `UnityEngine.Rendering` sind neun Typen gebunden: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` und `SphericalHarmonicsL2`. Für `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` und die Raytracing-Typen fehlen die Bindungen. Befehlspuffer lassen sich nur in Welten an Kameras binden.

## APIs nur für Welten [#world-only-apis]

Die folgenden APIs existieren, stehen aber nur Weltskripten zur Verfügung. In Avataren und Props lassen sich die Aufrufe kompilieren, bleiben jedoch ohne Wirkung.

| Gruppe | APIs |
| --- | --- |
| Objekterstellung | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, Konstruktoren für Render-Texturen, alle Texturkonstruktoren außer dem Konstruktor von `Texture2D` mit acht Argumenten, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Gemeinsam genutzter Zustand | Setter von `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, Setter für Schatteneinstellungen in `QualitySettings`, NavMesh-Daten und NavMesh-Links |
| GPU und direktes Rendern | `Graphics` (mit Ausnahme einer Überladung von `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, Konstruktoren von `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Audioquelleneinstellungen | Setter von `AudioSource.priority` und `AudioSource.spatialize` (in Props ist der Lesezugriff möglich) |
| Eingaben und Avatare | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Unter [Nur in Welten verfügbare API-Elemente](unity-surface.md#world-only-members) steht die vollständige Liste.

## Im Modul vorhanden, aber nicht nutzbar [#in-the-module-but-not-callable]

Die folgenden Bezeichner existieren entweder nur in einer der beiden Kompilierungsumgebungen des Skripts oder in beiden, ohne im Spiel zu funktionieren.

| API | Verhalten im aktuellen Spiel-Build |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` und die übrigen API-Elemente) | Existiert nur im Build, sodass ein Skript mit diesem Typ in Unity nicht kompiliert werden kann. Auch im Build bleiben alle Aufrufe ohne Wirkung und `Create` liefert ein Klonobjekt, dem kein tatsächlicher Klon im Spiel entspricht |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Existieren in Unity, fehlen jedoch im Build, sodass dieser scheitert. Siehe [CVR-Kameras](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` und die übrigen API-Elemente) | Existiert im Build, fehlt jedoch in Unity. Alle API-Elemente liefern `null` oder `0` und bleiben ohne Wirkung |
| `CVR.CVRUtils.CrashVM()` | Existiert im Build, fehlt jedoch in Unity. Der Aufruf muss daher innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` stehen. Im Spiel beendet er auf dem jeweiligen Client alle Skripte der Welt oder der betreffenden Kopie des Props oder Avatars, bis der Inhalt erneut geladen wird (siehe [Grenzwerte](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Die Klasse existiert in Unity, fehlt aber unter diesem Namen im Build, sodass dieser scheitert. Stattdessen `Exception` abfangen |
| `UnityEngine.PhysicsMaterial` | Der Build scheitert. Der Name `PhysicMaterial` aus Unity 2022 funktioniert in Welten und Props (siehe [Namen aus Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Lösen immer Ausnahmen aus. Das Spiel protokolliert `NotImplementedException`, das Skript erhält jedoch eine Ausnahme mit der Meldung `The method or operation is not implemented.` (in Avataren einen Zugriffsfehler), sodass `Exception` abgefangen werden sollte. Stattdessen stehen `LocalPlayer.CharacterController.SetPosition` und `SetRotation` zur Verfügung |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Nur für Weltskripte verfügbar. Auch dort lösen die Aufrufe immer dieselbe Meldung zur fehlenden Implementierung aus, sodass `Exception` abgefangen werden sollte. In Props oder Avataren liefert `GetCurrentWorld` ein ungültiges Objekt, und `Name` und `ContentId` lösen `ArgumentNullException` aus |
| `Networking.GetInstanceOwner()` | Liefert ein Spielerobjekt, dem kein tatsächlicher Spieler entspricht, siehe [Netzwerk](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Bleibt in allen Inhaltstypen ohne Wirkung und liefert `false`. Mit `GetSpatializerFloat` ist der Lesezugriff weiterhin möglich. Räumlicher Klang lässt sich mit `spatialBlend`, `spread`, `minDistance` und `maxDistance` einstellen |
| `GameObject.AddComponent<T>()` mit einer eigenen Klasse auf Basis von `WasmBehaviour` | Löst in Welten und Props eine Ausnahme aus. Im Play Mode von Unity funktioniert der Aufruf, sodass der Fehler erst bei einem Test im Spiel erkennbar wird. Das Behaviour lässt sich bereits in Unity dem Objekt hinzufügen und bei Bedarf mit `enabled` aktivieren |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Siehe [Verfügbare Attribute](available-attributes.md) |

## Namen aus Unity 2022 [#unity-2022-names]

Das WASM-Modul des CCK basiert auf Unity 2022 und stellt daher weiterhin die älteren Namen bereit (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` und weitere), während das Spiel mit Unity 6 läuft. Das Spiel leitet diese Namen an die entsprechenden API-Elemente von Unity 6 weiter, sodass `velocity`, `drag` und `angularDrag` auf `linearVelocity`, `linearDamping` und `angularDamping` zugreifen. Die Aufrufe funktionieren in Welten und Props unter den üblichen Regeln für eigene Inhalte. Die Seite zum Umfang der UnityEngine-API enthält unter [Namen aus Unity 2022](unity-surface.md#unity-2022-names) die vollständige Liste.

| Situation | Verhalten |
| --- | --- |
| Ein Name aus Unity 6 wird verwendet, etwa `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` oder `PhysicsMaterial` | Der Build scheitert. Stattdessen den Namen aus Unity 2022 verwenden |
| `TMP_TextInfo.Clear` oder `ClearLineInfo` | Wird ausgeführt, löscht jedoch keine Daten |
| `Object.GetInstanceID` auf einem Objekt fremder Inhalte | Löst eine Ausnahme aus, da das Objekt zum eigenen Inhalt gehören muss. Objekte lassen sich mit `==` vergleichen oder über `GetHashCode()` prüfen |
| Einer dieser Namen in einem Avatarskript | Löst wie jedes API-Element mit Zugriffsprüfung eine Ausnahme aus |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` oder `PointEffector2D` in einem Prop | Die API-Elemente existieren, doch das Spiel behält diese Komponenten nur in Welten bei. In Props fehlen daher die Komponenten, auf denen sich die Aufrufe ausführen ließen |

## Bindungen mit eingeschränktem Zugriff [#bound-but-restricted]

Für diese Aufrufe gelten Zugriffsbeschränkungen. Bei `Object.Destroy` und `DestroyImmediate` muss das Zielobjekt zum eigenen Inhalt gehören. Auf Objekte fremder Inhalte ist nur Lesezugriff zulässig. Bei Prefab-Assets, die sich in keiner Szene befinden, werden sämtliche Aufrufe einschließlich Lesezugriffen und `Instantiate` verweigert. Um Kopien in einer Welt zu spawnen, lässt sich ein deaktiviertes Vorlagenobjekt in der Weltszene platzieren und instanziieren.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject und Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` lässt sich kompilieren, hat aber keine gebundenen API-Elemente, sodass ein Skript die Daten eines ScriptableObject-Assets nicht lesen kann. Gemeinsam genutzte Einstellungen lassen sich stattdessen in `[Serializable]`-Klassen mit `partial` oder in einem Behaviour für Einstellungen ablegen (siehe [Serialisierung](../serialization.md#your-own-classes-and-structs)). `Gizmos` existiert, damit sich Code mit `OnDrawGizmos` kompilieren lässt, doch im Spiel bleiben sämtliche `Gizmos`-Aufrufe ohne Wirkung.

## Datei-, Netzwerk- und Systemzugriff [#files-network-and-system-access]

Ein Dateisystem ist nicht verfügbar. `System.IO` lässt sich kompilieren, hat jedoch keinen Zugriff auf Datenträger. In Welten lassen sich Daten über den [Dateispeicher](../file-storage.md) speichern. Auch ein Netzwerkzugriff ist abgesehen vom [Netzwerk](../networking.md) zwischen Skriptkopien nicht möglich. Weder Sockets noch HTTP sind verfügbar. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` existieren, doch im aktuellen Spiel-Build fehlt die zugehörige HTTP-API.

`DateTime.UtcNow` und `Stopwatch` lesen tatsächliche Systemuhren aus. Zufallswerte, die die Laufzeitumgebung vom System anfordert, beispielsweise für `Guid.NewGuid()`, `RandomNumberGenerator` und Standard-Zufallsstartwerte, stammen aus einem kryptografisch unsicheren Generator. Sie eignen sich daher nicht für Geheimnisse. Ausgaben lassen sich über `Debug.Log` in das Spiellog schreiben.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Keine Prozesse verfügbar |
| `[DllImport]` | Lässt sich kompilieren, doch der Methodenaufruf löst `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) aus, da kein nativer Code zum Aufrufen verfügbar ist |
| `System.Reflection.Emit` | Wird vom Compiler des CCK nicht unterstützt. Gewöhnliche Reflection ist standardmäßig deaktiviert und lässt sich im `CCKWasmProjectDescriptor` aktivieren, wodurch das Modul deutlich größer wird |
| `System.Threading.Thread`, `Task`, `async` | Lassen sich kompilieren, doch das Skript läuft auf einem einzigen Thread und führt daher nichts parallel aus. Jeder Unity- und CVR-Aufruf muss vom Hauptthread ausgehen |

## Nicht ausgelöste Ereignisse [#events-that-never-run]

Das Spiel ruft `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` und `OnConnectedToServer` auf einem `WasmBehaviour` nie auf. Die verfügbaren Ereignisse sind unter [Ereignisse](../events.md) beschrieben.

## Aufgaben und verfügbare APIs [#summary]

| Aufgabe | API oder Vorgehen |
| --- | --- |
| Eine Datei lesen oder schreiben | [Dateispeicher](../file-storage.md) (Welt, erfordert die Berechtigung des Spielers) |
| Daten an andere Spieler senden | [Netzwerk](../networking.md) |
| Tastatur-, Maus- oder Controllereingaben abfragen | [CVR-Eingabe](cvr-input.md) in allen Inhaltstypen, `Input` in Welten |
| Objekte zur Laufzeit spawnen | `Instantiate` mit einem Vorlagenobjekt in der Weltszene. In Props und Avataren nicht möglich |
| Einen Vorgang verzögern | Ein Timer in `Update` |
| Identität eines Spielers abfragen | `Player.GetUserId()` mit der Weltberechtigung `AccessUserIdentity` |
| Ein Asset zur Laufzeit laden | Das Asset vor dem Build in einem Feld referenzieren |
| Code auf einem anderen Thread ausführen | Nicht möglich |

## Verwandte Themen [#related]

Die [Übersicht der API-Bindungen](bindings-surface.mdx) verzeichnet sämtliche Bindungen. Die Seite zum [Umfang der UnityEngine-API](unity-surface.md) behandelt nur in Welten verfügbare API-Elemente und Grenzwerte. Die Seite zu [Berechtigungen](../permissions.md) erläutert, unter welchen Bedingungen auch ein gebundener Aufruf eine Ausnahme auslösen kann.
