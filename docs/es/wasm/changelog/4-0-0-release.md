---
title: Versiones Release del CCK 4.0.0
description: Historial de las versiones Release del CCK 4.0.0 con WASM, de Release-WASM.28 a Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Entre las versiones `Release-WASM.N` del CCK 4.0.0, el cambio más importante llegó en Release-WASM.32, con la reescritura del serializador.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Fue la primera versión que se publicó como `CCK_4.0.0_Release-WASM.28.unitypackage`, sin el prefijo `Preview.N`. En el anuncio no se indicaron la rama ni el ID de compilación.

**Anuncio del equipo.** Para facilitar el diagnóstico, todas las excepciones se encapsulan ahora en una `ScriptException` cuyo `ToString` aporta más detalles. La salida indica la ruta del archivo fuente, el número de línea, la línea de código que provocó la excepción y el detalle de cada llamada de la traza de pila.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificado]** La comparación de `CCK_4.0.0_Preview.27-WASM.27.unitypackage` con `CCK_4.0.0_Release-WASM.28.unitypackage` muestra un único cambio relevante en el código fuente del CCK, en `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

El CCK se limita a fijar la nueva versión del módulo del entorno de ejecución. El módulo WASM se descarga automáticamente en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` y contiene el código que encapsula las excepciones. Por eso, la implementación de `ScriptException` no figura en el código fuente del paquete del CCK.

Las demás diferencias entre los hashes de contenido corresponden a la regeneración de las clases de enlace y afectan a unos 194 archivos `*Links`, además de `RegisterLinks.TMPro`. Su contenido coincide línea por línea con el de WASM.27, ya que solo cambiaron los metadatos. Sin altas ni bajas de archivos, el total se mantiene en 1135 entradas en ambas versiones.

**[no publicado]** El paquete pasó de llamarse `CCK_4.0.0_Preview.27-WASM.27.unitypackage` a `CCK_4.0.0_Release-WASM.28.unitypackage`. Aunque el equipo no mencionó el cambio en el anuncio, es la primera versión del archivo histórico cuyo nombre prescinde del prefijo `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata publicó esta versión el 2026-05-12 sin indicar en el anuncio la rama ni el ID de compilación.

**Anuncio del equipo.** Se corrigió el fallo que se producía al manejar excepciones en proyectos con mucho código.

La corrección da continuidad al trabajo con `ScriptException` de WASM.28, cuyo nuevo mecanismo para encapsular excepciones fallaba al procesar módulos WASM grandes.

**[verificado]** La comparación de `CCK_4.0.0_Release-WASM.28.unitypackage` con `CCK_4.0.0_Release-WASM.29.unitypackage` solo muestra cambios en `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Esta vez se regeneraron **cero** archivos `*Links`. Los enlaces de la API coinciden byte por byte con los de WASM.28, como muestra el hash de `AnimatorLinks`, que sigue siendo el mismo. Sin archivos añadidos ni retirados, ambas versiones suman 1135 entradas. La corrección está íntegramente en la versión `0.0.67` del módulo del entorno de ejecución, que es la que fija el CCK.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata publicó esta versión el 2026-05-12, unas tres horas después de WASM.29. El anuncio no indicaba la rama ni el ID de compilación.

**Anuncio del equipo.** Se resolvieron varios fallos que afectaban al funcionamiento de los tipos matemáticos de Unity.

La corrección afecta a los tipos de `Unity.Mathematics` (`float3`, `quaternion`, etc.) incorporados al módulo en Preview.16-WASM.19, para los que había dejado de funcionar correctamente la conversión y transferencia de datos entre el módulo y el anfitrión.

