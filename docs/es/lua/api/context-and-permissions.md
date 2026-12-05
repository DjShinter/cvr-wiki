---
title: "Contexto y permisos"
description: "BaseScriptedWrapper comprueba cuatro ejes de acceso (entorno, objeto, propietario y alcance) cada vez que un script lee o escribe una propiedad o llama a un método."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Cada método generado de una clase envolvente de Lua ejecuta `CheckIfCanAccess{Property,Method,Constructor}` antes de acceder al objeto que expone. Estas comprobaciones aplican un AND bit a bit entre la máscara que exige la llamada y el `CVRLuaContext` activo en cuatro ejes. El entorno indica si la máquina virtual se ejecuta en el cliente o en el servidor. El objeto indica si el script forma parte de un avatar, de un objeto generable, de un mundo o de la lista de eventos permitidos. El propietario indica si el usuario local lleva el avatar o generó el objeto. El alcance indica si el objeto expuesto pertenece al contenido del script, a contenido externo o al propio motor. Si el resultado es cero en algún eje, la clase envolvente lanza una excepción `ScriptRuntimeException` e indica en el mensaje cuál de los cuatro ejes impidió el acceso.

## Los cuatro ejes

Los cuatro son enumeraciones `[Flags]`, así que cada comprobación puede admitir varios valores a la vez.

### Entorno de ejecución de la máquina virtual

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Junto a ella hay otra enumeración de indicadores de entorno que controla a qué puede suscribirse el script, con independencia de dónde se esté ejecutando en ese momento.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

En la versión actual del juego, todas las políticas `CVRLuaContextPolicy` tienen `allowOnClient: true, allowOnServer: false`, por lo que los scripts solo se ejecutan en el cliente. El eje de entorno permite incorporar más adelante lógica de Lua que se ejecute solo en el servidor sin tener que volver a distribuir las clases envolventes.

### Tipo de objeto que aloja el script

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

El contexto de objeto se fija una sola vez, cuando `LuaScriptFactory.ForLuaBehaviour` examina la raíz del contenido al crear el `CVRLuaContext`.

| Contenido raíz | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Escena del mundo | `WORLD` |

El motor solo activa `EVENT_WHITELIST` al ejecutar una ruta reservada para eventos. Los métodos habituales de las clases envolventes usan la máscara `ALL_BUT_EVENTS`, que excluye ese valor.

### Propietario del contenido

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Contenido | Valor del propietario |
| --- | --- |
| Avatar | `LOCAL` solo si el jugador local lleva el avatar. Coincide con la variable global `IsWornByMe`. |
| Objeto generable | `LOCAL` solo si lo generó el jugador local. Coincide con `IsSpawnedByMe`. |
| Mundo | En la práctica siempre es `LOCAL`, porque el único jugador que cuenta para los scripts de mundo es el local. |

### Alcance del objeto al que accede la llamada

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

El entorno de ejecución asigna un alcance a la clase envolvente al pasar un objeto a Lua. Las clases envolventes de Lua implementan `IScriptedWrapper`, que contiene `ScopeContext`.

| Alcance | Significado |
| --- | --- |
| `SELF` | El `GameObject` o `Component` expuesto es descendiente de la transformación raíz del script. Es el caso habitual. Tanto `gameObject` y `transform` como todo lo que obtienes mediante `BoundObjects` o lo que la clase envolvente crea para el script tienen inicialmente el alcance `SELF`. |
| `EXTERNAL_CONTENT` | La referencia expuesta viene de fuera de la raíz del script. Puede ser el `Avatar` de un jugador remoto, otro objeto generable que encontraste mediante `SpawnableAPI.AllSpawnables` o una transformación ajena que devuelve una función auxiliar de la API del mundo. |
| `INTERNAL` | Reservado para clases envolventes de uso interno del motor. Los scripts no deben acceder a ellas. |
| `NONE` | El objeto forma parte de un recurso de prefab en lugar de una escena. Solo puedes vincular prefabs en scripts de mundo. |
| `NOT_AVAILABLE` | Valor especial para clases envolventes de API que tienen una sola instancia (`PlayerAPI`, `InstancesAPI` y otras) y a las que no se les puede asignar un alcance propio. Si la clase envolvente tiene `NOT_AVAILABLE`, se omite la comprobación de alcance, como muestra el código de abajo. |

## La comprobación `CheckIfCanAccess`

Cada clase envolvente generada llama a uno de estos tres métodos auxiliares de su clase base.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

Los otros dos métodos, `CheckIfCanAccessProperty` y `CheckIfCanAccessConstructor`, funcionan del mismo modo. El de propiedades añade el indicador `isSet` para que el mensaje de error indique si el acceso era de lectura (`get`) o de escritura (`set`).

La comprobación de alcance se omite si `ScopeContext` es `NOT_AVAILABLE`. Por eso puedes llamar a API de instancia única como `PlayerAPI` o `InstancesAPI` desde cualquier alcance.

## Contexto y política de acceso

`CVRLuaContext` guarda el estado de cada máquina virtual.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

Para obtener `Policy` se consulta `CVRLuaContextPolicy.AVATAR`, `...PROP` o `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

En la versión actual, las tres políticas son iguales y solo permiten la ejecución en el cliente. `CVRLuaContextTypeExtensions` asigna una política a cada valor de la enumeración.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

El contexto `EVENT_WHITELIST` provocaría un error al seleccionar la política, ya que solo los tres tipos de contenido tienen una política asignada.

## Ejemplos de comprobaciones

Todos estos ejemplos proceden de la clase envolvente de `Camera` en el juego (`_LUAINSTANCE_ScriptedCamera`).

### Lectura de la propiedad `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

