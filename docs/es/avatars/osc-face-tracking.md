---
title: "Seguimiento facial por OSC"
description: "Escritura de parámetros OSC en el Animator y en el búfer de seguimiento facial, con la lista completa de parámetros de Unified Expressions que reconocen los módulos OSC de ChilloutVR para los ojos, las cejas, la boca, la mandíbula y la lengua."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Cada valor de coma flotante que llega por OSC a `/avatar/parameters/<Name>` se añade tanto a la cola de parámetros del Animator del avatar como a la de seguimiento facial. Si el seguimiento facial está a cargo de un módulo OSC de seguimiento ocular o de la boca, los parámetros descritos en esta página controlan las expresiones aunque sus nombres no figuren en el Animator. Los valores OSC de tipo `int` y `bool` solo actualizan el parámetro del Animator. Los módulos OSC de seguimiento ocular y de la boca dejan de proporcionar datos si pasan 5 s sin recibir un parámetro reconocido.

## Escritura en ambas colas [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` interpreta la dirección y distingue el tipo de valor recibido.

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

Por eso, `/avatar/parameters/EyeLidRight` y `/avatar/parameters/v2/EyeLidRight` producen el mismo hash para el seguimiento facial. La cola del Animator, en cambio, toma todo lo que sigue a la ruta base (`v2/EyeLidRight`) como nombre del parámetro. Así, los nombres con prefijo al estilo de VRC se mantienen separados de los parámetros sin prefijo del Animator. Para que un mensaje con prefijo afecte al Animator, el avatar debe declarar el nombre completo, por ejemplo, `v2/Foo`.

En el Animator, el valor siempre se escribe mediante `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, tal como se describe en [Escritura de parámetros](/avatars/parameter-setters/).

## Parámetros de ojos y cejas [#eye-and-brow-parameters]

El módulo OSC de seguimiento ocular (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) reconoce los parámetros de la tabla.

| Parámetro | Efecto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Dirección de la mirada de cada ojo, de `-1` a `1`. El módulo combina los valores para calcular el punto hacia el que se dirige la mirada y los separa según el signo para controlar las expresiones de mirar a la izquierda, a la derecha, arriba o abajo. |
| `EyeLidRight`, `EyeLidLeft` | El módulo calcula el parpadeo con `InverseLerp(0.75, 0, value)` (el ojo se cierra por completo en `0`) y la apertura amplia del ojo con `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Grado en que se entrecierra cada ojo. Se escribe el valor recibido sin modificarlo. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Tamaño de la pupila de cada ojo. El módulo lleva un registro del valor mínimo y máximo que ha recibido. Los valores por encima del punto medio entre ambos controlan la dilatación de la pupila, y los que quedan por debajo controlan la contracción. |
| `BrowPinchRight`, `BrowPinchLeft` | Acercamiento de las cejas. |
| `BrowLowererRight`, `BrowLowererLeft` | Descenso de las cejas. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Elevación de la parte interna de cada ceja. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Elevación de la parte externa de cada ceja. |

`PupilDiameterRight` y `PupilDiameterLeft` sustituyen al parámetro único `PupilDilation` de versiones anteriores del juego. Como el módulo determina el intervalo durante la ejecución, los primeros valores que recibe tras iniciarse pueden producir cambios desiguales en el tamaño de la pupila.

## Boca, mandíbula y lengua (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

El módulo OSC de seguimiento de la boca (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) reconoce los siguientes nombres de Unified Expressions v2 y asigna cada uno a una expresión de la boca.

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

La versión actual del juego incorpora `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` y `NeckFlexLeft`.

### Parámetros bucales con signo [#bipolar-mouth-parameters]

Algunos parámetros contienen un único valor de coma flotante con signo. El módulo elige en cuál de las dos entradas de Unified Expressions escribe el valor según el signo de ese valor.

| Parámetro | Efecto con un valor positivo | Efecto con un valor negativo |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | mejilla derecha inflada | mejilla derecha hundida |
| `CheekPuffSuckLeft` | mejilla izquierda inflada | mejilla izquierda hundida |
| `JawX` | mandíbula hacia la derecha | mandíbula hacia la izquierda |
| `JawZ` | mandíbula hacia delante | mandíbula hacia atrás |
| `MouthUpperX` | labio superior hacia la derecha | labio superior hacia la izquierda |
| `MouthLowerX` | labio inferior hacia la derecha | labio inferior hacia la izquierda |
| `TongueX` | lengua hacia la derecha | lengua hacia la izquierda |
| `TongueY` | lengua hacia arriba | lengua hacia abajo |
| `TongueArchY` | curvatura de la lengua hacia arriba | curvatura de la lengua hacia abajo |
| `TongueShape` | forma positiva de la lengua | forma negativa de la lengua |

El desdoblamiento en dos expresiones solo se aplica al seguimiento facial. El Animator recibe el valor de coma flotante con su signo tal como llegó.

## Tiempo de espera [#timeout]

Los dos módulos registran cuándo recibieron por última vez un parámetro reconocido. Si pasan 5 s sin recibir otro, `IsDataAvailable()` devuelve `false` hasta que llegan nuevos datos. El método también devuelve `false` mientras el servidor OSC está detenido.

## Parámetros disponibles en OSCQuery [#oscquery-surface]

Cuando el servidor OSC se vincula a una dirección, `OSCAvatarModule.SetupOSCQuery` publica todos los parámetros del avatar en `/avatar/parameters/...`. Si el módulo OSC de seguimiento ocular es el que está activo, añade también los nombres de los parámetros oculares con el prefijo `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` y otros), aunque el Animator del avatar no los declare. Lo mismo ocurre con el módulo OSC de la boca cuando está activo. Así, un cliente OSCQuery remoto puede enviar datos de seguimiento facial por el canal estándar `/avatar/parameters/` sin que el creador del avatar tenga que declarar cada forma.

OSCQuery también publica `/avatar/name`, una cadena de solo lectura con el nombre del avatar actual, y `/avatar/avatarfullfacetracking`, un booleano de solo lectura. Este último vale verdadero cuando el avatar tiene seguimiento facial, ningún parámetro sincronizado tiene un nombre que empiece por `v2/` o contenga `/v2/` y está activo un módulo OSC para los ojos o la boca. La aplicación emisora puede consultar este indicador para elegir entre el bloque de datos faciales que se describe a continuación y el canal `/avatar/parameters/`.

## Bloque de datos faciales [#face-blob]

El juego también admite datos de seguimiento facial en un único mensaje OSC en `/tracking/face/v1`, cuyo único argumento es un bloque binario de exactamente 102 bytes. Cada byte corresponde a una forma de Unified Expressions y su valor, de 0 a 255, se convierte a un valor de 0 a 1. El módulo OSC de ojos lee los primeros 26 bytes y el de boca, los 76 restantes. El juego ignora los bloques de cualquier otra longitud y los mensajes con más de un argumento.
