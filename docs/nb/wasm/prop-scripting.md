---
title: "Veiledning i propskripting"
description: "Hvilke kall et WASM-skript på en prop kan bruke, med eksempler på sikting fra spillerens synspunkt, lesing av knappetrykk, raycast, kode på eierens klient og synkronisering av tilstand."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Propskript får tilgang til fysikkspørringer, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` og `Networking` gjennom proplenkeren. Det er oftest inndata som skaper problemer, fordi lesekall via `UnityEngine.Input` returnerer `0` eller `false` uten feilmelding, og spillet aldri sender `OnMouse*`-hendelser til skriptene. Bruk `Camera.main` til å bestemme sikteretningen, med `GetViewPoint()` som reserve. Les av museknappene med `CVRInput.InteractRight` (venstre museknapp i skrivebordsmodus) og `CVRInput.GripRight` (høyre museknapp), og la skriptet håndtere inndata bare når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Opplysningene på siden er kontrollert mot gjeldende spillbuild (public-scripting fra 2026-12-08, build-ID 27217775, den stabile utgaven 2026.4.0 med skriptstøtte) og CCK 4.0.3-Preview.2-WASM med WASM-modul 0.0.86. Kolonnen «Bare i verdener» gjelder også for avatarskript, siden de bruker samme proplenker. Nesten ingenting i kolonnen «Fungerer på propper» fungerer på en avatar, fordi denne spillbuilden ikke gir avatarskript noen eierkontekst. Dermed kaster hvert medlem med tilgangskontroll et unntak. Det gjelder alle Unity-medlemmer unntatt `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Utover disse unntakene kan avatarskript bare bruke CVRs lesemetoder uten tilgangskontroll, `Networking` og `WasmUtils.GetOwnerContext` (se merknaden om eierkontekst for avatarer under [Tillatelser](/wasm/permissions/)).

## Stubber og tilgangsfeil [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registrerer API-et som er tilgjengelig for propper. Før modulen starter, setter `WasmScripting.WasmVM` inn en tom stub for hver import proplenkeren ikke definerer. Stubben returnerer en nullstilt verdi som `0`, `false`, en nullvektor eller en tom streng, eller det rå håndtaket `0` hvis kallet skal gi et objekt. Gjesten tolker bare håndtaket `-1` som `null`, så et objekt fra en stub er ulikt `null`, og første forsøk på å bruke objektet mislykkes. Stubben selv kaster verken unntak eller skriver til loggen, så et kall som bare er tilgjengelig i verdener, kan se ut til å være virkningsløst på en prop.

Hvis tilgangskontrollen avviser et kall til et medlem med binding, kaster kallet `WasmAccessDeniedException` i skriptet, og verten skriver feilen til `Player.log` (se [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/)).

## Tilgjengelige kall for propper [#capability-matrix-for-props]

Lesekallene i tabellen omfatter både lesemetoder og andre metoder som ikke endrer tilstanden. De godtar alle objekter i scenen unntatt prefab-ressurser (tilgangsområde `Self` eller `ExternalContent`). Skrivekall omfatter settere og andre metoder som endrer tilstanden, og kan bare brukes på objekter i proppen skriptet tilhører (tilgangsområde `Self`). Hvert medlem med eget merke er beskrevet på den aktuelle typesiden i [Typereferanse](/wasm/api/types/).

