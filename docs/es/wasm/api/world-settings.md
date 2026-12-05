---
title: Ajustes del mundo
description: "CVR.WorldSettings permite que un script de mundo oculte objetos generables o jugadores remotos para el usuario local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Con `CVR.WorldSettings`, un script de mundo puede ocultar objetos generables u otros jugadores para el usuario local, por ejemplo, durante una secuencia controlada por el script. Sus dos métodos disponibles, `SetPropVisibility(bool)` y `SetPlayerVisibility(bool)`, cambian lo que el usuario local puede ver y hacer. Solo tienen enlaces para scripts de mundo. En los scripts de objetos generables o avatares, sus importaciones se resuelven con implementaciones vacías y las llamadas no hacen nada.

## Definición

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

La implementación vacía también contiene `SetPropUsability`, `SetPenVisibility` y `SetPenUsability`. Esos métodos están comentados y carecen de enlaces del anfitrión, por lo que no puedes llamarlos.

## Enlaces del anfitrión

| Importación (módulo `CVR`) | Propietario | Alcance | Llamada al juego |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registra `WorldSettingsBindings`. Como `BindProp` omite ese registro, solo los scripts de mundo tienen acceso a esos enlaces. Consulta la [Referencia de la API](index.md#world-linker-versus-prop-linker).

## Visibilidad de objetos generables

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Según la documentación de la implementación vacía, cuando desactivas la visibilidad de los objetos generables, el usuario local deja de ver los objetos que han generado otros usuarios y tampoco puede generar los suyos. Los objetos ya generados se desactivan y permanecen cargados. La descarga y la instanciación de objetos generables se ponen en pausa.

El ajuste se aplica en cada cliente por separado. Como el script de mundo se ejecuta en todos los clientes, si haces la llamada sin ninguna condición, el ajuste se aplica a todos los usuarios de la instancia en sus propios equipos.

## Visibilidad de jugadores

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Según la documentación de la implementación vacía, cuando desactivas la visibilidad de los jugadores, el usuario local deja de ver a los demás y pierde la posibilidad de comunicarse por voz. Los demás usuarios todavía pueden verlo. Los objetos generables y los lápices siguen funcionando como de costumbre.

## Notas

Ambos ajustes carecen de métodos de lectura y de eventos de cambio. Guarda en tus propios campos los valores que hayas aplicado.

`WorldLoader` restablece la visibilidad de ambos ajustes al descargar el mundo, de modo que el cambio queda limitado a ese mundo. Dentro de tu mundo, el ajuste se mantiene hasta que lo cambies. Vuelve a establecer la visibilidad en `true` al terminar la secuencia.

## Fuente

| Tipo | Función |
| --- | --- |
| `CVR.WorldSettings` | API de C# y métodos comentados. |
| `WasmScripting.WorldSettingsBindings` | Enlaces del anfitrión en el CCK. |
| `WorldSettingsBindings` | Enlaces del anfitrión en el juego. |

## Temas relacionados

Consulta [Funciones del anfitrión de CVR](cvr-bindings.md) y [Permisos](../permissions.md).
