---
title: Permisos del mundo
description: "Permisos opcionales de scripts de mundo: ID reales de usuario, almacenamiento de archivos y archivos del jugador, qué ve y cómo gestionar la respuesta."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Un script de mundo puede solicitar al jugador varios permisos adicionales para acceder a los ID reales de usuario de los jugadores, almacenar archivos con una cuota y leer los archivos que el jugador haya colocado en la carpeta de almacenamiento del mundo. La solicitud se realiza mediante `WorldPermissions.Request`, el jugador decide en una página del Quick Menu y el script recibe la respuesta en `OnWorldPermissionsChanged`. Solo los scripts de mundo pueden solicitar permisos. El mundo debe seguir funcionando si el jugador los deniega.

## Funciones que habilita cada permiso [#what-each-permission-unlocks]

Los permisos son campos de la clase `WasmScripting.WorldPermissions`. Los valores predeterminados son los que contiene una instancia de `new WorldPermissions()` antes de modificar sus campos.

| Campo | Tipo | Valor predeterminado | Qué habilita | Sin el permiso |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` devuelve el ID real de usuario de cada jugador. | `GetUserId()` devuelve `00000000-0000-0000-0000-000000000000` para todos los jugadores. `GetUsername()` funciona en ambos casos. |
| `FileStorageApiAllowed` | `bool` | `false` | La API de [almacenamiento de archivos](file-storage.md). | Todas las llamadas a `FileStorage`, salvo `GetTotalCapacity()`, lanzan una excepción con un mensaje que comienza por `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Lectura de los archivos que el jugador ha copiado en la carpeta de almacenamiento del mundo. En la versión actual del juego, también permite que `WriteFile` cree un archivo que todavía no existe. | Leer o eliminar un archivo cuyo nombre no corresponde a ningún archivo guardado lanza `ArgumentNullException`, al igual que la primera escritura de un archivo nuevo. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Cuota en bytes para todos los datos que escribe el mundo. | Si el jugador nunca ha respondido a una solicitud de ese mundo, la cuota es de 0. |
| `HttpApiAllowed` | `bool` | `false` | Todavía no habilita ninguna función. La versión actual del juego carece de API HTTP para scripts y solo guarda la decisión. | |
| `HttpAllowedDomains` | `string[]` | `null` | Todavía no habilita ninguna función. Los dominios se muestran al jugador y se guardan junto con su decisión. Cada entrada debe empezar por `https://`. | |

La decisión sobre los ID de usuario también afecta a otros scripts. `Player.GetUserId()` responde según la decisión correspondiente al mundo actual, por lo que un prop del mismo cliente también obtiene los ID reales cuando el jugador concede este permiso al mundo.

## Solicitud de permisos [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Para solicitar los permisos, se configura una instancia de `WorldPermissions` con los que necesita el mundo y se pasa a `Request`. Los campos que no se modifican conservan sus valores predeterminados, por lo que una solicitud de almacenamiento de archivos también solicita una cuota de 4 MB.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` retorna de inmediato y no comunica la respuesta. Esta llega más tarde a través de `OnWorldPermissionsChanged`, o nunca llega si el jugador ignora el cuadro de solicitud. Las siguientes reglas determinan si se muestra algo al jugador.

| Regla | Efecto en el script |
| --- | --- |
| Un cuadro de solicitud como máximo por carga del mundo | La primera solicitud que abre el cuadro agota el límite de esa carga. Cualquier llamada posterior a `Request` durante la misma visita carece de efecto, aunque solicite algo distinto. Al volver a entrar en el mundo, comienza una nueva carga. |
| Sin cuadro de solicitud si no hay diferencias | Si la solicitud coincide exactamente con las decisiones que el jugador guardó para ese mundo (todos los indicadores, la cuota y la lista de dominios), no se abre nada. Cualquier diferencia abre el cuadro de solicitud, incluso si se solicitan menos permisos. |
| Decisiones guardadas por mundo | La respuesta se guarda para ese mundo y se vuelve a leer en cada visita posterior, incluso después de reiniciar el juego. |
| Solicitud desde `Start` o más tarde | El juego restablece el límite de una solicitud por carga y lee las decisiones guardadas solo cuando el mundo ha terminado de cargar. Una solicitud realizada en `Awake` o dentro de la llamada a `OnWorldPermissionsChanged` que recibe el mundo durante la carga puede descartarse si el mundo anterior ya mostró un cuadro de solicitud. |
| Solicitud de una cuota disponible en el deslizador | El deslizador del cuadro de solicitud solo admite valores fijos, y la respuesta del jugador guarda el valor disponible más cercano al solicitado. Si la cuota no coincide con uno de esos valores, la decisión guardada nunca coincide con la solicitud y se vuelve a preguntar al jugador en cada visita. |
| Dominios con el prefijo `https://` | Una entrada vacía o cualquier otro esquema hace que `Request` lance una excepción con el mensaje `only https protocol is allowed in http api`, sin mostrar nada. Como no se ha mostrado el cuadro, se puede corregir la lista y volver a solicitar los permisos en la misma visita. |

