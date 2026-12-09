---
title: Referencia de la API
description: API disponibles para los scripts WASM de CVR, nombres de las importaciones y diferencias entre los enlaces de mundos, props y avatares.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Un script de C# puede llamar a miembros de tipos de Unity y de un conjunto reducido de tipos de CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Cada llamada se convierte al compilar en una importación de WASM que el juego resuelve con el enlazador de mundos o, si se trata de un script de prop o de avatar, con el enlazador de props. El enlazador de mundos incluye todos los enlaces del de props y añade la creación de objetos, el acceso al estado global del renderizado y la física, las operaciones de cómputo, `Input` y las API World, WorldSettings, WorldPermissions y FileStorage.

Esta referencia corresponde al CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) con la compilación public-scripting del 8 de diciembre de 2026 (ID 27217775), que corresponde a la versión estable 2026.4.0 con soporte para scripts.

## Páginas de esta sección [#pages-in-this-section]

| Página | Contenido |
| --- | --- |
| [Enlaces de la API](bindings-surface.mdx) | Catálogo completo de tipos de Unity enlazados, ordenados por espacio de nombres, con su disponibilidad en mundos y props |
| [Funciones del anfitrión de CVR](cvr-bindings.md) | Catálogo completo de importaciones del módulo `CVR`, agrupadas por API, con las comprobaciones de acceso de cada una |
| [LocalPlayer.CharacterController](character-controller.md) | Movimiento, gravedad, saltos y teletransporte del jugador local |
| [API de UnityEngine](unity-surface.md) | Guía práctica de los tipos de Unity de uso más habitual |
| [API no expuesta](not-exposed.md) | API que quedan fuera del entorno aislado y alternativas disponibles |
| [Atributos disponibles](available-attributes.md) | Atributos que reconocen las herramientas de compilación de WASM |
| [BufferReader y BufferWriter](buffer-reader-writer.md) | Funciones auxiliares para empaquetar mensajes de red y bloques de datos de archivos en formato binario |
| [Entrada de CVR](cvr-input.md) | Lectura y sustitución de las entradas del jugador local mediante `CVR.CVRInput` |
| [Cámaras de CVR](cvr-camera.md) | Implementaciones vacías de `CVR.CVRCamera` y estado de la API en esta versión del juego |
| [Ajustes del mundo](world-settings.md) | Control de la visibilidad local de props y jugadores mediante `CVR.WorldSettings` |

## Recorrido de una llamada hasta el juego [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

El script se compila con los adaptadores del módulo WASM del CCK, que traducen las llamadas a miembros de Unity o CVR en importaciones de WASM. Una de ellas es la del módulo `UnityEngine` con el nombre `Transform_set_position_1`. En el juego, un delegado del anfitrión registrado en el enlazador de mundos o de props resuelve la importación y ejecuta `WasmAccessManager.CheckAccess` para comprobar el propietario, el alcance requerido y el alcance del destino antes de llamar al miembro correspondiente de Unity o CVR.

Los adaptadores que utiliza el script vienen en el módulo WASM que el CCK descarga al compilar. Para el anfitrión se genera una clase `WasmScripting.Bindings.<Namespace>.<Type>Links` por cada tipo, como `WasmScripting.Bindings.UnityEngine.TransformLinks`, en `Assembly-CSharp.dll`, y tanto el CCK como el juego incluyen una copia. Algunos enlaces de Unity se escriben a mano en `WasmScripting.Bindings.Manual`, mientras que las API de CVR se definen en clases de enlace como `WasmScripting.PlayerBindings`.

## Nombres de las importaciones [#import-naming]

Cada importación pertenece a un módulo de WASM que toma su nombre del espacio de nombres de C# del tipo enlazado. Los módulos son `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` y, en el caso de las API de CVR, `CVR`. La tabla recoge las variantes de un mismo patrón de nombres según el tipo de miembro.

| Patrón | Ejemplo | Significado |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Método (`<n>` identifica la sobrecarga) |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Método de lectura de una propiedad |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Método de escritura de una propiedad |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

