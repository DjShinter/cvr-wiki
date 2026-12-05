---
title: "Escritura de parámetros"
description: "Todas las formas de escribir parámetros del Animator de un avatar durante la ejecución (OSC, menú de AAS, perfiles, flujos, controladores de parámetros, contactos, sensores, Lua y WASM) y cuáles se sincronizan."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Hay varias formas de escribir los parámetros de un avatar. Que un cambio se sincronice depende del mecanismo que lo haya hecho. La mayoría pasan por `AvatarAnimatorManager.SetParameter`, que omite los parámetros básicos y los que controla una curva de animación. En el cliente de quien lleva el avatar, ese método también actualiza el bloque de datos de sincronización de AAS. Para el avatar local, `PlayerSetup.ChangeAnimatorParam` llama a ese método y además actualiza los menús. Los mecanismos que llaman directamente al `Animator` de Unity (contactos, sensores y WASM) solo cambian el Animator local.

## Mecanismos

| Mecanismo | Código del juego | Cómo escribe el valor | ¿Se sincroniza? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` recibe valores de tipo int, float y bool. Un mensaje sin argumentos escribe `1.0`. Los valores de tipo float también alimentan el seguimiento facial. Consulta [Seguimiento facial por OSC](/avatars/osc-face-tracking/). | sí |
| Menú de AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` o `ChangeAnimatorParam(..., MainMenu)`. | sí |
| Perfiles | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` llama a `SetParameter` para cada valor guardado. | sí |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | El destino `AvatarAnimator` llama a `ChangeAnimatorParam` solo en el avatar del jugador local. Los demás destinos escriben en un `Animator` de Unity, un `CVRVariableBuffer` o un valor de un objeto generable. Consulta [Flujos de parámetros](/avatars/parameter-streams/). | solo con el destino `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | En el Animator del avatar local llama a `AvatarAnimatorManager.SetParameter`. En cualquier otro Animator llama directamente a `Animator.SetFloat`/`SetInteger`/`SetBool`. | en el avatar local |
| Contactos (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Escribe el valor del contacto con `Animator.SetFloat`, `SetInteger` o `SetBool`. | no |
| Sensores (`Sensor`) | `Koneko.Sensors.Sensor` | Escribe `Distance`, `BoxDistance`, la distancia con signo, las componentes de rotación y los valores por objetivo con `Animator.Set*`. | no |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` usa `ChangeAnimatorParam` en el avatar local y `AvatarAnimatorManager.SetParameter` en las copias remotas (el cambio solo se aplica en ese cliente). Consulta [AvatarAPI](/lua/api/avatar-api#animator-parameters). | en el avatar local |
| WASM | espacio de nombres `WasmScripting.Bindings.UnityEngine` | Los scripts llaman a `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` de Unity en los Animator a los que tienen acceso. | no |

Un «no» significa que el cambio no pasa por el bloque de datos de AAS. En contactos y sensores eso suele ser suficiente, porque normalmente se ejecutan en todos los clientes y cada cliente calcula su propio valor.

## Método central de escritura y aviso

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

`ParameterChangeSource` puede ser `Default`, `QuickMenu`, `MainMenu` u `OSC`. Ese valor solo determina a qué menús se avisa del cambio. Así se evita que el menú que hizo el cambio reciba de vuelta su propia edición. La escritura siempre pasa por `AvatarAnimatorManager.SetParameter`.

## Protección de solo lectura

En el gestor del Animator, `SetParameter(name, value)` solo escribe si el parámetro existe, es válido y admite escritura.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Un parámetro es de solo lectura si lo controla una curva de animación o si es uno de los 25 [parámetros básicos](/avatars/animator-parameters/), entre los que ahora están `Swimming`, `AFK` e `IsAnimatorEnabled` (las versiones anteriores permitían escribirlos). El juego escribe los parámetros básicos mediante propiedades tipadas de `AvatarAnimatorManager` (por ejemplo, `MovementX = 1f`) que se saltan esta comprobación.

## Efectos de la escritura en la sincronización

`AvatarAnimatorManager` redefine los métodos de escritura de los tipos float, int y bool. Después de escribir en el Animator, emite `OnParameterChangedFloat`/`Int`/`Bool` (OSC usa estos eventos para enviar valores). En el cliente de quien lleva el avatar, también actualiza la entrada del parámetro en el bloque de datos de AAS y la marca como modificada. Ese paso se omite para los parámetros sin entrada de sincronización. Ahí entran los nombres locales con `#`, los triggers, los parámetros que exceden el presupuesto y todos los parámetros de un avatar sin Advanced Avatar Settings. Los triggers nunca modifican el bloque de datos. Consulta [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/) para ver cómo se distribuyen los parámetros en el bloque.

:::note[Coming in public-nightly]
Desde la versión 27075534 (2026-12-02), el juego recuerda el último valor de tipo float, int o bool que escribió en cada parámetro. Si se intenta escribir el mismo valor, omite la escritura sin consultar el valor actual del Animator. Esto sigue así hasta que el propio juego reinicia el Animator, por ejemplo, después de sustituir un clip. Si un contacto, un sensor o una llamada de escritura al `Animator` desde Lua lo modifica entretanto, volver a escribir el valor anterior mediante `SetParameter`, `ChangeAnimatorParam` o un controlador de parámetros no produce ningún cambio. Los triggers se activan en cada escritura.
:::

## Procesamiento de mensajes OSC

`OSCAvatarModule` registra una cola por tipo de valor. Cada cola busca el parámetro por el hash del nombre y llama a `ChangeAnimatorParam` con `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Los valores de tipo bool se envían como `1` o `0`. Si quieres que un mod observe las escrituras OSC entrantes, puedes usar las devoluciones de llamada estáticas `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` y `OnIncomingAvatarNullOSCParameter`.
