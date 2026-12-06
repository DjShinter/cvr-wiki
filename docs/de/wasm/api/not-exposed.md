---
title: Nicht verfügbare APIs
description: Nicht verfügbare APIs für WASM-Skripte in CVR mit CCK 4.0.3-Preview.2-WASM, das Verhalten bei einem Aufruf und verfügbare Alternativen.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Der Zugriff aus WASM-Skripten beschränkt sich auf Unity-Typen mit Binder, die Hostfunktionen von `CVR` und einige WASI-Stubs. Bei anderen Aufrufen scheitert entweder das Kompilieren gegen die Gastlaufzeit, oder der Import wird an einen leeren Stub gebunden, der Nullwerte zurückgibt. Für die häufigsten Einschränkungen sind die verfügbaren Alternativen aufgeführt.

## Verhalten bei fehlenden Bindungen [#how-a-missing-api-behaves]

Für die Bindungen gilt eine Positivliste, sodass ein Aufruf nur funktioniert, wenn der Import im Linker des jeweiligen Inhaltstyps definiert ist. Die Definitionen stammen aus den generierten Unity-Bindern in `WasmScripting.Bindings.*` (siehe [Bindungsübersicht](bindings-surface.mdx)), den Hostfunktionen von `CVR` (siehe [CVR-Hostfunktionen](cvr-bindings.md)) sowie den Stubs für WASI und die Laufzeitumgebung in `WasmStubs`.

