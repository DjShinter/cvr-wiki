---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController leser og justerer lokal spillers bevegelse: fart, friksjon, hopp, tyngdekraft, krefter, teleportering og bevegelseslås."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

Med `CVR.LocalPlayer.CharacterController` kan skript endre hvordan den lokale spilleren beveger seg, for eksempel for å lage soner med lav tyngdekraft, hoppflater, fartsøkninger og teleportering eller justere svømming og flyging. Klassen er statisk, har 138 medlemmer og virker alltid på den lokale spilleren på klienten som kjører kallet.

## Tilgjengelighet og berørte spillere [#where-it-works-and-whom-it-moves]

Alle lesemetoder (`Get*`, `Is*`, `Was*`, `Has*`, samt `ConstrainVectorToPlane` og `ConstrainDirectionToPlane`) virker i verdensskript, propskript og avatarskript. Alle metoder som endrer tilstanden (settere, krefter, teleportering, `PauseGroundConstraint`, `Reset`), virker i verdensskript og propskript, men kaster unntak i avatarskript i gjeldende spillbuild.

Kallene endrer bare den lokale spilleren, men verdensskript kjører på alle klienter, og propskript kjører på alle klienter som tillater dem. Et ubetinget kall til `SetMaxWalkSpeed(6f)` i en prop endrer derfor hver spiller hvis klient kjører propskriptet, på spillerens egen klient. Spillet begrenser ikke disse kallene til verdenen eller spilleren som satte ut proppen. Legg inn vilkårene i skriptet selv. I en triggerhendelse sammenligner du med `player == LocalPlayer.PlayerObject`, og i en prop som bare skal påvirke spilleren som satte den ut, kontrollerer du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (i en verden returnerer kallet `Any`, ikke `Self`).

Når spilleren forlater verdenen, kaller spillet `Reset()`, slik at justeringene ikke blir med videre til neste verden. I din egen verden gjelder de til du gjenoppretter verdiene, kaller `Reset()` eller en setter i `CVRWorld` kjører (se nedenfor). Som ellers i Unity oppgis avstander i meter, fart i meter per sekund og tid i sekunder.

## Verdens bevegelsesinnstillinger [#the-worlds-movement-settings]

