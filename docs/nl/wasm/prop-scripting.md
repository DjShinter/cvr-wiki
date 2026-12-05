---
title: "Handleiding voor propscripts"
description: "Welke aanroepen werken in een CVR WASM-propscript, met voorbeelden voor richten vanuit het beeld van de speler, klikken uitlezen, raycasts, logica voor de eigenaar en synchronisatie."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Propscripts gebruiken de proplinker voor fysicaquery's, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` en `Networking`. Invoer uitlezen is vaak waar het misgaat. Aanroepen van `UnityEngine.Input` geven zonder foutmelding `0` of `false` terug, en het spel stuurt geen `OnMouse*`-gebeurtenissen naar scripts. Richt met `Camera.main` en gebruik `GetViewPoint()` als reserve. Lees klikken uit via `CVRInput.InteractRight` (linkermuisknop op desktop) en `CVRInput.GripRight` (rechtermuisknop). Verwerk de invoer alleen als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Alles op deze pagina is gecontroleerd met de huidige build van het spel (public-scripting 2026-11-28 (build 27001621)) en CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Avatarscripts gebruiken dezelfde proplinker, dus de kolom "Alleen in werelden" geldt ook voor avatars. Bijna niets uit de kolom "Werkt in een prop" werkt op een avatar. In de huidige build van het spel krijgen avatarscripts geen eigenaarscontext, waardoor elk lid met een toegangscontrole daar een uitzondering oplevert. Dat geldt voor alle Unity-leden behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Op avatars werken alleen CVR-getters zonder toegangscontrole, `Networking` en `WasmUtils.GetOwnerContext` (zie de toelichting over eigenaarschap van avatars bij [Rechten](/wasm/permissions/)).

## Wat "doet niets" betekent

`WasmScripting.BindingManager.BindProp` registreert de bindings voor props. Vóór de module start, vult `WasmScripting.WasmVM` elke import die de proplinker niet definieert met een lege stub. Die geeft een nulwaarde terug, zoals `0`, `false`, een nulvector, een lege tekenreeks of de ruwe handle `0` bij een aanroep die een object teruggeeft. De gastmodule behandelt alleen handle `-1` als `null`. Een object dat uit een stub komt, is dus niet `null`, maar zodra je het gebruikt, mislukt de aanroep. De stub zelf werpt geen uitzondering op en schrijft niets naar het logbestand. Daardoor lijkt het alsof er niets gebeurt als je vanuit een prop iets aanroept dat alleen in werelden werkt.

Als er wel een binding bestaat maar de toegangscontrole het lid afwijst, krijgt je script een `WasmAccessDeniedException`. De host schrijft de fout naar `Player.log` (zie [Compileerfouten en debuggen](/wasm/errors-and-debugging/)).

## Wat er werkt in props

Met lezen bedoelen we in deze tabel getters en alleen-lezenmethoden. Die accepteren elk object in de scène behalve prefabassets (scope `Self` of `ExternalContent`). Met schrijven bedoelen we setters en methoden die iets wijzigen. Die accepteren alleen objecten in je eigen prop (scope `Self`). Wil je weten wat het label bij een afzonderlijk lid betekent, zoek dan de pagina van dat type op in het [typenoverzicht](/wasm/api/types/).

