---
title: "WASM-Skripte für Props"
description: "API-Umfang von WASM-Prop-Skripten in CVR mit Beispielen für Zielrichtung, Eingaben, Raycasts, Logik auf dem Client des Besitzers und Synchronisierung."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Der Prop-Linker bindet für Prop-Skripte Physikabfragen ebenso wie `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` und `Networking`. Für Eingaben gelten besondere Einschränkungen. Lesezugriffe auf `UnityEngine.Input` liefern ohne Fehlermeldung `0` oder `false`, und das Spiel stellt Skripten keine `OnMouse*`-Ereignisse zu. Als Grundlage für die Zielrichtung dient `Camera.main`, ersatzweise `GetViewPoint()`. Mausklicks lassen sich über `CVRInput.InteractRight` (linke Maustaste im Desktop-Modus) und `CVRInput.GripRight` (rechte Maustaste) abfragen. Das Skript sollte Eingaben nur verarbeiten, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt.

Die Angaben auf dieser Seite wurden anhand des aktuellen Spiel-Builds (public-scripting vom 8. Dezember 2026, Build 27217775, stabile Version 2026.4.0 mit Skripting) und des CCK 4.0.3-Preview.2-WASM mit WASM-Modul 0.0.86 geprüft. Da Avatarskripte denselben Prop-Linker nutzen, gilt auch für sie die Tabellenspalte „Nur in Welten verfügbar“. Der aktuelle Spiel-Build weist Avatarskripten keinen Besitzerkontext zu, sodass jeder Aufruf mit Zugriffsprüfung eine Ausnahme auslöst und nur wenige der in Props verfügbaren API-Elemente auch in Avatarskripten nutzbar sind. Eine Zugriffsprüfung findet bei allen Unity-API-Elementen außer `Debug.Log*`, `Object.ToString` und `Object.GetHashCode` statt. Von den CVR-Funktionen lassen sich in Avatarskripten nur die Getter ohne Zugriffsprüfung, `Networking` und `WasmUtils.GetOwnerContext` nutzen. Die Seite zu den [Berechtigungen](/wasm/permissions/) erläutert den fehlenden Besitzerkontext bei Avataren.

## Rückgabewerte von Stubs und Zugriffsfehler [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registriert die Bindungen für Props. Bevor das Modul startet, setzt `WasmScripting.WasmVM` für jeden Import, den der Prop-Linker nicht definiert, einen leeren Stub ein. Je nach Rückgabetyp liefert der Stub `0`, `false`, einen Nullvektor, eine leere Zeichenkette oder bei einem Objektrückgabewert das rohe Handle `0`. Weil der Gast nur das Handle `-1` als `null` behandelt, ist das vom Stub zurückgegebene Objekt ungleich `null` und verursacht beim ersten Zugriff einen Fehler. Da der Stub selbst weder eine Ausnahme auslöst noch einen Logeintrag erzeugt, bleibt ein nur für Welten verfügbarer Aufruf in einem Prop scheinbar wirkungslos.

Schlägt bei einem gebundenen API-Element die Zugriffsprüfung fehl, löst der Aufruf im Skript `WasmAccessDeniedException` aus und der Host protokolliert den Fehler in `Player.log` (siehe [Fehler und Debugging](/wasm/errors-and-debugging/)).

## API-Umfang für Props [#capability-matrix-for-props]

Zu den Lesezugriffen in der Tabelle zählen Getter und Methoden, die das Objekt unverändert lassen. Sie akzeptieren alle Szenenobjekte mit Ausnahme von Prefab-Assets (Geltungsbereich `Self` oder `ExternalContent`). Schreibzugriffe über Setter und Methoden, die Daten ändern, sind auf Objekte innerhalb desselben Props beschränkt (Geltungsbereich `Self`). Die Seiten der [Typreferenz](/wasm/api/types/) kennzeichnen die Verfügbarkeit der einzelnen API-Elemente.

