---
title: Ajustes del mundo
description: "Con CVR.WorldSettings, un script de mundo puede ocultar props o jugadores remotos al usuario local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Un script de mundo puede usar `CVR.WorldSettings` para ocultar props u otros jugadores al usuario local, por ejemplo, durante una secuencia que controla el propio script. Los dos métodos disponibles, `SetPropVisibility(bool)` y `SetPlayerVisibility(bool)`, afectan tanto a lo que el usuario local ve como a lo que puede hacer. El anfitrión solo proporciona estos enlaces a los scripts de mundo, de modo que en los scripts de props y avatares las importaciones se resuelven con implementaciones vacías y las llamadas no tienen efecto.

## Definición [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

La implementación vacía incluye también `SetPropUsability`, `SetPenVisibility` y `SetPenUsability`, pero estos métodos solo aparecen como comentarios y carecen de enlaces del anfitrión, por lo que no se pueden invocar.

## Enlaces del anfitrión [#host-bindings]

| Importación (módulo `CVR`) | Propietario | Alcance | Llamada al juego |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Solo los scripts de mundo reciben estos enlaces, porque `BindingManager.BindWorld` registra `WorldSettingsBindings` y `BindProp` omite ese registro. La [referencia de la API](index.md#world-linker-versus-prop-linker) describe la diferencia entre ambos enlazadores.

## Visibilidad de los props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Según la documentación de la implementación vacía, mientras la visibilidad esté desactivada, el usuario local no puede generar props ni ver los que hayan generado otros usuarios. Los props ya generados se desactivan, aunque siguen cargados, y se suspenden tanto la descarga como la instanciación de props.

Aunque el ajuste es local a cada cliente, el script de mundo se ejecuta en todos ellos. Por eso, si la llamada se hace sin condiciones, el cambio afecta a todos los usuarios de la instancia en sus respectivos equipos.

## Visibilidad de los jugadores [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Según la documentación de la implementación vacía, mientras la visibilidad esté desactivada, el usuario local deja de ver a los demás y no puede comunicarse por voz. Los demás usuarios siguen viendo al usuario local, y el ajuste no afecta a los props ni a los lápices.

## Notas [#notes]

Como ninguno de los dos ajustes ofrece un método de lectura ni un evento de cambio, el script debe guardar en sus propios campos los valores que haya aplicado.

Al descargar el mundo, `WorldLoader` restablece la visibilidad de props y jugadores para que el ajuste no se arrastre al siguiente mundo. Mientras el mundo siga cargado, cada valor se mantiene hasta que el script lo cambie, por lo que al terminar la secuencia se debe restablecer la visibilidad a `true`.

## Código fuente [#source]

| Tipo | Función |
| --- | --- |
| `CVR.WorldSettings` | API de C# que incluye los métodos comentados. |
| `WasmScripting.WorldSettingsBindings` | Enlaces del anfitrión que proporciona el CCK. |
| `WorldSettingsBindings` | Enlaces del anfitrión que proporciona el juego. |

## Temas relacionados [#related]

Las páginas de [funciones del anfitrión de CVR](cvr-bindings.md) y [permisos](../permissions.md) amplían la información sobre los enlaces y el control de acceso.
