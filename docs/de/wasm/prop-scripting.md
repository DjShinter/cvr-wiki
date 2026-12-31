---
title: "WASM-Skripte für Props"
description: "CVR-WASM-Prop-Skripte: Möglichkeiten, Besitzer, Folgen, wenn der Spieler geht, der das Prop gespawnt hat, Rezepte für Zielen, Klicks, Raycasts und Sync."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

Ein Prop-Skript läuft auf jedem Client, der das Prop geladen hat und dessen Skripte zulässt (standardmäßig auf dem Client des Spielers, der es gespawnt hat, und den Clients seiner Freunde). Physikabfragen, `Camera.main`, die Blickposition des Spielers, `CVRInput` und `Networking` sind verfügbar. Objekte innerhalb des eigenen Props lassen sich ändern. Bei Eingaben gelten besondere Einschränkungen: Lesezugriffe auf `UnityEngine.Input` liefern ohne Fehlermeldung `0` oder `false`, und das Spiel stellt Skripten keine `OnMouse*`-Ereignisse zu. Für die Zielrichtung eignet sich `Camera.main`, ersatzweise `GetViewPoint()`. Klicks lassen sich über `CVRInput.InteractRight` (linke Maustaste im Desktop-Modus) und `CVRInput.GripRight` (rechte Maustaste) abfragen. Die Eingaben sollten ausschließlich in der Skriptkopie des Spielers verarbeitet werden, der das Prop gespawnt hat.

Die Angaben auf dieser Seite wurden anhand des aktuellen Spiel-Builds (public-scripting vom 31. Dezember 2026, Build 27800895) und des CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) geprüft. Avatarskripten stehen dieselben Aufrufe wie Prop-Skripten zur Verfügung. Da ihnen der aktuelle Spiel-Build jedoch keinen Besitzer zuweist, lösen in Avataren fast alle Unity-Aufrufe eine Ausnahme aus (nur `Debug.Log*`, `Object.ToString` und `Object.GetHashCode` funktionieren). Von den CVR-Aufrufen funktionieren nur die Getter, `Networking` und `WasmUtils.GetOwnerContext` (siehe [Zugriffsrechte von Skripten](/wasm/permissions/)).

## Besitzer eines Props [#who-owns-a-prop]

Mit `WasmUtils.GetOwnerContext()` lässt sich feststellen, auf welchem Client die jeweilige Skriptkopie läuft.

| Kopie | `GetOwnerContext()` | Zulässige Aufrufe |
| --- | --- | --- |
| Client des Spielers, der das Prop gespawnt hat | `CVRScriptOwnerContext.Self` | Alle nachfolgend beschriebenen Aufrufe sowie Aufrufe mit Besitzerbeschränkung wie `Prop.Destroy()`. |
| Alle anderen Clients | `CVRScriptOwnerContext.Other` | Dieselben Lese- und Schreibzugriffe auf die eigene Kopie des Props. Aufrufe mit Besitzerbeschränkung lösen die Ausnahme `requires Self owner context, this script runs as Other` aus. |

Jede Kopie führt `Start`, `Update` und die übrigen Ereignismethoden aus und kann die Objekte innerhalb ihrer eigenen Kopie des Props bewegen, aktivieren oder deaktivieren. Änderungen bleiben auf dem jeweiligen Client, sofern sie weder durch die spieleigene Prop-Synchronisierung noch über `Networking` übertragen werden. Eingaben, Änderungen am gemeinsam genutzten Zustand und maßgebliche Netzwerknachrichten sollten deshalb ausschließlich in der Skriptkopie des Spielers verarbeitet beziehungsweise gesendet werden, der das Prop gespawnt hat. Die übrigen Kopien übernehmen den von dieser Kopie übermittelten Zustand. `Prop.GetCurrentProp().GetSpawner()` gibt den Spieler, der das Prop gespawnt hat, als `Player` zurück. Andere Kopien können den Absender einer Nachricht mit diesem Wert vergleichen.

Der Besitzer wird beim Laden einer Kopie festgelegt und bleibt während ihrer gesamten Laufzeit unverändert. Das ist insbesondere relevant, wenn der Spieler, der das Prop gespawnt hat, die Instanz verlässt.

## Verlassen der Instanz durch den Besitzer [#when-the-spawner-leaves]

