---
title: "Veiledning i rekvisittskripting"
description: "Hvilke kall du kan gjøre fra et CVR WASM-skript på en rekvisitt, og hvordan du sikter fra spillerens synspunkt, leser klikk, gjør strålekast, kjører kode bare hos eieren og synkroniserer tilstand."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Rekvisittskript bruker rekvisittlenkeren, som gir tilgang til fysikkspørringer, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` og `Networking`. Inndata er det som oftest skaper problemer. Lesekall via `UnityEngine.Input` returnerer `0` eller `false` uten feilmelding, og spillet sender aldri `OnMouse*`-hendelser til skriptene. Sikt med `Camera.main` og bruk `GetViewPoint()` som reserve. Les klikk fra `CVRInput.InteractRight` (venstre museknapp i skrivebordsmodus) og `CVRInput.GripRight` (høyre museknapp), og håndter bare inndata når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Alt på denne siden er kontrollert mot det nåværende spillbygget (public-scripting 2026-11-28 (bygg 27001621)) og CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarskript bruker samme rekvisittlenker, så kolonnen for kall som bare fungerer i verdener, gjelder også for dem. Likevel fungerer nesten ingenting i kolonnen «Fungerer på rekvisitter» på en avatar. Avatarskript har ingen eierkontekst i dette spillbygget, så alle medlemmer med tilgangskontroll kaster unntak. Det gjelder alle Unity-medlemmer med unntak av `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. I tillegg til disse Unity-medlemmene fungerer bare CVRs lesemetoder uten tilgangskontroll, `Networking` og `WasmUtils.GetOwnerContext` på avatarer (se merknaden om eierkontekst for avatarer under [Tillatelser](/wasm/permissions/)).

## Hva det betyr at et kall ikke gjør noe

`WasmScripting.BindingManager.BindProp` registrerer API-et for rekvisitter. Før modulen starter, fyller `WasmScripting.WasmVM` ut hver import rekvisittlenkeren ikke definerer, med en tom stub. Den gir en nullstilt returverdi som `0`, `false`, en nullvektor eller en tom streng. Hvis kallet skal returnere et objekt, får du det rå håndtaket `0`. Gjesten behandler bare håndtaket `-1` som `null`, så et objekt fra en stub er ulikt `null` og feiler første gang du bruker det. Stubben kaster ingen unntak og skriver ingenting til loggen. Derfor ser det ut som ingenting skjer når en rekvisitt gjør et kall som bare er tilgjengelig i verdener.

Hvis et medlem er bundet, men stoppes av tilgangskontrollen, kastes `WasmAccessDeniedException` i skriptet ditt, og verten logger feilen i `Player.log` (se [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/)).

## Tilgjengelige kall på rekvisitter

Lesekall i tabellen betyr lesemetoder og skrivebeskyttede metoder. De godtar alle objekter i scenen unntatt prefab-ressurser (tilgangsområde `Self` eller `ExternalContent`). Skrivekall betyr settere og metoder som endrer tilstanden. De godtar bare objekter i din egen rekvisitt (tilgangsområde `Self`). Se sidene for hver type under [Typereferanse](/wasm/api/types/) for å finne medlemmer med eget merke.

| Type | Fungerer på rekvisitter | Bare i verdener (stubber på rekvisitter) | Mangler binding |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle spørringene `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. For `IgnoreCollision` må begge kollidererne ligge i rekvisitten din. Du kan lese `gravity` og de andre innstillingene | Endring av `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (mangler i CCK-modulen, så kompileringen feiler) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Hver av dem krever et vertskall | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle lesemetodene, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` og de andre konverteringene. Du kan bare bruke settere på et kamera i rekvisitten din | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lesekall på alle sceneobjekter (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivekall i rekvisitten din (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Verdier og hjelpeobjekter som `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` | `new Material(...)`, `new Mesh()`, alle varianter av `new Texture2D(...)`, `new PhysicMaterial(...)` (har ikke lenger noen binding), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. En konstruktør som er erstattet med en stub, returnerer et objekt med håndtaket `0`. Verdien er ulik null, men håndtaket viser ikke til noe faktisk objekt | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alle Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i rekvisitten din | | |
| `UnityEngine.Input` | | Alle medlemmer. Returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle lesekall, som `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Se merknadene på siden om [CVR Input](/wasm/api/cvr-input/) | `Set*`-metodene endrer bare din egen kopi | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` og `SetOriginRotation` er bundet, men kaster `NotImplementedException` |
| `CVR.AvatarPoint` | Alle ti lesemetodene (se [Vertsfunksjoner i CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` fungerer bare på klienten til spilleren som satte ut rekvisitten | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hendelser | `Start`, `Update`, `FixedUpdate`, triggerhendelser, kollisjonshendelser, `OnInputReady`, spiller- og rekvisitthendelser | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` og de andre `OnMouse*`-hendelsene sendes aldri (se [Hendelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer | |

Overlastingene som bruker en stråle, fungerer også. Både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` og variantene med startpunkt og retning er tilgjengelige. `Ray` og `RaycastHit` er vanlige strukturer som kopieres via lineært minne. Alle spørringer som tar `QueryTriggerInteraction` i Unity, godtar argumentet her og sender det videre uendret.

