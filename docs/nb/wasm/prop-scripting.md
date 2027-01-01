---
title: "Veiledning i propskripting"
description: "WASM-propskript i CVR: muligheter, eierskap, følger når spilleren som satte ut proppen, går, og eksempler på sikting, klikk, raycasts og synkronisering."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

Et propskript kjører på alle klienter som har lastet inn proppen og tillater at skriptene kjører (som standard hos spilleren som satte den ut, og spillerens venner). Skriptet kan bruke fysikkspørringer, `Camera.main`, spillerens synspunkt, `CVRInput` og `Networking`, og kan endre objekter i sin egen prop. Det er særlig inndata som kan by på problemer. Lesekall til `UnityEngine.Input` returnerer `0` eller `false` uten feilmelding, og spillet sender aldri `OnMouse*`-hendelser til skript. Bruk `Camera.main` til sikting med `GetViewPoint()` som reserve, les knappetrykk fra `CVRInput.InteractRight` (venstre museknapp i skrivebordsmodus) og `CVRInput.GripRight` (høyre museknapp), og håndter inndata bare i kopien hos spilleren som satte ut proppen.

Alt på denne siden er kontrollert mot gjeldende spillbuild (public-scripting 2027-01-01, build 27823568) og CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarskript har samme utvalg av kall som propskript, men gjeldende spillbuild gir dem ingen eier. Dermed kaster nesten alle Unity-kall et unntak i en avatar (bare `Debug.Log*`, `Object.ToString` og `Object.GetHashCode` fungerer), og av øvrige kall fungerer bare CVR-lesemetodene, `Networking` og `WasmUtils.GetOwnerContext` (se [Tillatelser](/wasm/permissions/)).

## Proppens eier [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` angir hvilken eierkontekst hver kopi kjører i.

| Kopi | `GetOwnerContext()` | Tillatte handlinger |
| --- | --- | --- |
| Klienten til spilleren som satte ut proppen | `CVRScriptOwnerContext.Self` | Alt som er beskrevet nedenfor, samt kall forbeholdt eieren, som `Prop.Destroy()`. |
| Alle andre klienter | `CVRScriptOwnerContext.Other` | Samme lesing og skriving på sin egen kopi av proppen. Kall forbeholdt eieren kaster et unntak med meldingen `requires Self owner context, this script runs as Other`. |

Alle kopier kjører `Start`, `Update` og de øvrige hendelsene, og hver kopi kan flytte eller veksle aktiv tilstand på objekter i sin egen kopi av proppen. Endringene blir på den klienten med mindre spillets egen propsynkronisering overfører dem, eller skriptet sender dem med `Networking`. Les derfor inndata, endre delt tilstand og send meldinger som fastsetter tilstanden, bare i kopien hos spilleren som satte ut proppen. La de andre kopiene følge meldingene derfra. `Prop.GetCurrentProp().GetSpawner()` returnerer spilleren som satte ut proppen, som en `Player`. De andre kopiene kan sammenligne avsenderen av en melding med denne spilleren.

Eieren fastsettes når en kopi lastes inn, og forblir den samme så lenge kopien kjører. Dette har betydning når spilleren som satte ut proppen, forlater instansen.

## Når spilleren som satte ut proppen, forlater instansen [#when-the-spawner-leaves]

Spillet fjerner en spillers propper når serveren gir beskjed om det. Hvis en prop blir stående etter at spilleren som satte den ut, har forlatt instansen, fortsetter de gjenværende kopiene å kjøre som `Other`. Ingen kopi overtar eierskapet, kode som bare kjøres hos eieren, stopper på alle klienter, og `GetSpawner()` returnerer en spiller som ved sammenligning er lik `null`. Kopiene mottar fortsatt `OnPlayerLeft` for denne spilleren, så bruk hendelsen til å låse proppen i gjeldende tilstand eller skjule kontroller som ikke lenger har noen virkning.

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

## Tilgjengelige kall for propper [#what-works-in-a-prop]

