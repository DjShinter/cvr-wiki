---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController läser och justerar den lokala spelarens rörelser: fart, friktion, hopp, gravitation, krafter, teleportering och rörelselås."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController` ändrar hur den lokala spelaren rör sig och kan användas för zoner med låg gravitation, hoppplattor, fartökningar, teleportering och anpassning av simning och flygning. Klassen är statisk, har 138 medlemmar och påverkar alltid den lokala spelaren på klienten som kör kodraden.

## Stöd för innehållstyper och berörda spelare [#where-it-works-and-whom-it-moves]

Alla läsmetoder (`Get*`, `Is*`, `Was*`, `Has*` samt `ConstrainVectorToPlane` och `ConstrainDirectionToPlane`) fungerar i världs-, prop- och avatarskript. Alla metoder som ändrar något (skrivmetoder, krafter, teleportering, `PauseGroundConstraint`, `Reset`) fungerar i världs- och propskript men kastar undantag i avatarskript i den aktuella spelbuilden.

Anropen påverkar bara den lokala spelaren, men världsskript körs på varje klient och propskript på varje klient som tillåter att de körs. Ett ovillkorligt anrop till `SetMaxWalkSpeed(6f)` i ett propskript påverkar alltså varje spelare vars klient kör propens skript, var och en på sin egen klient. Spelet begränsar inte dessa anrop till världen eller spelaren som spawnade propen. Lägg därför till egna villkor. Jämför `player == LocalPlayer.PlayerObject` i en utlösarhändelse och kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` i en prop som bara ska påverka spelaren som spawnade den (i en värld returnerar anropet `Any` i stället för `Self`).

När spelaren lämnar världen anropar spelet `Reset()`, så ändringarna följer aldrig med till nästa värld. I världen gäller ändringarna tills skriptet ändrar tillbaka dem eller anropar `Reset()`, eller tills en skrivmetod i `CVRWorld` körs (se nedan). Avstånd anges i meter, fart i meter per sekund och tid i sekunder, som i övriga Unity.

## Världens rörelseinställningar [#the-worlds-movement-settings]

Världens komponent `CVRWorld` skriver några av samma värden (se [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). När Advanced Settings är aktiverat anger Base Movement Speed farten vid gång, simning och flygning. Jump Height bestämmer hoppimpulsen, som är kvadratroten ur 36 gånger höjden. Standardhöjden 1 ger 6 och höjden 2 ger cirka 8,5. Utan Advanced Settings skriver komponenten värdena 2 och 6. Den skriver värdena när världen läses in och varje gång en Unity-händelse anropar `ApplyMovementSettings` eller någon av skrivmetoderna i `CVRWorld`, som `SetBaseMovementSpeed`, `SetJumpHeight` eller `SetGravity`. Då ersätts alla fyra värden som skriptet eventuellt ställt in.

`Reset()` återgår inte till värdena i `CVRWorld`. Metoden skriver spelets standardvärden enligt tabellerna nedan. I en värld med egna rörelseinställningar behöver skriptet läsa av värdena med läsmetoderna före ändringen och sedan återställa dem självt.

Fartvärdena anger grundfarten. När spelaren sprintar multipliceras gång- och simfarten med världens Sprint Multiplier (2 som standard). När spelaren hukar sig eller ligger ned används i stället multiplikatorerna för Crouch och Prone (0,5 respektive 0,3), utom vid helkroppsspårning. Multiplikatorerna för Strafe och In-Air Movement gäller när spelaren rör sig i sidled respektive befinner sig i luften. Flygfarten multipliceras med Fly Multiplier (5 som standard, i VR enbart så länge spelaren håller hoppknappen nedtryckt om VR Fast Flight inte är aktiverat) och med ytterligare 2,5 när spelaren sprintar. Med standardmultiplikatorerna kan en spelare i skrivbordsläge därför flyga i 50 m/s med `SetMaxFlySpeed(10f)`, eller 125 m/s vid sprint. Om spelaren aktiverar Scale Movement Speed with Avatar Scale i spelets inställningar multipliceras dessutom alla fartvärden med `LocalPlayer.GetPlaySpaceScale()`, begränsat till intervallet 0,05 till 1. Spelaren rör sig då långsammare med en liten avatar.

## Collider och markkontakt [#collider-and-ground]

| Inställning | Läsning | Skrivning | `Reset()` anger |
| --- | --- | --- | --- |
| Colliderns mittpunkt | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Colliderns storlek | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Rörelsens mittpunkt | `Vector3 GetWorldCenter()` | | |
| Rörelsekapsel | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | återställs inte |
| Lutningsgräns i grader | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Åsidosättning av lutningsgränsen | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Steghöjd | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Stöd vid kanter | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Extra höjd för stöd vid kanter | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Lager som spelaren kolliderar med | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | återställs inte |
| Håll spelaren på marken | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Markkontakt (skrivskyddad) | Betydelse |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Kontakt med marken nu eller i föregående rörelsesteg |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Kontakt med mark inom lutningsgränsen |
| `bool IsGrounded()`, `bool WasGrounded()` | Står på mark som går att gå på |
| `Vector3 GetLandedVelocity()` | Hastighet vid senaste landning |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Markbegränsningens tillstånd |

`void PauseGroundConstraint(float seconds = 0.1f)` låter spelaren lämna marken under den angivna tiden. Anropa metoden precis innan spelaren skjuts iväg eller knuffas uppåt, annars håller styrningen kvar spelaren på marken.

| Planbegränsning | Betydelse |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Låser rörelsen till planet med angiven normal, exempelvis `Vector3.forward` för en sidovy |
| `void ResetPlaneConstraint()` | Tar bort låsningen. Det gör även `Reset()` |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Den aktuella låsningen |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projicerar skriptets vektorer på planet |

## Plattformar och fysikobjekt [#platforms-and-physics-objects]

| Inställning | Läsning | Skrivning | `Reset()` anger |
| --- | --- | --- | --- |
| Följ plattformens rörelse | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Rotera med plattformen | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Behåll plattformens hastighet när spelaren lämnar den | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Knuffa fysikkroppar | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Knuffens styrka | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` låter spelaren passera genom en enskild collider eller återigen kollidera med den.

