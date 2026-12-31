---
title: Działanie skryptów
description: "Środowisko skryptów WASM w ChilloutVR, elementy współdzielone przez skrypty, powód stosowania uchwytów obiektów, budżet czasu na wywołanie i wyjątki."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Podczas budowania świata, propa lub avatara CCK kompiluje wszystkie jego skrypty w jeden moduł WebAssembly, który gra uruchamia w środowisku izolowanym obok zawartości. Strona opisuje, co skrypty współdzielą, do czego mają dostęp, czym referencje do obiektów różnią się od tych w zwykłym Unity, ile może trwać wywołanie oraz jak gra reaguje na wyjątki w kodzie.

## Jeden moduł na kopię zawartości [#one-module-per-content]

Każda wczytana kopia świata, propa lub avatara ma własną działającą kopię modułu.

| Zawartość | Działające kopie |
| --- | --- |
| Świat | Jedna na każdym kliencie przez cały czas, gdy świat jest wczytany. |
| Prop | Jedna na każdego przywołanego propa, na każdym kliencie, który go wczytuje i zezwala na uruchamianie jego skryptów. Dwie kopie tego samego propa niczego nie współdzielą. |
| Avatar | Jedna na każdego gracza korzystającego z avatara, na każdym kliencie, który wczytuje avatar tego gracza i zezwala na uruchamianie jego skryptów. |

Wszystkie skrypty należące do tej samej zawartości współdzielą moduł. Mogą przechowywać wzajemne referencje w polach, wyszukiwać się przez `GetComponent<T>()`, wywoływać publiczne metody innych skryptów i współdzielić pola `static`. Takie wywołania odbywają się wewnątrz modułu, więc mają taki sam koszt jak inne wywołania C#. Skrypty należące do odrębnych kopii zawartości nie mają do siebie dostępu. Prop nie może wywołać skryptu świata, a `GetComponent<T>()` użyte z typem skryptu wyszukuje tylko skrypty należące do tej samej zawartości.

