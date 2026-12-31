---
title: Mga object na maaaring gamitin ng script
description: "Mga object na mababasa at mababago ng WASM script sa ChilloutVR sa world, prop at avatar, tawag para lang sa may-ari at exception sa tinanggihang tawag."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Puwedeng basahin ng script ang karamihan sa mga bagay na makukuhanan nito ng reference, pero mga object lamang sa sarili nitong content ang maaari nitong baguhin. May isang tawag, ang `Prop.Destroy()`, na gumagana lamang sa client na may-ari ng content. Ipinapaliwanag dito kung ano ang itinuturing na sariling content sa mga world, prop at avatar, kung ano ang mangyayari kapag tinanggihan ang isang tawag, at kung paano sumulat ng code na sumusunod sa mga patakaran.

Hiwalay ang mga patakarang ito sa [Mga pahintulot sa world](world-permissions.md), ang prompt kung saan pumapayag ang manlalaro na gumamit ang world ng storage ng file, ng user ID ng manlalaro o ng mga web request.

## Mga patakaran sa access [#the-rules-at-a-glance]

| | Script ng world | Script ng prop | Script ng avatar (kasalukuyang build ng laro) |
| --- | --- | --- | --- |
| Magagamit na API | Lahat | Walang paggawa ng object, mga global na setting, input o mga serbisyo ng world (tingnan ang [Mga tawag na para lamang sa mga script ng world](architecture.md#what-only-world-scripts-can-call)) | Katulad ng sa prop |
| Mga object na maaaring baguhin | Lahat ng nasa scene ng world | Sariling mga object ng prop | Wala |
| Mga object na maaaring basahin | Anumang maaabot nito, maliban sa mga prefab asset | Katulad ng sa world | Sa pamamagitan lamang ng mga getter ng CVR na walang pagsusuri ng access |
| `Prop.Destroy()`, ang tanging tawag na para lamang sa may-ari | Pinapayagan sa bawat client | Sa client lamang ng nag-spawn | Hindi kailanman |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` para sa nag-spawn, `Other` sa ibang client | `None` |

## Saklaw ng sariling content [#what-counts-as-your-own-content]

Para sa script ng world, kabilang sa sariling content nito ang bawat object sa scene ng world. Hindi bahagi ng scene ng world ang mga manlalaro, ang kanilang mga avatar, mga prop, portal at mga object na idinaragdag ng laro para sa mga menu at system nito, kahit nasa loob ng world ang mga iyon. Kaya nababasa ang mga ito ng script ng world, pero hindi nito maaaring baguhin ang mga iyon.

Para sa script ng prop, kabilang sa sariling content nito ang object na may CVR Spawnable at ang lahat ng nasa ilalim nito sa hierarchy. Hindi kasama rito ang world, ibang prop, mga manlalaro at mga avatar.

Itinuturing na sariling content ang mga asset na inilalagay sa mga field sa Inspector, gaya ng mga material, mesh, texture at audio clip. Walang kinikilalang saklaw ang isang prefab asset mula sa project. Pumapalya ang bawat tawag dito na may pagsusuri ng access, kaya hindi ito maaaring basahin o gamitin sa `Instantiate`. Ilagay sa scene o prop ang object na kokopyahin (puwedeng manatili itong inactive) at gamitin ang reference doon. Ang mga kopyang ginawa gamit ang `Instantiate` ay kabilang sa parehong content ng orihinal.

Sa unang pagkuha ng script ng reference sa isang object, tinutukoy ng laro kung kabilang ito sa sariling content ng script. Hindi na nagbabago ang sagot kahit ilipat ang object sa ibang parent. Ibinabalik ng `WasmUtils.GetScopeContext(obj)` ang sagot: `CVRScriptScopeContext.Self` para sa sariling mga object, `ExternalContent` para sa iba pang maaabot na object, at `None` para sa mga prefab asset.

## Pagbasa at pagbabago ng mga object [#reading-and-changing]

Karamihan sa mga getter sa mga object ng Unity, gaya ng `transform.position`, `renderer.enabled` o `light.color`, ay gumagana sa sariling mga object ng script at sa lahat ng iba pang object na maaabot nito. Ang mga setter at method na may binabago, gaya ng pagtatakda ng `transform.position`, `SetActive`, `Destroy` o `AudioSource.Play`, ay gumagana lamang sa sariling mga object. May ilang member na may ibang patakaran, na nakasaad sa kani-kanilang pahina sa [Reperensiya ng mga type](/wasm/api/types/).

Walang anumang pagsusuri ng access sa karamihan sa mga getter ng CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, at mga getter ng `LocalPlayer.CharacterController`) at sa mga tawag sa `Networking`. May ilang tawag sa CVR na tumatanggap ng anumang target kahit sino ang may-ari nito. Gumagana ang `LocalPlayer.Respawn()`, mga tawag sa `LocalPlayer.CharacterController` para sa paggalaw, `Portal.SetPosition` at `SetRotation`, at mga tawag sa `Avatar` at `Prop` para sa collision layer, mula sa mga script ng world at prop sa bawat client. Tumatakbo ang script ng prop sa bawat client kung saan naka-load ang prop at pinapayagang tumakbo ang mga script nito (bilang default, sa client ng nag-spawn at ng mga kaibigan niya). Kung walang pagsusuri bago tawagin ang `LocalPlayer.CharacterController.MoveTo(...)` sa prop, gagalaw ang lokal na manlalaro sa bawat isa sa mga client na iyon. Isagawa lamang ang mga ganitong tawag sa client na dapat kumilos, halimbawa mula sa pagpindot ng button, na tumatakbo lamang para sa manlalarong pumindot, o matapos suriin ang `WasmUtils.GetOwnerContext()`.

## Mga tinanggihang tawag [#when-a-call-is-refused]

Naglalabas ng exception ang isang tinanggihang tawag. Itinatala muna ito ng laro sa log.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Pagkatapos ay naglalabas ng exception sa script. Sa kasalukuyang build ng laro, ang exception ay `WasmScripting.WasmRemoteException` (hindi `WasmAccessDeniedException`), kaya saluhin ang `Exception` at basahin ang mensahe nito. Nakasaad sa mensahe ang tawag at ang patakarang humadlang dito.

| Mensahe | Kahulugan |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Tinangkang baguhin ng script ang object na nasa labas ng sariling content nito. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Prefab asset ang object, na walang maaaring gumamit. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Gumagana lamang ang tawag sa client ng may-ari, sa kasong ito ang nag-spawn ng prop. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Dumaan sa pagsusuri ng access ang script ng avatar (tingnan sa ibaba). |

Ang unang salita ng bawat mensahe ay ang pangalan ng tinawag na member sa laro, na may numero sa dulo upang makilala ang iba't ibang overload. Ang `Transform_set_position_1` ay ang setter ng `transform.position`, ang `Transform_get_position_1` ang getter nito, at ang `Prop_fn_Destroy_1` ay `Prop.Destroy()`.

Kung hindi sinalo ang exception, nilalaktawan ang natitirang code ng event na iyon at muling itinatala ng module ang exception sa log bilang error (tingnan ang [Pagpapatakbo ng mga script](architecture.md#when-your-script-throws)). Walang makikita ang mga manlalaro.

Iba ang mangyayari sa tawag na hindi available sa uri ng content, gaya ng `FileStorage.WriteFile` o pagtatakda ng `RenderSettings.fog` sa prop. Walang exception, walang log at walang epekto, at kung may ibinabalik na value ang tawag, default na value ang ibinabalik nito. Suriin ang uri ng content bago isagawa ang ganitong mga tawag sa halip na suriin ang resulta pagkatapos.

## Mga script ng avatar [#avatar-scripts]

Sa kasalukuyang build ng laro, tumatakbo ang script ng avatar nang walang may-ari sa bawat client, kabilang ang client ng gumagamit ng avatar. Hindi pumapasa sa anumang pagsusuri ng access ang ganoong script, kaya naglalabas ng exception ang bawat member na may ganitong pagsusuri. Halos lahat ng member ng Unity ay kasama rito, maging ang mga getter gaya ng `transform.position` at `Time.deltaTime`, pati ang `Player.GetUsername()`. Naglalabas ng `... requires Any owner context, this script runs as None.` ang mga pumapalyang getter, at ng `... requires Self scope, the target object is ExternalContent.` ang pagtatangkang baguhin ang sariling mga object ng avatar, dahil hindi rin itinuturing na sariling content nito ang mga object ng avatar. Hindi ganito ang pag-andar sa test mode ng CCK sa editor, kaya puwedeng pumalya sa laro ang script ng avatar kahit gumagana ito roon.

Gumagana pa rin ang `Debug.Log` at mga kaugnay nitong method, `Object.ToString` at `Object.GetHashCode`, mga getter ng CVR na walang pagsusuri (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, mga getter ng `Avatar`, `AvatarPoint`, `Prop` at `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, mga tawag sa `Networking` at pagkalkula sa purong C# gamit ang `Vector3`, `Quaternion` at `Mathf`. Para sa anumang makikita ng manlalaro o gumagamit ng networking, ilagay ang logic sa prop na isi-spawn o ikakabit ng gumagamit ng avatar (tingnan ang [Avatar: Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/)).

Mga gumaganang tawag lamang ang ginagamit ng sumusunod na script ng avatar.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Mga halimbawa [#worked-examples]

### Paggalaw ng sariling mga bahagi ng prop [#a-prop-moving-its-own-parts]

Puwedeng igalaw ng prop ang mga child nito at basahin ang iba pang object. Sinusuri ng script ng prop na ito kung sariling object nito ang target bago baguhin ang value, at sinasalo pa rin ang exception sakaling mali ang resulta ng pagsusuri.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Mga tawag na para lamang sa may-ari [#owner-only-calls]

Ang `Prop.Destroy()` ang tanging tawag na para lamang sa may-ari. Ang kopya lamang ng script ng prop sa client ng nag-spawn, o isang script ng world, ang maaaring tumawag dito. Sa client ng nag-spawn, binubura nito ang prop para sa lahat. Sa ibang client, halimbawa sa script ng world na tumutugon sa pagpindot ng button ng isang manlalaro, itinatago lamang nito ang prop sa client na iyon. Suriin muna ang may-ari upang walang exception sa ibang client.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Pagbasa ng data ng mga manlalaro at paggalaw ng sariling mga object ng world [#a-world-reading-players-and-moving-its-own-objects]

Puwedeng basahin ng script ng world ang bawat manlalaro, pero mga object lamang ng world ang maaari nitong igalaw. Itinuturo ng sumusunod na script ang isang arrow sa manlalarong nakatayo sa pinakamataas na posisyon.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Mga karaniwang problema at solusyon [#rules-of-thumb]

| Sintomas | Sanhi at solusyon |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Binago ng script ang isang object sa labas ng sarili nitong content. Gumamit ng reference sa child ng sariling world o prop, o makipag-ugnayan sa may-ari nito sa network. |
| `the target object is None` | Tumutukoy sa prefab asset ang reference. Gumamit ng reference sa object sa scene o prop. |
| `requires Self owner context, this script runs as Other` | Gumagana lamang ang tawag sa client ng nag-spawn. Suriin muna ang `WasmUtils.GetOwnerContext()` o magpadala ng mensahe sa nag-spawn. |
| `this script runs as None` | Dumaan sa pagsusuri ng access ang script ng avatar. Gamitin lamang ang mga tawag na nakalista sa [Mga script ng avatar](#avatar-scripts), o ilipat ang logic sa prop. |
| Walang exception at walang nangyayari | Para lamang sa world ang tawag at nasa prop o avatar ang script. Gamitin ang `#if CVR_SCRIPTING_CONTEXT_WORLD` (tingnan ang [Paggawa ng WASM script](authoring.md#compile-defines)). |
| Gumagana sa editor pero hindi sa laro | Sa test mode ng editor, tumatakbo ang bawat script bilang may-ari at may ganap na access. Magsubok sa laro. Subukan ang code na para lamang sa may-ari gamit ang naka-upload na build at pangalawang client, dahil sa sariling client lamang umiiral ang content ng Build & Test. |

## Mga kaugnay na pahina [#related]

Ipinapaliwanag sa [Pagpapatakbo ng mga script](architecture.md) ang mga uri ng content at mga reference sa object, sa [Mga pahintulot sa world](world-permissions.md) ang mga kakayahang pinapayagan ng manlalaro, at sa [API ng CVR](api/cvr-bindings.md) ang mga patakaran para sa bawat tawag sa CVR.
