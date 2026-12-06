---
title: Novela visual o guion gráfico
description: Motor sencillo para crear novelas visuales en mundos, con texto que aparece carácter por carácter y dos opciones en cada bifurcación.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Este motor sencillo permite crear diálogos con ramificaciones para una novela visual o un guion gráfico dentro de un mundo. La historia se edita en el Inspector como un arreglo de estructuras `DialogNode`. Cada nodo indica quién habla, qué texto se muestra, cuál es el siguiente nodo de forma predeterminada y qué texto e índice de destino corresponden a cada una de las dos opciones.

El script muestra el texto carácter por carácter y, al terminar, presenta un panel con dos opciones si el nodo actual define una bifurcación o un botón para continuar si el diálogo sigue en secuencia. Todo se ejecuta localmente en la escena, sin recurrir al almacenamiento ni a la red.

## Configuración de la escena [#scene-setup]

La interfaz se monta en un Canvas del mundo con los siguientes elementos.

| Elemento | Función |
| --- | --- |
| `speakerLabel` (TMP) | Identifica al personaje que habla. |
| `textLabel` (TMP) | Texto del diálogo, que se muestra de forma gradual. |
| `continuePanel` | Aloja el botón `Advance`, cuyo evento `onClick` llama a `OnAdvanceClicked`. |
| `choicePanel` | Dos botones con las etiquetas `choiceALabel` y `choiceBLabel`, conectados respectivamente a `OnChoiceAClicked` y `OnChoiceBClicked`. |

El componente `VisualNovel` se añade a la raíz del mundo y la historia se organiza en su arreglo `nodes[]`. Cada entrada incluye `speaker` y `text`, además de `nextDefault` para continuar en secuencia o de `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para definir una bifurcación.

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

Estos ejemplos muestran cómo se configuran los nodos en el Inspector de Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Métodos principales [#code-highlights]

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

Si el texto aún se está mostrando carácter por carácter, `OnAdvanceClicked` lo muestra completo de inmediato. Si ya se ve entero, el método avanza al nodo indicado por `nextDefault`. Tanto `OnChoiceAClicked` como `OnChoiceBClicked` saltan al nodo que corresponde al índice de destino. Los tres métodos son `public` y llevan el atributo `[ExternallyVisible]`, ya que los botones los invocan mediante UnityEvents.

Como `DialogNode` contiene cadenas, el generador de código fuente del CCK produce el código necesario para serializar la estructura. La declaración `partial` permite incorporar ese código al tipo.

El código procede de `examples/world/VisualNovel.cs`.

## Consejos y errores comunes [#tips-and-common-mistakes]

Mantener todo el diálogo en un solo `DialogNode[]` en el Inspector evita tener que analizar datos durante la ejecución o leer un archivo por nodo. Cargar el diálogo desde `FileStorage` durante la ejecución exigiría un permiso del usuario y una llamada al anfitrión por cada lectura, aunque el diálogo es un recurso estático.

Para mostrar el texto de forma gradual, el script lee `Time.time` en `Update` y calcula cuánto tiempo ha transcurrido desde el instante guardado en `revealStartTime`. El cálculo consume pocos recursos y los desfases que se produzcan a lo largo de la sesión no afectan al ritmo del texto. Las corrutinas de Unity no se pueden usar aquí porque `StartCoroutine` no forma parte de la API disponible. Mientras aparece el texto, `Substring` reserva memoria una vez por fotograma. Ese costo es aceptable, pero conviene evitar la creación de cadenas adicionales.

Al declarar `currentIndex` con `[WasmSerialized]`, se puede elegir el nodo inicial desde el Inspector durante las pruebas. Antes de cambiar de nodo, se comprueba que `nextDefault`, `choiceAGoto` y `choiceBGoto` estén dentro del intervalo válido que determina `nodes.Length`, ya que, si el índice no es válido, el script no cambia de nodo ni emite ningún aviso.

Si las ramificaciones dependen del usuario, `Player.GetUsername()` no sirve como identificador estable porque el nombre de usuario puede cambiar. Para guardar el progreso de cada usuario se puede usar el identificador que devuelve `Player.GetUserId()` (requiere el permiso `AccessUserIdentity`) o recurrir a `FileStorage`, que ya separa los datos por usuario.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `VisualNovel.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. Como el diálogo se ejecuta íntegramente en local, el código no define eventos del juego.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Audio por intervención | Se añade un campo `AudioClip` a `DialogNode` y se reproduce el clip en `ShowNode`. |
| Retratos | Se añade un campo `Sprite` cuyo valor se asigna a un componente `UnityEngine.UI.Image` reservado para los retratos. |
| Guardado del progreso | El patrón de guardado del [juego incremental pasivo](idle.md) se puede incorporar para recordar entre sesiones el último nodo que se mostró. |
| Ramificaciones según indicadores | Se añade un estado `bool[] flags` y se definen saltos condicionales con `goto` en `TakeChoice`. |
| Texto enriquecido | Como TMP admite etiquetas en línea, se pueden insertar `<color>` / `<b>` en el texto del nodo para dar formato a palabras concretas. |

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
