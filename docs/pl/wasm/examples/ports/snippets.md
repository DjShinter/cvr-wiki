---
title: Porty przykładów UdonSharp
description: "Sześć krótkich przykładów UdonSharp z dokumentacji VRChat i ich porty do CVR WASM, od obracającej się kostki po komunikację między komponentami skryptu."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Od tych sześciu fragmentów kodu UdonSharp zwykle zaczyna się nauka pisania skryptów do światów VRChat. Obok każdego znajduje się port do CVR WASM z opisem wprowadzonych zmian.

## 1. Obrót kostki [#1-spinning-cube]

Kostka obraca się wokół osi Y z prędkością 90°/s. To najprostszy port w zestawie, ponieważ wystarczy zmienić klasę bazową. Oryginał w UdonSharp wygląda następująco.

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

Wersja dla CVR WASM ma taką postać.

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

W miejsce `UdonSharpBehaviour` pojawia się `WasmBehaviour`. Klasa musi być zadeklarowana jako `partial`, ponieważ podczas budowania CCK generuje drugą część jej deklaracji.

Kod źródłowy: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ustawienia gracza [#2-player-settings]

Ten przykład można teraz przenieść niemal bez zmian. W światach VRChat skrypty konfigurują ruch za pomocą metod `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` i `SetGravityStrength` typu `VRCPlayerApi`. W CVR kontroler ruchu lokalnego gracza jest udostępniany przez `LocalPlayer.CharacterController` i ma metody `SetJumpImpulse`, `SetMaxWalkSpeed` oraz `SetOverrideGravity`, jednak nie ma osobnej metody zapisu prędkości biegu. Port przywraca również ustawienia kontrolera w `OnDestroy`. W UdonSharp służą do konfiguracji następujące wywołania.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Najbliższy odpowiednik dla CVR WASM wygląda następująco.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

Metoda `SetOverrideGravity` przyjmuje tryb ustawiania gracza względem grawitacji jako `int`. Wartości `0`, `1`, `2` i `3` odpowiadają kolejno trybom Auto, Disabled, Instantly i Custom. Ostatni argument określa szybkość ustawiania gracza w trybie Custom. Ustawienia gracza działają w skryptach światów i propów. Po zakończeniu rozgrywki wywołaj `LocalPlayer.CharacterController.Reset()`, aby przywrócić graczowi zwykły sposób poruszania się.

Kod źródłowy: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interakcja z obiektem [#3-interact]

Kliknięcie obiektu GameObject dezaktywuje go. W UdonSharp wygląda to następująco.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

W CVR WASM służy do tego poniższy kod.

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

W CVR nie ma metody `Interact()` do przesłonięcia. Dodaj do obiektu komponent CCK `CVRInteractable` z akcją `OnInteractDown` i operacją `MethodCall`, której UnityEvent wywołuje `OnInteracted`. Metoda musi być `public` i mieć atrybut `[ExternallyVisible]`. Strona [Przepinanie zdarzeń Unity](../../unity-events-rewiring.md) wyjaśnia, w jaki sposób zdarzenia skonfigurowane w panelu Inspector wywołują metody skryptu.

Kod źródłowy: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportacja gracza [#4-teleport-player]

Kliknięcie teleportuje lokalnego gracza do miejsca określonego przez transformację. W UdonSharp wygląda to następująco.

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

W CVR WASM służy do tego poniższy kod.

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

Odpowiednikiem `Networking.LocalPlayer.TeleportTo(...)` jest `LocalPlayer.CharacterController.TeleportTo(...)`. W CVR nie ma argumentu określającego orientację przy pojawieniu się gracza. Można wybrać, czy ruch ma być interpolowany, czy gracz ma ponownie dopasować się do podłoża i czy ma zachować bieżącą prędkość. Powiąż metodę z komponentem `CVRInteractable` tak samo jak w przykładzie interakcji z obiektem.

Kod źródłowy: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Pobieranie listy graczy [#5-get-players]

Skrypt wypisuje wszystkich graczy w instancji. W UdonSharp wygląda to następująco.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

W CVR WASM służy do tego poniższy kod.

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

Różnice między wersjami są następujące.

| UdonSharp | CVR WASM |
| --- | --- |
| Kod wywołujący alokuje tablicę o rozmiarze równym górnemu limitowi graczy | `Player.GetAllPlayers()` zwraca nową tablicę `Player[]` o rozmiarze odpowiadającym liczbie graczy |
| Właściwość `.displayName` | Metoda `.GetUsername()` |
| Ręczne pomijanie elementów o wartości null | Tablica nie zawiera pustych elementów, ale proste sprawdzenie nie stanowi problemu |

Do pobrania listy wszystkich graczy z wyjątkiem lokalnego służy `Player.GetRemotePlayers()`.

Kod źródłowy: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Komunikacja między komponentami skryptu [#6-cross-behaviour-communication]

Przykład Udon pokazuje cztery sposoby komunikacji. Skrypt odczytuje pole innego komponentu skryptu, wywołuje jego metodę, rozsyła zdarzenie do wszystkich i wysyła je do właściciela (w CVR jest to gracz wybrany przez skrypt do zarządzania stanem). W WASM do dwóch pierwszych operacji wystarcza zwykły kod C#, a operacje sieciowe nadal wymagają jawnego wysłania wiadomości.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (bezpośredni dostęp do pola, ponieważ oba komponenty skryptu należą do tego samego modułu WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` wraz z jednobajtowym znacznikiem |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Port zawiera dwa komponenty skryptu (`CommsExample`, `AnotherExample`) w jednym pliku. Każdy subskrybuje `Networking.OnReceiveMessage` i wybiera metodę obsługi na podstawie znacznika w pierwszym bajcie wiadomości. Metoda `CommsExample.DoStuff()` rozsyła `MSG_NETWORK_EVENT_STUFF`, a po jego odebraniu `NetworkEventStuff()` zmienia `other.publicBoolean`, wywołuje `other.RunMethod()` i wysyła `MSG_DO_OWNER_STUFF` do gracza zarządzającego stanem. CVR nie ma osobnego właściciela dla każdego obiektu, a `Networking.GetInstanceOwner()` w obecnym buildzie gry nie zwraca rzeczywistego gracza, więc `GetAuthority()` wybiera gracza o najniższym identyfikatorze sieciowym z listy `Player.GetAllPlayers()`. Na każdym kliencie jest to ten sam gracz (schemat opisuje strona [Komunikacja sieciowa](/wasm/networking#authority-patterns)).

Port z konieczności wymaga więcej kodu niż wersja Udon. Moduł domyślnie nie obsługuje refleksji, więc kod obsługi wiadomości przypisuje metody do jednobajtowych znaczników i w ten sposób omija wyszukiwanie po nazwie. Wiadomości tworzy się za pomocą `BufferWriter`, a odczytuje za pomocą `BufferReader`.

Kod źródłowy: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Testowanie przykładów [#testing-the-snippets]

Każdy przykład jest skryptem świata. Umieść go na obiekcie GameObject w świecie testowym, skonfiguruj wymagany komponent `CVR Interactable` lub pola i użyj Build & Test w narzędziu budowania CCK. Efekty obrotu kostki, ustawień gracza, interakcji i teleportacji są widoczne od razu, a przykład pobierania listy graczy zapisuje wynik w logu gry ([Logi gry](/logs/)). Przykład komunikacji między komponentami skryptu pokazuje działanie części sieciowej dopiero z udziałem drugiego klienta w tej samej instancji, więc prześlij świat, aby go przetestować.
