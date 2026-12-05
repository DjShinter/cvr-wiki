---
title: Versiones de lanzamiento de CCK 4.0.0
description: Versiones del CCK con WASM, desde 4.0.0 Release-WASM.28 hasta Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Estas son las versiones `Release-WASM.N` de CCK 4.0.0. El cambio más importante de esta serie llegó en Release-WASM.32, que rehízo el serializador.

## 4.0.0-Release-WASM.28

Primera versión publicada como `CCK_4.0.0_Release-WASM.28.unitypackage` (sin el prefijo `Preview.N`). El anuncio omitió la rama y el ID de compilación.

**Anuncio del equipo.** Ahora es más fácil interpretar las excepciones. Cada excepción se encapsula en una `ScriptException` con un `ToString` más informativo. La salida incluye la ruta del archivo fuente, el número de línea, la línea que causó el error y el detalle de cada llamada en la traza de pila.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificado]** Al comparar `CCK_4.0.0_Preview.27-WASM.27.unitypackage` con `CCK_4.0.0_Release-WASM.28.unitypackage`, el único cambio relevante en el código fuente del CCK aparece en `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

El CCK solo fija la nueva versión del módulo del entorno de ejecución. El código que encapsula las excepciones viene en el módulo WASM que se descarga automáticamente en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. La implementación de `ScriptException` queda fuera del código fuente del paquete del CCK.

El resto de las diferencias en los hashes de contenido (unos 194 archivos `*Links` y `RegisterLinks.TMPro`) se debe a que se volvieron a generar las clases de enlace. El contenido es idéntico línea por línea al de WASM.27 y solo cambiaron los metadatos de los archivos. Ambas versiones tienen los mismos 1135 archivos.

**[sin anunciar]** El nombre del paquete pasó de `CCK_4.0.0_Preview.27-WASM.27.unitypackage` a `CCK_4.0.0_Release-WASM.28.unitypackage`. El equipo omitió ese detalle en el anuncio. Es la primera versión del archivo histórico que prescinde del prefijo `Preview.N`.

## 4.0.0-Release-WASM.29

Publicada el 2026-05-12 por Exterrata. El anuncio omitió la rama y el ID de compilación.

**Anuncio del equipo.** Se corrigió el manejo de excepciones en proyectos con mucho código.

El cambio completa el trabajo de WASM.28 en `ScriptException`. El nuevo mecanismo que encapsulaba las excepciones fallaba con módulos grandes.

**[verificado]** Al comparar `CCK_4.0.0_Release-WASM.28.unitypackage` con `CCK_4.0.0_Release-WASM.29.unitypackage`, el único archivo que cambia es `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Esta vez se volvieron a generar **cero** archivos `*Links`. Los enlaces de la API son idénticos byte por byte a los de WASM.28. Por ejemplo, se conserva el hash de `AnimatorLinks`. Se añadieron 0 archivos y se quitaron 0. Ambas versiones tienen 1135 entradas. La corrección está íntegramente en el módulo del entorno de ejecución `0.0.67`, que es la versión que fija el CCK.

## 4.0.0-Release-WASM.30

Publicada el 2026-05-12 por Exterrata (unas 3 horas después de WASM.29). El anuncio omitió la rama y el ID de compilación.

**Anuncio del equipo.** Se corrigieron varios fallos en los tipos matemáticos de Unity.

El cambio afecta a los tipos de `Unity.Mathematics` (`float3`, `quaternion`, etc.) que se añadieron al módulo en Preview.16-WASM.19. Había una regresión en la conversión de datos entre el módulo y el anfitrión.

