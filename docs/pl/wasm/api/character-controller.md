---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController pozwala skryptowi WASM odczytywać i zmieniać parametry ruchu, skoku i grawitacji oraz pozycję lokalnego gracza."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Użyj `CVR.LocalPlayer.CharacterController`, żeby zmienić sposób poruszania się lokalnego gracza, na przykład w strefie słabej grawitacji, na platformie wybijającej, przy teleportacji lub przyspieszeniu. Ta statyczna klasa udostępnia 138 funkcji hosta. Obejmują one kształt kolidera, kontakt z podłożem, parametry chodzenia, spadania, latania i pływania, a także skoki, siły, teleportację i zmianę grawitacji.

Powiązania są dostępne zarówno w skryptach światów, jak i rekwizytów. Gettery nie sprawdzają dostępu, a każda metoda zmieniająca stan sprawdza tylko maskę właściciela `Any`. W tej kompilacji dowolny skrypt rekwizytu może więc zmienić sposób poruszania się lokalnego gracza. Po wyładowaniu świata gra przywraca wszystkie ustawienia.

## Gdzie znaleźć implementację

| Warstwa | Typ |
| --- | --- |
| API C#, względem którego kompilujesz skrypt | `CVR.LocalPlayer` |
| Powiązania hosta w CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Powiązania hosta w grze | `LocalPlayerCharacterControllerBindings` |
| Klasa opakowująca w grze wywoływana przez powiązania | `CVRCharacterController` |

Importy w module `CVR` mają nazwy w formacie `CharacterController_fn_<Method>_<n>`. Dwa przeciążenia `TeleportTo` to `CharacterController_fn_TeleportTo_1` i `CharacterController_fn_TeleportTo_2`.

## Dostęp

| Rodzaj | Właściciel | Zakres | Działanie |
| --- | --- | --- | --- |
| Gettery (`Get*`, `Is*`, `Was*`, `Has*`) oraz `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Działają w każdym skrypcie |
| Pozostałe (settery, siły, teleportacja, `Reset`) | Any | Any | Działają w skryptach światów i w skryptach rekwizytów na każdym kliencie. W tej kompilacji gra odmawia dostępu skryptom awatarów |

Oba linkery rejestrują powiązania dla całej klasy (`BindingManager.BindManualShared`). W tej kompilacji metody zmieniające stan są dostępne również w skryptach rekwizytów na klientach graczy, którzy ich nie przywołali. Gdy skrypt rekwizytu wywołuje `SetMaxWalkSpeed`, robi to na każdym kliencie, który ma załadowany rekwizyt, i zmienia kontroler lokalnego gracza na każdym z nich. Jeśli zmiana ma dotyczyć tylko gracza, który przywołał rekwizyt, dodaj warunek przed wywołaniem, na przykład `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Przy wyładowywaniu świata `WorldManager.OnWorldUnloaded` wywołuje `CVRCharacterController.Reset()` i przywraca także pozostały stan globalny. Dzięki temu ustawienia nie przechodzą do następnego świata. Możesz też wywołać `Reset()` w skrypcie.

## Kolider i kontakt z podłożem

| Składowe | Uwagi |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Tylko do odczytu |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` przywraca limit nachylenia wynoszący 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` przywraca wartość 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` przywraca wartości 0,5 i 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Wstrzymaj ograniczenie do podłoża przed wybiciem gracza w górę |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` dotyczy poprzedniego kroku symulacji |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Ograniczają ruch do płaszczyzny |

## Platformy i interakcje fizyczne

| Składowe |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Prędkość i tarcie

| Tryb | Składowe |
| --- | --- |
| Chodzenie | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Spadanie | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Latanie | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Pływanie | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Osobne ustawienia hamowania | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Siła nacisku na podłoże | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Odczyt prędkości | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Skoki

| Składowe |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Siły i wektor prędkości

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Jako `forceMode` przekaż wartość całkowitą typu `UnityEngine.ForceMode`.

## Pozycja, obrót i teleportacja

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`SignalDiscontinuity()` zwiększa licznik ciągłości ruchu lokalnego gracza. Dzięki temu inne systemy nie interpolują ruchu przez skok pozycji, który wywołasz ręcznie. `TeleportTo` korzysta z mechanizmu teleportacji samego kontrolera.

## Grawitacja i unieruchomienie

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

`alignmentMode` przyjmuje wartość całkowitą typu `GravitySystem.PlayerAlignmentMode` z gry. Dostępne wartości to `0` Auto, `1` Disabled, `2` Instantly i `3` Custom (używa `customAlignmentSpeed`).

`SetImmobilized` zakłada na kontrolerze blokadę o określonej nazwie. Blokady innych systemów, które też mogą unieruchomić gracza, działają niezależnie.

`Reset()` przywraca domyślne ustawienia nachylenia, wysokości kroku, stania na krawędzi, prędkości, tarcia i skoku. Usuwa też zmianę grawitacji i zwalnia blokadę ruchu.

## Przykład

W tej strefie słabej grawitacji parametry skoku i grawitacji zmieniają się tylko na kliencie gracza, który do niej wejdzie. Po wyjściu ze strefy wracają do wartości domyślnych.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## Zobacz też

Na stronie [Funkcje hosta CVR](cvr-bindings.md) znajdziesz resztę modułu `CVR`. Strona [Sterowanie w CVR](cvr-input.md) opisuje sterowanie ruchem za pomocą sygnałów sterowania, z pominięciem kontrolera. Zobacz też [Uprawnienia i kontrola dostępu](../permissions.md).
