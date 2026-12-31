---
title: Novela visual o guion gráfico
description: Motor sencillo de novela visual con ramificaciones para mundos, con texto que aparece carácter por carácter y bifurcaciones de dos opciones.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Este pequeño motor permite crear diálogos con ramificaciones, como los de una novela visual o un guion gráfico dentro de un mundo. La historia se edita en el Inspector como un arreglo de estructuras `DialogNode`. Cada nodo contiene el nombre de quien habla, el texto, el siguiente nodo predeterminado y las cadenas de texto de dos opciones con sus índices de destino. El script muestra el texto carácter por carácter y, después, un botón para continuar o un panel con dos opciones, según si el nodo actual define opciones. Todo ocurre localmente en la escena, sin almacenamiento ni comunicación por red, de manera que cada jugador lee la historia a su ritmo. Está pensado para mundos y no usa ninguna función exclusiva de estos, por lo que también funciona en props.

## Configuración de la escena [#scene-setup]

Se necesita un Canvas del mundo con los siguientes elementos.

| Elemento | Función |
| --- | --- |
| `speakerLabel` (TMP) | Identifica a quien habla. |
| `textLabel` (TMP) | Texto del diálogo (aparece de forma gradual). |
| `continuePanel` | Aloja el botón `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dos botones con las etiquetas `choiceALabel`, `choiceBLabel`, conectados respectivamente a `OnChoiceAClicked` y `OnChoiceBClicked`. |

Se conectan los botones en sus listas On Click (). Después se añade un componente `VisualNovel` a un GameObject del mundo, se arrastran las referencias de las etiquetas y los paneles a sus campos y se organiza la historia en el arreglo `Nodes`. Cada entrada contiene `speaker`, `text` y, además, `nextDefault` para continuar en secuencia o `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para definir una bifurcación.

## Estructura de los nodos [#shape]

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Estos son algunos ejemplos de cómo rellenar los nodos en el Inspector de Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Aspectos destacados del código [#code-highlights]

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

Si el texto todavía está apareciendo, `OnAdvanceClicked` lo muestra completo de inmediato. En caso contrario, pasa al nodo indicado por `nextDefault`. `OnChoiceAClicked` y `OnChoiceBClicked` saltan al nodo que corresponda al índice de destino. Los tres métodos son `public` y llevan el atributo `[ExternallyVisible]` porque los botones los invocan mediante UnityEvents.

El CCK genera el código que guarda los valores de `DialogNode` configurados en el Inspector, por lo que la estructura se debe declarar como `partial`, igual que el comportamiento. Sin `partial`, el script compila, pero no se genera el código necesario para guardar los valores de la estructura. En cuanto `Nodes` contiene una entrada, la compilación del CCK se detiene con una `InvalidCastException` al intentar guardar los valores del Inspector.

El script también está disponible para descargar como [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Consejos y errores comunes [#tips-and-common-mistakes]

Conviene conservar todo el diálogo en un único `DialogNode[]` en el Inspector, sin analizar datos en tiempo de ejecución ni leer archivos por cada nodo. Cargar el diálogo desde `FileStorage` en tiempo de ejecución requeriría el permiso del jugador y una lectura de archivo por cada nodo de lo que en realidad es un recurso estático.

Para mostrar el texto de forma gradual, el script calcula la diferencia de `Time.time` en `Update` con respecto al instante guardado en `revealStartTime`. El cálculo consume pocos recursos y los desfases a lo largo de una sesión no afectan al ritmo del texto. Aquí no se pueden usar corrutinas de Unity, ya que `StartCoroutine` no está disponible para los scripts. `Substring` reserva memoria una vez por fotograma mientras aparece el texto. Ese costo es aceptable, pero conviene evitar la creación de cadenas adicionales.

Para elegir el nodo inicial desde el Inspector durante las pruebas, se declara `currentIndex` con `[SerializeField]`. En el ejemplo lleva `[WasmSerialized]`, que Unity no muestra, por lo que la historia siempre comienza en el nodo 0. Hay que comprobar los valores de `nextDefault`, `choiceAGoto` y `choiceBGoto` con respecto a `nodes.Length` antes de saltar a otro nodo, ya que los índices no válidos no tienen efecto ni generan ningún aviso.

Si las ramificaciones dependen del usuario, no se debe usar `Player.GetUsername()` porque no proporciona una identidad estable. Para guardar datos por usuario, se puede usar `Player.GetUserId()` (requiere el permiso `AccessUserIdentity`) o simplemente `FileStorage`, que ya separa los datos por usuario.

## Pruebas [#test-it]

Se usa Build & Test en el panel de compilación del CCK. El texto del primer nodo aparece carácter por carácter. Una pulsación del botón para continuar muestra el texto completo y otra avanza al siguiente nodo. En un nodo con opciones aparecen los dos botones de elección, y cada uno salta a su nodo correspondiente. Si un botón no tiene efecto, conviene comprobar que su índice de destino esté dentro del arreglo.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `VisualNovel.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. El script no define eventos del juego, ya que el diálogo se ejecuta íntegramente en local.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Audio por intervención | Se añade un campo `AudioClip` a `DialogNode` y se reproduce el clip en `ShowNode`. |
| Retratos | Se añade un campo `Sprite` y se asigna su valor a un componente `UnityEngine.UI.Image` reservado para los retratos. |
| Guardado del progreso | Se incorpora el patrón de guardado del [juego incremental pasivo](idle.md) para recordar entre sesiones el último nodo que se mostró. |
| Ramificaciones según indicadores | Se añade un estado `bool[] flags` y una lógica de salto condicional con `goto` en `TakeChoice`. |
| Texto enriquecido | TMP admite etiquetas en línea, por lo que se pueden insertar `<color>` / `<b>` en el texto de los nodos para dar formato a palabras concretas. |

## Código fuente completo [#full-source]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Páginas relacionadas [#related]

[Almacenamiento de archivos](../../file-storage.md) sirve de referencia para incorporar el guardado del progreso, y [Eventos](../../events.md) enumera los eventos que se pueden usar en lugar de corrutinas.
