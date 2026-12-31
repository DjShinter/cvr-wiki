---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController odczytuje i zmienia ruch lokalnego gracza: prędkości, tarcie, skoki, grawitację, siły, teleportacje i unieruchomienie."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController` pozwala zmieniać sposób poruszania się gracza przy danym komputerze, na przykład tworzyć strefy o obniżonej grawitacji, platformy wybijające, zwiększać prędkość, teleportować oraz regulować pływanie i latanie. Jest to statyczna klasa ze 138 składowymi. Zawsze oddziałuje na lokalnego gracza na kliencie wykonującym daną linię kodu.

## Dostępność i zakres oddziaływania [#where-it-works-and-whom-it-moves]

Wszystkie metody odczytu (`Get*`, `Is*`, `Was*`, `Has*` oraz `ConstrainVectorToPlane` i `ConstrainDirectionToPlane`) działają w skryptach światów, propów i avatarów. Wszystkie metody wprowadzające zmiany (metody zapisu, siły, teleportacja, `PauseGroundConstraint`, `Reset`) działają w skryptach światów i propów, a w bieżącym buildzie gry zgłaszają wyjątek w skryptach avatarów.

Wywołania zmieniają wyłącznie lokalnego gracza, lecz skrypty świata działają na każdym kliencie, a skrypty propa na każdym kliencie, który zezwala na ich uruchamianie. Bezwarunkowe wywołanie `SetMaxWalkSpeed(6f)` w propie zmienia więc prędkość każdego gracza, którego klient wykonuje skrypt propa, na jego własnym kliencie. Gra nie ogranicza tych wywołań do świata ani gracza, który przywołał propa. Dodaj odpowiednie warunki w skrypcie. W zdarzeniu wyzwalacza sprawdź `player == LocalPlayer.PlayerObject`, a w propie, który ma oddziaływać wyłącznie na gracza, który go przywołał, sprawdź `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (w świecie to wywołanie zwraca `Any`, a nie `Self`).

Gdy gracz opuszcza świat, gra wywołuje `Reset()`, dzięki czemu zmienione ustawienia nie przechodzą do kolejnego świata. W obrębie świata obowiązują do czasu ich ponownej zmiany, wywołania `Reset()` lub wykonania metody zapisu komponentu `CVRWorld` (opis poniżej). Odległości wyraża się w metrach, prędkości w metrach na sekundę, a czas w sekundach, zgodnie z jednostkami stosowanymi w Unity.

## Ustawienia ruchu w świecie [#the-worlds-movement-settings]

Komponent świata `CVRWorld` zapisuje część tych samych wartości (zobacz [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Przy włączonej opcji Advanced Settings pole Base Movement Speed określa prędkość chodzenia, pływania i latania, a Jump Height określa impuls skoku równy pierwiastkowi kwadratowemu z iloczynu 36 i wysokości. Domyślna wysokość 1 daje impuls 6, a wysokość 2 około 8,5. Przy wyłączonej opcji Advanced Settings komponent zapisuje odpowiednio 2 i 6. Zapisuje je przy wczytaniu świata i ponownie za każdym razem, gdy zdarzenie UnityEvent wywoła `ApplyMovementSettings` lub jedną z metod zapisu komponentu `CVRWorld`, takich jak `SetBaseMovementSpeed`, `SetJumpHeight` lub `SetGravity`. Nadpisuje w ten sposób wszystkie cztery wartości ustawione przez skrypt.

`Reset()` nie przywraca wartości komponentu `CVRWorld`. Zapisuje domyślne wartości gry podane w poniższych tabelach. W świecie z własnymi ustawieniami ruchu odczytaj wartości odpowiednimi metodami przed zmianą, a potem samodzielnie je przywróć.

Podane prędkości są prędkościami bazowymi. Podczas sprintu gra mnoży prędkość chodzenia i pływania przez wartość ustawienia świata Sprint Multiplier (domyślnie 2). Przy kucaniu i leżeniu stosuje odpowiednio mnożniki Crouch i Prone (0,5 i 0,3), z wyjątkiem śledzenia całego ciała. Mnożniki Strafe i In-Air Movement obowiązują podczas ruchu w bok i w powietrzu. Prędkość lotu gra mnoży przez Fly Multiplier (domyślnie 5, w VR jedynie podczas przytrzymywania przycisku skoku, chyba że włączono VR Fast Flight) oraz przez dodatkowe 2,5 podczas sprintu. Przy domyślnych mnożnikach `SetMaxFlySpeed(10f)` pozwala zatem graczowi w trybie desktopowym latać z prędkością 50 m/s lub 125 m/s podczas sprintu. Jeśli gracz włączy w ustawieniach gry opcję Scale Movement Speed with Avatar Scale, każdą prędkość gra dodatkowo mnoży przez `LocalPlayer.GetPlaySpaceScale()` ograniczone do zakresu od 0,05 do 1, więc na małym avatarze gracz porusza się wolniej.

## Kolider i podłoże [#collider-and-ground]

| Ustawienie | Odczyt | Zapis | Wartość po `Reset()` |
| --- | --- | --- | --- |
| Środek kolidera | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` |  |  |
| Rozmiar kolidera | `float GetColliderRadius()`, `float GetColliderHeight()` |  |  |
| Środek ruchu | `Vector3 GetWorldCenter()` |  |  |
| Kapsuła ruchu | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | bez zmian |
| Limit nachylenia w stopniach | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Zastąpienie limitu nachylenia | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Wysokość stopnia | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Margines stania na krawędzi | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Dodatkowa wysokość stania na krawędzi | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Warstwy, z którymi gracz koliduje | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | bez zmian |
| Utrzymywanie gracza przy podłożu | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Stan kontaktu z podłożem (tylko do odczytu) | Znaczenie |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Kontakt z podłożem obecnie lub w poprzednim kroku ruchu |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Kontakt z podłożem o nachyleniu mieszczącym się w limicie |
| `bool IsGrounded()`, `bool WasGrounded()` | Stanie na podłożu, po którym można chodzić |
| `Vector3 GetLandedVelocity()` | Prędkość w chwili ostatniego lądowania |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Stan utrzymywania gracza przy podłożu |

