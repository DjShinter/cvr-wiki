---
title: API de UnityEngine
description: Comportamiento de la API de Unity en los scripts de WASM de ChilloutVR, tipos y miembros exclusivos de los mundos, límites de seguridad para texturas, shaders, física y audio, ajustes que se restablecen al descargar el mundo y nombres de Unity 2022 que se usan en el código.
tags: [wasm, api, unity]
sourceHash: "11708eeb6cd0"
---

Los scripts usan la API habitual de Unity: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` y `UnityEngine.EventSystems`. La mayor parte de la API se comporta igual que en Unity. En esta página se describen las diferencias en cuanto a los objetos que puede modificar un script, las funciones exclusivas de los mundos, los límites que impone el juego a ciertas llamadas y los nombres de versiones anteriores de Unity que se deben usar en el código. Los [enlaces de la API](bindings-surface.mdx) recogen todos los miembros enlazados y cada tipo tiene una página en la [referencia de tipos](/wasm/api/types/).

## Lectura y modificación de objetos [#reading-and-changing-objects]

Los miembros de lectura (métodos de lectura de propiedades y métodos que solo devuelven un resultado) admiten tanto contenido propio como contenido ajeno de la escena. Los miembros que modifican algo (métodos de escritura de propiedades y métodos como `SetActive`, `AddForce` o `Play`) requieren contenido propio. La misma condición se aplica a los objetos que se pasan como argumentos, de modo que en `renderer.sharedMaterial = material` tanto el renderizador como el material deben pertenecer al contenido propio. Los miembros estáticos como `Physics.Raycast`, `Time.time` o `Camera.main` no tienen objeto de destino y funcionan en todos los scripts de mundo y de prop. La [referencia de la API](index.md#your-own-content) explica qué se considera contenido propio.

Los recursos a los que hacen referencia los campos del script (materiales, mallas, texturas y clips de audio) se consideran contenido propio. Un recurso obtenido de otro objeto pertenece al mismo contenido que ese objeto. Por ejemplo, un material obtenido del renderizador de otro prop es contenido ajeno, por lo que se pueden leer sus propiedades, pero no modificarlas ni asignar el material a los renderizadores del contenido propio.

Cuando se rechaza una llamada, se lanza una excepción con un mensaje como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` En la versión actual del juego, todos los miembros con comprobación de acceso lanzan excepciones en los scripts de avatar, incluso en las lecturas. Solo funcionan `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` y `Object.GetHashCode`.

### Objetos devueltos por lanzamientos de rayos y consultas de solapamiento [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` y las demás consultas pueden devolver colisionadores de jugadores, avatares, otros props y del propio juego. Se pueden leer los miembros `transform`, `gameObject`, `parent` o `position` de uno de estos colisionadores independientemente del contenido al que pertenezca. Una llamada lanza una excepción si intenta modificar el colisionador (es contenido ajeno) o si el objeto se ha destruido desde que se hizo la consulta. Antes de modificar un objeto detectado, conviene comprobar `WasmUtils.GetScopeContext(hit.collider)`. La [guía de scripts para props](../prop-scripting.md) incluye un ejemplo completo de lanzamiento de rayos.

## Tipos exclusivos de los mundos [#world-only-types]

Todos los miembros de estos tipos funcionan únicamente en scripts de mundo. En props y avatares se pueden compilar, pero no tienen efecto.

