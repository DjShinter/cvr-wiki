---
title: События
description: События Unity и CVR, доступные WasmBehaviour, в том числе события физики и рендеринга. Порядок вызова обработчиков и события, которые игра не отправляет.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Чтобы компонент WasmBehaviour получал событие, в нём должен быть метод экземпляра, имя которого совпадает с одним из значений перечисления `UnityEvents` или `GameEvents`. При сборке CCK находит такие методы с помощью рефлексии, поэтому скрипту передаются только события, для которых определены обработчики. Шесть событий Unity представлены заглушками и никогда не срабатывают. Кроме того, CVR добавляет события завершения фазы (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`), которые срабатывают после того, как все скрипты Unity и CVR закончат соответствующую фазу.

## Поиск обработчиков [#how-detection-works]

При сборке CCK методы `WasmBuildProcessor.ScanForUnityEvents` и `ScanForGameEvents` перебирают значения перечислений `UnityEvents` и `GameEvents` и для каждого значения ищут одноимённый метод.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

В этом фрагменте `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`) видно, что при поиске учитывается только имя метода. В исходном коде это ограничение отмечено как TODO. CCK находит и публичные, и закрытые методы, но не проверяет типы параметров, поэтому при совпадении имени метод может получить аргументы неподходящих типов. Используйте сигнатуры из таблиц ниже без изменений.

CCK записывает битовую маску найденных событий в поле `WasmBehaviourInfo.definedEvents` каждого компонента, а маски `definedGameEvents` всех компонентов на корневом объекте контента объединяет в `WasmVMAnchor.definedGameEvents`. При инициализации виртуальной машины `WasmVM.InitializeEvents` подписывается только на делегаты `WasmGameEvents`, соответствующие флагам в общей маске. Для событий Unity компонент `WasmRuntimeBehaviour` добавляет компоненты пересылки `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder` и другие) только при наличии соответствующих обработчиков. Благодаря этому события, которые скрипт не обрабатывает, не расходуют ресурсы во время выполнения.

## События жизненного цикла Unity [#unity-lifecycle-events]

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

### События завершения фазы [#post-phase-events]

| Событие | Сигнатура | Описание |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | После всех вызовов `Update` в Unity и скриптах сцены. |
| `PostLateUpdate` | `void PostLateUpdate()` | После всех вызовов `LateUpdate`, включая локальную IK аватара и сетевую IK. Здесь лучше всего считывать итоговую позу игрока. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | После всех вызовов `FixedUpdate`. |

Эти события добавлены в CVR, чтобы скрипт WASM мог выполнить действие после всей остальной работы в соответствующей фазе. Особенность их вызова в аддитивно загруженных сценах описана в разделе [«Порядок выполнения»](#execution-order).

## События физики [#physics-events]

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

## События рендеринга [#rendering-events]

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

## События мыши [#mouse-events]

| Событие | Сигнатура |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Хотя CCK распознаёт эти имена, в текущей сборке игры события мыши не передаются скриптам ни для одного типа контента. Это относится и к режиму без VR, и к режиму VR. Unity отправляет сообщения `OnMouse*` только компонентам, в которых есть соответствующие обработчики, а у игрового компонента `WasmScripting.WasmRuntimeBehaviour` из `Assembly-CSharp.dll` нет ни этих обработчиков, ни компонентов для пересылки таких событий.

Для обработки нажатий считывайте `CVRInput.InteractRight` и `CVRInput.GripRight` и проверяйте попадание лучом из точки обзора, как показано в [руководстве по скриптам для предметов](prop-scripting.md#raycasting-from-a-prop). Можно также использовать `CVRInteractable` или кнопку `Button`, которая вызывает метод с атрибутом `[ExternallyVisible]`. Подробности приведены на странице [«Перенастройка событий Unity»](unity-events-rewiring.md).

## События анимации, звука и Transform [#animation-audio-and-transform-events]

| Событие | Сигнатура |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## События игроков [#player-events]

События триггеров и столкновений срабатывают для любого игрока, который пересекает триггер или сталкивается с объектом в иерархии корневого объекта контента скрипта. Обработчик получает только один аргумент, по которому нельзя определить, какой триггер или коллайдер участвовал в контакте. Если его нужно определить, используйте обработчик Unity `OnTriggerEnter(Collider)` на игровом объекте нужного триггера и проверяйте в нём, принадлежит ли вошедший коллайдер игроку.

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

## События предметов [#prop-events]

При пересечении триггера или столкновении обработчик получает дескриптор предмета `Prop` вместе с объектом Unity типа `Collider` или `Collision`. Так можно различать события, когда один и тот же предмет пересекает несколько триггеров в собственном контенте скрипта.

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

## События порталов [#portal-events]

| Событие | Сигнатура |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## События сетевого обмена [#networking-events]

| Событие | Сигнатура | Примечания |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Срабатывает, когда обновление сведений об игровом сервере сообщает о смене владельца (`GSInfoHandler.OnGSInfoUpdate`). Передаётся через `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Событие приходит только при смене владельца. В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает действительного игрока, поэтому до первой смены скрипт не может узнать, кто владелец. Для выбора управляющего клиента или передачи управления используйте схему с наименьшим сетевым идентификатором, описанную на странице [«Сетевой обмен»](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Срабатывает на каждом кадре ввода. Передаётся через `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Перед вызовом хост копирует текущую структуру `CVRInputStruct` в память модуля WASM. Игра считывает переопределения, заданные через `CVRInput.Set*` внутри обработчика, только из виртуальной машины мира. См. [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Срабатывает только в виртуальных машинах миров (`gameObject.scene.buildIndex == -1`). Передаётся через `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`. Этот вызов получает один аргумент, а в других вызовах передаётся список компонентов. Диспетчер модуля WASM передаёт событие каждому компоненту, в котором определён этот метод. |

Обработчик `OnReceiveMessage` по имени не обнаруживается, поэтому подпишитесь на это событие явно.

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

При получении блока данных хост передаёт его экспортированной функции модуля `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` через `WasmVM.CallOnReceiveMessage`, после чего заглушка вызывает делегат из примера. Остальная часть механизма описана на странице [«Сетевой обмен»](networking.md).

## Отключённые события [#explicitly-disallowed-events]

Методы `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` и `OnApplicationPause(bool)` объявлены в `WasmScripting.WasmBehaviour` как пустые заглушки внутри `#if !CVR_SCRIPTING_ENVIRONMENT`. Эти методы компилируются в Unity, но игра никогда не отправляет соответствующие события, так что определение обработчиков ничего не меняет. Для обработки событий жизненного цикла используйте `OnEnable`, `OnDisable` и `OnDestroy`.

## Порядок выполнения [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Атрибут не влияет на то, когда скрипты выполняются по отношению к Unity и другим системам CVR. Для каждой фазы обновления и каждого игрового события, общего для виртуальной машины, хост одним вызовом передаёт дескрипторы всех активных компонентов, взятые из неупорядоченного множества. Внутри виртуальной машины очерёдность определяет среда выполнения модуля WASM, реализация которой не входит в справочные исходники. Избегайте зависимости от порядка выполнения компонентов. Если один компонент должен сработать после другого, вызовите его из того компонента, который должен сработать первым.

### События завершения фазы и аддитивные сцены [#post-phase-events-and-additive-scenes]

Unity применяет порядок выполнения отдельно для каждой сцены. Когда сцены загружены аддитивно, Unity завершает фазу в одной сцене, прежде чем начать её в следующей.

| Очерёдность | Сцена | Что выполняется |
| --- | --- | --- |
| 1 | Сцена мира (активная) | `FixedUpdate`, затем `Update`, затем `LateUpdate` |
| 2 | Сцена удалённых аватаров, предметов и порталов (аддитивная) | `FixedUpdate`, затем `Update`, затем `LateUpdate` |
| 3 | Локальный аватар и `CVRFrameDriver` | `FixedUpdate` вызывает `PostFixedUpdate` для всех подписчиков в порядке подписки, `Update` вызывает `PostUpdate`, `LateUpdate` вызывает `PostLateUpdate` |

Итоговую позу игрока считывают в `PostLateUpdate`, поскольку только к этому событию гарантированно отработали и локальная IK аватара, и сетевая IK. События завершения фазы подходят и для записи общего состояния, если другая сцена считывает его на следующем кадре.

Большинство скриптов от этой очерёдности не зависит. Если порядок вызова имеет значение, дополнительно сверьтесь с [документацией Unity о порядке выполнения](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Привязка событий UnityEvent к методам скрипта [#script-defined-events-reachable-from-unityevent-ui-bindings]

В Unity любой публичный метод `WasmBehaviour` можно назначить целью постоянного вызова события `UnityEvent`, например `Button.onClick` или `Slider.onValueChanged`. При сборке постоянный вызов перенастраивается на `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, откуда управление передаётся экспортированной функции `scripting_call_trigger_script_event*`. Механизм описан на странице [«Перенастройка событий Unity»](unity-events-rewiring.md), а поддерживаемые типы аргументов приведены в таблице ниже.

| Тип | Метод записи аргумента | Вызов события |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Если у постоянного вызова нет аргумента, при сборке он заменяется на `TriggerScriptEvent("Method")`.

## Исходный код [#source]

| Тип | Содержимое |
| --- | --- |
| `UnityEvents` | Перечисление типа long с атрибутом `[Flags]` и 47 флагами, по одному биту на событие Unity. |
| `GameEvents` | Перечисление типа long с атрибутом `[Flags]` и 22 флагами, по одному биту на игровое событие CVR. |
| `ScriptEvent` | Перечисление типа `int` без флагов. Его значения передаются в `scripting_call_event`. Для событий Unity отведены идентификаторы с 0 по 49, для игровых событий с 200 по 221. |
| `WasmRuntimeBehaviour` | Обработчики Unity `MonoBehaviour`, которые передают события в виртуальную машину. |
| `WasmVM` | `InitializeEvents`, методы `Call*` для отдельных событий, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Классы `*Forwarder` из `WasmScripting.Proxies` пересылают из движка девять событий Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). Компонент `WasmRuntimeBehaviour` подключает соответствующие компоненты пересылки по мере необходимости.

## См. также [#related]

В разделе [«Жизненный цикл среды выполнения»](runtime-lifecycle.md) показано, где виртуальная машина ищет экспортированную функцию для каждого события, а в разделе [«Разрешения»](permissions.md) объясняется, почему обращение к привязке из любого обработчика может привести к исключению `WasmAccessDeniedException`. Подключение элементов интерфейса к методам скрипта описано в разделе [«Перенастройка событий Unity»](unity-events-rewiring.md), а затраты на вызовы внутри обработчиков рассматриваются в разделе [«Производительность»](performance.md).