**[verificado]** Al comparar `CCK_4.0.0_Release-WASM.29.unitypackage` con `CCK_4.0.0_Release-WASM.30.unitypackage`, se ve el mismo patrón que al pasar de .28 a .29. Solo cambia `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Se volvieron a generar 0 clases de enlace, se añadieron 0 archivos y se quitaron 0. El total sigue en 1135 entradas. La corrección está en el módulo del entorno de ejecución `0.0.68`.

**[observado]** WASM.28, .29 y .30 solo actualizan la versión del módulo del entorno de ejecución (`0.0.66` → `0.0.67` → `0.0.68`). En el código fuente del paquete del CCK, el único cambio funcional entre las tres versiones es la línea que fija la versión. Por eso, el catálogo de [Enlaces de la API](/wasm/api/bindings-surface/) de WASM.28 también sirve para .29 y .30. WASM.31, que se detalla a continuación, es la primera versión desde .28 que cambia los enlaces disponibles.

## 4.0.0-Release-WASM.31

Rama `feature_wasm`, ID de compilación **23402374**. Publicada por NotAKid.

**Anuncio del equipo.** Se añadieron enlaces para los tipos `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` y `UnityEngine.WheelCollider`, y para el atributo `UnityEngine.RequireComponent`. Se modificó la reconexión de eventos de Unity para manejar correctamente los casos en que la propiedad de destino pertenece al propio `Behaviour` de destino. En la práctica, el cambio afectaba a los eventos dirigidos a `enabled`. Ahora, varios eventos que carecen de soporte se dejan tal como estaban para evitar que queden mal conectados.

**[verificado]** Al comparar `CCK_4.0.0_Release-WASM.30.unitypackage` con `CCK_4.0.0_Release-WASM.31.unitypackage`, aparecen **3 archivos nuevos**.

| Archivo | Notas |
| --- | --- |
| `JointSpringLinks` | Se genera automáticamente y se registra mediante `JointSpringLink.BindFunctions` en `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Escrito a mano. Contiene también el enlace de `WheelFrictionCurve`, así que no hay un archivo separado para `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Escrito a mano para la estructura que devuelve `WheelCollider.GetGroundHit`. Se incluyó en la versión, aunque el equipo omitió mencionarlo en el anuncio. |

La API gana **4** tipos enlazados (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). El catálogo de [Enlaces de la API](/wasm/api/bindings-surface/) pasa de 285 a 289 tipos.

**Cambios relevantes en el código fuente**, aparte de los archivos regenerados. Se modificó `WasmBuildProcessor` para reconectar eventos y se actualizaron `BindingManager`, `TypeMap` y `WasmAccessManager` para registrar los tipos nuevos y el atributo `RequireComponent` y controlar su acceso. También cambiaron `RegisterLinks.UnityEngine` y `RegisterLinks.CVR`. El CCK incorpora el componente `ABI.CCK.Components.CVRWheelController` en `Assembly-CSharp.dll`, que usa `WheelFrictionCurve`.

Se volvieron a generar 126 archivos `*Links`. Al insertar tipos nuevos, cambian los ID de tipo y se vuelven a generar las clases de enlace. Se quitaron 0 archivos y las entradas pasaron de 1135 a 1138. La versión fijada del módulo del entorno de ejecución pasó de `0.0.68` a **`0.0.71`** (se omitieron las versiones internas `0.0.69` y `0.0.70`).

**[observado]** `WheelCollider` y `WheelHit` se enlazan mediante adaptadores **escritos a mano** (`*LinksManual`), igual que `Debug`, `GameObject`, `GraphicsBuffer` y `Object`. El generador de código no puede enlazarlos automáticamente. WheelCollider tiene métodos con sobrecargas o parámetros `out`, como `GetGroundHit(out WheelHit)`. `RequireComponent` es un atributo. Queda fuera de la lista de tipos enlazados que puedes usar en llamadas, pero la compilación ya lo reconoce al validar los componentes requeridos.

## 4.0.0-Release-WASM.32

El anuncio omitió el `Build ID`. Esta sección se reconstruyó a partir de la comparación del paquete con WASM.31, ya que no se conservó el texto exacto del anuncio.

**Cambios observados** al comparar `CCK_4.0.0_Release-WASM.31.unitypackage` con `CCK_4.0.0_Release-WASM.32.unitypackage`.

**La versión base del CCK pasa de `4.0.0` a `4.0.1`.** El cambio está en `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

El método `GetUnityPackageName(bool isWasm = false)` sustituye a la propiedad estática `CCK_UNITYPACKAGE_NAME`. Añade el sufijo `_WASM` cuando lo invocan las herramientas de WASM y el sufijo `.<PreviewNumber>` en las versiones de tipo `Preview`. Así, la **próxima versión preliminar** podría publicarse como `CCK_WASM_4.0.1_Preview.1.unitypackage`, con un esquema distinto del histórico `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Las versiones `Release` actuales conservan el nombre `CCK_4.0.0_Release-WASM.<n>.unitypackage` porque la condición `ReleaseType == Release` lleva a la rama que omite el número de versión preliminar.

**Se rehízo `WasmSerializer`** para respetar las reglas de Unity al comparar valores con null. Los campos de tipo objeto ahora se procesan así.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Fíjate en el `return`. WASM.33 lo cambia a `continue`.) La implementación anterior convertía directamente a `UnityEngine.Object` y usaba `obj == null`. Eso permitía que se serializara sin aviso el valor especial que Unity usa para representar un objeto destruido cuya referencia sigue existiendo.

**Se reorganizó `WasmSerializedObject`** (unas 40 líneas de diferencias). Las referencias ahora se encapsulan, como se ve en el siguiente cambio del procesador de compilación.

**Reasignación de referencias en `WasmBuildProcessor`.** El arreglo `serializedObject.references[i]` ahora devuelve entradas encapsuladas con una propiedad `.Value`. Así se reasignan las referencias.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

La conversión pasa al tipo más general `object`, el ID de instancia se lee del `WasmBehaviour b` identificado y la asignación se hace mediante `.Value`. El entorno de ejecución que carga el objeto serializado también tiene que pasar por `.Value` para leer el campo.

**Corrección de la etiqueta de menú de `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Se corrigió un error al copiar la etiqueta de `CVRLeg` en una versión anterior.