Fehlt im Linker ein Import, den das Modul benötigt, hinterlegt `WasmVM.FillNonLinkedWithEmptyStubs` vor der Instanziierung einen leeren Stub. Dieser setzt das Ergebnis auf einen Nullwert, sodass der Aufruf ohne Ausnahme `0`, `false`, ein mit Nullen initialisiertes Struct oder eine leere Zeichenkette liefert. Bei einem Objektrückgabewert liefert der Stub das Handle `0`, das vom Modul in einem Objekt gekapselt wird, da nur `-1` für null steht. Eine Prüfung auf null erkennt daher nicht, dass der Aufruf das angeforderte Objekt nicht geliefert hat. Dasselbe gilt für Aufrufe aus Avatar- oder Prop-Skripten, wenn die Funktion nur in Welten verfügbar ist und ihre Bindung deshalb im Prop-Linker fehlt. Die Seite zum Umfang der UnityEngine-API beschreibt [die beiden Linker](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Dieser Typ ist nicht gebunden.

| API-Element | Alternative |
| --- | --- |
| `Application.platform`, `version`, `productName` | Nicht verfügbar. Über die Präprozessorsymbole `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` und `_WORLD` lässt sich beim Kompilieren je nach Kontext unterschiedlicher Code einbinden. |
| `Application.Quit`, `OpenURL` | Nicht verfügbar, da CVR den Prozess verwaltet. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Nicht verfügbar. Als Alternative dient der [Dateispeicher](../file-storage.md). |

## UnityEngine.Input (Avatare und Props) [#unityengineinput-avatars-and-props]

`Input` ist ausschließlich in Welten gebunden. Dort stehen `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` und verwandte API-Elemente zur Verfügung. Solange CVR die Eingabe blockiert, etwa weil ein Menü den Fokus hat, liefern sie alle `0`, `false` oder eine leere Zeichenkette.

In Avatar- und Prop-Skripten fehlt die Bindung für `Input`. Dort lassen sich Eingaben über die [CVR-Eingabe](cvr-input.md) oder über Interaktionskomponenten mit persistenten UnityEvents erfassen (siehe [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md)). Da `Input` die Tasten von VR-Controllern nur unzureichend abbildet, eignet sich die CVR-Eingabe auch in Welten besser dafür.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Keiner dieser Typen ist gebunden.

| Typ | Hinweise |
| --- | --- |
| `Screen` | Die Fensterverwaltung übernimmt CVR. |
| `PlayerPrefs` | In Welten lassen sich Daten über den [Dateispeicher](../file-storage.md) dauerhaft speichern. Für Avatare und Props gibt es keinen dauerhaften Speicher. |
| `Resources.Load`, `AssetBundle` | Ein Inhalt kann nur Assets aus seinem eigenen Upload laden. Diese werden über serialisierte Felder referenziert. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Für die Szenenverwaltung fehlen die Bindungen, auch für das Struct `Scene`, das in früheren Builds noch verfügbar war. Das Laden der Weltszenen übernimmt CVR selbst.

## Audiomixer und AudioListener [#audio-mixers-and-audiolistener]

Die Bindungen für `AudioMixer`, `AudioMixerSnapshot` und `AudioListener` sind entfallen. Eine `AudioMixerGroup` ist nur als Wert von `AudioSource.outputAudioMixerGroup` verfügbar. Die Eigenschaft lässt sich nur setzen, wenn Audioquelle und Mixergruppe beide zum eigenen Inhalt gehören. Eine zur Laufzeit hinzugefügte `AudioSource` wird automatisch der Mixergruppe der Welt zugeordnet. Das gilt auch für die Wiedergabe über `AudioSource.PlayClipAtPoint`.

## Coroutinen und Yield-Anweisungen [#coroutines-and-yield-instructions]

Da `Coroutine`, `MonoBehaviour.StartCoroutine` und die `WaitFor*`-Typen keine Binder haben, müssen zeitgesteuerte Abläufe entweder über eigene Timer in `Update` oder über einen kleinen Zustandsautomaten gesteuert werden, dessen Zustände das Skript selbst weiterschaltet.

## Eingeschränkte Bindungen in UnityEngine.Rendering [#most-of-unityenginerendering]

Aus diesem Bereich sind nur die neun Typen `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` und `SphericalHarmonicsL2` gebunden. Gegenüber früheren Builds sind unter anderem die Bindungen für `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` und die Raytracing-Typen aus `UnityEngine.Experimental.Rendering` entfallen. Befehlspuffer lassen sich nur in Welten an Kameras binden.

## APIs nur für Welten [#world-only-apis]

Diese APIs sind ausschließlich im Welt-Linker gebunden. Bei Aufrufen aus Avataren und Props wird daher jeweils ein leerer Stub ausgeführt.

| Gruppe | APIs |
| --- | --- |
| Objekterstellung | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, die Konstruktoren für Texturen und Render-Texturen, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Änderungen am globalen Zustand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, die Schatteneinstellungen in `QualitySettings`, NavMesh-Daten und NavMesh-Links |
| GPU und direktes Rendern | `Graphics.Blit` sowie sämtliche Überladungen von `Graphics.DrawMeshInstanced`, außerdem `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, die Konstruktoren von `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe` und `Texture2D.ReadPixels` |
| Eingabe und Avatare | `Input`, `AvatarBuilder` |
| CVR-APIs für Welten | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Die Seite zum Umfang der UnityEngine-API führt alle [nur in Welten verfügbaren API-Elemente](unity-surface.md#world-only-members) auf.

## Nicht aufrufbare APIs im Modul [#in-the-module-but-not-callable]

Da das WASM-Modul des CCK und der Spiel-Build bei einigen APIs voneinander abweichen, lassen sich deren Aufrufe zwar kompilieren, beim Ausführen funktionieren sie jedoch in keinem Inhaltstyp.

| API | Verhalten im aktuellen Spiel-Build |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` und die übrigen API-Elemente) | Der Typ ist im Modul deklariert. Da jedoch keiner der beiden Linker Importe für `CVRClone_*` definiert, führt jeder Aufruf in Welten, Props und Avataren einen Stub aus. `Create` gibt ein Klonobjekt mit dem Handle `0` zurück, ohne das ursprüngliche Objekt zu klonen. |
| `UnityEngine.PhysicsMaterial` und `PhysicMaterial` | Im Spiel ist `PhysicsMaterial` gebunden, im Modul existiert jedoch nur der Name `PhysicMaterial` aus Unity 2022. Deshalb lässt sich Code mit `PhysicsMaterial` nicht kompilieren. Da der aktuelle Spiel-Build `PhysicMaterial` nicht mehr bindet, führen sämtliche Aufrufe für `PhysicMaterial` einen Stub aus. Physikmaterialien lassen sich per Skript weder erstellen noch ändern und werden dem Collider im Editor zugewiesen. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Für beide Methoden gibt es Bindungen, doch jeder Aufruf löst `NotImplementedException` aus. Als Ersatz dienen `LocalPlayer.CharacterController.SetPosition` und `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Die APIs sind für Welten gebunden, lösen dort jedoch bei jedem Aufruf `NotImplementedException` aus. In Props und Avataren werden Stubs aufgerufen. |

## Entfallene Bindungen aus Unity 2022 [#unity-2022-names-the-game-no-longer-binds]

Das WASM-Modul des CCK wurde auf Grundlage der früheren Unity-2022-Bindungen des Spiels generiert und enthält deren Namen weiterhin. Da diese Bindungen im aktuellen Spiel-Build entfallen sind, fehlen 125 der zugehörigen Hostfunktionen in beiden Linkern. Skripte mit solchen Aufrufen lassen sich weiterhin kompilieren und laden. In Welten, Props und Avataren wird beim Aufruf jedoch ein leerer Stub ausgeführt, der ohne weitere Wirkung oder Fehlermeldung `0`, `false`, einen Nullvektor oder ein Objekt mit dem Handle `0` zurückgibt. Auch für die Namen, die Unity 6 als Ersatz für einige der entfallenen Namen eingeführt hat (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), fehlen die Bindungen. Die [Typreferenz](/wasm/api/types/) kennzeichnet diese API-Elemente auf der jeweiligen Seite als wirkungslos. Der [Skriptvalidator](../validator.mdx) meldet entsprechende Aufrufe ebenfalls.

| Entfallene Bindung | Alternative |
| --- | --- |
| `Rigidbody.velocity` | Die Geschwindigkeit lässt sich mit `rb.GetPointVelocity(rb.worldCenterOfMass)` abfragen und mit `rb.AddForce(target - current, ForceMode.VelocityChange)` ändern. `angularVelocity` bleibt verfügbar. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Dämpfung und Masse werden im Inspector eingestellt. Für die Masse lässt sich auch das weiterhin gebundene `mass` verwenden. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Als Ersatz stehen `AddForce` und `bodyType` bereit. Die Dämpfung wird im Inspector eingestellt. |
| `ArticulationBody.velocity` | Keine gebundene Alternative. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Als Alternativen kommen der direkte Objektvergleich, ein Aufruf von `GetHashCode()` oder das Auslesen von `RaycastHit.collider` infrage. |
| `PhysicMaterial` (alle API-Elemente) | Das Material wird dem Collider im Editor zugewiesen. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Keine gebundene Alternative. |
| `Physics2D` mit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` sowie einigen Überladungen von `RaycastNonAlloc` und `GetRayIntersectionNonAlloc` | Als Ersatz eignen sich Abfragen, die Speicher für ihre Ergebnisse reservieren, etwa `Physics2D.Raycast` und `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` und `PointEffector2D` mit `drag` und `angularDrag` | Keine gebundene Alternative. |
| `Light.shape`, `Light.cookieSize` | Beide Werte werden im Inspector eingestellt. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Keine gebundene Alternative. |
| `OffMeshLink` (alle API-Elemente), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Als Ersatz dient `NavMeshLink` aus `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Zeilenumbruch und Kerning werden im Inspector eingestellt. `SetText(string)` und `text` bleiben verfügbar. |
| `TMP_Asset` mit `hashCode`, `instanceID` und `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` mit `spriteAsset` und `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Keine gebundene Alternative. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` mit einem `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Die übrigen Überladungen des jeweiligen Konstruktors oder der jeweiligen Methode bleiben verfügbar. |