`void PauseGroundConstraint(float seconds = 0.1f)` pozwala graczowi oderwać się od podłoża na określony czas. Wywołaj tę metodę tuż przed wybiciem lub popchnięciem gracza w górę, ponieważ w przeciwnym razie kontroler utrzyma go przy podłożu.

| Ograniczenie ruchu do płaszczyzny | Znaczenie |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Ogranicza ruch do płaszczyzny o podanej normalnej, na przykład `Vector3.forward` dla widoku z boku |
| `void ResetPlaneConstraint()` | Usuwa ograniczenie. To samo robi `Reset()` |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Bieżące ograniczenie |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Rzutują przekazane wektory na tę płaszczyznę |

## Platformy i obiekty fizyczne [#platforms-and-physics-objects]

| Ustawienie | Odczyt | Zapis | Wartość po `Reset()` |
| --- | --- | --- | --- |
| Ruch wraz z platformą pod stopami | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Obrót wraz z platformą | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Zachowanie prędkości platformy po jej opuszczeniu | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Popychanie obiektów z komponentem Rigidbody | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Siła popychania | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` pozwala graczowi przechodzić przez wskazany kolider lub ponownie z nim kolidować.

## Prędkości i tarcie [#speeds-and-friction]

| Ustawienie | Odczyt | Zapis | Wartość po `Reset()` |
| --- | --- | --- | --- |
| Prędkość chodzenia | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Minimalna prędkość chodzenia przy sterowaniu analogowym | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Przyspieszenie | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Hamowanie podczas chodzenia | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Tarcie o podłoże | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Limit prędkości spadania | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Hamowanie podczas spadania | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Tarcie boczne podczas spadania | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Sterowanie w powietrzu | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Prędkość latania | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Hamowanie podczas latania | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Tarcie podczas latania | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Prędkość pływania | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Hamowanie podczas pływania | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Tarcie podczas pływania | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Wyporność | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Osobne tarcie przy hamowaniu | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Tarcie przy hamowaniu | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Osobne opóźnienie przy hamowaniu | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Opóźnienie przy hamowaniu | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Nacisk na obiekt, na którym stoi gracz | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Siła tego nacisku | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Bieżące parametry ruchu można odczytać metodami `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` i `float GetFallingTime()`.

## Skoki [#jumping]

| Ustawienie | Odczyt | Zapis | Wartość po `Reset()` |
| --- | --- | --- | --- |
| Zezwolenie na skakanie | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Liczba skoków przed lądowaniem | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Impuls skoku | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maksymalny czas przytrzymania przycisku zwiększający wysokość skoku | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Wyprzedzenie lądowania, przy którym naciśnięcie skoku nadal jest uwzględniane | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Czas od oderwania od podłoża, w którym naciśnięcie skoku nadal jest uwzględniane | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

Metody `float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` i `int GetJumpCurrentCount()` informują o trwającym skoku. Aby umożliwić graczowi podwójny skok, wywołaj `SetJumpMaxCount(2)`.

## Siły i wektor prędkości [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

W argumencie `forceMode` przekaż wartość typu `UnityEngine.ForceMode` po konwersji na `int`. Wartość `(int)ForceMode.Force` wynosi 0, `Impulse` 1, `VelocityChange` 2, a `Acceleration` 5. Metoda `LaunchCharacter` dodaje `launchVelocity` do prędkości gracza, a włączenie odpowiedniej flagi powoduje zastąpienie danej składowej prędkości (pionowej lub poziomej).

Poniższy skrypt świata, umieszczony na obiekcie z koliderem w trybie Is Trigger, tworzy platformę wybijającą. Wybija każdego gracza, który na nią wejdzie, na jego własnym kliencie:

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

## Pozycja, obrót i teleportacja [#position-rotation-and-teleport]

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

`GetPosition()` zwraca pozycję gracza, czyli obiektu gracza w trybie desktopowym, a w VR punkt na podłodze pod goglami. `GetRotation()` zwraca obrót obiektu gracza w trybie desktopowym, a w VR kierunek ustawienia gogli.

| Wywołanie | Działanie |
| --- | --- |
| `TeleportTo` | Przenosi gracza na pozycję `position`, zeruje siły, usuwa powiązanie z platformą, na której stał gracz, i zeruje prędkość, chyba że `preserveVelocity` ma wartość true. Parametr `updateGround` wyszukuje podłoże w nowym miejscu. Przy `interpolate: false` inni gracze widzą natychmiastowy przeskok. Przy `true` przeciążenie bez obrotu pozwala im zobaczyć płynny ruch, a przeciążenie z obrotem zawsze powoduje przeskok |
| `MoveTo`, `OffsetBy` | Przenoszą gracza na pozycję `position` lub przesuwają go o `offset`, zachowując prędkość |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Ustawiają kontroler bezpośrednio, bez korekty VR stosowanej przez `TeleportTo` i `MoveTo`, więc w VR pozycja gracza będzie uwzględniać dodatkowe przesunięcie wynikające z położenia jego przestrzeni gry |
| `SignalDiscontinuity()` | Informuje klientów innych graczy, aby pominęli wygładzanie przeskoku wykonanego innym sposobem |

Metody `TeleportTo`, `MoveTo` i `OffsetBy` odrzucają pozycję docelową oddaloną o ponad 50 000 m od początku układu współrzędnych świata lub zawierającą wartość, która nie jest liczbą. W takim przypadku zamiast przemieścić gracza, zapisują w logu `Attempted to teleport further than the maximum allowed bounds.` lub `Attempted to move player further than the maximum allowed bounds.`.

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

`SetOverrideGravity` zastępuje grawitację działającą na gracza, w tym grawitację ze stref grawitacji, aż do wywołania `ResetOverrideGravity()`. Parametr `alignmentMode` określa, jak gracz ustawia się względem nowej grawitacji. Wartość `0` oznacza automatyczne ustawianie, `1` brak ustawiania, `2` natychmiastowe ustawianie, a `3` ustawianie z prędkością `customAlignmentSpeed`.

`SetImmobilized(true)` zatrzymuje gracza w miejscu za pomocą blokady, która działa niezależnie od blokad nakładanych przez samą grę. Wszystkie skrypty na danym kliencie, zarówno świata, jak i wczytanych propów, współdzielą tę jedną blokadę. Wywołanie `SetImmobilized(false)` lub `Reset()` przez dowolny z nich ją zwalnia, więc prop może odblokować gracza unieruchomionego przez świat. Metoda `GetImmobilize()` zwraca `1`, gdy ta blokada jest aktywna, `2`, gdy gracza unieruchamia wyłącznie inna blokada, i `0`, gdy żadna blokada nie jest aktywna. Jeśli świat musi utrzymać gracza w miejscu, sprawdź `GetImmobilize()` i ponownie włącz blokadę.

`Reset()` zapisuje wartości podane w powyższych tabelach, wyłącza zastępowanie grawitacji i ograniczenie ruchu do płaszczyzny oraz zwalnia wspólną blokadę ruchu skryptów. Nie zmienia kapsuły ruchu ani warstw kolizji.

## Przykład [#example]

Ten skrypt świata umieszczony na obiekcie z koliderem w trybie Is Trigger tworzy strefę o obniżonej grawitacji. Zmienia skok i grawitację każdego gracza, który wejdzie do strefy, na jego własnym kliencie, a przy wyjściu przywraca poprzednie ustawienia:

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

Przetestuj strefę za pomocą Build & Test. Świat uruchomiony przez Build & Test umieszcza gracza samotnie w lokalnej instancji testowej. Aby sprawdzić, czy drugi gracz odczuje zmianę dopiero po wejściu do strefy, prześlij świat i dołącz do tej samej instancji z drugiego klienta.

## Powiązane tematy [#related]

Strona [API CVR](cvr-bindings.md#localplayer) opisuje pozostałe składowe `LocalPlayer`, w tym `Respawn()`. [Sterowanie w CVR](cvr-input.md) pozwala sterować ruchem poprzez sygnały sterowania zamiast kontrolera, a strona [Zdarzenia](../events.md) zawiera wykaz zdarzeń wyzwalaczy.
