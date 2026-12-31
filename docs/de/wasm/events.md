---
title: Ereignisse
description: Alle Ereignisse für WASM-Skripte in ChilloutVR mit Signatur, Auslösezeitpunkt, betroffenen Clients und Inhaltstypen sowie nicht ausgelöste Unity-Ereignisse und die Ausführungsreihenfolge.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

Ein Skript empfängt ein Ereignis über eine Methode mit dem Namen und der Signatur des Ereignisses, so wie Unity `Update` eines `MonoBehaviour` aufruft. Diese Seite führt alle Ereignisse auf, die das Spiel auslöst, und beschreibt, wann und unter welchen Bedingungen sie auftreten. Sie enthält auch die Unity-Ereignisse, deren Methoden sich zwar kompilieren lassen, in ChilloutVR aber nie ausgeführt werden.

## Empfang von Ereignissen im Skript [#how-your-script-receives-events]

Für jedes Ereignis wird eine Instanzmethode mit genau dem Namen und den Parametern aus den folgenden Tabellen definiert. Die Methode darf `private` sein. Mit `override` schlägt die Kompilierung fehl. Eine Methode mit passendem Namen, aber anderen Parametertypen lässt sich zwar kompilieren, ihr Aufruf schlägt jedoch zur Laufzeit fehl und erzeugt einen Fehler im Log. Die Signatur muss daher genau übereinstimmen.

Ereignismethoden lassen sich auch in einer gemeinsamen Basisklasse mehrerer Skripte definieren. Dort müssen sie `protected` sein, da der Build keine `private`-Methode einer Basisklasse aufrufen kann und mit `CS0122` fehlschlägt.

