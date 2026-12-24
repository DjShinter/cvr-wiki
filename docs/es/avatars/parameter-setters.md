---
title: "Escritura de parámetros"
description: "Mecanismos que escriben en los parámetros del Animator de un avatar durante la ejecución, desde OSC, el menú de AAS y los perfiles hasta los flujos, los controladores de parámetros, los contactos, los sensores, Lua y WASM, con su efecto en la sincronización."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Los parámetros de un avatar se pueden modificar de varias maneras, y la sincronización de cada cambio depende de cómo se haya escrito el valor. En la mayoría de los casos, la escritura pasa por `AvatarAnimatorManager.SetParameter`, que ignora los parámetros básicos y los que controla una curva de animación. En el cliente de quien lleva el avatar, el método también actualiza el bloque de datos de sincronización de AAS. Para el avatar local, `PlayerSetup.ChangeAnimatorParam` reúne en una sola llamada la escritura del valor y la actualización de los menús. Los contactos, los sensores y WASM llaman directamente al `Animator` de Unity, por lo que los cambios solo se aplican en ese cliente.

## Mecanismos [#mechanisms]

| Mecanismo | Código del juego | Escritura del valor | Sincronización |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` admite enteros, valores de coma flotante y booleanos. Un mensaje sin argumento escribe `1.0`. Los valores de coma flotante también se usan para el [seguimiento facial por OSC](/avatars/osc-face-tracking/). | sí |
| Menú de AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` o `ChangeAnimatorParam(..., MainMenu)`, según el menú de origen. | sí |
| Perfiles | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` llama a `SetParameter` por cada valor guardado. | sí |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Con el destino `AvatarAnimator` se llama a `ChangeAnimatorParam` solo para el avatar del jugador local. El resto de los destinos escribe en un `Animator` de Unity, en un `CVRVariableBuffer` o en un valor de un prop. La página [Flujos de parámetros](/avatars/parameter-streams/) describe estos destinos. | solo con el destino `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Para el Animator del avatar local, el componente llama a `AvatarAnimatorManager.SetParameter`. Para cualquier otro Animator, llama directamente a `Animator.SetFloat`/`SetInteger`/`SetBool`. | en el avatar local |
| [Comportamiento de estado Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | En el Animator principal del avatar local, las tareas de entrada y salida llaman a `PlayerSetup.ChangeAnimatorParam`, igual que el menú. En las copias remotas y en los animators de props y mundos, escriben directamente en el Animator. | Sí en el Animator principal del avatar local. En los demás casos, el cambio es local a cada cliente. |
| Contactos (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Escribe el valor del contacto mediante `Animator.SetFloat`, `SetInteger` o `SetBool`. | no |
| Sensores (`Sensor`) | `Koneko.Sensors.Sensor` | Escribe `Distance`, `BoxDistance`, las componentes de distancia con signo y de rotación, y los valores por objetivo mediante `Animator.Set*`. | no |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` llama a `ChangeAnimatorParam` en el avatar local y a `AvatarAnimatorManager.SetParameter` en las copias remotas, donde el cambio solo afecta al cliente que lo escribe. El método se describe en [AvatarAPI](/lua/api/avatar-api#animator-parameters). | en el avatar local |
| WASM | espacio de nombres `WasmScripting.Bindings.UnityEngine` | Los scripts escriben mediante `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` de Unity en los componentes Animator a los que tienen acceso. | no |

Un «no» en la tabla indica que el cambio se queda fuera del bloque de datos de AAS. En el caso de los contactos y sensores, cada cliente suele ejecutar el componente y calcular su propio valor, por lo que normalmente no hace falta sincronizarlo.

## Escritura centralizada y notificación a los menús [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

El valor de `ParameterChangeSource` (`Default`, `QuickMenu`, `MainMenu` u `OSC`) solo determina a qué menús se notifica el cambio, para evitar que el menú de origen vuelva a recibir su propia modificación. El valor siempre se escribe mediante `AvatarAnimatorManager.SetParameter`.

## Protección de parámetros de solo lectura [#read-only-protection]

En el gestor del Animator, `SetParameter(name, value)` solo escribe si el parámetro existe, es válido y admite escritura.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Un parámetro es de solo lectura si lo controla una curva de animación o si forma parte de los 25 [parámetros básicos](/avatars/animator-parameters/). Ahora también forman parte de ese grupo `Swimming`, `AFK` e `IsAnimatorEnabled`, que antes admitían escritura. El juego escribe los parámetros básicos mediante las propiedades tipadas de `AvatarAnimatorManager` (por ejemplo, `MovementX = 1f`), que prescinden de esta comprobación.

## Efectos de la escritura en la sincronización [#sync-side-effects]

`AvatarAnimatorManager` redefine los métodos que escriben valores de coma flotante, enteros y booleanos. Después de escribir en el Animator, dispara los eventos `OnParameterChangedFloat`/`Int`/`Bool`, que OSC usa para enviar los valores. En el cliente de quien lleva el avatar, también actualiza la entrada del parámetro en el bloque de datos de AAS y la marca como modificada. Esa actualización solo tiene lugar si el parámetro tiene una entrada asignada. Quedan fuera los parámetros locales con prefijo `#`, los de tipo Trigger, los que no caben en el presupuesto y los de avatares sin Advanced Avatar Settings. Los parámetros de tipo Trigger nunca modifican el bloque. La [referencia de sincronización y perfiles de AAS](/avatars/aas-bookkeeping/) explica cómo se distribuyen los parámetros.

## Omisión de valores repetidos [#repeated-values-are-skipped]

El juego recuerda el último valor de coma flotante, entero o booleano que escribió en cada parámetro. Hasta que el propio juego restablece el Animator, por ejemplo tras sustituir un clip, omite las escrituras que repiten ese valor sin consultar el valor actual del Animator. Una escritura omitida tampoco genera un evento de cambio ni modifica el bloque de datos de AAS. Si un contacto, un sensor o un método de escritura de `Animator` en Lua cambia el valor directamente, volver a escribir el valor anterior mediante `SetParameter`, `ChangeAnimatorParam` o un controlador de parámetros no produce ningún efecto. Los parámetros de tipo trigger se activan con cada escritura. Antes de 2026.4.0, todas las escrituras llegaban al Animator.

## Procesamiento de mensajes OSC [#osc-dispatch]

`OSCAvatarModule` registra una cola por cada tipo de valor. En cada cola, el módulo identifica el parámetro por el hash de su nombre y llama a `ChangeAnimatorParam` con `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Los booleanos se envían como `1` o `0`. Los mods pueden observar las escrituras entrantes de OSC mediante los callbacks estáticos `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` y `OnIncomingAvatarNullOSCParameter`.