| Typ | In Props verfügbar | Nur in Welten verfügbar (Stubs in Props) | Ohne Bindung |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Sämtliche Abfragen (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` setzt voraus, dass beide Collider zum selben Prop wie das Skript gehören. `gravity` und die übrigen Einstellungen lassen sich auslesen. | Schreibzugriff auf `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` fehlen im CCK-Modul und führen deshalb zu Compilerfehlern. |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jeder dieser Getter erfordert einen Hostaufruf. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, sämtliche Getter sowie `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` und die übrigen Koordinatenumrechnungen. Setter sind auf Camera-Komponenten innerhalb desselben Props beschränkt. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, Befehlspuffer | `CVR.CVRCamera` (siehe [CVR-Hostfunktionen für Kameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Alle Szenenobjekte lassen sich lesen (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schreibzugriffe bleiben auf Objekte im selben Prop beschränkt (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktoren | Konstruktoren für Wert- und Hilfsobjekte (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`). Über die Kompatibilitätsimporte des Spiels für Unity 2022 sind außerdem `new PhysicMaterial(...)` und die Überladung von `new Texture2D(...)` mit acht Argumenten gebunden. | `new Material(...)`, `new Mesh()`, alle übrigen Überladungen von `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Ersetzt ein Stub den Konstruktor, liefert er ein Objekt mit Handle `0`, das zwar von null verschieden ist, aber auf kein echtes Objekt verweist. | |
| `UnityEngine.Rigidbody` | Lesezugriffe auf alle Physikkörper in der Szene, einschließlich `velocity`, `drag` und `angularDrag`. Das Spiel leitet diese Zugriffe an `linearVelocity`, `linearDamping` und `angularDamping` aus Unity 6 weiter. Schreibzugriffe und `AddForce` sind auf Physikkörper im eigenen Prop beschränkt. | | `linearVelocity`, `linearDamping` und die übrigen Namen aus Unity 6 fehlen im CCK-Modul. Aufrufe mit diesen Namen führen zu einem Kompilierfehler. |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` und `GetInteger` lassen sich an jedem Animator der Szene aufrufen. `SetFloat`, `SetBool` und `SetTrigger` sind auf die Animator-Komponenten desselben Props beschränkt. | | |
| `UnityEngine.Input` | | Sämtliche API-Elemente liefern `0`, `false` oder eine leere Zeichenkette. | |
| `CVR.CVRInput` | Sämtliche Lesezugriffe (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Die Seite zur [CVR-Eingabe](/wasm/api/cvr-input/) erläutert die Einschränkungen. | `Set*`-Methoden ändern ausschließlich die lokale Kopie der Eingabewerte. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Die gebundenen Methoden `SetOriginPosition` und `SetOriginRotation` lösen beim Aufruf `NotImplementedException` aus. |
| `CVR.AvatarPoint` | Die zehn Getter (siehe [CVR-Hostfunktionen](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` lässt sich nur auf dem Client des Spielers ausführen, der das Prop gespawnt hat. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-Ereignisse | `Start`, `Update`, `FixedUpdate`, Trigger- und Kollisionsereignisse, `OnInputReady` sowie Spieler- und Prop-Ereignisse | | Das Spiel stellt `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` und alle weiteren `OnMouse*`-Ereignisse nicht zu (siehe [Ereignisse](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Sämtliche API-Elemente | |

Für Raycasts gibt es sowohl die Überladung `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, die einen Strahl entgegennimmt, als auch die Varianten mit Ursprung und Richtung. `Ray` und `RaycastHit` sind einfache Structs, die CVR über den linearen Speicher kopiert. Wenn eine Abfrage in Unity `QueryTriggerInteraction` entgegennimmt, akzeptiert sie den Parameter auch in WASM und reicht ihn unverändert weiter.

## Zielrichtung aus der Spielersicht [#aim-from-the-players-view]

In Props liefert `Camera.main` die Hauptkamera des Spiels und damit die Perspektive des lokalen Spielers. CVR richtet den Desktop-Pointer über `Camera.main` aus (`ABI_RC.Core.InteractionSystem.ControllerRay`), wobei der Vorwärtsvektor der Kamera im Desktop-Modus durch das Fadenkreuz zeigt. Da die Kamera außerhalb des Props liegt, fällt sie in den Geltungsbereich `ExternalContent`. Damit lassen sich `transform.position` und `transform.forward` lesen, während jeder Schreibzugriff auf die Kamera eine Ausnahme auslöst.

Ersatzweise lässt sich `LocalPlayer.PlayerObject.GetViewPoint()` verwenden. Der zurückgegebene Transform befindet sich an der Blickposition des Avatars und ist dem Kopfknochen untergeordnet, sodass sein Vorwärtsvektor dessen Drehung folgt. Ob die Neigung des Kopfknochens genau der Neigung der Desktop-Kamera entspricht, hängt vom Avatar und von der IK ab und ist ungeklärt. Ohne humanoiden Avatar liegt die Blickposition ersatzweise 1,6 m über dem Wurzelobjekt des Spielers. Sie ist dann ohne Neigung in dessen Vorwärtsrichtung ausgerichtet. Soll der Strahl genau durch das Fadenkreuz verlaufen, dient `Camera.main` als Grundlage.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Mausklicks im Desktop-Modus und Controllereingaben im VR-Modus [#read-clicks-on-desktop-and-in-vr]

Im Desktop-Modus ist die linke Maustaste standardmäßig der Aktion Interact und die rechte der Aktion Grab zugeordnet (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` verwendet die Aktionen aus `DesktopControls`). Daraus ergeben sich die Werte für `CVRInput.InteractRight` und `CVRInput.GripRight` sowie die Bits `CVRButton.InteractRight` und `CVRButton.GripRight`. Im VR-Modus liefern der Trigger und der Grip des rechten Controllers dieselben Eingabewerte. Das Spiel schreibt `CVRInput` einmal pro Eingabeframe in jede VM, einschließlich der Prop-VMs.

Ob eine Taste neu gedrückt wurde, lässt sich im Skript anhand des Zustands im aktuellen und im vorherigen Frame erkennen. Im aktuellen CCK-Modul liefern `WasPressedThisFrame` und `WasReleasedThisFrame` bei jeder Zustandsänderung jeweils true, sodass sich Drücken und Loslassen damit nicht unterscheiden lassen (siehe [CVR-Eingabe](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

Anhand von `CVRInput` lässt sich nicht erkennen, ob ein Menü geöffnet ist oder der Spieler gerade tippt, da entsprechende Flags fehlen. Sollen Klicks auf ein Menü unberücksichtigt bleiben, lässt sich im Prop ein `CVRParameterStream` einrichten, der `IsAnyMenuOpen`, `ChatBoxIsTyping` und `GrippedObjectRight` in einen Animator schreibt. Das Skript kann die Werte dann mit `Animator.GetFloat` auslesen. Derselbe Parameter-Stream kann auch `TriggerRightValue` und `GripRightValue` setzen, die das Spiel aus denselben Feldern des Eingabemanagers liest wie `CVRInput.InteractRight` und `CVRInput.GripRight`. Ob das Spiel diese Eingabewerte bereits auf null setzt, solange ein Menü den Fokus hat, ist ungeklärt.

Für `UnityEngine.Input.GetMouseButton` fehlt wie für alle API-Elemente von `Input` die Bindung im Prop-Linker, sodass der Aufruf in Props stets `false` liefert.

## Raycasts aus einem Prop [#raycasting-from-a-prop]

Das Beispiel verbindet Eingabeverarbeitung und Zielrichtung mit einer Zugriffsprüfung. Nur die Prop-Kopie auf dem Client des Spielers, der das Prop gespawnt hat, verarbeitet Eingaben. Der Strahl folgt der Blickrichtung, und das Skript prüft für jeden Treffer die Leseberechtigung, bevor es auf die Objekthierarchie zugreift.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Die Prüfung des Geltungsbereichs fängt Sonderfälle ab. Im aktuellen Spiel-Build erhalten alle zur Laufzeit vorhandenen Szenenobjekte, einschließlich der Spieler und spielinterner Objekte mit dem Tag `ABI_INTERNAL_OBJECT`, den Geltungsbereich `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Ihr Transform lässt sich deshalb lesen. Bei einem Handle mit dem Geltungsbereich `None`, etwa für ein Prefab-Asset, wird jeder Lesezugriff abgewiesen. Wird ein Collider nach dem Raycast-Treffer zerstört, löst der nächste Aufruf am Collider `WasmInvalidHandleException` aus, während `GetScopeContext` dafür `None` zurückgibt. Die Prüfung erfordert einen Hostaufruf und verhindert, dass ein Raycast-Treffer die laufende Eingabeverarbeitung unerwartet mit einer Ausnahme unterbricht. Das Bit `Self` bleibt Voraussetzung für Schreibzugriffe und sollte geprüft werden, bevor das Skript das getroffene Objekt verschiebt, aktiviert oder deaktiviert.

Das Enum, mit dem das Spiel die Geltungsbereiche definiert, enthält auch `GameInternal` (Wert 4). Der aktuelle Spiel-Build weist diesen Wert an keiner Stelle zu, und in der Kopie des Enums im CCK-Modul fehlt der Name. Creator berichten von Fehlern beim Zugriff auf die Transforms von Spielern oder GameObjects, die ein Raycast getroffen hat. Da der aktuelle Spiel-Build solche Fehler beim Lesen nicht auslöst, sollte in diesem Fall geprüft werden, ob ein Schreibzugriff vorlag oder das Objekt bereits zerstört war.

## Logik auf dem Client des Besitzers [#owner-only-logic]

Ein Prop-Skript wird auf jedem Client ausgeführt, der das Prop geladen hat. `WasmUtils.GetOwnerContext()` liefert auf dem Client des Spielers, der das Prop gespawnt hat, `CVRScriptOwnerContext.Self` und auf allen übrigen Clients `Other`. Nur bei `Self` sollte das Skript Eingaben lesen, das Prop bewegen und verbindliche Zustandsnachrichten senden. Ein Aufruf von `Prop.Destroy()` wird auf Clients mit `Other` abgewiesen. Die Seite zu den [Berechtigungen](/wasm/permissions/) führt sämtliche Zugriffsprüfungen auf.

## Zustandssynchronisierung und spätere Beitritte [#syncing-state-and-late-joiners]

Die spieleigene Prop-Synchronisierung läuft getrennt von den Netzwerknachrichten des Skripts und beansprucht dessen Budget daher nicht. Aus dem Code geht nicht hervor, ob das Spiel auch ein Wurzelobjekt synchronisiert, das ausschließlich vom Skript bewegt wird. Creator berichten, dass es synchronisiert wird, wenn das Prop auf dem Client des Spielers, der es gespawnt hat, zusätzlich einen `CVRParameterStream` ausführt. Bevor sich ein Skript auf dieses Verhalten stützt, sollte es in einer Instanz überprüft werden.

Was das Skript darüber hinaus festlegt, etwa eine Auswahl, einen Punktestand oder eine Reihenfolge, bleibt lokal, bis es den Wert mit `Networking.SendMessage` überträgt. Jede Prop-VM hat ein eigenes Netzwerkbudget mit einer dauerhaften Übertragungsrate von 8 KB/s, einem Kurzzeitlimit von 32 KB und einer Warteschlange von 256 KB. Da der Host keine früheren Nachrichten speichert, erhält ein Client, der das Prop später lädt, keine der zuvor gesendeten Nachrichten. Die später geladene Kopie sollte daher in `Start` den aktuellen Zustand beim Spieler abfragen, der das Prop gespawnt hat, wie im Beispiel [Würfel-Prop](/wasm/examples/prop/dice-roller/). Die Seite zum [Netzwerk](/wasm/networking/#props) beschreibt die Grenzwerte und die Bedingungen, unter denen Nachrichten ohne Meldung verworfen werden.

## Warum bleibt ein Aufruf ohne erkennbare Wirkung? [#why-a-call-silently-does-nothing]

Die folgende Reihenfolge dient zur Prüfung der wahrscheinlichsten Ursachen.

1. Prüfen, ob der Aufruf nur in Welten verfügbar ist und der Prop-Linker ihn deshalb durch einen Stub ersetzt (`Input`, der Setter für `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Prüfen, ob das Skript ein Ereignis voraussetzt, das das Spiel nie zustellt (`OnMouse*`).
3. Bei einem Setter prüfen, ob er auf ein Objekt außerhalb des Props zugreift. Ein solcher Aufruf löst eine Ausnahme aus. Den Eintrag in `Player.log` prüfen.
4. Prüfen, ob das Netzwerkbudget zum Verwerfen der Nachricht geführt hat. Mit `Networking.WillMessageBeDropped` lässt sich vorab feststellen, ob die Nachricht verworfen würde.
5. Prüfen, ob der Code auf der Prop-Kopie eines anderen Spielers läuft und die Prüfung des Besitzerkontexts die Methode vorzeitig beendet.

Mögliche Ursachen beim Build behandelt die Seite zur [Fehlerbehebung](/wasm/troubleshooting/).

## Kosten pro Frame [#cost-per-frame]

Für jeden Aufruf erhält eine Prop-VM 2 bis 50 ms aus einem Zeitvorrat von 500 ms, der sich pro Sekunde um 50 ms auffüllt (siehe [Grenzwerte](/wasm/limits/)). Jeder Zugriff auf ein Unity-API-Element erfordert einen Hostaufruf, auch auf jeden Getter von `RaycastHit`. Es empfiehlt sich daher, `hit.point` einmal auszulesen und in einer lokalen Variablen zu speichern. Da `Physics.OverlapSphere`, `OverlapBox` und `OverlapCapsule` bei jedem Aufruf ein neues Array anlegen und es für Überlappungsabfragen keine NonAlloc-Variante gibt, sollten sie nach Möglichkeit in größeren Zeitabständen als einmal pro Frame ausgeführt werden. Für viele Treffer pro Frame sind `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` und `CapsuleCastNonAlloc` gebunden.

`Camera.main`, `LocalPlayer.PlayerObject` und die Blickposition lassen sich zwischenspeichern. Die Werte sollten alle ein bis zwei Sekunden aktualisiert werden, da beim Wechsel zwischen Desktop- und VR-Modus eine andere Kamera zur Hauptkamera werden kann. Die Seite zur [Performance](/wasm/performance/) beschreibt das vollständige Kostenmodell.

## Verwandte Themen [#related]

Die [Beispiele im Prop-Kontext](/wasm/examples/prop/) zeigen, welche Vorgehensweisen sich für Props eignen und welche Aufrufe vermieden werden sollten. Die [Bindungsübersicht](/wasm/api/bindings-surface/) bietet eine Suche über alle API-Elemente, und die Seite zur [KI-gestützten Skripterstellung](/wasm/ai-assisted-authoring/) enthält eine Anleitung für KI-Assistenten.
