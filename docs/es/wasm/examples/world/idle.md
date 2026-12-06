---
title: Juego incremental pasivo
description: Juego incremental pasivo para mundos que acumula recursos en ausencia del jugador y guarda el estado de la partida con FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Los recursos de este juego incremental pasivo se acumulan a un ritmo de `perSecond` unidades por segundo, incluso cuando el jugador está fuera del mundo. A su regreso, el script calcula el progreso sin conexión a partir de una marca de tiempo Unix guardada en milisegundos. El estado se escribe y se lee con `BufferWriter` y `BufferReader` en un archivo de guardado binario compacto, que se almacena con `FileStorage`. Por eso el script requiere el permiso del mundo `FileStorageApiAllowed` y, en la versión actual del juego, también `FileStorageReadRawFiles`. El script solo se ejecuta en mundos, ya que los enlaces de `FileStorage` y `WorldPermissions` son exclusivos de ese contexto.

## Configuración de la escena [#scene-setup]

La escena necesita un Canvas en el mundo con dos etiquetas de TMP, `resourceLabel` y `statusLabel`, y tres botones (Save, Load y Reset) conectados, en ese orden, a los métodos marcados con `[ExternallyVisible]` `OnSaveClicked`, `OnLoadClicked` y `OnResetClicked`.

El componente `Idle` se añade a la raíz del mundo. En él se asignan los campos de TMP, se ajusta `perSecond` al ritmo de generación deseado y se asigna una ruta fija a `saveFileName`, cuyo valor predeterminado es `idle-save.bin`.

## Formato de guardado [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Cada archivo de guardado ocupa 17 bytes. Como los datos se empaquetan en el propio módulo, solo hace falta una llamada al anfitrión para guardar, `FileStorage.WriteFile(saveFileName, w.Span)`, y otra para cargar, `FileStorage.ReadFile`.

## Progreso sin conexión [#offline-progress]

El script guarda juntos `(resources, lastTickUnixMs)` para que el recuento de recursos quede asociado al momento en que se registró. Al cargar la partida, el script sigue estos pasos.

1. Lee el par guardado `(resources, lastTickUnixMs)`.
2. Calcula con `offlineSeconds = (now - lastTickUnixMs) / 1000` cuántos segundos han transcurrido.
3. Suma los recursos acumulados durante ese intervalo con `resources += offlineSeconds * perSecond`.
4. Establece `lastTickUnixMs = now` para actualizar la marca de tiempo.

A partir de ese momento, el bucle de `Update` solo se ocupa del progreso mientras el jugador está conectado y acumula los recursos en tiempo real desde la última actualización.

## Consejos y errores comunes [#tips-and-common-mistakes]

Para medir el tiempo real transcurrido se usa `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Como el módulo consulta el reloj mediante WASI, obtiene la hora UTC correcta dentro del entorno aislado. `Time.time` no sirve para este cálculo, ya que se reinicia al cargar una escena y deja de avanzar mientras el jugador está fuera del mundo.

El guardado se reserva para eventos puntuales como pulsar un botón, adquirir una mejora o salir del mundo. Guardar en cada fotograma sería inadecuado porque `FileStorage.WriteFile` reescribe el archivo completo en una llamada al anfitrión sujeta a una cuota.

Un byte de versión al comienzo del archivo permite migrar partidas antiguas sin intervención del jugador cuando cambia el formato y evita que se pierdan. Se prescinde de JSON porque sus serializadores basados en reflexión necesitan que esta se active en el módulo, donde está desactivada de forma predeterminada, y procesar 17 bytes binarios cuesta mucho menos que analizar texto. Los recursos se guardan en un `double` o en un tipo entero, ya que un `float` pierde precisión por encima de unos 16 millones.

Cada acceso a un archivo se condiciona a `StorageReady()`, que comprueba tanto `FileStorageApiAllowed` como `FileStorageReadRawFiles`, para que la partida funcione también en un mundo nuevo o si el usuario rechaza el permiso. Como un jugador que entra por primera vez aún no tiene una partida guardada, se comprueba si el archivo existe con `FileExists` y, si falta, se empieza con una partida nueva. En la versión actual del juego, `ReadFile` lanza una excepción cuando el archivo no existe en lugar de devolver un `CVRFile` vacío. El permiso se solicita si falta cualquiera de los dos indicadores, ya que la versión actual del juego exige ambos para crear el archivo de guardado. Este comportamiento se detalla en [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build).

## Validador de scripts [#validator]

Para validar el ejemplo, se pega `Idle.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. En los contextos **Avatar** y **Prop**, el validador señala que `FileStorage` y `WorldPermissions` son funciones exclusivas de mundos.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Varios tipos de recursos | Se escribe en un byte el número de tipos y, a continuación, se escribe un par `(tag, value)` por cada tipo. |
| Recursos por clic | Al combinar el ejemplo con el [juego incremental de clics](clicker.md), `OnClicked` añade una cantidad de recursos de una sola vez y `Update` mantiene la acumulación pasiva. |
| Mejoras que multiplican `perSecond` | Los niveles adquiridos se guardan en un `int[]` y el ritmo de generación se vuelve a calcular al cargar la partida. |
| Tabla de clasificación | Se difunde `resources` ocasionalmente con `Networking.SendMessage` y se identifica cada entrada con el nombre que devuelve `GetUsername()` para el remitente. |

## Código fuente completo [#full-source]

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

[Almacenamiento de archivos](../../file-storage.md) describe la API de guardado, [Permisos del mundo](../../world-permissions.md) explica cómo se solicitan permisos y [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) muestra cómo empaquetar datos binarios.
