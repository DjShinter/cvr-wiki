---
title: "Guide til prop-scripts"
description: "Se, hvilke kald et CVR WASM-prop-script kan bruge, og hvordan du sigter fra spillerens synsvinkel, læser klik, laver raycasts, kører kode hos ejeren og synkroniserer tilstand."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Prop-scripts bruger proplinkeren, som giver adgang til fysikforespørgsler, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` og `Networking`. Input kræver lidt ekstra omtanke. Læsninger fra `UnityEngine.Input` returnerer `0` eller `false` uden fejl, og spillet sender aldrig `OnMouse*`-hændelserne til scripts. Sigt med `Camera.main`, og brug `GetViewPoint()` som reserve. Læs klik fra `CVRInput.InteractRight` (venstre museknap i skrivebordstilstand) og `CVRInput.GripRight` (højre museknap), og behandl kun input, når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Oplysningerne på siden er kontrolleret med det nuværende klientbuild (public-scripting 2026-11-28 (build 27001621)) og CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarscripts bruger samme proplinker, så kolonnen for funktioner, der kun virker i verdener, gælder også for dem. Næsten intet i kolonnen over funktioner, der virker i en prop, virker på en avatar. Det nuværende klientbuild giver nemlig ingen ejerkontekst til avatarscripts, og alle medlemmer med adgangskontrol udløser derfor en undtagelse. Det gælder alle Unity-medlemmer undtagen `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. På avatarer virker kun CVR's læsemetoder uden adgangskontrol samt `Networking` og `WasmUtils.GetOwnerContext` (se afsnittet om ejerkontekst for avatarer under [Tilladelser og adgangskontrol](/wasm/permissions/)).

## Hvad det vil sige, at et kald ikke gør noget

`WasmScripting.BindingManager.BindProp` registrerer API-grænsefladen for props. Inden modulet starter, indsætter `WasmScripting.WasmVM` en tom stub for hver import, som proplinkeren ikke definerer. Stubben returnerer et nulstillet resultat som `0`, `false`, en nulvektor, en tom streng eller den rå reference `0` ved kald, der returnerer et objekt. Gæsten fortolker kun referencen `-1` som `null`, så et objekt fra en stub er ikke `null`, men giver en fejl første gang, du bruger det. Stubben udløser ingen undtagelse og skriver intet i loggen. Derfor ser det ud, som om der ikke skete noget, når en prop kalder en funktion, der kun virker i verdener.

Hvis et bundet medlem afvises af sin adgangskontrol, får du i stedet `WasmAccessDeniedException` i dit script. Værten skriver fejlen i `Player.log` (se [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/)).

## Funktioner i props

I tabellen dækker læsning over læsemetoder og skrivebeskyttede metoder. De accepterer alle objekter i scenen undtagen prefab-assets (adgangsområdet `Self` eller `ExternalContent`). Skrivning dækker over skrivemetoder og metoder, der ændrer tilstand. De accepterer kun objekter i din egen prop (adgangsområdet `Self`). Du kan se statusmærket for det enkelte medlem på dets typeside i [Typereferencen](/wasm/api/types/).

