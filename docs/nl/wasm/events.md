---
title: Gebeurtenissen
description: "Alle gebeurtenissen voor ChilloutVR WASM-scripts: signaturen, wanneer en waar ze optreden, Unity-gebeurtenissen die nooit optreden en uitvoeringsvolgorde."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Een script ontvangt een gebeurtenis als het een methode met de naam en signatuur van die gebeurtenis bevat, op dezelfde manier waarop Unity `Update` aanroept op een `MonoBehaviour`. Deze pagina beschrijft alle gebeurtenissen die het spel verstuurt, wanneer en waar ze optreden en welke Unity-gebeurtenissen wel compileren maar nooit worden uitgevoerd in ChilloutVR.

## Ontvangst van gebeurtenissen [#how-your-script-receives-events]

Schrijf een instantiemethode met precies de naam en parameters uit de onderstaande tabellen. De methode mag `private` zijn. Gebruik geen `override`, want dan mislukt de compilatie. Een methode met de juiste naam maar andere parametertypen compileert ook, maar de aanroep mislukt tijdens het uitvoeren en levert een foutmelding in het logbestand op. Neem de signaturen daarom exact over.

Methoden voor gebeurtenissen kunnen ook in een basisklasse staan die meerdere scripts delen. Maak ze daar `protected`, omdat de build geen `private` methode van een basisklasse kan aanroepen en daardoor mislukt met de foutmelding `CS0122`.

