---
title: Mga Event
description: "Lahat ng event na matatanggap ng WASM script sa ChilloutVR: signature, kailan at saan nangyayari, Unity event na hindi nangyayari at ayos ng pagpapatakbo."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Tumatanggap ng event ang script kapag may method ito na tumutugma sa pangalan at signature ng event, gaya ng pagtawag ng Unity sa `Update` ng isang `MonoBehaviour`. Nakalista sa pahinang ito ang lahat ng event na ipinapadala ng laro, kung kailan at saan tinatawag ang bawat isa, at ang mga event ng Unity na nako-compile pero hindi tumatakbo sa ChilloutVR.

## Pagtanggap ng mga event sa script [#how-your-script-receives-events]

Sumulat ng instance method na may eksaktong pangalan at mga parameter mula sa mga talahanayan sa ibaba. Puwedeng `private` ang method. Huwag lagyan ng `override` dahil hindi ito mako-compile. Nako-compile rin ang method na tama ang pangalan pero iba ang mga type ng parameter, subalit mabibigo ang tawag sa runtime at may lalabas na error sa log, kaya kopyahin nang eksakto ang mga signature.

Puwedeng nasa base class ang mga method ng event na ginagamit ng ilang script. Gawing `protected` ang mga method doon dahil hindi kayang tawagin ng build ang `private` na method ng base class at mabibigo ito na may error na `CS0122`.

