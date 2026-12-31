---
title: Zdarzenia
description: "Wszystkie zdarzenia skryptów WASM w ChilloutVR: sygnatury, moment i miejsce wystąpienia, zdarzenia Unity, które nie występują, i kolejność wykonywania."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Skrypt otrzymuje zdarzenie, jeśli zawiera metodę o odpowiedniej nazwie i sygnaturze, podobnie jak Unity wywołuje `Update` w komponencie `MonoBehaviour`. Poniższy wykaz obejmuje wszystkie zdarzenia przekazywane przez grę, warunki ich występowania oraz zdarzenia Unity, które kompilują się, lecz nigdy nie występują w ChilloutVR.

## Obsługa zdarzeń w skrypcie [#how-your-script-receives-events]

Zdefiniuj metodę instancji o dokładnie takiej nazwie i parametrach jak w poniższych tabelach. Metoda może być oznaczona jako `private`. Nie oznaczaj jej jako `override`, ponieważ spowoduje to błąd kompilacji. Metoda o poprawnej nazwie, ale innych typach parametrów, również się skompiluje, lecz próba jej wywołania w grze zakończy się błędem widocznym w logu. Zachowaj więc dokładne sygnatury.

Metody obsługi zdarzeń mogą znajdować się w klasie bazowej wspólnej dla kilku skryptów. Oznacz je wtedy jako `protected`, ponieważ podczas budowania nie można wywołać metody `private` klasy bazowej i wystąpi błąd `CS0122`.

