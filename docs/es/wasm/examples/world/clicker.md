---
title: Juego incremental de clics
description: Juego incremental de clics para un solo jugador en mundos, donde alcanzar determinados umbrales del contador desbloquea objetos de la escena.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Este juego incremental de clics para mundos es individual. Un botón incrementa un contador y, cada vez que el contador supera uno de los umbrales configurados, se hace visible el `GameObject` correspondiente (un pedestal, una decoración o una puerta). Todo el estado es local y no se sincroniza en red, por lo que cada jugador lleva su propio recuento. La tabla de niveles de desbloqueo se configura en el Inspector, el estado del script se mantiene en campos y el HUD solo se actualiza cuando cambia ese estado. El script también funciona en un prop porque no utiliza funciones exclusivas de mundos.

## Configuración de la escena [#scene-setup]

1. Crear un Canvas en el espacio del mundo con dos botones, Click y Reset, y dos etiquetas `TextMeshProUGUI` para el contador y el texto de ayuda.
2. Añadir un componente `Clicker` a un GameObject del mundo y arrastrar las etiquetas a `Count Label` y `Hint Label`.
3. Conectar On Click () del botón Click a `OnClicked` y el del botón Reset a `OnResetClicked`.
4. Rellenar el arreglo `Tiers`. Cada nivel tiene un `Threshold`, un GameObject `Unlock` que se muestra al desbloquearse y un `Label` para el texto de ayuda.
5. Dejar inactivos los GameObjects de los niveles. El script los activa cuando el contador supera sus respectivos umbrales.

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

El script también se puede descargar desde [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` es una estructura `[Serializable]` y el CCK genera el código que guarda sus valores del Inspector. Por eso, estos tipos anidados se declaran como `partial`, igual que el propio comportamiento. Sin `partial`, el script sigue compilando, pero no se genera el código para guardar la estructura. En cuanto `Tiers` contiene una entrada, la compilación del CCK se detiene con una `InvalidCastException` al guardar los valores del Inspector.

## Consejos y errores comunes [#tips-and-common-mistakes]

`count` empieza en `0` en cada carga. Para elegir un recuento inicial en el Inspector, se declara como `[SerializeField] private int count;`, ya que Unity no muestra un campo privado marcado con `[WasmSerialized]`. Conviene configurar los niveles en el Inspector, pues la finalidad de la tabla es poder arrastrar y soltar las referencias sin construirla por código durante la ejecución.

La escena solo se modifica al cambiar de nivel. Recorrer el arreglo de niveles en cada clic cuesta poco, y las llamadas a `SetActive` solo se ejecutan cuando `newUnlocked` difiere de `unlockedIndex`, por lo que se llama a `SetActive(...)` en cada transición de nivel en lugar de hacerlo con cada clic. Tampoco hace falta un `StringBuilder` por clic. Basta con interpolar la cadena una vez por evento, y el costo se mantiene dentro del presupuesto incluso con miles de clics por segundo.

Para conservar el progreso, se evita escribir `count` en `FileStorage` en cada clic. Se puede guardar al reiniciar, al desbloquear algo o tras un breve periodo de inactividad, como en [Idle](idle.md). A menos que exista un modo multijugador, no se sincroniza el recuento en red. En los juegos incrementales de clics, el progreso suele ser individual y la sincronización en red introduce problemas de propiedad.

## Pruebas [#test-it]

Se usa Build & Test en la herramienta de compilación del CCK. Se hacen clics hasta que el contador supera el primer umbral y se comprueba que aparece el objeto del primer nivel y que el texto de ayuda pasa al siguiente nivel. Al pulsar Reset, se vuelve a ocultar todo. El contador empieza desde cero en cada carga, ya que no se guarda nada.

## Validador de scripts [#validator]

Para validar el script, se pega `Clicker.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. También se puede ejecutar en un prop porque no utiliza funciones exclusivas de mundos.

## Ampliaciones del ejemplo [#extending-it]

Un mecanismo de clics automáticos que aumenta el contador con el tiempo sirve de punto de partida para [Idle](idle.md). Para asignar un costo a las mejoras, se resta dicho costo de `count` al desbloquear una mejora y se devuelve al reiniciar. Para acompañar el clic con un sonido, se añade un objeto hijo con un `AudioSource` y se reproduce un clip en `OnClicked` (la API dispone de `AudioSource.Play()`).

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