## Bindungen mit eingeschränktem Zugriff [#things-that-exist-but-are-restricted]

Bei den folgenden Bindungen hängt der zulässige Zugriff vom Geltungsbereich des Zielobjekts ab.

`GameObject.Find` ist für alle Inhaltstypen gebunden und kann auch Objekte fremder Inhalte zurückgeben. Solche Objekte erhalten den Geltungsbereich `ExternalContent` und lassen sich nur lesen. Für `Object.Destroy` und `DestroyImmediate` muss das Zielobjekt zum eigenen Inhalt gehören.

Prefab-Assets haben den Geltungsbereich `None`, sodass sämtliche Aufrufe über ihr Handle verweigert werden, einschließlich der Lesezugriffe. Solche Assets lassen sich ausschließlich mit `Instantiate` verwenden, das nur in Welten verfügbar ist.

## ScriptableObject [#scriptableobject]

`ScriptableObject` wird nicht unterstützt, da es nur als referenzierter Basistyp ohne eigenen Binder vorkommt. Felder, die ein `ScriptableObject` enthalten, werden daher nicht in das Modul übernommen. Gemeinsam genutzte Daten lassen sich in `[WasmSerialized]`-Klassen an einem `WasmBehaviour` oder in einfachen Feldern eines Behaviours für die Konfiguration ablegen. Weitere Angaben dazu enthält die Seite zur [Serialisierung](../serialization.md).