Los valores disponibles para la cuota son 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 y 768 KB, las mismas cantidades en MB y, por último, 1, 2, 3, 4, 6, 8, 12 y 16 GB, donde 1 KB equivale a 1024 bytes. Tanto el valor predeterminado de 4 MB como `64 * 1024` figuran entre ellos.

Como las respuestas parciales se guardan tal cual, si el jugador desactivó algún permiso, su respuesta difiere de la solicitud en la siguiente visita y se le vuelve a preguntar una vez por visita. Este suele ser el comportamiento deseado. Para solicitar permisos una sola vez, se puede omitir la solicitud si el jugador ya ha respondido.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Interfaz de solicitud para el jugador [#what-the-player-sees]

La solicitud abre el Quick Menu con un cuadro de diálogo titulado «World Requesting Permissions» que muestra el mensaje «This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?». Tiene dos botones, Review e Ignore.

Ignore cierra el menú. No se guarda nada ni se avisa al script, por lo que la ausencia de respuesta debe tratarse como una denegación durante esa visita. Review abre la página «Configure World Permissions», con el ID del mundo debajo del título y una explicación de que las opciones están preconfiguradas según los ajustes que recomienda el mundo.

| Control | Función |
| --- | --- |
| User Identity | Establece `AccessUserIdentity`. La ayuda emergente indica que también abarca el nombre de usuario, pero el permiso solo controla el acceso al ID de usuario. |
| File Storage | Establece `FileStorageApiAllowed`. |
| Read User Files | Establece `FileStorageReadRawFiles`. Aparece deshabilitado mientras File Storage está desactivado. |
| Open Storage Folder | Abre la carpeta `LocalStorage` del mundo en el Explorador de archivos (con Proton, en el propio explorador de archivos de Wine). |
| File Storage Limit | Deslizador con los valores de cuota disponibles, que muestra el valor en texto, como «4 MB». Aparece deshabilitado mientras File Storage está desactivado. |
| HTTPS Requests | Establece `HttpApiAllowed` y muestra debajo los dominios incluidos en la solicitud. |
| Apply | Guarda las decisiones para este mundo y las comunica al script. |

Cada opción parte del valor solicitado, pero el jugador puede cambiar cualquiera de ellas y subir o bajar el valor del deslizador antes de pulsar Apply. Por tanto, puede conceder todos los permisos, solo una parte (almacenamiento sin Read User Files o una cuota inferior a la solicitada) o ninguno. El script debe gestionar todos estos casos.

## Recepción de la respuesta en el script [#when-your-script-learns-the-answer]

Cualquiera de las dos variantes del evento se puede definir en cualquier `WasmBehaviour` del mundo.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

El evento se ejecuta una vez durante la carga del mundo con las decisiones que el jugador guardó para ese mundo (todo desactivado y una cuota de 0 si nunca respondió), y vuelve a ejecutarse cada vez que el jugador pulsa Apply para ese mundo, desde el cuadro de solicitud o posteriormente desde el menú. Lo reciben todos los comportamientos que lo definen, incluidos los de los objetos inactivos. `WorldPermissions.CurrentPermissions` se actualiza antes de que se ejecute el evento y, si se utiliza el parámetro, este contiene el mismo objeto. Hasta que llega la primera llamada, `CurrentPermissions` contiene los valores predeterminados de la clase que aparecen en la primera tabla.

Dentro del evento, la nueva decisión ya se aplica a `FileStorage`, por lo que se pueden cargar los datos guardados en ese mismo momento. `Player.GetUserId()` es la excepción. Cuando la llamada se debe a que el jugador ha pulsado Apply, `GetUserId()` sigue respondiendo según la decisión anterior hasta que el evento termina. Los ID de usuario deben consultarse un fotograma después, por ejemplo, mediante un indicador que se compruebe en `Update`.

Las excepciones deben capturarse dentro de este evento. La mayoría de los eventos capturan y registran las excepciones que salen del código, pero este evento no lo hace. La llamada se detiene en el script donde se produjo la excepción, los scripts que todavía no habían recibido el evento se quedan sin recibirlo (`WorldPermissions.CurrentPermissions` ya contiene la nueva decisión) y el registro muestra una `TrapException` sin la excepción original ni su mensaje. Los scripts siguen ejecutándose y reciben los eventos posteriores, pero si esto sucede después de que el jugador pulse Apply, `Player.GetUserId()` sigue respondiendo según la decisión anterior hasta que se vuelve a cargar el mundo.

## Modificación o revocación posterior de permisos [#changing-or-revoking-a-choice-later]

El jugador puede cambiar su respuesta en cualquier momento. Desde el menú principal, se abre la página de detalles del mundo y se pulsa Permissions. Se abre la misma página con las decisiones guardadas y Apply pasa a estar disponible cuando se modifica algo. Si es el mundo en el que se encuentra el jugador, el script recibe `OnWorldPermissionsChanged` de inmediato.

Esto incluye la revocación de permisos. Al desactivar File Storage, todas las llamadas a `FileStorage` vuelven a lanzar excepciones desde ese momento. El guardado debe detenerse dentro del evento, sin esperar a que falle la siguiente operación de guardado.

## Props y avatares [#props-and-avatars]

La API existe en props y avatares, pero no ofrece funciones útiles en ellos. `Request` compila y retorna sin mostrar un cuadro de solicitud ni lanzar una excepción. Un prop nunca recibe `OnWorldPermissionsChanged`, por lo que su propiedad `CurrentPermissions` conserva los valores predeterminados de la clase. Lo mismo sucede con las copias de un avatar que ven los demás jugadores. En el cliente de quien lleva el avatar, la versión actual del juego sí envía al avatar el evento `OnWorldPermissionsChanged` del mundo, por lo que `CurrentPermissions` refleja las decisiones del mundo. Aun así, el avatar no puede solicitar permisos ni utilizar `FileStorage`. Si se comparte código entre tipos de contenido, la parte relativa a los permisos se debe delimitar con `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Pruebas [#testing]

El juego guarda la respuesta en `WasmPermissions.json`, dentro de la carpeta del mundo, junto a la carpeta `LocalStorage` que utiliza el almacenamiento de archivos.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` dentro de la biblioteca de Steam donde está instalado el juego |

El ID del mundo es el que aparece debajo del título de la página de permisos. Una sesión de Build & Test no utiliza el ID del mundo publicado. El CCK asigna un ID propio a la compilación de prueba, de modo que las sesiones de prueba conservan sus propias decisiones y archivos.

1. Ejecutar Build & Test en el mundo y responder al cuadro de solicitud.
2. Salir del mundo, eliminar `WasmPermissions.json` (o toda la carpeta del mundo para borrar también los datos guardados) y volver a cargar el mundo. El archivo se lee al cargar el mundo, por lo que eliminarlo mientras el jugador permanece en el mundo no produce ningún cambio hasta la siguiente carga.
3. Repetir con cada respuesta posible: Apply con todo activado, Apply con File Storage activado y Read User Files desactivado, Apply con todo desactivado, una cuota inferior a la solicitada e Ignore.
4. En un mundo publicado, cambiar la respuesta desde la página de detalles del mundo mientras se está dentro de él y comprobar que el script aplica el cambio.

Conviene registrar los datos que llegan con el evento, por ejemplo, `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, ya que el juego no escribe nada en el registro sobre el cuadro de solicitud. La guía de [errores del compilador y depuración de scripts](errors-and-debugging.md#where-the-log-is) indica dónde encontrar el registro.

## Ejemplo completo [#complete-example]

Este script de mundo recuerda el volumen de la música entre visitas. Sin almacenamiento, sigue funcionando, pero el volumen se restablece en la siguiente visita y una etiqueta explica al jugador el motivo. Con almacenamiento, pero sin Read User Files, puede actualizar un archivo guardado que ya exista, aunque en la versión actual del juego no puede crear uno nuevo, y así se lo indica al jugador. Si el jugador elige un volumen antes de conceder el almacenamiento, el valor se conserva y se guarda cuando se concede el permiso. Si falla una escritura (porque la cuota es demasiado pequeña o se acaba de desactivar el almacenamiento), el fallo se registra sin interrumpir el funcionamiento del deslizador.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Para configurar el ejemplo, se conecta On Value Changed de un Slider de la interfaz a `SetVolume` y se asignan la fuente de música y una etiqueta de texto en el Inspector. A continuación se realizan las pruebas anteriores. El deslizador debe seguir funcionando con todas las respuestas y el volumen solo debe recuperarse en la siguiente visita si se han concedido todos los permisos solicitados.

## Páginas relacionadas [#related]

[Almacenamiento de archivos](file-storage.md) describe la API que habilitan estos permisos, su cuota y las particularidades de la versión actual del juego. [Permisos y control de acceso](permissions.md) explica las comprobaciones a las que se somete todo script con independencia de los permisos que conceda el jugador. La [comunicación en red](networking.md) no requiere ningún permiso.