## Sikt fra spillerens synspunkt

`Camera.main` er bundet for rekvisitter og returnerer spillets hovedkamera, som viser den lokale spillerens synsfelt. Spillet bruker `Camera.main` til å sikte med pekeren i skrivebordsmodus (`ABI_RC.Core.InteractionSystem.ControllerRay`). I den modusen går kameraets framovervektor gjennom trådkorset. Kameraet ligger utenfor rekvisitten din og har derfor tilgangsområdet `ExternalContent`. Du kan lese `transform.position` og `transform.forward`, men hvis du prøver å endre noe på kameraet, kastes et unntak.

Bruk `LocalPlayer.PlayerObject.GetViewPoint()` som reserve. Det gir en transform som ligger i avatarens synspunkt, med avatarens hodebein som forelder. Framovervektoren følger dermed hodebeinet. Om hodebeinet vipper opp og ned med nøyaktig samme vinkel som skrivebordskameraet, avhenger av avataren og IK. Det er ikke bekreftet. Hvis spilleren ikke har en humanoid avatar, brukes et punkt 1,6 m over spillerens rotobjekt. Det peker rett fram i rotobjektets retning uten å vippe opp eller ned. Bruk `Camera.main` når du må sikte nøyaktig etter trådkorset.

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

## Les klikk i skrivebordsmodus og VR

Med spillets standardbindinger i skrivebordsmodus er venstre museknapp knyttet til Interact og høyre museknapp til Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, med handlingene fra `DesktopControls`). De oppdaterer `CVRInput.InteractRight` og `CVRInput.GripRight` samt bitene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR får de samme feltene verdier fra avtrekkeren og grepet på høyre kontroller. `CVRInput` skrives til hver virtuelle maskin én gang per inndatabilde, også for rekvisitter.

