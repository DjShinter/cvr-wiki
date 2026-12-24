---
title: "Sincronización y perfiles de AAS"
description: "Parámetros del Animator que se sincronizan con Advanced Avatar Settings, reparto del presupuesto de 3200 bits, nombres que usa el menú y valores que se guardan en los perfiles."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

La función Advanced Avatar Settings (AAS) permite sincronizar los parámetros personalizados del Animator con los demás jugadores. El avatar solo los sincroniza si tiene activada la función, con un presupuesto compartido de 3200 bits. Cada parámetro de coma flotante o entero que se sincroniza ocupa 32 bits, mientras que cada grupo de hasta ocho booleanos ocupa 8 bits. Los parámetros que no caben se quedan en el cliente local. Las entradas de color y joystick requieren nombres con sufijos específicos (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), y solo se guardan en los perfiles los parámetros vinculados a una entrada del menú.

## Requisitos de sincronización [#which-parameters-sync]

Al cargar el avatar, el juego ejecuta `AvatarAnimatorManager.CreateParameterDefinition` una vez por cada parámetro del Animator. Solo tiene en cuenta los parámetros con un nombre válido si el `CVRAvatar` tiene activada la función Advanced Avatar Settings (`avatarUsesAdvancedSettings`). Para entrar en la distribución, el nombre del parámetro no puede empezar por `#` y el parámetro debe caber en el presupuesto. Quedan excluidos los de tipo `Trigger`, los [parámetros básicos](/avatars/animator-parameters/) y los que controla una curva de animación.

El presupuesto incluye todos los parámetros del controlador que reúnen estos requisitos, aunque no figuren en el menú de AAS o hayan dejado de usarse. Con la función Advanced Avatar Settings desactivada, todos los parámetros personalizados se quedan en el cliente local.

## Presupuesto de bits [#bit-budget]

Los límites se definen en `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Tipo de parámetro | Bits que ocupa |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits para el primer booleano de cada grupo de ocho y `0` para los siete siguientes |
| `Trigger` | 0 (siempre local) |

El juego comprueba los parámetros uno a uno en el orden del controlador. Si un parámetro hace que el total supere los 3200 bits, lo deja en el cliente local y sigue comprobando los siguientes. Todavía puede caber alguno que ocupe menos espacio, como un booleano que aproveche el espacio libre de un byte ya en uso. Conviene dejar margen, porque el juego no avisa cuando un parámetro queda fuera.

## Distribución de los parámetros sincronizados [#sync-layout]

Una vez configurado el avatar, el juego agrupa por tipo los parámetros que se sincronizan y coloca primero los de coma flotante, después los enteros y, por último, los booleanos. A cada parámetro le asigna un índice de sincronización y reúne los valores predeterminados en un bloque de datos de sincronización. También calcula un hash a partir de los nombres y tipos para que los clientes receptores puedan comprobar que han obtenido la misma distribución a partir del mismo avatar.

En el cliente de quien lleva el avatar, cada escritura en un parámetro sincronizado actualiza el bloque de datos y marca como modificada la entrada correspondiente. El cliente puede enviar el bloque completo con el hash de la distribución o una actualización parcial que solo enumera por índice las entradas modificadas. El cliente receptor solo acepta el bloque completo si coinciden el hash y el tamaño con los que calculó, y aplica las actualizaciones parciales entrada por entrada. Las copias remotas nunca envían cambios de vuelta.

Si un avatar remoto necesita la primera pose y los ajustes de quien lo lleva, el cliente receptor lo mantiene inactivo y aplaza su configuración hasta recibirlos. Si llega un bloque de datos completo durante la espera, el cliente lo guarda y lo comprueba durante la configuración, antes del aviso de que el avatar remoto se ha cargado. Solo aplica el bloque si coinciden el hash de la distribución y el tamaño. Como el avatar se activa antes de configurarse, `Awake` y `OnEnable` se ejecutan en sus componentes y scripts antes de que se apliquen los valores. El juego envía el aviso de carga incluso si el cliente rechaza el bloque. Antes de 2026.4.0, el cliente receptor activaba el avatar y volvía a ocultarlo durante la espera.

## Entradas del menú de AAS y nombres de parámetros [#aas-menu-entries-and-parameter-names]

Durante la configuración, el juego lee cada `CVRAdvancedSettingsEntry` y, a partir de su `machineName`, registra los nombres de los parámetros del Animator que controla esa entrada.

| Tipo de entrada | Parámetros del Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Resto de tipos (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Por ejemplo, para un selector de color llamado `HairColor`, el controlador debe declarar los parámetros de coma flotante `HairColor-r`, `HairColor-g` y `HairColor-b`. Un único parámetro llamado `HairColor` no recibe ningún valor del selector.

Cuando una entrada del menú hace referencia a un parámetro por su nombre, el juego lo marca como `IsAAS`. Esa marca es un requisito para que el valor pueda guardarse en un perfil.

## Perfiles [#profiles]

`GetAdditionalSettingsCurrent()` reúne los parámetros para los que `CanSaveToProfile` devuelve verdadero.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

En un perfil solo se guardan parámetros válidos que estén vinculados a una entrada del menú de AAS, que no sean básicos y que no estén controlados por una curva de animación. Un parámetro que solo se controla por medio de scripts, controladores de parámetros u OSC se sincroniza si cabe en el presupuesto, pero nunca se guarda en el perfil.

Al cargar un perfil, `ApplyAdvancedSettingsFileProfile(values)` llama a `SetParameter` por cada valor guardado y notifica el cambio al menú mediante `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` sigue el mismo procedimiento con los valores predeterminados del avatar y el juego solo lo llama al configurar el avatar local.

## Inspección de avatares [#inspecting-an-avatar]

Para el desarrollo de herramientas y mods, `AvatarAnimatorManager` expone dos propiedades de solo lectura.

| Propiedad | Significado |
| --- | --- |
| `SyncedParameterCount` | Número de parámetros incluidos en la distribución. |
| `AasLayoutHash` | Hash de esa distribución. Dos clientes con el mismo avatar deberían obtener el mismo hash. |

Las versiones anteriores del juego exponían contadores por tipo (`AASBitUsage`, `AASSyncedFloatCount` y otros) y un único indicador de cambios pendientes, que ya no están disponibles.
