---
title: Jeu de clics
description: Un jeu de clics solo pour les mondes, dans lequel chaque seuil atteint débloque un objet de la scène.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Un bouton incrémente un compteur. Quand le compteur atteint un seuil configuré, le `GameObject` correspondant devient visible, par exemple un présentoir, une décoration ou une porte. L’état reste local, donc chaque joueur a son propre compteur. Configurez les paliers dans l’Inspector. Le script conserve l’état dans des champs `[WasmSerialized]` et ne rafraîchit l’affichage tête haute que lorsque l’état change.

## Configuration de la scène

Créez un Canvas dans le monde avec deux boutons, « Click » (`onClick` → `OnClicked`) et « Reset » (`onClick` → `OnResetClicked`). Ajoutez deux composants `TextMeshProUGUI` nommés `countLabel` et `hintLabel`.

Placez un composant `Clicker` à la racine du monde, assignez les deux champs TMP et renseignez le tableau `tiers[]` dans l’Inspector. Chaque palier référence un `GameObject` à activer et contient un seuil et un libellé lisible par le joueur. Laissez les GameObjects des paliers désactivés au départ. Le script les active à mesure que le compteur atteint leurs seuils.

## Code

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

Le fichier source est `examples/world/Clicker.cs`.

`Tier` est une structure `[Serializable]` qui contient un `GameObject` et une `string`. Le générateur de code source du CCK produit donc le code de sérialisation correspondant. Déclarez ces types imbriqués `partial` pour que le générateur puisse y ajouter sa partie.

## Conseils et erreurs courantes

Sur `count`, conservez l’attribut `[WasmSerialized]` afin que sa valeur initiale, réglée dans l’Inspector, soit disponible à l’exécution. Configurez les paliers dans l’Inspector pour profiter du glisser-déposer des références, sans créer les entrées par code en jeu.

Modifiez la scène uniquement quand le palier change. Parcourir le tableau des paliers à chaque clic est peu coûteux dans le module invité. Les appels à `SetActive` s’exécutent uniquement quand `newUnlocked` diffère de `unlockedIndex`. Vous effectuez ainsi un appel à `SetActive(...)` par changement de palier. Une interpolation de chaîne par événement suffit, même avec des milliers de clics par seconde. Vous pouvez vous passer d’un `StringBuilder` à chaque clic.

Pour conserver la progression, évitez d’écrire `count` dans `FileStorage` à chaque clic. Enregistrez lors d’une remise à zéro, d’un déblocage ou après un court délai d’inactivité, comme dans l’exemple de [jeu à progression passive](idle.md). Réservez la synchronisation du compteur aux modes multijoueurs. Dans un jeu de clics, la progression est généralement individuelle et le réseau vous obligerait à déterminer qui contrôle le compteur.

## Validateur

Collez `Clicker.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script peut aussi s’exécuter dans un prop, car il n’utilise aucune API réservée aux mondes.

## Pistes d’extension

Pour augmenter le compteur automatiquement au fil du temps, reprenez l’exemple de [jeu à progression passive](idle.md). Pour rendre une amélioration payante, déduisez son coût de `count` quand elle est débloquée et remboursez-le lors d’une remise à zéro. Pour donner un retour sonore, ajoutez un `AudioSource` sur un enfant et jouez un clip dans `OnClicked` (la liaison `AudioSource.Play()` est disponible).

## Code source complet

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