**[verificado]** Al comparar `CCK_4.0.0_Release-WASM.29.unitypackage` con `CCK_4.0.0_Release-WASM.30.unitypackage`, se repite el patrón del paso de .28 a .29, ya que el único cambio está en `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

El total se mantiene en 1135 entradas, sin clases de enlace regeneradas ni archivos añadidos o eliminados. La corrección se encuentra en la versión `0.0.68` del módulo del entorno de ejecución.

**[observado]** WASM.28, .29 y .30 se limitan a actualizar el módulo del entorno de ejecución (de `0.0.66` a `0.0.67` y luego a `0.0.68`). En el código fuente del paquete del CCK solo cambia la línea que fija esa versión, por lo que el catálogo de [enlaces de la API](/wasm/api/bindings-surface/) correspondiente a WASM.28 también describe .29 y .30. WASM.31, que se describe a continuación, es la primera versión desde .28 que modifica los enlaces disponibles.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid publicó esta versión en la rama `feature_wasm` con el ID de compilación **23402374**.

**Anuncio del equipo.** Se añadieron enlaces para los tipos `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` y `UnityEngine.WheelCollider`, así como para el atributo `UnityEngine.RequireComponent`. La reconexión de eventos de Unity se modificó para admitir los casos en que la propiedad pertenece al propio `Behaviour` de destino. En la práctica, esto solo afectaba a los eventos que apuntaban a `enabled`. Ahora, varios eventos sin soporte quedan sin efecto para evitar una reconexión incorrecta.

**[verificado]** La comparación de `CCK_4.0.0_Release-WASM.30.unitypackage` con `CCK_4.0.0_Release-WASM.31.unitypackage` revela **tres archivos nuevos**.

| Archivo | Notas |
| --- | --- |
| `JointSpringLinks` | La clase se genera automáticamente y se registra mediante `JointSpringLink.BindFunctions` en `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Archivo escrito a mano que incluye el enlace de `WheelFrictionCurve`, por lo que no hay un archivo aparte para `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Archivo escrito a mano para la estructura que devuelve `WheelCollider.GetGroundHit`. Se incluyó en la versión aunque el equipo no lo mencionó en el anuncio. |

Los tres archivos añaden **cuatro** tipos enlazados (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` y `WheelHit`), con lo que el catálogo de [enlaces de la API](/wasm/api/bindings-surface/) pasa de 285 a 289 tipos.

**Cambios en el código fuente aparte de la regeneración.** Se modificó `WasmBuildProcessor` para corregir la reconexión de eventos y se actualizaron `BindingManager`, `TypeMap` y `WasmAccessManager` para registrar los tipos nuevos y el atributo `RequireComponent`, así como para controlar el acceso. También cambiaron `RegisterLinks.UnityEngine` y `RegisterLinks.CVR`. El CCK incorpora el componente `ABI.CCK.Components.CVRWheelController`, que reside en `Assembly-CSharp.dll` y usa `WheelFrictionCurve`.

Al incorporar tipos nuevos, cambian los ID de tipo y el generador vuelve a emitir las clases de enlace. En esta versión se regeneraron 126 archivos `*Links` y el total pasó de 1135 a 1138 entradas sin retirar ningún archivo. La versión fijada del módulo del entorno de ejecución pasó de `0.0.68` a **`0.0.71`**, tras saltarse las versiones internas `0.0.69` y `0.0.70`.

**[observado]** Los enlaces de `WheelCollider` y `WheelHit` usan adaptadores **escritos a mano** (`*LinksManual`), al igual que los de `Debug`, `GameObject`, `GraphicsBuffer` y `Object`. El generador de código fuente no puede crear esos enlaces automáticamente. Por ejemplo, WheelCollider tiene métodos con sobrecargas o parámetros `out`, como `GetGroundHit(out WheelHit)`. Como `RequireComponent` es un atributo y no un tipo al que se pueda llamar, queda fuera del catálogo de tipos enlazados, aunque el proceso de compilación ya lo reconoce al validar los componentes requeridos.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

El anuncio no indicaba el `Build ID`. Como no se conservó su redacción exacta, esta sección se reconstruyó comparando el paquete con el de WASM.31.

**Cambios observados en la comparación de paquetes.** La comparación de `CCK_4.0.0_Release-WASM.31.unitypackage` con `CCK_4.0.0_Release-WASM.32.unitypackage` arroja la siguiente lista completa.

**Actualización de la versión base del CCK de `4.0.0` a `4.0.1`.** El cambio se declara en `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

El método `GetUnityPackageName(bool isWasm = false)` sustituye a la propiedad estática `CCK_UNITYPACKAGE_NAME`. Añade el sufijo `_WASM` si la llamada procede de las herramientas de WASM y el sufijo `.<PreviewNumber>` si la versión es de tipo `Preview`. Por tanto, la **próxima versión preliminar** podría publicarse como `CCK_WASM_4.0.1_Preview.1.unitypackage`, en lugar de seguir el esquema histórico `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Las versiones `Release` actuales conservan el nombre `CCK_4.0.0_Release-WASM.<n>.unitypackage` porque, cuando se cumple `ReleaseType == Release`, el método omite el número de versión preliminar.

**Reescritura de `WasmSerializer`.** Para ajustarse a las reglas de Unity al comparar con null, el serializador pasa a procesar los campos de tipo objeto de la siguiente manera.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

En este fragmento se usa `return`, que WASM.33 sustituye por `continue`. La implementación anterior convertía el valor directamente a `UnityEngine.Object` y hacía la comparación `obj == null`, con lo que el valor especial que representa un objeto destruido cuya referencia sigue existiendo se serializaba sin aviso.

