---
title: "Handleiding voor propscripts"
description: "De mogelijkheden en beperkingen van CVR WASM-propscripts, het eigenaarschap van een prop, het gedrag van de andere kopieën, wat er gebeurt als de speler die de prop heeft gespawnd vertrekt en voorbeelden voor richten, klikken, raycasts en synchronisatie."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "d621a0ccf0ca"
---

Een propscript draait op elke client waarop de prop is geladen en die uitvoering van het script toestaat (standaard die van de speler die de prop heeft gespawnd en diens vrienden). Het script kan fysicaquery's uitvoeren en heeft toegang tot `Camera.main`, het kijkpunt van de speler, `CVRInput` en `Networking`. Het mag objecten binnen de eigen prop wijzigen. Bij invoer gaat het vaak mis: leesbewerkingen via `UnityEngine.Input` geven zonder foutmelding `0` of `false` terug en het spel stuurt nooit `OnMouse*`-gebeurtenissen naar scripts. Gebruik `Camera.main` om te richten, met `GetViewPoint()` als alternatief. Lees klikken uit via `CVRInput.InteractRight` (de linkermuisknop in desktopmodus) en `CVRInput.GripRight` (de rechtermuisknop) en verwerk de invoer alleen in de kopie van het script op de client van de speler die de prop heeft gespawnd.

Het beschreven gedrag is gecontroleerd met de huidige build van het spel (public-scripting 2026-12-31, build 27800895) en CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Voor avatarscripts zijn dezelfde aanroepen beschikbaar als voor propscripts, maar de huidige build van het spel kent er geen eigenaar aan toe. Daardoor leidt op een avatar vrijwel elke Unity-aanroep tot een uitzondering (alleen `Debug.Log*`, `Object.ToString` en `Object.GetHashCode` werken), en zijn alleen de CVR-getters, `Networking` en `WasmUtils.GetOwnerContext` bruikbaar (zie [Toegang tot objecten vanuit scripts](/wasm/permissions/)).

## Eigenaarschap van een prop [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` geeft voor elke kopie van het script aan op welke client die draait.

| Kopie | `GetOwnerContext()` | Toegestane bewerkingen |
| --- | --- | --- |
| Client van de speler die de prop heeft gespawnd | `CVRScriptOwnerContext.Self` | Alle onderstaande bewerkingen, plus aanroepen die aan de eigenaar zijn voorbehouden, zoals `Prop.Destroy()`. |
| Elke andere client | `CVRScriptOwnerContext.Other` | Dezelfde lees- en schrijfbewerkingen op de eigen kopie van de prop. Aanroepen die aan de eigenaar zijn voorbehouden leiden tot een uitzondering met de melding `requires Self owner context, this script runs as Other`. |

Elke kopie voert `Start`, `Update` en de andere methoden uit en kan de objecten binnen de eigen kopie van de prop verplaatsen of aan- of uitzetten. Deze wijzigingen blijven op die client tenzij de ingebouwde propsynchronisatie van het spel ze doorgeeft of het script ze via `Networking` verstuurt. Lees daarom alleen invoer uit, wijzig de gedeelde toestand en verstuur berichten die deze toestand bepalen op de client van de speler die de prop heeft gespawnd. Laat de andere kopieën de ontvangen wijzigingen overnemen. `Prop.GetCurrentProp().GetSpawner()` geeft de speler die de prop heeft gespawnd terug als `Player`. De andere kopieën vergelijken daarmee de afzender van een bericht.

Het eigenaarschap ligt vast vanaf het moment dat een kopie wordt geladen en verandert tijdens de uitvoering niet meer. Dat is van belang als de speler die de prop heeft gespawnd vertrekt.

## Vertrek van de speler die de prop heeft gespawnd [#when-the-spawner-leaves]

Het spel verwijdert de props van een speler zodra de server daartoe opdracht geeft. Als een prop na het vertrek van die speler nog aanwezig is, blijven de resterende kopieën als `Other` draaien. Geen enkele kopie wordt eigenaar, code die alleen voor de eigenaar bestemd is stopt op alle clients en `GetSpawner()` geeft een speler terug die bij vergelijking gelijk is aan `null`. De kopieën ontvangen wel nog `OnPlayerLeft` met die speler. Gebruik deze gebeurtenis om de prop stil te zetten of bedieningselementen te verbergen die geen effect meer hebben.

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

## Beschikbare API voor props [#what-works-in-a-prop]

