---
title: "WASM-scripts til props"
description: "Funktioner og begrænsninger for WASM-scripts til props i CVR, ejerskab og klienternes kopier, hvad der sker, når spilleren, der spawnede proppen, forlader instansen, samt opskrifter på sigtning, klik, raycasts og synkronisering."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "d621a0ccf0ca"
---

Et propscript kører på alle klienter, der har indlæst proppen og tillader dens scripts (som standard klienterne hos spilleren, der spawnede proppen, og spillerens venner). Scriptet kan udføre fysikforespørgsler, bruge `Camera.main`, spillerens synspunkt, `CVRInput` og `Networking` samt ændre objekter i sin egen prop. Input giver ofte problemer. Læsninger af `UnityEngine.Input` returnerer `0` eller `false` uden en fejl, og spillet sender aldrig `OnMouse*`-hændelser til scripts. Brug `Camera.main` til at sigte med `GetViewPoint()` som reserve, aflæs klik via `CVRInput.InteractRight` (venstre museknap i skrivebordstilstand) og `CVRInput.GripRight` (højre museknap), og behandl kun input i scriptkopien hos spilleren, der spawnede proppen.

Alle oplysninger på siden er kontrolleret mod det aktuelle spilbuild (public-scripting 2026-12-31, build 27800895) og CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarscripts har adgang til samme sæt kald som props, men i det aktuelle spilbuild har avatarscripts ingen ejer. Derfor kaster næsten alle Unity-kald i en avatar en undtagelse (kun `Debug.Log*`, `Object.ToString` og `Object.GetHashCode` virker), og af de øvrige kald virker kun CVR's læsemetoder, `Networking` og `WasmUtils.GetOwnerContext` (se [Scriptets adgang til objekter](/wasm/permissions/)).

## Proppens ejer [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` fortæller hver scriptkopi, hvor den kører.

| Kopi | `GetOwnerContext()` | Tilladte handlinger |
| --- | --- | --- |
| Klienten hos spilleren, der spawnede proppen | `CVRScriptOwnerContext.Self` | Alt, der er beskrevet nedenfor, samt kald forbeholdt ejeren, f.eks. `Prop.Destroy()`. |
| Alle andre klienter | `CVRScriptOwnerContext.Other` | Samme læse- og skriveadgang på klientens egen kopi af proppen. Kald forbeholdt ejeren kaster en undtagelse med `requires Self owner context, this script runs as Other`. |

Alle scriptkopier kører `Start`, `Update` og de øvrige hændelsesmetoder. Hver kopi kan flytte objekter og slå dem til eller fra i sin egen kopi af proppen. Ændringerne forbliver på den pågældende klient, medmindre spillets egen propsynkronisering overfører dem, eller du sender dem via `Networking`. Læs derfor kun input, ændr fælles tilstand og send styrende beskeder fra scriptkopien hos spilleren, der spawnede proppen. Lad de andre kopier følge dens beskeder. `Prop.GetCurrentProp().GetSpawner()` returnerer spilleren, der spawnede proppen, som en `Player`. De andre kopier kan sammenligne denne værdi med afsenderen af en besked.

Ejeren fastlægges, når en kopi indlæses, og ændres aldrig, mens den kører. Det har betydning, når spilleren, der spawnede proppen, forlader instansen.

## Når spilleren, der spawnede proppen, forlader instansen [#when-the-spawner-leaves]

Spillet fjerner en spillers props, når serveren giver besked om det. Hvis en prop stadig er der, efter at spilleren, der spawnede den, har forladt instansen, fortsætter dens øvrige kopier med at køre som `Other`. Ingen kopi overtager ejerskabet, kode, der kræver ejerskab, stopper på alle klienter, og `GetSpawner()` returnerer en spiller, der ved sammenligning med `null` giver lighed. Kopierne modtager stadig `OnPlayerLeft` for spilleren, der spawnede proppen. Brug derfor denne hændelse til at sætte proppen i stå eller skjule betjeningselementer, der ikke længere virker.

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

## Funktioner i props [#what-works-in-a-prop]

