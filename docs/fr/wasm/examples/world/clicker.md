---
title: Jeu de clics
description: Un jeu de clics solo pour les mondes dans lequel des objets de la scène se débloquent lorsque le compteur atteint certains seuils.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Ce jeu de clics solo est conçu pour un monde. Un bouton incrémente le compteur et, chaque fois que celui-ci atteint un seuil prédéfini, le `GameObject` correspondant devient visible (un piédestal, une décoration ou une porte). Tout l’état reste local, sans échange réseau, de sorte que chaque joueur dispose de son propre compteur. Le tableau des paliers se configure dans l’Inspector, l’état du script est conservé dans des champs et l’affichage tête haute se met à jour uniquement lorsque cet état change. Le script n’utilise aucune API réservée aux mondes et fonctionne donc aussi dans un prop.

## Configuration de la scène [#scene-setup]

1. Créez un Canvas en mode World Space avec deux boutons, Click et Reset, et deux libellés `TextMeshProUGUI` pour le compteur et l’indication du prochain objectif.
2. Ajoutez un composant `Clicker` à un GameObject du monde et faites glisser les libellés dans les champs `Count Label` et `Hint Label`.
3. Configurez l’événement On Click () du bouton Click pour appeler `OnClicked` et celui du bouton Reset pour appeler `OnResetClicked`.
4. Renseignez le tableau `Tiers`. Chaque palier contient un seuil `Threshold`, un GameObject `Unlock` à afficher et un champ `Label` pour le texte indicatif.
5. Désactivez les GameObjects associés aux paliers. Le script les réactive à mesure que le compteur atteint leurs seuils respectifs.

## Code [#code]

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

Le script est également disponible en téléchargement sous le nom [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` est une structure `[Serializable]` dont le CCK génère le code d’enregistrement des valeurs configurées dans l’Inspector. Déclarez donc ces types imbriqués `partial`, comme le comportement lui-même. Sans `partial`, le script compile toujours, mais aucun code d’enregistrement n’est généré pour la structure. Dès que `Tiers` contient une entrée, la compilation du CCK s’interrompt avec une `InvalidCastException` lors de l’enregistrement des valeurs de l’Inspector.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

`count` commence à `0` à chaque chargement. Pour définir une valeur initiale dans l’Inspector, déclarez-le sous la forme `[SerializeField] private int count;`, car Unity n’affiche pas les champs privés portant l’attribut `[WasmSerialized]`. Configurez les paliers dans l’Inspector. L’intérêt du tableau est précisément de pouvoir renseigner ses références par glisser-déposer, sans les créer par code à l’exécution.

Limitez les modifications de la scène aux changements de palier. Le parcours du tableau à chaque clic est peu coûteux et les appels à `SetActive` ont lieu uniquement lorsque `newUnlocked` diffère de `unlockedIndex`. Il y a donc un appel à `SetActive(...)` par changement de palier plutôt qu’à chaque clic. Un `StringBuilder` à chaque clic est également superflu. Une interpolation de chaîne par événement suffit, même à plusieurs milliers de clics par seconde.

Pour conserver la progression, enregistrez `count` avec `FileStorage` lors d’une remise à zéro, d’un déblocage ou après un court délai d’inactivité, comme dans le [jeu à progression passive](idle.md). Évitez d’écrire à chaque clic. En dehors d’un mode multijoueur, gardez le compteur local. La progression d’un jeu de clics est généralement individuelle et sa synchronisation sur le réseau soulève des questions de propriété.

## Essai en jeu [#test-it]

Lancez Build & Test dans l’outil de compilation du CCK. Cliquez jusqu’à dépasser le premier seuil et vérifiez que l’objet du premier palier apparaît et que l’indication passe au suivant. Appuyez sur Reset pour tout masquer de nouveau. Le compteur repart de zéro à chaque chargement, puisque rien n’est enregistré.

## Validateur [#validator]

Collez `Clicker.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script n’utilise aucune API réservée aux mondes et pourrait donc également s’exécuter dans un prop.

## Pistes d’extension [#extending-it]

Un compteur qui augmente automatiquement avec le temps reprend le principe du [jeu à progression passive](idle.md). Pour rendre les améliorations payantes, déduisez leur coût de `count` lorsqu’elles se débloquent, puis remboursez-le à la remise à zéro. Pour accompagner les clics d’un son, ajoutez un composant `AudioSource` sur un GameObject enfant et lancez la lecture d’un clip dans `OnClicked` (la méthode `AudioSource.Play()` est accessible).

## Code source complet [#full-source]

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
