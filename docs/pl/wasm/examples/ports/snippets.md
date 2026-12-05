---
title: Porty przykładów UdonSharp
description: "Sześć krótkich przykładów UdonSharp z dokumentacji VRChat wraz z portami do CVR WASM, od obracającej się kostki po komunikację między komponentami skryptu."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

To sześć przykładów UdonSharp, od których zwykle zaczyna się naukę pisania skryptów dla światów w VRChat. Obok każdego znajdziesz wersję dla CVR WASM i opis zmian.

## 1. Obracająca się kostka

Kostka obraca się wokół osi Y z prędkością 90°/s. To najprostszy port w zestawie, bo wystarczy zmienić klasę bazową. Tak wygląda oryginał w UdonSharp.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Wersja dla CVR WASM wygląda tak.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Zamień `UdonSharpBehaviour` na `WasmBehaviour` i oznacz klasę jako `partial`, ponieważ mechanizm powiązań generuje drugą część klasy.

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ustawienia gracza

Ten przykład można już przenieść prawie bez zmian. Skrypty świata VRChat wywołują `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` i `SetGravityStrength` na `VRCPlayerApi`. W CVR kontroler lokalnego gracza jest dostępny przez `LocalPlayer.CharacterController` i oferuje `SetJumpImpulse`, `SetMaxWalkSpeed` i `SetOverrideGravity`. Osobnej metody ustawiania prędkości biegu nie ma. Port dodatkowo przywraca ustawienia kontrolera w `OnDestroy`. Tak wyglądają wywołania w UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Najbliższy odpowiednik w CVR WASM wygląda tak.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` przyjmuje tryb ustawiania gracza względem grawitacji jako `int`. W grze `GravitySystem.PlayerAlignmentMode` przyjmuje wartości `Auto` (0), `Disabled` (1), `Instantly` (2) i `Custom` (3).

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interakcja

Kliknięcie obiektu GameObject go dezaktywuje. Tak wygląda przykład w UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

W CVR WASM wygląda tak.

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

W CVR nie można przesłonić `Interact()`. Dodaj do obiektu komponent CCK `CVRInteractable` z akcją `OnInteractDown` i operacją `MethodCall`. Ustaw w niej UnityEvent tak, aby wywoływał `OnInteracted`. Metoda musi być `public` i mieć atrybut `[ExternallyVisible]`. Strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md) opisuje, jak trwałe wywołania trafiają do modułu WASM.

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportacja gracza

Kliknięcie teleportuje lokalnego gracza w miejsce i z orientacją wskazanymi przez transformację. Tak wygląda przykład w UdonSharp.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

W CVR WASM wygląda tak.

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

Zamień `Networking.LocalPlayer.TeleportTo(...)` na `LocalPlayer.CharacterController.TeleportTo(...)`. W CVR nie ma argumentu ustawiającego orientację przy pojawieniu się gracza. Możesz za to wybrać, czy interpolować ruch, ponownie dopasować gracza do podłoża i zachować bieżącą prędkość. Podepnij metodę przez `CVRInteractable`, tak jak w przykładzie interakcji.

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pobieranie listy graczy

Ten przykład wypisuje wszystkich graczy w instancji. Tak wygląda w UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

W CVR WASM wygląda tak.

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

W CVR WASM zmienia się sposób pobierania listy i odczytu nazw graczy.

| UdonSharp | CVR WASM |
| --- | --- |
| Kod wywołujący alokuje tablicę o maksymalnym rozmiarze | `Player.GetAllPlayers()` zwraca nową tablicę `Player[]` o dopasowanym rozmiarze |
| Właściwość `.displayName` | Metoda `.GetUsername()` |
| Trzeba samodzielnie pomijać puste elementy | Tablica nie ma pustych elementów, ale proste sprawdzenie niczemu nie szkodzi |

Jeśli chcesz pobrać wszystkich poza sobą, użyj `Player.GetRemotePlayers()`.

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Komunikacja między komponentami skryptu

Przykład Udon pokazuje cztery operacje. Odczytuje pole innego komponentu skryptu, wywołuje jego metodę, rozsyła zdarzenie do wszystkich i wysyła je do właściciela. W CVR rolę właściciela pełni gracz zarządzający stanem, którego wybiera skrypt. W WASM pierwsze dwie operacje to zwykły kod C#, a pozostałe wymagają jawnego wysłania wiadomości sieciowej.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (bezpośredni dostęp do pola, bo oba komponenty skryptu są w tym samym module WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` i jednobajtowy znacznik |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Port umieszcza dwa komponenty skryptu (`CommsExample`, `AnotherExample`) w jednym pliku. Każdy subskrybuje `Networking.OnReceiveMessage` i wybiera metodę obsługi na podstawie pierwszego bajtu wiadomości. `CommsExample.DoStuff()` rozsyła `MSG_NETWORK_EVENT_STUFF`. Po odebraniu tej wiadomości `NetworkEventStuff()` zmienia `other.publicBoolean`, wywołuje `other.RunMethod()` i wysyła `MSG_DO_OWNER_STUFF` do gracza zarządzającego stanem. CVR nie przypisuje właściciela każdemu obiektowi, a `Networking.GetInstanceOwner()` w obecnej kompilacji gry nie zwraca rzeczywistego gracza. Dlatego `GetAuthority()` wybiera z `Player.GetAllPlayers()` gracza z najniższym identyfikatorem sieciowym. Każdy klient wybiera tę samą osobę (ten schemat opisuje strona [Komunikacja sieciowa](/wasm/networking#authority-patterns)).

Port wymaga więcej kodu niż wersja Udon, bo moduł domyślnie nie obsługuje refleksji. Zamiast wyszukiwać metodę po nazwie, przypisz ją do jednobajtowego znacznika we własnym kodzie obsługi wiadomości. Wiadomości zapisuj przez `BufferWriter`, a odczytuj przez `BufferReader`.

Kod źródłowy znajdziesz w pliku [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