**Reestructuración de `WasmSerializedObject`** (unas 40 líneas de diferencias). Las referencias quedan encapsuladas, tal como muestra el cambio del procesador de compilación a continuación.

**Reasignación de referencias en `WasmBuildProcessor`.** Las entradas del arreglo `serializedObject.references[i]` pasan a estar encapsuladas y exponen una propiedad `.Value`. El siguiente fragmento muestra cómo se reasignan.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

La conversión pasa al tipo más general `object`. Una vez identificado el `WasmBehaviour b`, se lee su ID de instancia y se reasigna la referencia mediante `.Value`. El entorno de ejecución que carga el objeto serializado debe pasar también por `.Value` para leer el campo.

**Corrección de la etiqueta de menú de `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

La etiqueta incorrecta procedía de una copia de la de `CVRLeg` en una versión anterior.

**Actualización de `WasmSourceGenerator.dll`.** Al tratarse de un binario, no puede compararse línea por línea. Es probable que la actualización adapte el generador al nuevo encapsulado con `.Value` y a los cambios del serializador.

La regeneración cambió los hashes de `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` y `CCK_CVRParameterStreamEditorEntries`, aunque su código coincide línea por línea.

La versión fijada del módulo del entorno de ejecución subió un solo incremento, de `0.0.71` a **`0.0.72`**. Se regeneraron 127 archivos `*Links`, y el total se mantuvo en 1138 entradas porque no se añadió ni se eliminó ningún archivo.

**[observado]** Los enlaces de la API son los mismos que en WASM.31, ya que no se añadieron ni se eliminaron archivos `*Links`. El catálogo de [enlaces de la API](/wasm/api/bindings-surface/) correspondiente a WASM.31, con 289 tipos, sigue describiendo esta versión.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Esta versión introduce una corrección urgente de WASM.32. El anuncio no indicaba el `Build ID` y no se conserva su redacción exacta.

**Cambios observados en la comparación línea por línea de los dos archivos**

**Corrección de `WasmSerializer` al sustituir `return` por `continue`.** En WASM.32, los bucles que serializaban los elementos de arreglos y listas ejecutaban `return` al encontrar un valor nulo.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Con `return`, el primer elemento nulo de una lista interrumpía *toda* la serialización, por lo que los elementos posteriores quedaban sin guardar y sin aviso. Si un arreglo de los datos guardados contenía un valor nulo, los datos se cortaban en ese punto. Con `continue` solo se omite ese elemento. **Es el cambio más visible entre .32 y .33**, pues este fallo explica la aparente pérdida de entradas en los datos guardados tras actualizar a .32.

**Serialización previa y reutilización en `WasmBuildProcessor`.** Antes se llamaba al serializador en cada destino.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Ahora cada destino consulta los datos ya serializados.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Los datos de cada comportamiento se serializan una sola vez y se reutilizan, lo que elimina trabajo redundante y evita que distintos destinos reciban datos incoherentes si el estado del serializador no es determinista.

**[verificado]** La versión fijada del módulo del entorno de ejecución **se mantiene en `0.0.72`**, ya que `WasmBuildUtility` sigue intacto. Los cambios de WASM.33 se limitan al editor del CCK, de modo que no hace falta una nueva versión del entorno de ejecución para aplicar las correcciones.

**[observado]** El catálogo de enlaces de la API sigue siendo válido, ya que los enlaces disponibles coinciden con los de WASM.31 y .32.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata publicó esta versión el 2026-06-13 sin indicar el ID de compilación.

**Anuncio del equipo.** La serialización de `UnityEngine.AnimationCurve` queda por fin corregida. El cambio es incompatible y obliga a volver a compilar todo el contenido con WASM.

La corrección modifica dos archivos.

**[verificado]** **Serialización correcta de referencias a `AnimationCurve` y `Gradient`.** `WasmSerializedObject.ReferenceEntry` incorpora ranuras `[SerializeField]` específicas para `AnimationCurve` y `Gradient`, además de dos valores nuevos de `ReferenceKind`. Hasta entonces, esos valores se asignaban a la ranura `[SerializeReference]` para objetos administrados, que Unity no guarda para estos tipos. El comentario del código los describe como «otros casos límite de Unity». La corrección resuelve el problema de los campos de curvas o degradados de `WasmBehaviour` que aparecían vacíos durante la ejecución.

La versión del módulo del entorno de ejecución que fija el CCK subió de `0.0.72` a **`0.0.73`**.
