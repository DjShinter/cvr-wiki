---
title: "Ranuras de sustitución y capas"
description: "Nombres de las ranuras de sustitución de clips del Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), constantes con los nombres de las capas y cómo los emotes clásicos controlan las capas de las manos."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Para reproducir emotes, cambiar de estado o animar al avatar cuando se sienta o muere, el juego busca ranuras por su nombre en el `AnimatorOverrideController` de tu avatar. El juego también identifica cuatro capas del Animator por su nombre. Mientras se reproduce un emote clásico, pone el peso de las capas `LeftHand` y `RightHand` en `0` para que las animaciones de las manos no interfieran con el emote.

## Ranuras de emotes

| Nombre de la ranura | Nombre del clip predeterminado | Función |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Emote predeterminado 1 |
| `Emote2` | `Bow` | Emote predeterminado 2 |
| `Emote3` | `Die` | Emote predeterminado 3. La ranura también se reutiliza temporalmente para reproducir la animación de muerte, como se explica más abajo. |
| `Emote4` | `Backflip` | Emote predeterminado 4 |
| `Emote5` | `Point` | Emote predeterminado 5 |
| `Emote6` | `Sad` | Emote predeterminado 6 |
| `Emote7` | `Salute` | Emote predeterminado 7 |
| `Emote8` | `Dance` | Emote predeterminado 8 |

Cada columna está disponible como un arreglo. `AvatarAnimatorManager.DefaultEmoteSlotNames` contiene los nombres de ranura que busca `AnimatorOverrideController` y `AvatarAnimatorManager.DefaultEmoteNames` contiene los nombres de los clips predeterminados.

Al configurar el avatar, `FindLegacyEmotesAndToggles()` recorre `_originalOverrides` y registra en `_legacyOverrideEmoteNames` el nombre del clip asignado a cada ranura con una sustitución. El menú usa esa lista para mostrar los nombres de los emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`). El nombre que le pongas a tu clip es el que verá el usuario.

## Ranuras de estados

| Nombre de la ranura | Índice en la lista de estados |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Las etiquetas del menú también se toman de los nombres de los clips de sustitución (`AvatarAnimatorManager.GetLegacyToggleNames()`). Las etiquetas predeterminadas son `Default, State 1..State 7`. El parámetro entero `Toggle` del Animator selecciona la ranura activa (consulta [Parámetros del Animator](/avatars/animator-parameters/)).

## Ranuras especiales

### `LocSitting`

`CVRSeat` usa esta ranura cuando un asiento proporciona una animación personalizada para sentarse. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` hace esta llamada.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

El controlador que trae el juego no incluye un clip predeterminado con ese nombre. La ranura solo sirve como destino de una sustitución.

:::note[Coming in public-nightly]
Desde la versión 27075534 (2026-12-02), la animación personalizada de un asiento se asigna a la ranura `LocSitting` en todas las copias de tu avatar, así que los demás jugadores también la ven. El juego vuelve a asignarla si tu avatar se carga o se sustituye mientras sigues sentado.
:::

### `Emote3` (animación de muerte)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` cambia temporalmente el clip asignado a `Emote3`, lo reproduce y luego restaura el clip anterior.

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

Si asignaste tu propio clip a `Emote3` («Die»), ese es el clip que el juego restaura al terminar la animación de muerte. El sistema de combate obtiene del mundo el clip de la animación de muerte.

## Constantes con los nombres de las capas del Animator

`AvatarDefinitions` declara cuatro nombres de capas que usa el juego.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

El peso de la capa `Toggles` se mantiene fijo. La constante se usa con el controlador predeterminado del avatar y al configurar sustituciones.

## Configuración del controlador

Al cargar el avatar, `AvatarAnimatorManager.SetupManager` comprueba qué controlador usa el Animator. Si es un `AnimatorOverrideController`, el juego pone sus animaciones predeterminadas en las ranuras para las que no hayas asignado un clip de sustitución (`CVRAnimatorManager.ReplaceDefaultAnimations`). Para cualquier otro tipo de controlador, el juego lo cambia por el controlador de avatar predeterminado.

## Peso de las capas durante los emotes clásicos

En el avatar local, `PlayerBase.LegacyEmoteCheck()` se ejecuta en cada actualización tardía y pasa el resultado de `AnimatorManager.IsLegacyEmotePlaying()` a `ApplyEmoteState`.

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` comprueba el clip actual de la capa `Locomotion/Emotes` y devuelve `true` si el nombre contiene `Emote` o coincide con el de algún emote de sustitución. Así, cualquier emote de la lista de sustituciones, incluidos los que creaste tú, desactiva las capas de las manos mientras se reproduce.

En los avatares remotos, el cliente del jugador que lleva el avatar comunica si hay un emote en reproducción mediante un estado de IK en el paquete de movimiento. Cada cliente remoto pasa ese estado a `ApplyEmoteState` para que las manos remotas sigan el mismo estado.

Si quieres reproducir en la capa `Locomotion/Emotes` un clip que no sea un emote y mantener el peso de las capas de las manos, el nombre del clip no debe contener `Emote` ni coincidir con el de un clip de sustitución. Es fácil incumplir esa condición al cambiar el nombre de un clip, así que es más sencillo ponerlo en una capa aparte.