Filtr zawartości Scripts w ustawieniach gracza decyduje, czy skrypty avatara lub propa w ogóle działają na jego kliencie. Domyślnie klient uruchamia je tylko dla własnego avatara i propów gracza oraz dla avatarów i propów jego znajomych (patrz [Klienci uruchamiający kod](runtime-lifecycle.md#who-runs-your-code)). Skrypty świata działają zawsze.

Każdy klient wykonuje własną kopię modułu, więc `Start` uruchamia się raz na każdym kliencie, liczby losowe różnią się między klientami, a zmiana pola następuje tylko na kliencie wykonującym kod. Ustal, który klient ma zarządzać stanem (patrz [Cykl życia skryptu](runtime-lifecycle.md#who-runs-your-code)), i przekazuj informacje pozostałym za pomocą [komunikacji sieciowej](networking.md).

## Dostęp skryptu do obiektów [#what-a-script-can-reach]

O dostępności wywołania decydują trzy reguły.

Typ zawartości określa dostępny zakres API. Skrypty świata mają dostęp do całości. Skrypty propów i avatarów otrzymują mniejszy zestaw, bez tworzenia obiektów, ustawień globalnych, sterowania i usług świata wymienionych poniżej. Wywołania tych składowych w skryptach propów lub avatarów przechodzą kompilację i wczytywanie, ale nic nie robią.

Reguła własności określa, które obiekty skrypt może zmieniać. Większość metod odczytu działa na dowolnym obiekcie, do którego można uzyskać referencję. Metody zapisu i metody zmieniające stan działają wyłącznie na obiektach w zawartości, do której należy skrypt. Strona [Dostęp skryptu do obiektów](permissions.md) opisuje tę regułę i wyjątek zgłaszany w razie jej naruszenia.

W obecnym buildzie gry skrypty avatarów stanowią szczególny przypadek. Każda składowa sprawdzająca własność, czyli niemal każda składowa Unity, zgłasza w nich wyjątek. Patrz [Skrypty avatarów](permissions.md#avatar-scripts).

### Wywołania dostępne tylko w skryptach świata [#what-only-world-scripts-can-call]

| Grupa | Składowe |
| --- | --- |
| Sterowanie i operacje GPU | `Input`, `Graphics` (w propach działa przeciążenie `Graphics.DrawMeshInstanced` z dwunastoma argumentami, z których ostatnie to `Camera`, `LightProbeUsage` i `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Tworzenie obiektów | `Object.Instantiate`, `GameObject.AddComponent` dla komponentów Unity oraz konstruktory i metody takie jak `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, większość przeciążeń `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Ustawienia globalne | Metody zapisu właściwości `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ustawienia cieni w `QualitySettings`, `Random.InitState`, dane i połączenia siatki nawigacji NavMesh, `NavMeshSurface.BuildNavMesh`. |
| Renderowanie na żądanie | `Camera.Render` i jego warianty, bufory poleceń kamery, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` i `GetData`. |
| Usługi CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

W obecnym buildzie gry dodanie własnego skryptu przez `gameObject.AddComponent<MyScript>()` zgłasza wyjątek w skryptach światów i propów, a w logu pojawia się wpis `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Dodaj skrypt do obiektu w Unity, w razie potrzeby wyłącz go i włącz później z kodu. Szczegółowe informacje o poszczególnych typach zawiera [Wykaz powiązań API](api/bindings-surface.mdx).

Wywołanie dostępne tylko w świecie zwraca w propie lub avatarze wartość domyślną, na przykład `0`, `false`, wektor zerowy lub `null`. Jeśli zwracany jest obiekt, skrypt otrzymuje referencję różną od `null`, która nie wskazuje żadnego użytecznego obiektu. Pierwsze wywołanie na niej kończy się błędem lub działa na niewłaściwym obiekcie. Wyklucz takie wywołania z buildów propów i avatarów za pomocą `#if CVR_SCRIPTING_CONTEXT_WORLD` (patrz [Pisanie skryptów](authoring.md#compile-defines)), zamiast sprawdzać wynik.

## Uchwyty obiektów [#object-references-are-handles]

Obiekt gry, taki jak `GameObject`, `Transform` lub `Player`, ma w skrypcie postać niewielkiego uchwytu, na podstawie którego gra wyszukuje obiekt przy każdym wywołaniu. Ma to trzy konsekwencje.

`obj == null` i `if (obj)` sprawdzają w grze, czy obiekt nadal istnieje. Po jego zniszczeniu `obj == null` jest prawdą, a `if (obj)` fałszem, tak jak w Unity. Wyrażenia `obj is null`, `obj?.Member` i `obj ?? other` sprawdzają jedynie referencję C# i nie wykrywają zniszczenia obiektu. Każde porównanie obiektu gry przez `== null` wymaga wywołania gry, więc unikaj tysięcy takich sprawdzeń na klatkę.

Dwie referencje do tego samego obiektu są równe przy porównaniu przez `==`, nawet jeśli pochodzą z różnych wywołań. `ReferenceEquals` nie nadaje się do tego porównania.

Uchwyt ma znaczenie tylko w działającym module, który go otrzymał. Nie zapisuj go za pomocą `FileStorage` ani nie przesyłaj jego wartości w wiadomości sieciowej. Inny klient, a także ten sam klient po ponownym wczytaniu, ma inne uchwyty. Przesyłaj stabilny identyfikator, taki jak `player.GetNetworkId()`, indeks obiektu podrzędnego lub indeks w tablicy przechowywanej w polu.

Poniższy skrypt propa lub świata przechowuje `Player` podczas działania i przesyła tylko identyfikator sieciowy gracza.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Jeden wątek i jedno wywołanie naraz [#one-thread-one-call-at-a-time]

Gra wywołuje moduł z głównego wątku Unity, po jednym wywołaniu naraz, a moduł nie ma własnych wątków. Blokady wątków są zbędne, ale wewnątrz wywołania nie można też czekać. `StartCoroutine`, `Invoke` i `InvokeRepeating` nie istnieją i powodują błędy kompilacji. Metoda `async`, która musi czekać przy `await`, nie zostanie później wznowiona, ponieważ gra wykonuje moduł tylko wtedy, gdy przekazuje mu zdarzenie. Rozłóż pracę na kolejne klatki, używając własnych timerów w `Update`.

Każde wywołanie składowej z powiązaniem API sprawdza, czy odbywa się w głównym wątku. W przeciwnym razie zgłasza `InvalidOperationException` z komunikatem `<member> must be called from the main thread.` W zwykłej obsłudze zdarzeń taki wyjątek nie występuje.

## Budżet czasu obliczeń [#the-time-budget]

Każde wywołanie modułu, na przykład jedno `Update` dla wszystkich jego skryptów lub jedno zdarzenie wyzwalacza, ma limit czasu. Limit zależy od puli czasu obliczeń, która odnawia się z upływem czasu.

| | Świat | Prop lub avatar |
| --- | --- | --- |
| Maksymalny czas pojedynczego wywołania | 200 ms | 50 ms |
| Minimalny limit po wyczerpaniu puli | 10 ms | 2 ms |
| Odnawianie puli | 200 ms na sekundę | 50 ms na sekundę |
| Wielkość puli | 10 s | 0,5 s |

Skrypt świata może zatem wykorzystywać średnio 20% rzeczywistego czasu, a skrypt propa lub avatara 5%. Do wykonania pierwszej klatki zawartości wywołanie może wykorzystać całą pulę, co daje więcej czasu na wczytywanie i pierwsze wywołania `Start`. Czas liczy się od momentu wywołania modułu przez grę do powrotu z niego, więc obejmuje również czas spędzony w wywołaniach gry. Szczegóły opisano na stronie [Limity](limits.md#compute-budget).

Gdy wywołanie przekracza limit, gra natychmiast je przerywa. Kod za miejscem przerwania nie zostaje wykonany, włącznie z `catch` i `finally`, a skrypty, do których nie doszła kolej, pomijają to wywołanie. Gra zapisuje w logu `TrapException` i nadal przekazuje zdarzenia, ale moduł zatrzymany w trakcie wykonywania kodu nie wraca do działania. Każde kolejne wywołanie w tej zawartości natychmiast kończy się następnym `TrapException`, więc żaden z jej skryptów nie uruchomi się do czasu ponownego wczytania zawartości. Limit jest bezwzględny, a jego przekroczenie nie ogranicza się do pominięcia klatki. Jeśli limit zostanie przekroczony podczas tworzenia skryptów przez grę i przypisywania wartości z panelu Inspector, gra przestaje również przekazywać zdarzenia (patrz niżej).

## Wyjątki w skryptach [#when-your-script-throws]

Skutek nieprzechwyconego wyjątku zależy od miejsca jego wystąpienia.

| Miejsce wystąpienia wyjątku | Skutek |
| --- | --- |
| Pojedyncze zdarzenie, takie jak `Start`, `OnTriggerEnter` lub metoda wywołana przez przycisk | Wywołanie kończy się, moduł zapisuje wyjątek w logu jako błąd, a skrypt działa dalej. |
| Zdarzenie klatki, takie jak `Update`, `LateUpdate`, `FixedUpdate` lub zdarzenie `Post`, albo zdarzenie przekazywane naraz wszystkim skryptom, takie jak `OnPlayerJoined`, `OnPropSpawned` lub `OnInputReady` | Wywołanie kończy się dla wszystkich skryptów jednocześnie. Skrypty, do których jeszcze nie doszła kolej, pomijają zdarzenie w tej klatce (patrz [Kolejność wykonywania](events.md#execution-order)). Przy następnym wywołaniu wszystko działa ponownie. |
| Konstruktor, inicjalizator pola lub `OnAfterDeserialize` | Cały moduł przestaje działać. W logu pojawia się `WasmVM threw a trap exception:` i żaden skrypt w tej zawartości nie otrzymuje kolejnych zdarzeń do czasu jej ponownego wczytania. |

Komponenty pozostają włączone w każdym przypadku, a graczom nie wyświetla się żaden komunikat. Obejmij kod mogący zgłosić wyjątek blokami `try` i `catch`, a konstruktory i inicjalizatory pól pozostaw możliwie proste. Konfigurację wykonuj w `Awake` lub `Start`.

Gdy wywołanie gry kończy się niepowodzeniem, na przykład przy zapisie do obiektu spoza zawartości skryptu, gra zapisuje w logu `<member> threw <ExceptionType>, dispatching to the wasm module to handle.`, po czym zgłasza wyjątek w skrypcie. W obecnym buildzie gry wyjątek ten jest zawsze typu `WasmScripting.WasmRemoteException`, niezależnie od wyjątku zgłoszonego przez grę. Blok `catch (WasmAccessDeniedException)` nigdy więc go nie przechwyci, a nawet nie przejdzie budowania: w buildzie WASM tej klasy nie ma w przestrzeni nazw `WasmScripting`, więc budowanie w CCK kończy się błędem `CS0246`. `WasmRemoteException` istnieje tylko w module, więc użycie tej nazwy powoduje błąd kompilacji w samym Unity. Przechwyć `Exception` i odczytaj komunikat pochodzący z gry, na przykład `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` W buildzie Debug każdy wyjątek wewnątrz bloku `try` dociera do `catch` opakowany w inny wyjątek (patrz [Budowanie](build-pipeline.md#debug-and-release-builds)), więc odczytaj `e.GetBaseException()`, które zwraca ten sam wyjątek w obu buildach.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Aby celowo zatrzymać moduł, wywołaj `CVR.CVRUtils.CrashVM()`. Gra zapisuje w logu `Purposely crashing the WasmVM.` i nie przekazuje tej zawartości kolejnych zdarzeń. Klasa istnieje tylko w module, poza edytorem Unity, więc umieść wywołanie wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`.

## Wyłączona refleksja [#reflection-is-off]

CCK buduje moduł bez metadanych refleksji, co zmniejsza jego rozmiar. Kod wyszukujący typy lub składowe według nazwy podczas działania, na przykład `Type.GetType`, `GetMethod` lub `Activator.CreateInstance`, nie działa. Użyj instrukcji `switch` lub tablicy delegatów albo włącz opcję Enable Reflection w deskryptorze projektu, uwzględniając znacznie większy rozmiar modułu (patrz [Budowanie](build-pipeline.md#project-descriptor)).

## Powiązane strony [#related]

[Cykl życia skryptu](runtime-lifecycle.md) opisuje, kiedy wykonują się poszczególne części skryptu, [Dostęp skryptu do obiektów](permissions.md) wyjaśnia regułę własności, [Zdarzenia](events.md) wymienia wszystkie dostępne zdarzenia, a [Limity](limits.md) podaje ograniczenia czasu, miejsca i komunikacji sieciowej.
