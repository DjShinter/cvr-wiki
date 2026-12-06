---
title: Jeu de clics
description: Dans ce jeu de clics solo pour les mondes, les clics s’accumulent et débloquent des objets de la scène à mesure que le compteur franchit les seuils fixés.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Chaque clic sur le bouton fait avancer le compteur. Lorsqu’un seuil est atteint, le `GameObject` associé devient visible, qu’il s’agisse d’un présentoir, d’une décoration ou d’une porte. Comme le script n’échange aucune donnée sur le réseau, chaque joueur a son propre compteur. Le tableau des paliers se configure dans l’Inspector, et le script conserve son état dans des champs `[WasmSerialized]`. L’affichage tête haute se met à jour uniquement lorsque cet état change.

## Configuration de la scène [#scene-setup]

Sur un Canvas dans le monde, créez deux boutons intitulés « Cliquer » (`onClick` → `OnClicked`) et « Réinitialiser » (`onClick` → `OnResetClicked`), ainsi que deux composants `TextMeshProUGUI` nommés `countLabel` et `hintLabel`.

Ajoutez un composant `Clicker` à la racine du monde et affectez les deux composants TMP aux champs correspondants. Dans l’Inspector, renseignez le tableau `tiers[]` avec, pour chaque palier, le `GameObject` à activer, le seuil à atteindre et le libellé destiné au joueur. Désactivez ces GameObjects au départ pour que le script les active à mesure que le compteur atteint les seuils correspondants.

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

Le code figure dans `examples/world/Clicker.cs`.

Comme `Tier` est une structure `[Serializable]` qui contient un `GameObject` et une `string`, le générateur de code source du CCK produit le code nécessaire à sa sérialisation. Déclarez ces types imbriqués `partial` pour que la partie générée puisse compléter leur déclaration.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Conservez l’attribut de sérialisation sur `count` (`[WasmSerialized]`) afin que le script retrouve à l’exécution la valeur de départ définie dans l’Inspector. L’intérêt du tableau des paliers tient au glisser-déposer des références. Renseignez-le donc dans l’Inspector et laissez le script utiliser les entrées déjà configurées.

Limitez les modifications de la scène aux changements de palier. À chaque clic, le module invité parcourt le tableau à peu de frais et le script appelle `SetActive` uniquement lorsque `newUnlocked` diffère de `unlockedIndex`. Chaque objet renseigné dans le tableau reçoit donc un appel à `SetActive(...)` au changement de palier. L’affichage peut également se passer d’un `StringBuilder` à chaque clic, puisqu’une interpolation de chaîne par événement suffit, même à plusieurs milliers de clics par seconde.

Pour conserver la progression, enregistrez `count` avec `FileStorage` à la remise à zéro, au déblocage d’un objet ou après un court délai d’inactivité, sans écrire à chaque clic. Cette technique est illustrée dans le [jeu à progression passive](idle.md). En dehors d’un mode multijoueur, gardez le compteur local. La progression d’un jeu de clics est généralement individuelle, et une synchronisation sur le réseau impose de déterminer qui contrôle le compteur.

## Validateur [#validator]

Dans le [validateur](../../validator.mdx), sélectionnez le contexte **World** et collez le contenu de `Clicker.cs`. Le script peut aussi s’exécuter dans un prop puisqu’il se limite aux API communes aux deux contextes.

## Pistes d’extension [#extending-it]

Un compteur qui augmente automatiquement avec le temps reprend le principe du [jeu à progression passive](idle.md). Pour rendre une amélioration payante, déduisez son coût de `count` au moment de la débloquer, puis remboursez-le à la remise à zéro. Pour signaler le clic par un son, ajoutez un composant `AudioSource` à un GameObject enfant et lancez la lecture d’un clip dans `OnClicked` à l’aide de la liaison `AudioSource.Play()`.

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