Hindi ipinapasa sa network ang mga event. Tinatawag ng bawat client ang mga ito para sa sariling kopya ng content, at nakasaad sa mga talahanayan kung sa aling mga client tinatawag ang bawat event. Maliban kung may ibang nakasaad, tinatawag ang bawat event sa mga script ng world, prop at avatar, pero hindi matatawagan ng mga script ng avatar ang karamihan sa API mula sa loob ng mga event (tingnan ang [Mga script ng avatar](permissions.md#avatar-scripts)). Nilalaktawan ng laro ang mga event na hindi idineklara ng anumang script sa content, maliban sa isang sitwasyon. Habang may kahit isang naka-enable na script sa content, tumatawag ang laro sa module para sa `Update`, `LateUpdate`, `FixedUpdate` at tatlong `Post` event kahit walang script na nagdeklara sa mga ito.

## Mga event ng lifecycle [#lifecycle-events]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `Awake` | `void Awake()` | Isang beses, kapag unang naging active ang object. Nasa lahat na ng script sa content ang mga value mula sa Inspector. |
| `OnEnable` | `void OnEnable()` | Sa tuwing nae-enable ang component sa isang active na object. |
| `Start` | `void Start()` | Isang beses, bago ang unang `Update` ng naka-enable na script. |
| `OnDisable` | `void OnDisable()` | Sa tuwing nadi-disable ang component o ang object nito, at bago ang `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Kapag na-destroy ang object o naalis ang content. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Sa laro, isang beses sa pag-load, pagkatapos mailapat ang mga value mula sa Inspector at bago ang `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Sa Unity Editor, habang nagbi-build, bago mismo i-save ang mga value mula sa Inspector. Hindi kailanman sa laro. |

Nasa [Lifecycle ng script](runtime-lifecycle.md) ang buong pagkakasunod-sunod at ang nangyayari kapag inaalis ang content. May halimbawa para sa dalawang event ng serialization sa [Serialization](serialization.md#running-code-around-serialization).

## Mga event sa bawat frame [#frame-events]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `Update` | `void Update()` | Isang beses kada frame. |
| `LateUpdate` | `void LateUpdate()` | Isang beses kada frame, pagkatapos ng animation. |
| `FixedUpdate` | `void FixedUpdate()` | Sa bawat physics step, zero o higit pang beses kada frame. Depende sa setting ng frame rate ng manlalaro o sa refresh rate ng headset ang tagal ng step, kaya basahin ang `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Kapag natapos na ng laro at ng lahat ng iba pang script ang `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Pagkatapos ng `LateUpdate`, kapag naitakda na ng laro ang pose ng bawat manlalaro para sa frame. Dito dapat basahin ang huling posisyon ng mga bone at ng view. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Pagkatapos ng bawat physics step, kapag natapos na ang lahat ng tawag sa `FixedUpdate`. |
| `OnInputReady` | `void OnInputReady()` | Isang beses kada frame, kapag nakalap na ng laro ang input. Dito basahin ang `CVRInput`. Inilalapat lamang ang mga override na itinakda rito mula sa mga script ng world (tingnan ang [CVR Input](api/cvr-input.md)). |

Natatanggap ng bawat naka-enable na script sa active na object ang mga event sa bawat frame, sa lahat ng client.

## Mga event ng physics [#physics-events]

Ipinapadala ng Unity ang mga event na ito sa mga script ng GameObject na may collider, o ng GameObject na may `Rigidbody` na kinabibilangan ng collider. Gaya sa Unity, natatanggap din ang mga ito ng mga naka-disable na script.

| Event | Signature | Tinatawag sa kasalukuyang build ng laro |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Oo, para sa mga collider na hindi bahagi ng manlalaro o prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Oo, para sa parehong mga collider, sa bawat physics step habang nasa loob ng trigger. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Oo, para sa parehong mga collider. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Oo, para sa mga collider na hindi bahagi ng manlalaro o prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Oo, para sa parehong mga collider. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Oo, para sa parehong mga collider. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` at ganoon din para sa iba | Hindi kailanman. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` at ganoon din para sa iba | Hindi kailanman. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Hindi kailanman. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Hindi kailanman. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Hindi kailanman. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Hindi kailanman. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Hindi kailanman. |

Kapag dumikit sa collider ng object na may script ang collider ng manlalaro o anumang collider sa loob ng prop, ang ipinapadala ng laro ay ang mga [event ng manlalaro](#player-events) o [event ng prop](#prop-events) sa ibaba. Hindi tinatawag para rito ang `OnTriggerEnter` o `OnCollisionEnter`.

## Mga event ng pag-render [#rendering-events]

| Event | Signature | Tinatawag sa kasalukuyang build ng laro |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Oo, sa object na may renderer, kapag nagsimulang makita ito ng alinmang camera. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Oo, kapag wala nang camera na nakakakita rito. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Oo, para sa bawat camera na magre-render ng object. |
| `OnRenderObject` | `void OnRenderObject()` | Oo, pagkatapos i-render ng isang camera ang scene. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` at ganoon din para sa iba | Hindi kailanman. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Hindi kailanman. |

Tumatakbo nang isang beses kada camera ang mga event ng pag-render, at maaaring mag-render ang ilang camera sa iisang frame (mga salamin, portable na camera), kaya limitahan ang ginagawa ng mga method na ito.

## Mga event ng animation, audio at transform [#animation-audio-and-transform-events]

| Event | Signature | Tinatawag sa kasalukuyang build ng laro |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Oo, sa object na may `Animator`. Gaya sa Unity, tumitigil sa awtomatikong paglalapat ng root motion ang Animator. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Hindi kailanman. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Hindi kailanman. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Hindi kailanman. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Hindi kailanman. |

## Mga event ng mouse [#mouse-events]

Nako-compile ang `OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` at `OnMouseDrag` pero hindi kailanman tinatawag sa anumang uri ng content, sa desktop man o VR. Upang tumugon sa pag-click, gumamit ng `Button` sa UI o CVR Interactable na tumatawag sa method ng script (tingnan ang [Pagtawag sa mga Script mula sa UnityEvent](unity-events-rewiring.md)), o basahin ang `CVRInput` at mag-raycast mula sa script (tingnan ang [Gabay sa pag-script para sa prop](prop-scripting.md#raycasting-from-a-prop)).

## Mga event ng manlalaro [#player-events]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Sa bawat client, kapag may manlalarong sumali sa instance. Natatanggap din ito ng script ng world para sa lokal na manlalaro at sa bawat manlalarong nasa instance na, dahil nilo-load ng client ang world bago kumonekta sa instance. Natatanggap lamang ito ng script ng prop o avatar para sa mga manlalarong sumali pagkatapos mag-load ang content. Kunin ang iba gamit ang `Player.GetAllPlayers()` sa `Start` at laktawan ang mga manlalarong nasa listahan na. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Sa bawat client, kapag may manlalarong umalis, at para sa lokal na manlalaro kapag nadiskonekta ang lokal na client sa instance. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Sa bawat client, kapag nag-respawn ang sinumang manlalaro. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Kapag pumasok ang collider ng manlalaro sa trigger na nasa parehong GameObject ng script, sa bawat client kung saan natukoy ito ng Unity. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Sa bawat physics step habang nasa loob ang manlalaro. Kailangang ideklara rin ng script ang `OnTriggerStay(Collider)`, kahit bakanteng method ito, o hindi kailanman tatawagin ang event na ito. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Kapag lumabas ang manlalaro sa trigger. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Kapag tumama ang collider ng manlalaro sa collider ng GameObject na may script. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Habang magkadikit ang mga collider. Kailangang ideklara rin ng script ang `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Kapag natapos ang pagdikit. |

Natatanggap ng bawat naka-enable na script na nagdeklara sa mga ito ang unang tatlong event. Ang mga event ng trigger at collision ay ipinapadala lamang sa script ng GameObject na nadikitan, at walang impormasyon kung alin sa mga collider nito ang nadikitan. Ilagay ang bawat zone sa sariling GameObject kung kailangang matukoy ang pinagkaiba ng mga ito. Posibleng nakaalis na ang manlalarong tinutukoy ng natanggap na `Player` bago pa ito magamit, kaya simulan ang handler sa `if (player == null) return;`.

## Mga event ng prop [#prop-events]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Sa bawat client, kapag natapos mag-spawn ang anumang prop sa instance. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Sa bawat client, kapag inalis ang anumang prop. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Kapag pumasok ang collider sa loob ng prop sa trigger ng GameObject na may script. Ang `other` ay ang collider ng prop. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Habang nasa loob ito ng trigger. Kailangang ideklara rin ng script ang `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Kapag lumabas ito sa trigger. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Kapag tumama ang collider sa loob ng prop sa collider ng GameObject na may script. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Habang magkadikit ang mga collider. Kailangang ideklara rin ng script ang `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Kapag natapos ang pagdikit. |

Narito ang script ng trigger na tumutugon sa mga manlalaro, prop at iba pang object, na magagamit sa world o prop.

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

## Mga event ng portal [#portal-events]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Sa bawat client, kapag may lumabas na portal sa instance. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Sa bawat client, kapag nagsara ang portal. |

## May-ari ng instance at mga mensahe sa network [#instance-owner-and-network-messages]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Sa bawat client, kapag iniulat ng server ng laro na nagbago ang may-ari ng instance. |

Huwag gamitin ang `OnInstanceOwnerChange` o `Networking.GetInstanceOwner()` sa pagpili ng client na mamamahala. Walang aktuwal na manlalarong ibinabalik ang `GetInstanceOwner()` sa kasalukuyang build ng laro, at mga pagbabagong inanunsiyo lamang ng server ng laro ang iniuulat ng event, kaya posibleng hindi kailanman malaman ng script kung sino ang may-ari. Nasa [Networking](networking.md#authority-patterns) ang pattern na gumagana.

Walang method ng event para sa mga mensahe sa network. Kailangang mag-subscribe ang script sa `Networking.OnReceiveMessage` at mag-unsubscribe kapag inalis ang script.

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

Tinatawag ang delegate para sa bawat mensaheng natatanggap ng content, naka-enable man o hindi ang script na nag-subscribe. Tinatalakay sa [Networking](networking.md) ang pagpapadala, mga limitasyon at mga manlalarong sumali kalaunan.

## Event ng mga pahintulot sa world [#world-permissions-event]

| Event | Signature | Kailan tinatawag |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` o `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Mga script ng world. Isang beses kapag nag-load ang world gamit ang mga opsyong nai-save ng manlalaro, at muli sa tuwing maglalapat ang manlalaro ng mga bagong opsyon. Sa kasalukuyang build ng laro, natatanggap din ito ng sariling kopya ng avatar ng gumagamit nito. Hindi ito kailanman natatanggap ng mga prop at kopya ng avatar sa client ng ibang manlalaro (tingnan ang [Mga pahintulot sa world](world-permissions.md#props-and-avatars)). |

Natatanggap ng bawat script sa world ang `OnWorldPermissionsChanged`, naka-enable man o hindi. Hindi sinasalo ng module ang mga exception na inilalabas sa event na ito. Kapag may exception, natatapos ang tawag na may `TrapException` sa log, kaya saluhin ang mga exception sa loob ng method. Ipinaliliwanag sa [Mga pahintulot sa world](world-permissions.md) ang prompt at mga field nito.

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

## Mga event na hindi kailanman tumatakbo [#events-that-never-run]

Walang ginagawa ang `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` at `OnApplicationPause(bool)` sa `WasmBehaviour`, kaya walang epekto ang pagdeklara sa mga ito. Ang mga callback ng editor gaya ng `OnValidate`, `Reset` at `OnDrawGizmos` ay tumatakbo sa component sa Unity Editor, kung saan karaniwang component ang script, pero hindi kailanman sa laro.

## Pagkakasunod ng pagpapatakbo [#execution-order]

Nako-compile ang `[DefaultExecutionOrder]`, pero wala itong epekto sa kasalukuyang CCK. Pare-pareho ang order na ibinibigay ng build sa bawat script, kaya walang maaasahang pagkakasunod-sunod ng pagpapatakbo ng mga script sa loob ng iisang event. Saklaw nito ang mga event sa bawat frame, mga `Post` event, `OnInputReady`, `OnInstanceOwnerChange` at mga event ng manlalaro, prop at portal na ipinapadala sa lahat ng script, pati ang `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` at mga event ng trigger at collision na tinatawag ng Unity sa bawat object. Wala ring itinatakdang pagkakasunod-sunod ng mga script kaugnay ng sariling mga system ng laro o ibang content. Kapag kailangang mauna ang isang script sa isa pa, ipatawag sa unang script ang pangalawa, o gawin ang pangalawang bahagi sa isang `Post` event, na tumatakbo pagkatapos matapos ng bawat script ang katumbas na phase. Sa world o prop na ito, ang manager mismo ang nagpapatakbo sa mga follower nito.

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

Kapag naglabas ng exception ang isang script sa isa sa mga event na ipinapadala sa lahat at hindi nito sinalo ang exception, hindi matatanggap ng mga script na hindi pa natatawag ang event para sa frame na iyon (tingnan ang [Pagpapatakbo ng mga script](architecture.md#when-your-script-throws)).

## Pagtawag sa mga method mula sa mga event ng Unity [#calling-your-methods-from-unity-events]

Sa world o prop, puwedeng tumawag sa method ng script ang `Button`, `Toggle` o `Slider` sa UI, o isang CVR Interactable, kapag ikinonekta ito sa Inspector. Kailangang `public` ang method, may `[ExternallyVisible]` at walang argument o may iisang argument na `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Hindi ito direktang matatawagan ng mga animation event. Ipinaliliwanag sa [Pagtawag sa mga Script mula sa UnityEvent](unity-events-rewiring.md) ang pag-set up at ang dapat suriin kapag walang nangyayari sa pagtawag.

## Mga kaugnay na pahina [#related]

Nasa [Lifecycle ng script](runtime-lifecycle.md) ang pagkakasunod-sunod ng mga event mula sa pag-load hanggang sa pag-alis. Ipinaliliwanag sa [Mga bagay na maaaring ma-access ng script](permissions.md) kung bakit maaaring maglabas ng exception ang isang tawag sa loob ng event, at nasa [Performance](performance.md) ang mga paraan para hindi maging mabigat ang mga event sa bawat frame.
