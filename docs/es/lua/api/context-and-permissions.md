---
title: "Contexto y permisos"
description: "BaseScriptedWrapper comprueba cuatro ejes de acceso en Lua (entorno, objeto, propietario y alcance) en cada lectura o escritura de una propiedad y en cada llamada a un método."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Antes de acceder al objeto que expone, cada método generado de una clase envolvente de Lua llama a `CheckIfCanAccess{Property,Method,Constructor}`. En cada uno de los cuatro ejes, estas comprobaciones aplican un AND bit a bit entre la máscara que exige la llamada y el valor correspondiente del `CVRLuaContext` activo. El entorno indica si la máquina virtual se ejecuta en el cliente o en el servidor, y el contexto de objeto indica si el script forma parte de un avatar, un prop, un mundo o la lista de eventos permitidos. El contexto de propietario determina si el usuario local lleva el avatar o generó el prop, mientras que el alcance identifica si el objeto pertenece al contenido del script, a contenido externo o al propio motor. Si el resultado es cero en algún eje, la clase envolvente lanza una excepción `ScriptRuntimeException` cuyo mensaje identifica el eje que bloqueó el acceso.

## Ejes de acceso [#the-four-axes]

Los cuatro ejes se representan mediante enumeraciones `[Flags]`, lo que permite admitir varios valores en una misma comprobación.

### Entorno de ejecución de la máquina virtual [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Una segunda enumeración contiene los indicadores de entorno y define a qué puede suscribirse el script, con independencia del entorno en el que se esté ejecutando.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

En la versión actual del juego, todas las políticas `CVRLuaContextPolicy` tienen `allowOnClient: true, allowOnServer: false`, de modo que los scripts solo se ejecutan en el cliente. El eje de entorno permite incorporar en el futuro código Lua exclusivo del servidor sin volver a distribuir las clases envolventes.

### Tipo de contenido que aloja el script [#object-what-kind-of-content-hosts-the-script]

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

El contexto de objeto se fija una sola vez, cuando `LuaScriptFactory.ForLuaBehaviour` examina la raíz de contenido para crear `CVRLuaContext`.

| Contenido raíz | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Escena del mundo | `WORLD` |

El motor solo activa `EVENT_WHITELIST` al ejecutar código por una vía reservada para eventos. Los métodos habituales de las clases envolventes excluyen ese valor mediante la máscara `ALL_BUT_EVENTS`.

### Propietario del contenido [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Contenido | Contexto de propietario |
| --- | --- |
| Avatar | El valor es `LOCAL` únicamente cuando el jugador local lleva el avatar, tal como indica la variable global `IsWornByMe`. |
| Prop | El valor es `LOCAL` únicamente cuando el jugador local ha generado el prop, tal como indica `IsSpawnedByMe`. |
| Mundo | En la práctica siempre es `LOCAL`, porque para un script de mundo solo cuenta el jugador local. |

### Alcance del objeto de destino [#scope-what-object-is-the-call-touching]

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

El anfitrión asigna el alcance a la instancia de la clase envolvente cuando pasa un objeto a Lua. Las clases envolventes de Lua implementan `IScriptedWrapper`, que incluye `ScopeContext`.

| Alcance | Significado |
| --- | --- |
| `SELF` | El `GameObject` o `Component` expuesto es descendiente de la transformación raíz del script. Es el caso habitual. Las referencias a `gameObject` y `transform`, a los objetos accesibles mediante `BoundObjects` y a los que la clase envolvente crea para el script tienen inicialmente el alcance `SELF`. |
| `EXTERNAL_CONTENT` | La referencia apunta a un objeto fuera de la raíz del script. Puede ser el `Avatar` de un jugador remoto, otro prop devuelto por `SpawnableAPI.AllSpawnables` o una transformación externa que devuelve una función auxiliar de la API del mundo. |
| `INTERNAL` | Alcance reservado para las clases envolventes de uso interno del motor, a las que los scripts no deben acceder. |
| `NONE` | El objeto pertenece a un recurso de prefab en lugar de a una escena. Solo los scripts de mundo pueden vincular prefabs. |
| `NOT_AVAILABLE` | Valor especial para clases envolventes de API de instancia única (`PlayerAPI`, `InstancesAPI` y otras) que carecen de un alcance propio. Con `NOT_AVAILABLE`, el código que se muestra a continuación omite la comprobación de alcance. |

