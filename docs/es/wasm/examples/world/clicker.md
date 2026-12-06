---
title: Juego incremental de clics
description: Juego incremental de clics para mundos en el que un solo jugador desbloquea objetos de la escena al alcanzar determinados umbrales.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Cada clic en el botón incrementa un contador. Al alcanzar un umbral configurado, aparece el `GameObject` que le corresponde, como un pedestal, una decoración o una puerta. Todo el estado se mantiene en el cliente local, de modo que cada jugador lleva su propio recuento sin sincronizarlo en red. Los niveles de desbloqueo se configuran en una tabla del Inspector, el estado se guarda en campos `[WasmSerialized]` y el HUD se actualiza solo cuando ese estado cambia.

## Configuración de la escena [#scene-setup]

La escena necesita un Canvas en el mundo con dos botones, «Click» (`onClick` llama a `OnClicked`) y «Reset» (`onClick` llama a `OnResetClicked`), y dos componentes `TextMeshProUGUI` llamados `countLabel` y `hintLabel`.

El componente `Clicker` se añade a la raíz del mundo. En el Inspector se asignan los dos campos de TMP y se rellena el arreglo `tiers[]`. Cada nivel contiene una referencia al `GameObject` que se puede activar o desactivar, un umbral y una etiqueta comprensible para el jugador. Los objetos de cada nivel se dejan inactivos al inicio para que el script los active al alcanzarse sus respectivos umbrales.

## Código [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

El archivo fuente es `examples/world/Clicker.cs`.

Como `Tier` es una estructura `[Serializable]` con un `GameObject` y un `string`, el generador de código fuente del CCK genera el código para serializarla. Estos tipos anidados se declaran como `partial` para incorporar la parte generada a su definición.

## Consejos y errores comunes [#tips-and-common-mistakes]

Al marcar `count` con `[WasmSerialized]`, el valor inicial que se fija en el Inspector se conserva durante la ejecución. La ventaja de configurar los niveles en el Inspector es que se pueden arrastrar y soltar las referencias de los objetos sin tener que construir el arreglo por código durante la ejecución.

La escena solo se modifica al cambiar de nivel. Recorrer el arreglo de niveles en cada clic cuesta poco porque la operación se ejecuta dentro del módulo, y las llamadas a `SetActive` se hacen únicamente cuando `newUnlocked` difiere de `unlockedIndex`, de modo que se llama a `SetActive(...)` una vez por cambio de nivel. Para el texto basta con interpolar la cadena una vez por evento, sin crear un `StringBuilder` por clic. El costo se mantiene dentro del presupuesto incluso con miles de clics por segundo.

Si se necesita conservar el progreso, se evita escribir `count` en `FileStorage` con cada clic. La partida se puede guardar al reiniciar, al desbloquear un objeto o tras un breve periodo de inactividad, como en el [juego incremental pasivo](idle.md). La sincronización del recuento en red se reserva para un modo multijugador, ya que el progreso suele ser individual y la sincronización obliga a resolver quién controla el estado.

## Validador de scripts [#validator]

Para validar el ejemplo, se pega `Clicker.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. Podría ejecutarse también en un prop, ya que prescinde de funciones exclusivas de mundos.

## Ampliaciones del ejemplo [#extending-it]

Un mecanismo de clics automáticos que aumente el contador con el tiempo sirve de punto de partida para un [juego incremental pasivo](idle.md). Para cobrar una mejora, se resta su costo de `count` al desbloquearla y se devuelve al reiniciar. Para acompañar el clic con un sonido, se añade un componente `AudioSource` a un objeto hijo y se reproduce un clip en `OnClicked`. El método `AudioSource.Play()` está disponible en la API.

## Código fuente completo [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