Lesekall omfatter lesemetoder og andre metoder som ikke endrer tilstanden, og fungerer på alle objekter i scenen unntatt prefab-ressurser. Skrivekall omfatter settere og metoder som endrer tilstanden. De fungerer bare på objekter i skriptets egen prop og kaster unntak på andre objekter. Et kall som er oppført som bare tilgjengelig i verdener, kompileres og lastes inn i en prop, men har ingen virkning. Det returnerer `0`, `false`, en tom verdi eller et objekt som ikke er `null`, men som ikke kan brukes. Selve kallet gir verken unntak eller logglinje. Se de enkelte typesidene i [Typereferanse](/wasm/api/types/) for medlemmer med egne merker.

| Type | Fungerer på propper | Bare i verdener (ingen virkning på propper) | Ikke tilgjengelig |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alle spørringer: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` krever at begge colliderne ligger i samme prop som skriptet. Lesing av `gravity` og de øvrige innstillingene | Endring av `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (mangler i CCK-modulen, slik at kompileringen mislykkes) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Hver verdi krever et eget kall til spillet | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alle lesemetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` og de øvrige konverteringene. Settere fungerer bare på kameraer i skriptets egen prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffere | `CVR.CVRCamera` (se [CVR-kameraer](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lesekall på alle sceneobjekter (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivekall på objekter i skriptets egen prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktører | Verdier og hjelpeobjekter: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, samt `new PhysicMaterial(...)` og én teksturkonstruktør, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (send `false` for `createUninitialized`, siden spillet avviser uinitialiserte teksturer) | `new Material(...)`, `new Mesh()`, alle andre varianter av `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Disse returnerer et objekt som er ulikt `null`, men som ikke viser til et faktisk objekt | |
| `UnityEngine.Rigidbody` | Lesekall på alle fysikklegemer i scenen, inkludert `velocity`, `drag` og `angularDrag`, som spillet kobler til Unity 6-navnene `linearVelocity`, `linearDamping` og `angularDamping`. Skrivekall og `AddForce` på fysikklegemer i skriptets egen prop | | `linearVelocity`, `linearDamping` og de andre Unity 6-navnene (mangler i CCK-modulen, slik at kompileringen mislykkes) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alle Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i skriptets egen prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, alle lesemetoder og settere som `volume`, `pitch`, `spatialBlend` og `spread` på Audio Source-komponenter i skriptets egen prop | Endring av `priority` og `spatialize`. Begge kan leses | `SetSpatializerFloat` (returnerer `false` overalt) |
| `UnityEngine.Input` | | Alle medlemmer. Returnerer `0`, `false` eller en tom streng | |
| `CVR.CVRInput` | Alle lesekall: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Se merknadene under [CVR Input](/wasm/api/cvr-input/) | `Set*`-metodene endrer bare kopien på egen klient | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` og `SetOriginRotation` kaster `NotImplementedException` |
| `CVR.AvatarPoint` | Alle ti lesemetodene (se [CVR API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` bare på klienten til spilleren som satte ut proppen | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-hendelser | `Start`, `Update`, `FixedUpdate`, triggerhendelser, kollisjonshendelser, `OnInputReady`, spiller- og prophendelser | | Spillet sender aldri `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` eller de andre `OnMouse*`-hendelsene (se [Hendelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alle medlemmer (se [Verdenstillatelser](world-permissions.md#props-and-avatars)) | |

De overlastede variantene som tar en stråle, fungerer også. Både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` og variantene som tar startpunkt og retning hver for seg, er tilgjengelige. Alle spørringer som tar `QueryTriggerInteraction` i Unity, godtar også argumentet her og sender det videre uendret.

`Player.GetUserId()` er ikke med i tabellen fordi returverdien avhenger av verdenen. Kallet returnerer faktiske bruker-ID-er først når verdenen har fått tillatelse til å bruke dem. Ellers returnerer det en ID bestående av bare nuller.

## Sikting fra spillerens synspunkt [#aim-from-the-players-view]

På propper returnerer `Camera.main` spillets hovedkamera, som viser scenen fra den lokale spillerens synspunkt. Spillet bruker dette kameraet til å sikte med pekeren i skrivebordsmodus, der kameraets retningsvektor går gjennom trådkorset. Kameraet ligger utenfor proppen, så skriptet kan lese `transform.position` og `transform.forward`, men alle forsøk på å endre kameraet kaster et unntak.

Som reserve kan skriptet bruke `LocalPlayer.PlayerObject.GetViewPoint()`, et punkt på avatarens hodebein ved synspunktet. Retningen følger dermed hodebeinets rotasjon. Uten en humanoid avatar ligger synspunktet 1,6 m over spillerens rotobjekt og peker rett frem i rotobjektets retning, uten helning opp eller ned. Bruk `Camera.main` når siktet må stemme med trådkorset.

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

Med spillets standardbindinger i skrivebordsmodus utløser venstre museknapp Interact og høyre museknapp Grab. Disse gir verdier til `CVRInput.InteractRight` og `CVRInput.GripRight` samt bitene `CVRButton.InteractRight` og `CVRButton.GripRight`. I VR kommer verdiene i de samme feltene fra avtrekkeren og grepet på høyre kontroller. Alle skript, også propskript, får nye verdier for `CVRInput` én gang per inndatabilde.

Registrer knappetrykk ved å sammenligne tilstanden i gjeldende bilde med det forrige. I gjeldende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sann verdi ved enhver endring, så de skiller ikke mellom at knappen trykkes inn og at den slippes (se [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)):

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har ingen flagg for om en meny er åpen eller om spilleren skriver. Hvis skriptet skal ignorere klikk som er ment for en meny, kan du legge en `CVRParameterStream` i proppen som skriver `IsAnyMenuOpen`, `ChatBoxIsTyping` og `GrippedObjectRight` til en Animator-komponent. Les deretter verdiene i skriptet med `Animator.GetFloat`. Samme parameterstrøm kan også skrive `TriggerRightValue` og `GripRightValue`, som kommer fra samme inndata som `CVRInput.InteractRight` og `CVRInput.GripRight`. Spillet nullstiller ikke disse inndataene mens en meny er åpen, så klikk på en meny kommer også inn i `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` har ingen virkning i en prop og returnerer alltid `false`.

## Raycast fra en prop [#raycasting-from-a-prop]

Eksemplet samler de ulike delene. Bare kopien hos spilleren som satte ut proppen, håndterer inndata. Siktet følger synspunktet, og skriptet kontrollerer hvert treff før det følger objekthierarkiet videre.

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

Skriv `UnityEngine.Object` fullt ut, som ovenfor. CCK legger til `using System;` og noen andre navnerom i hvert skript under bygging, slik at `Object` alene blir tvetydig og kompileringen mislykkes.

Kontrollen av tilgangsområdet fanger opp spesielle tilfeller. I gjeldende spillbuild rapporterer alle objekter som finnes i scenen, også spillere og spillets egne objekter, `ExternalContent`, slik at skriptet kan lese verdiene i Transform-komponenten deres. En prefab-ressurs rapporterer `None`, og alle lesekall på den kaster unntak. Hvis en collider ødelegges etter et treff, rapporterer `GetScopeContext` fortsatt det gamle tilgangsområdet, og neste kall på collideren kaster et unntak (loggen angir `NullReferenceException`). `o == null` gir sann verdi for et ødelagt objekt, og derfor kontrollerer `Readable` dette først. Kontrollen koster ett kall og hindrer at et uventet treff fører til et unntak midt i håndteringen av inndata. Skrivekall krever fortsatt `Self`, så kontroller denne biten før skriptet flytter eller veksler aktiv tilstand på objektet som ble truffet.

Noen innholdsskapere har meldt om tilgangsfeil ved bruk av Transform på en spiller eller et spillobjekt truffet av en raycast. I gjeldende spillbuild gir lesekall ingen slik feil. Hvis du får feilen, sjekk om kallet var et skrivekall. Et objekt som er ødelagt etter treffet, gir i stedet `NullReferenceException`.

## Synkronisering av tilstand ved vanlig og senere innlasting [#syncing-state-and-late-joiners]

Spillets egen synkronisering av propper er uavhengig av skriptenes nettverkstrafikk og belaster ikke skriptets budsjett. Test med to klienter før du baserer deg på at den overfører bevegelser skriptet utfører. Hvis andre spillere må se hvor proppen er, kan du også sende posisjonen selv med `Networking`.

Annen tilstand som skriptet bestemmer (et valg, en poengsum eller en rekkefølge), forblir på én klient til den sendes med `Networking.SendMessage`. Hver prop som er satt ut har sitt eget budsjett på 8 KB/s ved jevn sending, 32 KB ved en sendetopp og en kø på 256 KB. Meldingene når bare kopiene av akkurat den proppen. Tidligere meldinger sendes ikke på nytt. En klient som laster inn proppen senere, mottar derfor ingenting av det som allerede er sendt. La den nye kopien be spilleren som satte ut proppen, om gjeldende tilstand i `Start`, og la kopien hos denne spilleren ta imot forespørsler og svare avsenderen. [Nettverk](networking.md#late-joiners) har et fullstendig eksempel for propper, og [Terningkast](/wasm/examples/prop/dice-roller/) gjør det samme i et større skript.

## Hvorfor har kallet ingen synlig virkning? [#why-a-call-silently-does-nothing]

Undersøk de mest sannsynlige årsakene i denne rekkefølgen.

1. Sjekk om kallet er forbeholdt verdener og derfor ikke har noen virkning i en prop (`Input`, setteren for `Physics.gravity`, setterne for `AudioSource.priority` og `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), eller om spillet ikke tilbyr kallet i det hele tatt (`AudioSource.SetSpatializerFloat`).
2. Kontroller om spillet i det hele tatt sender hendelsen (`OnMouse*`).
3. Sjekk om setteren prøver å endre et objekt utenfor proppen. Da kaster kallet et unntak, så se i `Player.log`.
4. Undersøk om nettverksgrensene førte til at meldingen ble forkastet (`Networking.WillMessageBeDropped` gir beskjed på forhånd).
5. Sjekk om koden kjører på en kopi der eierkontrollen avslutter kallet tidlig, eller om spilleren som satte ut proppen, har forlatt instansen slik at ingen kopi lenger er eier.

Se [Feilsøking](/wasm/troubleshooting/) for årsaker til feil under bygging.

## Kostnad per bilde [#cost-per-frame]

Et propskript får fra 2 til 50 ms per kall fra et tidsbudsjett på 500 ms som fylles opp med 50 ms per sekund (se [Grenser](/wasm/limits/)). Hver bruk av et Unity-medlem innebærer et kall til spillet, også hver lesemetode på `RaycastHit`. Les derfor `hit.point` én gang inn i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` og `OverlapCapsule` tildeler minne til en ny tabell ved hvert kall. De har ingen NonAlloc-varianter her, så bruk et tidsur til å kjøre dem med mellomrom hvis de ikke trengs for hvert bilde. Hvis skriptet trenger mange treff per bilde, fungerer `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` og `CapsuleCastNonAlloc`.

Mellomlagre `Camera.main`, `LocalPlayer.PlayerObject` og synspunktet, men oppdater dem med ett til to sekunders mellomrom. Hovedkameraet kan nemlig endres når spilleren bytter mellom skrivebordsmodus og VR. Se [Ytelse](/wasm/performance/) for mer om dette.

## Testing av propskript [#testing-a-prop-script]

CCKs testmodus i editoren kjører alle skript som eier. `GetOwnerContext()` er alltid `Self` der, så koden for de andre kopiene kjøres aldri. Test disse delene i spillet med den opplastede proppen og en ekstra klient på en annen konto i samme instans. Kontoen må være på vennelisten din, eller ha Scripts-filteret for propper satt til Show. Med standardfilteret har klienten til en fremmed ingen kopi av skriptet på proppen din.

1. Sett ut proppen på den første klienten og sjekk at kopien på den andre klienten følger klienten til spilleren som satte den ut.
2. Sett ut proppen før den andre klienten blir med, og sjekk at den nye kopien ber om tilstanden og mottar den.
3. La spilleren som satte ut proppen, forlate instansen mens den andre klienten fortsatt har proppen, hvis skriptet håndterer dette tilfellet.

Logg `WasmUtils.GetOwnerContext()` i `Start` med en tagg, slik at `Player.log` på hver klient viser hvilken kopi det var.

## Relatert [#related]

[Eksempler for propper](/wasm/examples/prop/) viser hva som fungerer og hva du bør unngå. I [bindingsoversikten](/wasm/api/bindings-surface/) kan du søke etter hvert medlem. [Nettverk](networking.md) dekker meldinger mellom kopiene, og [Skriptskriving med AI](/wasm/ai-assisted-authoring/) har en innføring for kodeassistenter.
