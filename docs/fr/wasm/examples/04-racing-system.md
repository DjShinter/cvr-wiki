---
title: "04. Course sur plusieurs tours"
description: "Course dans un monde avec des points de passage à franchir dans l’ordre, un compteur de tours, un relevé du meilleur temps au tour, un affichage tête haute et une fonction de remise à zéro."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Dans cet exemple de course sur plusieurs tours, deux comportements se partagent la détection des franchissements et le suivi de la course. À chaque point de passage, le composant `Checkpoint` placé sur le volume de déclenchement s’appuie sur l’événement de jeu `OnPlayerTriggerEnter` pour signaler le passage du joueur local au composant `RaceController`, commun à tout le circuit. Celui-ci vérifie l’ordre de passage, suit le tour en cours, conserve le meilleur temps au tour et actualise l’affichage tête haute réalisé avec TextMeshPro.

## Configuration de la scène dans un monde [#scene-setup-world-context]

1. Dans le monde, créez le GameObject racine `Race` et ajoutez-lui le composant `RaceController`. Sous cette racine, créez les GameObjects enfants `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, etc., à raison d’un par point de passage du circuit. Sur chacun, ajoutez un composant `BoxCollider` ou un autre collider de forme simple avec `Is Trigger = true`, dimensionnez-le pour que le joueur le traverse, puis ajoutez le composant `Checkpoint`. Dans le champ `Race Controller`, indiquez la racine du circuit. Donnez à `Index` la valeur `0` pour la ligne de départ et d’arrivée, puis attribuez les valeurs `1`, `2`, etc., selon l’ordre dans lequel les joueurs franchissent les points de passage au cours d’un tour.

2. Pour l’affichage tête haute, placez un `Canvas` dans le repère du monde à la racine du circuit ou sur un panneau près de la piste. Ajoutez-lui des GameObjects enfants munis de composants `TextMeshProUGUI` pour afficher le numéro du tour, le temps au tour, le meilleur temps au tour et, si nécessaire, un libellé d’état. Associez ces libellés aux champs `lapLabel`, `timeLabel`, `bestLabel` et `statusLabel` du composant `RaceController`. Faites glisser dans `orderedCheckpoints` les composants des points de passage dans l’ordre du parcours, en commençant par celui de la ligne de départ et d’arrivée. Indiquez ensuite le nombre de tours dans `totalLaps` (`3` par défaut).

3. Ajoutez un `CCKWasmProjectDescriptor` sur le GameObject racine du monde.

## Checkpoint [#checkpoint]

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

Un comportement WASM ne reçoit jamais l’événement Unity `OnTriggerEnter(Collider)` pour un collider de joueur. Lorsqu’un collider portant l’étiquette `LocalPlayer` ou `NetworkPlayer` pénètre dans le volume de déclenchement, `WasmRuntimeBehaviour` transmet directement l’événement de jeu `OnPlayerTriggerEnter(Player)` au comportement associé à ce volume, sans passer par l’événement Unity (voir la signature dans [Événements](../events.md)). Puisque chaque comportement reçoit l’événement pour son propre volume, `this.index` suffit à indiquer à `RaceController` quel point a été franchi. Le script retient uniquement les passages du joueur local.

## RaceController [#racecontroller]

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

Pour limiter les écritures dans TextMeshPro, `Update` actualise le libellé du temps seulement lorsque les centièmes de seconde affichés changent.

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
| En course | `expectedIndex` vaut 0 et le joueur franchit le point de passage 0 | Tour terminé | `bestLapTime` est mis à jour si ce tour a été plus rapide |
| Tour terminé | `currentLap` est inférieur à `totalLaps` | En course | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Tour terminé | `currentLap` est égal à `totalLaps` | Course terminée | `raceFinished = true`, `raceActive = false` |

Si le joueur franchit un point de passage hors séquence, le script affiche le message d’état `"Missed checkpoint N -- go back!"` sans réinitialiser le tour. Pour appliquer des règles plus strictes, modifiez `ReportCheckpoint` afin de faire recommencer le tour ou d’en invalider le temps.

## Modèle d’autorisation [#permission-model]

L’hôte transmet `OnPlayerTriggerEnter` au comportement placé sur le volume de déclenchement sans effectuer de contrôle d’accès, et `LocalPlayer.PlayerObject` ne fait pas non plus de vérification. Pour écrire du texte dans TextMeshPro, le libellé doit appartenir au même contenu que le script (portée `Self`). Les libellés du monde remplissent cette condition.

## Chronométrage et validation côté client [#why-this-is-client-local]

Le script appelle `ReportCheckpoint` uniquement pour le joueur local, et chaque client chronomètre sa propre course sans aucune synchronisation. Ce choix laisse au client du joueur le soin de déterminer si celui-ci a franchi le point de passage, ce qui évite d’avoir à régler des questions d’ordre des événements ou d’autorité entre clients.

Pour obtenir un classement multijoueur, envoyez un message `Reliable` avec `WasmScripting.Networking.SendMessage` à la fin du dernier tour pour signaler que le joueur a terminé la course. Rassemblez les messages sur chaque client et affichez le classement dans un autre libellé. La page [Réseau](../networking.md) explique comment envoyer et recevoir ces messages.

## Extensions de l’exemple [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Mode fantôme | Enregistrez `LocalPlayer.CharacterController.GetPosition()` à chaque `FixedUpdate` dans un tampon circulaire pendant un meilleur tour. À la tentative suivante, rejouez la trajectoire avec un GameObject translucide. |
| Compte à rebours | Ajoutez un compte à rebours de départ (3, 2, 1, partez) avant que `raceActive` passe à true, en calculant le temps écoulé avec `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` maintient le joueur sur la grille jusqu’au départ. |
| Temps intermédiaires | Relevez `Time.time - lapStartTime` à chaque point de passage et affichez l’écart `+/-` par rapport au meilleur tour. |
| Bouton pour recommencer | Ajoutez un bouton d’interface dans le repère du monde dont l’événement `OnClick ()` appelle `RaceController.ResetRace()`. |

La section [Événements de script accessibles depuis l’interface avec UnityEvent](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) décrit la redirection que le CCK applique à l’entrée `OnClick ()` du bouton de remise à zéro.
