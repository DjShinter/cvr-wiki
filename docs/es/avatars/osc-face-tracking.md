---
title: "Seguimiento facial por OSC"
description: "Cómo se escriben los parámetros OSC tanto en el Animator como en el búfer de seguimiento facial y qué parámetros de Unified Expressions reconocen los módulos OSC de ChilloutVR para los ojos, las cejas, la boca, la mandíbula y la lengua."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Cada valor de tipo float que envías por OSC a `/avatar/parameters/<Name>` entra en la cola de parámetros del Animator del avatar y en la cola de seguimiento facial. Si está activo el módulo OSC de seguimiento de ojos o de boca, los nombres de esta página controlan el seguimiento facial aunque tu Animator no los declare. Los valores OSC de tipo `int` y `bool` solo actualizan el parámetro del Animator. Los módulos OSC de ojos y boca dejan de proporcionar datos cuando pasan 5 s sin recibir un parámetro reconocido.

## Cómo se escribe en ambas colas

`OSCAvatarModule.HandleIncoming` interpreta la dirección y el tipo de valor.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Para calcular el hash de los datos de seguimiento facial, el módulo toma el último segmento de la ruta delimitada por `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Así, `/avatar/parameters/EyeLidRight` y `/avatar/parameters/v2/EyeLidRight` dan el mismo hash para el seguimiento facial. La cola del Animator del avatar usa la parte completa que sigue a la ruta base (`v2/EyeLidRight`) como nombre de parámetro. Por eso, los nombres con prefijo al estilo de VRC apuntan a parámetros distintos de los que no llevan prefijo. Para que un nombre con prefijo coincida con un parámetro del Animator, el avatar tiene que declarar el nombre completo, por ejemplo `v2/Foo`.

La escritura en el Animator siempre pasa por `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, como se describe en [Escritura de parámetros](/avatars/parameter-setters/).

## Parámetros de ojos y cejas

El módulo OSC de ojos (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) reconoce estos nombres.

| Parámetro | Efecto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Dirección de la mirada de cada ojo, de `-1` a `1`. Los valores se combinan para calcular el punto de mirada y se separan según su signo para controlar las expresiones de mirar a izquierda o derecha y arriba o abajo. |
| `EyeLidRight`, `EyeLidLeft` | El parpadeo se calcula con `InverseLerp(0.75, 0, value)` (el ojo está completamente cerrado en `0`) y la apertura amplia con `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Entrecierra los ojos. El valor se escribe tal cual. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Tamaño de la pupila de cada ojo. El módulo guarda el menor y el mayor valor que ha recibido. Los valores por encima del punto medio dilatan la pupila y los que quedan por debajo la contraen. |
| `BrowPinchRight`, `BrowPinchLeft` | Acerca las cejas entre sí. |
| `BrowLowererRight`, `BrowLowererLeft` | Baja las cejas. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Eleva la parte interna de la ceja. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Eleva la parte externa de la ceja. |

`PupilDiameterRight` y `PupilDiameterLeft` sustituyen el parámetro único `PupilDilation` de versiones anteriores del juego. El módulo aprende el intervalo durante la ejecución, así que los primeros valores que recibe pueden producir cambios desiguales.

## Boca, mandíbula y lengua (Unified Expressions)

El módulo OSC de boca (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) asocia cada nombre de Unified Expressions v2 con una expresión de la boca. Reconoce estos nombres.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` y `NeckFlexLeft` son nuevos en la versión actual del juego.

### Parámetros bipolares de la boca

Algunos parámetros son un único valor de tipo float con signo. El módulo usa el signo para decidir en cuál de las dos entradas de Unified Expressions escribe.

| Parámetro | Efecto con un valor positivo | Efecto con un valor negativo |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | infla la mejilla derecha | hunde la mejilla derecha |
| `CheekPuffSuckLeft` | infla la mejilla izquierda | hunde la mejilla izquierda |
| `JawX` | mandíbula a la derecha | mandíbula a la izquierda |
| `JawZ` | mandíbula hacia delante | mandíbula hacia atrás |
| `MouthUpperX` | labio superior a la derecha | labio superior a la izquierda |
| `MouthLowerX` | labio inferior a la derecha | labio inferior a la izquierda |
| `TongueX` | lengua a la derecha | lengua a la izquierda |
| `TongueY` | lengua hacia arriba | lengua hacia abajo |
| `TongueArchY` | arco de la lengua hacia arriba | arco de la lengua hacia abajo |
| `TongueShape` | forma positiva de la lengua | forma negativa de la lengua |

El Animator recibe el valor de tipo float con signo tal como llegó. Solo el seguimiento facial lo divide en dos expresiones.

## Tiempo de espera

Ambos módulos recuerdan cuándo recibieron por última vez un parámetro reconocido. Si pasan 5 s sin recibir otro, `IsDataAvailable()` devuelve `false` hasta que llegan nuevos datos. También devuelve `false` mientras el servidor OSC esté detenido.

## Parámetros disponibles en OSCQuery

Al enlazar un servidor OSC, `OSCAvatarModule.SetupOSCQuery` publica todos los parámetros del avatar en `/avatar/parameters/...`. Si el módulo de ojos activo es el de OSC, también añade los nombres de ojos con el prefijo `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` y otros), aunque el Animator del avatar no los declare. El módulo de boca funciona igual. Así, un cliente OSCQuery remoto puede enviar datos de seguimiento facial por el canal estándar `/avatar/parameters/` sin que tengas que declarar cada forma en tu avatar.

:::note[Próximamente en public-nightly]
Desde la compilación 27002562 (2026-11-29), el juego también recibe datos de seguimiento facial en un único mensaje OSC en `/tracking/face/v1`. Su único argumento es un blob de exactamente 102 bytes, uno por cada forma de Unified Expressions. Los valores de 0 a 255 se convierten al intervalo de 0 a 1. El módulo OSC de ojos lee los primeros 26 bytes y el de boca lee los otros 76. El juego ignora cualquier blob de otra longitud. OSCQuery también muestra `/avatar/name`, el nombre del avatar actual como cadena de solo lectura, y `/avatar/avatarfullfacetracking`, un valor de tipo bool de solo lectura. Este valor es verdadero si el avatar tiene seguimiento facial, no tiene ningún parámetro sincronizado cuyo nombre empiece por `v2/` y hay un módulo OSC de ojos o de boca activo. La aplicación que envía los datos puede consultar ese valor para elegir entre el blob y el canal `/avatar/parameters/`.
:::