Das Spiel entfernt die Props eines Spielers, sobald der Server dies veranlasst. Bleibt ein Prop nach dem Verlassen der Instanz durch den Spieler, der es gespawnt hat, bestehen, laufen die übrigen Kopien weiterhin im Besitzerkontext `Other`. Keine übernimmt die Rolle des Besitzers, Code mit Besitzerbeschränkung wird auf keinem Client mehr ausgeführt und `GetSpawner()` gibt einen Spieler zurück, der beim Vergleich mit `null` als gleich gilt. Die Kopien erhalten weiterhin `OnPlayerLeft` mit diesem Spieler. Bei diesem Ereignis lässt sich das Prop daher anhalten oder es lassen sich Bedienelemente ausblenden, die keine Funktion mehr haben:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Verfügbare APIs in Props [#what-works-in-a-prop]

Lesezugriffe umfassen Getter und schreibgeschützte Methoden. Sie funktionieren für alle Objekte in der Szene mit Ausnahme von Prefab-Assets. Schreibzugriffe über Setter und verändernde Methoden funktionieren nur bei Objekten innerhalb des eigenen Props und lösen bei anderen Objekten eine Ausnahme aus. Ein nur in Welten verfügbarer Aufruf lässt sich in einem Prop kompilieren und laden, bleibt aber ohne Wirkung. Er liefert `0`, `false`, einen leeren Wert oder ein Objekt, das von `null` verschieden ist, aber beim ersten Zugriff einen Fehler verursacht. Der ursprüngliche Aufruf löst dabei weder eine Ausnahme noch einen Logeintrag aus. Die Seiten der [Typreferenz](/wasm/api/types/) kennzeichnen die Verfügbarkeit der einzelnen API-Elemente.

| Typ | In Props verfügbar | Nur in Welten verfügbar (ohne Wirkung in Props) | Nicht verfügbar |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Sämtliche Abfragen: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Bei `IgnoreCollision` müssen beide Collider zum eigenen Prop gehören. Lesezugriffe auf `gravity` und die übrigen Einstellungen | Schreibzugriff auf `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (fehlen im CCK-Modul und führen daher zu Compilerfehlern) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Jeder Zugriff erfordert einen eigenen Spielaufruf | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, sämtliche Getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` und die übrigen Koordinatenumrechnungen. Setter nur bei einer Camera innerhalb des eigenen Props | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, Befehlspuffer | `CVR.CVRCamera` (siehe [CVR-Kameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lesezugriffe auf alle Szenenobjekte (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schreibzugriffe innerhalb des eigenen Props (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktoren | Wert- und Hilfsobjekte: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, außerdem `new PhysicMaterial(...)` und ein Texturkonstruktor, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (`false` für `createUninitialized` übergeben, da das Spiel nicht initialisierte Texturen verweigert) | `new Material(...)`, `new Mesh()`, alle übrigen Überladungen von `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Der Rückgabewert ist zwar von `null` verschieden, verweist aber auf kein echtes Objekt | |
| `UnityEngine.Rigidbody` | Lesezugriffe auf alle Physikkörper in der Szene, einschließlich `velocity`, `drag` und `angularDrag`, die das Spiel auf `linearVelocity`, `linearDamping` und `angularDamping` aus Unity 6 abbildet. Schreibzugriffe und `AddForce` auf Physikkörper innerhalb des eigenen Props | | `linearVelocity`, `linearDamping` und die übrigen Namen aus Unity 6 (fehlen im CCK-Modul und führen daher zu Compilerfehlern) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` auf allen Animatoren in der Szene. `SetFloat`, `SetBool`, `SetTrigger` bei Animatoren innerhalb des eigenen Props | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, sämtliche Getter sowie Setter wie `volume`, `pitch`, `spatialBlend` und `spread` bei Audioquellen innerhalb des eigenen Props | Setzen von `priority` und `spatialize`. Beide Eigenschaften lassen sich lesen | `SetSpatializerFloat` (liefert überall `false`) |
| `UnityEngine.Input` | | Sämtliche API-Elemente. Rückgabewerte sind `0`, `false` oder eine leere Zeichenkette | |
| `CVR.CVRInput` | Sämtliche Lesezugriffe: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Einschränkungen sind unter [CVR Input](/wasm/api/cvr-input/) beschrieben | `Set*`-Methoden ändern nur die eigene Kopie der Eingabewerte | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` und `SetOriginRotation` lösen `NotImplementedException` aus |
| `CVR.AvatarPoint` | Alle zehn Getter (siehe [CVR-API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` nur auf dem Client des Spielers, der das Prop gespawnt hat | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-Ereignisse | `Start`, `Update`, `FixedUpdate`, Trigger- und Kollisionsereignisse, `OnInputReady`, Spieler- und Prop-Ereignisse | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` und die übrigen `OnMouse*`-Ereignisse werden nie zugestellt (siehe [Ereignisse](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Sämtliche API-Elemente (siehe [Weltberechtigungen](world-permissions.md#props-and-avatars)) | |

Auch die Überladungen für Strahlen sind verfügbar. Sowohl `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` als auch die Varianten mit Ursprung und Richtung sind vorhanden. Jede Abfrage, die in Unity `QueryTriggerInteraction` entgegennimmt, akzeptiert den Parameter auch hier und reicht ihn unverändert weiter.

`Player.GetUserId()` ist in der Tabelle nicht aufgeführt, weil der Rückgabewert von der Welt abhängt. Die Methode liefert erst dann die tatsächlichen Benutzer-IDs, wenn der aktuellen Welt der Zugriff gestattet wurde. Andernfalls besteht die zurückgegebene ID ausschließlich aus Nullen.

## Zielrichtung aus der Spielersicht [#aim-from-the-players-view]

`Camera.main` funktioniert in Props und liefert die Hauptkamera des Spiels, also die Perspektive des lokalen Spielers. Das Spiel richtet daran seinen Desktop-Pointer aus. Im Desktop-Modus verläuft der Vorwärtsvektor dieser Kamera durch das Fadenkreuz. Da die Kamera außerhalb des eigenen Props liegt, lassen sich `transform.position` und `transform.forward` lesen, während jeder Schreibzugriff auf die Kamera eine Ausnahme auslöst.

Ersatzweise lässt sich `LocalPlayer.PlayerObject.GetViewPoint()` verwenden. Der Punkt liegt am Kopfknochen des Avatars an dessen Blickposition, sodass sich sein Vorwärtsvektor mit dem Kopfknochen dreht. Ohne humanoiden Avatar liegt die ersatzweise verwendete Blickposition 1,6 m über dem Wurzelobjekt des Spielers und zeigt ohne Neigung in dessen Vorwärtsrichtung. Soll die Zielrichtung dem Fadenkreuz entsprechen, ist `Camera.main` zu verwenden.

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

## Klicks im Desktop- und VR-Modus erfassen [#read-clicks-on-desktop-and-in-vr]

In der Standard-Tastenbelegung des Desktop-Modus ist die linke Maustaste mit Interact und die rechte mit Grab belegt. Beide Eingaben werden an `CVRInput.InteractRight` und `CVRInput.GripRight` sowie an die Bits `CVRButton.InteractRight` und `CVRButton.GripRight` weitergegeben. Im VR-Modus stammen dieselben Werte von Trigger und Grip des rechten Controllers. Jedes Skript, einschließlich Prop-Skripten, erhält einmal pro Eingabeframe aktualisierte `CVRInput`-Werte.

Das Drücken einer Taste lässt sich durch Vergleich des aktuellen mit dem vorherigen Frame erkennen. Im aktuellen CCK-Modul liefern `WasPressedThisFrame` und `WasReleasedThisFrame` bei jeder Änderung den Wert true, sodass sie nicht zwischen Drücken und Loslassen unterscheiden können (siehe [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)):

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` besitzt kein Flag, das signalisiert, ob ein Menü geöffnet ist oder der Spieler gerade Text eingibt. Sollen für ein Menü bestimmte Klicks ignoriert werden, lässt sich im Prop ein `CVRParameterStream` einrichten, der `IsAnyMenuOpen`, `ChatBoxIsTyping` und `GrippedObjectRight` in einen Animator schreibt. Das Skript liest sie mit `Animator.GetFloat`. Derselbe Parameter-Stream kann auch `TriggerRightValue` und `GripRightValue` schreiben, die aus denselben Eingaben wie `CVRInput.InteractRight` und `CVRInput.GripRight` stammen. Das Spiel setzt die Eingabewerte bei geöffnetem Menü nicht zurück, weshalb auch ein Klick auf ein Menü in `CVRInput.InteractRight` ankommt.

`UnityEngine.Input.GetMouseButton` bleibt in einem Prop ohne Wirkung und liefert stets `false`.

## Raycasts aus einem Prop [#raycasting-from-a-prop]

Das folgende Beispiel vereint die bisherigen Ansätze. Nur die Skriptkopie des Spielers, der das Prop gespawnt hat, verarbeitet Eingaben. Die Zielrichtung entspricht der Spielersicht und jeder Treffer wird geprüft, bevor das Skript die Objekthierarchie durchsucht.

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Die vollständige Typbezeichnung `UnityEngine.Object` ist wie im Beispiel erforderlich, da der CCK-Build jedem Skript `using System;` und einige weitere Namensräume hinzufügt. Ein unqualifiziertes `Object` ist dadurch mehrdeutig und führt zu einem Compilerfehler.

Die Prüfung des Geltungsbereichs deckt Sonderfälle ab. Im aktuellen Spiel-Build meldet jedes vorhandene Objekt in der Szene, einschließlich der Spieler und der spieleigenen Objekte, `ExternalContent`. Lesezugriffe auf seinen Transform sind daher zulässig. Ein Prefab-Asset meldet `None` und jeder Lesezugriff darauf löst eine Ausnahme aus. Wird ein Collider nach der Ermittlung des Treffers zerstört, meldet `GetScopeContext` weiterhin seinen bisherigen Geltungsbereich. Der nächste Aufruf auf diesem Collider löst eine Ausnahme aus (im Log erscheint eine `NullReferenceException`). Bei einem zerstörten Objekt ergibt `o == null` den Wert true, weshalb `Readable` dies zuerst prüft. Die Prüfung kostet einen Aufruf und verhindert, dass ein unerwartetes Trefferobjekt die Verarbeitung der Eingabe durch eine Ausnahme unterbricht. Schreibzugriffe setzen weiterhin `Self` voraus. Dieses Bit sollte daher geprüft werden, bevor das getroffene Objekt bewegt, aktiviert oder deaktiviert wird.

Einige Prop-Ersteller berichten von Zugriffsfehlern beim Zugriff auf den Transform eines Spielers oder eines per Raycast getroffenen GameObjects. Im aktuellen Spiel-Build tritt dieser Fehler bei Lesezugriffen nicht auf. Bei einem solchen Fehler sollte daher geprüft werden, ob es sich um einen Schreibzugriff handelte. Wurde das Objekt seit dem Treffer zerstört, entsteht stattdessen eine `NullReferenceException`.

## Zustandssynchronisierung und später beitretende Spieler [#syncing-state-and-late-joiners]

Die spieleigene Prop-Synchronisierung arbeitet unabhängig von den Netzwerknachrichten des Skripts und beansprucht kein Skriptbudget. Bevor die Synchronisierung für skriptgesteuerte Bewegungen eingesetzt wird, sollte ihr Verhalten mit zwei Clients geprüft werden. Müssen andere Spieler die Position des Props sehen, lässt sie sich auch mit `Networking` übertragen.

Weitere vom Skript festgelegte Zustände (etwa eine Auswahl, ein Punktestand oder eine Reihenfolge) bleiben auf einem Client, bis sie mit `Networking.SendMessage` übertragen werden. Jedes gespawnte Prop besitzt ein eigenes Budget mit einer dauerhaften Senderate von 8 KB/s, einem Kurzzeitlimit von 32 KB und einer Warteschlange von 256 KB. Seine Nachrichten erreichen nur die Kopien dieses einen gespawnten Props. Frühere Nachrichten werden nicht erneut zugestellt. Ein Client, der das Prop später lädt, erhält somit keine zuvor gesendeten Daten. Daher sollte die später geladene Kopie in `Start` den aktuellen Zustand beim Spieler anfordern, der das Prop gespawnt hat. Dessen Skriptkopie nimmt die Anfragen entgegen und antwortet dem jeweiligen Absender. Unter [Netzwerk](networking.md#late-joiners) steht ein vollständiges Prop-Beispiel. Der [Würfel](/wasm/examples/prop/dice-roller/) verwendet denselben Ansatz in einem umfangreicheren Skript.

## Warum bleibt ein Aufruf ohne erkennbare Wirkung? [#why-a-call-silently-does-nothing]

Die wahrscheinlichen Ursachen lassen sich der Reihe nach prüfen:

1. Prüfen, ob der Aufruf nur in Welten verfügbar ist und daher im Prop wirkungslos bleibt (`Input`, der Setter von `Physics.gravity`, die Setter von `AudioSource.priority` und `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`) oder vom Spiel überhaupt nicht angeboten wird (`AudioSource.SetSpatializerFloat`).
2. Prüfen, ob das Ereignis überhaupt zugestellt wird (`OnMouse*` wird nie zugestellt).
3. Prüfen, ob der Setter ein Objekt außerhalb des eigenen Props ändern soll. In diesem Fall entsteht eine Ausnahme, die sich in `Player.log` nachlesen lässt.
4. Prüfen, ob die Nachricht aufgrund der Netzwerkgrenzwerte verworfen wurde (`Networking.WillMessageBeDropped` lässt dies im Voraus erkennen).
5. Prüfen, ob der Code in einer Kopie läuft, deren Besitzerprüfung die Ausführung vorzeitig beendet, oder ob der Spieler, der das Prop gespawnt hat, die Instanz verlassen hat und keine Kopie mehr den Besitzerkontext hat.

Ursachen bei der Erstellung des Builds sind unter [Fehlerbehebung](/wasm/troubleshooting/) beschrieben.

## Aufwand pro Frame [#cost-per-frame]

Ein Prop-Skript erhält pro Aufruf 2 bis 50 ms aus einem Zeitvorrat von 500 ms, der mit 50 ms pro Sekunde aufgefüllt wird (siehe [Grenzwerte](/wasm/limits/)). Jeder Zugriff auf ein Unity-API-Element erfordert einen Spielaufruf, auch jeder Getter von `RaycastHit`. Daher sollte beispielsweise `hit.point` einmal in eine lokale Variable eingelesen werden. `Physics.OverlapSphere`, `OverlapBox` und `OverlapCapsule` legen bei jedem Aufruf ein neues Array an und besitzen hier keine NonAlloc-Variante. Wenn möglich, sollten sie in festen Zeitabständen statt in jedem Frame aufgerufen werden. Sind viele Treffer pro Frame erforderlich, funktionieren `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` und `CapsuleCastNonAlloc`.

`Camera.main`, `LocalPlayer.PlayerObject` und die Blickposition sollten zwischengespeichert und alle ein bis zwei Sekunden aktualisiert werden, da sich die Hauptkamera beim Wechsel zwischen Desktop- und VR-Modus ändern kann. Weitere Hinweise stehen unter [Performance](/wasm/performance/).

## Prop-Skripte testen [#testing-a-prop-script]

Im CCK-Testmodus im Editor läuft jedes Skript als Besitzer. `GetOwnerContext()` liefert dort stets `Self`, weshalb der Code für die anderen Kopien nie ausgeführt wird. Diese Teile lassen sich im Spiel mit dem hochgeladenen Prop und einem zweiten Client unter einem anderen Benutzerkonto in derselben Instanz testen. Das zweite Konto muss mit dem ersten befreundet sein oder den Filter Scripts für Props auf Show setzen. Andernfalls lädt der Client eines nicht befreundeten Spielers bei der Standardeinstellung keine Kopie des Prop-Skripts.

1. Das Prop auf dem ersten Client spawnen und prüfen, ob die Kopie auf dem zweiten Client dem Zustand auf dem Client des Spielers folgt, der das Prop gespawnt hat.
2. Das Prop spawnen, bevor der zweite Client der Instanz beitritt, und prüfen, ob die später geladene Kopie den Zustand anfordert und erhält.
3. Falls das Prop das Verlassen der Instanz durch den Spieler berücksichtigt, der es gespawnt hat, mit dessen Client die Instanz verlassen, während das Prop auf dem zweiten Client noch vorhanden ist.

`WasmUtils.GetOwnerContext()` lässt sich in `Start` mit einem Kennzeichen protokollieren, sodass in `Player.log` jedes Clients erkennbar ist, um welche Kopie es sich handelt.

## Verwandte Themen [#related]

[Beispiele im Prop-Kontext](/wasm/examples/prop/) zeigen anhand von Beispielen geeignete und ungeeignete Vorgehensweisen. In der [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) lassen sich alle API-Elemente durchsuchen. [Netzwerk](networking.md) behandelt Nachrichten zwischen den Kopien und [KI-gestützte Skripterstellung](/wasm/ai-assisted-authoring/) enthält eine Einführung für Programmierassistenten.
