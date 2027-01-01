---
title: "Gabay sa pag-script para sa mga prop"
description: "Gamit ng WASM prop script sa ChilloutVR, may-ari ng prop, epekto ng pag-alis ng nag-spawn, at mga snippet sa pagpuntirya, click, raycast at pag-sync."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

Tumatakbo ang script ng prop sa bawat client kung saan naka-load ang prop at pinapayagang tumakbo ang mga script nito (bilang default, sa nag-spawn at sa mga kaibigan niya). May magagamit itong mga physics query, `Camera.main`, viewpoint ng manlalaro, `CVRInput` at `Networking`, at maaari nitong baguhin ang mga object sa sarili nitong prop. Madalas pagmulan ng problema ang input. Sa pagbasa sa `UnityEngine.Input`, `0` o `false` ang ibinabalik nang walang error, at hindi kailanman nagpapadala ang laro ng mga `OnMouse*` event sa mga script. Ang gumaganang paraan ay ang pagpuntirya mula sa `Camera.main` na may `GetViewPoint()` bilang fallback, pagbasa ng mga click mula sa `CVRInput.InteractRight` (kaliwang button ng mouse sa desktop) at `CVRInput.GripRight` (kanang button ng mouse), at pagproseso ng input sa kopya lamang ng nag-spawn.

Sinuri ang lahat ng nasa pahinang ito sa kasalukuyang build ng laro (public-scripting 2027-01-01, build 27823568) at CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86). Pareho ang set ng mga tawag na magagamit sa mga script ng avatar at prop, pero walang itinatakdang may-ari para sa mga script ng avatar ang kasalukuyang build ng laro. Kaya halos lahat ng tawag sa Unity mula sa avatar ay naglalabas ng exception (`Debug.Log*`, `Object.ToString` at `Object.GetHashCode` lamang ang gumagana), at mga getter lamang ng CVR, `Networking` at `WasmUtils.GetOwnerContext` ang tumatakbo (tingnan ang [Mga object na maaaring gamitin ng script](/wasm/permissions/)).

## May-ari ng prop [#who-owns-a-prop]

Tinutukoy ng `WasmUtils.GetOwnerContext()` kung saang client tumatakbo ang bawat kopya.

| Kopya | `GetOwnerContext()` | Mga pinapayagang gawin |
| --- | --- | --- |
| Client ng nag-spawn | `CVRScriptOwnerContext.Self` | Lahat ng nasa ibaba, pati ang mga tawag na para lamang sa may-ari, gaya ng `Prop.Destroy()`. |
| Bawat ibang client | `CVRScriptOwnerContext.Other` | Parehong mga operasyon sa pagbasa at pagbabago sa sarili nitong kopya ng prop. Naglalabas ng `requires Self owner context, this script runs as Other` ang mga tawag na para lamang sa may-ari. |

Pinapatakbo ng bawat kopya ang `Start`, `Update` at iba pang event, at puwedeng igalaw o i-toggle ng bawat isa ang mga object sa sarili nitong kopya ng prop. Sa client lamang na iyon mananatili ang mga pagbabago maliban kung naipapasa ang mga iyon sa sariling sistema ng pag-sync ng prop ng laro o ipinadala gamit ang `Networking`. Kaya basahin ang input, baguhin ang shared na state at magpadala ng mga mensaheng nagsasaad ng opisyal na state sa kopya lamang ng nag-spawn, at hayaang sundin ng ibang kopya ang ipinapadala nito. Ibinabalik ng `Prop.GetCurrentProp().GetSpawner()` ang nag-spawn bilang isang `Player`, na siyang pinaghahambingan ng ibang kopya sa nagpadala ng mensahe.

Itinatakda ang may-ari kapag nag-load ang isang kopya at hindi na ito nagbabago habang tumatakbo ang kopya. Mahalaga ito kapag umalis ang nag-spawn.

## Pag-alis ng nag-spawn [#when-the-spawner-leaves]

