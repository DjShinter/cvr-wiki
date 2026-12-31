---
title: "Seguimiento facial por OSC"
description: "Seguimiento facial OSC en avatares: float de /avatar/parameters, nombres de ojos y Unified Expressions, prefijo v2/, OSCQuery y bloque de datos faciales."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Las aplicaciones de seguimiento facial del equipo pueden controlar la cara del avatar por OSC de dos maneras, mediante valores de coma flotante individuales en `/avatar/parameters/<Name>` o mediante un único bloque binario de 102 bytes en `/tracking/face/v1`. El juego admite ambos formatos cuando OSC es el módulo de seguimiento facial seleccionado, y el avatar refleja las expresiones a través de sus componentes [CVR Face Tracking](/cck/components/cvr-face-tracking). En esta página se recogen los nombres de los parámetros y el orden de los bytes. Los puertos y el resto de la interfaz OSC se describen en [OSC](/avatars/osc/).

## Activación [#turning-it-on]

En Settings > Implementation > Face tracking > Eye Tracking Module y Mouth Tracking Module se puede seleccionar OSC de forma independiente para cada módulo. OSC también debe estar activo (véase [OSC](/avatars/osc/)). Un módulo OSC solo proporciona datos mientras el servidor OSC está en funcionamiento. Si pasan 5 s desde el último valor reconocido, deja de proporcionarlos hasta que recibe nuevos datos. Los tipos de [flujo de parámetros](/avatars/parameter-streams/) Local Player Eye Tracking y Local Player Mouth Tracking consultan ese mismo estado.

## Valores de coma flotante para el Animator y el seguimiento facial [#floats-feed-the-animator-and-face-tracking]

Cada valor de coma flotante que se envía a `/avatar/parameters/<Name>` tiene dos efectos. Si el avatar declara un parámetro del Animator con ese nombre exacto, se escribe el valor como con cualquier otro parámetro OSC. También reciben el valor los módulos OSC de seguimiento facial activos, que identifican el parámetro por el segmento del nombre que aparece después de la última `/`. Así, tanto `/avatar/parameters/EyeLidRight` como `/avatar/parameters/v2/EyeLidRight` controlan el valor de seguimiento facial de `EyeLidRight`, aunque el Animator no declare ninguno de esos nombres.

El Animator utiliza el nombre completo. `v2/EyeLidRight` solo escribe en un parámetro llamado exactamente `v2/EyeLidRight`. Por tanto, los nombres con prefijo no entran en conflicto con los parámetros sin prefijo del avatar. Los valores enteros y booleanos, así como los mensajes sin argumentos, solo modifican el parámetro del Animator. El seguimiento facial admite únicamente valores de coma flotante.

## Parámetros de ojos y cejas [#eye-and-brow-parameters]

El módulo OSC de seguimiento ocular reconoce los siguientes nombres.

| Parámetro | Efecto |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Dirección de la mirada de cada ojo, de `-1` a `1`. Los valores se combinan para calcular el punto de mirada y también se separan según el signo para generar las expresiones de mirar a la izquierda, a la derecha, arriba y abajo. |
| `EyeLidRight`, `EyeLidLeft` | `0` corresponde al ojo cerrado, `0.75` al ojo abierto y relajado, y `1` a la apertura máxima. El cierre va de `0.75` a `0` y la ampliación de la apertura va de `0.75` a `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Grado en que se entrecierra cada ojo. Se escribe el valor sin modificarlo. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Tamaño de la pupila de cada ojo. El módulo registra los valores mínimo y máximo que ha recibido. Los valores superiores a su punto medio controlan la dilatación de la pupila y los inferiores controlan la contracción. |
| `BrowPinchRight`, `BrowPinchLeft` | Acercamiento de las cejas. |
| `BrowLowererRight`, `BrowLowererLeft` | Descenso de las cejas. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Elevación de la parte interna de las cejas. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Elevación de la parte externa de las cejas. |

`PupilDiameterRight` y `PupilDiameterLeft` sustituyen al parámetro único `PupilDilation` de versiones anteriores del juego. Como el intervalo se determina mientras funciona el módulo, los primeros valores que recibe pueden producir cambios desiguales en el tamaño de las pupilas.

## Boca, mandíbula y lengua (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

El módulo OSC de seguimiento de la boca asigna cada nombre de Unified Expressions v2 a una expresión de la boca. Reconoce los siguientes nombres.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` y `NeckFlexLeft` se incorporaron en la versión actual del juego.

### Parámetros bucales con signo [#signed-mouth-parameters]

Algunos parámetros consisten en un único valor de coma flotante con signo que el módulo desdobla en dos expresiones según el signo recibido.

| Parámetro | Efecto del valor positivo | Efecto del valor negativo |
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

Si el avatar declara uno de estos nombres, el parámetro correspondiente del Animator recibe el valor de coma flotante original con su signo. El desdoblamiento solo se aplica al seguimiento facial.

## OSCQuery [#oscquery]

OSCQuery enumera todos los parámetros declarados por el avatar en `/avatar/parameters/`. Mientras funciona el módulo OSC de seguimiento ocular, incluye también `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` y `v2/EyeLidLeft`. Si el avatar tiene un componente CVR Face Tracking, añade los demás nombres de ojos con prefijo `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight`, etc.) mientras funciona el módulo ocular, y todos los nombres de la boca con prefijo `v2/` mientras funciona el módulo de la boca. Se omite cada nombre cuando alguno de los parámetros del avatar ya termina en él. De este modo, una aplicación compatible con OSCQuery encuentra un canal para cada forma aunque el avatar no las declare.

OSCQuery también enumera `/avatar/avatarfullfacetracking`, un booleano de solo lectura que vale verdadero cuando el avatar tiene un componente CVR Face Tracking, ningún parámetro sincronizado tiene un nombre que empiece por `v2/` o contenga `/v2/`, y está en funcionamiento un módulo OSC de seguimiento ocular o de la boca. La aplicación emisora puede consultar ese indicador (el juego también lo envía después de cada cambio de avatar) para elegir entre el bloque de datos faciales y el canal `/avatar/parameters/`.

## Bloque de datos faciales [#face-blob]

El juego también admite el seguimiento facial mediante un solo mensaje OSC en `/tracking/face/v1`, cuyo único argumento es un bloque binario de exactamente 102 bytes, uno por cada forma de Unified Expressions. El intervalo de `0` a `255` se convierte al de `0` a `1`. El módulo OSC de seguimiento ocular lee los primeros 26 bytes y el de seguimiento de la boca, los 76 restantes. El juego ignora los bloques de cualquier otra longitud y los mensajes con más de un argumento. Si llegan varios bloques en un mismo fotograma, solo se utiliza el más reciente. La dirección de la mirada se calcula a partir de las cuatro formas de mirada de cada ojo.

| Bytes | Formas, en orden |
|-------|------------------|
| `0` a `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` a `9` | EyeClosedRight, EyeClosedLeft |
| `10` a `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` a `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` a `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` a `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` a `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` a `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` a `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` a `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` a `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Comprobación del funcionamiento [#testing]

Para comprobar la recepción, se activa Settings > Implementation > OSC > Enable Verbose Logging y se busca en el registro del juego la línea `[Receiving] Found handler and Queued action for /tracking/face/v1` o las direcciones de los parámetros enviados (véase [OSC](/avatars/osc/#testing-your-setup)). Los demás jugadores solo ven los movimientos de la cara del avatar mientras están cerca de él y lo miran. Véase [Escalado y ocultación](/avatars/scaling-and-culling/#network-ik-interest).