Gebeurtenissen worden niet via het netwerk gesynchroniseerd. Elke client activeert ze voor de eigen kopie van de content. De tabellen vermelden op welke clients een gebeurtenis optreedt. Tenzij anders aangegeven, treedt elke gebeurtenis op in wereldscripts, propscripts en avatarscripts. Avatarscripts kunnen vanuit deze methoden echter het grootste deel van de API niet aanroepen (zie [Avatarscripts](permissions.md#avatar-scripts)). Het spel slaat gebeurtenissen over waarvoor geen enkel script in de content een methode definieert, met één uitzondering. Zolang er een script in de content is ingeschakeld, roept het spel de module aan voor `Update`, `LateUpdate`, `FixedUpdate` en de drie `Post`-gebeurtenissen, ongeacht of een script ze definieert.

## Levenscyclusgebeurtenissen [#lifecycle-events]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `Awake` | `void Awake()` | Eenmalig, wanneer het object voor het eerst actief wordt. Alle scripts in de content hebben dan al hun waarden uit de Inspector. |
| `OnEnable` | `void OnEnable()` | Telkens wanneer de component op een actief object wordt ingeschakeld. |
| `Start` | `void Start()` | Eenmalig, vóór de eerste `Update` van een ingeschakeld script. |
| `OnDisable` | `void OnDisable()` | Telkens wanneer de component of het bijbehorende object wordt uitgeschakeld, en vóór `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Wanneer het object wordt vernietigd of de content wordt verwijderd. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Eenmalig in het spel bij het laden, direct nadat de waarden uit de Inspector zijn toegepast en vóór `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Tijdens de build in de Unity-editor, vlak voordat de waarden uit de Inspector worden opgeslagen. Nooit in het spel. |

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft de volledige volgorde en wat er gebeurt wanneer content wordt verwijderd. [Serialisatie](serialization.md#running-code-around-serialization) bevat een voorbeeld van de twee serialisatiegebeurtenissen.

## Framegebeurtenissen [#frame-events]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `Update` | `void Update()` | Eenmaal per frame. |
| `LateUpdate` | `void LateUpdate()` | Eenmaal per frame, na de verwerking van de animaties. |
| `FixedUpdate` | `void FixedUpdate()` | Bij elke simulatiestap, nul of meer keer per frame. De duur van een stap hangt af van de ingestelde framerate van de speler of de verversingsfrequentie van de headset. Lees daarom `Time.fixedDeltaTime` uit. |
| `PostUpdate` | `void PostUpdate()` | Nadat het spel en alle andere scripts klaar zijn met `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Na `LateUpdate`, zodra het spel de pose van elke speler voor het huidige frame heeft bepaald. Dit is het moment om de uiteindelijke botposities en kijkpunten uit te lezen. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Na elke simulatiestap, zodra alle aanroepen van `FixedUpdate` zijn afgehandeld. |
| `OnInputReady` | `void OnInputReady()` | Eenmaal per frame, zodra het spel de invoer heeft verzameld. Lees hier `CVRInput` uit. Het spel past invoerwaarden die hier worden overschreven alleen toe vanuit wereldscripts (zie [CVR-invoer](api/cvr-input.md)). |

Framegebeurtenissen bereiken op elke client alle ingeschakelde scripts op actieve objecten.

## Fysicagebeurtenissen [#physics-events]

Unity stuurt deze gebeurtenissen naar scripts op het GameObject met de collider of het GameObject met de `Rigidbody` waartoe de collider behoort. Net als in Unity bereiken ze ook uitgeschakelde scripts.

| Gebeurtenis | Signatuur | Treedt op in de huidige build van het spel |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ja, bij colliders die niet tot een speler of prop behoren. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Ja, bij dezelfde colliders, elke simulatiestap zolang ze zich binnen het triggergebied bevinden. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Ja, bij dezelfde colliders. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Ja, bij colliders die niet tot een speler of prop behoren. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Ja, bij dezelfde colliders. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Ja, bij dezelfde colliders. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` en overeenkomstig voor de overige gebeurtenissen | Nooit. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` en overeenkomstig voor de overige gebeurtenissen | Nooit. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Nooit. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Nooit. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Nooit. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Nooit. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Nooit. |

Wanneer een collider van een speler of een collider binnen een prop tegen de collider van het scriptobject komt, verstuurt het spel de onderstaande [spelergebeurtenissen](#player-events) of [propgebeurtenissen](#prop-events). In dat geval treedt `OnTriggerEnter` of `OnCollisionEnter` niet op.

## Rendergebeurtenissen [#rendering-events]

| Gebeurtenis | Signatuur | Treedt op in de huidige build van het spel |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Ja, op het object met de renderer zodra het zichtbaar wordt voor een camera. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Ja, zodra het object voor geen enkele camera meer zichtbaar is. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Ja, voor elke camera die op het punt staat het object te renderen. |
| `OnRenderObject` | `void OnRenderObject()` | Ja, nadat een camera de scène heeft gerenderd. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` en overeenkomstig voor de overige gebeurtenissen | Nooit. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Nooit. |

Rendergebeurtenissen worden per camera uitgevoerd. Omdat meerdere camera's binnen één frame kunnen renderen (spiegels, de draagbare camera), is het belangrijk om de hoeveelheid werk per aanroep minimaal te houden.

## Gebeurtenissen voor animatie, audio en Transforms [#animation-audio-and-transform-events]

| Gebeurtenis | Signatuur | Treedt op in de huidige build van het spel |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Ja, op het object met de `Animator`. Net als in Unity past de Animator dan zelf geen root motion meer toe. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Nooit. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Nooit. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Nooit. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Nooit. |

## Muisgebeurtenissen [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` en `OnMouseDrag` compileren, maar treden bij geen enkel contenttype op, zowel in desktopmodus als in VR. Gebruik voor het afhandelen van klikken een `Button` in de UI of een CVR Interactable die een scriptmethode aanroept (zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md)), of lees `CVRInput` uit en voer zelf een raycast uit (zie de [handleiding voor propscripts](prop-scripting.md#raycasting-from-a-prop)).

## Spelergebeurtenissen [#player-events]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Op elke client wanneer een speler zich bij de instantie aansluit. Een wereldscript ontvangt deze gebeurtenis ook voor de lokale speler en alle spelers die al in de instantie aanwezig waren, omdat een client de wereld laadt voordat die verbinding maakt met de instantie. Een prop- of avatarscript ontvangt de gebeurtenis alleen voor spelers die zich na het laden van de content aansluiten. Lees de overige spelers uit met `Player.GetAllPlayers()` in `Start` en sla spelers over die al bekend zijn bij het script. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Op elke client wanneer een speler vertrekt, en voor de lokale speler wanneer de eigen client de verbinding met de instantie verbreekt. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Op elke client wanneer een speler respawnt. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Wanneer de collider van een speler het gebied van een trigger op hetzelfde GameObject als het script betreedt, op elke client waarop Unity dit detecteert. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Elke simulatiestap zolang de speler zich binnen het triggergebied bevindt. Het script moet ook `OnTriggerStay(Collider)` definiëren, desnoods als lege methode, anders treedt deze gebeurtenis nooit op. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Wanneer de speler het triggergebied verlaat. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Wanneer de collider van een speler tegen een collider op het GameObject met het script botst. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Zolang het contact aanhoudt. Het script moet ook `OnCollisionStay(Collision)` definiëren. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Wanneer het contact eindigt. |

De eerste drie gebeurtenissen bereiken elk ingeschakeld script dat ze definieert. De trigger- en botsingsgebeurtenissen bereiken alleen het script op het GameObject dat wordt geraakt. Uit de gebeurtenis blijkt niet om welke collider van het object het gaat. Plaats elke zone op een eigen GameObject als dit onderscheid nodig is. Tegen de tijd dat het script de ontvangen `Player` gebruikt, kan de bijbehorende speler al zijn vertrokken. Begin de afhandelingsfunctie daarom met `if (player == null) return;`.

## Propgebeurtenissen [#prop-events]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Op elke client zodra een prop volledig is gespawnd in de instantie. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Op elke client wanneer een prop wordt verwijderd. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Wanneer een collider binnen een prop het gebied van een trigger op het GameObject met het script betreedt. `other` is de collider van de prop. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Zolang de collider zich binnen het triggergebied bevindt. Het script moet ook `OnTriggerStay(Collider)` definiëren. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Wanneer de collider het triggergebied verlaat. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Wanneer een collider binnen een prop tegen een collider op het GameObject met het script botst. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Zolang het contact aanhoudt. Het script moet ook `OnCollisionStay(Collision)` definiëren. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Wanneer het contact eindigt. |

Een voorbeeld van een triggerscript dat spelers, props en alle overige colliders afhandelt, voor een wereld of prop:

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

## Portaalgebeurtenissen [#portal-events]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Op elke client wanneer een portaal in de instantie verschijnt. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Op elke client wanneer een portaal sluit. |

## Instantie-eigenaar en netwerkberichten [#instance-owner-and-network-messages]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Op elke client wanneer de spelserver meldt dat de eigenaar van de instantie is gewijzigd. |

Gebruik `OnInstanceOwnerChange` of `Networking.GetInstanceOwner()` niet om de beslissende client te kiezen. `GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug en de gebeurtenis meldt alleen de wijzigingen die de spelserver doorgeeft. Het is dus mogelijk dat een script nooit te weten komt wie de eigenaar is. [Netwerkcommunicatie](networking.md#authority-patterns) beschrijft een patroon dat wel werkt.

Voor netwerkberichten bestaat geen gebeurtenismethode. Abonneer het script zelf op `Networking.OnReceiveMessage` en hef dat abonnement op wanneer het script wordt verwijderd:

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

De delegate wordt aangeroepen voor elk bericht dat de content ontvangt, ook als het geabonneerde script is uitgeschakeld. [Netwerkcommunicatie](networking.md) behandelt het verzenden van berichten, limieten en spelers die later aansluiten.

## Gebeurtenis voor wereldrechten [#world-permissions-event]

| Gebeurtenis | Signatuur | Moment van activering |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` of `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Voor wereldscripts. Eenmalig wanneer de wereld wordt geladen met de opgeslagen keuzes van de speler en telkens wanneer de speler nieuwe keuzes toepast. In de huidige build van het spel ontvangt de lokale kopie van de avatar de gebeurtenis ook. Props en kopieën van de avatar bij andere spelers ontvangen die nooit (zie [Wereldrechten](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` bereikt alle scripts in de wereld, ongeacht of ze zijn ingeschakeld. De module vangt uitzonderingen uit deze gebeurtenis niet af. Een uitzondering breekt de aanroep af met een `TrapException` in het logbestand. Vang uitzonderingen daarom binnen de gebeurtenismethode zelf af. [Wereldrechten](world-permissions.md) beschrijft het toestemmingsvenster en de bijbehorende velden.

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

## Gebeurtenissen die nooit worden uitgevoerd [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` en `OnApplicationPause(bool)` zijn leeg op `WasmBehaviour`. Het heeft dus geen effect om ze te definiëren. Editorcallbacks zoals `OnValidate`, `Reset` en `OnDrawGizmos` worden uitgevoerd op de component in de Unity-editor, waar het script een gewone component is, maar nooit in het spel.

## Uitvoeringsvolgorde [#execution-order]

`[DefaultExecutionOrder]` compileert, maar heeft geen effect in de huidige CCK. Tijdens de build krijgen alle scripts dezelfde uitvoeringsvolgorde, waardoor de onderlinge volgorde van scripts binnen één gebeurtenis niet vastligt. Dit geldt voor de framegebeurtenissen, de `Post`-gebeurtenissen, `OnInputReady`, `OnInstanceOwnerChange` en de speler-, prop- en portaalgebeurtenissen die alle scripts bereiken. Hetzelfde geldt voor `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` en de trigger- en botsingsgebeurtenissen, die Unity per object aanroept. Ook ten opzichte van de eigen systemen van het spel of andere content hebben scripts geen vaste volgorde. Laat als een script vóór een ander script moet worden uitgevoerd het eerste script het tweede aanroepen, of voer het tweede deel uit in een `Post`-gebeurtenis. Die treedt op nadat alle scripts de bijbehorende fase hebben afgerond. In deze wereld of prop roept het managerscript zelf de bijbehorende scripts aan:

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

Wanneer een script in een van de gedeelde gebeurtenissen een uitzondering veroorzaakt en die niet afvangt, missen de scripts die nog niet aan de beurt waren die gebeurtenis voor het betreffende frame (zie [Uitvoering van scripts](architecture.md#when-your-script-throws)).

## Aanroep van scriptmethoden vanuit Unity-gebeurtenissen [#calling-your-methods-from-unity-events]

In een wereld of prop kan een `Button`, `Toggle` of `Slider` in de UI of een CVR Interactable een scriptmethode aanroepen via een koppeling in de Inspector. De methode moet `public` zijn, het attribuut `[ExternallyVisible]` hebben en geen argument of één argument van het type `int`, `float`, `string`, `bool` of `UnityEngine.Object` accepteren. Animatiegebeurtenissen kunnen de methode niet rechtstreeks aanroepen. [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft de configuratie en wat er te controleren valt als de aanroep geen effect heeft.

## Verwante onderwerpen [#related]

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) plaatst deze gebeurtenissen in de volgorde van laden tot verwijderen. [Toegang tot objecten vanuit scripts](permissions.md) legt uit waarom een aanroep binnen een gebeurtenis tot een uitzondering kan leiden. [Prestaties](performance.md) helpt de uitvoeringskosten van framegebeurtenissen laag te houden.