## Comprobación de acceso con `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Cada clase envolvente generada recurre a uno de los tres métodos auxiliares de su clase base.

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

Los métodos `CheckIfCanAccessProperty` y `CheckIfCanAccessConstructor` siguen el mismo esquema. El de acceso a propiedades incorpora el indicador `isSet` para distinguir en el mensaje de error entre una lectura (`get`) y una escritura (`set`).

Si `ScopeContext` tiene el valor `NOT_AVAILABLE`, se omite la comprobación de alcance. Así, las API de instancia única, como `PlayerAPI` o `InstancesAPI`, admiten llamadas desde cualquier alcance.

## Contexto y política de acceso [#context--policy]

El estado de cada máquina virtual se guarda en `CVRLuaContext`.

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

El valor de `Policy` se obtiene de `CVRLuaContextPolicy.AVATAR`, `...PROP` o `...WORLD`, según el contexto de objeto.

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

En la versión actual, las tres políticas son idénticas y solo permiten ejecutar scripts en el cliente. La correspondencia entre los valores de la enumeración y las políticas se define en `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

La selección daría error con `EVENT_WHITELIST`, ya que solo los tres tipos de contenido tienen una política asignada.

## Ejemplos de control de acceso [#worked-examples]

Los tres ejemplos corresponden a la clase envolvente de `Camera` que usa el juego (`_LUAINSTANCE_ScriptedCamera`).

### Lectura de la propiedad `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

La lectura se admite en cualquier máquina virtual, con cualquier propietario y para cualquier tipo de contenido, salvo durante un callback de la lista de eventos permitidos. Como el alcance predeterminado es `ANY`, el script puede leer `allowHDR` incluso en una cámara de contenido externo que localice al recorrer la jerarquía de la escena.

### Escritura de la propiedad `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Los tres primeros ejes conservan sus valores, mientras que el alcance debe ser `SELF`. El script puede leer el indicador de HDR de cualquier cámara, aunque solo puede modificarlo si la cámara está dentro de su propia raíz de contenido.

El patrón de lecturas desde cualquier alcance y escrituras limitadas a `SELF` se aplica en todo el módulo `UnityEngine`.

### Acceso a una referencia de RenderTexture con `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Algunas lecturas también están sujetas a una comprobación de alcance. Como `activeTexture` devuelve una referencia que permite acceder a la textura, la clase envolvente restringe la lectura a `SELF`. La nueva instancia de `_LUAINSTANCE_ScriptedRenderTexture` hereda el alcance de `Context`.

## Límites de acceso según el contexto del script [#how-a-script-is-narrowed-in-each-context]

| Contenido que aloja el script | `objContext` | `ownerContext` habitual | Notas |
| --- | --- | --- | --- |
| Avatar que lleva el jugador local | `AVATAR` | `LOCAL` | `IsWornByMe == true`. El objeto `PlayerAPI.LocalPlayer` representa al jugador local. Las clases envolventes de visemas y AAS solo permiten escrituras con alcance `SELF`. |
| Avatar de un jugador remoto | `AVATAR` | `OTHER` | `IsWornByMe == false`. Las llamadas a la API que modifican el estado del jugador local (`SetFlight` y otras similares) fallan en la comprobación de propietario. |
| Prop generado por el jugador local | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. El script puede modificar las transformaciones y los materiales del propio prop (alcance `SELF`), pero no puede mover un prop de otro jugador. |
| Prop generado por otro jugador | `PROP` | `OTHER` | Se admite la lectura, pero la comprobación de propietario impide modificar el estado del prop que se expone a los scripts. |
| Raíz de un mundo | `WORLD` | `LOCAL` | El valor siempre es `LOCAL` para el jugador local. De los cinco casos, es el que da acceso a más operaciones. |