| Type | Fungerer på propper | Bare i verdener (stubber på propper) | Ingen binding |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle spørringer, blant annet `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision` og `BakeMesh`. `IgnoreCollision` krever at begge colliderne tilhører samme prop som skriptet. Lesing av `gravity` og de øvrige innstillingene er også tilgjengelig | Endring av `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate` og `SyncTransforms` mangler i CCK-modulen, så kall til dem gir kompileringsfeil |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2` og `lightmapCoord`. Hver verdi leses med et eget vertskall | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle lesemetoder og konverteringer som `ScreenPointToRay`, `ViewportPointToRay` og `WorldToScreenPoint`. Settere kan bare brukes på kameraer i samme prop som skriptet | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` og kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lesekall for alle objekter i scenen (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivekall for objekter i samme prop som skriptet (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Verdier og hjelpeobjekter som `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()` og `new NavMeshPath()`. Spillets kompatibilitetsimporter for Unity 2022 gir også tilgang til `new PhysicMaterial(...)` og varianten av `new Texture2D(...)` med åtte argumenter | `new Material(...)`, `new Mesh()`, alle andre varianter av `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()` og `new GameObject()`. Når en stub erstatter konstruktøren, får skriptet et objekt med håndtaket `0`. Objektet er ulikt null selv om håndtaket ikke viser til noe faktisk objekt | |
| `UnityEngine.Rigidbody` | Lesing på alle fysikklegemer i scenen, inkludert `velocity`, `drag` og `angularDrag`, som spillet kobler til `linearVelocity`, `linearDamping` og `angularDamping` i Unity 6. Skriving og kall til `AddForce` på fysikklegemer i din egen prop | | `linearVelocity`, `linearDamping` og de andre Unity 6-navnene. Kode som bruker dem, kompilerer ikke fordi navnene mangler i CCK-modulen |
| `UnityEngine.Animator` | For alle Animator-komponenter i scenen kan skriptet bruke `GetFloat`, `GetBool` og `GetInteger`. For Animator-komponenter i samme prop som skriptet er også `SetFloat`, `SetBool` og `SetTrigger` tilgjengelige | | |
| `UnityEngine.Input` | | Hvert medlem returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle lesekall, blant annet `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown` og `WasButtonDown`. Se merknadene under [CVR Input](/wasm/api/cvr-input/) | `Set*`-metodene endrer bare kopien på egen klient | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn` og `LocalPlayer.CharacterController` | | Både `SetOriginPosition` og `SetOriginRotation` har binding, men kaster `NotImplementedException` |
| `CVR.AvatarPoint` | Samtlige ti lesemetoder (se [Vertsfunksjoner i CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform` og `SetCollisionExcludeLayers`. Bare klienten til spilleren som satte ut proppen, kan bruke `Destroy` | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hendelser | `Start`, `Update`, `FixedUpdate`, trigger- og kollisjonshendelser, `OnInputReady` samt hendelser for spillere og propper | | Spillet sender aldri `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` eller andre `OnMouse*`-hendelser (se [Hendelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer | |

Skriptet kan bruke både den overlastede varianten `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, som tar en stråle, og variantene som tar startpunkt og retning hver for seg. `Ray` og `RaycastHit` er vanlige strukturer som kopieres via lineært minne. Når en spørring i Unity tar `QueryTriggerInteraction`, godtar også WASM-bindingen argumentet og sender det videre uendret.

## Sikting fra spillerens synspunkt [#aim-from-the-players-view]

På propper returnerer bindingen for `Camera.main` spillets hovedkamera, som viser scenen fra den lokale spillerens synspunkt. Spillet bruker `Camera.main` til å sikte med pekeren i skrivebordsmodus (`ABI_RC.Core.InteractionSystem.ControllerRay`), slik at en stråle rett frem fra kameraet går gjennom trådkorset. Siden kameraet ligger utenfor proppen, har det tilgangsområdet `ExternalContent`. Skriptet kan derfor lese `transform.position` og `transform.forward`, mens forsøk på å endre kameraet kaster et unntak.

Som reserve gir `LocalPlayer.PlayerObject.GetViewPoint()` tilgang til en Transform ved avatarens synspunkt. Den er underordnet hodebeinet, så retningen følger hodebeinet. Om hodebeinets helning opp eller ned følger kameraet nøyaktig i skrivebordsmodus, avhenger av avataren og IK. Det er ikke bekreftet at de samsvarer. Hvis spilleren ikke har en humanoid avatar, ligger synspunktet 1,6 m over spillerens rotobjekt og peker rett frem i rotobjektets retning uten helning opp eller ned. Bruk `Camera.main` hvis siktet må stemme nøyaktig med trådkorset.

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

## Knappetrykk i skrivebordsmodus og VR [#read-clicks-on-desktop-and-in-vr]

Med standardbindingene i skrivebordsmodus utløser venstre museknapp Interact og høyre museknapp Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, med handlingene fra `DesktopControls`). Handlingene oppdaterer `CVRInput.InteractRight` og `CVRInput.GripRight` samt bitene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR kommer verdiene i de samme feltene fra avtrekkeren og grepet på høyre kontroller. Spillet skriver `CVRInput` til hver virtuelle maskin én gang per inndatabilde, også til VM-ene for propper.

Sammenlign knappetilstanden i dette bildet med tilstanden i det forrige for å se når knappen trykkes inn. I gjeldende CCK-modul gir både `WasPressedThisFrame` og `WasReleasedThisFrame` sann verdi ved enhver endring, så de skiller ikke mellom at knappen trykkes inn og at den slippes (se [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har ingen flagg som viser om en meny er åpen eller om spilleren skriver. Hvis skriptet skal se bort fra klikk som er ment for en meny, kan du legge til en `CVRParameterStream` i proppen og la den skrive `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator-komponent. Skriptet kan da lese verdiene med `Animator.GetFloat`. Den samme parameterstrømmen kan også skrive `TriggerRightValue` og `GripRightValue`. Spillet henter disse verdiene og `CVRInput.InteractRight` og `CVRInput.GripRight` fra de samme feltene i inndatabehandleren. Det er fortsatt uavklart om spillet allerede nullstiller disse inndataene når en meny har fokus.

På propper er `UnityEngine.Input.GetMouseButton` erstattet med en stub. Proplenkeren binder ingen medlemmer av `Input`, så kallet returnerer alltid `false`.

## Raycast fra en prop [#raycasting-from-a-prop]

Eksemplet viser hvordan delene virker sammen. Bare kopien på klienten til spilleren som satte ut proppen, håndterer inndata, og skriptet sikter fra synspunktet og kontrollerer hvert treff før det følger objekthierarkiet videre.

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

Kontrollen av tilgangsområdet fanger opp uventede treff. I gjeldende spillbuild får alle objekter som finnes i scenen, også spillere og spillets egne objekter merket `ABI_INTERNAL_OBJECT`, tilgangsområdet `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Skriptet kan dermed lese verdiene i Transform på disse objektene. Alle lesekall avviser håndtak med tilgangsområdet `None`, slik som for en prefab-ressurs. Hvis en collider blir ødelagt etter at strålen har truffet den, kaster neste kall på collideren `WasmInvalidHandleException`, og `GetScopeContext` returnerer `None` for den. Kontrollen koster ett vertskall og hindrer at et uventet treff fører til et unntak midt i håndteringen av inndata. Skrivekall krever fortsatt `Self`, så kontroller den biten før skriptet flytter objektet som ble truffet, eller endrer om det er aktivt.

Enumen for tilgangsområder i spillet definerer også `GameInternal` (verdi 4), men gjeldende spillbuild tildeler aldri denne verdien, og CCK-modulens utgave av enumen har ikke noe navn for den. Enkelte innholdsskapere har meldt om tilgangsfeil ved bruk av Transform på en spiller eller et spillobjekt som er truffet av en raycast. Siden lesekall ikke gir denne feilen i gjeldende spillbuild, bør du ved en slik feil sjekke om kallet var et skrivekall eller om objektet allerede var ødelagt.

## Kode for eierens klient [#owner-only-logic]

Et propskript kjører på alle klienter som har lastet inn proppen. `WasmUtils.GetOwnerContext()` returnerer `CVRScriptOwnerContext.Self` bare på klienten til spilleren som satte den ut, og `Other` på alle andre klienter. La derfor skriptet lese inndata, flytte proppen og sende meldinger som fastsetter den delte tilstanden, bare når verdien er `Self`. Spillet avviser uansett `Prop.Destroy()` på klienter med `Other`. Den fullstendige oversikten over tilgangskontroller står under [Tillatelser](/wasm/permissions/).

## Synkronisering av tilstand, også ved senere innlasting [#syncing-state-and-late-joiners]

Spillet synkroniserer propper uavhengig av skriptets nettverkstrafikk, så denne synkroniseringen belaster ikke skriptets budsjett. Det er ikke bekreftet i koden om synkroniseringen fanger opp endringen når det bare er skriptet som flytter rotobjektet. Innholdsskapere melder at det fungerer når proppen også kjører en `CVRParameterStream` på klienten til spilleren som satte den ut. Prøv derfor oppsettet i en instans før du tar det i bruk.

Annen tilstand som skriptet fastsetter, for eksempel et valg, en poengsum eller en rekkefølge, forblir på den lokale klienten til skriptet sender den med `Networking.SendMessage`. Hver VM for en prop har sitt eget nettverksbudsjett med 8 KB/s ved jevn sending, 32 KB ved en sendetopp og en meldingskø på 256 KB. Fordi verten ikke lagrer meldingshistorikk, får en klient som laster inn proppen senere, ingen av meldingene som allerede er sendt. La en slik kopi be spilleren som satte ut proppen, om gjeldende tilstand i `Start`, slik eksemplet [Terningkast](/wasm/examples/prop/dice-roller/) gjør. Du finner detaljene, blant annet reglene for når meldinger forkastes uten varsel, under [Nettverk](/wasm/networking/#props).

## Hvorfor har kallet ingen synlig virkning? [#why-a-call-silently-does-nothing]

Undersøk de mest sannsynlige årsakene i rekkefølgen nedenfor.

1. Sjekk om kallet bare er tilgjengelig i verdener. I så fall bruker proplenkeren en stub (`Input`, setteren for `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Kontroller om koden venter på en hendelse spillet aldri sender (`OnMouse*`).
3. Se etter et unntak i `Player.log`. Hvis setteren prøver å endre et objekt utenfor proppen, kaster den et unntak.
4. Undersøk om nettverksbudsjettet førte til at meldingen ble forkastet (`Networking.WillMessageBeDropped` viser på forhånd om det vil skje).
5. Sjekk om koden kjører på en kopi hos en annen spiller enn den som satte ut proppen. På den kopien avslutter eierkontrollen kallet tidlig.

Feil som oppstår under bygging, er beskrevet under [Feilsøking](/wasm/troubleshooting/).

## Kostnad per bilde [#cost-per-frame]

En VM for en prop får fra 2 til 50 ms per kall fra en beregningspott på 500 ms som fylles opp med 50 ms per sekund (se [Grenser](/wasm/limits/)). Hver bruk av et Unity-medlem innebærer et vertskall, også når skriptet leser en verdi fra `RaycastHit`. Les derfor `hit.point` én gang og ta vare på verdien i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` tildeler minne til en ny tabell ved hvert kall, og overlappsøk har ingen NonAlloc-varianter. Bruk derfor et tidsur til å kjøre søkene med mellomrom hvis skriptet ikke trenger dem for hvert bilde. Hvis du trenger mange treff per bilde, kan du bruke bindingene for `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc`.

Mellomlagre `Camera.main`, `LocalPlayer.PlayerObject` og synspunktet, og oppdater dem med ett til to sekunders mellomrom, siden hovedkameraet kan skifte når spilleren bytter mellom skrivebordsmodus og VR. Se [Ytelse](/wasm/performance/) for en fullstendig oversikt over hva som koster tid.

## Relatert [#related]

[Eksempler for propper](/wasm/examples/prop/) viser både hva som fungerer, og hva du bør unngå. I [bindingsoversikten](/wasm/api/bindings-surface/) kan du søke etter hvert enkelt medlem, og under [Skriptskriving med AI](/wasm/ai-assisted-authoring/) finner du en innføring for kodeassistenter.
