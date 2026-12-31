---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController aflæser og justerer den lokale spillers bevægelse, herunder hastighed, friktion, hop, tyngdekraft, kræfter, teleportering og fastlåsning, med alle signaturer og de værdier, Reset() gendanner."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "1618d0a92b50"
---

`CVR.LocalPlayer.CharacterController` ændrer bevægelsen af spilleren ved denne computer. Klassen kan bruges til zoner med lav tyngdekraft, hoppeplatforme, hastighedsforøgelser, teleportering og justering af svømning og flyvning. Det er en statisk klasse med 138 medlemmer, som altid påvirker den lokale spiller på den klient, der udfører kodelinjen.

## Tilgængelighed og berørte spillere [#where-it-works-and-whom-it-moves]

Alle læsemetoder (`Get*`, `Is*`, `Was*`, `Has*` samt `ConstrainVectorToPlane` og `ConstrainDirectionToPlane`) virker i verdensscripts, propscripts og avatarscripts. Alle metoder, der ændrer noget (skrivemetoder, kræfter, teleportering, `PauseGroundConstraint`, `Reset`), virker i verdensscripts og propscripts og kaster en undtagelse i avatarscripts i det aktuelle spilbuild.

Kaldene påvirker kun den lokale spiller, men verdensscripts kører på alle klienter, og propscripts kører på alle klienter, der tillader dem. Et ubetinget kald til `SetMaxWalkSpeed(6f)` på en prop ændrer derfor bevægelsen for alle spillere, hvis klient kører proppens script, hver på sin egen klient. Spillet begrænser ikke kaldene til verdensscripts eller spilleren, der spawnede proppen. Indsæt selv de nødvendige betingelser. Sammenlign `player == LocalPlayer.PlayerObject` i en triggerhændelse, og kontrollér `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` på en prop, der kun skal påvirke spilleren, som spawnede den (i en verden returnerer kaldet `Any`, ikke `Self`).

Når spilleren forlader verdenen, kalder spillet `Reset()`, så ændringerne aldrig påvirker den næste verden. I din verden gælder de, indtil du ændrer værdierne tilbage, kalder `Reset()`, eller en skrivemetode i `CVRWorld` køres (se nedenfor). Afstande angives i meter, hastigheder i meter pr. sekund og tider i sekunder, som i resten af Unity.

## Verdenens bevægelsesindstillinger [#the-worlds-movement-settings]

