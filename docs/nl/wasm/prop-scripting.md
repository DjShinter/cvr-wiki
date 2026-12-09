---
title: "Handleiding voor propscripts"
description: "Beschikbare aanroepen voor CVR WASM-propscripts, met voorbeelden voor richten vanuit het beeld van de speler, invoer, raycasts, logica voor de eigenaar en synchronisatie."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

De proplinker geeft propscripts toegang tot fysicaquery's, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` en `Networking`. Bij het uitlezen van invoer gaat het vaak mis, doordat `UnityEngine.Input` zonder foutmelding `0` of `false` teruggeeft en het spel nooit `OnMouse*`-gebeurtenissen naar scripts stuurt. Gebruik `Camera.main` om te richten, met `GetViewPoint()` als alternatief als de hoofdcamera ontbreekt. Lees invoer uit via `CVRInput.InteractRight` (de linkermuisknop in desktopmodus) en `CVRInput.GripRight` (de rechtermuisknop) en verwerk die alleen als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Het beschreven gedrag is gecontroleerd met de huidige build van het spel (public-scripting, 2026-12-08, build 27217775, de stabiele release 2026.4.0 met scripting) en met CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Omdat avatarscripts dezelfde proplinker gebruiken, geldt de kolom ‘Alleen in werelden’ ook voor avatars. In de huidige build krijgen avatarscripts geen eigenaarscontext, waardoor elk API-element met een toegangscontrole een uitzondering oplevert en uit de kolom ‘Werkt in een prop’ bijna niets bruikbaar is. Die controle geldt voor alle Unity-API-elementen behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Op een avatar werken alleen CVR-getters zonder toegangscontrole, `Networking` en `WasmUtils.GetOwnerContext` (zie de toelichting over eigenaarscontext voor avatars bij [Rechten](/wasm/permissions/)).

## Stubs en toegangscontroles [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registreert de bindings voor props. Voordat de module start, voorziet `WasmScripting.WasmVM` elke import waarvoor de proplinker geen definitie heeft van een lege stub. Die geeft `0`, `false`, een nulvector of een lege tekenreeks terug, of de ruwe handle `0` als de aanroep een object teruggeeft. Omdat de gastmodule alleen handle `-1` als `null` behandelt, lijkt het resultaat een object: het is niet `null`, maar de eerste poging om het te gebruiken mislukt. De stub zelf geeft geen uitzondering en schrijft niets naar het logbestand, waardoor een aanroep die alleen in werelden werkt in een propscript geen zichtbaar effect heeft.

Als voor een API-element wel een binding bestaat maar de toegangscontrole de aanroep weigert, krijgt het script een `WasmAccessDeniedException` en schrijft de host de fout naar `Player.log` (zie [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/)).

## Beschikbare API voor props [#capability-matrix-for-props]

Getters en methoden die alleen lezen, werken op elk object in de scène met scope `Self` of `ExternalContent`. Prefabassets vallen daarbuiten. Setters en methoden die iets wijzigen, werken alleen op objecten in dezelfde prop als het script (scope `Self`). De pagina's in het [typenoverzicht](/wasm/api/types/) tonen per API-element de beschikbaarheidsbadge, als die er is.