En los tipos anidados, el nombre del tipo que los contiene va seguido de un guion bajo (`ParticleSystem_MainModule`). Los adaptadores generan los nombres automáticamente, así que solo se ven al consultar los registros de compilación, los mensajes de fallo de WASM o los [datos de los enlaces de la API](bindings-surface.mdx).

## Enlazadores de mundos y de props [#world-linker-versus-prop-linker]

Durante el inicio, `WasmManager` crea dos objetos `Linker` que comparten un único `Engine`. `BindingManager.BindWorld` registra los enlaces de mundos y `BindingManager.BindProp` registra los de props. Al cargarse el contenido, `WasmScriptingBridge` instancia el módulo del mundo con `WasmManager.WorldLinker` y los módulos de avatares y props con `WasmManager.PropLinker`.

| Grupo de enlaces | Scripts de mundo | Scripts de prop | Scripts de avatar |
| --- | --- | --- | --- |
| Enlaces de Unity generados automáticamente (la mayoría de los tipos) | Sí | Sí, si se supera la comprobación de acceso | Excepción (véase la nota sobre avatares) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, los constructores de `RenderParams` y todas las llamadas a `Graphics` salvo la sobrecarga de doce argumentos de `DrawMeshInstanced` | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| Miembros exclusivos de mundos dentro de tipos compartidos (constructores de objetos, métodos que modifican el estado global y renderizado directo) | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| `Object.Instantiate`, `GameObject.AddComponent` (enlaces manuales) | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| Importaciones de compatibilidad con Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` y otras, descritas en [Importaciones de compatibilidad](unity-surface.md#compatibility-imports)) | Sí | Sí, si se supera la comprobación de acceso | Excepción |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (enlaces manuales sin comprobación de acceso) | Sí | Sí | Sí |
| `Object.Destroy`, `GameObject.GetComponent*` (enlaces manuales) | Sí | Sí, si se supera la comprobación de acceso | Excepción |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Sí | Sí | Sí (véase la nota sobre avatares) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Sí (todos los miembros de `World` lanzan `NotImplementedException`) | No (implementaciones vacías) | No (implementaciones vacías) |

Dentro de los tipos compartidos, solo los scripts de mundo tienen acceso a los miembros de Unity que crean objetos o modifican el estado global. Entre ellos figuran `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (todas las sobrecargas salvo una), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, todos los métodos de escritura de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, los métodos que modifican los ajustes de sombras de `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` y los métodos de los búferes de comandos. El catálogo de [enlaces de la API](bindings-surface.mdx) los agrupa por tipo.

Un módulo de prop o avatar se carga aunque importe una función exclusiva de mundos. Antes de instanciarlo, `WasmVM.FillNonLinkedWithEmptyStubs` asigna una implementación vacía a cada importación sin resolver, de modo que la llamada no hace nada ni lanza una excepción y su resultado es `0`, `false`, una estructura con todos sus campos a cero o una cadena vacía. Si el resultado esperado es un objeto, la llamada devuelve el identificador `0`, que el módulo convierte en una referencia no nula porque solo `-1` representa una referencia nula. Por eso, una comprobación de nulidad no detecta que la llamada no ha devuelto el objeto solicitado.

En esta versión del juego, `CVRScriptContext` solo reconoce los componentes `CVRSpawnable` y `CVRWorld` como raíces de props y mundos, respectivamente. Por eso, para la raíz de un avatar, tanto el contexto del objeto como el de propietario se resuelven como `None`. Para que `CheckAccess` autorice la llamada, la máscara de propietario y el contexto de propietario del script deben tener algún bit en común, algo que nunca ocurre con `None`. En consecuencia, cualquier enlace que compruebe el acceso lanza `WasmAccessDeniedException` en un script de avatar, incluso si la comprobación admite cualquier destino. Esto afecta a todos los miembros de Unity salvo `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` y `Object.ToString`, así como a todos los métodos de modificación de CVR. Siguen funcionando los miembros que no comprueban el acceso, entre ellos los métodos de lectura de `Player`, `Avatar`, `AvatarPoint`, `Prop` y `Portal`, los de `LocalPlayer.CharacterController`, `Networking.SendMessage` y las demás llamadas a `Networking`, y `WasmUtils.GetOwnerContext`. La [referencia de tipos](types/) identifica los aproximadamente 137 miembros enlazados que sí funcionan en avatares. El código que prescinde de llamadas al anfitrión, como las operaciones aritméticas con `Vector3`, `Quaternion` y `Mathf`, se ejecuta íntegramente en el módulo y funciona en cualquier tipo de contenido.

