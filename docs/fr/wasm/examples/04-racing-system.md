---
title: "04. Course sur plusieurs tours"
description: "Course dans un monde : points de passage ordonnés, compteur de tours, relevé du meilleur temps au tour, affichage tête haute et remise à zéro."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Cet exemple de course sur plusieurs tours dans un monde repose sur deux scripts complémentaires. À chaque point de passage, un script `Checkpoint` placé sur le volume de déclenchement signale le franchissement par le joueur local. Un seul script `RaceController` vérifie l’ordre de passage, compte les tours, les chronomètre et actualise un affichage tête haute réalisé avec TextMeshPro. L’exemple montre comment détecter les joueurs dans un volume de déclenchement et appeler un script depuis un autre.

## Configuration de la scène [#scene-setup]

1. Créez un GameObject `Race` dans le monde et ajoutez-lui le composant `RaceController`.
2. Créez sous celui-ci un GameObject enfant par point de passage, par exemple `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Sur chacun, ajoutez un composant `BoxCollider` (ou un autre collider), cochez Is Trigger, dimensionnez le volume pour que le joueur le traverse et ajoutez le composant `Checkpoint`. Le collider et le composant `Checkpoint` doivent se trouver sur le même GameObject.
3. Sur chaque composant `Checkpoint`, associez le champ `Race Controller` à l’objet `Race` et donnez à `Index` la valeur `0` pour la ligne de départ et d’arrivée, puis `1`, `2`, etc., dans l’ordre de passage des joueurs.
4. Ajoutez un `Canvas` dans le repère du monde près de la piste, avec des libellés `TextMeshProUGUI` pour le numéro du tour, le temps au tour, le meilleur temps au tour et, éventuellement, un message d’état. Faites-les glisser dans les champs `Lap Label`, `Time Label`, `Best Label` et `Status Label` du composant `RaceController`.
5. Renseignez `Ordered Checkpoints` en y faisant glisser les composants des points de passage dans l’ordre du parcours, en commençant par la ligne de départ et d’arrivée, puis indiquez le nombre de tours dans `Total Laps` (`3` par défaut).

## Checkpoint [#checkpoint]

Ce script est destiné aux mondes.

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

Les colliders de joueurs ne déclenchent jamais l’événement Unity `OnTriggerEnter(Collider)` dans un script WASM. Lorsqu’un joueur entre dans un volume de déclenchement, le jeu appelle `OnPlayerTriggerEnter(Player)` sur les scripts du GameObject concerné en leur passant le joueur entré dans le volume, puis `OnPlayerTriggerExit` à sa sortie (voir les signatures dans [Événements](../events.md)). Comme le script reçoit l’événement pour son propre point de passage, `this.index` suffit à indiquer à `RaceController` quel point a été franchi. Les passages des joueurs distants déclenchent aussi l’événement. Le script retient donc uniquement ceux du joueur local.

`raceController.ReportCheckpoint(index)` est un simple appel en C# standard. Tous les scripts d’un même monde sont compilés dans le même module. Ils peuvent ainsi conserver des références les uns vers les autres dans leurs champs et appeler directement leurs méthodes respectives.

## RaceController [#racecontroller]

Ce script est destiné aux mondes.

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

Les deux scripts sont aussi disponibles au téléchargement, [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) et [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

Pour limiter les écritures de texte, `Update` actualise le libellé du temps uniquement lorsque les centièmes de seconde affichés changent.

## Machine à états [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| État de départ | Déclencheur | État d’arrivée | Modifications |
| --- | --- | --- | --- |
| En attente (`raceActive` et `raceFinished` à false) | Le joueur franchit le point de passage 0 | En course | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| En course | Le joueur franchit le point de passage attendu (de 1 à N-1) | En course | `expectedIndex` passe au point suivant |
| En course | `expectedIndex` vaut 0 et le joueur franchit le point de passage 0 | Tour terminé | `bestLapTime` est actualisé si ce tour a été plus rapide |
| Tour terminé | `currentLap` est inférieur à `totalLaps` | En course | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Tour terminé | `currentLap` est égal à `totalLaps` | Course terminée | `raceFinished = true`, `raceActive = false` |

Un point de passage franchi dans le désordre entraîne l’affichage d’un message d’état (`"Missed checkpoint N -- go back!"`), sans remise à zéro du tour. Pour appliquer des règles plus strictes, modifiez `ReportCheckpoint` afin de faire recommencer le tour ou d’en invalider le temps.

## Chronométrage côté client [#why-this-is-client-local]

Chaque client exécute sa propre copie des deux scripts, relève uniquement les passages de son joueur et dispose de son propre chronomètre. Aucune donnée de course n’est synchronisée. Ce choix repose sur le fait que seul le client du joueur connaît avec certitude le moment où ce dernier franchit un point de passage. Il évite les problèmes d’ordre des événements et d’attribution de l’autorité.

Pour établir un classement commun à tous les joueurs, envoyez à la fin du dernier tour un message signalant que le joueur a terminé la course avec `Networking.SendMessage` et `SendType.Reliable`. Recueillez ces messages sur chaque client et affichez le résultat dans un autre libellé. La page [Réseau](../networking.md) décrit l’envoi et la réception des messages, et [06. Compteur synchronisé sur le réseau](06-networked-counter.md) en donne un exemple simple.

## Compatibilité [#where-it-works]

La course est conçue pour un monde. Les événements de déclenchement fonctionnent aussi dans un prop, mais le script peut modifier uniquement les libellés d’affichage de son propre contenu. Les modifications apportées à `LocalPlayer.CharacterController`, comme dans le compte à rebours proposé plus bas, concernent uniquement le joueur local.

## Test en jeu [#test-it]

Utilisez Build & Test dans l’outil de compilation du CCK. En jeu, franchissez la ligne de départ. Le libellé du tour affiche alors `Lap 1 / 3` et le chronomètre démarre. Passez les points dans l’ordre, puis franchissez à nouveau la ligne de départ pour terminer un tour. Sautez volontairement un point de passage pour voir le message « Missed checkpoint ». Si rien ne se passe, vérifiez que l’option Is Trigger est cochée sur chaque collider et que celui-ci se trouve sur le même GameObject que son composant `Checkpoint`. Recherchez également les exceptions dans le journal du jeu ([Journaux du jeu](/logs/)).

## Extensions de l’exemple [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Mode fantôme | Enregistrez `LocalPlayer.CharacterController.GetPosition()` à chaque `FixedUpdate` dans un tampon circulaire pendant un meilleur tour. Rejouez cette trajectoire à la tentative suivante avec un GameObject fantôme translucide. |
| Compte à rebours | Ajoutez un compte à rebours de départ (3, 2, 1, partez) avant que `raceActive` passe à true, en calculant le temps écoulé à partir de `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` immobilise le joueur sur la grille jusqu’au départ. |
| Temps intermédiaires | Relevez `Time.time - lapStartTime` à chaque point de passage et affichez l’écart `+/-` par rapport au meilleur parcours. |
| Bouton de redémarrage | Ajoutez un bouton d’interface dans le repère du monde dont l’événement On Click () appelle `RaceController.ResetRace()`. |

Pour configurer le bouton de redémarrage, la section [Association d’un UnityEvent à une méthode de script](../events.md#calling-your-methods-from-unity-events) précise les conditions que la méthode doit remplir.
