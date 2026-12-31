---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController leest en regelt beweging van de lokale speler: snelheid, wrijving, sprongen, zwaartekracht, krachten, teleports, blokkade."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

Met `CVR.LocalPlayer.CharacterController` is de beweging van de lokale speler aan te passen, bijvoorbeeld voor zones met lage zwaartekracht, springplatforms, snelheidsboosts, teleports en instellingen voor zwemmen en vliegen. Het is een statische klasse met 138 API-elementen die altijd betrekking hebben op de lokale speler van de client die de code uitvoert.

## Beschikbaarheid en betrokken spelers [#where-it-works-and-whom-it-moves]

Alle getters (`Get*`, `Is*`, `Was*`, `Has*`, en `ConstrainVectorToPlane` en `ConstrainDirectionToPlane`) werken in wereldscripts, propscripts en avatarscripts. Alle aanroepen die iets wijzigen (setters, krachten, teleports, `PauseGroundConstraint`, `Reset`) werken in wereldscripts en propscripts en leiden in de huidige spelbuild tot een uitzondering in avatarscripts.

De aanroepen wijzigen alleen de lokale speler. Wereldscripts draaien echter op elke client en propscripts op elke client die de scripts toestaat. Een onvoorwaardelijke aanroep van `SetMaxWalkSpeed(6f)` in een prop beïnvloedt daardoor alle spelers van wie de client het propscript uitvoert, elk op de eigen client. Het spel beperkt deze aanroepen niet tot de wereld of de speler die de prop heeft gespawnd. Controleer daarom bij een triggergebeurtenis `player == LocalPlayer.PlayerObject`. Controleer bij een prop die alleen de speler mag beïnvloeden die de prop heeft gespawnd ook `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (in een wereld geeft die aanroep `Any` terug, geen `Self`).

Wanneer de speler de wereld verlaat, roept het spel `Reset()` aan, zodat de aanpassingen niet doorwerken in de volgende wereld. Binnen de wereld blijven ze van kracht totdat een script ze terugzet, `Reset()` aanroept of een setter van `CVRWorld` wordt uitgevoerd (zie hieronder). Net als elders in Unity gelden meters voor afstanden, meters per seconde voor snelheden en seconden voor tijdsduren.

## Bewegingsinstellingen van de wereld [#the-worlds-movement-settings]

De component `CVRWorld` van de wereld stelt enkele van dezelfde waarden in (zie [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Als Advanced Settings aanstaat, bepaalt Base Movement Speed de loop-, zwem- en vliegsnelheid. Jump Height bepaalt de sprongimpuls, gelijk aan de vierkantswortel van 36 maal de hoogte. De standaardhoogte van 1 geeft een impuls van 6, en een hoogte van 2 ongeveer 8,5. Zonder Advanced Settings schrijft de component de waarden 2 en 6. Dat gebeurt bij het laden van de wereld en telkens wanneer een UnityEvent `ApplyMovementSettings` of een van de setters van `CVRWorld` aanroept, zoals `SetBaseMovementSpeed`, `SetJumpHeight` of `SetGravity`. De vier waarden die het script heeft ingesteld, worden daarbij overschreven.

`Reset()` herstelt de standaardwaarden van het spel uit de onderstaande tabellen, ongeacht de waarden van `CVRWorld`. Lees in een wereld met eigen bewegingsinstellingen de waarden met de getters uit voordat ze worden aangepast en stel ze daarna weer in.

De snelheden zijn basissnelheden. Tijdens het sprinten vermenigvuldigt het spel de loop- en zwemsnelheid met de Sprint Multiplier van de wereld (standaard 2). Bij hurken en plat op de grond liggen gelden de factoren Crouch en Prone (0,5 en 0,3), behalve bij full-bodytracking. De factoren Strafe en In-Air Movement gelden bij zijwaarts bewegen en bewegen in de lucht. Het spel vermenigvuldigt de vliegsnelheid met Fly Multiplier (standaard 5, in VR alleen zolang de speler de springknop ingedrukt houdt, tenzij VR Fast Flight aanstaat) en tijdens sprinten nog eens met 2,5. Met de standaardfactoren kan een speler in desktopmodus door `SetMaxFlySpeed(10f)` met 50 m/s vliegen, of met 125 m/s tijdens het sprinten. Als de speler in de spelinstellingen Scale Movement Speed with Avatar Scale aanzet, vermenigvuldigt het spel alle snelheden bovendien met `LocalPlayer.GetPlaySpaceScale()`, begrensd tussen 0,05 en 1. Met een kleine avatar beweegt de speler daardoor langzamer.

## Collider en grondcontact [#collider-and-ground]

| Instelling | Lezen | Schrijven | Waarde na `Reset()` |
| --- | --- | --- | --- |
| Middelpunt van de collider | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Afmetingen van de collider | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Middelpunt van de beweging | `Vector3 GetWorldCenter()` | | |
| Bewegingscapsule | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | blijft ongewijzigd |
| Maximale hellingshoek in graden | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Overschrijving van de maximale hellingshoek | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Opstaphoogte | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Offset voor steun op randen | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Extra hoogte voor steun op randen | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Lagen waarmee de speler botst | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | blijft ongewijzigd |
| Speler op de grond houden | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Grondtoestand (alleen-lezen) | Betekenis |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Raakt nu de grond, of raakte die tijdens de vorige bewegingsstap |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Raakt grond waarvan de helling binnen de limiet valt |
| `bool IsGrounded()`, `bool WasGrounded()` | Staat op begaanbare grond |
| `Vector3 GetLandedVelocity()` | Snelheidsvector bij de laatste landing |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Toestand van de grondbegrenzing |

Met `void PauseGroundConstraint(float seconds = 0.1f)` kan de speler gedurende de opgegeven tijd loskomen van de grond. Roep de functie vlak voor het omhoog lanceren of duwen van de speler aan, anders houdt de controller de speler op de grond.

| Vlakbegrenzing | Betekenis |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Beperkt de beweging tot het vlak met die normaalvector, bijvoorbeeld `Vector3.forward` voor een zijaanzicht |
| `void ResetPlaneConstraint()` | Heft de begrenzing op. `Reset()` doet dit ook |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | De huidige begrenzing |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projecteert eigen vectoren op dat vlak |

## Platforms en fysicaobjecten [#platforms-and-physics-objects]

| Instelling | Lezen | Schrijven | Waarde na `Reset()` |
| --- | --- | --- | --- |
| Meebewegen met het platform onder de voeten | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Meedraaien met het platform | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Snelheidsvector van het platform behouden bij het verlaten ervan | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Rigidbodies wegduwen | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Duwkracht | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

Met `void IgnoreCollision(Collider collider, bool ignore)` kan de speler door een bepaalde collider heen bewegen of er weer mee botsen.

## Snelheden en wrijving [#speeds-and-friction]

| Instelling | Lezen | Schrijven | Waarde na `Reset()` |
| --- | --- | --- | --- |
| Loopsnelheid | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Minimale loopsnelheid bij analoge invoer | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Versnelling | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Afremmen tijdens het lopen | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Grondwrijving | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Maximale valsnelheid | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Afremmen tijdens het vallen | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Zijwaartse wrijving tijdens het vallen | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Bewegingscontrole in de lucht | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Vliegsnelheid | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Afremmen tijdens het vliegen | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Wrijving tijdens het vliegen | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Zwemsnelheid | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Afremmen tijdens het zwemmen | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Wrijving tijdens het zwemmen | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Drijfvermogen | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Afzonderlijke remwrijving gebruiken | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Remwrijving | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Afzonderlijke remvertraging gebruiken | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Remvertraging | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Neerwaartse kracht uitoefenen op het steunvlak | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Sterkte van die kracht | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

De huidige beweging is uit te lezen met `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` en `float GetFallingTime()`.

## Springen [#jumping]

| Instelling | Lezen | Schrijven | Waarde na `Reset()` |
| --- | --- | --- | --- |
| Springen toegestaan | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Aantal sprongen vóór de landing | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Sprongkracht | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maximale duur dat de springknop extra spronghoogte oplevert | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Maximale tijd vóór de landing waarin een druk op de springknop nog telt | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Maximale tijd na het verlaten van de grond waarin een druk op de springknop nog telt | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` en `int GetJumpCurrentCount()` geven informatie over de huidige sprong. Roep voor een dubbele sprong `SetJumpMaxCount(2)` aan.

