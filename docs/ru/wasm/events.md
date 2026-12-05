---
title: События
description: События Unity, физики, рендеринга и CVR, которые может обрабатывать WasmBehaviour. Какие события не срабатывают и в каком порядке вызываются обработчики.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Компонент WasmBehaviour получает событие, если у него есть метод экземпляра с именем одного из значений перечисления `UnityEvents` или `GameEvents`. При сборке методы находятся с помощью рефлексии, и скрипт получает только те события, для которых вы задали обработчики. У шести событий Unity есть только заглушки, и они никогда не срабатывают. CVR добавляет события завершения фазы (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Они срабатывают, когда все скрипты Unity и CVR закончили соответствующую фазу.

## Как определяются обработчики

При сборке CCK методы `WasmBuildProcessor.ScanForUnityEvents` и `ScanForGameEvents` перебирают значения перечислений `UnityEvents` и `GameEvents` и ищут метод с каждым из этих имён.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Этот фрагмент взят из `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Поиск идёт только по имени, и в исходном коде это отмечено как известная недоработка. Обнаруживаются и открытые, и закрытые методы. Типы параметров при поиске не проверяются, поэтому метод с подходящим именем может получить аргументы неподходящего типа. Используйте сигнатуры в точности как в таблицах ниже.

Битовая маска обнаруженных событий хранится в поле `WasmBehaviourInfo.definedEvents` каждого компонента. Объединение масок `definedGameEvents` всех компонентов на корневом объекте контента сохраняется в `WasmVMAnchor.definedGameEvents`. При настройке виртуальной машины `WasmVM.InitializeEvents` подписывается только на делегаты `WasmGameEvents`, вошедшие в объединённую маску. Компонент `WasmRuntimeBehaviour` добавляет компоненты `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder` и другие) только для событий Unity, у которых есть обработчики. События без обработчиков не требуют ресурсов во время выполнения.

## События жизненного цикла Unity

| Событие | Сигнатура | Примечания |
| --- | --- | --- |
| `Awake` | `void Awake()` | Перед `Start`. |
| `Start` | `void Start()` | После восстановления сериализованного состояния. |
| `Update` | `void Update()` | Каждый кадр. |
| `LateUpdate` | `void LateUpdate()` | После анимации. |
| `FixedUpdate` | `void FixedUpdate()` | Шаг физики. В CVR значение `Time.fixedDeltaTime` подстраивается под частоту обновления экрана (от 30 до 144 Гц). Частота шагов может различаться, а при данной частоте длительность шага постоянна. |
| `OnEnable` | `void OnEnable()` | При включении компонента. |
| `OnDisable` | `void OnDisable()` | При отключении компонента. |
| `OnDestroy` | `void OnDestroy()` | Перед уничтожением компонента. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Перед сохранением снимка состояния. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | После восстановления состояния. |

### События завершения фазы

| Событие | Сигнатура | Описание |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | После всех вызовов `Update` в Unity и скриптах сцены. |
| `PostLateUpdate` | `void PostLateUpdate()` | После всех вызовов `LateUpdate`, включая локальную IK аватара и сетевую IK. Здесь лучше всего считывать итоговую позу игрока. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | После всех вызовов `FixedUpdate`. |

События CVR позволяют скрипту WASM выполнить действия в самом конце фазы. Нюанс с аддитивно загруженными сценами описан в разделе [«Порядок выполнения»](#execution-order).

## События физики

| Событие | Сигнатура | Примечания |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Трёхмерный триггер. `other` обозначает коллайдер, который вошёл в триггер. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Каждый кадр, пока коллайдер внутри. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Двумерный вариант. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Контакт обычных трёхмерных коллайдеров. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Двумерный вариант. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Контроллер персонажа. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## События рендеринга

| Событие | Сигнатура |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## События мыши

| Событие | Сигнатура |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK распознаёт эти имена, но в текущей сборке игры события мыши не отправляются ни для одного типа контента ни в режиме без VR, ни в VR. Unity передаёт сообщения `OnMouse*` только компонентам, которые их реализуют. В игровом компоненте `WasmScripting.WasmRuntimeBehaviour` из `Assembly-CSharp.dll` нет ни этих обработчиков, ни компонентов для пересылки таких событий. Чтобы обработать нажатие, читайте `CVRInput.InteractRight` и `CVRInput.GripRight` и проверяйте попадание лучом из точки обзора. Пример есть в [руководстве по скриптам для предметов](prop-scripting.md#raycasting-from-a-prop). Можно также использовать `CVRInteractable` или кнопку интерфейса `Button`, вызывающую метод с атрибутом `[ExternallyVisible]`. См. [«Перенастройка событий Unity»](unity-events-rewiring.md).

## События анимации, звука и Transform

| Событие | Сигнатура |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## События игроков

Эти события срабатывают, когда любой игрок пересекает триггер или сталкивается с объектом внутри корневого объекта контента скрипта. Обработчик получает один аргумент, по которому нельзя узнать, какой триггер или коллайдер участвовал в событии. Если это нужно, используйте обработчик Unity `OnTriggerEnter(Collider)` на GameObject нужного триггера и проверяйте в нём, принадлежит ли коллайдер игроку.

| Событие | Сигнатура |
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

## События предметов

События предметов передают дескриптор `Prop` и объект Unity типа `Collider` или `Collision`. Это помогает различать события, когда предмет входит в несколько триггеров внутри вашего контента.

| Событие | Сигнатура |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## События порталов

| Событие | Сигнатура |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## События сетевого обмена

| Событие | Сигнатура | Примечания |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Срабатывает, когда обновление сведений об игровом сервере сообщает о смене владельца (`GSInfoHandler.OnGSInfoUpdate`). Передаётся через `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Событие приходит только при смене владельца. В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает действительного игрока, поэтому до первой смены скрипт не может узнать, кто владелец. Для выбора управляющего клиента или передачи управления используйте схему с наименьшим сетевым идентификатором, описанную на странице [«Сетевой обмен»](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Срабатывает на каждом кадре ввода. Передаётся через `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Перед вызовом хост копирует текущую структуру `CVRInputStruct` в память модуля WASM. Игра считывает переопределения, заданные через `CVRInput.Set*` внутри обработчика, только из виртуальной машины мира. См. [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Срабатывает только в виртуальных машинах миров (`gameObject.scene.buildIndex == -1`). Передаётся через `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`. Этот вызов получает один аргумент, а в других вызовах передаётся список компонентов. Диспетчер модуля WASM передаёт событие каждому компоненту, в котором определён этот метод. |

Для `OnReceiveMessage` поиска обработчика по имени нет. Подпишитесь на событие сами.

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

Хост передаёт входящие блоки данных экспортированной функции модуля `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` через `WasmVM.CallOnReceiveMessage`, а заглушка вызывает делегат из примера выше. Остальные подробности есть на странице [«Сетевой обмен»](networking.md).

## Отключённые события

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` и `OnApplicationPause(bool)` объявлены как пустые заглушки в `WasmScripting.WasmBehaviour` внутри `#if !CVR_SCRIPTING_ENVIRONMENT`. Они компилируются в Unity, но во время выполнения события не отправляются, поэтому определять такие методы бесполезно. Для обработки событий жизненного цикла используйте `OnEnable`, `OnDisable` и `OnDestroy`.

## Порядок выполнения

### `[DefaultExecutionOrder]`

Этот атрибут не меняет порядок выполнения ваших скриптов относительно Unity и других систем CVR. Для каждой фазы обновления и каждого игрового события, общего для виртуальной машины, хост делает один вызов и передаёт в нём дескрипторы всех активных компонентов из неупорядоченного множества. Порядок выполнения компонентов внутри одной виртуальной машины определяет среда выполнения модуля WASM, которой нет в справочных исходниках. Чтобы один компонент гарантированно сработал перед другим, вызовите второй из первого.

### События завершения фазы и аддитивные сцены

Unity соблюдает порядок выполнения отдельно в каждой сцене. При аддитивной загрузке каждая сцена целиком отрабатывает свою фазу до перехода к следующей сцене.

| Очерёдность | Сцена | Что выполняется |
| --- | --- | --- |
| 1 | Сцена мира (активная) | `FixedUpdate`, затем `Update`, затем `LateUpdate` |
| 2 | Сцена удалённых аватаров, предметов и порталов (аддитивная) | `FixedUpdate`, затем `Update`, затем `LateUpdate` |
| 3 | Локальный аватар и `CVRFrameDriver` | `FixedUpdate` вызывает `PostFixedUpdate` для всех подписчиков в порядке подписки, `Update` вызывает `PostUpdate`, `LateUpdate` вызывает `PostLateUpdate` |

Это важно при считывании итоговой позы игрока. Только к моменту `PostLateUpdate` гарантированно применены и локальная IK аватара, и сетевая IK. В событиях завершения фазы также удобно записывать общее состояние, которое другая сцена прочитает на следующем кадре.

Большинству скриптов учитывать этот порядок не нужно. Если ваш скрипт зависит от него, загляните в [документацию Unity о порядке выполнения](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Привязка событий интерфейса UnityEvent к методам скрипта

Любой открытый метод `WasmBehaviour` можно назначить целью постоянного вызова `UnityEvent` в Unity, например для `Button.onClick` или `Slider.onValueChanged`. При сборке вызов перенастраивается на `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, который обращается к экспортированной функции `scripting_call_trigger_script_event*`. Подробности есть на странице [«Перенастройка событий Unity»](unity-events-rewiring.md). Поддерживаются следующие типы аргументов.

| Тип | Метод записи аргумента | Вызов события |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Постоянный вызов без аргумента превращается в `TriggerScriptEvent("Method")`.

## Исходный код

| Тип | Содержимое |
| --- | --- |
| `UnityEvents` | Перечисление типа long с атрибутом `[Flags]` и 47 флагами, по одному биту на событие Unity. |
| `GameEvents` | Перечисление типа long с атрибутом `[Flags]` и 22 флагами, по одному биту на игровое событие CVR. |
| `ScriptEvent` | Перечисление типа `int` без флагов. Его значения передаются в `scripting_call_event`. Для событий Unity отведены идентификаторы с 0 по 49, для игровых событий с 200 по 221. |
| `WasmRuntimeBehaviour` | Обработчики Unity `MonoBehaviour`, которые передают события в виртуальную машину. |
| `WasmVM` | `InitializeEvents`, методы `Call*` для отдельных событий, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Классы `*Forwarder` из `WasmScripting.Proxies` пересылают со стороны движка девять событий Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). Компонент `WasmRuntimeBehaviour` добавляет их по мере необходимости.

## Смежные темы

На странице [«Жизненный цикл среды выполнения»](runtime-lifecycle.md) показано, где виртуальная машина ищет экспортированную функцию каждого события. На странице [«Разрешения»](permissions.md) объясняется, почему вызов привязки из обработчика может вызвать исключение `WasmAccessDeniedException`. Привязка элементов интерфейса к методам скрипта описана на странице [«Перенастройка событий Unity»](unity-events-rewiring.md), а стоимость вызовов внутри обработчиков рассмотрена на странице [«Производительность»](performance.md).