Verdens `CVRWorld`-komponent skriver noen av de samme verdiene (se [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Med Advanced Settings aktivert angir Base Movement Speed gangfart, svømmefart og flyfart, mens Jump Height angir hoppimpulsen, som er kvadratroten av 36 ganger høyden. Standardhøyden på 1 gir 6, og en høyde på 2 gir omtrent 8,5. Uten Advanced Settings skriver komponenten verdiene 2 og 6. Komponenten skriver verdiene når verdenen lastes inn, og på nytt hver gang en UnityEvent kaller `ApplyMovementSettings` eller en av setterne i `CVRWorld`, for eksempel `SetBaseMovementSpeed`, `SetJumpHeight` eller `SetGravity`. Dermed overskrives skriptets innstillinger for disse fire verdiene.

`Reset()` gjenoppretter ikke verdiene fra `CVRWorld`, men skriver spillets standardverdier, som står i tabellene nedenfor. I en verden med egne bevegelsesinnstillinger må skriptet lese verdiene med lesemetodene før de endres, og gjenopprette dem selv.

Fartsverdiene angir grunnfarten. Når spilleren sprinter, ganges gangfarten og svømmefarten med verdens Sprint Multiplier (2 som standard). På huk og i liggende stilling gjelder i stedet faktorene Crouch og Prone (0,5 og 0,3), unntatt ved helkroppssporing. Faktorene Strafe og In-Air Movement gjelder når spilleren beveger seg sideveis eller er i luften. Flyfarten ganges med Fly Multiplier (5 som standard, i VR bare mens spilleren holder inne hoppeknappen, med mindre VR Fast Flight er aktivert) og med ytterligere 2,5 under sprint. Med standardfaktorene kan en spiller i skrivebordsmodus dermed fly i 50 m/s med `SetMaxFlySpeed(10f)` og i 125 m/s under sprint. Hvis spilleren aktiverer Scale Movement Speed with Avatar Scale i spillinnstillingene, ganges dessuten alle fartsverdiene med `LocalPlayer.GetPlaySpaceScale()`, avgrenset til verdier fra 0,05 til 1. Spilleren beveger seg dermed langsommere med en liten avatar.

## Collider og bakkekontakt [#collider-and-ground]

| Innstilling | Les | Skriv | `Reset()` setter |
| --- | --- | --- | --- |
| Colliderens sentrum | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Colliderens størrelse | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Bevegelsens sentrum | `Vector3 GetWorldCenter()` | | |
| Bevegelseskapsel | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | tilbakestilles ikke |
| Hellingsgrense i grader | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Overstyring av hellingsgrensen | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Trinnhøyde | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Forskyvning for kantstøtte | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Ekstra høyde for kantstøtte | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Lag som spilleren kolliderer med | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | tilbakestilles ikke |
| Hold spilleren på bakken | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Bakketilstand (skrivebeskyttet) | Betydning |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Berører bakken nå eller i forrige bevegelsessteg |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Berører bakken innenfor hellingsgrensen |
| `bool IsGrounded()`, `bool WasGrounded()` | Står på underlag det går an å gå på |
| `Vector3 GetLandedVelocity()` | Hastighet ved siste landing |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Bakkebindingens tilstand |

`void PauseGroundConstraint(float seconds = 0.1f)` lar spilleren forlate bakken i det angitte antallet sekunder. Kall metoden rett før du skyter eller skyver spilleren oppover, ellers holder spillerkontrolleren spilleren på bakken.

| Begrensning til et plan | Betydning |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Låser bevegelsen til planet med denne normalen, for eksempel `Vector3.forward` for visning fra siden |
| `void ResetPlaneConstraint()` | Fjerner låsen. `Reset()` gjør også dette |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Gjeldende lås |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projiserer egne vektorer på planet |

## Plattformer og fysikkobjekter [#platforms-and-physics-objects]

| Innstilling | Les | Skriv | `Reset()` setter |
| --- | --- | --- | --- |
| Følg plattformens bevegelse | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Roter med plattformen | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Behold plattformens hastighet når spilleren forlater den | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Skyv Rigidbody-objekter | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Skyvekraft | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

Med `void IgnoreCollision(Collider collider, bool ignore)` kan du la spilleren passere gjennom en bestemt collider eller kollidere med den igjen.

## Fart og friksjon [#speeds-and-friction]

| Innstilling | Les | Skriv | `Reset()` setter |
| --- | --- | --- | --- |
| Gangfart | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Laveste gangfart ved analog styring | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Akselerasjon | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Bremsing ved gange | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Bakkefriksjon | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Grense for fallfart | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Bremsing under fall | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Sideveis friksjon under fall | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Styring i luften | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Flyfart | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Bremsing ved flyging | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Friksjon ved flyging | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Svømmefart | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Bremsing ved svømming | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Friksjon ved svømming | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Oppdrift | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Bruk egen bremsefriksjon | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Bremsefriksjon | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Bruk egen retardasjon ved bremsing | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Retardasjon ved bremsing | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Påfør nedoverrettet kraft på underlaget spilleren står på | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Styrken på den nedoverrettede kraften | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Les gjeldende bevegelse med `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` og `float GetFallingTime()`.

## Hopp [#jumping]

| Innstilling | Les | Skriv | `Reset()` setter |
| --- | --- | --- | --- |
| Hopp tillatt | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Antall hopp før landing | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Hoppstyrke | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maksimal holdetid som øker hopphøyden | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Hvor lenge før landing et trykk på hoppeknappen fortsatt registreres | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Hvor lenge etter at spilleren forlater bakken et trykk på hoppeknappen fortsatt registreres | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` og `int GetJumpCurrentCount()` gir opplysninger om hoppet som pågår. Kall `SetJumpMaxCount(2)` for å gi spilleren dobbelthopp.

## Krefter og hastighet [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Oppgi `forceMode` som en verdi av typen `UnityEngine.ForceMode` konvertert til `int`. `(int)ForceMode.Force` er 0, `Impulse` er 1, `VelocityChange` er 2 og `Acceleration` er 5. `LaunchCharacter` legger `launchVelocity` til spillerens hastighet, men hvert flagg kan i stedet erstatte den tilsvarende delen av hastigheten (vertikalt eller sideveis).

Denne hoppflaten er et verdensskript på en triggercollider. Skriptet skyter hver spiller som tråkker på den, opp i luften på spillerens egen klient.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Posisjon, rotasjon og teleportering [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` gir spillerens posisjon. I skrivebordsmodus er det posisjonen til spillerobjektet, og i VR er det punktet på gulvet under hodesettet. `GetRotation()` gir spillerobjektets rotasjon i skrivebordsmodus og retningen hodesettet vender i VR.

| Kall | Funksjon |
| --- | --- |
| `TeleportTo` | Flytter spilleren til `position`, fjerner krefter og koblingen til plattformen spilleren sto på, og setter hastigheten til null med mindre `preserveVelocity` er true. `updateGround` finner bakken på det nye stedet. Med `interpolate: false` ser andre spillere at spilleren flyttes dit momentant. Med `true` viser den overlastede varianten uten rotasjon en jevn overgang, mens varianten med rotasjon alltid flytter spilleren momentant |
| `MoveTo`, `OffsetBy` | Flytter spilleren til `position` eller med forskyvningen `offset`, og beholder hastigheten |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Endrer spillerkontrolleren direkte uten VR-korrigeringen i `TeleportTo` og `MoveTo`. I VR blir dermed spillerens posisjon forskjøvet med spilleområdets forskyvning |
| `SignalDiscontinuity()` | Gir de andre spillernes klienter beskjed om at de ikke skal interpolere over en brå posisjonsendring som skriptet har gjort på andre måter |

`TeleportTo`, `MoveTo` og `OffsetBy` avviser mål som ligger mer enn 50 000 m fra verdens origo, eller som ikke er et gyldig tall. I stedet for å flytte spilleren skriver metodene `Attempted to teleport further than the maximum allowed bounds.` eller `Attempted to move player further than the maximum allowed bounds.` i loggen.

## Tyngdekraft og bevegelseslås [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

`SetOverrideGravity` overstyrer tyngdekraften spilleren påvirkes av, inkludert tyngdekraften i tyngdekraftsoner, frem til `ResetOverrideGravity()` kalles. `alignmentMode` angir hvordan spilleren innrettes etter tyngdekraften. Med `0` skjer det automatisk, med `1` aldri, med `2` umiddelbart og med `3` med hastigheten `customAlignmentSpeed`.

`SetImmobilized(true)` holder spilleren på plass med en egen bevegelseslås som virker uavhengig av spillets øvrige bevegelseslåser. Alle skript på denne klienten, både verdensskript og skript i alle innlastede propper, deler den ene låsen. Et kall til `SetImmobilized(false)` eller `Reset()` fra et hvilket som helst av skriptene frigjør låsen, slik at en prop kan frigjøre en spiller som verdensskriptet holder på plass. `GetImmobilize()` returnerer `1` når denne låsen er aktiv, `2` når bare en annen lås holder spilleren på plass, og `0` når ingen lås er aktiv. Hvis verdenen må holde en spiller på plass, må skriptet kontrollere `GetImmobilize()` og aktivere låsen på nytt.

`Reset()` skriver verdiene i tabellene ovenfor, fjerner overstyringen av tyngdekraften og begrensningen til et plan, og frigjør skriptenes felles bevegelseslås. Bevegelseskapselen og kollisjonslagene berøres ikke.

## Eksempel [#example]

Denne sonen med lav tyngdekraft er et verdensskript på en triggercollider. Skriptet endrer hoppstyrken og tyngdekraften til spillere som går inn i sonen, på hver spillers egen klient, og gjenoppretter verdiene når spilleren går ut igjen.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Prøv sonen selv med Build & Test. En verden startet med Build & Test plasserer deg alene i en lokal testinstans. Last opp verdenen og gå inn i samme instans fra en annen klient for å kontrollere at en annen spiller bare påvirkes når spilleren selv går inn i sonen.

## Relaterte sider [#related]

[Vertsfunksjoner i CVR](cvr-bindings.md#localplayer) dekker resten av `LocalPlayer`, inkludert `Respawn()`. Med [CVR-inndata](cvr-input.md) styres bevegelsen via inndata i stedet for spillerkontrolleren, og [Hendelser](../events.md) viser triggerhendelsene.