## Krachten en snelheidsvector [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Geef voor `forceMode` een `UnityEngine.ForceMode` door, gecast naar `int`. De waarde van `(int)ForceMode.Force` is 0, die van `Impulse` 1, `VelocityChange` 2 en `Acceleration` 5. `LaunchCharacter` telt `launchVelocity` op bij de snelheidsvector van de speler. Elke vlag zorgt ervoor dat het betreffende deel van de snelheid (verticaal of horizontaal) in plaats daarvan wordt vervangen.

Dit springplatform bestaat uit een wereldscript op een triggercollider. Het lanceert elke speler die erop stapt op de eigen client van die speler.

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

## Positie, rotatie en teleports [#position-rotation-and-teleport]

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

`GetPosition()` geeft de positie van de speler terug, in desktopmodus die van het spelerobject en in VR het punt op de vloer onder de headset. `GetRotation()` geeft in desktopmodus de rotatie van het spelerobject terug en in VR de kijkrichting van de headset.

| Aanroep | Functie |
| --- | --- |
| `TeleportTo` | Verplaatst de speler naar `position`, wist de krachten en het platform waarop de speler stond en zet de snelheid op nul, tenzij `preserveVelocity` true is. `updateGround` zoekt de grond op de nieuwe locatie. Met `interpolate: false` zien andere spelers de speler meteen naar die locatie springen. Met `true` zien ze bij de overload zonder rotatie een vloeiende verplaatsing, terwijl de overload met rotatie altijd een sprong oplevert |
| `MoveTo`, `OffsetBy` | Verplaatsen de speler naar `position` of over `offset`, met behoud van de snelheidsvector |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Stellen de controller rechtstreeks in, zonder de VR-correctie van `TeleportTo` en `MoveTo`. In VR wijkt de uiteindelijke positie daardoor af met de offset van de speelruimte van de speler |
| `SignalDiscontinuity()` | Geeft de clients van andere spelers door dat ze een op een andere manier veroorzaakte positiesprong niet vloeiend moeten weergeven |