Ereignisse werden nicht über das Netzwerk synchronisiert. Jeder Client löst sie für seine eigene Kopie des Inhalts aus. In den Tabellen ist angegeben, auf welchen Clients das jeweilige Ereignis ausgelöst wird. Soweit nicht anders angegeben, treten alle Ereignisse in Welt-, Prop- und Avatarskripten auf, wobei Avatarskripte innerhalb der Ereignismethoden auf den größten Teil der API keinen Zugriff haben (siehe [Avatarskripte](permissions.md#avatar-scripts)). Das Spiel überspringt Ereignisse, für die kein Skript des Inhalts eine Methode definiert. Eine Ausnahme gilt, solange mindestens ein Skript des Inhalts aktiviert ist: Das Spiel ruft das Modul für `Update`, `LateUpdate`, `FixedUpdate` und die drei `Post`-Ereignisse unabhängig davon auf, ob ein Skript sie definiert.

## Ereignisse im Lebenszyklus [#lifecycle-events]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `Awake` | `void Awake()` | Einmal, wenn das Objekt erstmals aktiv wird. Alle Skripte des Inhalts verfügen bereits über ihre Werte aus dem Inspector. |
| `OnEnable` | `void OnEnable()` | Bei jeder Aktivierung der Komponente auf einem aktiven Objekt. |
| `Start` | `void Start()` | Einmal, vor dem ersten `Update` eines aktivierten Skripts. |
| `OnDisable` | `void OnDisable()` | Bei jeder Deaktivierung der Komponente oder ihres Objekts sowie vor `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Wenn das Objekt zerstört oder der Inhalt entfernt wird. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Im Spiel einmal beim Laden, unmittelbar nach der Übernahme der Werte aus dem Inspector und vor `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Im Unity-Editor beim Build, unmittelbar vor dem Speichern der Inspector-Werte. Nie im Spiel. |

Der [Laufzeitzyklus eines WASM-Skripts](runtime-lifecycle.md) beschreibt die vollständige Reihenfolge und den Ablauf beim Entfernen des Inhalts. Unter [Serialisierung](serialization.md#running-code-around-serialization) steht ein Beispiel für die beiden Serialisierungsereignisse.

## Frame-Ereignisse [#frame-events]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `Update` | `void Update()` | Einmal pro Frame. |
| `LateUpdate` | `void LateUpdate()` | Einmal pro Frame, nach der Animation. |
| `FixedUpdate` | `void FixedUpdate()` | Bei jedem Physikschritt, also null- oder mehrmals pro Frame. Die Schrittweite hängt von der Bildrateneinstellung des Spielers oder der Bildwiederholrate des Headsets ab und lässt sich über `Time.fixedDeltaTime` abfragen. |
| `PostUpdate` | `void PostUpdate()` | Nachdem das Spiel und alle anderen Skripte `Update` abgeschlossen haben. |
| `PostLateUpdate` | `void PostLateUpdate()` | Nach `LateUpdate`, sobald das Spiel die Posen aller Spieler für den Frame berechnet hat. Hier lassen sich die endgültigen Knochen- und Blickpositionen abfragen. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Nach jedem Physikschritt, sobald alle Aufrufe von `FixedUpdate` abgeschlossen sind. |
| `OnInputReady` | `void OnInputReady()` | Einmal pro Frame, sobald das Spiel die Eingaben erfasst hat. Hier lassen sich die Werte über `CVRInput` abfragen. Überschreibungen aus diesem Ereignis übernimmt das Spiel nur aus Weltskripten (siehe [CVR Input](api/cvr-input.md)). |

Frame-Ereignisse erreichen auf jedem Client alle aktivierten Skripte auf aktiven Objekten.

## Physikereignisse [#physics-events]

Unity stellt diese Ereignisse den Skripten auf dem GameObject des Colliders oder auf dem GameObject mit dem zugehörigen `Rigidbody` zu. Wie in Unity erreichen sie auch deaktivierte Skripte.

| Ereignis | Signatur | Wird im aktuellen Spiel-Build ausgelöst |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ja, bei Collidern, die weder zu einem Spieler noch zu einem Prop gehören. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Ja, bei denselben Collidern in jedem Physikschritt während des Aufenthalts im Triggerbereich. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Ja, bei denselben Collidern. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Ja, bei Collidern, die weder zu einem Spieler noch zu einem Prop gehören. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Ja, bei denselben Collidern. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Ja, bei denselben Collidern. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)`, entsprechend für die übrigen | Nie. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)`, entsprechend für die übrigen | Nie. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Nie. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Nie. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Nie. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Nie. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Nie. |

Berührt der Collider eines Spielers oder ein Collider innerhalb eines Props den eigenen Collider, löst das Spiel stattdessen die unten beschriebenen [Spielerereignisse](#player-events) oder [Prop-Ereignisse](#prop-events) aus. `OnTriggerEnter` bzw. `OnCollisionEnter` wird dabei nicht ausgelöst.

## Rendering-Ereignisse [#rendering-events]

| Ereignis | Signatur | Wird im aktuellen Spiel-Build ausgelöst |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Ja, auf dem Objekt mit dem Renderer, sobald es für eine Kamera sichtbar wird. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Ja, sobald das Objekt für keine Kamera mehr sichtbar ist. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Ja, für jede Kamera unmittelbar vor dem Rendern des Objekts. |
| `OnRenderObject` | `void OnRenderObject()` | Ja, nachdem eine Kamera die Szene gerendert hat. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()`, entsprechend für die übrigen | Nie. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Nie. |

Rendering-Ereignisse werden einmal pro Kamera ausgeführt. Da in einem Frame mehrere Kameras rendern können (etwa für Spiegel und die tragbare Kamera), sollte der Aufwand in den Ereignismethoden gering bleiben.

## Animations-, Audio- und Transform-Ereignisse [#animation-audio-and-transform-events]

| Ereignis | Signatur | Wird im aktuellen Spiel-Build ausgelöst |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Ja, auf dem Objekt mit dem `Animator`. Wie in Unity wendet der Animator dann Root Motion nicht mehr selbstständig an. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Nie. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Nie. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Nie. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Nie. |

## Mausereignisse [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` und `OnMouseDrag` lassen sich kompilieren, werden jedoch bei keinem Inhaltstyp jemals ausgelöst, weder im Desktop-Modus noch in VR. Klicks lassen sich über einen UI-`Button` oder ein CVR Interactable erfassen, das eine Skriptmethode aufruft (siehe [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md)). Alternativ lassen sich die Eingaben über `CVRInput` abfragen und eigene Raycasts durchführen (siehe [WASM-Skripte für Props](prop-scripting.md#raycasting-from-a-prop)).

## Spielerereignisse [#player-events]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Auf jedem Client, wenn ein Spieler der Instanz beitritt. Ein Weltskript empfängt das Ereignis auch für den lokalen Spieler und für alle Spieler, die bereits in der Instanz sind, weil der Client die Welt vor dem Verbindungsaufbau zur Instanz lädt. Prop- und Avatarskripte empfangen es nur für Spieler, die nach dem Laden des Inhalts beitreten. Die übrigen Spieler lassen sich mit `Player.GetAllPlayers()` in `Start` abfragen, wobei bereits erfasste Spieler übersprungen werden müssen. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Auf jedem Client, wenn ein Spieler die Instanz verlässt, und für den lokalen Spieler, wenn dessen Client die Verbindung zur Instanz trennt. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Auf jedem Client, wenn ein beliebiger Spieler respawnt. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Wenn der Collider eines Spielers in einen Triggerbereich auf demselben GameObject wie das Skript eintritt, auf jedem Client, auf dem Unity den Eintritt erkennt. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Bei jedem Physikschritt, solange sich der Spieler im Triggerbereich befindet. Das Skript muss zusätzlich `OnTriggerStay(Collider)` definieren, gegebenenfalls als leere Methode. Andernfalls wird das Ereignis nie ausgelöst. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Wenn der Spieler den Triggerbereich verlässt. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Wenn der Collider eines Spielers auf einen Collider am GameObject des Skripts trifft. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Solange der Kontakt besteht. Das Skript muss zusätzlich `OnCollisionStay(Collision)` definieren. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Wenn der Kontakt endet. |

Die ersten drei Ereignisse erreichen alle aktivierten Skripte, die sie definieren. Trigger- und Kollisionsereignisse erreichen nur das Skript auf dem berührten GameObject. Da aus dem Ereignis nicht hervorgeht, welcher Collider des GameObjects beteiligt war, benötigt jeder Triggerbereich ein eigenes GameObject, wenn die Bereiche unterscheidbar sein sollen. Der Spieler, den `Player` repräsentiert, kann zum Zeitpunkt seiner Verwendung bereits die Instanz verlassen haben. Deshalb sollte der Ereignishandler mit `if (player == null) return;` beginnen.

## Prop-Ereignisse [#prop-events]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Auf jedem Client, sobald ein beliebiges Prop vollständig in der Instanz gespawnt ist. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Auf jedem Client, wenn ein beliebiges Prop entfernt wird. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Wenn ein Collider innerhalb eines Props in einen Triggerbereich am GameObject des Skripts eintritt. `other` bezeichnet den Collider des Props. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Solange sich der Collider im Triggerbereich befindet. Das Skript muss zusätzlich `OnTriggerStay(Collider)` definieren. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Wenn der Collider den Triggerbereich verlässt. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Wenn ein Collider innerhalb eines Props auf einen Collider am GameObject des Skripts trifft. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Solange der Kontakt besteht. Das Skript muss zusätzlich `OnCollisionStay(Collision)` definieren. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Wenn der Kontakt endet. |

Das folgende Triggerskript für eine Welt oder ein Prop verarbeitet Spieler, Props und alle übrigen Collider.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Portalereignisse [#portal-events]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Auf jedem Client, wenn ein Portal in der Instanz erscheint. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Auf jedem Client, wenn sich ein Portal schließt. |

## Instanzbesitzer und Netzwerknachrichten [#instance-owner-and-network-messages]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Auf jedem Client, wenn der Spielserver einen Wechsel des Instanzbesitzers meldet. |

`OnInstanceOwnerChange` und `Networking.GetInstanceOwner()` eignen sich nicht zur Bestimmung des zuständigen Clients. `GetInstanceOwner()` gibt im aktuellen Spiel-Build keinen tatsächlichen Spieler zurück, und das Ereignis meldet nur die Wechsel, die der Spielserver bekannt gibt. Ein Skript erfährt daher unter Umständen nie, wer der Instanzbesitzer ist. Unter [Netzwerk](networking.md#authority-patterns) ist ein geeignetes Verfahren beschrieben.

Für Netzwerknachrichten gibt es keine Ereignismethode. Das Skript muss `Networking.OnReceiveMessage` selbst abonnieren und das Abonnement beim Entfernen des Skripts beenden.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Der Delegat wird bei jeder Nachricht aufgerufen, die der Inhalt empfängt, unabhängig davon, ob das abonnierende Skript aktiviert ist. Unter [Netzwerk](networking.md) sind das Senden, die Grenzen und der Umgang mit später beitretenden Spielern beschrieben.

## Ereignis für Weltberechtigungen [#world-permissions-event]

| Ereignis | Signatur | Auslösezeitpunkt |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` oder `void OnWorldPermissionsChanged(WorldPermissions permissions)` | In Weltskripten einmal beim Laden der Welt mit den gespeicherten Einstellungen des Spielers und erneut bei jeder Übernahme neuer Einstellungen. Im aktuellen Spiel-Build empfängt auch die eigene Kopie des Avatars auf dem Client des Trägers das Ereignis. Props und Kopien des Avatars auf anderen Clients empfangen es nie (siehe [Weltberechtigungen](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` erreicht alle Skripte der Welt, auch deaktivierte. Das Modul fängt Ausnahmen innerhalb dieses Ereignisses nicht ab. Eine solche Ausnahme beendet den Aufruf und erzeugt eine `TrapException` im Log. Deshalb müssen Ausnahmen innerhalb der Ereignismethode abgefangen werden. Unter [Weltberechtigungen](world-permissions.md) sind die Abfrage und ihre Felder beschrieben.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Ereignisse, die nie ausgeführt werden [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` und `OnApplicationPause(bool)` sind in `WasmBehaviour` leer definiert, sodass ihre Definition wirkungslos bleibt. Editor-Callbacks wie `OnValidate`, `Reset` und `OnDrawGizmos` werden auf der Komponente im Unity-Editor ausgeführt, wo das Skript eine normale Komponente ist. Im Spiel werden sie nie ausgeführt.

## Ausführungsreihenfolge [#execution-order]

`[DefaultExecutionOrder]` lässt sich kompilieren, hat im aktuellen CCK aber keine Wirkung. Der Build weist allen Skripten denselben Wert für die Ausführungsreihenfolge zu, sodass die Reihenfolge der Skriptaufrufe innerhalb eines Ereignisses nicht verlässlich ist. Das gilt für die Frame-Ereignisse, die `Post`-Ereignisse, `OnInputReady`, `OnInstanceOwnerChange` und die Spieler-, Prop- und Portalereignisse, die alle Skripte erreichen. Es gilt ebenso für `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` sowie die Trigger- und Kollisionsereignisse, die Unity pro Objekt aufruft. Auch gegenüber den spielinternen Systemen und anderen Inhalten ist keine Reihenfolge festgelegt. Muss ein Skript vor einem anderen laufen, kann es das zweite selbst aufrufen. Alternativ lässt sich der zweite Teil in einem `Post`-Ereignis ausführen, das erst beginnt, nachdem alle Skripte die zugehörige Phase abgeschlossen haben. Im folgenden Beispiel für eine Welt oder ein Prop ruft das verwaltende Skript die abhängigen Skripte selbst auf.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Löst ein Skript in einem der gemeinsamen Ereignisse eine Ausnahme aus, ohne sie abzufangen, erhalten die noch nicht ausgeführten Skripte das Ereignis in diesem Frame nicht mehr (siehe [Skriptausführung](architecture.md#when-your-script-throws)).

## Skriptaufrufe über Unity-Ereignisse [#calling-your-methods-from-unity-events]

In einer Welt oder einem Prop lassen sich ein UI-`Button`, `Toggle`, `Slider` oder ein CVR Interactable im Inspector mit einer Skriptmethode verknüpfen. Die Methode muss `public` sein, das Attribut `[ExternallyVisible]` tragen und entweder kein Argument oder ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `UnityEngine.Object` erwarten. Animationsereignisse können diese Methoden nicht direkt aufrufen. Unter [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md) sind die Einrichtung und die Prüfung bei ausbleibender Wirkung des Aufrufs beschrieben.

## Verwandte Themen [#related]

Der [Laufzeitzyklus eines WASM-Skripts](runtime-lifecycle.md) ordnet die Ereignisse vom Laden bis zum Entfernen des Inhalts zeitlich ein. Unter [Zugriffsrechte von Skripten](permissions.md) ist beschrieben, warum ein Aufruf innerhalb eines Ereignisses eine Ausnahme auslösen kann. Die Seite [Performance](performance.md) erläutert, wie sich der Aufwand für Frame-Ereignisse gering halten lässt.
