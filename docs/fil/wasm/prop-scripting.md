---
title: "Gabay sa pag-script ng prop"
description: "Mga tawag na puwedeng gamitin sa CVR WASM prop script, kasama ang mga halimbawa ng pagpuntirya mula sa tanaw ng manlalaro, pagbasa ng click, pag-raycast, pagpapatakbo ng logic sa client ng may-ari lang, at pag-sync."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Gamit ng mga prop script ang prop linker, na nagbibigay ng mga physics query, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` at `Networking`. Madalas sa input sumasablay ang script. Nagbabalik lang ng `0` o `false` ang pagbasa gamit ang `UnityEngine.Input`, walang error, at hindi nagpapadala ang laro ng mga event na `OnMouse*` sa mga script. Para gumana, gamitin ang `Camera.main` sa pagpuntirya at ang `GetViewPoint()` bilang fallback. Basahin ang mga click sa `CVRInput.InteractRight` (kaliwang button ng mouse sa desktop) at `CVRInput.GripRight` (kanang button). Asikasuhin lang ang input kapag `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Sinuri ang lahat ng nasa page na ito sa kasalukuyang build ng laro (public-scripting 2026-11-28 (build 27001621)) at CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86). Pareho ang prop linker na ginagamit ng mga avatar script, kaya para rin sa mga ito ang column na para lang sa world. Halos walang gumagana sa avatar sa column na "Gumagana sa prop" dahil walang context ng may-ari ang mga avatar script sa kasalukuyang build. Nagti-throw ng exception ang bawat miyembrong may pagsusuri ng access. Saklaw nito ang lahat ng miyembro ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Sa avatar, gumagana lang ang mga getter ng CVR na walang pagsusuri ng access, ang `Networking`, at ang `WasmUtils.GetOwnerContext` (tingnan ang paliwanag tungkol sa may-ari ng avatar sa [Mga pahintulot](/wasm/permissions/)).

## Ano ang ibig sabihin ng "walang ginagawa"

Nirerehistro ng `WasmScripting.BindingManager.BindProp` ang mga binding para sa prop. Bago magsimula ang module, pinupunan ng `WasmScripting.WasmVM` ng mga stub ang bawat import na hindi dinefine ng prop linker. Zero ang resulta ng stub: `0`, `false`, isang zero vector, isang string na walang laman, o ang raw na handle na `0` kung object ang ibinabalik ng tawag. Handle na `-1` lang ang itinuturing ng guest na `null`, kaya hindi `null` ang object na ibinalik ng stub. Papalya ito sa unang paggamit mo. Walang exception na tina-throw o anumang nila-log ang mismong stub, kaya kapag tumawag ka mula sa prop ng function na para lang sa world, parang walang nangyari.

Iba ang kilos ng miyembrong may binding kapag tinanggihan ito ng pagsusuri ng access. Nagti-throw ito ng `WasmAccessDeniedException` sa loob ng script mo at nila-log ng host ang error sa `Player.log` (tingnan ang [Mga error at pag-debug](/wasm/errors-and-debugging/)).

## Mga puwedeng tawagin mula sa prop

Sa talahanayan, ang pagbasa ay gumagamit ng mga getter at read-only na method. Tumatanggap ang mga ito ng anumang object sa scene bukod sa mga prefab asset (saklaw na `Self` o `ExternalContent`). Ang pagsulat ay gumagamit ng mga setter at mga method na nagbabago ng data. Mga object lang sa loob ng sarili mong prop ang tinatanggap ng mga ito (saklaw na `Self`). Para sa mga badge ng bawat miyembro, tingnan ang mga page ng bawat type sa [Reperensiya ng mga type](/wasm/api/types/).

