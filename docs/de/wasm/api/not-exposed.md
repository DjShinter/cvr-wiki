---
title: Nicht verfügbare APIs
description: Welche APIs ein WASM-Skript in CVR mit CCK 4.0.3-Preview.2-WASM nicht erreicht, was bei einem Aufruf passiert und welche Alternativen es gibt.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Ein WASM-Skript hat Zugriff auf Unity-Typen mit Binder, die Hostfunktionen von `CVR` und einige WASI-Stubs. Bei allen anderen Aufrufen scheitert entweder das Kompilieren gegen die Gastlaufzeit oder der Aufruf landet in einem leeren Stub, der Nullwerte zurückgibt. Hier findest du die Einschränkungen, auf die du am ehesten stößt, und die passenden Alternativen.

## Was beim Aufruf einer fehlenden API passiert

Die verfügbaren Bindungen bilden eine Positivliste. Ein Aufruf funktioniert nur, wenn sein Import im Linker deiner Inhalte definiert ist. Die Definitionen stammen aus den generierten Unity-Bindern in `WasmScripting.Bindings.*` (siehe [Bindungsübersicht](bindings-surface.mdx)), den Hostfunktionen von `CVR` (siehe [CVR-Hostfunktionen](cvr-bindings.md)) und den Stubs für WASI und die Laufzeit in `WasmStubs`.

