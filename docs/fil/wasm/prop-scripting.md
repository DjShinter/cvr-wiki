---
title: "Gabay sa pag-script para sa mga prop"
description: "Mga tawag na magagamit at hindi magagamit sa CVR WASM script para sa prop, kasama ang mga halimbawa ng pagpuntirya mula sa view ng manlalaro, pagbasa ng mga click, pag-raycast, pagpapatakbo ng logic sa client lamang ng may-ari at pag-sync."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Sa prop linker dumaraan ang mga script para sa prop, kaya magagamit ng mga ito ang mga physics query, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` at `Networking`. Karaniwang sa pagbasa ng input nagkakaproblema, dahil `0` o `false` lamang ang ibinabalik ng `UnityEngine.Input` nang walang error, at hindi rin ipinapadala ng laro sa mga script ang mga event na `OnMouse*`. Sa pagpuntirya, gamitin ang `Camera.main`, na may `GetViewPoint()` bilang fallback. Basahin ang mga click gamit ang `CVRInput.InteractRight` (kaliwang button ng mouse sa desktop) at `CVRInput.GripRight` (kanang button), at iproseso lamang ang input kapag `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Sinuri ang lahat ng nasa pahinang ito sa kasalukuyang build ng laro (public-scripting 2026-12-08, build 27217775, ang stable release na 2026.4.0 na may suporta sa scripting) at sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86). Prop linker din ang gamit ng mga avatar script, kaya nalalapat din sa mga ito ang kolum ng mga tawag na para lamang sa world. Gayunman, halos walang magagamit sa avatar mula sa kolum na "Gumagana sa prop". Sa kasalukuyang build, walang context ng may-ari ang mga avatar script, kaya naglalabas ng exception ang bawat member na may pagsusuri ng access. Saklaw nito ang lahat ng member ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Sa avatar, ang mga getter ng CVR na walang pagsusuri ng access, ang `Networking` at ang `WasmUtils.GetOwnerContext` lamang ang gumagana (tingnan ang paliwanag tungkol sa context ng may-ari sa avatar sa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/)).

## Mga tawag na walang nakikitang epekto [#what-does-nothing-means]

Nirerehistro ng `WasmScripting.BindingManager.BindProp` ang mga binding para sa prop. Bago tumakbo ang module, nilalagyan ng `WasmScripting.WasmVM` ng stub na walang ginagawa ang bawat import na walang depinisyon sa prop linker. Nagbabalik ang stub ng resultang naka-zero, gaya ng `0`, `false`, zero vector, string na walang laman, o raw na handle na `0` kung object ang karaniwang ibinabalik ng tawag. Handle na `-1` lamang ang itinuturing ng guest na `null`, kaya hindi `null` ang object na ibinalik ng stub at mabibigo ang unang paggamit dito. Walang exception na inilalabas ang stub at wala rin itong isinusulat sa log, kaya mukhang walang nangyayari kapag tumawag ang prop script ng function na para lamang sa world.

Kapag may binding ang member ngunit tinanggihan ang tawag sa pagsusuri ng access, naglalabas ang binding ng `WasmAccessDeniedException` sa loob ng script at itinatala ng host ang error sa `Player.log` (tingnan ang [Mga error ng compiler at pag-debug ng mga script](/wasm/errors-and-debugging/)).

## Mga tawag na magagamit sa prop [#capability-matrix-for-props]

Sa talahanayan, ang mga tawag para sa pagbasa ay mga getter at read-only na method na tumatanggap ng anumang object sa scene maliban sa mga prefab asset (saklaw na `Self` o `ExternalContent`). Ang mga tawag para sa pagsulat ay mga setter at method na nagbabago ng data. Mga object lamang sa loob ng prop na nagpapatakbo ng script ang tinatanggap ng mga ito (saklaw na `Self`). Makikita ang mga badge ng mga member sa kani-kanilang pahina sa [Reperensiya ng mga type](/wasm/api/types/).