| Type | Gumagana sa prop | Para lang sa world (may stub sa prop) | Walang binding kahit saan |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Lahat ng query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Sa `IgnoreCollision`, dapat nasa prop mo ang parehong collider. Puwede ring basahin ang `gravity` at iba pang setting | Pag-set ng `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (wala sa CCK module kaya papalya ang pag-compile) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Bawat isa ay tawag sa host | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, lahat ng getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` at iba pang conversion. Sa camera lang na nasa loob ng prop mo puwedeng gumamit ng setter | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, mga command buffer | `CVR.CVRCamera` (tingnan ang [Mga camera ng CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Pagbasa sa anumang object sa scene (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Pagsulat sa loob ng prop mo (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Mga constructor | Mga value object at helper object: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` | `new Material(...)`, `new Mesh()`, lahat ng `new Texture2D(...)`, `new PhysicMaterial(...)` (wala na itong binding kahit saan), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Ang constructor na may stub ay nagbabalik ng object na may handle na `0`. Hindi ito null, pero wala itong tinutukoy na aktuwal na object | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sa anumang Animator sa scene. `SetFloat`, `SetBool`, `SetTrigger` sa mga Animator sa loob ng prop mo | | |
| `UnityEngine.Input` | | Lahat ng miyembro. Nagbabalik ng `0`, `false` o string na walang laman | |
| `CVR.CVRInput` | Lahat ng pagbasa: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Tingnan ang mga limitasyon sa [CVR Input](/wasm/api/cvr-input/) | Sarili mong kopya lang ang binabago ng mga method na `Set*` | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | May binding ang `SetOriginPosition` at `SetOriginRotation` pero nagti-throw ang mga ito ng `NotImplementedException` |
| `CVR.AvatarPoint` | Lahat ng sampung getter (tingnan ang [Mga host function ng CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. Sa client lang ng nag-spawn gumagana ang `Destroy` | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Mga event ng Unity | `Start`, `Update`, `FixedUpdate`, mga trigger, mga collision, `OnInputReady`, at mga event ng manlalaro at prop | | Hindi ipinapadala ang `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` at iba pang event na `OnMouse*` (tingnan ang [Mga event](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Lahat ng miyembro | |

Gumagana rin ang mga overload para sa ray. Parehong magagamit ang `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` at ang mga overload na tumatanggap ng origin at direction. Mga plain na struct ang `Ray` at `RaycastHit` na kinokopya sa pamamagitan ng linear memory. Tinatanggap din dito ang `QueryTriggerInteraction` ng bawat query na tumatanggap nito sa Unity, at ipinapasa iyon nang walang pagbabago.

## Pumuntirya mula sa tanaw ng manlalaro

May binding ang `Camera.main` para sa prop at ibinabalik nito ang pangunahing camera ng laro, na siyang tanaw ng lokal na manlalaro. Ginagamit ng laro ang `Camera.main` para itutok ang sarili nitong pointer sa desktop (`ABI_RC.Core.InteractionSystem.ControllerRay`). Sa desktop, dumaraan sa crosshair ang forward vector ng camera. Nasa labas ng prop mo ang camera kaya `ExternalContent` ang saklaw nito. Puwede mong basahin ang `transform.position` at `transform.forward`, pero magti-throw ng exception kung may babaguhin ka sa camera.

Ang fallback ay `LocalPlayer.PlayerObject.GetViewPoint()`. Transform ito na child ng head bone ng avatar at nakapuwesto sa viewpoint ng avatar, kaya sumusunod sa ikot ng head bone ang forward vector nito. Depende sa avatar at sa IK kung eksaktong katapat ng pitch ng camera sa desktop ang pitch ng head bone. Hindi pa ito kumpirmado. Kung walang humanoid na avatar, nasa 1.6 m sa itaas ng root ng manlalaro ang viewpoint. Nakaharap ito sa direksiyon ng root at walang pitch. Kapag kailangang tumapat ang puntirya sa crosshair, gamitin ang `Camera.main`.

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

## Magbasa ng mga click sa desktop at sa VR

Sa desktop, naka-map bilang default sa Interact ang kaliwang button ng mouse at sa Grab ang kanang button (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, gamit ang mga action mula sa `DesktopControls`). Dito nanggagaling ang `CVRInput.InteractRight` at `CVRInput.GripRight`, pati ang mga bit na `CVRButton.InteractRight` at `CVRButton.GripRight`. Sa VR, galing ang mga value ng parehong field sa trigger at grip ng kanang controller. Isinusulat ang `CVRInput` sa bawat VM, pati sa mga prop, nang isang beses sa bawat input frame.

Para malaman kung kailan pinindot ang button, ikumpara ang kasalukuyang frame sa nakaraan. Sa kasalukuyang CCK module, parehong nagbabalik ng true ang `WasPressedThisFrame` at `WasReleasedThisFrame` sa anumang pagbabago, kaya hindi mo matutukoy kung pagpindot o pagbitaw ang nangyari (tingnan ang [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

Walang flag ang `CVRInput` para sa bukas na menu o kasalukuyang pagta-type ng user. Kung kailangan mong balewalain ang mga click na para sa menu, maglagay ng `CVRParameterStream` sa loob ng prop. Gamitin ito para isulat ang `IsAnyMenuOpen`, `ChatBoxIsTyping` at `GrippedObjectRight` sa Animator, at basahin ang mga iyon mula sa script gamit ang `Animator.GetFloat`. Puwede ring isulat ng stream na iyon ang `TriggerRightValue` at `GripRightValue`. Binabasa ng laro ang mga ito mula sa parehong mga field ng input manager na pinagmumulan ng `CVRInput.InteractRight` at `CVRInput.GripRight`. Hindi pa kumpirmado kung ginagawa nang zero ng laro ang mga input na ito habang nasa menu ang focus.

Walang ginagawa sa prop ang `UnityEngine.Input.GetMouseButton`. Walang bina-bind na miyembro ng `Input` ang prop linker, kaya lagi itong nagbabalik ng `false`.

## Mag-raycast mula sa prop

Pinagsasama ng halimbawang ito ang mga hakbang. Kopya lang sa client ng nag-spawn ang nagpoproseso ng input, galing sa tanaw ng manlalaro ang puntirya, at sinusuri ang bawat hit bago sundan ng script ang hierarchy.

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

Para sa mga pambihirang kaso ang pagsusuri ng saklaw. Sa kasalukuyang build ng laro, `ExternalContent` ang saklaw ng bawat aktibong object sa scene, kasama ang mga manlalaro at sariling object ng laro na may tag na `ABI_INTERNAL_OBJECT` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Kaya puwedeng basahin ang transform ng mga iyon. Tinatanggihan sa bawat pagbasa ang handle na may saklaw na `None` (isang prefab asset). Kapag na-destroy ang collider matapos mong makuha ang hit, magti-throw ng `WasmInvalidHandleException` ang susunod na tawag dito at `None` ang ibabalik ng `GetScopeContext` para rito. Isang tawag sa host ang dagdag ng pagsusuri. Pinipigilan nitong mag-throw ng exception sa gitna ng input code ang pagtama sa hindi inaasahang object. Kailangan pa rin ang saklaw na `Self` sa pagsulat, kaya suriin ang bit na iyon bago mo igalaw o i-toggle ang tinamaan.

May `GameInternal` (value na 4) din sa enum ng laro para sa saklaw, pero walang bahagi ng code sa kasalukuyang build ng laro na nag-a-assign nito at wala ang pangalang ito sa kopya ng enum sa CCK module. May ilang gumagawa ng prop na nakaranas ng error sa access nang gamitin nila ang transform ng manlalaro o ng object ng laro na tinamaan ng raycast. Sa kasalukuyang build ng laro, walang ganyang error sa pagbasa. Kung makita mo ito, tingnan kung nagsusulat ang tawag o kung na-destroy na ang object.

## Logic para lang sa may-ari

Tumatakbo ang prop script sa bawat client na naka-load ang prop. Nagbabalik ang `WasmUtils.GetOwnerContext()` ng `CVRScriptOwnerContext.Self` sa client ng nag-spawn at `Other` sa lahat ng iba. Kaya basahin lang ang input, igalaw ang prop at magpadala ng mga mensaheng may awtoridad kapag `Self` ang resulta. Tinatanggihan ang `Prop.Destroy()` sa mga client na `Other`. Nasa [Mga pahintulot](/wasm/permissions/) ang lahat ng pagsusuri.

## Pag-sync ng state at mga manlalarong sumali nang huli

Hiwalay sa networking ng script ang sariling pag-sync ng prop ng laro at wala itong gastos sa script mo. Hindi pa nakumpirma sa code kung nasasama rito ang root na script mo lang ang gumagalaw. Ayon sa ilang creator, nasi-sync ito kapag nagpapatakbo rin ang prop ng `CVRParameterStream` sa client ng nag-spawn. Subukan sa isang instance bago ka umasa rito.

Mananatiling lokal ang iba pang pinipili o kinukuwenta ng script mo (halimbawa, kung anong object ang napili, ang score o ang pagkakasunod-sunod) hanggang ipadala mo ito gamit ang `Networking.SendMessage`. May sariling budget ang bawat VM ng prop, na 8 KB/s na tuloy-tuloy na rate, 32 KB na burst at 256 KB na queue. Walang iniimbak na history ang host, kaya walang matatanggap na naunang mensahe ang client na huling nag-load ng prop. Sa `Start`, ipahingi sa kopya nito ang kasalukuyang state sa client ng nag-spawn, gaya ng ginagawa sa halimbawang [Dice Roller](/wasm/examples/prop/dice-roller/). Nasa [Networking](/wasm/networking/#props) ang mga detalye at mga tuntunin kung kailan dini-drop ang mensahe nang walang error.

## Bakit walang nangyayari at walang error sa isang tawag

Suriin ang mga posibleng dahilan sa ganitong pagkakasunod.

1. Para lang sa world ang tawag kaya may stub ito sa prop linker (`Input`, setter ng `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Hindi ipinapadala ang event (`OnMouse*`).
3. Nakaturo ang setter sa object sa labas ng prop mo. Magti-throw ito ng exception, kaya tingnan ang `Player.log`.
4. Na-drop ang mensahe dahil sa budget ng network (malalaman mo ito nang maaga gamit ang `Networking.WillMessageBeDropped`).
5. Tumatakbo ang code sa kopya ng nakakakita sa prop. Doon, pinatitigil ito agad ng pagsusuri kung sino ang may-ari.

Para sa mga problema habang nagbi-build, tingnan ang [Pag-aayos ng problema](/wasm/troubleshooting/).

## Gastos sa bawat frame

May 2 hanggang 50 ms ang VM ng prop sa bawat tawag mula sa 500 ms na bucket na nadaragdagan ng 50 ms bawat segundo (tingnan ang [Mga limitasyon](/wasm/limits/)). Bawat miyembro ng Unity ay tawag sa host, pati ang bawat getter ng `RaycastHit`, kaya basahin nang isang beses ang `hit.point` at ilagay sa lokal na variable. Nag-a-allocate ng bagong array sa bawat tawag ang `Physics.OverlapSphere`, `OverlapBox` at `OverlapCapsule`. Walang NonAlloc na variant para sa mga overlap, kaya patakbuhin ang mga ito sa timer kapag puwede para maiwasan ang pagtawag sa bawat frame. Kung kailangan mo ng maraming hit bawat frame, may binding ang `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` at `CapsuleCastNonAlloc`.

I-cache ang `Camera.main`, `LocalPlayer.PlayerObject` at ang viewpoint. I-refresh ang mga ito bawat isa o dalawang segundo dahil puwedeng magbago ang pangunahing camera kapag lumipat ang manlalaro sa pagitan ng desktop at VR. Nasa [Performance](/wasm/performance/) ang buong paliwanag sa gastos ng mga tawag.

## Kaugnay na mga page

Ipinapakita sa [Mga halimbawa sa context ng prop](/wasm/examples/prop/) ang mga dapat gawin at iwasan. Puwede mong hanapin ang bawat miyembro sa [Saklaw ng mga binding](/wasm/api/bindings-surface/). Nasa [Paggawa ng script sa tulong ng AI](/wasm/ai-assisted-authoring/) ang mga tagubilin para sa mga assistant na nagsusulat ng code.