Wenn ein Modul einen Import braucht, der im Linker fehlt, setzt `WasmVM.FillNonLinkedWithEmptyStubs` vor dem Instanziieren einen leeren Stub ein. Der Stub setzt das Ergebnis auf einen Nullwert. Der Aufruf liefert also `0`, `false`, ein mit Nullen initialisiertes Struct oder eine leere Zeichenkette und löst keine Ausnahme aus. Bei einem Objektrückgabewert kommt das Handle `0` zurück. Das Modul verpackt es als Objekt, weil nur `-1` für null steht. Eine Nullprüfung erkennt den Stub daher nicht. Dasselbe passiert, wenn ein Avatar- oder Prop-Skript eine Funktion aufruft, die nur in Welten verfügbar ist. Im Prop-Linker fehlt diese Bindung. Siehe [Die beiden Linker im Umfang der UnityEngine-API](unity-surface.md#two-linkers).

## UnityEngine.Application

Für diesen Typ gibt es keine Bindung.

| Member | Alternative |
| --- | --- |
| `Application.platform`, `version`, `productName` | Nicht verfügbar. Verwende beim Kompilieren die Präprozessorsymbole `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` und `_WORLD`, um je nach Kontext anderen Code einzubinden. |
| `Application.Quit`, `OpenURL` | Nicht verfügbar. CVR verwaltet den Prozess. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Nicht verfügbar. Verwende den [Dateispeicher](../file-storage.md). |

## UnityEngine.Input (Avatare und Props)

`Input` ist nur für Welten gebunden. Weltskripte können `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` und verwandte Member verwenden. Wenn CVR die Eingabe blockiert, etwa während ein Menü den Fokus hat, liefern alle diese Member `0`, `false` oder eine leere Zeichenkette.

Avatar- und Prop-Skripte haben keine Bindung für `Input`. Verwende die [CVR-Eingabe](cvr-input.md) oder Interaktionskomponenten mit persistenten UnityEvents (siehe [Umverdrahtung von Unity-Events](../unity-events-rewiring.md)). Die Tasten von VR-Controllern bildet `Input` nur unzureichend ab. Deshalb ist die CVR-Eingabe auch in Welten die bessere Wahl.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Für diese Typen gibt es keine Bindungen.

| Typ | Hinweise |
| --- | --- |
| `Screen` | CVR verwaltet das Fenster. |
| `PlayerPrefs` | Verwende in Welten den [Dateispeicher](../file-storage.md). Avatare und Props haben keinen dauerhaften Speicher. |
| `Resources.Load`, `AssetBundle` | Inhalte können nur Assets laden, die Teil ihres Uploads waren. Referenziere deine Assets über serialisierte Felder. |

## UnityEngine.SceneManagement

Dafür gibt es keine Bindungen. Das gilt auch für das Struct `Scene`, das in früheren Builds verfügbar war. CVR lädt Weltszenen selbst.

## Audiomixer und AudioListener

`AudioMixer`, `AudioMixerSnapshot` und `AudioListener` sind nicht mehr gebunden. `AudioMixerGroup` ist nur als Wert von `AudioSource.outputAudioMixerGroup` verfügbar. Um den Wert zu setzen, müssen sowohl die Audioquelle als auch die Mixergruppe zu deinen eigenen Inhalten gehören. Eine `AudioSource`, die du zur Laufzeit hinzufügst oder über `AudioSource.PlayClipAtPoint` abspielst, landet automatisch in der Mixergruppe der Welt.

## Coroutinen und Yield-Anweisungen

Für `Coroutine`, `MonoBehaviour.StartCoroutine` und die `WaitFor*`-Typen fehlen die Binder. Verwende für zeitgesteuerte Abläufe eigene Timer in `Update` oder einen kleinen Zustandsautomaten, den du selbst weiterschaltest.

## Der größte Teil von UnityEngine.Rendering

Nur neun Rendering-Typen sind gebunden. Dazu gehören `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` und `SphericalHarmonicsL2`. Seit früheren Builds sind unter anderem `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` und die Raytracing-Typen aus `UnityEngine.Experimental.Rendering` weggefallen. Einen Befehlspuffer kannst du nur in Welten an eine Kamera hängen.

## APIs nur für Welten

Diese APIs sind nur im Welt-Linker gebunden. In Avataren und Props landen die Aufrufe deshalb in leeren Stubs.

| Gruppe | APIs |
| --- | --- |
| Objekte erstellen | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, Konstruktoren für Texturen und Render-Texturen, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Globalen Zustand ändern | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, Schatteneinstellungen in `QualitySettings`, NavMesh-Daten und NavMesh-Links |
| GPU und direktes Rendern | `Graphics.Blit` und alle Überladungen von `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, die Konstruktoren von `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Eingabe und Avatare | `Input`, `AvatarBuilder` |
| CVR-APIs für Welten | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Die vollständige Liste steht unter [Member nur für Welten](unity-surface.md#world-only-members) auf der Seite zum Umfang der UnityEngine-API.

## Im Modul vorhanden, aber nicht aufrufbar [#in-the-module-but-not-callable]

Einige Aufrufe lassen sich kompilieren, funktionieren aber in keinem Inhaltstyp. Das WASM-Modul des CCK und der Spielbuild stimmen bei diesen APIs nicht überein.

| API | Verhalten im aktuellen Spielbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` und die übrigen Member) | Das Modul deklariert den Typ, aber in beiden Linkern fehlen die Importe für `CVRClone_*`. Jeder Aufruf landet in Welten, Props und Avataren in einem Stub. `Create` gibt einen Klon mit Handle `0` zurück, ohne ein Objekt zu klonen. |
| `UnityEngine.PhysicsMaterial` und `PhysicMaterial` | Das Spiel bindet `PhysicsMaterial`, das Modul kennt aber nur den Namen `PhysicMaterial` aus Unity 2022. Code mit `PhysicsMaterial` lässt sich daher nicht kompilieren. Im aktuellen Spielbuild fehlt die Bindung für `PhysicMaterial`. Jeder Aufruf für `PhysicMaterial` landet deshalb in einem Stub. Skripte können keine Physikmaterialien erstellen oder ändern. Weise sie dem Collider im Editor zu. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Beide sind gebunden, lösen aber immer `NotImplementedException` aus. Verwende `LocalPlayer.CharacterController.SetPosition` und `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | In Welten sind sie gebunden, lösen aber immer `NotImplementedException` aus. In Props und Avataren sind es Stubs. |

## Namen aus Unity 2022, die das Spiel nicht mehr bindet [#unity-2022-names-the-game-no-longer-binds]

Das WASM-Modul des CCK basiert auf den früheren Unity-2022-Bindungen des Spiels und enthält ihre Namen weiterhin. Im aktuellen Spielbuild fehlen diese Bindungen. Dadurch sind 125 dieser Hostfunktionen aus beiden Linkern verschwunden. Ein Skript mit einem solchen Aufruf lässt sich weiterhin kompilieren und laden. In Welten, Props und Avataren landet der Aufruf in einem leeren Stub. Er hat keine Wirkung und gibt ohne Fehlermeldung `0`, `false`, einen Nullvektor oder ein Objekt mit Handle `0` zurück. Auch die Namen aus Unity 6, die einige davon ersetzen (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), sind ungebunden. Auf der jeweiligen Seite in der [Typreferenz](/wasm/api/types/) siehst du, dass der Aufruf keine Wirkung hat. Der [Skriptvalidator](../validator.mdx) meldet solche Aufrufe ebenfalls.

| Entfernt | Alternative |
| --- | --- |
| `Rigidbody.velocity` | Lies den Wert mit `rb.GetPointVelocity(rb.worldCenterOfMass)`. Ändere ihn mit `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` funktioniert weiterhin. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Stell Dämpfung und Masse im Inspector ein. Für die Masse kannst du auch `mass` verwenden, das weiterhin gebunden ist. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Verwende `AddForce` und `bodyType`. Stell die Dämpfung im Inspector ein. |
| `ArticulationBody.velocity` | Kein gebundener Ersatz. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Vergleiche die Objekte direkt, verwende `GetHashCode()` oder lies `RaycastHit.collider` aus. |
| `PhysicMaterial` (alle Member) | Weise das Material dem Collider im Editor zu. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Kein gebundener Ersatz. |
| `Physics2D` mit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` sowie einige Überladungen von `RaycastNonAlloc` und `GetRayIntersectionNonAlloc` | Verwende Abfragen, die Speicher für das Ergebnis reservieren, etwa `Physics2D.Raycast` und `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` und `PointEffector2D` mit `drag` und `angularDrag` | Kein gebundener Ersatz. |
| `Light.shape`, `Light.cookieSize` | Stell die Werte im Inspector ein. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Kein gebundener Ersatz. |
| `OffMeshLink` (alle Member), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` aus `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Stell den Zeilenumbruch und das Kerning im Inspector ein. `SetText(string)` und `text` funktionieren weiterhin. |
| `TMP_Asset` mit `hashCode`, `instanceID` und `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` mit `spriteAsset` und `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Kein gebundener Ersatz. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` mit einem `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Verwende die anderen Überladungen desselben Members. |

## Bindungen mit eingeschränktem Zugriff

Bei diesen Bindungen entscheidet die Prüfung des Geltungsbereichs, welche Zugriffe erlaubt sind.

`GameObject.Find` ist für alle Inhaltstypen gebunden und kann Objekte aus fremden Inhalten zurückgeben. Diese Objekte haben den Geltungsbereich `ExternalContent`. Du kannst sie auslesen, aber nicht ändern. Bei `Object.Destroy` und `DestroyImmediate` muss das Ziel zu deinen eigenen Inhalten gehören.

Prefab-Assets haben den Geltungsbereich `None`. Jeder Aufruf über das Handle eines Prefab-Assets wird verweigert, auch ein Lesezugriff. Du kannst ein solches Asset nur mit `Instantiate` verwenden, und das geht nur in Welten.

## ScriptableObject

`ScriptableObject` wird nicht unterstützt. Der Typ taucht nur als referenzierter Basistyp auf und hat keinen Binder. Ein Feld, das ein `ScriptableObject` enthält, wird nicht ins Modul übernommen. Lege gemeinsam genutzte Daten in `[WasmSerialized]`-Klassen auf einem `WasmBehaviour` oder in einfachen Feldern eines Behaviours für die Konfiguration ab. Siehe [Serialisierung](../serialization.md).

## System.IO

Es gibt kein Dateisystem. Die WASI-Importe sind Stubs in `WasmStubs` und verhalten sich wie folgt.

| Import | Verhalten |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Geben `8` (`EBADF`) zurück |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Geben `0` zurück und liefern keine Daten |
| `environ_get`, `environ_sizes_get` | Geben `0` zurück und lassen die Ausgabe leer |
| `clock_time_get` | Liefert echte Zeitwerte |
| `random_get`, `mono_wasm_browser_entropy` | Füllen den Puffer mit Werten aus `System.Random` |
| `sched_yield`, `poll_oneoff` | Geben `0` zurück |

Verwende den [Dateispeicher](../file-storage.md), um Daten in Welten dauerhaft zu speichern. `random_get` bezieht seine Zufallswerte aus `System.Random`. Sie sind daher kryptografisch unsicher.

## System.Net und Sockets

Direkter Zugriff auf TCP, UDP oder HTTP ist nicht möglich. Verwende die [Netzwerk](../networking.md), um mit anderen Spielern in der Instanz Daten auszutauschen. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` sind vorhanden, doch in diesem Build fehlt die dazugehörige HTTP-Hostfunktion. Siehe [Weltberechtigungen](../world-permissions.md).

## Prozesse, P/Invoke und Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Keine Unterprozesse. |
| `[DllImport]` | Das Modul kann nur Funktionen importieren, die der CVR-Linker definiert. Andere Aufrufe landen in leeren Stubs. |
| `System.Reflection.Emit` | Mit der NativeAOT-Toolchain inkompatibel. Das generierte Projekt setzt außerdem `IlcDisableReflection`, solange du Reflection in `CCKWasmProjectDescriptor` nicht aktivierst. Wenn du Reflection aktivierst, wird das Modul deutlich größer. |

## Threads und async

WASM-Threads sind in der Wasmtime-Konfiguration deaktiviert. `System.Threading.Thread` kann daher keinen eigenen Thread starten. Code mit `Task` und `async` lässt sich kompilieren, läuft aber vollständig auf dem einzigen Thread der VM und innerhalb des Ereignisaufrufs, der ihn gestartet hat. Jede Unity- und CVR-Bindung löst außerdem `InvalidOperationException` aus, wenn du sie außerhalb des Hauptthreads aufrufst.

## Ereignisse, die der Host nicht auslöst

Der Host ruft `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` und `OnConnectedToServer` nie auf. Siehe [Ereignisse](../events.md).

## Zusammenfassung

| Was du tun willst | Was du dafür verwendest |
| --- | --- |
| Eine Datei lesen oder schreiben | [Dateispeicher](../file-storage.md) (in Welten mit Berechtigung) |
| Daten an andere Spieler senden | [Netzwerk](../networking.md) |
| Tastatur oder Maus abfragen | `Input` in Welten, [CVR-Eingabe](cvr-input.md) in allen Inhaltstypen |
| Objekte zur Laufzeit spawnen | `Instantiate` in Welten. In Avataren und Props geht das nicht |
| Die Identität des Benutzers abfragen | `Player.GetUserId()` mit der Weltberechtigung `AccessUserIdentity` |
| Ein Asset zur Laufzeit laden | Referenziere es schon beim Build |
| Code auf einem anderen Thread ausführen | Nicht möglich |

## Siehe auch

Die [Bindungsübersicht](bindings-surface.mdx) führt alle Bindungen auf. Unter [Umfang der UnityEngine-API](unity-surface.md) findest du die Member, die nur in Welten verfügbar sind, und ihre Zugriffsbeschränkungen. Unter [Berechtigungen](../permissions.md) erfährst du, warum auch ein gebundener Aufruf eine Ausnahme auslösen kann.