| Type | Werkt in een prop | Alleen in werelden (stub in een prop) | Nergens beschikbaar |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle fysicaquery's, waaronder `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision` en `BakeMesh`. `IgnoreCollision` werkt alleen als beide colliders in dezelfde prop als het script staan. Ook `gravity` en de overige instellingen zijn uit te lezen. | De setter van `Physics.gravity` | Aanroepen van `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate` en `SyncTransforms` veroorzaken een compileerfout doordat deze functies in de CCK-module ontbreken. |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2` en `lightmapCoord`. Voor elke getter is één hostaanroep nodig. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle getters en de omzettingsmethoden, waaronder `ScreenPointToRay`, `ViewportPointToRay` en `WorldToScreenPoint`. Setters werken alleen op camera's in dezelfde prop als het script. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` en commandobuffers | `CVR.CVRCamera` (zie [CVR-camera’s](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Leesbewerkingen op elk object in de scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schrijfbewerkingen binnen de prop van het script (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Constructors voor waarde- en hulpobjecten, zoals `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()` en `new NavMeshPath()`. Via de compatibiliteitsimports voor Unity 2022 werken ook `new PhysicMaterial(...)` en de overload van `new Texture2D(...)` met acht argumenten. | `new Material(...)`, `new Mesh()`, alle overige overloads van `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()` en `new GameObject()`. De stub van een constructor geeft een object met handle `0` terug. Dat resultaat is niet null, maar verwijst niet naar een bestaand object. | |
| `UnityEngine.Rigidbody` | Een script kan alle Rigidbody-componenten in de scène uitlezen. Het spel koppelt `velocity`, `drag` en `angularDrag` aan respectievelijk `linearVelocity`, `linearDamping` en `angularDamping` in Unity 6. Schrijven en `AddForce` aanroepen kan alleen op Rigidbody-componenten binnen de prop zelf. | | `linearVelocity`, `linearDamping` en de overige namen uit Unity 6 ontbreken in de CCK-module, waardoor code met die namen niet compileert. |
| `UnityEngine.Animator` | `GetFloat`, `GetBool` en `GetInteger` werken op elke Animator in de scène. `SetFloat`, `SetBool` en `SetTrigger` werken alleen op Animators binnen de prop van het script. | | |
| `UnityEngine.Input` | | Alle API-elementen geven `0`, `false` of een lege tekenreeks terug. | |
| `CVR.CVRInput` | Alle leesbewerkingen, waaronder `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown` en `WasButtonDown` (zie de kanttekeningen bij [CVR-invoer](/wasm/api/cvr-input/)). | Methoden met `Set*` wijzigen alleen de lokale kopie. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Voor `SetOriginPosition` en `SetOriginRotation` bestaat wel een binding, maar een aanroep leidt tot `NotImplementedException`. |
| `CVR.AvatarPoint` | Alle tien getters zijn beschikbaar (zie [CVR-hostfuncties](/wasm/api/cvr-bindings/#avatarpoint)). | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform` en `SetCollisionExcludeLayers`. Op de client van de speler die de prop heeft gespawnd, werkt ook `Destroy`. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-gebeurtenissen | `Start`, `Update`, `FixedUpdate`, trigger- en botsingsgebeurtenissen, `OnInputReady` en gebeurtenissen voor spelers en props | | Het spel stuurt nooit `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` of andere `OnMouse*`-gebeurtenissen naar scripts (zie [Gebeurtenissen](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle API-elementen | |

Zowel de overload `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` als de varianten met een beginpunt en een richting zijn beschikbaar. `Ray` en `RaycastHit` zijn gewone structs die via het lineaire geheugen worden gekopieerd. Als een query in Unity `QueryTriggerInteraction` accepteert, accepteert de WASM-binding deze parameter ook en geeft ze de waarde ongewijzigd door.

## Kijkrichting van de speler [#aim-from-the-players-view]

In props geeft `Camera.main` de hoofdcamera van het spel terug, dus de camera waardoor de lokale speler kijkt. In desktopmodus gebruikt het spel `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`) om de eigen aanwijzer te richten. De voorwaartse vector van de camera loopt in die modus door het richtkruis. Omdat de camera buiten de prop staat, heeft die scope `ExternalContent`. Daardoor kan het script `transform.position` en `transform.forward` uitlezen, terwijl elke schrijfbewerking op de camera een uitzondering oplevert.

Als de hoofdcamera ontbreekt, biedt `LocalPlayer.PlayerObject.GetViewPoint()` een alternatief. De Transform hangt op het kijkpunt van de avatar onder de bone van het hoofd, zodat de voorwaartse vector met die bone meedraait. Of de verticale kanteling precies overeenkomt met die van de desktopcamera, hangt af van de avatar en IK en is niet bevestigd. Zonder humanoïde avatar ligt het kijkpunt 1,6 m boven het hoofdobject van de speler en wijst de vector zonder verticale kanteling recht vooruit in de richting van dat object. Gebruik `Camera.main` als de richting precies met het richtkruis moet samenvallen.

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

## Knopinvoer in desktopmodus en VR [#read-clicks-on-desktop-and-in-vr]

In desktopmodus zijn de linkermuisknop en rechtermuisknop standaard gekoppeld aan respectievelijk Interact en Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, met de acties uit `DesktopControls`). Het spel gebruikt die acties om `CVRInput.InteractRight`, `CVRInput.GripRight` en de bits `CVRButton.InteractRight` en `CVRButton.GripRight` bij te werken. In VR leveren de trekker en de greepknop op de rechtercontroller de invoer voor diezelfde velden. Het spel schrijft `CVRInput` eenmaal per invoerframe naar alle VM's, ook die voor props.

