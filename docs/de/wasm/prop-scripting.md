---
title: "Skripting für Props"
description: "Welche Aufrufe ein WASM-Prop-Skript in CVR unterstützt und wie du aus der Spielersicht zielst, Klicks liest, Raycasts nutzt und den Zustand über den Besitzer synchronisierst."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Prop-Skripte nutzen den Prop-Linker. Damit stehen ihnen Physikabfragen, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` und `Networking` zur Verfügung. Bei der Eingabe gibt es einen Stolperstein. Lesezugriffe auf `UnityEngine.Input` liefern ohne Fehlermeldung `0` oder `false`. Das Spiel stellt Skripten keine `OnMouse*`-Ereignisse zu. Ziele mit `Camera.main` und greif bei Bedarf auf `GetViewPoint()` zurück. Lies Klicks über `CVRInput.InteractRight` (linke Maustaste auf dem Desktop) und `CVRInput.GripRight` (rechte Maustaste). Verarbeite Eingaben nur, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt.

Die Angaben auf dieser Seite wurden mit dem aktuellen Spielbuild (public-scripting 2026-11-28, Build 27001621) und CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) geprüft. Avatarskripte nutzen denselben Prop-Linker, deshalb gilt die Spalte für Aufrufe, die Welten vorbehalten sind, auch für sie. Was in einem Prop funktioniert, läuft auf einem Avatar allerdings nur in wenigen Fällen. Der aktuelle Spielbuild gibt Avatarskripten keinen Besitzerkontext. Jeder Member mit Zugriffsprüfung löst dort eine Ausnahme aus. Das betrifft alle Unity-Member außer `Debug.Log*`, `Object.ToString` und `Object.GetHashCode`. Von den CVR-Funktionen laufen dort nur die Getter ohne Zugriffsprüfung, `Networking` und `WasmUtils.GetOwnerContext`. Die Einschränkung beim Besitzerkontext von Avataren ist unter [Berechtigungen](/wasm/permissions/) beschrieben.

## Was „tut nichts“ bedeutet

`WasmScripting.BindingManager.BindProp` registriert die Bindungen für Props. Vor dem Modulstart ergänzt `WasmScripting.WasmVM` für jeden Import, den der Prop-Linker nicht definiert, einen leeren Stub. Er liefert je nach Rückgabetyp `0`, `false`, einen Nullvektor, eine leere Zeichenkette oder für Objekte das rohe Handle `0`. Der Gast behandelt nur das Handle `-1` als `null`. Ein vom Stub zurückgegebenes Objekt ist deshalb von `null` verschieden und verursacht beim ersten Zugriff einen Fehler. Der Stub selbst löst keine Ausnahme aus und schreibt nichts ins Log. Deshalb wirkt ein Aufruf, der Welten vorbehalten ist, in einem Prop so, als wäre nichts passiert.

Schlägt bei einem gebundenen Member die Zugriffsprüfung fehl, löst der Aufruf in deinem Skript `WasmAccessDeniedException` aus. Der Host schreibt den Fehler in `Player.log` (siehe [Fehler und Debugging](/wasm/errors-and-debugging/)).

## Verfügbare Funktionen in Props

Lesezugriffe in der Tabelle sind Getter und schreibgeschützte Methoden. Sie akzeptieren alle Objekte in der Szene außer Prefab-Assets (Geltungsbereich `Self` oder `ExternalContent`). Schreibzugriffe sind Setter und Methoden, die Daten ändern. Sie akzeptieren nur Objekte in deinem eigenen Prop (Geltungsbereich `Self`). Die Kennzeichnungen für einzelne Member findest du auf den jeweiligen Seiten der [Typreferenz](/wasm/api/types/).

| Typ | Funktioniert in Props | Nur für Welten (in Props durch Stubs ersetzt) | Nirgends gebunden |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle Abfragen (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Für `IgnoreCollision` müssen beide Collider in deinem Prop liegen. `gravity` und die übrigen Einstellungen lassen sich lesen. | `Physics.gravity` setzen | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (fehlen im CCK-Modul, daher schlägt die Kompilierung fehl) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jeder Getter ist ein Hostaufruf. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle Getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` und die übrigen Umrechnungen. Setter funktionieren nur an einer Camera in deinem Prop. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, Befehlspuffer | `CVR.CVRCamera` (siehe [CVR-Kameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lesezugriffe auf alle Szenenobjekte (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schreibzugriffe innerhalb deines Props (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktoren | Wert- und Hilfsobjekte (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, alle Überladungen von `new Texture2D(...)`, `new PhysicMaterial(...)` (inzwischen nirgends mehr gebunden), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Ein Konstruktor-Stub liefert ein Objekt mit Handle `0`. Der Wert ist von null verschieden, verweist aber auf kein echtes Objekt. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` und `GetInteger` auf jedem Animator in der Szene. `SetFloat`, `SetBool` und `SetTrigger` auf Animator-Komponenten in deinem Prop. | | |
| `UnityEngine.Input` | | Alle Member. Sie liefern `0`, `false` oder eine leere Zeichenkette. | |
| `CVR.CVRInput` | Alle Lesezugriffe (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Die Einschränkungen stehen unter [CVR-Eingabe](/wasm/api/cvr-input/). | `Set*`-Methoden ändern nur deine eigene Kopie. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` und `SetOriginRotation` sind gebunden, lösen aber `NotImplementedException` aus. |
| `CVR.AvatarPoint` | Alle zehn Getter (siehe [CVR-Hostfunktionen](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` funktioniert nur auf dem Client des Spielers, der das Prop gespawnt hat. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-Ereignisse | `Start`, `Update`, `FixedUpdate`, Trigger- und Kollisionsereignisse, `OnInputReady`, Spieler- und Prop-Ereignisse | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` und die übrigen `OnMouse*`-Ereignisse werden nie zugestellt (siehe [Ereignisse](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle Member | |

Auch die Überladungen mit einem Strahl funktionieren. Es gibt sowohl `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` als auch die Varianten mit Ursprung und Richtung. `Ray` und `RaycastHit` sind einfache Structs, die CVR über den linearen Speicher kopiert. Jede Abfrage, die in Unity `QueryTriggerInteraction` annimmt, akzeptiert den Parameter auch hier und reicht ihn unverändert weiter.

## Aus der Spielersicht zielen

`Camera.main` ist für Props gebunden und liefert die Hauptkamera des Spiels, also die Sicht des lokalen Spielers. Das Spiel richtet seinen Desktop-Pointer mit `Camera.main` aus (`ABI_RC.Core.InteractionSystem.ControllerRay`). Auf dem Desktop zeigt der Vorwärtsvektor der Kamera durch das Fadenkreuz. Da die Kamera außerhalb deines Props liegt, hat sie den Geltungsbereich `ExternalContent`. Du kannst `transform.position` und `transform.forward` lesen. Jeder Schreibzugriff auf die Kamera löst eine Ausnahme aus.

Als Ausweichlösung dient `LocalPlayer.PlayerObject.GetViewPoint()`. Der Transform liegt an der Blickposition des Avatars und hängt am Kopfknochen. Sein Vorwärtsvektor dreht sich deshalb mit dem Kopfknochen. Ob dessen Neigung exakt mit der Neigung der Desktop-Kamera übereinstimmt, hängt vom Avatar und von der IK ab und ist ungeklärt. Ohne humanoiden Avatar liegt die Blickposition ersatzweise 1,6 m über dem Wurzelobjekt des Spielers. Sie zeigt ohne Neigung in dessen Vorwärtsrichtung. Wenn du genau durch das Fadenkreuz zielen willst, nimm `Camera.main`.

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

## Klicks auf dem Desktop und Eingaben in VR lesen

Auf dem Desktop ist die linke Maustaste standardmäßig mit Interact belegt, die rechte mit Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, mit den Aktionen aus `DesktopControls`). Diese Aktionen liefern die Werte für `CVRInput.InteractRight` und `CVRInput.GripRight` sowie für die Bits `CVRButton.InteractRight` und `CVRButton.GripRight`. In VR stammen dieselben Werte von der Zeigefingertaste und vom Grip des rechten Controllers. Pro Eingabeframe schreibt das Spiel `CVRInput` einmal in jede VM, auch in Prop-VMs.

Um das Drücken einer Taste zu erkennen, vergleich den aktuellen Frame mit dem vorherigen. Im aktuellen CCK-Modul liefern `WasPressedThisFrame` und `WasReleasedThisFrame` bei jeder Änderung true. Damit lässt sich das Drücken nicht vom Loslassen unterscheiden (siehe [CVR-Eingabe](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` hat kein Flag, das dir sagt, ob ein Menü offen ist oder der Spieler gerade tippt. Wenn du Klicks aufs Menü ignorieren willst, füge im Prop einen `CVRParameterStream` hinzu, der `IsAnyMenuOpen`, `ChatBoxIsTyping` und `GrippedObjectRight` in einen Animator schreibt. Lies die Werte im Skript mit `Animator.GetFloat`. Derselbe Parameter-Stream kann auch `TriggerRightValue` und `GripRightValue` schreiben. Das Spiel liest sie aus denselben Feldern des Eingabemanagers wie `CVRInput.InteractRight` und `CVRInput.GripRight`. Ob das Spiel diese Eingaben schon auf null setzt, solange ein Menü den Fokus hat, ist ungeklärt.

`UnityEngine.Input.GetMouseButton` bleibt in einem Prop wirkungslos. Da der Prop-Linker keine `Input`-Member bindet, liefert der Aufruf immer `false`.

## Raycasts aus einem Prop

Im folgenden Beispiel verarbeitet nur die Kopie des Spielers, der das Prop gespawnt hat, die Eingaben. Der Strahl folgt der Blickrichtung, und das Skript prüft jeden Treffer, bevor es auf die Hierarchie zugreift.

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

Die Prüfung des Geltungsbereichs fängt Sonderfälle ab. Im aktuellen Spielbuild erhält jedes zur Laufzeit vorhandene Szenenobjekt den gleichen Geltungsbereich. Das gilt auch für Spieler und spielinterne Objekte mit dem Tag `ABI_INTERNAL_OBJECT`. Sie alle erhalten `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Der Transform solcher Objekte lässt sich lesen. Bei Handles mit dem Geltungsbereich `None` (etwa bei Prefab-Assets) scheitert jeder Lesezugriff. Wird ein Collider nach einem Treffer zerstört, löst der nächste Aufruf auf dem Collider `WasmInvalidHandleException` aus. `GetScopeContext` liefert dafür `None`. Die Prüfung kostet einen Hostaufruf und verhindert, dass ein unerwarteter Treffer die Eingabeverarbeitung mit einer Ausnahme abbricht. Schreibzugriffe brauchen weiterhin `Self`. Prüf dieses Bit, bevor du das getroffene Objekt verschiebst, aktivierst oder deaktivierst.

Das Enum für Geltungsbereiche im Spiel enthält auch `GameInternal` (Wert 4). Der aktuelle Spielbuild weist den Wert nirgends zu, und in der Kopie des Enums im CCK-Modul fehlt der Name. Manche Creator berichten von Zugriffsfehlern am Transform eines Spielers oder eines Spielobjekts, das sie per Raycast getroffen haben. Bei Lesezugriffen tritt dieser Fehler im aktuellen Spielbuild nicht auf. Falls du ihn siehst, prüf, ob der Aufruf etwas geschrieben hat oder ob das Objekt bereits zerstört war.

## Logik nur beim Besitzer ausführen

Ein Prop-Skript läuft auf jedem Client, der das Prop geladen hat. `WasmUtils.GetOwnerContext()` liefert auf dem Client des Spielers, der das Prop gespawnt hat, `CVRScriptOwnerContext.Self` und auf allen anderen Clients `Other`. Lies Eingaben, bewege das Prop und sende verbindliche Zustandsnachrichten nur bei `Self`. `Prop.Destroy()` wird auf Clients mit `Other` ohnehin abgewiesen. Alle Prüfungen stehen unter [Berechtigungen](/wasm/permissions/).

## Zustand synchronisieren und später beitretende Spieler einbinden

Das Spiel synchronisiert Props unabhängig von den Netzwerknachrichten deines Skripts und belastet damit dessen Budget nicht. Ob es auch ein Wurzelobjekt synchronisiert, das nur dein Skript bewegt, ließ sich im Code nicht bestätigen. Creator berichten, dass es klappt, wenn auf dem Client des Spielers, der das Prop gespawnt hat, zusätzlich ein `CVRParameterStream` läuft. Teste das in einer Instanz, bevor du dich darauf verlässt.

Alles Weitere, was dein Skript festlegt, etwa eine Auswahl, einen Punktestand oder eine Reihenfolge, bleibt lokal, bis du es mit `Networking.SendMessage` sendest. Jede Prop-VM hat ihr eigenes Netzwerkbudget von dauerhaft 8 KB/s, einem Kurzzeitlimit von 32 KB und einer Warteschlange von 256 KB. Der Host speichert keine früheren Nachrichten. Ein Client, der das Prop später lädt, bekommt daher nur neue Nachrichten. Lass die später geladene Kopie in `Start` den aktuellen Zustand bei dem Spieler abfragen, der das Prop gespawnt hat. Das Beispiel [Würfel](/wasm/examples/prop/dice-roller/) zeigt, wie das geht. Unter [Netzwerk](/wasm/networking/#props) steht auch, wann Nachrichten ohne Meldung verworfen werden.

## Warum ein Aufruf scheinbar nichts tut

Prüf die wahrscheinlichen Ursachen in dieser Reihenfolge.

1. Der Aufruf ist Welten vorbehalten und wird vom Prop-Linker durch einen Stub ersetzt (`Input`, der Setter für `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Das Ereignis wird nie zugestellt (`OnMouse*`).
3. Der Setter greift auf ein Objekt außerhalb deines Props zu. Das löst eine Ausnahme aus. Schau in `Player.log` nach.
4. Die Nachricht wurde wegen des Netzwerkbudgets verworfen (`Networking.WillMessageBeDropped` zeigt dir das vorab an).
5. Der Code läuft auf der Kopie eines anderen Spielers. Deine Prüfung des Besitzerkontexts beendet die Methode vorzeitig.

Mögliche Ursachen beim Build findest du unter [Fehlerbehebung](/wasm/troubleshooting/).

## Kosten pro Frame

Eine Prop-VM erhält pro Aufruf 2 bis 50 ms aus einem Zeitvorrat von 500 ms, der sich um 50 ms pro Sekunde auffüllt (siehe [Grenzwerte](/wasm/limits/)). Jeder Unity-Member bedeutet einen Hostaufruf, auch jeder Getter von `RaycastHit`. Lies `hit.point` deshalb einmal in eine lokale Variable ein. `Physics.OverlapSphere`, `OverlapBox` und `OverlapCapsule` legen bei jedem Aufruf ein neues Array an. Für Überlappungsabfragen gibt es keine NonAlloc-Variante. Führe sie möglichst in festen Zeitabständen aus und spar dir den Aufruf in jedem Frame. Wenn du viele Treffer pro Frame brauchst, stehen dir `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` und `CapsuleCastNonAlloc` zur Verfügung.

Halte `Camera.main`, `LocalPlayer.PlayerObject` und die Blickposition im Cache. Aktualisiere sie alle ein bis zwei Sekunden, denn beim Wechsel zwischen Desktop und VR kann sich die Hauptkamera ändern. Unter [Performance](/wasm/performance/) findest du das vollständige Kostenmodell.

## Verwandte Themen

Die [Beispiele im Prop-Kontext](/wasm/examples/prop/) zeigen, was in Props funktioniert und welche Aufrufe du meiden solltest. In der [Bindungsübersicht](/wasm/api/bindings-surface/) kannst du alle Member durchsuchen. Unter [Skripte mit KI-Unterstützung schreiben](/wasm/ai-assisted-authoring/) findest du eine Anleitung für KI-Assistenten.