Inaalis ng laro ang mga prop ng manlalaro kapag iniutos ito ng server. Kung nananatili ang prop matapos umalis ang nag-spawn nito, patuloy na tumatakbo ang mga natitirang kopya bilang `Other`. Walang kopyang nagiging may-ari, hindi na tumatakbo sa anumang client ang code na nangangailangan ng may-ari, at ang `GetSpawner()` ay nagbabalik ng manlalarong katumbas ng `null` sa paghahambing. Natatanggap pa rin ng mga kopya ang `OnPlayerLeft` na may reference sa nag-spawn, kaya rito maaaring patigilin ang prop o itago ang mga kontrol na wala nang epekto.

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

## Mga gumagana sa prop [#what-works-in-a-prop]

Ang mga getter at read-only na method ang ginagamit sa pagbasa. Gumagana ang mga ito sa anumang object sa scene maliban sa mga prefab asset. Ang mga setter at method na may binabago naman ay gumagana lamang sa mga object sa loob ng sariling prop, at naglalabas ng exception sa ibang object. Nako-compile at nalo-load sa prop ang isang tawag na para lamang sa world, pero wala itong epekto. Nagbabalik ito ng `0`, `false`, walang-lamang value, o object na hindi `null` pero pumapalya sa unang paggamit, nang walang exception o linya sa log. Para sa bawat member na may sariling badge, tingnan ang mga pahina ng bawat type sa [Reperensiya ng mga type](/wasm/api/types/).

