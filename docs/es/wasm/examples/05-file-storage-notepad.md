---
title: "05: Bloc de notas con almacenamiento de archivos"
description: Bloc de notas para mundos que guarda texto en disco mediante FileStorage, solicita permisos del mundo y recibe texto a través de eventos de la interfaz.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Este bloc de notas para mundos conserva el texto en el equipo del jugador entre visitas. El jugador escribe en un `TMP_InputField` y puede usar los botones Save, Load y Clear para guardar el texto en un archivo de `FileStorage`, recuperarlo o eliminarlo. En la primera carga, el script solicita al jugador permiso para almacenar archivos con una cuota de 64 KB. Si el jugador lo deniega, el bloc sigue funcionando y muestra un mensaje de estado. El almacenamiento de archivos solo está disponible en mundos.

## Configuración de la escena [#scene-setup]

1. Crear un `Canvas` en el espacio del mundo.
2. Añadir un objeto hijo con un `TMP_InputField` para introducir el texto. El campo se puede configurar para admitir varias líneas.
3. Añadir un objeto hijo con un `TextMeshProUGUI` para los mensajes de estado y, de forma opcional, otro para mostrar una copia del texto cargado.
4. Añadir tres objetos hijos con un componente `Button` en cada uno y los nombres `SaveBtn`, `LoadBtn` y `ClearBtn`.
5. Crear un GameObject con el componente `Notepad`. Asignar el campo de entrada a `Input Field`, la etiqueta de estado a `Status Label` y la etiqueta que muestra la copia del texto a `Display Label` (o dejar este último campo vacío). El valor predeterminado de `File Name` es `notepad.txt`.
6. Añadir en la lista On Value Changed (String) del campo de entrada una entrada cuyo destino sea `Notepad` y seleccionar `OnTextChanged` en la sección de métodos dinámicos de la parte superior, de modo que el método reciba el texto actual con cada pulsación de tecla.
7. Seleccionar en la lista On Click () de cada botón el método que le corresponde: `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.

## Código [#code]

Este script es para mundos.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

El script también se puede descargar desde [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Los scripts tienen acceso a `TMP_InputField`, incluida la propiedad `text` y el método `SetTextWithoutNotify`. Al cargar o borrar el texto, el script usa `SetTextWithoutNotify` para modificar el campo sin que On Value Changed vuelva a invocar `OnTextChanged`. Como cualquier escritura, solo funciona en un campo de entrada que forme parte del mundo al que pertenece el script.

## Interfaz que ve el jugador [#what-the-player-sees]

La llamada a `WorldPermissions.Request(...)` en `Start` abre el Quick Menu con el aviso «World Requesting Permissions», que pregunta al jugador si desea revisar los permisos y ofrece los botones Review e Ignore. Review abre la página Configure World Permissions con los permisos solicitados ya seleccionados: File Storage, Read User Files y un deslizador para el límite de almacenamiento que muestra «File Storage Limit: 64 KB». El jugador puede modificar cualquiera de estos ajustes y pulsar Apply.

El juego muestra el aviso como máximo una vez por cada carga del mundo y solo si los permisos solicitados difieren de los que el jugador guardó anteriormente para ese mundo. Se tienen en cuenta todos los campos, incluido el límite de almacenamiento. Si el jugador ha cambiado el valor del deslizador, la siguiente solicitud al volver a entrar se considera distinta y el aviso vuelve a aparecer.

## Solicitud y aplicación de permisos [#permission-flow]

1. Al cargar el mundo, el juego lee las opciones que el jugador guardó para ese mundo y ejecuta `OnWorldPermissionsChanged` con esos valores. El método se detecta por su nombre, por lo que no requiere ningún atributo. En la primera visita aún no hay permisos concedidos.
2. `Start` envía la solicitud. Esta incluye `FileStorageReadRawFiles` porque, en la versión actual del juego, el primer guardado de un archivo nuevo lanza una excepción si falta ese permiso (véase [Almacenamiento de archivos](../file-storage.md#differences-in-the-current-game-build)). El bloque `try`/`catch` que protege el guardado informa de ese caso en la línea de estado.
3. Cuando el jugador pulsa Apply, el juego guarda sus opciones y vuelve a ejecutar `OnWorldPermissionsChanged`. El script vuelve a leer `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` y carga la nota.
4. En visitas posteriores se reciben de la misma manera las opciones guardadas, por lo que la nota se carga sin que aparezca el aviso. `permissionsRequested` solo evita que el script haga dos solicitudes en una misma sesión.

El jugador puede volver a abrir la página de permisos del mundo desde el menú del juego. Cuando aplica un cambio, el script recibe de nuevo `OnWorldPermissionsChanged`. En [Permisos del mundo](../world-permissions.md) se describe el aviso en detalle.

## Comportamiento sin permiso [#when-permission-is-denied]

Todas las llamadas a `FileStorage`, salvo `GetTotalCapacity()`, lanzan una excepción mientras File Storage esté desactivado. El mensaje es `File Storage API is currently not permitted.` seguido, en una segunda línea, de `You must request permissions from the user and the user must accept.` Por eso Save y Load comprueban primero `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` y todos los manejadores protegen las llamadas de archivo mediante `try`/`catch` (Clear solo se vale del bloque de captura). Si el jugador deniega el permiso o lo desactiva más adelante, la interfaz sigue funcionando y Save, Load y Clear muestran en la línea de estado qué ha fallado.

Otros posibles errores están relacionados con la cuota (una escritura que supere el límite lanza una excepción con el mensaje `The directory size limit was reach...`), el límite de 1000 archivos y los nombres: se eliminan los caracteres que no están permitidos en nombres de archivo, se recortan los nombres a unos 100 caracteres y se rechazan los que terminan en `.wasmdata`. En la versión actual del juego, `ReadFile` lanza una excepción si el archivo no existe, por lo que el script comprueba antes `FileExists`.

## Ubicación de la nota guardada [#where-the-note-is-saved]

El juego conserva los datos de cada mundo en `%LOCALAPPDATA%\ChilloutVR\WorldData\`, dentro de una carpeta cuyo nombre es el ID del mundo. Los archivos que escribe el script se guardan cifrados en la carpeta `LocalStorage` de ese mundo y las opciones de permisos del jugador en `WasmPermissions.json`, junto a esa carpeta. El botón Open Storage Folder de la página de permisos abre la carpeta `LocalStorage`.

Build & Test asigna al mundo un ID propio, distinto al del mundo subido. Por tanto, una sesión de Build & Test tiene su propia carpeta, su propia nota guardada y sus propias opciones de permisos, y en el mundo subido vuelve a aparecer el aviso. La página de permisos (accesible mediante Review en el aviso) muestra el ID del mundo debajo del título. Su botón Open Storage Folder abre la carpeta `LocalStorage` de ese mundo.

Para empezar de nuevo durante las pruebas, se puede eliminar `WasmPermissions.json` para que reaparezca el aviso o eliminar toda la carpeta para borrar también la nota guardada.

## Compatibilidad por tipo de contenido [#where-it-works]

`FileStorage`, `WorldPermissions` y `OnWorldPermissionsChanged` están pensados para mundos. En un prop, las llamadas se compilan pero no tienen efecto: `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` permanece en `false`, por lo que este script muestra indefinidamente «Waiting for storage permission...». En un avatar, incluso la escritura de la etiqueta de estado lanza una excepción en la versión actual del juego, por lo que no se muestra nada. La copia del avatar de quien lo lleva sí recibe el evento `OnWorldPermissionsChanged` del mundo, pero sus llamadas a `FileStorage` siguen sin tener efecto ([Permisos del mundo](../world-permissions.md#props-and-avatars)). El procesamiento de texto y `Encoding.UTF8` funcionan en todos los tipos de contenido.

`FileStorage` es independiente para cada jugador y cada mundo. Cada jugador tiene su propio `notepad.txt` en su propio equipo y ningún otro jugador puede leerlo.

## Pruebas [#test-it]

1. Usar Build & Test en la herramienta de compilación del CCK. Al cargar el mundo aparece el aviso de permisos. Pulsar Review, comprobar que File Storage y Read User Files estén activados y pulsar Apply. La línea de estado muestra «No saved note.» (el script establece primero «Permission granted.», pero la carga lo sustituye en el mismo fotograma).
2. Escribir algo y pulsar Save. La línea de estado indica cuántos bytes se han guardado.
3. Volver a entrar al mundo y pulsar Load (o simplemente esperar, ya que el script carga la nota al iniciarse). El texto vuelve a aparecer.
4. Eliminar `WasmPermissions.json` como se ha descrito antes, volver a entrar y pulsar esta vez Ignore. Save, Load y Clear indican ahora que falta el permiso, en lugar de fallar sin mostrar ningún mensaje.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Varias notas | Se añade un método `public` marcado con `[ExternallyVisible]` y con la firma `void SetFileName(string)` para llamarlo desde un `TMP_Dropdown`. |
| Guardado automático | En `OnTextChanged` se activa un indicador de cambios sin guardar, y `Update` guarda el texto cuando transcurre un segundo sin que el jugador escriba. |
| Indicador de cuota | Se consultan `FileStorage.GetTotalSize()` y `FileStorage.GetTotalCapacity()` cada pocos segundos y se muestra un mensaje como `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binarios | Se preparan los datos con `WasmScripting.BufferWriter` y se pasa `writer.Span` a `FileStorage.WriteFile`. Para recuperarlos se usa `new BufferReader(file.Bytes)`, como en el ejemplo del [juego incremental pasivo](world/idle.md). |

En [Reconexión de eventos de Unity](../unity-events-rewiring.md) se explica cómo llega a `OnTextChanged` el texto del campo de entrada.
