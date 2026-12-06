---
title: Porty przykładów UdonSharp
description: "Sześć krótkich przykładów z dokumentacji VRChat w wersjach UdonSharp i CVR WASM, od obrotu kostki po komunikację między komponentami skryptu."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Od tych sześciu przykładów UdonSharp zwykle zaczyna się naukę pisania skryptów do światów VRChat. Każdemu z nich towarzyszy port do CVR WASM wraz z opisem zmian.

## 1. Obrót kostki [#1-spinning-cube]

Kostka obraca się wokół osi Y z prędkością 90°/s. To najprostszy port w zestawie, ponieważ do zachowania tego działania wystarcza zmiana klasy bazowej. Poniżej znajduje się oryginał w UdonSharp.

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

Ten sam obrót w CVR WASM realizuje poniższy skrypt.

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

W porcie klasę bazową `UdonSharpBehaviour` zastępuje `WasmBehaviour`, a deklaracja wymaga modyfikatora `partial`, ponieważ pozostałą część klasy generuje mechanizm powiązań.

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ustawienia gracza [#2-player-settings]

Ten przykład można już przenieść niemal bez zmian. W światach VRChat skrypty korzystają z metod `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` i `SetGravityStrength` dostępnych w `VRCPlayerApi`. W CVR dostęp do kontrolera ruchu lokalnego gracza daje `LocalPlayer.CharacterController`. Kontroler ma metody `SetJumpImpulse`, `SetMaxWalkSpeed` i `SetOverrideGravity`, lecz nie pozwala osobno ustawić prędkości biegu. Port dodatkowo przywraca ustawienia kontrolera w `OnDestroy`. Poniższy fragment pokazuje wywołania z wersji UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Najbliższy odpowiednik w CVR WASM korzysta z kontrolera ruchu.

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

Metoda `SetOverrideGravity` przyjmuje tryb ustawiania gracza względem grawitacji jako `int`. Poszczególnym trybom `GravitySystem.PlayerAlignmentMode` odpowiadają w grze wartości `Auto` (0), `Disabled` (1), `Instantly` (2) i `Custom` (3).

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interakcja z obiektem [#3-interact]

W tym przykładzie kliknięcie obiektu GameObject powoduje jego dezaktywację. W UdonSharp obsługuje ją poniższy skrypt.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

W CVR WASM tę samą operację wykonuje poniższa metoda.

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

W CVR nie ma metody `Interact()` do przesłonięcia, więc dodaj do obiektu komponent CCK `CVRInteractable` z akcją `OnInteractDown` i operacją `MethodCall`. W tej operacji skonfiguruj UnityEvent tak, aby wywoływało metodę `OnInteracted`, która musi być `public` i mieć atrybut `[ExternallyVisible]`. Drogę trwałych wywołań do modułu WASM opisuje strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md).

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportacja gracza [#4-teleport-player]

Po kliknięciu lokalny gracz trafia do miejsca i przyjmuje orientację określone przez transformację docelową. Wersja UdonSharp realizuje to w poniższy sposób.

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

Wersja CVR WASM korzysta z kontrolera ruchu lokalnego gracza.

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

Odpowiednikiem `Networking.LocalPlayer.TeleportTo(...)` jest `LocalPlayer.CharacterController.TeleportTo(...)`. W CVR wywołanie nie ma argumentu określającego orientację przy pojawieniu się gracza. Można za to określić, czy interpolować ruch, ponownie dopasować gracza do podłoża i zachować jego bieżącą prędkość. Powiąż metodę z komponentem `CVRInteractable` tak samo jak w przykładzie interakcji z obiektem.

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pobieranie listy graczy [#5-get-players]

Poniższy skrypt UdonSharp wypisuje wszystkich graczy w instancji.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Port do CVR WASM wypisuje tę samą listę.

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

W obu wersjach tablica graczy powstaje w inny sposób. Różni się także odczyt nazw graczy i obsługa pustych elementów.

| UdonSharp | CVR WASM |
| --- | --- |
| Kod wywołujący alokuje tablicę o rozmiarze równym górnemu limitowi graczy | `Player.GetAllPlayers()` za każdym razem zwraca nową tablicę `Player[]` o rozmiarze odpowiadającym liczbie graczy |
| Właściwość `.displayName` | Metoda `.GetUsername()` |
| Kod musi sam pomijać puste elementy | Tablica nie zawiera pustych elementów, ale proste sprawdzenie ma niewielki koszt |

Do pobrania listy bez lokalnego gracza użyj `Player.GetRemotePlayers()`.

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Komunikacja między komponentami skryptu [#6-cross-behaviour-communication]

Przykład Udon pokazuje cztery sposoby komunikacji. Skrypt odczytuje pole innego komponentu, wywołuje jego metodę, rozsyła zdarzenie do wszystkich i wysyła je do właściciela. W CVR rolę właściciela przejmuje gracz, któremu skrypt powierza zarządzanie stanem. Pierwsze dwie operacje w WASM wykonuje zwykły kod C#, a obie operacje sieciowe nadal wymagają jawnego wysłania wiadomości.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (bezpośredni dostęp do pola, ponieważ oba komponenty skryptu należą do tego samego modułu WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` z jednobajtowym znacznikiem |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Oba komponenty skryptu, `CommsExample` i `AnotherExample`, znajdują się w jednym pliku. Każdy subskrybuje zdarzenie `Networking.OnReceiveMessage` i dobiera metodę obsługi na podstawie znacznika w pierwszym bajcie wiadomości. Metoda `CommsExample.DoStuff()` rozsyła `MSG_NETWORK_EVENT_STUFF`, a po odebraniu tej wiadomości `NetworkEventStuff()` zmienia `other.publicBoolean`, wywołuje `other.RunMethod()` i wysyła `MSG_DO_OWNER_STUFF` do gracza zarządzającego stanem. CVR nie przypisuje właścicieli poszczególnym obiektom, a w obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. Dlatego `GetAuthority()` wybiera z listy `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym, co daje ten sam wynik na każdym kliencie. Ten schemat omawia strona [Komunikacja sieciowa](/wasm/networking#authority-patterns).

Port wymaga więcej kodu niż wersja Udon, ponieważ moduł domyślnie nie obsługuje refleksji. Kod obsługi wiadomości musi więc przypisać metody do jednobajtowych znaczników, zamiast wyszukiwać metody po nazwie. Do zapisu wiadomości służy `BufferWriter`, a do odczytu `BufferReader`.

Kod źródłowy portu znajduje się w pliku [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