Zdarzenia nie są synchronizowane przez sieć. Każdy klient zgłasza je dla własnej kopii zawartości, a tabele wskazują, u których klientów występują poszczególne zdarzenia. Jeśli nie zaznaczono inaczej, każde zdarzenie występuje w skryptach światów, propów i avatarów. Skrypty avatarów nie mogą jednak wywoływać z nich większości API (zob. [Skrypty avatarów](permissions.md#avatar-scripts)). Gra pomija zdarzenia, których nie obsługuje żaden skrypt w obrębie zawartości, z jednym wyjątkiem. Dopóki którykolwiek skrypt w tej zawartości jest włączony, gra wywołuje w module zdarzenia `Update`, `LateUpdate`, `FixedUpdate` oraz trzy zdarzenia `Post`, niezależnie od tego, czy skrypty je definiują.

## Zdarzenia cyklu życia [#lifecycle-events]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `Awake` | `void Awake()` | Raz, gdy obiekt po raz pierwszy staje się aktywny. Wszystkie skrypty w zawartości mają już wartości ustawione w panelu Inspector. |
| `OnEnable` | `void OnEnable()` | Przy każdym włączeniu komponentu na aktywnym obiekcie. |
| `Start` | `void Start()` | Raz, przed pierwszym wywołaniem `Update` włączonego skryptu. |
| `OnDisable` | `void OnDisable()` | Przy każdym wyłączeniu komponentu lub jego obiektu oraz przed `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Gdy obiekt zostaje zniszczony lub zawartość usunięta. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | W grze, raz przy wczytywaniu, zaraz po zastosowaniu wartości z panelu Inspector i przed `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | W edytorze Unity podczas budowania, tuż przed zapisaniem wartości z panelu Inspector. Nigdy w grze. |

Strona [Cykl życia skryptu](runtime-lifecycle.md) przedstawia pełną kolejność zdarzeń oraz przebieg usuwania zawartości. W sekcji [Serializacja](serialization.md#running-code-around-serialization) znajduje się przykład obsługi obu zdarzeń związanych z serializacją.

## Zdarzenia klatkowe [#frame-events]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `Update` | `void Update()` | Raz na klatkę. |
| `LateUpdate` | `void LateUpdate()` | Raz na klatkę, po animacji. |
| `FixedUpdate` | `void FixedUpdate()` | Przy każdym kroku symulacji fizyki, zero lub więcej razy na klatkę. Długość kroku zależy od ustawienia liczby klatek na sekundę u gracza lub częstotliwości odświeżania gogli, więc odczytuj `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Po zakończeniu `Update` przez grę i wszystkie pozostałe skrypty. |
| `PostLateUpdate` | `void PostLateUpdate()` | Po `LateUpdate`, gdy gra ustali już pozy wszystkich graczy w danej klatce. To odpowiedni moment na odczyt końcowych położeń kości i punktów widoku. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Po każdym kroku symulacji fizyki, po wykonaniu wszystkich wywołań `FixedUpdate`. |
| `OnInputReady` | `void OnInputReady()` | Raz na klatkę, gdy gra zbierze sygnały sterowania. Odczytuj wtedy `CVRInput`. Gra stosuje zmiany sterowania wprowadzone w tym zdarzeniu wyłącznie przez skrypty świata (zob. [CVR Input](api/cvr-input.md)). |

Zdarzenia klatkowe trafiają do każdego włączonego skryptu na aktywnym obiekcie, u każdego klienta.

## Zdarzenia fizyki [#physics-events]

Unity przekazuje je skryptom na obiekcie GameObject z koliderem lub na obiekcie GameObject z komponentem `Rigidbody`, do którego należy kolider. Tak jak w Unity, zdarzenia trafiają również do wyłączonych skryptów.

| Zdarzenie | Sygnatura | Występowanie w bieżącym buildzie gry |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Tak, dla koliderów, które nie należą do gracza ani propa. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Tak, dla tych samych koliderów, przy każdym kroku symulacji fizyki, dopóki pozostają w obszarze. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Tak, dla tych samych koliderów. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Tak, dla koliderów, które nie należą do gracza ani propa. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Tak, dla tych samych koliderów. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Tak, dla tych samych koliderów. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)`, analogicznie dla pozostałych | Nigdy. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)`, analogicznie dla pozostałych | Nigdy. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Nigdy. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Nigdy. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Nigdy. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Nigdy. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Nigdy. |

Gdy kolider gracza lub dowolny kolider wewnątrz propa zetknie się z koliderem obiektu skryptu, gra przekazuje odpowiednie [zdarzenie gracza](#player-events) lub [zdarzenie propa](#prop-events) opisane poniżej. W takim przypadku `OnTriggerEnter` i `OnCollisionEnter` nie występują.

## Zdarzenia renderowania [#rendering-events]

| Zdarzenie | Sygnatura | Występowanie w bieżącym buildzie gry |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Tak, na obiekcie z rendererem, gdy obiekt znajdzie się w polu widzenia dowolnej kamery. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Tak, gdy żadna kamera nie widzi już obiektu. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Tak, dla każdej kamery, która za chwilę wyrenderuje obiekt. |
| `OnRenderObject` | `void OnRenderObject()` | Tak, po wyrenderowaniu sceny przez kamerę. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()`, analogicznie dla pozostałych | Nigdy. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Nigdy. |

Zdarzenia renderowania występują raz na kamerę. Ponieważ w jednej klatce może renderować kilka kamer (lustra, przenośna kamera), ogranicz wykonywane w nich operacje do minimum.

## Zdarzenia animacji, dźwięku i transformacji [#animation-audio-and-transform-events]

| Zdarzenie | Sygnatura | Występowanie w bieżącym buildzie gry |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Tak, na obiekcie z komponentem `Animator`. Tak jak w Unity, komponent Animator przestaje wtedy samodzielnie stosować ruch obiektu głównego zapisany w animacji. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Nigdy. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Nigdy. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Nigdy. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Nigdy. |

## Zdarzenia myszy [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` i `OnMouseDrag` kompilują się, ale nie występują w żadnym typie zawartości, ani w trybie desktopowym, ani w VR. Aby reagować na kliknięcia, użyj przycisku `Button` w interfejsie lub komponentu CVR Interactable wywołującego metodę skryptu (zob. [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md)). Można też odczytywać `CVRInput` i samodzielnie rzutować promień (zob. [Poradnik pisania skryptów w propach](prop-scripting.md#raycasting-from-a-prop)).

## Zdarzenia graczy [#player-events]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | U każdego klienta, gdy gracz dołącza do instancji. Skrypt świata otrzymuje je także dla lokalnego gracza i wszystkich graczy już obecnych w instancji, ponieważ klient wczytuje świat przed połączeniem z instancją. Skrypt propa lub avatara otrzymuje je tylko dla graczy dołączających po wczytaniu zawartości. Pozostałych odczytaj za pomocą `Player.GetAllPlayers()` w `Start`, pomijając już uwzględnionych graczy. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | U każdego klienta, gdy gracz opuszcza instancję, a dla lokalnego gracza również wtedy, gdy jego klient rozłącza się z instancją. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | U każdego klienta, gdy dowolny gracz się odradza. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Gdy kolider gracza wchodzi w obszar kolidera w trybie Is Trigger na tym samym obiekcie GameObject co skrypt, u każdego klienta, u którego Unity to wykryje. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Przy każdym kroku symulacji fizyki, dopóki gracz pozostaje w obszarze. Skrypt musi także definiować `OnTriggerStay(Collider)`, choćby jako pustą metodę, w przeciwnym razie zdarzenie nigdy nie wystąpi. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Gdy gracz opuszcza obszar kolidera w trybie Is Trigger. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Gdy kolider gracza zderza się z koliderem na obiekcie GameObject skryptu. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Dopóki trwa kontakt. Skrypt musi także definiować `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Gdy kontakt się kończy. |

Pierwsze trzy zdarzenia trafiają do każdego włączonego skryptu, który je definiuje. Zdarzenia koliderów w trybie Is Trigger i kolizji trafiają wyłącznie do skryptu na obiekcie GameObject, z którym nastąpił kontakt, i nie wskazują, którego z jego koliderów dotyczył. Aby rozróżniać strefy, umieść każdą na osobnym obiekcie GameObject. W chwili użycia otrzymanego obiektu `Player` jego gracz mógł już opuścić instancję, więc rozpocznij obsługę od `if (player == null) return;`.

## Zdarzenia propów [#prop-events]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | U każdego klienta, gdy zakończy się przywoływanie dowolnego propa w instancji. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | U każdego klienta, gdy dowolny prop zostaje usunięty. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Gdy kolider wewnątrz propa wchodzi w obszar kolidera w trybie Is Trigger na obiekcie GameObject skryptu. Argument `other` oznacza kolider propa. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Dopóki pozostaje w obszarze. Skrypt musi także definiować `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Gdy opuszcza obszar. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Gdy kolider wewnątrz propa zderza się z koliderem na obiekcie GameObject skryptu. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Dopóki trwa kontakt. Skrypt musi także definiować `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Gdy kontakt się kończy. |

Przykład skryptu strefy, który obsługuje graczy, propy i pozostałe obiekty w świecie lub propie:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Zdarzenia portali [#portal-events]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | U każdego klienta, gdy w instancji pojawia się portal. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | U każdego klienta, gdy portal się zamyka. |

## Właściciel instancji i wiadomości sieciowe [#instance-owner-and-network-messages]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | U każdego klienta, gdy serwer gry zgłasza zmianę właściciela instancji. |

Do wyboru klienta zarządzającego stanem nie używaj `OnInstanceOwnerChange` ani `Networking.GetInstanceOwner()`. W bieżącym buildzie gry `GetInstanceOwner()` nie zwraca rzeczywistego gracza, a zdarzenie informuje tylko o zmianach zgłoszonych przez serwer gry. Skrypt może więc nigdy nie ustalić, kto jest właścicielem. Działający sposób opisuje strona [Komunikacja sieciowa](networking.md#authority-patterns).

Wiadomości sieciowe nie mają własnej metody obsługi zdarzenia. Zasubskrybuj `Networking.OnReceiveMessage` i anuluj subskrypcję przy usuwaniu skryptu:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Gra wywołuje delegat dla każdej wiadomości otrzymanej przez zawartość, niezależnie od tego, czy subskrybujący skrypt jest włączony. Strona [Komunikacja sieciowa](networking.md) opisuje wysyłanie wiadomości, limity i obsługę graczy, którzy dołączają później.

## Zdarzenie uprawnień świata [#world-permissions-event]

| Zdarzenie | Sygnatura | Moment wystąpienia |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` lub `void OnWorldPermissionsChanged(WorldPermissions permissions)` | W skryptach świata. Raz podczas wczytywania świata, z uwzględnieniem zapisanych wyborów gracza, i ponownie przy każdym zastosowaniu nowych ustawień przez gracza. W bieżącym buildzie gry zdarzenie otrzymuje również własna kopia avatara u gracza, który go używa. Propy i kopie avatara u innych graczy nigdy go nie otrzymują (zob. [Uprawnienia świata](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` trafia do każdego skryptu w świecie, niezależnie od tego, czy jest włączony. Moduł nie przechwytuje wyjątków zgłoszonych w tym zdarzeniu. Taki wyjątek przerywa wywołanie i pojawia się w logu jako `TrapException`, więc przechwytuj wyjątki wewnątrz metody obsługi. Strona [Uprawnienia świata](world-permissions.md) opisuje okno z prośbą o uprawnienia i jego pola.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Niedostępne zdarzenia [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` i `OnApplicationPause(bool)` mają puste implementacje w `WasmBehaviour`, więc ich definiowanie nie daje efektu. Funkcje obsługi zdarzeń edytora, takie jak `OnValidate`, `Reset` i `OnDrawGizmos`, działają na komponencie w edytorze Unity, gdzie skrypt jest zwykłym komponentem, lecz nigdy w grze.

## Kolejność wykonywania [#execution-order]

`[DefaultExecutionOrder]` kompiluje się, ale nie daje efektu w bieżącym CCK. Podczas budowania wszystkie skrypty otrzymują tę samą kolejność wykonywania, więc w obrębie jednego zdarzenia ich kolejność jest nieokreślona. Dotyczy to zdarzeń klatkowych, zdarzeń `Post`, `OnInputReady`, `OnInstanceOwnerChange` oraz zdarzeń graczy, propów i portali przekazywanych wszystkim skryptom, a także `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` oraz zdarzeń koliderów w trybie Is Trigger i kolizji, które Unity wywołuje osobno dla każdego obiektu. Nie ma również ustalonej kolejności wykonywania skryptów względem systemów gry ani pozostałej zawartości. Jeśli jeden skrypt musi wykonać się przed drugim, pierwszy powinien wywołać metodę drugiego. Drugą część można też wykonać w zdarzeniu `Post`, które występuje po zakończeniu odpowiedniej fazy przez wszystkie skrypty. W poniższym przykładzie dla świata lub propa skrypt zarządzający sam wywołuje podległe skrypty:

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Jeśli skrypt zgłosi wyjątek podczas jednego ze zdarzeń wspólnych dla wielu skryptów i go nie przechwyci, skrypty oczekujące jeszcze na swoją kolej nie otrzymają tego zdarzenia w danej klatce (zob. [Działanie skryptów](architecture.md#when-your-script-throws)).

## Wywoływanie metod skryptu ze zdarzeń Unity [#calling-your-methods-from-unity-events]

W świecie lub propie przycisk `Button`, przełącznik `Toggle`, suwak `Slider` lub komponent CVR Interactable może wywołać metodę skryptu po skonfigurowaniu połączenia w panelu Inspector. Metoda musi być oznaczona jako `public`, mieć atrybut `[ExternallyVisible]` i nie przyjmować żadnego argumentu lub przyjmować jeden argument typu `int`, `float`, `string`, `bool` albo `UnityEngine.Object`. Zdarzenia animacji nie mogą wywołać jej bezpośrednio. Strona [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md) opisuje konfigurację i sposób diagnozowania niedziałających wywołań.

## Powiązane strony [#related]

[Cykl życia skryptu](runtime-lifecycle.md) przedstawia kolejność zdarzeń od wczytania do usunięcia zawartości, [Zakres dostępu skryptu](permissions.md) wyjaśnia, dlaczego wywołanie wewnątrz obsługi zdarzenia może zgłosić wyjątek, a [Wydajność](performance.md) opisuje, jak ograniczyć koszt obsługi zdarzeń klatkowych.