| Type | Werkt in een prop | Alleen in werelden (stub in een prop) | Nergens een binding |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle query's. Dat zijn `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision` en `BakeMesh`. Voor `IgnoreCollision` moeten beide colliders in je prop zitten. Je kunt `gravity` en de andere instellingen uitlezen. | `Physics.gravity` instellen | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate` en `SyncTransforms` ontbreken in de CCK-module en leveren bij het bouwen een compileerfout op. |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2` en `lightmapCoord`. Elk ervan kost één hostaanroep. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle getters, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` en de andere omzettingen. Setters werken alleen op een camera in je prop. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` en commandobuffers | `CVR.CVRCamera` (zie [CVR-camera’s](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lezen op elk object in de scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schrijven op objecten in je prop (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Waarde- en hulpobjecten, zoals `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()` en `new NavMeshPath()`. | `new Material(...)`, `new Mesh()`, alle varianten van `new Texture2D(...)`, `new PhysicMaterial(...)` (heeft inmiddels nergens meer een binding), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()` en `new GameObject()`. Een stub voor een constructor geeft een object met handle `0` terug. Die waarde is niet null, maar verwijst ook niet naar een echt object. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` en `GetInteger` op elke Animator in de scène. `SetFloat`, `SetBool` en `SetTrigger` op Animators in je prop. | | |
| `UnityEngine.Input` | | Elk lid geeft `0`, `false` of een lege tekenreeks terug. | |
| `CVR.CVRInput` | Alle aanroepen om invoer uit te lezen, waaronder `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown` en `WasButtonDown`. Zie de kanttekeningen bij [CVR-invoer](/wasm/api/cvr-input/). | Methoden met `Set*` wijzigen alleen je eigen kopie. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` en `SetOriginRotation` hebben een binding, maar werpen `NotImplementedException` op. |
| `CVR.AvatarPoint` | Alle tien getters (zie [CVR-hostfuncties](/wasm/api/cvr-bindings/#avatarpoint)). | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` werkt alleen op de client van de speler die de prop heeft gespawnd. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-gebeurtenissen | `Start`, `Update`, `FixedUpdate`, triggergebeurtenissen, botsingsgebeurtenissen en `OnInputReady` en gebeurtenissen voor spelers en props | | Het spel stuurt `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` en de andere `OnMouse*`-gebeurtenissen nooit door (zie [Gebeurtenissen](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle leden | |

Ook de overloads met een straal werken. Zowel `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` als de varianten met een beginpunt en richting zijn beschikbaar. `Ray` en `RaycastHit` zijn gewone structs die via het lineaire geheugen worden gekopieerd. Elke query die in Unity `QueryTriggerInteraction` accepteert, accepteert die ook hier en geeft de waarde ongewijzigd door.

## Richten vanuit het beeld van de speler

`Camera.main` heeft een binding voor props en geeft de hoofdcamera van het spel terug. Dat is de camera waardoor de lokale speler kijkt. Het spel richt zijn eigen aanwijzer op desktop met `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). Op desktop wijst de voorwaartse vector van die camera door het richtkruis. De camera staat buiten je prop en heeft dus scope `ExternalContent`. Je kunt `transform.position` en `transform.forward` lezen. Als je iets op die camera probeert in te stellen, krijg je een uitzondering.

Als alternatief gebruik je `LocalPlayer.PlayerObject.GetViewPoint()`. Die transform hangt onder de hoofdbone van de avatar, op de plek van het kijkpunt. De voorwaartse vector draait daardoor mee met het hoofd. Of de verticale kijkhoek van het hoofd precies gelijk is aan die van de desktopcamera hangt af van de avatar en IK en is niet bevestigd. Zonder humanoïde avatar valt het kijkpunt terug op een plek 1,6 m boven het hoofdobject van de speler. Het wijst dan recht vooruit in de richting van het hoofdobject, zonder verticale kanteling. Gebruik `Camera.main` als je precies door het richtkruis wilt richten.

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

## Klikken uitlezen op desktop en in VR

Met de standaardinstellingen op desktop gebruikt het spel de linkermuisknop voor Interact en de rechtermuisknop voor Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, met de acties uit `DesktopControls`). Daarmee vult het spel `CVRInput.InteractRight` en `CVRInput.GripRight` en zet het de bits `CVRButton.InteractRight` en `CVRButton.GripRight`. In VR komen dezelfde velden van de trekker en de greepknop op de rechtercontroller. Het spel schrijft `CVRInput` eenmaal per invoerframe naar elke VM, ook naar VM's van props.

Bepaal of de knop net is ingedrukt door het huidige frame met het vorige te vergelijken. In de huidige CCK-module geven `WasPressedThisFrame` en `WasReleasedThisFrame` allebei true terug bij elke verandering. Je kunt er dus geen onderscheid mee maken tussen indrukken en loslaten (zie [CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` heeft geen vlag die aangeeft of er een menu openstaat of de speler aan het typen is. Wil je klikken voor een menu negeren, zet dan een `CVRParameterStream` in je prop die `IsAnyMenuOpen`, `ChatBoxIsTyping` en `GrippedObjectRight` naar een Animator schrijft. Lees die waarden in je script uit met `Animator.GetFloat`. Dezelfde parameterstream kan ook `TriggerRightValue` en `GripRightValue` schrijven. Het spel leest die uit dezelfde velden van het invoerbeheer als `CVRInput.InteractRight` en `CVRInput.GripRight`. Het is niet bevestigd of het spel die invoer zelf al op nul zet terwijl een menu de focus heeft.

`UnityEngine.Input.GetMouseButton` doet niets in een prop. De proplinker heeft geen bindings voor leden van `Input`, dus de methode geeft altijd `false` terug.

## Raycasts vanuit een prop

In dit voorbeeld wordt de invoer alleen verwerkt op de client van de speler die de prop heeft gespawnd. De richtrichting volgt het beeld van de speler. Het script controleert elke treffer voordat het de hiërarchie doorloopt.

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

De scopecontrole vangt uitzonderingsgevallen op. In de huidige build van het spel vallen alle bestaande objecten in de scène, inclusief spelers en spelobjecten met de tag `ABI_INTERNAL_OBJECT`, onder scope `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Je mag hun transform dus uitlezen. Een handle met scope `None` (een prefabasset) wordt bij elke leespoging geweigerd. Als een collider na de treffer is vernietigd, werpt de volgende aanroep erop een `WasmInvalidHandleException` op. `GetScopeContext` geeft voor die collider `None` terug. De controle kost één hostaanroep en voorkomt dat een onverwachte treffer je invoercode met een uitzondering onderbreekt. Voor schrijven heb je nog steeds scope `Self` nodig. Controleer dat bit dus voordat je het geraakte object verplaatst, aanzet of uitzet.

De scope-enum van het spel bevat ook `GameInternal` (waarde 4), maar de huidige build kent die waarde nergens toe. In de kopie van de enum in de CCK-module ontbreekt de naam. Sommige makers krijgen naar eigen zeggen een toegangsfout wanneer ze via een raycast bij de transform van een speler of een spelobject komen. In de huidige build treedt die fout bij lezen niet op. Krijg je de fout toch, controleer dan of je iets probeerde te wijzigen of dat het object intussen was vernietigd.

## Logica die alleen de eigenaar uitvoert

Een propscript draait op elke client die de prop geladen heeft. `WasmUtils.GetOwnerContext()` geeft op de client van de speler die de prop heeft gespawnd `CVRScriptOwnerContext.Self` terug en overal elders `Other`. Lees dus alleen invoer uit, verplaats de prop en verstuur berichten die de toestand bepalen als de context `Self` is. Een aanroep van `Prop.Destroy()` wordt op clients met context `Other` sowieso geweigerd. In [Rechten](/wasm/permissions/) vind je alle controles.

## Toestand synchroniseren voor spelers die later aansluiten

De ingebouwde synchronisatie van props staat los van het netwerkverkeer van scripts en kost je script niets. Uit de code blijkt niet of die synchronisatie ook een hoofdobject oppikt dat alleen door je script wordt verplaatst. Volgens makers werkt dat als op de client van de speler die de prop heeft gespawnd ook een `CVRParameterStream` draait. Test het in een instantie voordat je erop vertrouwt.

Alles wat je script verder beslist, zoals een selectie, score of volgorde, blijft lokaal totdat je het met `Networking.SendMessage` verstuurt. Elke prop-VM heeft een eigen budget van 8 KB/s doorlopend, een burstbudget van 32 KB en een wachtrij van 256 KB. De host bewaart geen geschiedenis. Een client die de prop later laadt, ontvangt dus niets wat eerder is verstuurd. Laat die kopie in `Start` de huidige toestand opvragen bij de speler die de prop heeft gespawnd, zoals in [Dobbelsteen](/wasm/examples/prop/dice-roller/). In [Netwerkcommunicatie](/wasm/networking/#props) lees je de details en wanneer berichten zonder melding wegvallen.

## Waarom een aanroep zonder foutmelding niets doet

Loop de waarschijnlijke oorzaken in deze volgorde na.

1. De aanroep is alleen beschikbaar in werelden. De proplinker gebruikt er een stub voor (`Input`, de setter van `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Het spel stuurt de gebeurtenis nooit door (`OnMouse*`).
3. De setter is gericht op een object buiten je prop. Dat levert een uitzondering op, dus kijk in `Player.log`.
4. Het bericht is door het netwerkbudget weggevallen. Met `Networking.WillMessageBeDropped` kun je dat vooraf controleren.
5. De code draait op de kopie van een andere speler. De uitvoering stopt dan bij de eigenaarscontrole.

Zie [Problemen oplossen](/wasm/troubleshooting/) voor oorzaken tijdens de build.

## Kosten per frame

Een prop-VM krijgt per aanroep 2 tot 50 ms uit een tijdreserve van 500 ms. Die wordt aangevuld met 50 ms per seconde (zie [Limieten](/wasm/limits/)). Elk Unity-lid kost een hostaanroep, ook elke getter op `RaycastHit`. Lees `hit.point` dus één keer uit en bewaar de waarde in een lokale variabele. `Physics.OverlapSphere`, `OverlapBox` en `OverlapCapsule` wijzen bij elke aanroep geheugen toe voor een nieuwe array. Voor overlapquery's is er geen NonAlloc-variant. Gebruik daarom waar mogelijk een timer om ze minder vaak dan elk frame uit te voeren. Als je veel treffers per frame nodig hebt, zijn er bindings voor `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` en `CapsuleCastNonAlloc`.

Bewaar `Camera.main`, `LocalPlayer.PlayerObject` en het kijkpunt in de cache en haal ze elke één à twee seconden opnieuw op. De hoofdcamera kan namelijk veranderen als de speler wisselt tussen desktop en VR. In [Prestaties](/wasm/performance/) lees je hoe de kosten worden berekend.

## Zie ook

In [Voorbeelden voor props](/wasm/examples/prop/) zie je welke aanpak wel en niet werkt. Bij [Beschikbare bindings](/wasm/api/bindings-surface/) kun je elk lid opzoeken, en [Scripts schrijven met AI](/wasm/ai-assisted-authoring/) bevat instructies voor AI-assistenten.