La lectura se permite en cualquier máquina virtual, con cualquier tipo de contenido (salvo durante una llamada de la lista de eventos permitidos) y para cualquier propietario. El alcance predeterminado es `ANY`, así que puedes leer `allowHDR` incluso en una cámara de contenido externo que acabas de encontrar en la jerarquía de la escena.

### Escritura de la propiedad `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Los primeros tres ejes conservan sus valores y el alcance pasa a exigir `SELF`. Puedes leer el indicador de HDR de cualquier cámara. Para modificarlo, la cámara debe estar dentro de la raíz de tu propio contenido.

Este patrón, con lecturas desde cualquier alcance y escrituras restringidas a `SELF`, se repite en todo el módulo `UnityEngine`.

### Lectura de una referencia a RenderTexture mediante `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Algunas lecturas también tienen restricciones de alcance. Leer `activeTexture` devuelve una referencia activa, por lo que la clase envolvente restringe el acceso a `SELF`. La instancia nueva de `_LUAINSTANCE_ScriptedRenderTexture` hereda su alcance de `Context`.

## Límites del script según el contexto

| Dónde está el script | `objContext` | `ownerContext` habitual | Notas |
| --- | --- | --- | --- |
| El avatar que llevas | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` se refiere a ti. Las clases envolventes de visemas y AAS limitan las escrituras a `SELF`. |
| El avatar de un jugador remoto | `AVATAR` | `OTHER` | `IsWornByMe == false`. Las llamadas que modifican el estado de tu propio jugador mediante su API (`SetFlight` y otras similares) fallan en la comprobación de propietario. |
| Un objeto que generaste tú | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Puedes cambiar las transformaciones y los materiales del propio objeto (alcance `SELF`). Los objetos generados por otros jugadores quedan fuera de ese alcance. |
| Un objeto que generó otra persona | `PROP` | `OTHER` | Se permiten las lecturas. Si intentas modificar el estado que el objeto expone a los scripts, la comprobación de propietario impide la escritura. |
| La raíz de un mundo | `WORLD` | `LOCAL` | Siempre es `LOCAL` para el jugador local. Es el contexto con mayor acceso de los cinco. |

El entorno de ejecución establece estos valores en `CVRLuaContext` al crear la máquina virtual y los conserva mientras esta exista. Al cambiar de avatar, la máquina virtual se reinicia por completo.

## Qué pasa si se deniega el acceso

`ScriptRuntimeException` es una excepción de MoonSharp que la clase envolvente de C# lanza y Lua recibe como error de ejecución. Los scripts de CVR no disponen de las funciones de manejo de errores (`pcall`, `xpcall`, `error`), así que no puedes capturarla. Comprueba primero el contexto con `IsWornByMe`, `IsSpawnedByMe` o `RunningIn*`. El error queda en el registro junto con la traza de pila del script.

El mensaje indica qué eje impidió el acceso.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Justo antes de lanzar la excepción se ejecuta `Debug.Log(Context)`, así que los valores de los cuatro ejes también quedan en el registro del jugador.

## Reglas generales de acceso

Estos patrones cubren alrededor del 95 % de los enlaces de la API, aunque algunas clases envolventes aplican reglas más estrictas.

| Tipo de llamada | Entorno × objeto × propietario × alcance habituales |
| --- | --- |
| Lectura de una propiedad de Unity (por ejemplo, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` permite leer cualquier valor de la escena. |
| Escritura de una propiedad de Unity (por ejemplo, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` solo permite modificar tu propio contenido. |
| Método de instancia que modifica el estado (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Funciones auxiliares estáticas (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Al ser estáticas, carecen de un `this` cuyo alcance se pueda comprobar. |
| Constructores exclusivos de mundo (por ejemplo, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` solo permite la llamada desde un script de mundo. |
| API de instancia única (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | El alcance es `NOT_AVAILABLE`, así que la comprobación de alcance se omite por completo. La mayoría de sus miembros son exclusivos de `CLIENT`. |

El principio es el mismo que en el entorno aislado de WASM. Puedes leer datos de toda la escena, como lanzar un rayo contra el mundo desde un avatar, consultar la posición de un jugador remoto o enumerar los objetos generables. La escritura queda restringida a tu propio contenido.

Si una llamada a una clase envolvente falla con `ScriptRuntimeException`, busca el eje en el mensaje y consúltalo en esta tabla.

| Eje en el mensaje | Significado y solución |
| --- | --- |
| `environment context` | El entorno actual (`CLIENT` o `SERVER`) no permite la llamada. Esto solo sería relevante si se publicara un entorno de ejecución para servidores. |
| `object context` | La API es exclusiva de mundos, de avatares o de objetos generables. Mueve la lógica a un script que pertenezca al tipo de contenido adecuado. |
| `owner context` | El contenido pertenece a otro jugador. Antes de hacer la llamada, comprueba quién es el propietario con una condición como `if IsWornByMe then ...` o `if IsSpawnedByMe then ...`. |
| `scope context` | Intentaste acceder a algo fuera de la raíz de tu contenido. Lleva la referencia dentro de esa raíz (mediante `BoundObjects`, una transformación hija o el editor del CCK) o usa una API de solo lectura. |

## Código fuente

El modelo se define en `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` y las enumeraciones `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` y `CVRLuaScopeContext` del juego. Las comprobaciones se implementan en `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Páginas relacionadas

El [catálogo de enlaces de la API](./bindings) reúne todos los tipos expuestos a Lua por módulo. En [Seguridad](../security) encontrarás pautas generales para escribir scripts. El entorno de ejecución de WASM usa una variante de este modelo con tres ejes, sin distinción de entorno. Puedes consultarla en [Permisos](/wasm/permissions).
