---
title: Juego incremental pasivo
description: Juego incremental pasivo para mundos que genera recursos incluso en ausencia del jugador y guarda su estado con FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

En este juego incremental pasivo se acumulan `perSecond` unidades de recursos por segundo, incluso cuando el jugador está fuera del mundo. Al regresar, el script calcula el progreso sin conexión a partir de una marca de tiempo Unix guardada en milisegundos. El estado se empaqueta en un archivo de guardado binario compacto con `BufferWriter` y `BufferReader`, y se almacena con `FileStorage`, por lo que el script requiere el permiso del mundo `FileStorageApiAllowed` y, en la versión actual del juego, también `FileStorageReadRawFiles`. Solo funciona en mundos, puesto que `FileStorage` y `WorldPermissions` son exclusivos de ese contexto. En un prop, las llamadas no tienen efecto.

## Configuración de la escena [#scene-setup]

1. Crear un Canvas en el espacio del mundo con dos etiquetas de tipo `TextMeshProUGUI`, una para los recursos y otra para los mensajes de estado.
2. Añadir tres botones, Save, Load y Reset, y conectar sus eventos On Click () a `OnSaveClicked`, `OnLoadClicked` y `OnResetClicked`, respectivamente.
3. Añadir un componente `Idle` a un GameObject del mundo, arrastrar las etiquetas a `Resource Label` y `Status Label`, ajustar el ritmo de generación en `Per Second` y mantener fijo el valor de `Save File Name` (el predeterminado es `idle-save.bin`), ya que cambiarlo más adelante inicia una nueva partida.

## Formato de guardado [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Cada guardado ocupa 17 bytes. El propio script empaqueta los datos, por lo que las únicas operaciones con archivos son una llamada a `FileStorage.WriteFile(saveFileName, w.Span)` al guardar y otra a `FileStorage.ReadFile` al cargar.

## Progreso sin conexión [#offline-progress]

La clave está en guardar juntos `(resources, lastTickUnixMs)`, de modo que quede constancia del momento al que corresponde la cantidad de recursos. Al cargar la partida, el script sigue esta secuencia.

1. Lee el par guardado `(resources, lastTickUnixMs)`.
2. Calcula el tiempo transcurrido con `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Suma los recursos acumulados con `resources += offlineSeconds * perSecond`.
4. Actualiza la marca de tiempo con `lastTickUnixMs = now`.

A partir de ahí, el bucle de `Update` solo tiene que gestionar el progreso mientras el jugador está conectado, acumulando recursos en tiempo real desde la última actualización.

## Consejos y errores comunes [#tips-and-common-mistakes]

Para medir el tiempo real transcurrido se usa `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, que proporciona la hora UTC real dentro de los scripts. `Time.time` no sirve en este caso, porque cuenta el tiempo desde que se inició el juego y no tiene en cuenta el periodo de ausencia del jugador.

El guardado debe hacerse en eventos puntuales, como la pulsación de un botón o la adquisición de una mejora, nunca en cada fotograma. `FileStorage.WriteFile` reescribe el archivo completo y su tamaño cuenta para la cuota. Los scripts nunca reciben `OnApplicationQuit`, por lo que lo más seguro es disponer de un botón de guardado o guardar la partida cada pocos minutos.

Un byte de versión al principio del archivo permite migrar las partidas antiguas de forma transparente cuando cambia el formato, sin perderlas. Conviene prescindir de JSON. Los serializadores basados en reflexión requieren esta función, que está desactivada salvo que se marque Enable Reflection en un `CCK Wasm Project Descriptor`. Además, procesar un bloque binario de 17 bytes cuesta mucho menos que analizar texto. Los recursos se guardan en un `double` o en un tipo entero, puesto que un `float` pierde precisión cuando el valor supera unos 16 millones.

Cada acceso a archivos debe estar condicionado a `StorageReady()`, que comprueba tanto `FileStorageApiAllowed` como `FileStorageReadRawFiles`. Así el juego sigue funcionando en un mundo nuevo o si el usuario rechaza el permiso. También hay que contemplar la ausencia del archivo. Un jugador que entra por primera vez todavía no tiene una partida guardada, por lo que se comprueba si existe con `FileExists` y, si falta, se inicia una partida nueva. En la versión actual del juego, llamar a `ReadFile` con un archivo inexistente lanza una excepción en lugar de devolver un `CVRFile` vacío. La solicitud se envía si falta cualquiera de los dos permisos, puesto que ambos son necesarios para crear el archivo de guardado en la versión actual (véase [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build)).

## Pruebas [#test-it]

1. Usar Build & Test en la herramienta de compilación del CCK. Aceptar la solicitud de permisos con File Storage y Read User Files activados y observar cómo aumenta el contador de recursos.
2. Pulsar Save, salir del mundo, esperar un minuto y volver a entrar. El recuento de recursos incluye lo acumulado durante la ausencia.
3. Pulsar Reset para eliminar la partida guardada. Para que vuelva a aparecer la solicitud de permisos, eliminar el archivo `WasmPermissions.json` del mundo como se describe en [05: Bloc de notas con almacenamiento de archivos](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validador de scripts [#validator]

Para comprobar el ejemplo, se pega `Idle.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. En los contextos **Avatar** y **Prop**, el validador indica que `FileStorage` y `WorldPermissions` son exclusivos de mundos.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Varios tipos de recursos | Se empaqueta el número de tipos en un byte, seguido de un par `(tag, value)` por cada tipo. |
| Recursos por clic | Al combinar el ejemplo con el [juego incremental de clics](clicker.md), `OnClicked` añade una cantidad de recursos de una sola vez mientras `Update` mantiene la acumulación pasiva. |
| Mejoras que multiplican `perSecond` | Los niveles adquiridos se guardan en un `int[]` y se vuelve a calcular el ritmo de generación al cargar la partida. |
| Tabla de clasificación | Se difunde `resources` de vez en cuando con `Networking.SendMessage` y se identifica cada entrada con el nombre que devuelve `GetUsername()` para el remitente. |

## Código fuente completo [#full-source]

El archivo también se puede descargar desde [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Páginas relacionadas [#related]

[Almacenamiento de archivos](../../file-storage.md) explica la API de guardado, [Permisos del mundo](../../world-permissions.md) describe el proceso de solicitud de permisos y [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) explica cómo empaquetar datos binarios.
