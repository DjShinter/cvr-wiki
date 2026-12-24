---
title: "WASM-scripts til props"
description: "API-adgang for propscripts i ChilloutVR med eksempler på, hvordan du sigter ud fra spillerens udsyn, registrerer klik, udfører raycasts, kører kode på ejerens klient og synkroniserer tilstand."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Propscripts får adgang til fysikforespørgsler, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` og `Networking` gennem proplinkeren. Input giver ofte problemer, fordi læsninger fra `UnityEngine.Input` returnerer `0` eller `false` uden en fejlmeddelelse, og fordi spillet aldrig sender `OnMouse*`-hændelserne til scripts. Brug `Camera.main` til at sigte og `GetViewPoint()` som reserve, hvis kameraet ikke er tilgængeligt. Aflæs klik med `CVRInput.InteractRight` (venstre museknap i skrivebordstilstand) og `CVRInput.GripRight` (højre museknap), og behandl dem kun, når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Oplysningerne på siden er kontrolleret mod det nuværende klientbuild (public-scripting fra 2026-12-08, build 27217775, den stabile udgave 2026.4.0 med scripting) og mod CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarscripts bruger også proplinkeren, så tabellens kolonne for funktioner, der kun er tilgængelige i verdener, gælder også for dem. Næsten ingen af de funktioner, der virker i en prop, virker dog på en avatar. Det nuværende klientbuild giver nemlig ikke avatarscripts en ejerkontekst, så alle medlemmer med adgangskontrol udløser en undtagelse. Af Unitys medlemmer er det kun `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`, der ikke har adgangskontrol. I CVR's API er det kun læsemetoderne uden adgangskontrol samt `Networking` og `WasmUtils.GetOwnerContext`, der virker på avatarer. Se afsnittet om ejerkontekst for avatarer under [Tilladelser og adgangskontrol](/wasm/permissions/).

## Stubbe og afviste kald [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registrerer de bindinger, som props har adgang til. Før modulet starter, indsætter `WasmScripting.WasmVM` en tom stub for hver import, proplinkeren ikke definerer. Stubben nulstiller resultatet og returnerer f.eks. `0`, `false`, en nulvektor eller en tom streng. Hvis kaldet skal returnere et objekt, returnerer stubben den rå reference `0`. Gæsten genkender kun `-1` som `null`, så det returnerede objekt er ikke `null`, selv om første forsøg på at bruge det giver en fejl. Da selve stubben hverken udløser en undtagelse eller skriver til loggen, kan kaldet fra proppen til en funktion, der kun virker i verdener, se ud til slet ikke at have nogen virkning.

Hvis adgangskontrollen afviser et kald til et medlem, der har en binding, udløser kaldet `WasmAccessDeniedException` i scriptet, og værten skriver fejlen til `Player.log`. Se [Fejlfinding i WASM-scripts](/wasm/errors-and-debugging/).

## Funktioner i props [#capability-matrix-for-props]

Læsning omfatter læsemetoder og andre metoder, der ikke ændrer tilstanden. De kan bruges på alle objekter i scenen med adgangsområdet `Self` eller `ExternalContent`, men afviser prefabassets. Skrivning omfatter skrivemetoder og andre metoder, der ændrer tilstanden, og er begrænset til objekter i den prop, som scriptet kører på (adgangsområdet `Self`). Statusmærkerne for de enkelte medlemmer står på deres respektive typesider i [Typereferencen](/wasm/api/types/).

| Type | Virker i en prop | Kun til verdener (stub i en prop) | Uden binding |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle forespørgsler er tilgængelige (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` kræver, at begge collidere ligger i din prop. Du kan læse `gravity` og de øvrige indstillinger | Ændring af `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (mangler i CCK-modulet, så kompileringen fejler) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Hver læsning er et værtskald | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle læsemetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` og de øvrige konverteringer. Skrivemetoder virker kun på kameraer i din prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Læsning på alle sceneobjekter (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivning i din prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Værdier og hjælpeobjekter som `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`. Spillets kompatibilitetsimporter til Unity 2022 giver desuden adgang til `new PhysicMaterial(...)` og overbelastningen af `new Texture2D(...)` med otte argumenter | `new Material(...)`, `new Mesh()`, alle øvrige overbelastninger af `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. En konstruktør med en stub returnerer et objekt med referencen `0`, som hverken er null eller peger på et gyldigt objekt | |
| `UnityEngine.Rigidbody` | Scriptet kan læse fra alle fysiklegemer i scenen. Spillet videresender bl.a. `velocity`, `drag` og `angularDrag` til henholdsvis `linearVelocity`, `linearDamping` og `angularDamping` i Unity 6. Scriptet kan kun skrive værdier og kalde `AddForce` på fysiklegemer i sin egen prop | | `linearVelocity`, `linearDamping` og de øvrige navne fra Unity 6 (de mangler i CCK-modulet, så kompileringen fejler) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alle Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i din prop | | |
| `UnityEngine.Input` | | Alle medlemmer. Returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle læsninger virker (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Se forbeholdene under [CVR-input](/wasm/api/cvr-input/) | `Set*`-metoderne ændrer kun din egen kopi | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` og `SetOriginRotation` er bundet, men udløser `NotImplementedException` |
| `CVR.AvatarPoint` | Alle ti læsemetoder (se [CVR-værtsfunktioner](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` virker kun på klienten hos spilleren, der spawnede proppen | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hændelser | `Start`, `Update`, `FixedUpdate`, trigger- og kollisionshændelser, `OnInputReady` samt spiller- og prophændelser | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` og de øvrige `OnMouse*`-hændelser sendes aldrig (se [Hændelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer | |

Props understøtter både kald med en stråle, f.eks. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, og varianterne med startpunkt og retning som særskilte argumenter. `Ray` og `RaycastHit` er almindelige structs, som kopieres via den lineære hukommelse. Når en forespørgsel i Unity accepterer `QueryTriggerInteraction`, accepterer bindingen det samme argument og sender det videre uændret.

## Sigtets udgangspunkt og retning [#aim-from-the-players-view]

I et propscript returnerer `Camera.main` spillets hovedkamera, som viser den lokale spillers udsyn. I skrivebordstilstand bruger spillet selv `Camera.main` til at styre sin pointer (`ABI_RC.Core.InteractionSystem.ControllerRay`), og kameraets fremadvektor går gennem sigtekorset. Fordi kameraet ligger uden for proppen, har det adgangsområdet `ExternalContent`. Scriptet kan derfor læse `transform.position` og `transform.forward`, men ethvert forsøg på at ændre kameraet udløser en undtagelse.

Som reserve kan du bruge `LocalPlayer.PlayerObject.GetViewPoint()`, som giver en transform ved avatarens synsposition. Den er et underobjekt af hovedknoglen, så dens fremadvektor drejer med hovedet. Det afhænger af avataren og IK, om hovedknoglens lodrette hældning svarer til kameraets i skrivebordstilstand. Det er ikke bekræftet, om de to hældninger stemmer præcist overens. Uden en Humanoid-avatar bruges et punkt 1,6 m over spillerens rodobjekt, hvor fremadvektoren følger rodobjektets retning uden lodret hældning. Brug `Camera.main`, når sigtet skal flugte med sigtekorset.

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

## Registrering af klik i skrivebordstilstand og VR [#read-clicks-on-desktop-and-in-vr]

Som standard bruger spillet i skrivebordstilstand venstre museknap til Interact og højre museknap til Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` med handlingerne fra `DesktopControls`). De to handlinger leverer værdierne til `CVRInput.InteractRight` og `CVRInput.GripRight` samt til bitflagene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR kommer værdierne i de samme felter fra aftrækkeren og grebet på højre controller. Spillet skriver `CVRInput` til hver VM én gang pr. inputopdatering, også til VM'er for props.

Lad scriptet registrere tryk ved at sammenligne værdierne fra den aktuelle inputopdatering med værdierne fra den forrige. I det nuværende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` true, hver gang knappens tilstand ændrer sig, så de kan ikke skelne mellem, at knappen trykkes ned, og at den slippes. Se [CVR-input](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har intet flag, der viser, om en menu er åben, eller om spilleren er ved at skrive. Hvis scriptet skal ignorere klik i en menu, skal du tilføje en `CVRParameterStream` til proppen og sætte den til at skrive `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator. Derefter kan scriptet læse værdierne med `Animator.GetFloat`. Samme komponent kan også skrive `TriggerRightValue` og `GripRightValue`, som spillet læser fra de samme felter i inputsystemet som `CVRInput.InteractRight` og `CVRInput.GripRight`. Det er ikke bekræftet, om spillet allerede nulstiller de inputværdier, mens en menu har fokus.

I et propscript har `UnityEngine.Input.GetMouseButton` ingen virkning, fordi proplinkeren ikke binder nogen medlemmer af `Input`, og kaldet derfor altid returnerer `false`.

## Raycasts fra en prop [#raycasting-from-a-prop]

Eksemplet kombinerer input og sigte i et raycast. Scriptet behandler kun input på den klient, hvor spilleren spawnede proppen, og bruger spillerens udsyn til at sigte. Det kontrollerer hver træffer, inden det slår noget op i hierarkiet.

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

Kontrollen af adgangsområdet beskytter mod de særlige tilfælde, hvor scriptet ikke kan læse det ramte objekt. I det nuværende klientbuild får alle eksisterende sceneobjekter, også spillere og spillets egne objekter med mærket `ABI_INTERNAL_OBJECT`, adgangsområdet `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), så scriptet kan læse deres transform. Alle læsekald afviser derimod referencer med adgangsområdet `None`, f.eks. en reference til et prefabasset. Hvis en collider er blevet destrueret, siden raycastet ramte den, udløser næste kald på den `WasmInvalidHandleException`, og `GetScopeContext` returnerer `None` for den. Kontrollen koster ét værtskald og forhindrer, at en uventet træffer udløser en undtagelse midt i scriptets behandling af input. Skrivning kræver stadig `Self`, så kontrollér det bitflag, inden du flytter det ramte objekt eller slår det til eller fra.

Spillets enumtype for adgangsområder definerer også `GameInternal` (værdi 4), men det nuværende klientbuild tildeler aldrig værdien, og CCK-modulets udgave af enumtypen har ingen betegnelse for den. Nogle udviklere af props har meldt om adgangsfejl, når et script tilgår transformen på en spiller eller et spilobjekt, som et raycast har ramt. Det nuværende klientbuild giver ingen adgangsfejl ved læsning i det tilfælde. Hvis fejlen opstår, så kontrollér, om kaldet forsøgte at skrive, eller om objektet allerede var blevet destrueret.

## Kode på ejerens klient [#owner-only-logic]

Et propscript kører på alle klienter, der har indlæst proppen, men `WasmUtils.GetOwnerContext()` returnerer kun `CVRScriptOwnerContext.Self` hos spilleren, der spawnede den. På alle andre klienter returnerer metoden `Other`. Lad derfor kun scriptet læse input, flytte proppen eller sende beskeder på vegne af den styrende spiller, når værdien er `Self`. Spillet afviser i forvejen kald til `Prop.Destroy()` på klienter med `Other`. Alle kontroller er beskrevet under [Tilladelser og adgangskontrol](/wasm/permissions/).

## Synkronisering af tilstand for spillere, der kommer til senere [#syncing-state-and-late-joiners]

Spillets egen synkronisering af props er uafhængig af scriptets netværkstrafik og belaster derfor ikke scriptets netværksbudget. Koden bekræfter ikke, om spillet synkroniserer rodobjektets bevægelser, når scriptet alene flytter det. Indholdsskabere har dog meldt, at det virker, når proppen også kører en `CVRParameterStream` på klienten hos spilleren, der spawnede den. Afprøv det derfor i en instans, før du regner med, at synkroniseringen virker.

Anden tilstand, som scriptet fastlægger, f.eks. et valg, et pointtal eller en rækkefølge, forbliver lokal, indtil scriptet sender den med `Networking.SendMessage`. Hver prop-VM har sit eget budget med en vedvarende sendehastighed på 8 KB/s, plads til kortvarigt at sende 32 KB og en kø på 256 KB. Da værten ikke gemmer tidligere beskeder, får en klient, der indlæser proppen senere, ingen af de beskeder, der allerede er sendt. Lad scriptet på den nye klient anmode klienten hos spilleren, der spawnede proppen, om den aktuelle tilstand i `Start`, som i eksemplet [Terningekast](/wasm/examples/prop/dice-roller/). [Netværk](/wasm/networking/#props) beskriver budgettet og forklarer, hvornår beskeder kasseres uden varsel.

## Hvorfor har kaldet tilsyneladende ingen virkning? [#why-a-call-silently-does-nothing]

Gennemgå de mulige årsager i rækkefølgen nedenfor.

1. Kontrollér, om kaldet kun virker i verdener, så proplinkeren indsætter en stub (`Input`, skrivemetoden for `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Kontrollér, om scriptet venter på en hændelse, som spillet aldrig sender (`OnMouse*`).
3. Undersøg, om skrivemetoden forsøger at ændre et objekt uden for proppen. I så fald udløser kaldet en undtagelse, som du kan finde i `Player.log`.
4. Undersøg, om netværksbudgettet har fået værten til at kassere beskeden. Brug `Networking.WillMessageBeDropped` til at kontrollere på forhånd, om det vil ske.
5. Kontrollér, om koden kører på en anden spillers kopi af proppen, hvor scriptet afslutter kaldet, så snart det har kontrolleret ejerkonteksten.

Fejl under build er beskrevet under [Fejlfinding](/wasm/troubleshooting/).

## Tidsforbrug pr. billede [#cost-per-frame]

En prop-VM får mellem 2 og 50 ms pr. kald fra en tidspulje på 500 ms, som fyldes op med 50 ms pr. sekund. Se [Grænser](/wasm/limits/). Hver adgang til et Unity-medlem kræver et værtskald, og det gælder også læsemetoderne på `RaycastHit`. Læs derfor `hit.point` én gang, og gem værdien i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` allokerer hver især et nyt array for hvert kald. Da overlapforespørgsler ikke findes i NonAlloc-varianter, kan du om muligt bruge en timer til at køre dem med faste mellemrum frem for ved hvert billede. Hvis scriptet har brug for mange træffere pr. billede, er der bindinger til `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc`.

Gem `Camera.main`, `LocalPlayer.PlayerObject` og synspositionen i cachen, men opdatér dem med et eller to sekunders mellemrum, da spillet kan skifte hovedkamera, når spilleren skifter mellem skrivebordstilstand og VR. [Ydeevne](/wasm/performance/) gennemgår omkostningerne ved de forskellige kald.

## Relaterede sider [#related]

[WASM-eksempler i propkontekst](/wasm/examples/prop/) viser gode fremgangsmåder og almindelige faldgruber. De enkelte medlemmer kan slås op i [Bindingskataloget](/wasm/api/bindings-surface/), og [Scriptudvikling med AI](/wasm/ai-assisted-authoring/) har en introduktion til kodeassistenter.