| Uri | Gumagana sa prop | Para lamang sa world (walang epekto sa prop) | Hindi available |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Lahat ng query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Kailangang nasa sariling prop ang parehong collider para sa `IgnoreCollision`. Pagbasa ng `gravity` at iba pang setting | Pagtatakda ng `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (wala sa module ng CCK, kaya hindi nako-compile ang build) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Bawat isa ay hiwalay na tawag sa laro | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, lahat ng getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` at iba pang conversion. Mga setter sa camera lamang na nasa loob ng sariling prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, mga command buffer | `CVR.CVRCamera` (tingnan ang [Mga camera ng CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Pagbasa sa anumang object sa scene (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Pagbabago sa loob ng sariling prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Mga constructor | Mga value at helper object: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, pati ang `new PhysicMaterial(...)` at isang constructor ng texture, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (ipasa ang `false` para sa `createUninitialized`, dahil hindi pinapayagan ng laro ang mga texture na hindi na-initialize) | `new Material(...)`, `new Mesh()`, lahat ng iba pang `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Nagbabalik ang mga ito ng object na hindi `null` pero hindi rin tunay na object | |
| `UnityEngine.Rigidbody` | Pagbasa sa anumang body sa scene, kabilang ang `velocity`, `drag` at `angularDrag`, na itinutugma ng laro sa `linearVelocity`, `linearDamping` at `angularDamping` ng Unity 6. Pagbabago at `AddForce` sa mga body na nasa loob ng sariling prop | | `linearVelocity`, `linearDamping` at iba pang pangalan sa Unity 6 (wala sa module ng CCK, kaya hindi nako-compile ang build) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sa anumang animator sa scene. `SetFloat`, `SetBool`, `SetTrigger` sa mga animator na nasa loob ng sariling prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, lahat ng getter, at mga setter gaya ng `volume`, `pitch`, `spatialBlend` at `spread` sa mga source na nasa loob ng sariling prop | Pagtatakda ng `priority` at `spatialize`. Gumagana ang pagbasa sa dalawa | `SetSpatializerFloat` (nagbabalik ng `false` sa lahat ng uri ng content) |
| `UnityEngine.Input` | | Lahat ng member. Nagbabalik ng `0`, `false` o walang-lamang string | |
| `CVR.CVRInput` | Lahat ng pagbasa: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Tingnan ang mga limitasyon sa [CVR Input](/wasm/api/cvr-input/) | Sariling kopya lamang ang binabago ng mga `Set*` method | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Ang `SetOriginPosition` at `SetOriginRotation` ay naglalabas ng `NotImplementedException` |
| `CVR.AvatarPoint` | Lahat ng sampung getter (tingnan ang [API ng CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. Ang `Destroy` ay sa client lamang ng nag-spawn | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Mga event ng Unity | `Start`, `Update`, `FixedUpdate`, mga trigger, collision, `OnInputReady`, at mga event ng manlalaro at prop | | Hindi kailanman ipinapadala ang `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` at iba pang `OnMouse*` event (tingnan ang [Mga Event](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Lahat ng member (tingnan ang [Mga pahintulot sa world](world-permissions.md#props-and-avatars)) | |

Gumagana rin ang mga overload na tumatanggap ng ray. Parehong available ang `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` at ang mga anyong tumatanggap ng origin at direksiyon. Tinatanggap din dito ng bawat query na gumagamit ng `QueryTriggerInteraction` sa Unity ang argument na iyon at ipinapasa ito nang walang pagbabago.

Wala sa talahanayan ang `Player.GetUserId()` dahil nakadepende sa world ang sagot nito. Nagbabalik lamang ito ng tunay na mga user ID kapag pinayagan nang gamitin ang mga iyon sa kasalukuyang world, at ID na puro zero sa ibang pagkakataon.

## Pagpuntirya mula sa view ng manlalaro [#aim-from-the-players-view]

Gumagana sa mga prop ang `Camera.main` at ibinabalik nito ang pangunahing camera ng laro, na siyang view ng lokal na manlalaro. Ginagamit ito ng laro sa pagpuntirya ng sariling desktop pointer, at sa desktop ay dumadaan sa crosshair ang forward vector nito. Nasa labas ng sariling prop ang camera, kaya maaaring basahin ang `transform.position` at `transform.forward`, pero ang pagtatakda ng anumang value rito ay naglalabas ng exception.

Ang fallback ay `LocalPlayer.PlayerObject.GetViewPoint()`, isang point sa bone ng ulo ng avatar na nasa posisyon ng view ng avatar, kaya umiikot ang forward vector nito kasabay ng bone ng ulo. Kung walang humanoid na avatar, ang fallback na viewpoint ay nasa 1.6 m sa itaas ng root ng manlalaro, nakaharap sa forward ng root nang walang pitch. Kapag kailangang tumapat ang puntirya sa crosshair, gamitin ang `Camera.main`.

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

## Pagbasa ng mga click sa desktop at VR [#read-clicks-on-desktop-and-in-vr]

Sa desktop, nakatalaga sa Interact ang kaliwang button ng mouse at sa Grab ang kanang button sa mga default na binding ng laro. Mula sa mga input na iyon nakukuha ang `CVRInput.InteractRight` at `CVRInput.GripRight`, pati ang mga bit na `CVRButton.InteractRight` at `CVRButton.GripRight`. Sa VR, mula naman sa trigger at grip ng kanang controller ang parehong mga field. Nakakatanggap ang bawat script, kabilang ang sa mga prop, ng mga bagong value ng `CVRInput` nang isang beses sa bawat input frame.

Tukuyin ang pagpindot sa pamamagitan ng paghahambing ng kasalukuyang frame sa nauna. Sa kasalukuyang module ng CCK, parehong nagbabalik ng true ang `WasPressedThisFrame` at `WasReleasedThisFrame` sa anumang pagbabago, kaya hindi matukoy mula sa mga ito kung pinindot o binitiwan ang button (tingnan ang [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

Walang flag ang `CVRInput` na nagsasaad na may nakabukas na menu o may tina-type ang user. Upang balewalain ang mga click na para sa menu, maglagay ng `CVRParameterStream` sa loob ng prop na nagsusulat ng `IsAnyMenuOpen`, `ChatBoxIsTyping` at `GrippedObjectRight` sa isang animator, at basahin ang mga ito mula sa script gamit ang `Animator.GetFloat`. Maaari ring isulat ng parehong stream ang `TriggerRightValue` at `GripRightValue`, na mula sa parehong input ng `CVRInput.InteractRight` at `CVRInput.GripRight`. Hindi nire-reset ng laro ang mga input na ito habang nakabukas ang menu, kaya natatanggap din sa `CVRInput.InteractRight` ang click sa menu.

Walang epekto sa prop ang `UnityEngine.Input.GetMouseButton` at palagi itong nagbabalik ng `false`.

## Paggamit ng raycast mula sa prop [#raycasting-from-a-prop]

Pinagsasama-sama ng halimbawang ito ang mga naunang paraan. Ang kopya lamang ng nag-spawn ang nagpoproseso ng input, mula sa view ang puntirya, at sinusuri ang bawat hit bago sundan ng script ang hierarchy.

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

Isulat nang buo ang `UnityEngine.Object` gaya ng nasa itaas. Awtomatikong idinaragdag ng build ng CCK ang `using System;` at ilang ibang namespace sa bawat script, kaya hindi matukoy kung aling type ang tinutukoy ng `Object` lamang at pumapalya ang build.

Para sa mga di-karaniwang sitwasyon ang pagsusuri ng saklaw. Sa kasalukuyang build ng laro, nagbabalik ng `ExternalContent` ang bawat umiiral na object sa scene, kasama ang mga manlalaro at sariling mga object ng laro, kaya pinapayagan ang pagbasa ng transform nito. Nagbabalik ng `None` ang prefab asset at naglalabas ng exception ang bawat pagbasa rito. Kung na-destroy ang collider matapos makuha ang hit, ibinabalik pa rin ng `GetScopeContext` ang dati nitong saklaw, at naglalabas ng exception ang susunod na tawag dito (nakasaad sa log ang `NullReferenceException`). True ang `o == null` para sa object na na-destroy, kaya iyon ang unang sinusuri ng `Readable`. Isang tawag ang gastos ng pagsusuring ito, at napipigilan nitong maglabas ng exception sa gitna ng code para sa input ang pagpili sa hindi inaasahang object. Kailangan pa rin ang `Self` upang baguhin ang object, kaya suriin ang bit na iyon bago igalaw o i-toggle ang natamaan.

May ilang creator ng prop na nag-uulat ng mga error sa access kapag ginagamit ang transform ng manlalaro o game object na natamaan ng raycast. Hindi naglalabas ng ganoong error ang kasalukuyang build ng laro kapag nagbabasa ng value, kaya kung lumabas ito, suriin kung may binabago ang tawag. Kung na-destroy ang object matapos itong matamaan, `NullReferenceException` naman ang lalabas.

## Pag-sync ng state at mga manlalarong sumali kalaunan [#syncing-state-and-late-joiners]

Hiwalay sa networking ng script ang sariling sistema ng pag-sync ng prop ng laro at walang gastos dito ang script. Bago umasa rito para maipasa ang paggalaw na ginagawa ng script, subukan ito gamit ang dalawang client. Kung kailangang makita ng ibang manlalaro ang posisyon ng prop, puwede ring ipadala mismo ang posisyon gamit ang `Networking`.

Anumang iba pang desisyon ng script (isang napili, score, pagkakasunod-sunod) ay nananatili sa isang client hanggang maipadala ito gamit ang `Networking.SendMessage`. May sariling budget ang bawat na-spawn na prop na 8 KB/s na tuloy-tuloy na rate, 32 KB na burst at 256 KB na queue, at sa mga kopya lamang ng mismong na-spawn na prop nakakarating ang mga mensahe nito. Walang muling ipinapadalang mensahe. Walang matatanggap na mga naunang mensahe ang isang client na nag-load ng prop kalaunan, kaya sa `Start`, ipahingi sa nag-spawn ang kasalukuyang state mula sa kopyang nahuling nag-load. Sa kopya ng nag-spawn, tanggapin ang mga kahilingan at sagutin ang nagpadala ng mga ito. May kumpletong halimbawa ng prop sa [Networking](networking.md#late-joiners), at ang [Dice Roller](/wasm/examples/prop/dice-roller/) ay gumagamit ng parehong paraan sa mas malaking script.

## Bakit walang epekto ang tawag at walang abiso? [#why-a-call-silently-does-nothing]

Suriin ang mga posibleng sanhi sa sumusunod na pagkakasunod-sunod.

1. Para lamang sa world ang tawag, kaya wala itong epekto sa prop (`Input`, setter ng `Physics.gravity`, mga setter ng `AudioSource.priority` at `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), o hindi talaga ito iniaalok ng laro (`AudioSource.SetSpatializerFloat`).
2. Hindi kailanman ipinapadala ang event (`OnMouse*`).
3. Nasa labas ng sariling prop ang target na object ng setter. Naglalabas ito ng exception, kaya suriin ang `Player.log`.
4. Itinapon ang mensahe dahil sa mga limitasyon ng network (ipinapaalam ito nang maaga ng `Networking.WillMessageBeDropped`).
5. Tumatakbo ang code sa kopyang maagang lumalabas sa method dahil sa pagsusuri ng may-ari, o umalis na ang nag-spawn at wala nang kopyang may-ari.

Para sa mga sanhi na may kinalaman sa pag-build, tingnan ang [Pag-aayos ng problema](/wasm/troubleshooting/).

## Gastos sa bawat frame [#cost-per-frame]

May 2 hanggang 50 ms bawat tawag ang script ng prop mula sa 500 ms na budget na nadaragdagan ng 50 ms bawat segundo (tingnan ang [Mga limitasyon](/wasm/limits/)). Bawat paggamit ng member ng Unity ay isang tawag sa laro, kabilang ang bawat getter ng `RaycastHit`, kaya basahin nang isang beses ang `hit.point` sa isang lokal na variable. Nag-a-allocate ng bagong array sa bawat tawag ang `Physics.OverlapSphere`, `OverlapBox` at `OverlapCapsule` at walang NonAlloc na variant ang mga ito rito, kaya kung maaari, patakbuhin ang mga ito gamit ang timer sa halip na sa bawat frame. Kung kailangan ng maraming hit sa bawat frame, gumagana ang `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` at `CapsuleCastNonAlloc`.

I-cache ang `Camera.main`, `LocalPlayer.PlayerObject` at viewpoint, pero kunin muli ang mga ito kada isa o dalawang segundo, dahil maaaring magbago ang pangunahing camera kapag lumipat ang manlalaro sa desktop o VR. May karagdagang detalye sa [Bilis ng mga WASM script](/wasm/performance/).

## Pagsubok sa script ng prop [#testing-a-prop-script]

Sa test mode ng CCK sa editor, tumatakbo bilang may-ari ang bawat script. Ang `GetOwnerContext()` ay palaging nagbabalik ng `Self` doon, kaya hindi kailanman tumatakbo ang code para sa ibang kopya. Subukan ang mga bahaging iyon sa laro gamit ang naka-upload na prop at pangalawang client na may ibang account sa parehong instance. Kailangang kaibigan ng unang account ang pangalawang account, o naka-set sa Show ang filter nito na Scripts para sa mga prop, dahil sa default na filter, walang kopya ng script ng prop ang client ng ibang manlalarong hindi kaibigan.

1. I-spawn ang prop sa unang client at suriin kung sumusunod sa nag-spawn ang kopya sa pangalawang client.
2. I-spawn ang prop bago sumali ang pangalawang client, at suriin kung humihingi at nakatatanggap ng state ang kopyang nahuling nag-load.
3. Kung may nakalaang code ang prop para sa pag-alis ng nag-spawn, paalisin ang nag-spawn habang nasa pangalawang client pa rin ang prop.

Isulat sa log ang `WasmUtils.GetOwnerContext()` sa `Start` na may tag, upang makita sa `Player.log` ng bawat client kung aling kopya iyon.

## Mga kaugnay na pahina [#related]

Nasa [Mga halimbawa sa context ng prop](/wasm/examples/prop/) ang mga dapat gawin at iwasan na may mga halimbawa. Maaaring hanapin ang bawat member sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/). Saklaw ng [Networking](networking.md) ang mga mensahe sa pagitan ng mga kopya, at may paliwanag para sa mga assistant sa pag-code sa [Pagsulat ng Script sa Tulong ng AI](/wasm/ai-assisted-authoring/).
