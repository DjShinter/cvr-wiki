---
title: Händelser
description: Alla händelser som ett WASM-skript i ChilloutVR kan ta emot, med signaturer, tidpunkter, klienter och innehållstyper, samt Unity-händelser som aldrig utlöses och regler för körordningen.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

Ett skript tar emot en händelse om det har en metod med händelsens namn och signatur, på samma sätt som Unity anropar `Update` på en `MonoBehaviour`. Här beskrivs alla händelser som spelet skickar, när och var de utlöses, samt de Unity-händelser som kan kompileras men aldrig körs i ChilloutVR.

## Mottagning av händelser i skript [#how-your-script-receives-events]

Händelsemetoden ska vara en instansmetod med exakt det namn och de parametrar som anges i tabellerna nedan. Metoden kan vara `private`. Modifieraren `override` orsakar kompileringsfel. En metod med rätt namn men andra parametertyper kompileras också, men anropet misslyckas vid körning och ett fel skrivs till loggen. Signaturerna måste därför återges exakt.

Händelsemetoder kan ligga i en basklass som delas av flera skript. Deklarera dem då som `protected`, eftersom bygget inte kan anropa en `private` metod i basklassen och misslyckas med `CS0122`.

Händelser skickas inte över nätverket. Varje klient utlöser dem för sin egen kopia av innehållet. Tabellerna anger vilka klienter som utlöser respektive händelse. Om inget annat anges utlöses varje händelse i världs-, prop- och avatarskript, men avatarskript kan inte anropa större delen av API:et inifrån händelsemetoderna (se [Avatarskript](permissions.md#avatar-scripts)). Spelet hoppar över händelser som inget skript i innehållet definierar, med ett undantag. Så länge något skript i innehållet är aktiverat anropar spelet modulen för `Update`, `LateUpdate`, `FixedUpdate` och de tre `Post`-händelserna, även om inget skript definierar dem.

## Livscykelhändelser [#lifecycle-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `Awake` | `void Awake()` | En gång, när objektet först blir aktivt. Alla skript i innehållet har redan fått sina värden från Inspector. |
| `OnEnable` | `void OnEnable()` | Varje gång komponenten aktiveras på ett aktivt objekt. |
| `Start` | `void Start()` | En gång, före det första anropet till `Update` för ett aktiverat skript. |
| `OnDisable` | `void OnDisable()` | Varje gång komponenten eller dess objekt inaktiveras, samt före `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | När objektet förstörs eller innehållet tas bort. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | I spelet, en gång vid inläsning, direkt efter att värdena från Inspector tillämpats och före `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | I Unity-redigeraren vid bygget, precis innan värdena från Inspector sparas. Aldrig i spelet. |

[Modulens livscykel](runtime-lifecycle.md) visar hela körordningen och vad som händer när innehållet tas bort. I [Serialisering](serialization.md#running-code-around-serialization) finns ett exempel på de två serialiseringshändelserna.

## Bildrutehändelser [#frame-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `Update` | `void Update()` | En gång per bildruta. |
| `LateUpdate` | `void LateUpdate()` | En gång per bildruta, efter uppdateringen av animationerna. |
| `FixedUpdate` | `void FixedUpdate()` | Vid varje fysiksteg, noll eller flera gånger per bildruta. Tidsstegets längd beror på spelarens inställning för bildfrekvens eller headsetets uppdateringsfrekvens, så läs av `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | När spelet och alla andra skript har slutfört `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Efter `LateUpdate`, när spelet har uppdaterat alla spelares poser för bildrutan. Här kan de slutliga positionerna för ben och vypunkter läsas av. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Efter varje fysiksteg, när alla anrop till `FixedUpdate` har körts. |
| `OnInputReady` | `void OnInputReady()` | En gång per bildruta, när spelet har samlat in insignalerna. Här kan `CVRInput` läsas av. Åsidosättningar som anges här tillämpas bara från världsskript (se [CVR:s insignaler](api/cvr-input.md)). |

Bildrutehändelser når varje aktiverat skript på ett aktivt objekt, på varje klient.

## Fysikhändelser [#physics-events]

Unity skickar händelserna till skript på det GameObject som har collidern eller till skript på det GameObject som har den `Rigidbody` som collidern tillhör. Precis som i Unity når händelserna även inaktiverade skript.

| Händelse | Signatur | Utlöses i den aktuella spelbuilden |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ja, för colliders som varken tillhör en spelare eller en prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Ja, för samma colliders, vid varje fysiksteg så länge de befinner sig i utlösarvolymen. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Ja, för samma colliders. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Ja, för colliders som varken tillhör en spelare eller en prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Ja, för samma colliders. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Ja, för samma colliders. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` och motsvarande för de övriga | Aldrig. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` och motsvarande för de övriga | Aldrig. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Aldrig. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Aldrig. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Aldrig. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Aldrig. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Aldrig. |

När en spelares collider eller någon collider i en prop vidrör innehållets collider skickar spelet i stället [spelarhändelserna](#player-events) eller [prophändelserna](#prop-events) nedan. Varken `OnTriggerEnter` eller `OnCollisionEnter` utlöses för den kontakten.

## Renderingshändelser [#rendering-events]

| Händelse | Signatur | Utlöses i den aktuella spelbuilden |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Ja, på objektet med renderaren, när någon kamera börjar se objektet. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Ja, när ingen kamera längre ser objektet. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Ja, för varje kamera som ska rendera objektet. |
| `OnRenderObject` | `void OnRenderObject()` | Ja, efter att en kamera har renderat scenen. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` och motsvarande för de övriga | Aldrig. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Aldrig. |

Renderingshändelser körs en gång per kamera. Eftersom flera kameror kan rendera under samma bildruta (speglar, den portabla kameran) bör händelsemetoderna utföra så lite arbete som möjligt.

## Händelser för animation, ljud och Transform [#animation-audio-and-transform-events]

| Händelse | Signatur | Utlöses i den aktuella spelbuilden |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Ja, på objektet med komponenten `Animator`. Precis som i Unity slutar komponenten då att tillämpa root motion automatiskt. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Aldrig. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Aldrig. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Aldrig. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Aldrig. |

## Mushändelser [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` och `OnMouseDrag` kompileras men utlöses aldrig, oavsett innehållstyp och oavsett om spelet körs i skrivbordsläge eller VR. Klick kan i stället hanteras med en `Button` i gränssnittet eller en CVR Interactable-komponent som anropar en skriptmetod (se [Omkoppling av Unity-händelser](unity-events-rewiring.md)). Skriptet kan även läsa av `CVRInput` och göra ett eget stråltest (se [Guide till propskript](prop-scripting.md#raycasting-from-a-prop)).

## Spelarhändelser [#player-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | På varje klient, när en spelare ansluter till instansen. Ett världsskript får även händelsen för den lokala spelaren och alla spelare som redan fanns i instansen, eftersom klienten läser in världen innan den ansluter till instansen. Ett prop- eller avatarskript får bara händelsen för spelare som ansluter efter att innehållet lästs in. Hämta övriga spelare med `Player.GetAllPlayers()` i `Start` och hoppa över redan registrerade spelare. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | På varje klient, när en spelare lämnar instansen, samt för den lokala spelaren när den egna klienten kopplar från instansen. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | På varje klient, när någon spelare spawnar igen. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | När en spelares collider kommer in i en utlösarvolym på samma GameObject som skriptet, på varje klient där Unity upptäcker det. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Vid varje fysiksteg så länge spelaren befinner sig i volymen. Skriptet måste även definiera `OnTriggerStay(Collider)`, även om metoden är tom, annars utlöses aldrig den här händelsen. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | När spelaren lämnar utlösarvolymen. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | När en spelares collider träffar en collider på skriptets GameObject. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Så länge kontakten varar. Skriptet måste även definiera `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | När kontakten upphör. |

De tre första händelserna når varje aktiverat skript som definierar dem. Utlösar- och kollisionshändelserna når bara skriptet på det GameObject som vidrördes. Eftersom det inte framgår vilken av objektets colliders som berördes behöver varje zon ett eget GameObject om zonerna ska kunna särskiljas. Spelaren som den mottagna referensen `Player` avser kan redan ha lämnat instansen när referensen används. Inled därför händelsehanteraren med `if (player == null) return;`.

## Prophändelser [#prop-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | På varje klient, när någon prop har spawnats färdigt i instansen. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | På varje klient, när någon prop tas bort. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | När en collider i en prop kommer in i en utlösarvolym på skriptets GameObject. `other` är propens collider. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Så länge collidern befinner sig i volymen. Skriptet måste även definiera `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | När collidern lämnar volymen. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | När en collider i en prop träffar en collider på skriptets GameObject. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Så länge kontakten varar. Skriptet måste även definiera `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | När kontakten upphör. |

Följande skript hanterar utlösarhändelser för spelare, props och alla övriga colliders i en värld eller prop.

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

## Portalhändelser [#portal-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | På varje klient, när en portal dyker upp i instansen. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | På varje klient, när en portal stängs. |

## Instansägare och nätverksmeddelanden [#instance-owner-and-network-messages]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | På varje klient, när spelservern meddelar att instansen har bytt ägare. |

Undvik att använda `OnInstanceOwnerChange` eller `Networking.GetInstanceOwner()` för att välja vilken klient som ska ha skrivrätt. I den aktuella spelbuilden returnerar `GetInstanceOwner()` ingen faktisk spelare, och händelsen rapporterar bara de ägarbyten som spelservern meddelar. Ett skript kan därför förbli ovetande om vem som äger instansen. I [Nätverk](networking.md#authority-patterns) visas ett fungerande mönster för detta.

Det finns ingen händelsemetod för nätverksmeddelanden. Skriptet måste prenumerera på `Networking.OnReceiveMessage` och avsluta prenumerationen när det tas bort.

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

Delegaten anropas för varje meddelande som innehållet tar emot, även om det prenumererande skriptet är inaktiverat. [Nätverk](networking.md) beskriver sändning, begränsningar och spelare som ansluter senare.

## Händelse för världsbehörigheter [#world-permissions-event]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` eller `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Världsskript. En gång när världen läses in med spelarens sparade val och sedan varje gång spelaren tillämpar nya val. I den aktuella spelbuilden får även en spelares egen kopia av avataren händelsen. Props och andra spelares kopior av avataren får den aldrig (se [Världsbehörigheter](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` når alla skript i världen, även inaktiverade skript. Modulen fångar inte undantag som kastas i händelsen. Ett undantag avbryter anropet och ger ett `TrapException` i loggen, så undantag behöver fångas i själva händelsemetoden. [Världsbehörigheter](world-permissions.md) beskriver dialogrutan och dess fält.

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

## Händelser som aldrig körs [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` och `OnApplicationPause(bool)` är tomma i `WasmBehaviour`, så det har ingen effekt att definiera dem. Återanrop för redigeraren, som `OnValidate`, `Reset` och `OnDrawGizmos`, körs på komponenten i Unity-redigeraren, där skriptet är en vanlig komponent, men aldrig i spelet.

## Körordning [#execution-order]

`[DefaultExecutionOrder]` kompileras men har ingen effekt i det aktuella CCK-paketet. Vid bygget tilldelas alla skript samma ordning, så körordningen mellan skripten inom en händelse är inte garanterad. Det gäller bildrutehändelserna, `Post`-händelserna, `OnInputReady`, `OnInstanceOwnerChange` och de spelar-, prop- och portalhändelser som skickas till alla skript. Det gäller även `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` samt utlösar- och kollisionshändelserna, som Unity anropar separat för varje objekt. Det finns heller ingen garanterad körordning i förhållande till spelets egna system eller annat innehåll. När ett skript måste köras före ett annat kan det första anropa det andra, eller så kan den andra delen köras i en `Post`-händelse, efter att alla skript slutfört motsvarande fas. Följande styrskript anropar själv de underordnade skripten i en värld eller prop.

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

Om ett skript kastar ett undantag i en av de gemensamma händelserna och inte fångar det, går de skript som ännu inte körts miste om händelsen för den bildrutan (se [Skriptens körning](architecture.md#when-your-script-throws)).

## Anrop av skriptmetoder från Unity-händelser [#calling-your-methods-from-unity-events]

I en värld eller prop kan en `Button`, `Toggle` eller `Slider` i gränssnittet eller en CVR Interactable-komponent anropa en skriptmetod genom en koppling i Inspector. Metoden måste vara `public`, ha attributet `[ExternallyVisible]` och ta antingen inget argument eller ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animationshändelser kan inte anropa metoden direkt. [Omkoppling av Unity-händelser](unity-events-rewiring.md) beskriver hur kopplingen görs och vad som behöver kontrolleras om anropet inte får någon effekt.

## Vidare läsning [#related]

[Modulens livscykel](runtime-lifecycle.md) visar händelsernas ordning från inläsning till borttagning. [Skriptets åtkomst](permissions.md) förklarar varför anrop inifrån en händelse kan kasta undantag, och [Prestanda](performance.md) beskriver hur belastningen från bildrutehändelser kan hållas nere.
