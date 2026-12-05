---
title: "Sincronización y perfiles de AAS"
description: "Qué parámetros del Animator se sincronizan con Advanced Avatar Settings, cómo se distribuyen los 3200 bits disponibles, qué nombres usa el menú y qué valores se guardan en los perfiles."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) permite que los parámetros personalizados del Animator de tu avatar lleguen a otros jugadores. Solo se sincronizan si activas Advanced Avatar Settings en el avatar. Los parámetros comparten un presupuesto de 3200 bits. Cada valor de tipo float o int ocupa 32 bits y cada grupo de hasta ocho valores de tipo bool ocupa 8 bits. Los que no caben se quedan en tu cliente. Las entradas de color y joystick requieren nombres con sufijo (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Solo se guardan en los perfiles los parámetros asociados a una entrada del menú.

## Qué parámetros se sincronizan

Al cargar el avatar, `AvatarAnimatorManager.CreateParameterDefinition` se ejecuta una vez por cada parámetro del Animator. Para que un parámetro entre en la distribución de sincronización, el `CVRAvatar` debe tener Advanced Avatar Settings activado (`avatarUsesAdvancedSettings`). El nombre debe ser válido y no empezar por `#`. El parámetro debe caber en el presupuesto, no puede ser de tipo `Trigger` ni ser un [parámetro básico](/avatars/animator-parameters/), y ninguna curva de animación puede controlarlo.

Todos los parámetros del controlador que cumplen estas condiciones consumen bits, aparezcan o no en el menú de AAS. Hasta los que dejaste de usar siguen ocupando espacio. Si desactivas Advanced Avatar Settings en el avatar, todos los parámetros personalizados se quedan en tu cliente.

## Presupuesto de bits

`AvatarDefinitions` declara estos límites.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Tipo de parámetro | Coste |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits para el primer bool de cada grupo de ocho, `0` para los siete siguientes |
| `Trigger` | 0 (siempre local) |

El juego comprueba los parámetros de uno en uno, en el orden del controlador. Si un parámetro hace que el total supere los 3200 bits, el juego lo omite y el parámetro se queda en tu cliente. Los parámetros siguientes aún pueden caber si cuestan menos, como un bool que cabe en un byte que ya está en uso. Deja algo de margen, porque el juego no avisa cuando omite un parámetro.

## Distribución de sincronización

Al terminar de configurar el avatar, el juego ordena los parámetros que se sincronizan por tipo, primero los float, luego los int y por último los bool. A cada uno le asigna un índice de sincronización y empaqueta los valores predeterminados en un bloque de datos. También calcula un hash de la distribución a partir de los nombres y los tipos. Así, los receptores pueden comprobar si obtuvieron la misma distribución a partir del mismo avatar.

En el cliente del jugador que lleva el avatar, cada escritura en un parámetro sincronizado actualiza el bloque de datos y marca la entrada como modificada. El cliente envía el bloque completo con el hash de la distribución o una actualización que solo incluye las entradas modificadas, identificadas por su índice. El receptor acepta un bloque completo si el hash y el tamaño coinciden con los suyos, y aplica las actualizaciones entrada por entrada. Las copias remotas nunca devuelven cambios.

:::note[Coming in public-nightly]
Desde la versión 27128313 (2026-12-03), si un avatar remoto tiene que esperar a que lleguen los ajustes y la primera pose del jugador que lo lleva, el receptor lo mantiene inactivo y aplaza su configuración durante la espera. Antes lo activaba y volvía a ocultarlo. Si en ese intervalo llega un bloque de datos completo, el receptor lo guarda y lo comprueba durante la configuración, antes de que el juego anuncie que el avatar remoto se ha cargado. Solo aplica los datos si coinciden el hash de la distribución y el tamaño. El avatar se activa antes de configurarse, así que `Awake` y `OnEnable` se ejecutan en sus componentes y scripts antes de que se apliquen los valores. El juego envía el aviso de carga aunque haya rechazado el bloque de datos.
:::

## Entradas del menú de AAS y nombres de parámetros

Durante la configuración, el juego lee cada `CVRAdvancedSettingsEntry` y registra los nombres de los parámetros del Animator que controla a partir de su `machineName`.

| Tipo de entrada | Parámetros del Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Los demás tipos (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Por ejemplo, para un selector de color llamado `HairColor`, añade los parámetros de tipo float `HairColor-r`, `HairColor-g` y `HairColor-b` al controlador. Si solo tienes un parámetro llamado `HairColor`, el selector no le enviará ningún valor.

Cuando una entrada del menú hace referencia a un parámetro por su nombre, el juego lo marca como `IsAAS` y puede guardarlo en un perfil.

## Perfiles

`GetAdditionalSettingsCurrent()` recopila todos los parámetros para los que `CanSaveToProfile` devuelve true.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Solo se guardan los parámetros válidos que aparecen en una entrada del menú de AAS y que no son básicos ni están controlados por una curva. Si solo controlas un parámetro mediante scripts, controladores de parámetros u OSC, se sincroniza cuando cabe en el presupuesto, pero no se guarda en el perfil.

Para cargar un perfil, `ApplyAdvancedSettingsFileProfile(values)` llama a `SetParameter` para cada valor guardado y avisa al menú con `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` aplica los valores predeterminados del avatar de la misma manera.

## Inspeccionar un avatar

Si estás creando una herramienta o un mod, puedes consultar dos valores de solo lectura en `AvatarAnimatorManager`.

| Propiedad | Significado |
| --- | --- |
| `SyncedParameterCount` | Número de parámetros en la distribución de sincronización. |
| `AasLayoutHash` | Hash de la distribución de sincronización. Dos clientes con el mismo avatar deberían devolver el mismo valor. |

Las versiones anteriores del juego ofrecían contadores por tipo (`AASBitUsage`, `AASSyncedFloatCount` y otros) y un único indicador de cambios pendientes. Esos valores ya no están disponibles.
