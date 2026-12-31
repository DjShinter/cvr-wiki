---
title: Roman visuel ou storyboard
description: Un petit moteur de roman visuel pour les mondes, avec un affichage du texte caractère par caractère et deux possibilités à chaque embranchement.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Ce petit moteur permet de créer des dialogues à embranchements, par exemple pour un roman visuel ou un storyboard dans un monde. Le récit se définit dans la fenêtre Inspector sous la forme d’un tableau de structures `DialogNode`. Chaque nœud contient le nom du personnage qui parle, le texte du dialogue, le nœud suivant par défaut et deux chaînes de caractères pour les choix, avec leurs indices de destination. Le script affiche le texte caractère par caractère, puis présente un bouton pour continuer ou un panneau proposant deux choix, selon que le nœud actuel prévoit des choix ou non. Tout se déroule localement dans la scène, sans stockage ni échanges réseau, pour que chaque joueur puisse lire le récit à son rythme. Le script est conçu pour un monde, mais il fonctionne aussi dans un prop, car il ne fait appel à aucune fonctionnalité réservée aux mondes.

## Configuration de la scène [#scene-setup]

Un Canvas dans le monde doit comporter les éléments suivants.

| Élément | Rôle |
| --- | --- |
| `speakerLabel` (TMP) | Nom du personnage qui parle. |
| `textLabel` (TMP) | Texte du dialogue, affiché progressivement. |
| `continuePanel` | Un bouton portant le libellé `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Deux boutons avec les libellés `choiceALabel` et `choiceBLabel`, reliés à `OnChoiceAClicked` et `OnChoiceBClicked`. |

Configurez les appels dans les listes On Click () des boutons, puis placez un composant `VisualNovel` sur un GameObject du monde, affectez les libellés et les panneaux par glisser-déposer et composez le récit dans son tableau `Nodes`. Chaque entrée comporte les champs `speaker` et `text`, ainsi que `nextDefault` pour poursuivre le récit de façon linéaire ou `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` pour créer un embranchement.

## Structure des nœuds [#shape]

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

Voici quelques exemples de nœuds tels qu’ils peuvent être renseignés dans la fenêtre Inspector de Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Fonctionnement du script [#code-highlights]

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

Si l’affichage progressif est encore en cours, `OnAdvanceClicked` affiche immédiatement le texte complet. Sinon, cette méthode passe au nœud désigné par `nextDefault`. Les méthodes `OnChoiceAClicked` et `OnChoiceBClicked` passent directement au nœud dont l’indice correspond au choix. Toutes trois sont `public` et portent l’attribut `[ExternallyVisible]`, car les boutons les appellent via les UnityEvents.

Le CCK génère le code qui enregistre les valeurs de `DialogNode` renseignées dans la fenêtre Inspector. Déclarez donc cette structure `partial`, tout comme le comportement lui-même. Sans `partial`, le script compile, mais le CCK ne génère aucun code pour enregistrer la structure. Dès que `Nodes` contient une entrée, la compilation par le CCK s’arrête avec une exception `InvalidCastException` lors de l’enregistrement des valeurs de la fenêtre Inspector.

Le script est aussi disponible en téléchargement à l’adresse [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Regroupez l’ensemble du dialogue dans un unique tableau `DialogNode[]` dans la fenêtre Inspector, sans analyse de texte à l’exécution ni lecture de fichier pour chaque nœud. Charger le dialogue en jeu avec `FileStorage` nécessiterait l’autorisation du joueur et une lecture de fichier par nœud pour ce qui est en fait une ressource statique.

Pour afficher le texte progressivement, le script mesure le temps écoulé à l’aide de `Time.time` dans `Update`, en utilisant l’instant de départ mémorisé dans `revealStartTime`. Le calcul coûte peu et une éventuelle dérive au fil d’une session importe peu pour le rythme d’affichage du texte. Les coroutines de Unity sont indisponibles ici, car les scripts n’ont pas accès à `StartCoroutine`. Pendant l’affichage progressif, `Substring` alloue une chaîne par image, ce qui reste raisonnable. Évitez les allocations de chaînes supplémentaires.

Pour choisir le nœud de départ dans la fenêtre Inspector pendant les tests, déclarez `currentIndex` avec l’attribut `[SerializeField]`. Dans cet exemple, il porte l’attribut `[WasmSerialized]`, et Unity n’affiche pas ce champ. Le récit commence donc toujours au nœud 0. Avant de passer à un autre nœud, vérifiez les valeurs de `nextDefault`, `choiceAGoto` et `choiceBGoto` par rapport à `nodes.Length`, car un indice hors limites reste sans effet et ne déclenche aucun message.

Pour des embranchements propres à chaque utilisateur, évitez `Player.GetUsername()`, car le nom d’utilisateur peut changer. Pour enregistrer une sauvegarde par utilisateur, utilisez `Player.GetUserId()` (qui nécessite l’autorisation `AccessUserIdentity`) ou simplement `FileStorage`, dont le stockage est déjà propre à chaque utilisateur.

## Tests en jeu [#test-it]

Utilisez Build & Test dans le panneau de compilation du CCK. Le texte du premier nœud s’affiche progressivement. Appuyez une première fois sur le bouton de continuation pour afficher immédiatement tout le texte, puis une seconde fois pour passer à la suite. Lorsqu’un nœud propose des choix, les deux boutons apparaissent et mènent chacun au nœud correspondant. Si un bouton reste sans effet, vérifiez que son indice de destination se trouve dans les limites du tableau.

## Validateur [#validator]

Collez `VisualNovel.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Le script ne définit aucun événement de jeu, puisque le dialogue se déroule entièrement en local.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Audio par réplique | Ajoutez un champ `AudioClip` à `DialogNode` et lancez la lecture du clip dans `ShowNode`. |
| Portraits | Ajoutez un champ `Sprite` et affichez le portrait correspondant dans un composant `UnityEngine.UI.Image` dédié. |
| Sauvegarde de la progression | Reprenez le mécanisme de sauvegarde du [jeu à progression passive](idle.md) pour retrouver le dernier nœud affiché d’une session à l’autre. |
| Embranchements selon des indicateurs | Ajoutez un état sous la forme d’un tableau `bool[] flags` et une logique conditionnelle de `goto` dans `TakeChoice`. |
| Texte enrichi | TMP accepte les balises intégrées au texte. Insérez des balises `<color>` / `<b>` dans le texte du nœud pour mettre certains mots en forme. |

## Code source complet [#full-source]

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

## Ressources connexes [#related]

La page [Stockage de fichiers](../../file-storage.md) décrit les fonctions utiles pour ajouter une sauvegarde de la progression. La page [Événements](../../events.md) répertorie les événements utilisables à la place des coroutines.
