---
title: Roman visuel ou storyboard
description: Un petit moteur de roman visuel pour les mondes qui affiche le texte caractère par caractère et propose deux choix à chaque embranchement.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Ce petit moteur prend en charge les dialogues à embranchements d’un roman visuel ou d’un storyboard intégré à un monde. Le récit se définit dans la fenêtre Inspector sous la forme d’un tableau de structures `DialogNode`. Chaque nœud contient le nom du personnage qui parle, sa réplique, le nœud suivant par défaut et les libellés des deux choix avec leurs indices de destination. Le script affiche le texte caractère par caractère, puis présente un panneau à deux choix si le nœud en définit, ou un bouton pour continuer dans le cas contraire. Tout se déroule localement dans la scène, sans stockage ni échanges réseau.

## Configuration de la scène [#scene-setup]

Dans le monde, créez un Canvas comportant les éléments du tableau suivant.

| Élément | Rôle |
| --- | --- |
| `speakerLabel` (TMP) | Nom du personnage qui parle. |
| `textLabel` (TMP) | Texte du dialogue, affiché progressivement. |
| `continuePanel` | Un bouton qui porte le libellé `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Deux boutons avec les libellés `choiceALabel` et `choiceBLabel`, reliés à `OnChoiceAClicked` et `OnChoiceBClicked`. |

Placez le composant `VisualNovel` à la racine du monde, puis composez le récit dans son tableau `nodes[]`. Pour chaque nœud, renseignez `speaker` et `text`, puis indiquez soit `nextDefault` pour enchaîner directement sur le nœud suivant, soit `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` pour proposer deux choix qui mènent chacun à un nœud.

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

Les exemples ci-dessous illustrent la configuration de quelques nœuds dans la fenêtre Inspector de Unity.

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

Si l’affichage progressif est encore en cours, `OnAdvanceClicked` affiche immédiatement la réplique entière. Une fois la réplique affichée, la même méthode passe au nœud indiqué par `nextDefault`. Les méthodes `OnChoiceAClicked` et `OnChoiceBClicked` accèdent directement au nœud dont l’indice correspond au choix. Toutes trois sont `public` et portent l’attribut `[ExternallyVisible]`, puisque les boutons les appellent via les UnityEvents.

Comme la structure `DialogNode` contient des chaînes de caractères, le générateur de code source du CCK produit le code nécessaire pour la sérialiser. Déclarez le type `partial` pour que le générateur puisse le compléter.

Le code de cet exemple se trouve dans `examples/world/VisualNovel.cs`.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Regroupez tout le dialogue dans un seul tableau `DialogNode[]` dans la fenêtre Inspector pour éviter d’analyser le texte en jeu ou de lire un fichier à chaque nœud. Charger cette ressource statique en jeu avec `FileStorage` exigerait une autorisation de l’utilisateur et un appel à l’hôte à chaque lecture.

Pour afficher le texte progressivement, `Update` calcule le temps écoulé en soustrayant l’instant de départ mémorisé dans `revealStartTime` de la valeur de `Time.time`. Ce calcul coûte peu, et une éventuelle dérive au fil de la session importe peu pour le rythme d’affichage. Les coroutines de Unity sont indisponibles ici, puisque `StartCoroutine` ne figure pas dans les liaisons WASM. Pendant l’affichage progressif, `Substring` alloue une chaîne de caractères par image, ce qui reste acceptable. Évitez les allocations de chaînes supplémentaires.

Pour choisir le nœud de départ dans la fenêtre Inspector pendant les tests, marquez `currentIndex` avec `[WasmSerialized]`. Avant de changer de nœud, vérifiez que les indices `nextDefault`, `choiceAGoto` et `choiceBGoto` sont positifs ou nuls et strictement inférieurs à `nodes.Length`, car un indice hors limites reste sans effet et ne déclenche aucun message.

Pour des embranchements propres à chaque utilisateur, écartez `Player.GetUsername()`, puisque le nom d’utilisateur peut changer. Pour distinguer les sauvegardes des utilisateurs, servez-vous de `Player.GetUserId()`, qui exige l’autorisation `AccessUserIdentity`, ou utilisez simplement `FileStorage`, dont les données sont déjà propres à chaque utilisateur.

## Validateur [#validator]

Collez `VisualNovel.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Comme le dialogue se déroule entièrement en local, le script ne définit aucun événement de jeu.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Audio pour chaque réplique | Ajoutez un champ `AudioClip` à `DialogNode` et lancez sa lecture dans `ShowNode`. |
| Portraits | Ajoutez un champ `Sprite` et affichez le portrait correspondant dans un composant `UnityEngine.UI.Image` dédié. |
| Sauvegarde de la progression | Reprenez le mécanisme de sauvegarde du [jeu à progression passive](idle.md) pour retrouver le dernier nœud affiché d’une session à l’autre. |
| Embranchements selon des indicateurs | Conservez les indicateurs dans un tableau `bool[] flags` et choisissez la destination avec une logique conditionnelle de `goto` dans `TakeChoice`. |
| Texte enrichi | TMP accepte les balises intégrées au texte comme `<color>` / `<b>`. Insérez-les dans le texte du nœud pour mettre certains mots en forme. |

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

Pour ajouter une sauvegarde de la progression, consultez [Stockage de fichiers](../../file-storage.md). La page [Événements](../../events.md) répertorie les événements utilisables à la place des coroutines.