| Tipo | Función |
| --- | --- |
| `Input` | Lectura del teclado, el ratón y los botones (véase [Entrada](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Búferes de GPU y despacho de operaciones de cómputo, incluidos `GraphicsBuffer.SetData` y `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` y `BuildGenericAvatar` |
| `Graphics` | Dibujo directo y `Blit`. Hay una sobrecarga compartida, la de doce argumentos de `DrawMeshInstanced` que termina en `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. En un prop, la malla, el material, el bloque de propiedades, la cámara y el volumen de sondas deben pertenecer al contenido propio o ser `null` |
| `RenderParams` | Todos los constructores y propiedades salvo `lightProbeProxyVolume`, que también se puede usar en props |

## Miembros exclusivos de los mundos [#world-only-members]

Los siguientes miembros de tipos compartidos funcionan únicamente en scripts de mundo. Permiten crear objetos, modificar el estado compartido por toda la instancia o renderizar directamente. En props y avatares se pueden compilar, pero no tienen efecto.

| Grupo | Miembros |
| --- | --- |
| Creación de objetos | `Object.Instantiate` (todas las sobrecargas) y `GameObject.AddComponent` |
| Creación de objetos | Constructores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas las sobrecargas salvo `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Creación de objetos | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` y `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Estado compartido | Todos los métodos de escritura de propiedades de `RenderSettings` (niebla, iluminación ambiental, skybox, sol, reflejos) |
| Estado compartido | `Shader.SetGlobal*` |
| Estado compartido | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Estado compartido | `Time.timeScale`, `Random.InitState` |
| Estado compartido | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Estado compartido | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` y el método de escritura de `avoidancePredictionTime` |
| Estado compartido | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Estado compartido | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Renderizado directo | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, y `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Renderizado directo | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Renderizado directo | `Texture2D.ReadPixels` |
| Ajustes de audio | Métodos de escritura de `AudioSource.priority` y `AudioSource.spatialize` |

En los props se pueden seguir leyendo estas propiedades, por ejemplo, `RenderSettings.fogColor`, `Time.timeScale` o `AudioSource.priority`. Solo la escritura está reservada a los mundos. Dos miembros que conservan los nombres de Unity 2022 funcionan en props pese a pertenecer a un grupo exclusivo de los mundos: `new PhysicMaterial(...)` y el constructor de ocho argumentos de `Texture2D`. Los constructores de valores como `new MaterialPropertyBlock()`, `new Gradient()` o `new Keyframe(...)` también funcionan en props.

`AudioSource.SetSpatializerFloat` no tiene efecto en ningún tipo de contenido y devuelve `false` (véase [API no expuesta](not-exposed.md#in-the-module-but-not-callable)).

## Límites y reglas de seguridad [#limits-and-safety-rules]

El juego comprueba o restringe los valores de algunas llamadas. Si quedan fuera de los límites, la llamada lanza una excepción con el mensaje indicado (el juego la registra como `InvalidOperationException`) o los ajusta al límite correspondiente sin emitir un aviso.

| Área | Regla | Efecto al superar los límites |
| --- | --- | --- |
| Tamaño de las texturas | Ancho, alto y profundidad entre 1 y 16384, con un máximo de 1 GiB por textura o textura de renderizado (incluida la cadena de mipmaps) | Lanza `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` o, en el caso de una textura de renderizado, `RenderTexture size is too large: ...` |
| Texturas sin inicializar | Se rechaza `createUninitialized: true` | Lanza `Uninitialized texture creation is not allowed ...` |
| Propiedades globales de shaders | `Shader.SetGlobal*` solo admite un ID obtenido mediante `Shader.PropertyToID` para un nombre que empiece por `_CCK`, `_AudioTexture` o `_Udon`. Solo existen las sobrecargas que reciben un ID | Lanza `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravedad | `Physics.gravity` y `Physics2D.gravity` deben ser valores finitos de magnitud igual o inferior a 1000 | Lanza `Physics.gravity magnitude is capped at 1000.` o `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` y `Physics2D.gravity must be a finite number.` para `Physics2D.gravity`) |
| Sombras | `QualitySettings.shadowDistance` se restringe al intervalo de 0 a 10000 y los puntos de división de las cascadas al de 0 a 1 | Se ajusta al límite |
| Capas y áreas | Las capas de `Physics2D.SetLayerCollisionMask` y las áreas de `NavMesh.SetAreaCost` van de 0 a 31 | Lanza `Layer index must be 0..31.` o `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` se restringe al intervalo de 0 a 60. `NavMesh.RemoveSettings` solo elimina los ajustes de agentes creados por los scripts del propio mundo | Se ajusta al límite o lanza `Only agent settings created by this world's scripts can be removed.` |
| Luces | `Light.cullingMask` excluye las capas 13, 14 y 15, reservadas por el juego | Se ponen a cero esos bits |
| Clips de audio | `AudioClip.Create` requiere de 1 a 8 canales, una frecuencia de 1000 a 192000 Hz y como máximo 48 000 000 de muestras entre todos los canales | Lanza `AudioClip.Create: invalid length/channels/frequency.` o `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` reproduce el clip con audio completamente 3D y un volumen restringido al intervalo de 0 a 1 a través de la salida de efectos de sonido del mundo. El juego configura la prioridad y la espacialización del audio igual que las del propio audio del mundo o de los props, según el tipo de script que lo reproduzca. Un `AudioSource` que un script de mundo añade con `AddComponent` también usa la salida de efectos de sonido del mundo.

Este script de mundo controla una propiedad global de shader que cualquier material del mundo puede leer como `_CCKPulse`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Restablecimiento de ajustes al descargar el mundo [#what-resets-when-the-world-unloads]

Cuando el jugador sale del mundo, el juego restablece el estado compartido para que no afecte al mundo siguiente. `Time.timeScale` vuelve a 1, la gravedad a `(0, -9.81, 0)` en 3D y 2D, todas las máscaras de colisión de capas 2D vuelven a incluir todas las capas y la distancia de sombras vuelve a 50 con cuatro cascadas y los puntos de división predeterminados. Se borran las propiedades globales de shaders que hayan escrito los scripts, se liberan las texturas de renderizado temporales que aún no se hayan liberado y se eliminan los datos, enlaces y ajustes de agentes que los scripts hayan añadido a NavMesh. También se restablecen los ajustes de movimiento del jugador local (véase [LocalPlayer.CharacterController](character-controller.md)). Dentro del propio mundo los ajustes no se restablecen automáticamente, por lo que corresponde al script restablecerlos al finalizar la secuencia que los necesitaba.

## Entrada [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` y los demás miembros) funciona únicamente en scripts de mundo. En la versión actual del juego nada anula estas lecturas, por lo que una tecla que el jugador pulse mientras usa un menú también llega al script. Si esto supone un problema, el script debe ignorar las teclas mientras su propia interfaz no esté en uso. `Input` no ofrece información útil sobre los mandos de VR y no está disponible en props ni avatares, por lo que suele ser preferible usar la [entrada de CVR](cvr-input.md).

## Nombres de Unity 2022 [#unity-2022-names]

El módulo WASM del CCK se creó a partir de Unity 2022, mientras que el juego usa Unity 6, donde varios miembros han cambiado de nombre. El script debe usar los nombres de Unity 2022 y el juego los remite a los miembros de Unity 6. Funcionan en mundos y props con las reglas habituales de contenido propio, y en avatares lanzan una excepción como todos los miembros con comprobación de acceso.

| Nombre en el código | Miembro al que corresponde en el juego |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, y los mismos miembros en `Rigidbody2D`, `AreaEffector2D` y `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, sus constructores y todas sus propiedades | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (de solo lectura) | `Physics2D.bounceThreshold` |

También funcionan con los nombres de 2022 los siguientes miembros: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` y `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` y `GetPhysicsShapePointCount`, `Physics.BakeMesh`, los métodos de lectura de `Physics` y `Physics2D` para `autoSyncTransforms`, las consultas de `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` y `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` y `valid`, `NavMeshLink.costModifier` (un `int` en el script), el constructor de `GlobalKeyword`, `Create`, `name` y `ToString` y los métodos de palabras clave de `CommandBuffer` que reciben un valor de ese tipo, los miembros de `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` y `TMP_CharacterInfo` como `TMP_Text.enableWordWrapping` y `enableKerning`, y las sobrecargas `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` y `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situación | Resultado |
| --- | --- |
| Uso de un nombre de Unity 6 como `linearVelocity`, `linearDamping`, `textWrappingMode` o `PhysicsMaterial` | La compilación falla porque el módulo no dispone de ese miembro |
| Llamada a `Object.GetInstanceID`, a los métodos de lectura de `TMP_Asset` para `hashCode`, `instanceID` y `materialHashCode`, a `TMP_FontAsset.version` o a `TMP_SpriteAsset.version` sobre contenido ajeno | Lanza una excepción porque estas lecturas requieren contenido propio. Para comparar objetos se puede usar `==` o recurrir a `GetHashCode()` |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | Se ejecutan, pero no borran nada |

## Temas relacionados [#related]

Los [enlaces de la API](bindings-surface.mdx) recogen todos los tipos y miembros enlazados, la [API no expuesta](not-exposed.md) describe los que faltan y la [API de CVR](cvr-bindings.md) documenta los tipos de ChilloutVR.