| Type | Virker i en prop | Kun til verdener (stub i en prop) | Uden binding |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle forespørgsler er tilgængelige (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` kræver, at begge collidere ligger i din prop. Du kan læse `gravity` og de øvrige indstillinger | Ændring af `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (mangler i CCK-modulet, så kompileringen fejler) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Hver læsning er et værtskald | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle læsemetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` og de øvrige konverteringer. Skrivemetoder virker kun på kameraer i din prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Læsning på alle sceneobjekter (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivning i din prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Værdier og hjælpeobjekter som `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` | `new Material(...)`, `new Mesh()`, alle varianter af `new Texture2D(...)`, `new PhysicMaterial(...)` (har ikke længere nogen binding), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. En konstruktør med en stub returnerer et objekt med referencen `0`, som hverken er null eller peger på et gyldigt objekt | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alle Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i din prop | | |
| `UnityEngine.Input` | | Alle medlemmer. Returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle læsninger virker (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Se forbeholdene under [CVR-input](/wasm/api/cvr-input/) | `Set*`-metoderne ændrer kun din egen kopi | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` og `SetOriginRotation` er bundet, men udløser `NotImplementedException` |
| `CVR.AvatarPoint` | Alle ti læsemetoder (se [CVR-værtsfunktioner](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` virker kun på klienten hos spilleren, der spawnede proppen | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hændelser | `Start`, `Update`, `FixedUpdate`, trigger- og kollisionshændelser, `OnInputReady` samt spiller- og prophændelser | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` og de øvrige `OnMouse*`-hændelser sendes aldrig (se [Hændelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer | |

Overloads med en stråle virker også. Du kan bruge både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` og varianterne med startpunkt og retning. `Ray` og `RaycastHit` er almindelige structs, der kopieres gennem den lineære hukommelse. Alle forespørgsler, der tager `QueryTriggerInteraction` i Unity, accepterer også argumentet her og sender det videre uændret.

## Sigt fra spillerens synspunkt

`Camera.main` er bundet for props og returnerer spillets hovedkamera, som viser scenen fra den lokale spillers synspunkt. Spillet bruger selv `Camera.main` til at sigte med markøren i skrivebordstilstand (`ABI_RC.Core.InteractionSystem.ControllerRay`). Her går kameraets fremadvektor gennem sigtekorset. Kameraet ligger uden for din prop og har derfor adgangsområdet `ExternalContent`. Du kan læse `transform.position` og `transform.forward`, men forsøg på at ændre kameraet udløser en undtagelse.

Som reserve kan du bruge `LocalPlayer.PlayerObject.GetViewPoint()`. Den giver en transform ved avatarens synspunkt, som ligger under avatarens hovedknogle i hierarkiet. Fremadvektoren følger derfor hovedknoglens rotation. Om hovedknoglens lodrette hældning følger skrivebordskameraet præcist, afhænger af avataren og IK og er ikke bekræftet. Uden en Humanoid-avatar ligger synspunktet 1,6 m over spillerens rodobjekt og peger lige frem i rodobjektets retning uden lodret hældning. Brug `Camera.main`, når sigtet skal følge sigtekorset.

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

## Læs klik i skrivebordstilstand og VR

I skrivebordstilstand knytter spillets standardindstillinger venstre museknap til Interact og højre museknap til Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` med handlingerne fra `DesktopControls`). De udfylder `CVRInput.InteractRight` og `CVRInput.GripRight` samt bitflagene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR kommer de samme værdier fra aftrækkeren og grebet på højre controller. `CVRInput` skrives til hver VM én gang pr. inputopdatering, også for props.

Registrer selv tryk ved at sammenligne den aktuelle inputopdatering med den forrige. I det nuværende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` true ved enhver ændring. De kan derfor ikke skelne mellem tryk og slip (se [CVR-input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har ingen flag for, om en menu er åben, eller spilleren er ved at skrive. Hvis du vil ignorere klik, der er beregnet til en menu, skal du sætte en `CVRParameterStream` i proppen, der skriver `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator. Læs så værdierne fra scriptet med `Animator.GetFloat`. Samme parameterstrøm kan også skrive `TriggerRightValue` og `GripRightValue`. Spillet læser dem fra de samme felter i inputsystemet som `CVRInput.InteractRight` og `CVRInput.GripRight`. Det er ikke bekræftet, om spillet allerede nulstiller værdierne, mens en menu har fokus.

`UnityEngine.Input.GetMouseButton` gør intet i en prop. Proplinkeren binder ingen `Input`-medlemmer, så kaldet returnerer altid `false`.

## Lav raycasts fra en prop

Her bruges delene sammen. Kun kopien hos spilleren, der spawnede proppen, behandler input. Sigtet følger spillerens blikretning, og hver træffer kontrolleres, før scriptet går videre i hierarkiet.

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

Kontrollen af adgangsområdet tager højde for særlige tilfælde. I det nuværende klientbuild får alle eksisterende sceneobjekter, inklusive spillere og spillets egne objekter med mærket `ABI_INTERNAL_OBJECT`, adgangsområdet `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Deres transform kan derfor læses. En reference med adgangsområdet `None`, f.eks. til et prefab-asset, bliver afvist ved alle læsninger. Hvis en collider er blevet destrueret efter træfferen, udløser næste kald på den `WasmInvalidHandleException`, og `GetScopeContext` returnerer `None` for den. Kontrollen koster ét værtskald og forhindrer en undtagelse midt i inputkoden, hvis du rammer noget uventet. Skrivning kræver stadig `Self`, så tjek det bitflag, før du flytter det ramte objekt eller slår det til eller fra.

Spillets enumtype for adgangsområder definerer også `GameInternal` (værdien 4). Den tildeles ingen steder i det nuværende klientbuild, og CCK-modulets kopi af enumtypen har intet navn for den. Nogle indholdsskabere oplever adgangsfejl, når de bruger transformen for en spiller eller et spilobjekt, som et raycast ramte. Det nuværende klientbuild giver ikke den fejl ved læsning. Hvis du ser den, så tjek, om du forsøgte at skrive, eller om objektet allerede var destrueret.

## Kode, der kun kører hos ejeren

Et prop-script kører på alle klienter, der har indlæst proppen. `WasmUtils.GetOwnerContext()` returnerer `CVRScriptOwnerContext.Self` på klienten hos spilleren, der spawnede proppen, og `Other` på alle andre klienter. Læs derfor kun input, flyt kun proppen, og send kun beskeder på vegne af den styrende spiller, når værdien er `Self`. Kald til `Prop.Destroy()` afvises også på klienter med `Other`. Se alle kontroller under [Tilladelser og adgangskontrol](/wasm/permissions/).

## Synkroniser tilstand for spillere, der kommer senere

Spillets egen synkronisering af props kører uafhængigt af scriptets netværkstrafik og bruger intet af scriptets budget. Det er ikke bekræftet i koden, om synkroniseringen opfanger bevægelser af rodobjektet, når kun dit script flytter det. Indholdsskabere oplever, at det virker, når proppen også kører en `CVRParameterStream` hos spilleren, der spawnede den. Test det derfor i en instans, før du regner med det.

Alt andet, dit script bestemmer, f.eks. et valg, et pointtal eller en rækkefølge, bliver lokalt, indtil du sender det med `Networking.SendMessage`. Hver prop-VM har sit eget budget på 8 KB/s over tid, 32 KB ved kortvarig spidsbelastning og en kø på 256 KB. Værten gemmer ingen historik, så en klient, der indlæser proppen senere, får ingen af de tidligere beskeder. Lad den nye kopi bede spilleren, der spawnede proppen, om den aktuelle tilstand i `Start`, som i eksemplet [Terningekast](/wasm/examples/prop/dice-roller/). Se detaljer og regler for, hvornår beskeder kasseres uden varsel, under [Netværk](/wasm/networking/#props).

## Hvorfor et kald ikke giver noget synligt resultat

Gennemgå de sandsynlige årsager i denne rækkefølge.

1. Kaldet virker kun i verdener, så proplinkeren bruger en stub (`Input`, skrivemetoden for `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Hændelsen sendes aldrig (`OnMouse*`).
3. Skrivemetoden har et mål uden for din prop og udløser en undtagelse. Se efter den i `Player.log`.
4. Beskeden blev kasseret på grund af netværksbudgettet. Det kan du tjekke på forhånd med `Networking.WillMessageBeDropped`.
5. Koden kører på en anden spillers kopi af proppen og afsluttes tidligt ved kontrollen af ejerkonteksten.

Se [Fejlfinding](/wasm/troubleshooting/) for fejl, der opstår under build.

## Tidsforbrug pr. billede

En prop-VM får 2 til 50 ms pr. kald fra en tidspulje på 500 ms, der fyldes op med 50 ms pr. sekund (se [Grænser](/wasm/limits/)). Hvert Unity-medlem koster et værtskald, også hver læsemetode på `RaycastHit`. Læs derfor `hit.point` én gang og gem værdien i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` allokerer et nyt array ved hvert kald. Overlapforespørgsler har ingen NonAlloc-varianter, så kør dem med faste mellemrum, når det er muligt, frem for ved hvert billede. Hvis du har brug for mange træffere pr. billede, kan du bruge `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc`, som alle er bundet.

Gem `Camera.main`, `LocalPlayer.PlayerObject` og synspunktet i cachen, men opdater dem en gang i sekundet eller hvert andet sekund. Hovedkameraet kan nemlig skifte, når spilleren skifter mellem skrivebordstilstand og VR. [Ydeevne](/wasm/performance/) gennemgår, hvad de forskellige kald koster.

## Relateret

[Eksempler i propkontekst](/wasm/examples/prop/) viser, hvad der virker i props, og hvad du skal undgå. I [Bindingskataloget](/wasm/api/bindings-surface/) kan du søge efter hvert medlem, og [Skriv scripts med AI](/wasm/ai-assisted-authoring/) har en introduktion til kodeassistenter.