`TeleportTo`, `MoveTo` en `OffsetBy` weigeren een doel op meer dan 50.000 m van de oorsprong van de wereld of een doel dat geen getal is. Het spel verplaatst de speler dan niet en schrijft `Attempted to teleport further than the maximum allowed bounds.` of `Attempted to move player further than the maximum allowed bounds.` naar het logbestand.

## Zwaartekracht en bewegingsblokkade [#gravity-and-immobilize]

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

`SetOverrideGravity` overschrijft de zwaartekracht die de speler ondervindt, inclusief die van zwaartekrachtzones, totdat `ResetOverrideGravity()` wordt aangeroepen. `alignmentMode` bepaalt hoe de speler zich op de zwaartekracht uitlijnt. Bij `0` gebeurt dat automatisch, bij `1` nooit, bij `2` onmiddellijk en bij `3` met de snelheid `customAlignmentSpeed`.

`SetImmobilized(true)` houdt de speler op zijn plaats met een vergrendeling die naast de eigen bewegingsblokkades van het spel actief blijft, zodat die van het spel van kracht blijven. Alle scripts op deze client delen die ene vergrendeling, zowel die van de wereld als die van alle geladen props. Zodra een van die scripts `SetImmobilized(false)` of `Reset()` aanroept, wordt de vergrendeling vrijgegeven. Een prop kan daardoor de bewegingsblokkade opheffen die de wereld voor een speler heeft ingesteld. `GetImmobilize()` geeft `1` terug zolang deze vergrendeling actief is, `2` wanneer alleen iets anders de speler vasthoudt en `0` wanneer er geen blokkade actief is. Controleer `GetImmobilize()` en stel de vergrendeling opnieuw in wanneer een wereld de speler op zijn plaats moet houden.

`Reset()` schrijft de waarden uit de bovenstaande tabellen, wist de aangepaste zwaartekracht en de vlakbegrenzing en geeft de gedeelde bewegingsblokkade van scripts vrij. De bewegingscapsule en de botsingslagen blijven ongewijzigd.

## Voorbeeld [#example]

Deze zone met lage zwaartekracht bestaat uit een wereldscript op een triggercollider. Het past de sprong en zwaartekracht aan op de eigen client van elke speler die de zone betreedt en herstelt de waarden wanneer de speler de zone verlaat.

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

Test de zone met Build & Test. Een via Build & Test gestarte wereld draait in een lokale testinstantie met één speler. Upload de wereld en neem vanaf een tweede client deel aan dezelfde instantie om te controleren of de aanpassingen voor de tweede speler pas gelden zodra die zelf de zone betreedt.

## Verwante onderwerpen [#related]

De [CVR-API](cvr-bindings.md#localplayer) behandelt de overige API-elementen van `LocalPlayer`, waaronder `Respawn()`. [CVR-invoer](cvr-input.md) beschrijft hoe beweging via invoer is aan te sturen zonder de controller rechtstreeks te gebruiken. De triggergebeurtenissen staan bij [Gebeurtenissen](../events.md).
