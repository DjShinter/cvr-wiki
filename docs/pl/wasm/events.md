---
title: Zdarzenia
description: Zdarzenia Unity i gry CVR obsługiwane przez WasmBehaviour, w tym zdarzenia fizyki i renderowania, oraz kolejność ich wywoływania i lista zdarzeń niedostępnych w grze.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour odbiera zdarzenie, gdy ma metodę instancji o nazwie odpowiadającej wartości w typie wyliczeniowym `UnityEvents` lub `GameEvents`. Podczas kompilacji CCK wyszukuje te metody za pomocą refleksji. Do skryptu trafiają tylko zdarzenia, dla których zdefiniujesz metodę. Sześć zdarzeń Unity ma puste implementacje i nigdy nie występuje. CVR dodaje zdarzenia po zakończeniu fazy (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Są wywoływane, gdy wszystkie skrypty Unity i CVR zakończą daną fazę.

## Jak CCK wykrywa metody

Podczas kompilacji w CCK metody `WasmBuildProcessor.ScanForUnityEvents` i `ScanForGameEvents` przechodzą po wartościach typów wyliczeniowych `UnityEvents` i `GameEvents`. Dla każdej wartości szukają metody o tej samej nazwie.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Ten fragment pochodzi z `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Wyszukiwanie uwzględnia tylko nazwę, co w kodzie oznaczono jako TODO. CCK wykrywa zarówno metody publiczne, jak i prywatne. Pomija jednak typy parametrów, więc metoda o właściwej nazwie i błędnych parametrach może dostać podczas działania argumenty, których nie obsługuje. Używaj dokładnie takich sygnatur jak poniżej.

Maska bitowa wykrytych zdarzeń trafia do `WasmBehaviourInfo.definedEvents` każdego komponentu. Suma zbiorów `definedGameEvents` ze wszystkich komponentów skryptowych na głównym obiekcie zawartości trafia do `WasmVMAnchor.definedGameEvents`. Podczas inicjalizacji maszyny wirtualnej `WasmVM.InitializeEvents` subskrybuje tylko delegaty `WasmGameEvents` z tego zbioru. `WasmRuntimeBehaviour` dodaje komponenty `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder` itd.) tylko dla zdarzeń Unity obsługiwanych przez dany komponent skryptowy. Zdarzenia, których nie obsługujesz, nie obciążają skryptu podczas działania.

## Zdarzenia cyklu życia w Unity

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `Awake` | `void Awake()` | Przed `Start`. |
| `Start` | `void Start()` | Po odtworzeniu stanu z serializacji. |
| `Update` | `void Update()` | W każdej klatce. |
| `LateUpdate` | `void LateUpdate()` | Po animacjach. |
| `FixedUpdate` | `void FixedUpdate()` | Krok fizyki. W CVR wartość `Time.fixedDeltaTime` jest dostosowana do częstotliwości odświeżania ekranu (od 30 do 144 Hz). Częstotliwość kroków może się różnić, ale przy danym odświeżaniu wszystkie mają ten sam odstęp czasowy. |
| `OnEnable` | `void OnEnable()` | Po włączeniu komponentu skryptowego. |
| `OnDisable` | `void OnDisable()` | Po wyłączeniu komponentu skryptowego. |
| `OnDestroy` | `void OnDestroy()` | Przed zwolnieniem zasobów. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Przed zapisaniem migawki stanu. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Po odtworzeniu stanu. |

### Zdarzenia po zakończeniu fazy

| Zdarzenie | Sygnatura | Opis |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Po wszystkich wywołaniach `Update` w Unity i na scenie. |
| `PostLateUpdate` | `void PostLateUpdate()` | Po wszystkich wywołaniach `LateUpdate`, w tym po lokalnym Avatar IK i Network IK. Tu najlepiej odczytać ostateczną pozę gracza. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Po wszystkich wywołaniach `FixedUpdate`. |

Te zdarzenia dodaje CVR, żeby skrypt WASM mógł zadziałać po zakończeniu reszty operacji w danej fazie. Przy scenach wczytywanych addytywnie obowiązuje dodatkowa zasada opisana w sekcji [Kolejność wykonywania](#execution-order).

## Zdarzenia fizyki

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Trigger 3D. `other` to kolider, który wszedł w jego obszar. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | W każdej klatce, dopóki kolider jest w środku. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Wariant 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Kontakt fizyczny w 3D. |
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

## Zdarzenia renderowania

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

## Zdarzenia myszy

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK rozpoznaje te nazwy, ale w bieżącej kompilacji gry żaden typ zawartości nie otrzymuje tych zdarzeń ani w trybie desktopowym, ani w VR. Unity przekazuje zdarzenia `OnMouse*` tylko komponentom, które je implementują. W grze `WasmScripting.WasmRuntimeBehaviour` (w `Assembly-CSharp.dll`) nie ma ani ich implementacji, ani komponentów, które by je przekazywały. Żeby obsłużyć kliknięcia, odczytaj `CVRInput.InteractRight` i `CVRInput.GripRight`, a potem rzutuj promień z punktu widzenia gracza. Jak to zrobić, pokazuje [Poradnik pisania skryptów rekwizytów](prop-scripting.md#raycasting-from-a-prop). Możesz też użyć `CVRInteractable` lub przycisku interfejsu `Button`, który wywołuje metodę z atrybutem `[ExternallyVisible]` (zobacz [Przepinanie zdarzeń Unity](unity-events-rewiring.md)).

## Zdarzenia animacji, dźwięku i transformacji

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Zdarzenia graczy [#player-events]

Te zdarzenia występują, gdy dowolny gracz przechodzi przez trigger lub zderza się z obiektem pod głównym obiektem zawartości tego skryptu. Zdarzenie przekazuje tylko gracza, więc nie dowiesz się z niego, którego triggera lub kolidera dotyczy. Jeśli potrzebujesz tej informacji, obsłuż zdarzenie Unity `OnTriggerEnter(Collider)` na konkretnym obiekcie GameObject z triggerem i uwzględniaj tam tylko kolidery graczy.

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

## Zdarzenia rekwizytów [#prop-events]

Zdarzenia rekwizytów przekazują zarówno uchwyt `Prop`, jak i obiekt Unity typu `Collider` lub `Collision`. Dzięki temu możesz rozróżnić sytuacje, w których ten sam rekwizyt wejdzie w kilka triggerów w twojej zawartości.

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

## Zdarzenia portali

| Zdarzenie | Sygnatura |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Zdarzenia sieciowe [#networking-events]

| Zdarzenie | Sygnatura | Uwagi |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Występuje, gdy aktualizacja informacji z serwera gry zgłasza zmianę właściciela instancji (`GSInfoHandler.OnGSInfoUpdate`). Gra przekazuje je przez `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Zdarzenie występuje tylko przy zmianie właściciela. W bieżącej kompilacji gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, więc skrypt pozna właściciela dopiero po pierwszej zmianie. Jeśli potrzebujesz wybrać gracza zarządzającego stanem lub przekazać komuś tę rolę, skorzystaj z najmniejszego identyfikatora sieciowego. Ten sposób opisuje [Komunikacja sieciowa](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Występuje w każdej klatce przetwarzania sterowania. Gra przekazuje je przez `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Przed przekazaniem zdarzenia host kopiuje bieżącą strukturę `CVRInputStruct` do pamięci modułu WASM. Gra wczytuje tymczasowe zmiany ustawione przez `CVRInput.Set*` w obsłudze tego zdarzenia tylko w przypadku maszyny wirtualnej świata. Zobacz [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Występuje tylko w maszynach wirtualnych świata (`gameObject.scene.buildIndex == -1`). Gra przekazuje je przez `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`. Wywołanie przyjmuje jeden argument, podczas gdy pozostałe zdarzenia przyjmują listę komponentów skryptowych. Moduł WASM przekazuje je potem do każdego komponentu skryptowego, który definiuje tę metodę. |

Zasubskrybuj `OnReceiveMessage` samodzielnie. CCK nie wykrywa tego zdarzenia po nazwie metody.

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

Host przekazuje dane przychodzących wiadomości do eksportowanej funkcji modułu WASM `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Warstwa pośrednia wywołuje pokazany wyżej delegat. Więcej znajdziesz na stronie [Komunikacja sieciowa](networking.md).

## Niedostępne zdarzenia

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` i `OnApplicationPause(bool)` mają puste implementacje w `WasmScripting.WasmBehaviour`, wewnątrz `#if !CVR_SCRIPTING_ENVIRONMENT`. Kompilują się w Unity, ale gra nigdy nie przekazuje tych zdarzeń do skryptu. Do obsługi cyklu życia używaj `OnEnable`, `OnDisable` i `OnDestroy`.

## Kolejność wykonywania [#execution-order]

### `[DefaultExecutionOrder]`

Ten atrybut nie zmienia kolejności wykonywania twoich skryptów względem Unity ani pozostałych systemów CVR. Dla każdej fazy aktualizacji oraz każdego zdarzenia gry obejmującego całą maszynę wirtualną host wykonuje jedno wywołanie z uchwytami wszystkich aktywnych komponentów skryptowych. Pobiera je z nieuporządkowanego zbioru, więc o kolejności w obrębie jednej maszyny wirtualnej decyduje środowisko uruchomieniowe modułu WASM, którego nie ma w kodzie referencyjnym. Jeśli jeden komponent ma wykonać logikę przed drugim, wywołaj drugi bezpośrednio z pierwszego.

### Zdarzenia po zakończeniu fazy i sceny wczytywane addytywnie

Unity ustala kolejność wykonywania osobno dla każdej sceny. Gdy sceny są wczytywane addytywnie, każda z nich kończy daną fazę, zanim następna ją rozpocznie.

| Kolejność | Scena | Co się wykonuje |
| --- | --- | --- |
| 1 | Scena świata (aktywna) | `FixedUpdate`, potem `Update`, potem `LateUpdate` |
| 2 | Scena zdalnych awatarów, rekwizytów i portali (wczytywana addytywnie) | `FixedUpdate`, potem `Update`, potem `LateUpdate` |
| 3 | Lokalny awatar i `CVRFrameDriver` | `FixedUpdate` wywołuje `PostFixedUpdate` u wszystkich subskrybentów (w kolejności subskrypcji), `Update` wywołuje `PostUpdate`, a `LateUpdate` wywołuje `PostLateUpdate` |

Jeśli odczytujesz ostateczną pozę gracza, zrób to w `PostLateUpdate`. Tylko w tej fazie poza uwzględnia już zarówno lokalne Avatar IK, jak i Network IK. Zdarzenia po zakończeniu fazy przydają się też do zapisu wspólnego stanu, który inna scena odczyta w następnej klatce.

Większość skryptów nie musi brać tego pod uwagę. Jeśli twój skrypt zależy od kolejności, zajrzyj też do [dokumentacji kolejności wykonywania w Unity](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Zdarzenia skryptu wywoływane z interfejsu przez UnityEvent [#script-defined-events-reachable-from-unityevent-ui-bindings]

Każda publiczna metoda komponentu `WasmBehaviour` może być celem trwałego wywołania zdarzenia Unity typu `UnityEvent`, na przykład `Button.onClick` albo `Slider.onValueChanged`. Podczas kompilacji trwałe wywołanie zostaje przepięte na `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, które wywołuje eksportowaną funkcję `scripting_call_trigger_script_event*` (szczegóły znajdziesz na stronie [Przepinanie zdarzeń Unity](unity-events-rewiring.md)). Tabela pokazuje obsługiwane typy argumentów.

| Typ | Metoda zapisu argumentu | Metoda wyzwalająca |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Trwałe wywołanie bez argumentu zmienia się w `TriggerScriptEvent("Method")`.

## Kod źródłowy

| Źródło | Zawartość |
| --- | --- |
| `UnityEvents` | Typ wyliczeniowy oparty na long, z atrybutem `[Flags]` i 47 flagami. Jeden bit odpowiada jednemu zdarzeniu Unity. |
| `GameEvents` | Typ wyliczeniowy oparty na long, z atrybutem `[Flags]` i 22 flagami. Jeden bit odpowiada jednemu zdarzeniu gry CVR. |
| `ScriptEvent` | Typ wyliczeniowy oparty na `int`, bez flag. Jego wartości trafiają do `scripting_call_event`. Zdarzenia Unity mają identyfikatory od 0 do 49, a zdarzenia gry od 200 do 221. |
| `WasmRuntimeBehaviour` | Funkcje obsługi zdarzeń komponentu Unity `MonoBehaviour`, które przekazują zdarzenia do maszyny wirtualnej. |
| `WasmVM` | `InitializeEvents`, metody `Call*` dla poszczególnych zdarzeń, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Klasy `*Forwarder` w `WasmScripting.Proxies` przekazują po stronie silnika dziewięć zdarzeń Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` dodaje te komponenty w razie potrzeby.

## Zobacz też

[Cykl życia skryptu](runtime-lifecycle.md) pokazuje, gdzie maszyna wirtualna wyszukuje eksportowane funkcje obsługi zdarzeń. [Uprawnienia](permissions.md) wyjaśniają, czemu wywołanie powiązania API w metodzie obsługi dowolnego zdarzenia może zgłosić wyjątek `WasmAccessDeniedException`. Jeśli chcesz podłączyć element interfejsu do metody skryptu, zajrzyj do strony [Przepinanie zdarzeń Unity](unity-events-rewiring.md). Koszt wywołań w metodach obsługi opisuje strona [Wydajność](performance.md).
