---
title: Zdarzenia
description: Zdarzenia Unity, w tym zdarzenia fizyki i renderowania, oraz zdarzenia gry CVR obsługiwane przez WasmBehaviour. Wykaz zdarzeń niedostępnych i reguły kolejności wykonywania.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Komponent WasmBehaviour otrzymuje zdarzenie, jeśli ma metodę instancji o nazwie odpowiadającej jednej z wartości typu wyliczeniowego `UnityEvents` lub `GameEvents`. Podczas budowania CCK znajduje te metody za pomocą refleksji, więc do skryptu trafiają tylko zdarzenia, dla których istnieje metoda obsługi. Sześć zdarzeń Unity ma puste implementacje i gra nigdy ich nie przekazuje. CVR udostępnia też zdarzenia po zakończeniu fazy (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`), które wywołuje dopiero wtedy, gdy wszystkie skrypty Unity i CVR zakończą pracę w danej fazie.

## Wykrywanie metod obsługi zdarzeń [#how-detection-works]

Podczas budowania CCK wywołuje `WasmBuildProcessor.ScanForUnityEvents` i `ScanForGameEvents`. Metody te sprawdzają, czy dla każdej wartości typu wyliczeniowego `UnityEvents` lub `GameEvents` istnieje metoda o tej samej nazwie.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Fragment pochodzi z klasy `WasmBuildProcessor` (metody `ScanForUnityEvents` i `ScanForGameEvents`). O dopasowaniu decyduje wyłącznie nazwa metody, a kod wskazuje to ograniczenie w komentarzu TODO. CCK znajduje zarówno metody publiczne, jak i prywatne, lecz pomija typy parametrów, więc metoda o prawidłowej nazwie może podczas działania otrzymać argumenty niezgodne z jej deklaracją. Stosuj dokładnie sygnatury podane poniżej.

Dla każdego komponentu skryptu CCK zapisuje maskę bitową wykrytych zdarzeń w `WasmBehaviourInfo.definedEvents`. Zdarzenia gry z pól `definedGameEvents` wszystkich komponentów skryptu na obiekcie głównym zawartości łączy w `WasmVMAnchor.definedGameEvents`. Przy inicjalizacji maszyny wirtualnej `WasmVM.InitializeEvents` subskrybuje tylko delegaty `WasmGameEvents` z tego zbioru, a `WasmRuntimeBehaviour` dodaje komponenty `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder` itd.) tylko dla zdarzeń Unity obsługiwanych przez dany komponent skryptu. Zdarzenia bez obsługi nie obciążają skryptu podczas działania.

## Zdarzenia cyklu życia w Unity [#unity-lifecycle-events]

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `Awake` | `void Awake()` | Przed `Start`. |
| `Start` | `void Start()` | Po odtworzeniu stanu zapisanego podczas serializacji. |
| `Update` | `void Update()` | W każdej klatce. |
| `LateUpdate` | `void LateUpdate()` | Po animacjach. |
| `FixedUpdate` | `void FixedUpdate()` | Krok symulacji fizyki. CVR dostosowuje `Time.fixedDeltaTime` do częstotliwości odświeżania ekranu (od 30 do 144 Hz), więc częstotliwość kroków może być różna, ale przy danym odświeżaniu odstęp między nimi jest stały. |
| `OnEnable` | `void OnEnable()` | Po włączeniu komponentu skryptu. |
| `OnDisable` | `void OnDisable()` | Po wyłączeniu komponentu skryptu. |
| `OnDestroy` | `void OnDestroy()` | Przed zwolnieniem zasobów. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Przed utworzeniem migawki stanu. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Po odtworzeniu stanu. |

### Zdarzenia po zakończeniu fazy [#post-phase-events]

| Zdarzenie | Sygnatura | Opis |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Po zakończeniu wszystkich wywołań `Update` w Unity i na scenie. |
| `PostLateUpdate` | `void PostLateUpdate()` | Po zakończeniu wszystkich wywołań `LateUpdate`, także po obliczeniach lokalnego Avatar IK i Network IK. To najlepszy moment na odczyt końcowej pozy gracza. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Po zakończeniu wszystkich wywołań `FixedUpdate`. |

Zdarzenia te pochodzą z CVR. Dzięki nim skrypt WASM może wykonać kod, gdy pozostałe operacje danej fazy już się zakończą. Szczególny przypadek scen wczytywanych addytywnie opisuje sekcja [Kolejność wykonywania](#execution-order).

## Zdarzenia fizyki [#physics-events]

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Zdarzenie kolidera 3D w trybie Is Trigger. Argument `other` oznacza kolider wchodzący w jego obszar. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | W każdej klatce, w której kolider pozostaje w obszarze. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Wariant 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Kontakt fizyczny koliderów 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Wariant 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Kontroler postaci. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Zdarzenia renderowania [#rendering-events]

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Zdarzenia myszy [#mouse-events]

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK rozpoznaje te nazwy, lecz w bieżącym buildzie gry zdarzenia myszy nie trafiają do żadnego typu zawartości ani w trybie desktopowym, ani w VR. Unity przekazuje zdarzenia `OnMouse*` tylko komponentowi, który je implementuje, a `WasmScripting.WasmRuntimeBehaviour` w `Assembly-CSharp.dll` nie ma ani ich implementacji, ani komponentu, który mógłby je przekazać. Aby obsłużyć kliknięcia, odczytaj `CVRInput.InteractRight` i `CVRInput.GripRight`, a następnie rzutuj promień z punktu widoku gracza zgodnie z [poradnikiem pisania skryptów w propach](prop-scripting.md#raycasting-from-a-prop). Można też użyć komponentu `CVRInteractable` lub przycisku `Button` w interfejsie i skonfigurować wywołanie metody z atrybutem `[ExternallyVisible]` (zob. [Przepinanie zdarzeń Unity](unity-events-rewiring.md)).

## Zdarzenia animacji, dźwięku i transformacji [#animation-audio-and-transform-events]

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Zdarzenia graczy [#player-events]

Gra zgłasza te zdarzenia, gdy dowolny gracz przechodzi przez obszar kolidera w trybie Is Trigger lub zderza się z obiektem w hierarchii zawartości, do której należy skrypt. Zdarzenie przekazuje tylko uchwyt gracza, więc nie pozwala ustalić, z którym koliderem gracz miał kontakt. Aby to ustalić, obsłuż zdarzenie Unity `OnTriggerEnter(Collider)` na konkretnym obiekcie GameObject z koliderem w trybie Is Trigger i uwzględnij tylko kolidery graczy.

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Zdarzenia propów [#prop-events]

Zdarzenie propa przekazuje uchwyt `Prop` oraz obiekt Unity typu `Collider` lub `Collision`. Pozwala to odróżnić zdarzenia, gdy ten sam prop znajdzie się w zasięgu kilku koliderów w trybie Is Trigger w obrębie zawartości, do której należy skrypt.

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Zdarzenia portali [#portal-events]

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Zdarzenia sieciowe [#networking-events]

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Gdy aktualizacja informacji z serwera gry sygnalizuje zmianę właściciela instancji (`GSInfoHandler.OnGSInfoUpdate`), gra przekazuje zdarzenie za pomocą `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Zdarzenie występuje wyłącznie przy zmianie, a w bieżącym buildzie gry `Networking.GetInstanceOwner()` nie zwraca żadnego gracza, więc skrypt nie może ustalić właściciela przed pierwszą zmianą. Do wyboru gracza zarządzającego stanem lub przekazania tej roli użyj mechanizmu opartego na najmniejszym identyfikatorze sieciowym, opisanego na stronie [Komunikacja sieciowa](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Gra przekazuje zdarzenie w każdej klatce sterowania za pomocą `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Wcześniej host kopiuje bieżącą strukturę `CVRInputStruct` do pamięci modułu WASM. Zmiany wprowadzone przez `CVRInput.Set*` w trakcie obsługi tego zdarzenia gra odczytuje z powrotem wyłącznie z maszyny wirtualnej świata. Szczegóły opisuje dokumentacja [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Zdarzenie dotyczy wyłącznie maszyn wirtualnych świata (`gameObject.scene.buildIndex == -1`). Gra przekazuje je przez `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, podając jeden argument zamiast listy komponentów skryptu używanej w pozostałych zdarzeniach. Moduł WASM przekazuje następnie zdarzenie wszystkim komponentom skryptu, które definiują tę metodę. |

Zdarzenie `OnReceiveMessage` wymaga jawnej subskrypcji, ponieważ CCK nie wykrywa jego obsługi na podstawie nazwy metody.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

Host przekazuje dane przychodzącej wiadomości do eksportowanej funkcji modułu WASM `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), po czym warstwa pośrednia wywołuje delegat z przykładu. Pozostałe szczegóły opisuje [Komunikacja sieciowa](networking.md).

## Niedostępne zdarzenia [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` i `OnApplicationPause(bool)` mają puste implementacje w `WasmScripting.WasmBehaviour`, w bloku `#if !CVR_SCRIPTING_ENVIRONMENT`. Unity je kompiluje, ale ich zdefiniowanie nie daje efektu, ponieważ gra nigdy nie przekazuje tych zdarzeń do skryptu. Do obsługi cyklu życia używaj `OnEnable`, `OnDisable` i `OnDestroy`.

## Kolejność wykonywania [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Atrybut nie wpływa na to, kiedy skrypty WASM działają w stosunku do Unity i innych systemów CVR. Dla każdej fazy aktualizacji i każdego zdarzenia gry, które dotyczy całej maszyny wirtualnej, host wykonuje jedno wywołanie z uchwytami wszystkich aktywnych komponentów skryptu. Ponieważ uchwyty pochodzą z nieuporządkowanego zbioru, o kolejności między komponentami w tej samej maszynie wirtualnej decyduje środowisko uruchomieniowe modułu WASM, którego nie obejmuje kod referencyjny. Jeśli jeden komponent musi wykonać kod przed drugim, wywołaj metodę drugiego komponentu bezpośrednio z pierwszego, bez polegania na kolejności zdarzeń.

### Zdarzenia po zakończeniu fazy i sceny wczytywane addytywnie [#post-phase-events-and-additive-scenes]

Unity ustala kolejność wykonywania osobno dla każdej sceny. Przy wczytywaniu addytywnym każda scena przechodzi całą fazę, zanim kolejna scena ją rozpocznie.

| Kolejność | Scena | Wywołania |
| --- | --- | --- |
| 1 | Scena świata (aktywna) | `FixedUpdate`, potem `Update`, potem `LateUpdate` |
| 2 | Scena avatarów innych graczy, propów i portali (wczytywana addytywnie) | `FixedUpdate`, potem `Update`, potem `LateUpdate` |
| 3 | Lokalny avatar i `CVRFrameDriver` | `FixedUpdate` wywołuje `PostFixedUpdate` u wszystkich subskrybentów w kolejności subskrypcji, `Update` wywołuje `PostUpdate`, a `LateUpdate` wywołuje `PostLateUpdate` |

Do odczytu końcowej pozy gracza użyj `PostLateUpdate`, ponieważ tylko wtedy poza uwzględnia już zarówno lokalne Avatar IK, jak i Network IK. Zdarzenia po zakończeniu fazy są też odpowiednim miejscem na zapis wspólnego stanu, który inna scena odczyta w następnej klatce.

W przypadku większości skryptów ta kolejność nie ma znaczenia. Jeśli jednak skrypt na niej polega, zapoznaj się także z [dokumentacją kolejności wykonywania w Unity](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Zdarzenia skryptu wywoływane przez UnityEvent z interfejsu [#script-defined-events-reachable-from-unityevent-ui-bindings]

Dowolna publiczna metoda komponentu `WasmBehaviour` może być celem trwałego wywołania `UnityEvent`, na przykład `Button.onClick` lub `Slider.onValueChanged`. Podczas budowania CCK zastępuje je wywołaniem `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, które uruchamia eksportowaną funkcję `scripting_call_trigger_script_event*`. Mechanizm opisuje strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md), a tabela zestawia obsługiwane typy argumentów.

| Typ | Metoda zapisu argumentu | Metoda wyzwalająca |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Jeśli trwałe wywołanie nie przekazuje argumentu, CCK zastępuje je wywołaniem `TriggerScriptEvent("Method")`.

## Kod źródłowy [#source]

| Źródło | Zawartość |
| --- | --- |
| `UnityEvents` | Typ wyliczeniowy o typie bazowym long i 47 flagach, oznaczony atrybutem `[Flags]`. Każdy bit odpowiada jednemu zdarzeniu Unity. |
| `GameEvents` | Typ wyliczeniowy o typie bazowym long i 22 flagach, oznaczony atrybutem `[Flags]`. Każdy bit odpowiada jednemu zdarzeniu gry CVR. |
| `ScriptEvent` | Typ wyliczeniowy bez flag, o typie bazowym `int`. Funkcja `scripting_call_event` przyjmuje jego wartości jako identyfikatory zdarzeń. Zdarzeniom Unity odpowiadają identyfikatory od 0 do 49, a zdarzeniom gry od 200 do 221. |
| `WasmRuntimeBehaviour` | Funkcje obsługi zdarzeń komponentu `MonoBehaviour` w Unity, które przekazują zdarzenia do maszyny wirtualnej. |
| `WasmVM` | `InitializeEvents`, metody `Call*` dla poszczególnych zdarzeń oraz `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` i `CallOnWorldPermissionsChanged`. |

Po stronie silnika klasy `*Forwarder` w `WasmScripting.Proxies` przekazują dziewięć zdarzeń Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). Komponenty te w razie potrzeby dodaje `WasmRuntimeBehaviour`.

## Powiązane strony [#related]

[Cykl życia skryptu](runtime-lifecycle.md) opisuje, gdzie maszyna wirtualna szuka eksportowanych funkcji obsługi zdarzeń, a [Uprawnienia i kontrola dostępu](permissions.md) wyjaśniają, dlaczego wywołanie powiązania z funkcji obsługi dowolnego zdarzenia może zgłosić `WasmAccessDeniedException`. Sposób łączenia elementów interfejsu z metodami skryptu opisuje [Przepinanie zdarzeń Unity](unity-events-rewiring.md), a koszt wywołań w funkcjach obsługi zdarzeń omawia strona [Wydajność](performance.md).