Finn knappetrykk ved å sammenligne det gjeldende bildet med det forrige. I den nåværende CCK-modulen returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sann ved alle endringer. De skiller derfor ikke mellom at knappen trykkes inn og at den slippes (se [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har ingen flagg som forteller om en meny er åpen eller om brukeren skriver. Hvis du må ignorere klikk som er ment for en meny, kan du legge en `CVRParameterStream` i rekvisitten som skriver `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator. Les dem fra skriptet med `Animator.GetFloat`. Den samme parameterstrømmen kan også skrive `TriggerRightValue` og `GripRightValue`, som spillet leser fra de samme feltene i inndatabehandleren som `CVRInput.InteractRight` og `CVRInput.GripRight`. Det er ikke bekreftet om spillet allerede nullstiller disse inndataene når en meny har fokus.

`UnityEngine.Input.GetMouseButton` gjør ingenting på en rekvisitt. Rekvisittlenkeren binder ingen `Input`-medlemmer, så kallet returnerer alltid `false`.

## Strålekast fra en rekvisitt

I dette eksemplet er delene satt sammen. Bare kopien hos spilleren som satte ut rekvisitten, håndterer inndata. Skriptet sikter fra synspunktet og sjekker hvert treff før det går videre i hierarkiet.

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

Sjekken av tilgangsområdet fanger opp uvanlige treff. I det nåværende spillbygget får alle objekter som finnes i scenen, også spillere og spillets egne objekter med merket `ABI_INTERNAL_OBJECT`, tilgangsområdet `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Dermed kan du lese transformen deres. Alle lesekall avviser håndtak med tilgangsområdet `None` (en prefab-ressurs). Hvis en kolliderer blir ødelagt etter at du fikk treffet, kaster neste kall på den `WasmInvalidHandleException`, og `GetScopeContext` returnerer `None` for den. Sjekken koster ett vertskall og hindrer at et uventet treff kaster et unntak midt i koden som håndterer inndata. Skrivekall krever fortsatt `Self`, så sjekk den biten før du flytter eller endrer aktiv tilstand på objektet du traff.

Spillets enum for tilgangsområder har også `GameInternal` (verdi 4). Ingen kodevei i det nåværende spillbygget tildeler denne verdien, og CCK-modulens utgave av enumen har ikke noe navn på den. Noen innholdsskapere har meldt om tilgangsfeil når de bruker transformen til en spiller eller et spillobjekt som ble truffet av et strålekast. Det nåværende spillbygget gir ingen slik feil ved lesekall. Hvis du får den, sjekk om du gjorde et skrivekall eller om objektet allerede var ødelagt.

## Kode som bare kjøres hos eieren

Et rekvisittskript kjører på alle klienter som har lastet inn rekvisitten. `WasmUtils.GetOwnerContext()` returnerer `CVRScriptOwnerContext.Self` hos spilleren som satte ut rekvisitten, og `Other` på alle andre klienter. Les derfor bare inndata, flytt rekvisitten og send meldinger som bestemmer den felles tilstanden når verdien er `Self`. Kallet `Prop.Destroy()` avvises uansett på klienter med `Other`. Du finner alle tilgangskontrollene under [Tillatelser](/wasm/permissions/).

## Synkronisering av tilstand, også for spillere som kommer inn senere

Spillets egen synkronisering av rekvisitter er uavhengig av skriptets nettverkstrafikk og bruker ingenting av skriptets budsjett. Det er ikke bekreftet i koden om synkroniseringen fanger opp at bare skriptet flytter rotobjektet. Innholdsskapere sier at det fungerer når rekvisitten også kjører en `CVRParameterStream` hos spilleren som satte den ut. Prøv det i en instans før du baserer deg på det.

Andre avgjørelser skriptet tar, for eksempel et valg, en poengsum eller en rekkefølge, forblir lokale til du sender dem med `Networking.SendMessage`. Hver virtuelle maskin for en rekvisitt har sitt eget budsjett på 8 KB/s ved jevn sending, 32 KB ved en sendetopp og 256 KB i meldingskø. Verten lagrer ingen meldingshistorikk, så klienter som laster inn rekvisitten senere, får ingen tidligere meldinger. La kopien som lastes inn senere, be spilleren som satte ut rekvisitten, om gjeldende tilstand i `Start`, slik eksemplet [Terningkast](/wasm/examples/prop/dice-roller/) gjør. Se [Nettverk](/wasm/networking/#props) for detaljer og reglene for når meldinger forkastes uten varsel.

## Hvorfor et kall ikke gjør noe

Gå gjennom de vanligste årsakene i denne rekkefølgen.

1. Kallet er bare tilgjengelig i verdener, så rekvisittlenkeren erstatter det med en stub (`Input`, setteren for `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Hendelsen sendes aldri (`OnMouse*`).
3. Setteren prøver å endre et objekt utenfor rekvisitten din. Da kastes et unntak, så se i `Player.log`.
4. Meldingen ble forkastet på grunn av nettverksbudsjettet (`Networking.WillMessageBeDropped` sier fra på forhånd).
5. Koden kjører på en annen spillers kopi, der eierkontrollen avslutter kallet tidlig.

Se [Feilsøking](/wasm/troubleshooting/) for problemer som oppstår under bygging.

## Kostnad per bilde

En virtuell maskin for en rekvisitt får 2 til 50 ms per kall fra en beregningspott på 500 ms som fylles opp med 50 ms per sekund (se [Grenser](/wasm/limits/)). Hvert Unity-medlem krever et vertskall. Det gjelder også hver lesemetode på `RaycastHit`, så les `hit.point` én gang og lagre verdien i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` tildeler minne til en ny tabell for hvert kall. Overlappsøk har ingen NonAlloc-varianter, så kjør dem med et tidsur når du kan, i stedet for for hvert bilde. Hvis du trenger mange treff per bilde, er `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc` bundet.

Mellomlagre `Camera.main`, `LocalPlayer.PlayerObject` og synspunktet, men oppdater dem hvert sekund eller annethvert sekund. Hovedkameraet kan endre seg når spilleren bytter mellom skrivebordsmodus og VR. Hele kostnadsmodellen er beskrevet under [Ytelse](/wasm/performance/).

## Relatert

[Eksempler for rekvisitter](/wasm/examples/prop/) viser hva som fungerer i en rekvisitt. Du kan søke etter alle medlemmer i [bindingsoversikten](/wasm/api/bindings-surface/). [Skriptskriving med AI](/wasm/ai-assisted-authoring/) har en innføring for kodeassistenter.