Verdenens komponent `CVRWorld` skriver nogle af de samme værdier (se [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Når Advanced Settings er slået til, angiver Base Movement Speed hastighederne for gang, svømning og flyvning, og Jump Height angiver hopimpulsen som kvadratroden af 36 gange højden. Standardhøjden på 1 giver 6, og en højde på 2 giver ca. 8,5. Uden Advanced Settings skriver komponenten 2 og 6. Den skriver værdierne, når verdenen indlæses, og igen hver gang et UnityEvent kalder `ApplyMovementSettings` eller en af skrivemetoderne i `CVRWorld`, f.eks. `SetBaseMovementSpeed`, `SetJumpHeight` eller `SetGravity`. Det erstatter de fire værdier, som dit script eventuelt har angivet.

`Reset()` gendanner spillets standardværdier i tabellerne nedenfor, ikke værdierne fra `CVRWorld`. I en verden med egne bevægelsesindstillinger skal scriptet aflæse værdierne med læsemetoderne, inden det ændrer dem, og selv gendanne dem senere.

Hastighederne er grundhastigheder. Når spilleren sprinter, ganges gang- og svømmehastigheden med verdenens Sprint Multiplier (som standard 2). Når spilleren sætter sig på hug eller lægger sig ned, bruges i stedet faktorerne Crouch og Prone (0,5 og 0,3), undtagen ved helkropssporing. Faktorerne Strafe og In-Air Movement gælder, når spilleren bevæger sig sidelæns eller befinder sig i luften. Flyvehastigheden ganges med Fly Multiplier (som standard 5, i VR dog kun mens spilleren holder hopknappen nede, medmindre VR Fast Flight er slået til) og med yderligere 2,5 under sprint. Med standardfaktorerne kan en spiller i skrivebordstilstand derfor flyve med 50 m/s eller 125 m/s under sprint efter et kald til `SetMaxFlySpeed(10f)`. Hvis spilleren slår Scale Movement Speed with Avatar Scale til i spillets indstillinger, ganges alle hastigheder også med `LocalPlayer.GetPlaySpaceScale()`, afgrænset til intervallet 0,05 til 1. Spilleren bevæger sig dermed langsommere med en lille avatar.

## Collider og kontakt med underlaget [#collider-and-ground]

| Indstilling | Læsning | Skrivning | `Reset()` sætter |
| --- | --- | --- | --- |
| Colliderens centrum | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Colliderens størrelse | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Bevægelsens centrum | `Vector3 GetWorldCenter()` | | |
| Bevægelseskapsel | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | nulstilles ikke |
| Hældningsgrænse i grader | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Tilsidesættelse af hældningsgrænsen | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Trinhøjde | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Støtteafstand ved kanter | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Ekstra støttehøjde ved kanter | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Lag, som spilleren kolliderer med | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | nulstilles ikke |
| Binding til underlaget | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Kontakt med underlaget (skrivebeskyttet) | Betydning |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Rører underlaget nu eller i det foregående bevægelsestrin |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Rører underlag inden for hældningsgrænsen |
| `bool IsGrounded()`, `bool WasGrounded()` | Står på underlag, der kan gås på |
| `Vector3 GetLandedVelocity()` | Hastighed ved seneste landing |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Tilstanden for binding til underlaget |

`void PauseGroundConstraint(float seconds = 0.1f)` lader spilleren forlade underlaget i det angivne tidsrum. Kald metoden lige inden scriptet sender eller skubber spilleren opad, ellers holder controlleren spilleren nede ved underlaget.

| Begrænsning til en flade | Betydning |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Begrænser bevægelsen til fladen med den angivne normal, f.eks. `Vector3.forward` til visning fra siden |
| `void ResetPlaneConstraint()` | Ophæver begrænsningen. Det gør `Reset()` også |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Den aktuelle begrænsning |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projicerer dine egne vektorer på fladen |

## Platforme og fysikobjekter [#platforms-and-physics-objects]

| Indstilling | Læsning | Skrivning | `Reset()` sætter |
| --- | --- | --- | --- |
| Følg bevægelsen af platformen under spilleren | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Drej med platformen | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Bevar platformens hastighed, når spilleren forlader den | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Skub objekter med Rigidbody | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Skubbekraft | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` lader spilleren passere gennem en bestemt collider eller kollidere med den igen.

## Hastigheder og friktion [#speeds-and-friction]

| Indstilling | Læsning | Skrivning | `Reset()` sætter |
| --- | --- | --- | --- |
| Ganghastighed | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Laveste analoge ganghastighed | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Acceleration | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Bremsning under gang | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Friktion mod underlaget | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Maksimal faldhastighed | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Bremsning under fald | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Sidefriktion under fald | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Styring i luften | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Flyvehastighed | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Bremsning under flyvning | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Friktion under flyvning | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Svømmehastighed | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Bremsning under svømning | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Friktion under svømning | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Opdrift | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Brug særskilt bremsefriktion | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Bremsefriktion | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Brug særskilt bremsedeceleration | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Bremsedeceleration | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Tryk ned mod det, spilleren står på | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Styrken af dette tryk | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Den aktuelle bevægelse kan aflæses med `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` og `float GetFallingTime()`.

## Hop [#jumping]

| Indstilling | Læsning | Skrivning | `Reset()` sætter |
| --- | --- | --- | --- |
| Tillad hop | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Antal hop før landing | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Hopstyrke | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maksimal tid, hvor et vedvarende tryk øger højden | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Tid før landing, hvor et tryk på hop stadig tæller | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Tid efter afsæt fra underlaget, hvor et tryk på hop stadig tæller | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` og `int GetJumpCurrentCount()` beskriver det igangværende hop. Kald `SetJumpMaxCount(2)` for at give spilleren mulighed for at hoppe to gange.

## Kræfter og hastighed [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Angiv `forceMode` som en værdi fra `UnityEngine.ForceMode` konverteret til `int`. `(int)ForceMode.Force` er 0, `Impulse` er 1, `VelocityChange` er 2, og `Acceleration` er 5. `LaunchCharacter` lægger `launchVelocity` til spillerens hastighedsvektor. Hvert flag kan i stedet erstatte den tilsvarende del af hastigheden (lodret eller sidelæns).

Denne hoppeplatform er et verdensscript på en trigger-collider, som sender den spiller, der træder på den, opad på spillerens egen klient:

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

## Position, rotation og teleportering [#position-rotation-and-teleport]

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

`GetPosition()` angiver spillerens position, som i skrivebordstilstand er spillerobjektets position og i VR er punktet på gulvet under headsettet. `GetRotation()` angiver spillerobjektets rotation i skrivebordstilstand og headsettets retning i VR.

| Kald | Funktion |
| --- | --- |
| `TeleportTo` | Flytter spilleren til `position`, fjerner kræfter og tilknytningen til platformen, som spilleren stod på, og nulstiller hastigheden, medmindre `preserveVelocity` er true. `updateGround` finder underlaget på den nye position. Med `interpolate: false` ser andre spillere spilleren springe direkte dertil. Med `true` ser de en jævn bevægelse med overbelastningen uden rotation, mens overbelastningen med rotation altid giver et spring |
| `MoveTo`, `OffsetBy` | Flytter spilleren til `position` eller med forskydningen `offset` og bevarer hastigheden |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Indstiller controlleren direkte uden den VR-korrektion, som `TeleportTo` og `MoveTo` foretager. I VR ender spilleren derfor med en afvigelse svarende til forskydningen af spilleområdet |
| `SignalDiscontinuity()` | Fortæller andre spilleres klienter, at de ikke skal udjævne et spring, som scriptet har lavet på anden måde |

`TeleportTo`, `MoveTo` og `OffsetBy` afviser en målposition mere end 50.000 m fra verdenens koordinatsystems nulpunkt eller en værdi, der ikke er et tal. De skriver `Attempted to teleport further than the maximum allowed bounds.` eller `Attempted to move player further than the maximum allowed bounds.` til loggen uden at flytte spilleren.

## Tyngdekraft og fastlåsning [#gravity-and-immobilize]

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

`SetOverrideGravity` tilsidesætter den tyngdekraft, spilleren påvirkes af, også i tyngdekraftszoner, indtil et kald til `ResetOverrideGravity()`. `alignmentMode` angiver, hvordan spilleren drejes efter tyngdekraftens retning. `0` betyder automatisk, `1` aldrig, `2` øjeblikkeligt og `3` med hastigheden `customAlignmentSpeed`.

`SetImmobilized(true)` fastholder spilleren med en lås, der fungerer sideløbende med spillets egne låse og dermed ikke tilsidesætter dem. Alle scripts på denne klient deler den ene lås, både verdenens og alle indlæste props' scripts. Et kald til `SetImmobilized(false)` fra et hvilket som helst af dem eller et kald til `Reset()` frigiver låsen, så en prop kan frigøre en spiller, som din verden fastholder. `GetImmobilize()` returnerer `1`, mens denne lås er aktiv, `2`, når kun noget andet fastholder spilleren, og `0`, når spilleren kan bevæge sig frit. Hvis din verden skal holde en spiller fast, skal scriptet kontrollere `GetImmobilize()` og aktivere låsen igen.

`Reset()` skriver værdierne i tabellerne ovenfor, ophæver tilsidesættelsen af tyngdekraften og begrænsningen til en flade og frigiver scriptenes fælles lås. Bevægelseskapslen og kollisionslagene bevarer deres værdier.

## Eksempel [#example]

Denne zone med lav tyngdekraft er et verdensscript på en trigger-collider. Scriptet ændrer hopstyrken og tyngdekraften for den spiller, der går ind i zonen, på spillerens egen klient og gendanner dem, når spilleren går ud:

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

Afprøv zonen med Build & Test. En verden åbnet med Build & Test placerer dig alene i en lokal testinstans. Upload derfor verdenen, og gå ind i samme instans fra en anden klient for at kontrollere, at en anden spiller først påvirkes, når vedkommende selv går ind i zonen.

## Relaterede sider [#related]

[CVR-API'et](cvr-bindings.md#localplayer) dækker resten af `LocalPlayer`, herunder `Respawn()`. [CVR-input](cvr-input.md) styrer bevægelse gennem input i stedet for controlleren, og [Hændelser](../events.md) viser triggerhændelserne.