## Fart och friktion [#speeds-and-friction]

| Inställning | Läsning | Skrivning | `Reset()` anger |
| --- | --- | --- | --- |
| Gångfart | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Lägsta analoga gångfart | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Acceleration | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Inbromsning vid gång | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Markfriktion | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Maximal fallfart | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Inbromsning vid fall | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Friktion i sidled vid fall | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Rörelsestyrning i luften | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Flygfart | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Inbromsning vid flygning | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Friktion vid flygning | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Simfart | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Inbromsning vid simning | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Friktion vid simning | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Flytkraft | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Använd separat bromsfriktion | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Bromsfriktion | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Använd separat bromsretardation | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Bromsretardation | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Tryck ned det som spelaren står på | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Tryckets styrka | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Den aktuella rörelsen kan läsas av med `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` och `float GetFallingTime()`.

## Hopp [#jumping]

| Inställning | Läsning | Skrivning | `Reset()` anger |
| --- | --- | --- | --- |
| Hopp tillåtet | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Antal hopp före landning | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Hoppstyrka | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maximal tid som hoppknappen kan hållas nedtryckt för extra höjd | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Maximal tid före landning då en tryckning på hoppknappen fortfarande räknas | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Maximal tid efter att spelaren lämnat marken då en tryckning på hoppknappen fortfarande räknas | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` och `int GetJumpCurrentCount()` ger information om det pågående hoppet. Anropa `SetJumpMaxCount(2)` för att ge spelaren möjlighet till dubbelhopp.

## Krafter och hastighet [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Ange `forceMode` som ett värde från `UnityEngine.ForceMode` typkonverterat till `int`. `(int)ForceMode.Force` är 0, `Impulse` 1, `VelocityChange` 2 och `Acceleration` 5. `LaunchCharacter` lägger till `launchVelocity` till spelarens hastighet. Om respektive flagga är satt ersätts motsvarande del av hastigheten (uppåt och nedåt eller i sidled) i stället.

Den här hoppplattan är ett världsskript på en collider som fungerar som utlösare som skjuter iväg spelaren som kliver på den, på spelarens egen klient.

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

## Position, rotation och teleportering [#position-rotation-and-teleport]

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

`GetPosition()` anger spelarens position, alltså spelarobjektets position i skrivbordsläge och punkten på golvet under headsetet i VR. `GetRotation()` anger spelarobjektets rotation i skrivbordsläge och headsetets riktning i VR.

| Anrop | Funktion |
| --- | --- |
| `TeleportTo` | Flyttar spelaren till `position`, nollställer krafter och kopplingen till plattformen som spelaren stod på. Hastigheten nollställs om inte `preserveVelocity` är true. `updateGround` hittar marken vid den nya positionen. Med `interpolate: false` ser andra spelare en omedelbar förflyttning. Med `true` ser de en utjämnad rörelse när överlagringen utan rotation används. Överlagringen med rotation ger alltid en omedelbar förflyttning |
| `MoveTo`, `OffsetBy` | Flyttar spelaren till `position` eller med förskjutningen `offset` och behåller hastigheten |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Ställer in styrningen direkt, utan den VR-korrigering som `TeleportTo` och `MoveTo` gör. I VR hamnar spelaren därför fel med en avvikelse som motsvarar förskjutningen i spelytan |
| `SignalDiscontinuity()` | Anger för andra spelares klienter att de ska hoppa över interpoleringen vid en plötslig förflyttning som skriptet gjort på annat sätt |

`TeleportTo`, `MoveTo` och `OffsetBy` avvisar mål som ligger mer än 50 000 m från världsorigo eller som inte är tal. I stället för att flytta spelaren skriver de `Attempted to teleport further than the maximum allowed bounds.` eller `Attempted to move player further than the maximum allowed bounds.` i loggen.

## Gravitation och rörelselås [#gravity-and-immobilize]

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

`SetOverrideGravity` ersätter gravitationen som påverkar spelaren, inklusive gravitationszoner, fram till anropet till `ResetOverrideGravity()`. `alignmentMode` anger hur spelaren orienteras efter gravitationen: `0` automatiskt, `1` aldrig, `2` omedelbart, `3` med rotationshastigheten `customAlignmentSpeed`.

`SetImmobilized(true)` håller spelaren på plats med ett rörelselås som fungerar oberoende av spelets egna rörelselås och därför inte åsidosätter dem. Alla skript på klienten delar detta enda lås, både världsskripten och skripten i alla inlästa props. `SetImmobilized(false)` eller `Reset()` från vilket skript som helst häver låset. En prop kan därmed frigöra en spelare som världen håller fast. `GetImmobilize()` returnerar `1` när låset är aktivt, `2` när spelaren bara hålls fast av något annat och `0` när spelaren kan röra sig fritt. Om världen måste hålla fast en spelare behöver skriptet kontrollera `GetImmobilize()` och aktivera låset på nytt.

`Reset()` skriver värdena i tabellerna ovan, återställer gravitationen, tar bort planbegränsningen och häver skriptens gemensamma rörelselås. Rörelsekapseln och kollisionslagren påverkas inte.

## Exempel [#example]

Den här zonen med låg gravitation är ett världsskript på en collider som fungerar som utlösare. Det ändrar hopp och gravitation för varje spelare som går in i zonen, på den spelarens egen klient, och återställer värdena när spelaren går ut.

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

Zonen kan provas med Build & Test. En värld som startas med Build & Test körs i en lokal testinstans med en ensam spelare. För att kontrollera att en andra spelare bara påverkas när den spelaren själv går in i zonen behöver världen laddas upp och samma instans öppnas från en andra klient.

## Vidare läsning [#related]

[CVR:s API](cvr-bindings.md#localplayer) beskriver resten av `LocalPlayer`, inklusive `Respawn()`. [CVR:s insignaler](cvr-input.md) styr rörelsen via insignaler i stället för styrningen av spelarfiguren, och [Händelser](../events.md) listar utlösarhändelserna.