Se actualizó el binario **`WasmSourceGenerator.dll`**. Como no se puede comparar línea por línea, es probable que la actualización corresponda al nuevo encapsulado con `.Value` y a los cambios del serializador.

Estos archivos conservan el mismo código línea por línea. Sus hashes cambiaron al volver a generarlos. Los archivos afectados son `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` y `CCK_CVRParameterStreamEditorEntries`.

La versión fijada del módulo del entorno de ejecución pasó de `0.0.71` a **`0.0.72`**, un solo incremento esta vez. Se volvieron a generar 127 archivos `*Links`. Se añadieron 0 archivos y se quitaron 0. El total sigue en 1138 entradas.

**[observado]** Se conservan los mismos enlaces de la API que en WASM.31 y la misma lista de archivos `*Links`. El catálogo de [Enlaces de la API](/wasm/api/bindings-surface/) sigue siendo válido para WASM.31 (289 tipos).

## 4.0.0-Release-WASM.33

Corrección urgente para WASM.32. El anuncio omitió el `Build ID` y no se conservó su texto exacto.

**Cambios observados** en la comparación línea por línea de dos archivos.

**Corrección en `WasmSerializer`. Se cambió `return` por `continue`.** En WASM.32, los bucles que serializaban los elementos de arreglos y listas usaban `return` al encontrar un valor nulo.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Con `return`, el primer elemento nulo de una lista interrumpía **toda** la serialización. Los elementos siguientes quedaban sin guardar y no se emitía ningún aviso. Si guardabas un arreglo con un valor nulo, los datos se cortaban en ese punto. `continue` omite solo ese elemento. **Es el cambio más visible para los usuarios** entre .32 y .33. Este fallo explica por qué algunos datos guardados parecían perder entradas después de actualizar a .32.

**`WasmBuildProcessor` serializa cada comportamiento una vez y reutiliza el resultado.** Antes se llamaba al serializador en cada destino.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Ahora se consultan los datos ya serializados.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Cada comportamiento se serializa una sola vez y se reutilizan sus datos. Así se evita repetir trabajo y se garantiza que los destinos reciban los mismos datos aunque el estado del serializador pueda variar.

**[verificado]** La versión fijada del módulo del entorno de ejecución **sigue en `0.0.72`**. `WasmBuildUtility` se mantiene igual. WASM.33 solo corrige el editor del CCK. Puedes usar las correcciones con la misma versión del entorno de ejecución.

**[observado]** Se conservan los mismos enlaces de la API que en WASM.31 y .32. El catálogo de enlaces de la API sigue vigente.

## 4.0.0-Release-WASM.34

Publicada por Exterrata el 2026-06-13. El anuncio omitió el ID de compilación.

**Anuncio del equipo.** Esta vez sí se corrigió la serialización de `UnityEngine.AnimationCurve`. Es un cambio incompatible. Si tienes contenido WASM, vuelve a compilarlo.

Cambiaron dos archivos.

**[verificado]** **Las referencias a `AnimationCurve` y `Gradient` se serializan correctamente.** `WasmSerializedObject.ReferenceEntry` incorpora ranuras `[SerializeField]` específicas para `AnimationCurve` y `Gradient`, y dos valores nuevos de `ReferenceKind`. Antes, esos valores iban a la ranura `[SerializeReference]` de objetos administrados, que Unity no guarda para estos tipos (el comentario del código los describe como «aún más casos especiales de Unity»). Si los campos de curvas o degradados de tu `WasmBehaviour` aparecían vacíos durante la ejecución, esto lo corrige.

La versión fijada del módulo del entorno de ejecución pasó de `0.0.72` a **`0.0.73`**.