## Comprobaciones de acceso [#access-checks]

`CheckAccess` recibe la máscara de propietario y la máscara de alcance exigidas, además del alcance del objeto de destino. La comprobación carece de un criterio separado para el contexto del objeto, porque este ya se tiene en cuenta al elegir el enlazador.

| Criterio | Valores | Asignación |
| --- | --- | --- |
| Propietario | `Self`, `Other`, `Any` | Para un prop, `Self` en el cliente de quien lo generó y `Other` en los demás clientes. Para un mundo, `Any`, y para un avatar, `None` |
| Alcance | `Self`, `ExternalContent`, `GameInternal`, `Any` | Se determina para cada referencia y vale `Self` si el objeto pertenece al contenido del script, `ExternalContent` si queda fuera y `None` si es un recurso de tipo prefab |

En Unity, los métodos de lectura suelen exigir el alcance `Self | ExternalContent` y los de escritura, `Self`, por lo que un script puede leer datos de otro contenido, pero solo puede modificar los del contenido al que pertenece. Como los miembros estáticos y los miembros de tipos de valor suelen carecer de objeto de destino, en esos casos se evalúa únicamente el contexto de propietario. La comprobación autoriza las llamadas de todos los scripts de mundo y de prop, pero sigue provocando una excepción en los de avatar. Las páginas de tipos marcan estos casos con «cualquier destino». La página [Permisos](../permissions.md) detalla estas comprobaciones.

## Interpretación de las tablas [#reading-the-tables]

| Columna | Significado |
| --- | --- |
| Importación | Nombre de la importación en el módulo `CVR`, sin el prefijo del módulo. |
| Propietario / Alcance | Máscaras que recibe `CheckAccess`. El valor `none` indica que el enlace no llama a `CheckAccess`. |

Las firmas se expresan con tipos de WASM. `i32` representa un valor de 32 bits y se usa también para los punteros a la memoria del módulo y las longitudes. `i64` representa un valor de 64 bits y se usa para los identificadores de objetos. `f32` / `f64` representan valores de coma flotante.

## Identificadores de objetos y memoria [#handles-and-memory]

Los objetos del anfitrión se representan en el módulo mediante identificadores de 64 bits. Los 32 bits menos significativos de cada identificador contienen el índice de una ranura y los 32 más significativos contienen la versión de esa ranura. La tabla que relaciona los identificadores con los objetos está en `WasmAccessManager`.

Cada identificador es un valor opaco que no funciona como puntero, por lo que no debe usarse en operaciones aritméticas ni guardarse de forma persistente. Al liberarse una ranura, cambia su versión y cualquier uso del identificador anterior provoca una excepción `WasmInvalidHandleException` («Handle ... is stale»). El identificador nulo es `-1`.

Cuando el resultado tiene una longitud variable, como ocurre con las cadenas y los arreglos, el anfitrión llama a `scripting_alloc(size)`, que el módulo exporta, escribe el resultado en el búfer devuelto y pasa al módulo un puntero y la longitud. El anfitrión utiliza `scripting_raise_exception` para lanzar sus excepciones dentro del módulo, de modo que se pueden capturar en C# con `try`/`catch`.

## Código fuente [#source]

| Tipo | Miembros relevantes |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Asignación de enlazadores por tipo de contenido. |
| `CVRScriptContext` | Resolución de los contextos del objeto y del propietario. |
| `WasmAccessManager` | Referencias, resolución del alcance y `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` y `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importaciones de compatibilidad con Unity 2022 registradas en ambos enlazadores. |

## Documentación relacionada [#related]

La documentación general de WASM se amplía en [Arquitectura](../architecture.md), [Permisos](../permissions.md) y [Límites](../limits.md).
