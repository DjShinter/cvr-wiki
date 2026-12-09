---
title: "Ranuras de sustitución y capas"
description: "Nombres de las ranuras de sustitución de clips del Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), constantes con los nombres de las capas y efecto de los emotes clásicos en las capas de las manos."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Para reproducir un emote, cambiar de estado o animar al avatar cuando se sienta o muere, el juego busca nombres concretos de ranuras de sustitución en el `AnimatorOverrideController` del avatar. También identifica cuatro capas del Animator por su nombre. Durante un emote clásico, el peso de las capas `LeftHand` y `RightHand` baja a `0` para evitar que las animaciones de las manos interfieran con el emote.

## Ranuras de emotes [#emote-slots]

| Nombre de la ranura | Nombre del clip predeterminado | Función |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Emote predeterminado 1 |
| `Emote2` | `Bow` | Emote predeterminado 2 |
| `Emote3` | `Die` | Emote predeterminado 3. La ranura se ocupa temporalmente con el clip de muerte, como se detalla más abajo. |
| `Emote4` | `Backflip` | Emote predeterminado 4 |
| `Emote5` | `Point` | Emote predeterminado 5 |
| `Emote6` | `Sad` | Emote predeterminado 6 |
| `Emote7` | `Salute` | Emote predeterminado 7 |
| `Emote8` | `Dance` | Emote predeterminado 8 |

Cada columna tiene su propio arreglo. `AvatarAnimatorManager.DefaultEmoteSlotNames` contiene los nombres de las ranuras que busca `AnimatorOverrideController` y `AvatarAnimatorManager.DefaultEmoteNames` reúne los nombres de los clips predeterminados.

Al configurar el avatar, `FindLegacyEmotesAndToggles()` recorre `_originalOverrides` y guarda en `_legacyOverrideEmoteNames` el nombre del clip de cada ranura con una sustitución. El menú obtiene de esa lista las etiquetas de los emotes mediante `AvatarAnimatorManager.GetLegacyEmoteNames()`, por lo que el jugador ve el nombre del clip que se asignó a la ranura.

## Ranuras de estados seleccionables [#toggle-slots]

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

El menú también toma los nombres de los clips de sustitución como etiquetas mediante `AvatarAnimatorManager.GetLegacyToggleNames()`. Las etiquetas predeterminadas son `Default, State 1..State 7`. El parámetro entero `Toggle` selecciona la ranura activa, como se indica en [Parámetros del Animator](/avatars/animator-parameters/).

## Ranuras especiales [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` usa esta ranura cuando un asiento proporciona una animación personalizada para sentarse (su `overrideAnimation`). Cuando cambia el asiento que ocupa un jugador, `PlayerBase.SetSeat` aplica la animación:

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

La animación se aplica a todas las copias del avatar, de modo que los demás jugadores también la ven. Las copias remotas identifican el asiento a partir del indicador que señala si el jugador está sentado y del padre de movimiento al que está vinculado. Si el avatar se carga o se sustituye mientras el jugador sigue sentado, el juego vuelve a aplicar el clip. Antes de 2026.4.0, la animación del asiento solo se aplicaba a la copia local del avatar.

El controlador de serie no tiene un clip predeterminado con ese nombre. La ranura solo existe como destino de sustitución.

### `Emote3` (animación de muerte) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` asigna temporalmente el clip de muerte a `Emote3` y, después de reproducirlo, restaura la asignación anterior.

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

Si la ranura `Emote3` («Die») tenía un clip personalizado, el juego lo restaura al terminar la animación de muerte. El clip de esa animación procede del mundo y llega a través del sistema de combate, sin depender de las animaciones del avatar.

## Constantes con los nombres de las capas del Animator [#animator-layer-name-constants]

`AvatarDefinitions` declara los cuatro nombres de capa a los que hace referencia el juego.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

El juego nunca modifica el peso de la capa `Toggles`. La constante se incluye para el controlador predeterminado del avatar y para la configuración de las sustituciones de clips.

## Configuración del controlador [#controller-setup]

Al cargar el avatar, `AvatarAnimatorManager.SetupManager` comprueba el controlador del Animator. Si es un `AnimatorOverrideController`, el juego añade sus animaciones predeterminadas a las ranuras sin clip de sustitución mediante `CVRAnimatorManager.ReplaceDefaultAnimations`. Si es de cualquier otro tipo, lo sustituye por el controlador de avatar predeterminado del juego.

## Peso de las capas durante los emotes clásicos [#legacy-emote-layer-weight-gating]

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

`IsLegacyEmotePlaying()` examina el clip que se está reproduciendo en la capa `Locomotion/Emotes` y devuelve `true` si el nombre contiene `Emote` o coincide con el nombre de un emote de sustitución. Por eso, al reproducir cualquier emote de la lista de sustituciones, incluidos los personalizados, se desactivan las capas de las manos hasta que termina.

Los avatares remotos omiten esa comprobación. El cliente de quien lleva el avatar indica en el paquete de movimiento, mediante un estado de IK, si hay un emote en reproducción. Cada cliente remoto pasa ese estado a `ApplyEmoteState` para que las capas de las manos respondan igual que en el cliente de quien lleva el avatar.

Para reproducir un clip que no sea un emote en la capa `Locomotion/Emotes` sin reducir a cero el peso de las capas de las manos, el nombre del clip no debe contener `Emote` ni coincidir con un nombre de la lista de sustituciones. Como es fácil incumplir esa condición al renombrar un clip, resulta más sencillo colocarlo en una capa aparte.