Getters en methoden die alleen lezen, werken op elk object in de scène behalve prefabassets. Setters en methoden die iets wijzigen, werken alleen op objecten binnen de eigen prop. Op alle andere objecten leiden ze tot een uitzondering. Een aanroep die alleen voor werelden beschikbaar is, compileert en laadt in een prop maar heeft geen effect. Zo'n aanroep geeft `0`, `false`, een lege waarde of een object terug dat ongelijk is aan `null` maar bij het eerste gebruik tot een fout leidt, zonder uitzondering of logregel bij de aanroep zelf. Raadpleeg de pagina's in het [typenoverzicht](/wasm/api/types/) voor API-elementen met een eigen beschikbaarheidsbadge.

| Type | Werkt in een prop | Alleen in werelden (geen effect in een prop) | Niet beschikbaar |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle query's: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Voor `IgnoreCollision` moeten beide colliders zich in de eigen prop bevinden. Ook `gravity` en de overige instellingen zijn uit te lezen. | Instellen van `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (ontbreken in de CCK-module, waardoor de build niet compileert) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Elk element vereist een afzonderlijke aanroep naar het spel. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle getters, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` en de andere omzettingsmethoden. Setters werken alleen op camera's binnen de eigen prop. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, commandobuffers | `CVR.CVRCamera` (zie [CVR-camera’s](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Leesbewerkingen op elk object in de scène (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Schrijfbewerkingen binnen de eigen prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Waarde- en hulpobjecten: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, plus `new PhysicMaterial(...)` en één constructor voor texturen, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (geef `false` mee voor `createUninitialized`, omdat het spel niet-geïnitialiseerde texturen weigert) | `new Material(...)`, `new Mesh()`, alle overige overloads van `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. De retourwaarde is een object dat ongelijk is aan `null` maar niet naar een bestaand object verwijst. | |
| `UnityEngine.Rigidbody` | Leesbewerkingen op elke Rigidbody in de scène, inclusief `velocity`, `drag` en `angularDrag`, die het spel koppelt aan `linearVelocity`, `linearDamping` en `angularDamping` in Unity 6. Schrijfbewerkingen en `AddForce` op Rigidbody-componenten binnen de eigen prop. | | `linearVelocity`, `linearDamping` en de overige namen uit Unity 6 (ontbreken in de CCK-module, waardoor de build niet compileert) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` op elke Animator in de scène. `SetFloat`, `SetBool`, `SetTrigger` op Animators binnen de eigen prop. | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, alle getters en setters zoals `volume`, `pitch`, `spatialBlend` en `spread` op AudioSource-componenten binnen de eigen prop. | Instellen van `priority` en `spatialize`. Beide zijn wel uit te lezen. | `SetSpatializerFloat` (geeft overal `false` terug) |
| `UnityEngine.Input` | | Alle API-elementen. Geven `0`, `false` of een lege tekenreeks terug. | |
| `CVR.CVRInput` | Alle leesbewerkingen: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Zie de kanttekeningen bij [CVR-invoer](/wasm/api/cvr-input/). | Methoden met `Set*` wijzigen alleen de eigen kopie. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` en `SetOriginRotation` leiden tot `NotImplementedException` |
| `CVR.AvatarPoint` | Alle tien getters (zie [CVR-API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` werkt alleen op de client van de speler die de prop heeft gespawnd. | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-gebeurtenissen | `Start`, `Update`, `FixedUpdate`, triggers, botsingen, `OnInputReady`, gebeurtenissen voor spelers en props | | Het spel verstuurt nooit `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` en de overige `OnMouse*`-gebeurtenissen (zie [Gebeurtenissen](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle API-elementen (zie [Wereldrechten](world-permissions.md#props-and-avatars)) | |

De overloads die een straal accepteren, werken ook. Zowel `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` als de varianten met een beginpunt en richting zijn beschikbaar. Elke query die in Unity `QueryTriggerInteraction` accepteert, doet dat hier ook en geeft de waarde ongewijzigd door.

`Player.GetUserId()` staat niet in de tabel, omdat de retourwaarde van de wereld afhangt. De methode geeft pas echte gebruikers-ID's terug wanneer de wereld waarin het script draait hiervoor toestemming heeft gekregen, en anders een ID dat uitsluitend uit nullen bestaat.

## Kijkrichting van de speler [#aim-from-the-players-view]

`Camera.main` werkt in props en geeft de hoofdcamera van het spel terug, die overeenkomt met het beeld van de lokale speler. Het spel richt er de eigen pointer in desktopmodus mee. In die modus loopt de voorwaartse vector van de camera door het richtkruis. De camera bevindt zich buiten de prop, dus `transform.position` en `transform.forward` zijn uit te lezen, maar elke wijziging leidt tot een uitzondering.

Het alternatief is `LocalPlayer.PlayerObject.GetViewPoint()`, een punt op de bone van het hoofd ter hoogte van het kijkpunt van de avatar. De voorwaartse vector draait dus mee met die bone. Zonder Humanoid-avatar valt het kijkpunt terug op een positie 1,6 m boven het hoofdobject van de speler, gericht in de voorwaartse richting van dat object zonder verticale kanteling. Gebruik `Camera.main` als de richting met het richtkruis moet samenvallen.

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

In desktopmodus koppelt het spel standaard de linkermuisknop aan Interact en de rechtermuisknop aan Grab. Deze acties leveren de waarden voor `CVRInput.InteractRight` en `CVRInput.GripRight` en de bits `CVRButton.InteractRight` en `CVRButton.GripRight`. In VR leveren de trekker en de greepknop op de rechtercontroller de invoer voor dezelfde velden. Elk script, ook een propscript, ontvangt eenmaal per invoerframe nieuwe waarden van `CVRInput`.

Detecteer het indrukken van knoppen door het huidige frame met het vorige te vergelijken. In de huidige CCK-module geven `WasPressedThisFrame` en `WasReleasedThisFrame` bij elke verandering allebei true terug. Ze maken dus geen onderscheid tussen indrukken en loslaten (zie [CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` heeft geen vlag die aangeeft of er een menu openstaat of de speler aan het typen is. Voeg, als het script klikken op een menu moet negeren, een `CVRParameterStream` toe aan de prop die `IsAnyMenuOpen`, `ChatBoxIsTyping` en `GrippedObjectRight` naar een Animator schrijft. Lees die waarden vanuit het script uit met `Animator.GetFloat`. Dezelfde parameterstream kan ook `TriggerRightValue` en `GripRightValue` schrijven, die afkomstig zijn van dezelfde invoer als `CVRInput.InteractRight` en `CVRInput.GripRight`. Het spel zet deze invoerwaarden niet op nul wanneer een menu openstaat, waardoor een klik op een menu ook in `CVRInput.InteractRight` terechtkomt.

`UnityEngine.Input.GetMouseButton` heeft in een prop geen effect en geeft altijd `false` terug.

## Raycasts vanuit een prop [#raycasting-from-a-prop]

Dit voorbeeld combineert de voorgaande onderdelen. Alleen de kopie op de client van de speler die de prop heeft gespawnd verwerkt invoer, het script richt vanuit het beeld van de speler en controleert elke treffer voordat het de hiërarchie doorloopt.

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

Schrijf `UnityEngine.Object` voluit zoals hierboven. Tijdens de build voegt de CCK aan elk script `using System;` en enkele andere naamruimten toe. Met alleen `Object` is niet duidelijk welk type wordt bedoeld en mislukt de build.

De scopecontrole vangt uitzonderlijke situaties op. In de huidige build van het spel geven alle nog bestaande objecten in de scène, inclusief spelers en de objecten van het spel zelf, `ExternalContent` terug. Hun Transform is dus uit te lezen. Een prefabasset geeft `None` terug en elke leesbewerking daarop leidt tot een uitzondering. Als een collider na het vaststellen van de treffer wordt vernietigd, geeft `GetScopeContext` nog de oude scope terug en leidt de volgende aanroep op die collider tot een uitzondering (in het logbestand staat een `NullReferenceException`). Bij een vernietigd object is `o == null` waar. Daarom controleert `Readable` dat eerst. De controle kost één aanroep en voorkomt dat een onverwachte treffer tijdens de verwerking van invoer tot een uitzondering leidt. Schrijfbewerkingen vereisen nog steeds `Self`. Controleer dit bit voordat het script het geraakte object verplaatst of aan- of uitzet.

Sommige makers van props melden toegangsfouten bij het aanspreken van de Transform van een speler of een door een raycast geraakt GameObject. In de huidige build treedt die fout bij leesbewerkingen niet op. Controleer bij zo'n melding of het om een schrijfbewerking ging. Een object dat na de treffer is vernietigd, levert een `NullReferenceException` op.

## Toestandsynchronisatie en later aansluitende spelers [#syncing-state-and-late-joiners]

De ingebouwde propsynchronisatie van het spel staat los van de netwerkcommunicatie van het script en kost het script niets. Controleer met twee clients of die synchronisatie de bewegingen van het script doorgeeft voordat het script ervan afhankelijk wordt. Als andere spelers de positie van de prop moeten zien, kan het script die ook zelf versturen via `Networking`.

Alle andere beslissingen van het script (een selectie, een score, een volgorde) blijven op één client totdat het script ze verstuurt met `Networking.SendMessage`. Elke gespawnde prop heeft een eigen budget van 8 KB/s voor doorlopend verkeer, een burstbudget van 32 KB en een wachtrij van 256 KB. De berichten bereiken alleen de kopieën van die ene gespawnde prop. Eerder verstuurde berichten worden niet opnieuw verstuurd. Een client die de prop later laadt ontvangt niets van wat eerder is verstuurd. Laat de later geladen kopie daarom in `Start` de actuele toestand opvragen bij de speler die de prop heeft gespawnd. Laat diens kopie de verzoeken accepteren en de afzender antwoorden. [Netwerkcommunicatie](networking.md#late-joiners) bevat een volledig propvoorbeeld en [Dobbelsteen](/wasm/examples/prop/dice-roller/) past hetzelfde principe toe in een uitgebreider script.

## Waarom heeft een aanroep zonder foutmelding geen effect? [#why-a-call-silently-does-nothing]

Controleer de waarschijnlijke oorzaken in deze volgorde.

1. Controleer of de aanroep alleen voor werelden beschikbaar is en daarom geen effect heeft in een prop (`Input`, de setter van `Physics.gravity`, de setters van `AudioSource.priority` en `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), of dat het spel de aanroep nergens aanbiedt (`AudioSource.SetSpatializerFloat`).
2. Ga na of het spel de gebeurtenis verstuurt (`OnMouse*` wordt nooit verstuurd).
3. Controleer of de setter een object buiten de eigen prop als doel heeft. Dat leidt tot een uitzondering, dus raadpleeg `Player.log`.
4. Ga na of het bericht vanwege de netwerklimieten is verworpen (met `Networking.WillMessageBeDropped` is dat vooraf te controleren).
5. Controleer of de eigenaarscontrole de code op de betreffende kopie voortijdig beëindigt, of dat de speler die de prop heeft gespawnd is vertrokken en geen enkele kopie nog eigenaar is.

Raadpleeg [Problemen en oplossingen](/wasm/troubleshooting/) voor oorzaken die tijdens de build optreden.

## Kosten per frame [#cost-per-frame]

Een propscript krijgt per aanroep 2 tot 50 ms uit een tijdreserve van 500 ms, die met 50 ms per seconde wordt aangevuld (zie [Limieten](/wasm/limits/)). Elk Unity-API-element vereist een aanroep naar het spel, ook elke getter van `RaycastHit`. Lees `hit.point` daarom één keer uit in een lokale variabele. `Physics.OverlapSphere`, `OverlapBox` en `OverlapCapsule` wijzen bij elke aanroep geheugen toe voor een nieuwe array en hebben hier geen NonAlloc-variant. Voer ze waar mogelijk met een timer uit in plaats van elk frame. Voor veel treffers per frame zijn `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` en `CapsuleCastNonAlloc` beschikbaar.

Bewaar `Camera.main`, `LocalPlayer.PlayerObject` en het kijkpunt voor hergebruik, maar haal ze elke één à twee seconden opnieuw op. De hoofdcamera kan namelijk veranderen wanneer de speler tussen desktopmodus en VR wisselt. Meer informatie staat onder [Prestaties](/wasm/performance/).

## Testprocedure voor propscripts [#testing-a-prop-script]

In de testmodus van de CCK in de editor draait elk script als eigenaar. `GetOwnerContext()` is daar altijd `Self`, waardoor de code voor andere kopieën nooit wordt uitgevoerd. Test die onderdelen in het spel met de geüploade prop en een tweede client met een ander account in dezelfde instantie. Het andere account moet bevriend zijn met het eerste of bij het filter Scripts voor props de instelling Show hebben. Met het standaardfilter laadt de client van een onbekende speler geen kopie van het propscript.

1. Spawn de prop op de eerste client en controleer of de kopie op de tweede client de wijzigingen van de eerste client overneemt.
2. Spawn de prop voordat de tweede client aansluit en controleer of de later geladen kopie de actuele toestand opvraagt en ontvangt.
3. Laat de speler die de prop heeft gespawnd de instantie verlaten terwijl de prop nog op de tweede client geladen is, als het propscript dat vertrek afhandelt.

Schrijf `WasmUtils.GetOwnerContext()` in `Start` met een tag naar het logbestand, zodat in `Player.log` van elke client te zien is om welke kopie het gaat.

## Verwante onderwerpen [#related]

[Voorbeelden voor props](/wasm/examples/prop/) toont welke werkwijzen wel en niet geschikt zijn. [Beschikbare bindings](/wasm/api/bindings-surface/) biedt een doorzoekbaar overzicht van alle API-elementen, [Netwerkcommunicatie](networking.md) behandelt berichten tussen de kopieën en [Scriptontwikkeling met AI](/wasm/ai-assisted-authoring/) bevat instructies voor codeassistenten.