El anfitrión asigna estos valores a `CVRLuaContext` al crear la máquina virtual, que los conserva durante toda su vida útil. Un cambio de avatar reinicia por completo la máquina virtual.

## ¿Por qué se deniega el acceso? [#failure-mode]

La clase envolvente de C# lanza `ScriptRuntimeException`, una excepción de MoonSharp que Lua recibe como error de ejecución. Como los scripts de CVR carecen de las funciones de manejo de errores (`pcall`, `xpcall`, `error`), el script no puede capturar la excepción. Para evitarla, se comprueba primero el contexto con `IsWornByMe`, `IsSpawnedByMe` o `RunningIn*`. El registro recoge el error y la traza de pila del script.

El mensaje identifica el eje que bloqueó el acceso, como se ve en estos ejemplos.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Justo antes de lanzar la excepción, se ejecuta `Debug.Log(Context)`, por lo que los valores de los cuatro ejes también quedan en el registro del jugador.

## Reglas generales de acceso [#rules-of-thumb]

Estos patrones abarcan alrededor del 95 % de los enlaces de la API, aunque algunas clases envolventes imponen restricciones adicionales.

| Tipo de llamada | Valores habituales de entorno × objeto × propietario × alcance |
| --- | --- |
| Lectura de una propiedad de Unity (por ejemplo, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` permite leer datos de cualquier parte de la escena. |
| Escritura de una propiedad de Unity (por ejemplo, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` permite modificar únicamente el contenido del que forma parte el script. |
| Método de instancia que modifica el estado (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Funciones auxiliares estáticas (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, ya que una llamada estática carece de un `this` cuyo alcance pueda comprobarse. |
| Constructores exclusivos de mundos (por ejemplo, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` limita las llamadas a scripts de mundo. |
| API de instancia única (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Como el alcance es `NOT_AVAILABLE`, se omite por completo esa comprobación. La mayoría de los miembros solo están disponibles en `CLIENT`. |

Al igual que en el entorno aislado de WASM, las lecturas se permiten en toda la escena y las escrituras están restringidas. Por ejemplo, un script puede lanzar un rayo contra el mundo desde un avatar, consultar la posición de un jugador remoto o enumerar los props, pero no puede modificar contenido externo.

Si una llamada a una clase envolvente falla con `ScriptRuntimeException`, el eje que figura en el mensaje permite identificar la causa y la solución.

| Eje en el mensaje | Causa y solución |
| --- | --- |
| `environment context` | El entorno en el que se ejecuta el script (`CLIENT` o `SERVER`) no admite la llamada. Esta restricción solo sería relevante si se publicara un entorno de ejecución para servidores. |
| `object context` | La API solo está disponible para mundos, avatares o props, según el caso. La lógica debe pasar a un script del tipo de contenido que admite la llamada. |
| `owner context` | El jugador local no es el propietario del contenido. La llamada debe quedar condicionada a una comprobación de propiedad, por ejemplo, `if IsWornByMe then ...` o `if IsSpawnedByMe then ...`. |
| `scope context` | El objeto al que se intenta acceder está fuera de la raíz de contenido del script. Se puede vincular la referencia dentro de esa raíz mediante `BoundObjects`, una transformación hija o el editor del CCK, o recurrir a una API de solo lectura. |

## Código fuente [#source]

Las clases del juego `CVRLuaContext`, `CVRLuaContextPolicy` y `CVRLuaContextTypeExtensions` definen el modelo junto con las enumeraciones `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` y `CVRLuaScopeContext`. La clase `BaseScriptedWrapper` ejecuta las comprobaciones mediante `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod` y `CheckIfCanAccessProperty`.

## Temas relacionados [#related]

El [catálogo de enlaces de la API](./bindings) reúne por módulo todos los tipos expuestos a Lua, y la guía de [seguridad para creadores](../security) recoge pautas generales para escribir scripts. El entorno de ejecución de WASM usa el mismo modelo con tres ejes, sin distinguir entre entornos. La página de [permisos](/wasm/permissions) describe esa variante.