## System.IO [#systemio]

Ein Dateisystem ist nicht verfügbar. Die WASI-Importe sind in `WasmStubs` als Stubs mit dem hier beschriebenen Verhalten implementiert.

| Import | Verhalten |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Rückgabewert `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Rückgabewert `0` ohne Daten |
| `environ_get`, `environ_sizes_get` | Rückgabewert `0` bei leerer Ausgabe |
| `clock_time_get` | Liefert Zeitwerte der Systemuhren |
| `random_get`, `mono_wasm_browser_entropy` | Füllen den Puffer mit Zufallswerten aus `System.Random` |
| `sched_yield`, `poll_oneoff` | Rückgabewert `0` |

In Welten lassen sich Daten über den [Dateispeicher](../file-storage.md) dauerhaft speichern. Die von `random_get` gelieferten Zufallswerte sind kryptografisch unsicher, da sie aus `System.Random` stammen.

## System.Net und Sockets [#systemnet-and-sockets]

Ein direkter Zugriff über TCP, UDP oder HTTP ist nicht möglich. Der Datenaustausch mit anderen Spielern in derselben Instanz läuft über die unter [Netzwerk](../networking.md) beschriebenen Funktionen. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` existieren, doch die zugehörige HTTP-Hostfunktion fehlt in diesem Build. Näheres dazu steht unter [Weltberechtigungen](../world-permissions.md).

## Prozesse, P/Invoke und Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Unterprozesse lassen sich nicht starten. |
| `[DllImport]` | Das Modul kann ausschließlich Funktionen importieren, die der CVR-Linker bereitstellt. Für alle übrigen Importe werden leere Stubs eingesetzt. |
| `System.Reflection.Emit` | Die NativeAOT-Toolchain unterstützt diese API nicht. Das generierte Projekt setzt außerdem `IlcDisableReflection`, sofern Reflection in `CCKWasmProjectDescriptor` nicht aktiviert ist. Bei aktivierter Reflection wird das Modul deutlich größer. |

## Threads und async [#threads-and-async]

Da WASM-Threads in Wasmtime deaktiviert sind, lässt sich mit `System.Threading.Thread` kein eigener Thread starten. Code mit `Task` und `async` lässt sich zwar kompilieren, wird aber vollständig auf dem einzigen Thread der VM ausgeführt, und zwar noch innerhalb des Ereignisaufrufs, der die Ausführung gestartet hat. Wird eine Unity- oder CVR-Bindung außerhalb des Hauptthreads aufgerufen, löst sie `InvalidOperationException` aus.

## Nicht ausgelöste Ereignisse [#disallowed-events]

Der Host löst die Ereignisse `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` und `OnConnectedToServer` zu keinem Zeitpunkt aus. Die verfügbaren Ereignisse sind unter [Ereignisse](../events.md) beschrieben.

## Aufgaben und verfügbare APIs [#summary]

| Aufgabe | API oder Vorgehen |
| --- | --- |
| Dateien lesen oder schreiben | [Dateispeicher](../file-storage.md), verfügbar in Welten mit der erforderlichen Berechtigung |
| Daten an andere Spieler senden | [Netzwerk](../networking.md) |
| Tastatur- oder Mauseingaben abfragen | `Input` in Welten und [CVR-Eingabe](cvr-input.md) in allen Inhaltstypen |
| Objekte zur Laufzeit spawnen | `Instantiate` ausschließlich in Welten. In Avataren und Props lassen sich keine Objekte per Skript spawnen. |
| Benutzeridentität abfragen | `Player.GetUserId()` setzt die Weltberechtigung `AccessUserIdentity` voraus. |
| Ein Asset zur Laufzeit laden | Das Asset bereits beim Build referenzieren. |
| Code auf einem anderen Thread ausführen | Nicht unterstützt |

## Verwandte Themen [#related]

Die [Bindungsübersicht](bindings-surface.mdx) verzeichnet sämtliche Bindungen. Die Seite zum [Umfang der UnityEngine-API](unity-surface.md) behandelt die nur in Welten verfügbaren API-Elemente und die Schutzprüfungen. Die Seite zu [Berechtigungen](../permissions.md) erläutert, unter welchen Bedingungen auch ein gebundener Aufruf eine Ausnahme auslösen kann.
