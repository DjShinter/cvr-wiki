---
title: Roman visuel / storyboard
description: Un petit moteur de roman visuel pour les mondes, avec du texte qui s’affiche caractère par caractère et deux options à chaque embranchement.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Ce petit moteur gère les dialogues à embranchements pour un roman visuel ou un storyboard dans un monde. Le récit est un tableau de structures `DialogNode` que vous modifiez dans l’Inspector. Chaque nœud contient le nom du personnage qui parle, son texte, le nœud suivant par défaut et le texte de deux choix avec leurs indices de destination. Le script affiche le texte caractère par caractère, puis présente un bouton pour continuer ou un panneau à deux choix, selon ce que définit le nœud en cours. Tout se passe localement dans la scène, sans stockage ni échanges réseau.

## Configuration de la scène

Créez un Canvas dans le monde avec les éléments suivants.

| Élément | Rôle |
| --- | --- |
| `speakerLabel` (TMP) | Nom du personnage qui parle. |
| `textLabel` (TMP) | Texte du dialogue, affiché progressivement. |
| `continuePanel` | Un bouton qui porte le libellé `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Deux boutons avec les libellés `choiceALabel` et `choiceBLabel`, reliés à `OnChoiceAClicked` et `OnChoiceBClicked`. |

Ajoutez un composant `VisualNovel` à la racine du monde et construisez le récit dans son tableau `nodes[]`. Renseignez `speaker` et `text` pour chaque entrée, puis `nextDefault` pour poursuivre le récit de façon linéaire ou `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` pour proposer un embranchement.

## Structure des nœuds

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

Voici quelques exemples de nœuds tels que vous les renseigneriez dans l’Inspector de Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Fonctionnement du script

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

Si le texte est encore en cours d’affichage, `OnAdvanceClicked` affiche le reste d’un coup. Sinon, la méthode passe à `nextDefault`. `OnChoiceAClicked` et `OnChoiceBClicked` passent au nœud dont l’indice est associé au choix. Les trois méthodes sont `public` et portent l’attribut `[ExternallyVisible]`, car les boutons les appellent via des UnityEvents.

Comme `DialogNode` contient des chaînes de caractères, le générateur de code source du CCK produit le code qui le sérialise. Déclarez le type `partial` pour que le générateur puisse le compléter.

Fichier source `examples/world/VisualNovel.cs`.

## Conseils et erreurs courantes

Regroupez tout le dialogue dans un seul tableau `DialogNode[]` dans l’Inspector. Vous évitez ainsi d’analyser le texte en jeu et de lire un fichier à chaque nœud. Charger le dialogue via `FileStorage` en jeu exigerait une autorisation de l’utilisateur et un appel hôte à chaque lecture pour une ressource statique.

Pour afficher le texte progressivement, `Update` calcule le temps écoulé entre l’instant de départ enregistré dans `revealStartTime` et `Time.time`. Le calcul coûte peu et la dérive au cours d’une session a peu d’importance pour le rythme du texte. Les coroutines de Unity nécessitent `StartCoroutine`, qui ne fait pas partie de l’API exposée. `Substring` effectue une allocation par image pendant l’affichage progressif. Cela reste acceptable, mais évitez d’allouer d’autres chaînes en plus.

Marquez `currentIndex` avec `[WasmSerialized]` pour pouvoir choisir le nœud de départ dans l’Inspector pendant les tests. Vérifiez que `nextDefault`, `choiceAGoto` et `choiceBGoto` sont compris dans les limites de `nodes.Length` avant de changer de nœud, car un indice invalide reste sans effet et ne déclenche aucun message.

Si le récit varie selon l’utilisateur, évitez `Player.GetUsername()`, car le nom d’utilisateur peut changer. Pour une sauvegarde par utilisateur, utilisez `Player.GetUserId()` (qui exige l’autorisation `AccessUserIdentity`) ou simplement `FileStorage`, dont les données sont déjà propres à chaque utilisateur.

## Validateur

Collez `VisualNovel.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script ne définit aucun événement de jeu, car tout le dialogue reste local.

## Pistes d’extension

| Extension | Mise en œuvre |
| --- | --- |
| Audio pour chaque réplique | Ajoutez un champ `AudioClip` à `DialogNode` et lancez sa lecture dans `ShowNode`. |
| Portraits | Ajoutez un champ `Sprite` et affichez le portrait correspondant dans un composant `UnityEngine.UI.Image` dédié. |
| Sauvegarde de la progression | Reprenez le mécanisme de sauvegarde du [jeu à progression passive](idle.md) pour retrouver le dernier nœud affiché d’une session à l’autre. |
| Embranchements selon des indicateurs | Conservez les indicateurs dans un tableau `bool[] flags` et choisissez la destination avec une logique conditionnelle de `goto` dans `TakeChoice`. |
| Texte enrichi | TMP accepte les balises intégrées au texte comme `<color>` / `<b>`. Insérez-les dans le texte du nœud pour mettre certains mots en forme. |

## Code source complet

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

## Voir aussi

Consultez [Stockage de fichiers](../../file-storage.md) pour sauvegarder la progression et [Événements](../../events.md) pour connaître les événements que vous pouvez utiliser à la place des coroutines.
