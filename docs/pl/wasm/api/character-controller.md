---
title: LocalPlayer.CharacterController
description: "Odczyt i zmiana pozycji lokalnego gracza oraz parametrów jego ruchu, skoku i grawitacji w skryptach WASM za pomocą CVR.LocalPlayer.CharacterController."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Statyczna klasa `CVR.LocalPlayer.CharacterController` pozwala zmieniać sposób poruszania się lokalnego gracza, na przykład w strefach o obniżonej grawitacji, na platformach wybijających, przy teleportacji lub w celu chwilowego zwiększenia prędkości. Jej 138 funkcji hosta obejmuje obsługę kształtu kolidera i kontaktu z podłożem, ustawienia chodzenia, spadania, lotu i pływania, a także skoki, siły, teleportację i zastępowanie grawitacji świata.

Z powiązań mogą korzystać skrypty światów i propów. Metody odczytu pomijają sprawdzanie dostępu, a metody zmieniające stan sprawdzają jedynie właściciela z maską `Any`, więc w tym buildzie dowolny skrypt propa może zmienić sposób poruszania się lokalnego gracza. Przy wyładowaniu świata gra przywraca wszystkie ustawienia.

## Implementacja i nazwy importów [#where-it-lives]

| Warstwa | Typ |
| --- | --- |
| API C# używane przy kompilacji skryptu | `CVR.LocalPlayer` |
| Powiązania hosta w CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Powiązania hosta w grze | `LocalPlayerCharacterControllerBindings` |
| Klasa opakowująca, z której korzystają powiązania w grze | `CVRCharacterController` |

Nazwy importów w module `CVR` mają postać `CharacterController_fn_<Method>_<n>`, więc dwóm przeciążeniom `TeleportTo` odpowiadają `CharacterController_fn_TeleportTo_1` i `CharacterController_fn_TeleportTo_2`.

## Dostęp [#access]

| Rodzaj | Właściciel | Zakres dostępu | Dostępność |
| --- | --- | --- | --- |
| Metody odczytu (`Get*`, `Is*`, `Was*`, `Has*`) oraz `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Dostępne we wszystkich skryptach |
| Pozostałe metody (zapis ustawień, siły, teleportacja, `Reset`) | Any | Any | Dostępne dla skryptów światów i propów na każdym kliencie. W tym buildzie gra odmawia dostępu skryptom avatarów |

Oba linkery rejestrują powiązania dla całej klasy (`BindingManager.BindManualShared`). W tym buildzie metody zmieniające stan są dostępne dla skryptów światów i propów, niezależnie od tego, kto przywołał prop. Ma to znaczenie zwłaszcza w przypadku propów. Gdy skrypt propa wywołuje `SetMaxWalkSpeed`, zmienia ustawienia kontrolera ruchu lokalnego gracza na każdym kliencie, który wczytał prop. Aby ograniczyć zmianę do gracza, który przywołał prop, dodaj warunek przed wywołaniem, na przykład `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Przy wyładowaniu świata `WorldManager.OnWorldUnloaded` wywołuje `CVRCharacterController.Reset()` i przywraca pozostały stan globalny, dzięki czemu zmiany ustawień ruchu nie przenoszą się do następnego świata. Metodę `Reset()` można też wywołać ze skryptu.

## Kolider i kontakt z podłożem [#collider-and-grounding]

| Składowe | Uwagi |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Tylko do odczytu |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` ustawia limit nachylenia z powrotem na 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` przywraca domyślną wysokość stopnia, 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` przywraca odpowiednio wartości 0,5 i 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Przed wybiciem gracza w górę wstrzymaj działanie ograniczenia, które utrzymuje go przy podłożu |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Metody `Was*` zwracają stan z poprzedniego kroku symulacji |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Obsługa ograniczenia ruchu do jednej płaszczyzny |

## Platformy i interakcje z fizyką sceny [#platforms-and-physics-interaction]

| Składowe |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Prędkość, tarcie i hamowanie [#speeds-and-friction]

| Tryb | Składowe |
| --- | --- |
| Chodzenie | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Spadanie | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Latanie | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Pływanie | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Niezależne ustawienia hamowania | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Siła nacisku na podłoże | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Odczyt prędkości | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Skoki [#jumping]

| Składowe |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Siły i wektor prędkości [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

W argumencie `forceMode` przekaż wartość typu wyliczeniowego `UnityEngine.ForceMode` po konwersji na liczbę całkowitą.

## Pozycja, obrót i teleportacja [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` zwiększa licznik ciągłości ruchu lokalnego gracza, dzięki czemu inne systemy pomijają interpolację, gdy skrypt ręcznie zmieni jego pozycję. `TeleportTo` korzysta z mechanizmu teleportacji wbudowanego w kontroler.

## Grawitacja i unieruchomienie [#gravity-and-immobilize]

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

Parametr `alignmentMode` odpowiada wartości całkowitej elementu typu wyliczeniowego `GravitySystem.PlayerAlignmentMode` z gry. Dostępne wartości to `0` (Auto), `1` (Disabled), `2` (Instantly) i `3` (Custom, z prędkością określoną przez `customAlignmentSpeed`).

`SetImmobilized` zakłada na kontrolerze blokadę o określonej nazwie, dzięki czemu inne systemy mogą niezależnie utrzymywać własne blokady ruchu gracza.

`Reset()` przywraca domyślne ustawienia nachylenia, wysokości stopnia, stania na krawędzi, prędkości, tarcia i skoku, a także wyłącza zastępowanie grawitacji świata i zwalnia blokadę ruchu.

## Przykład [#example]

Po wejściu do strefy o obniżonej grawitacji skrypt zmienia ustawienia skoku i grawitacji wyłącznie na kliencie gracza, który do niej wszedł, a po jego wyjściu przywraca wartości domyślne.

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

## Powiązane tematy [#related]

Strona [Funkcje hosta CVR](cvr-bindings.md) opisuje pozostałe funkcje modułu `CVR`, a [Sterowanie w CVR](cvr-input.md) omawia ruch wywoływany przez sygnały sterowania, z pominięciem tego API kontrolera. Zasady dostępu do tych funkcji opisuje strona [Uprawnienia i kontrola dostępu](../permissions.md).