Vergelijk de knopstatus van het huidige frame met die van het vorige om vast te stellen of de knop zojuist is ingedrukt. In de huidige CCK-module geven `WasPressedThisFrame` en `WasReleasedThisFrame` bij elke verandering allebei de waarde true terug, waardoor het verschil tussen indrukken en loslaten verloren gaat (zie [CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` geeft niet aan of er een menu openstaat of de speler aan het typen is. Als het script klikken voor een menu moet negeren, voeg dan aan de prop een `CVRParameterStream` toe die `IsAnyMenuOpen`, `ChatBoxIsTyping` en `GrippedObjectRight` naar een Animator schrijft. Lees die waarden in het script uit met `Animator.GetFloat`. Dezelfde parameterstream kan ook `TriggerRightValue` en `GripRightValue` doorgeven, waarvoor het spel dezelfde velden van de invoerbeheerder uitleest als voor `CVRInput.InteractRight` en `CVRInput.GripRight`. Het is niet bevestigd of het spel deze invoerwaarden al op nul zet zolang een menu de focus heeft.

`UnityEngine.Input.GetMouseButton` heeft in een prop geen effect. Omdat de proplinker geen bindings voor `Input` bevat, geeft deze methode altijd `false` terug.

## Raycasts vanuit een prop [#raycasting-from-a-prop]

De code hieronder brengt deze onderdelen samen. Het script verwerkt invoer alleen op de client van de speler die de prop heeft gespawnd, gebruikt het beeld van de speler om te richten en controleert elke treffer voordat het de hiërarchie doorloopt.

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

De scopecontrole voorkomt fouten in uitzonderingsgevallen. In de huidige build krijgen alle bestaande objecten in de scène, inclusief spelers en spelobjecten met de tag `ABI_INTERNAL_OBJECT`, scope `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), waardoor het script hun Transform kan uitlezen. Een handle met scope `None`, zoals die van een prefabasset, wordt bij elke leesbewerking geweigerd. Als de collider na de treffer is vernietigd, leidt de volgende aanroep op de collider tot `WasmInvalidHandleException` en geeft `GetScopeContext` voor die collider `None` terug. De controle kost één hostaanroep en voorkomt dat een onverwachte treffer de verwerking van invoer met een uitzondering onderbreekt. Voor schrijfbewerkingen blijft scope `Self` vereist. Controleer dat bit voordat het script het geraakte object verplaatst of aan- of uitzet.

De scope-enum van het spel bevat ook `GameInternal` (waarde 4). De huidige build kent die waarde nergens toe en in de versie van de enum in de CCK-module ontbreekt de naam. Sommige makers melden een toegangsfout wanneer het script de Transform aanspreekt van een speler of spelobject dat door een raycast is geraakt. Bij het uitlezen van de Transform treedt die fout in de huidige build niet op. Controleer bij zo'n fout of de aanroep iets wijzigde of het object inmiddels was vernietigd.

## Logica op de client van de eigenaar [#owner-only-logic]

Een propscript draait op iedere client waarop de prop is geladen. `WasmUtils.GetOwnerContext()` geeft `CVRScriptOwnerContext.Self` terug op de client van de speler die de prop heeft gespawnd en `Other` op alle andere clients. Lees alleen invoer uit, verplaats de prop en verstuur berichten die de gedeelde toestand bepalen als de eigenaarscontext `Self` is. Een aanroep van `Prop.Destroy()` wordt op clients met context `Other` altijd geweigerd. [Rechten](/wasm/permissions/) beschrijft alle controles.

## Toestandsynchronisatie voor clients die de prop later laden [#syncing-state-and-late-joiners]

De ingebouwde propsynchronisatie staat los van het netwerkverkeer van het script en gaat dus niet ten koste van het budget van dat script. Uit de code blijkt niet of het spel ook bewegingen synchroniseert als alleen het script het hoofdobject verplaatst. Volgens makers werkt dit als er op de client van de speler die de prop heeft gespawnd ook een `CVRParameterStream` draait. Test die opzet in een instantie voordat het script ervan afhankelijk wordt.

Andere beslissingen van het script, zoals een selectie, een score of een volgorde, blijven lokaal totdat het script ze verstuurt met `Networking.SendMessage`. Voor elke prop-VM geldt een eigen doorlopende verzendsnelheid van 8 KB/s, met een burstbudget van 32 KB en een wachtrij van 256 KB. Omdat de host geen eerdere berichten bewaart, ontvangt een client die de prop later laadt alleen berichten die vanaf dat moment worden verstuurd. Laat de later geladen kopie daarom in `Start` de actuele toestand opvragen bij de speler die de prop heeft gespawnd, zoals in het voorbeeld [Dobbelsteen](/wasm/examples/prop/dice-roller/). [Netwerkcommunicatie](/wasm/networking/#props) geeft de details en beschrijft wanneer berichten zonder melding worden verworpen.

## Waarom heeft een aanroep zonder foutmelding geen effect? [#why-a-call-silently-does-nothing]

Controleer de mogelijke oorzaken in de onderstaande volgorde.

1. Controleer of de aanroep alleen in werelden beschikbaar is en de proplinker er daarom een stub voor gebruikt (`Input`, de setter van `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Ga na of het spel de gebeurtenis doorgeeft (`OnMouse*` wordt nooit verstuurd).
3. Controleer of de setter een object buiten de prop als doel heeft. Dat levert een uitzondering op, die in `Player.log` staat.
4. Ga na of het bericht wegens het netwerkbudget is verworpen. Met `Networking.WillMessageBeDropped` is dat vóór het verzenden te controleren.
5. Ga na of de code draait op de kopie van een andere speler. Op die client beëindigt de eigenaarscontrole de uitvoering voortijdig.

Raadpleeg [Problemen en oplossingen](/wasm/troubleshooting/) als het probleem zich tijdens de build voordoet.

## Kosten per frame [#cost-per-frame]

Een prop-VM krijgt per aanroep 2 tot 50 ms uit een tijdreserve van 500 ms, die met 50 ms per seconde wordt aangevuld (zie [Limieten](/wasm/limits/)). Elk Unity-API-element vereist een hostaanroep, ook elke getter van `RaycastHit`. Lees `hit.point` daarom één keer uit en bewaar de waarde in een lokale variabele. `Physics.OverlapSphere`, `OverlapBox` en `OverlapCapsule` wijzen bij elke aanroep geheugen toe voor een nieuwe array en hebben geen NonAlloc-variant. Gebruik waar mogelijk een timer om deze query's minder vaak dan eenmaal per frame uit te voeren. Voor scripts die veel treffers per frame verwerken, zijn `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` en `CapsuleCastNonAlloc` beschikbaar.

Bewaar `Camera.main`, `LocalPlayer.PlayerObject` en het kijkpunt in de cache, maar haal ze elke één à twee seconden opnieuw op, omdat de hoofdcamera kan veranderen als de speler tussen desktopmodus en VR wisselt. [Prestaties](/wasm/performance/) beschrijft hoe de kosten worden berekend.

## Verwante onderwerpen [#related]

[Voorbeelden voor props](/wasm/examples/prop/) laat zien welke werkwijzen wel en niet werken. [Beschikbare bindings](/wasm/api/bindings-surface/) biedt een doorzoekbaar overzicht van alle API-elementen en [Scriptontwikkeling met AI](/wasm/ai-assisted-authoring/) bevat instructies voor codeassistenten.