| Type | Gumagana sa prop | Para lang sa world (may stub sa prop) | Walang binding kahit saan |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Lahat ng query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Sa `IgnoreCollision`, dapat nasa prop mo ang parehong collider. Puwede ring basahin ang `gravity` at iba pang setting | Pag-set ng `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (wala sa CCK module kaya papalya ang pag-compile) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Bawat isa ay tawag sa host | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, lahat ng getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` at iba pang conversion. Sa camera lang na nasa loob ng prop mo puwedeng gumamit ng setter | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, mga command buffer | `CVR.CVRCamera` (tingnan ang [Mga camera ng CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Pagbasa sa anumang object sa scene (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Pagsulat sa loob ng prop mo (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Mga constructor | Mga value object at helper object: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, pati ang `new PhysicMaterial(...)` at ang overload ng `new Texture2D(...)` na may walong argument sa pamamagitan ng mga import ng laro para sa compatibility sa Unity 2022 | `new Material(...)`, `new Mesh()`, lahat ng iba pang overload ng `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Ang constructor na may stub ay nagbabalik ng object na may handle na `0`. Hindi ito null, pero wala itong tinutukoy na aktuwal na object | |
| `UnityEngine.Rigidbody` | Pagbasa sa anumang rigidbody sa scene, kabilang ang `velocity`, `drag` at `angularDrag`, na itinutumbas ng laro sa `linearVelocity`, `linearDamping` at `angularDamping` ng Unity 6. Pagtatakda ng value at pagtawag sa `AddForce` sa mga rigidbody na nasa mismong prop na nagpapatakbo ng script | | `linearVelocity`, `linearDamping` at iba pang pangalan sa Unity 6 (wala sa CCK module, kaya hindi magko-compile ang script) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` sa anumang Animator sa scene. `SetFloat`, `SetBool`, `SetTrigger` sa mga Animator sa loob ng prop mo | | |
| `UnityEngine.Input` | | Lahat ng miyembro. Nagbabalik ng `0`, `false` o string na walang laman | |
| `CVR.CVRInput` | Lahat ng pagbasa: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Tingnan ang mga limitasyon sa [CVR Input](/wasm/api/cvr-input/) | Sarili mong kopya lang ang binabago ng mga method na `Set*` | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | May binding ang `SetOriginPosition` at `SetOriginRotation` pero nagti-throw ang mga ito ng `NotImplementedException` |
| `CVR.AvatarPoint` | Lahat ng sampung getter (tingnan ang [Mga host function ng CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. Sa client lang ng nag-spawn gumagana ang `Destroy` | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Mga event ng Unity | `Start`, `Update`, `FixedUpdate`, mga trigger, mga collision, `OnInputReady`, at mga event ng manlalaro at prop | | Hindi ipinapadala ang `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` at iba pang event na `OnMouse*` (tingnan ang [Mga event](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Lahat ng miyembro | |

Magagamit ang mga overload na kumukuha ng ray, gaya ng `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, pati ang mga anyong tumatanggap ng origin at direction. Ang `Ray` at `RaycastHit` ay mga simpleng struct na kinokopya sa linear memory. Tinatanggap din sa WASM ang `QueryTriggerInteraction` sa bawat query na tumatanggap nito sa Unity, at ipinapasa ang value nang walang pagbabago.

## Pagpuntirya mula sa view ng manlalaro [#aim-from-the-players-view]

May binding para sa prop ang `Camera.main`, na nagbabalik ng pangunahing camera ng laro kung saan nagmumula ang view ng lokal na manlalaro. Sa desktop, ginagamit ng laro ang `Camera.main` sa pagpuntirya ng sarili nitong pointer (`ABI_RC.Core.InteractionSystem.ControllerRay`), at dumaraan sa crosshair ang forward vector ng camera. Dahil nasa labas ng prop ang camera, `ExternalContent` ang saklaw nito. Maaaring basahin ang `transform.position` at `transform.forward`, ngunit maglalabas ng exception ang anumang tawag na nagtatakda ng value sa camera.

Bilang fallback, ibinabalik ng `LocalPlayer.PlayerObject.GetViewPoint()` ang transform na nasa viewpoint ng avatar at naka-parent sa head bone, kaya umiikot ang forward vector ng viewpoint kasabay ng head bone. Hindi pa kumpirmado kung eksaktong magkatugma ang pitch ng head bone at ng camera sa desktop, dahil depende ito sa avatar at sa IK. Kung walang humanoid na avatar, ang viewpoint ay nasa puntong 1.6 m sa itaas ng root ng manlalaro at nakaharap sa direksiyon ng forward vector ng root nang walang pitch. Gamitin ang `Camera.main` kung kailangang tumapat sa crosshair ang puntirya.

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

## Pagbasa ng mga click sa desktop at sa VR [#read-clicks-on-desktop-and-in-vr]

Sa mga default na kontrol sa desktop, Interact ang aksiyon ng kaliwang button ng mouse at Grab ang sa kanan (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, gamit ang mga action mula sa `DesktopControls`). Sa mga aksiyong ito nagmumula ang mga value ng `CVRInput.InteractRight` at `CVRInput.GripRight`, pati ng mga bit na `CVRButton.InteractRight` at `CVRButton.GripRight`. Sa VR, sa trigger at grip ng kanang controller nagmumula ang mga value ng parehong field. Sa bawat input frame, isang beses isinusulat ang `CVRInput` sa lahat ng VM, kasama ang mga VM ng prop.

Para matukoy ng script kung bagong pindot ang button, ihambing ang state nito sa kasalukuyang frame at sa naunang frame. Sa kasalukuyang CCK module, nagbabalik ng true ang parehong `WasPressedThisFrame` at `WasReleasedThisFrame` sa anumang pagbabago ng state, kaya hindi matutukoy sa mga ito kung pinindot o binitiwan ang button (tingnan ang [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

Walang flag ang `CVRInput` na nagsasaad kung may bukas na menu o kung kasalukuyang nagta-type ang user. Para hindi iproseso ng script ang mga click na nakalaan sa menu, maglagay sa prop ng `CVRParameterStream` na magsusulat ng `IsAnyMenuOpen`, `ChatBoxIsTyping` at `GrippedObjectRight` sa Animator, saka basahin ang mga value sa script gamit ang `Animator.GetFloat`. Maaari ding isulat ng parehong stream ang `TriggerRightValue` at `GripRightValue`, na binabasa ng laro mula sa mga field ng input manager na pinagmumulan din ng `CVRInput.InteractRight` at `CVRInput.GripRight`. Hindi pa kumpirmado kung awtomatikong nagiging zero ang mga input na ito sa laro habang nasa menu ang focus.

Walang epekto sa prop ang `UnityEngine.Input.GetMouseButton`. Dahil walang bina-bind na member ng `Input` ang prop linker, laging `false` ang ibinabalik ng tawag.

## Pag-raycast mula sa prop [#raycasting-from-a-prop]

Sa halimbawang pinagsasama ang mga hakbang na ito, sa kopya lamang sa client ng nag-spawn ng prop pinoproseso ang input. Mula sa view ng manlalaro kinukuha ang direksiyon ng puntirya, at sinusuri ng script ang bawat hit bago sundan ang hierarchy.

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

Para sa mga di-karaniwang kaso ang pagsusuri ng saklaw. Sa kasalukuyang build ng laro, `ExternalContent` ang saklaw ng bawat umiiral na object sa scene, kabilang ang mga manlalaro at mga object ng laro na may tag na `ABI_INTERNAL_OBJECT` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), kaya maaaring basahin ang transform ng mga ito. Tinatanggihan naman sa lahat ng tawag para sa pagbasa ang handle na may saklaw na `None`, gaya ng handle ng prefab asset. Kung na-destroy ang collider matapos makuha ang hit, maglalabas ng `WasmInvalidHandleException` ang susunod na tawag sa collider at `None` ang ibabalik ng `GetScopeContext` para rito. Isang tawag sa host ang kailangan para suriin ang saklaw at maiwasang magkaroon ng exception habang pinoproseso ang input kung may hindi inaasahang tinamaan. Para sa pagsulat, kailangan pa rin ang saklaw na `Self`, kaya suriin muna ang bit na iyon bago igalaw o i-toggle ang tinamaang object.

Nakalista rin ang `GameInternal` (value na 4) sa enum ng laro para sa saklaw, ngunit walang bahagi ng code sa kasalukuyang build na nag-a-assign ng value na ito, at wala rin ang pangalan nito sa kopya ng enum sa CCK module. May mga creator ng prop na nag-ulat ng error sa access kapag ginagamit ang transform ng manlalaro o ng GameObject na tinamaan ng raycast. Dahil walang ganitong error sa pagbasa sa kasalukuyang build ng laro, kung lumabas ang error, suriin kung tawag para sa pagsulat ang ginawa o kung na-destroy na ang object.

## Logic para lamang sa may-ari [#owner-only-logic]

Tumatakbo ang script para sa prop sa bawat client kung saan naka-load ang prop. Ibinabalik ng `WasmUtils.GetOwnerContext()` ang `CVRScriptOwnerContext.Self` sa client ng nag-spawn at `Other` sa lahat ng ibang client. Kapag `Self` ang resulta, saka lamang magbasa ng input, magpagalaw ng prop at magpadala ng mga mensaheng may awtoridad. Tinatanggihan din ang `Prop.Destroy()` sa mga client na `Other`. Nakalista sa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang lahat ng pagsusuri ng access.

## Pag-sync ng state para sa mga manlalarong sumali kalaunan [#syncing-state-and-late-joiners]

May sariling sistema ang laro para sa pag-sync ng prop na hiwalay sa networking ng script at walang dagdag na gastos sa script. Hindi pa kumpirmado sa code kung nasi-sync ng laro ang root kapag ang script lamang ang nagpapagalaw rito. Ayon sa mga creator, nasi-sync ang root kung nagpapatakbo rin ang prop ng `CVRParameterStream` sa client ng nag-spawn, kaya subukan muna sa isang instance bago umasa sa ganitong pag-sync.

Mananatiling lokal ang iba pang state na tinutukoy ng script (halimbawa, ang napiling object, ang score o ang pagkakasunod-sunod) hanggang maipadala ito gamit ang `Networking.SendMessage`. May sariling budget ang bawat VM ng prop na 8 KB/s sa tuloy-tuloy na pagpapadala, 32 KB para sa burst at 256 KB para sa queue. Dahil walang iniimbak na kasaysayan ng mga mensahe ang host, walang matatanggap na naunang mensahe ang client na kalaunan pa nag-load ng prop. Sa `Start`, hayaang humingi ang kopya sa client na iyon ng kasalukuyang state mula sa client ng nag-spawn, gaya ng ginagawa sa halimbawang [Prop na Dice Roller](/wasm/examples/prop/dice-roller/). Nasa [Networking](/wasm/networking/#props) ang mga detalye at ang mga tuntunin sa pagtatapon ng mga mensahe nang walang abiso.

## Bakit walang epekto ang tawag at walang lumalabas na error? [#why-a-call-silently-does-nothing]

Isa-isang suriin ang mga posibleng dahilan ayon sa sumusunod na pagkakasunod-sunod.

1. Para lamang sa world ang tawag, kaya stub lamang ang magagamit ng prop (`Input`, setter ng `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Hindi kailanman ipinapadala ng laro ang event (`OnMouse*`).
3. Isang object sa labas ng prop ang tinatangkang baguhin ng setter. Naglalabas ito ng exception, kaya tingnan ang `Player.log`.
4. Itinapon ang mensahe dahil sa budget ng network (matutukoy ito bago magpadala gamit ang `Networking.WillMessageBeDropped`).
5. Tumatakbo ang code sa kopya sa client ng manlalarong nakakakita sa prop, kaya nagtatapos agad ang tawag sa pagsusuri ng context ng may-ari.

Nasa [Pag-aayos ng problema](/wasm/troubleshooting/) ang mga posibleng dahilan ng mga problema sa build.

## Gastos bawat frame [#cost-per-frame]

May 2 hanggang 50 ms ang VM ng prop sa bawat tawag mula sa compute bucket na may kapasidad na 500 ms at nadaragdagan ng 50 ms bawat segundo (tingnan ang [Mga limitasyon](/wasm/limits/)). Dahil dumaraan sa host ang bawat tawag sa member ng Unity, pati ang bawat getter ng `RaycastHit`, basahin nang minsan lang ang `hit.point` at itago ang value sa lokal na variable. Gumagawa ng bagong array ang `Physics.OverlapSphere`, `OverlapBox` at `OverlapCapsule` sa bawat tawag. Walang NonAlloc na variant para sa mga overlap, kaya kung maaari, gumamit ng timer upang maiwasang tawagin ang mga ito sa bawat frame. Kung maraming hit ang kailangan sa bawat frame, may binding ang `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` at `CapsuleCastNonAlloc`.

I-cache ang `Camera.main`, `LocalPlayer.PlayerObject` at ang viewpoint, at i-refresh ang mga ito kada isa o dalawang segundo dahil maaaring magbago ang pangunahing camera kapag lumipat ang manlalaro mula desktop patungong VR o pabalik. Nasa [Bilis ng mga WASM script](/wasm/performance/) ang buong paliwanag kung paano sinusukat ang gastos ng pagpapatakbo ng script.

## Mga kaugnay na pahina [#related]

May mga halimbawa ng dapat gawin at iwasan sa [Mga halimbawa sa context ng prop](/wasm/examples/prop/), at mahahanap ang bawat member sa [Saklaw ng mga binding](/wasm/api/bindings-surface/). Nasa [Paggawa ng Script sa Tulong ng AI](/wasm/ai-assisted-authoring/) ang gabay para sa mga assistant na nagsusulat ng code.