Læsemetoder og skrivebeskyttede metoder virker på alle objekter i scenen undtagen prefabassets. Skrivemetoder og metoder, der ændrer objekter, virker kun på objekter i scriptets egen prop og kaster en undtagelse på alle andre. Et kald, der er forbeholdt verdener, kan kompileres og indlæses i en prop, men har ingen virkning. Det returnerer `0`, `false`, en tom værdi eller et objekt, der ikke er `null`, men som fejler, første gang du bruger det, uden at selve kaldet kaster en undtagelse eller skriver til loggen. Se statusmærkerne for de enkelte medlemmer på typesiderne i [Typereferencen](/wasm/api/types/).

| Type | Virker i en prop | Forbeholdt verdener (ingen virkning i en prop) | Ikke tilgængeligt |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle forespørgsler: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` kræver, at begge collidere tilhører proppen. Læsning af `gravity` og de øvrige indstillinger | Ændring af `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (mangler i CCK-modulet, så kompileringen fejler) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Hver læsning kræver et særskilt kald til spillet | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle læsemetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` og de øvrige konverteringer. Skrivemetoder virker kun på kameraer inde i proppen | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Læsning fra alle sceneobjekter (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivning til objekter i proppen (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Værdier og hjælpeobjekter: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` samt `new PhysicMaterial(...)` og en enkelt teksturkonstruktør, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (angiv `false` for `createUninitialized`, da spillet afviser uinitialiserede teksturer) | `new Material(...)`, `new Mesh()`, alle øvrige varianter af `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Disse returnerer et objekt, der ikke er `null`, men heller ikke er et gyldigt objekt | |
| `UnityEngine.Rigidbody` | Læsning fra alle fysiklegemer i scenen, herunder `velocity`, `drag` og `angularDrag`, som spillet omsætter til henholdsvis `linearVelocity`, `linearDamping` og `angularDamping` i Unity 6. Skrivning og `AddForce` på fysiklegemer i proppen | | `linearVelocity`, `linearDamping` og de øvrige navne fra Unity 6 (mangler i CCK-modulet, så kompileringen fejler) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alle Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i proppen | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, alle læsemetoder samt skrivemetoder som `volume`, `pitch`, `spatialBlend` og `spread` på lydkilder i proppen | Ændring af `priority` og `spatialize`. Begge kan læses | `SetSpatializerFloat` (returnerer `false` overalt) |
| `UnityEngine.Input` | | Alle medlemmer. Returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle læsninger: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Se forbeholdene under [CVR-input](/wasm/api/cvr-input/) | Metoderne `Set*` ændrer kun klientens egen kopi | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` og `SetOriginRotation` kaster `NotImplementedException` |
| `CVR.AvatarPoint` | Alle ti læsemetoder (se [CVR-API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` virker kun på klienten hos spilleren, der spawnede proppen | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hændelser | `Start`, `Update`, `FixedUpdate`, trigger- og kollisionshændelser, `OnInputReady` samt spiller- og prophændelser | | Spillet sender aldrig hændelserne `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` og de øvrige `OnMouse*`-hændelser (se [Hændelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer (se [Verdenstilladelser](world-permissions.md#props-and-avatars)) | |

Overbelastningerne med en stråle virker også. Både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` og varianterne med udgangspunkt og retning findes. Alle forespørgsler, der tager `QueryTriggerInteraction` i Unity, accepterer argumentet her og videresender det uændret.

`Player.GetUserId()` afhænger af den aktuelle verden og er derfor udeladt fra tabellen. Metoden returnerer kun de faktiske bruger-id'er, hvis spilleren har givet verdenen tilladelse til at læse dem. Ellers returnerer den et id bestående af nuller.

## Sigtets udgangspunkt og retning [#aim-from-the-players-view]

`Camera.main` virker i props og returnerer spillets hovedkamera, som viser den lokale spillers udsyn. Spillet bruger det til at rette sin egen pointer i skrivebordstilstand, hvor kameraets fremadvektor passerer gennem sigtekorset. Kameraet ligger uden for proppen, så scriptet må læse `transform.position` og `transform.forward`, men forsøg på at ændre kameraet kaster en undtagelse.

Som reserve kan scriptet bruge `LocalPlayer.PlayerObject.GetViewPoint()`, et punkt på avatarens hovedknogle ved dens synsposition. Punktets fremadvektor drejer derfor med hovedknoglen. Uden en humanoid avatar ligger synspunktet 1,6 m over spillerens rodobjekt og peger i rodobjektets fremadretning uden lodret hældning. Brug `Camera.main`, når sigtet skal følge sigtekorset.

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

I skrivebordstilstand knytter spillets standardtastetildelinger venstre museknap til Interact og højre museknap til Grab. De leverer input til `CVRInput.InteractRight` og `CVRInput.GripRight` samt bittene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR kommer værdierne i de samme felter fra aftrækkeren og gribeknappen på højre controller. Alle scripts, også propscripts, modtager nye `CVRInput`-værdier ved hver inputopdatering.

Registrér selv et tryk ved at sammenligne den aktuelle og den forrige inputopdatering. I det aktuelle CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sandt ved enhver ændring. Metoderne kan derfor ikke skelne mellem tryk og slip (se [CVR-input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har intet flag for, om en menu er åben, eller om brugeren skriver. Hvis scriptet skal ignorere klik i en menu, så placér en `CVRParameterStream` i proppen, som skriver `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator, og læs værdierne med `Animator.GetFloat`. Samme parameterstrøm kan også skrive `TriggerRightValue` og `GripRightValue`, der kommer fra samme input som `CVRInput.InteractRight` og `CVRInput.GripRight`. Spillet nulstiller ikke dette input, mens en menu er åben, så et klik i en menu registreres også i `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` har ingen virkning i en prop og returnerer altid `false`.

## Raycasts fra en prop [#raycasting-from-a-prop]

Dette eksempel samler fremgangsmåderne. Kun scriptkopien hos spilleren, der spawnede proppen, behandler input. Sigtet følger spillerens udsyn, og scriptet kontrollerer hver træffer, før det gennemgår objekthierarkiet.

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

Angiv hele typenavnet `UnityEngine.Object` som ovenfor. CCK tilføjer `using System;` og nogle andre navnerum til hvert script under build, så `Object` alene er tvetydigt, og kompileringen fejler.

Kontrollen af adgangsområdet håndterer særlige tilfælde. I det aktuelle spilbuild har alle eksisterende objekter i scenen, også spillere og spillets egne objekter, adgangsområdet `ExternalContent`, så scriptet må læse deres transform. Et prefabasset har adgangsområdet `None`, og alle læsninger fra det kaster en undtagelse. En collider, der er destrueret efter træfferen, beholder sit tidligere adgangsområde ifølge `GetScopeContext`, men næste kald på den kaster en undtagelse (loggen nævner en `NullReferenceException`). `o == null` er sandt for et destrueret objekt, og derfor kontrollerer `Readable` det først. Kontrollen koster ét kald og forhindrer, at en uventet træffer udløser en undtagelse midt i inputbehandlingen. Skrivning kræver stadig `Self`, så kontrollér den bit, før scriptet flytter det ramte objekt eller slår det til eller fra.

Nogle propskabere rapporterer adgangsfejl, når de tilgår transformen for en spiller eller et GameObject, som et raycast har ramt. Det aktuelle spilbuild giver ingen adgangsfejl ved læsning, så kontrollér, om kaldet skrev til objektet, hvis fejlen opstår. Hvis objektet er destrueret siden træfferen, kaster kaldet i stedet en `NullReferenceException`.

## Synkronisering af tilstand for spillere, der kommer senere [#syncing-state-and-late-joiners]

Spillets egen propsynkronisering fungerer uafhængigt af scriptets netværkskommunikation og belaster ikke scriptets budget. Kontrollér med to klienter, at den overfører bevægelser, som scriptet udfører, før du baserer scriptet på den. Hvis de andre spillere skal kunne se proppens placering, kan du også selv sende positionen via `Networking`.

Alle andre beslutninger, scriptet træffer (et valg, et pointtal eller en rækkefølge), forbliver på én klient, indtil scriptet sender dem med `Networking.SendMessage`. Hver spawnet prop har sit eget budget på 8 KB/s vedvarende, 32 KB i korte perioder og en kø på 256 KB, og beskederne når kun frem til kopierne af netop den prop. Tidligere beskeder sendes ikke igen. En klient, der indlæser proppen senere, modtager derfor ingen af de tidligere beskeder. Lad den sene kopi anmode om den aktuelle tilstand i `Start`, og lad scriptkopien hos spilleren, der spawnede proppen, modtage anmodninger og svare afsenderen. [Netværk](networking.md#late-joiners) indeholder et komplet propeksempel, og [Terningekast](/wasm/examples/prop/dice-roller/) viser samme fremgangsmåde i et større script.

## Hvorfor har et kald tilsyneladende ingen virkning? [#why-a-call-silently-does-nothing]

Gennemgå de sandsynlige årsager i rækkefølge.

1. Kontrollér, om kaldet er forbeholdt verdener og derfor ikke har nogen virkning i en prop (`Input`, skrivemetoden for `Physics.gravity`, skrivemetoderne for `AudioSource.priority` og `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), eller om spillet slet ikke tilbyder det (`AudioSource.SetSpatializerFloat`).
2. Kontrollér, om hændelsen overhovedet sendes (`OnMouse*` sendes aldrig).
3. Kontrollér, om skrivemetoden ændrer et objekt uden for proppen. Det kaster en undtagelse, så søg i `Player.log`.
4. Kontrollér, om beskeden blev kasseret på grund af netværksgrænserne (`Networking.WillMessageBeDropped` fortæller det på forhånd).
5. Kontrollér, om koden kører i en kopi, hvor kontrollen af ejerkonteksten afslutter metoden tidligt, eller om spilleren, der spawnede proppen, har forladt instansen, så ingen kopi længere er ejer.

Se [Fejlfinding](/wasm/troubleshooting/) for årsager til fejl under build.

## Tidsforbrug pr. billede [#cost-per-frame]

Et propscript har mellem 2 og 50 ms pr. kald fra en tidspulje på 500 ms, der genopfyldes med 50 ms pr. sekund (se [Grænser](/wasm/limits/)). Hver adgang til et Unity-medlem kræver et kald til spillet, også hver læsemetode på `RaycastHit`. Læs derfor `hit.point` én gang, og gem værdien i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` allokerer et nyt array ved hvert kald og har ingen NonAlloc-variant her. Kør dem derfor med et tidsinterval frem for ved hvert billede, når det er muligt. Hvis scriptet har brug for mange træffere pr. billede, virker `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc`.

Gem referencer til `Camera.main`, `LocalPlayer.PlayerObject` og spillerens synspunkt i cachen, men opdatér dem med et eller to sekunders mellemrum, da hovedkameraet kan skifte, når spilleren skifter mellem skrivebordstilstand og VR. Se også [Ydeevne](/wasm/performance/).

## Test af propscripts [#testing-a-prop-script]

CCK's testtilstand i editoren kører alle scripts som ejeren. Her returnerer `GetOwnerContext()` altid `Self`, så koden til de øvrige kopier aldrig kører. Test disse dele i spillet med den uploadede prop og en anden klient med en anden konto i samme instans. Den anden konto skal være din ven, eller dens Scripts-filter til props skal stå på Show, fordi klienten hos en fremmed spiller med standardfilteret ikke indlæser en kopi af proppens script.

1. Spawn proppen på den første klient, og kontrollér, at kopien på den anden klient følger spilleren, der spawnede proppen.
2. Spawn proppen, før den anden klient kommer ind i instansen, og kontrollér, at den sent indlæste kopi anmoder om tilstanden og modtager den.
3. Forlad instansen med spilleren, der spawnede proppen, mens den anden klient stadig har proppen, hvis dit propscript håndterer denne situation.

Skriv `WasmUtils.GetOwnerContext()` til loggen i `Start` med et mærke, så `Player.log` på hver klient viser, hvilken kopi der kørte.

## Relaterede sider [#related]

[WASM-eksempler i propkontekst](/wasm/examples/prop/) viser, hvilke fremgangsmåder der virker, og hvilke der bør undgås. [Oversigt over bindinger](/wasm/api/bindings-surface/) giver mulighed for at søge i alle medlemmer, [Netværk](networking.md) beskriver beskeder mellem kopierne, og [AI-assisteret scriptudvikling](/wasm/ai-assisted-authoring/) indeholder en introduktion til kodeassistenter.
