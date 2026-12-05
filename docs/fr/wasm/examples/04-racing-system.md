---
title: "04. Course sur plusieurs tours"
description: "Une course dans un monde, avec des points de passage à franchir dans l’ordre, un compteur de tours, un suivi du meilleur temps au tour, un HUD et une remise à zéro."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Cette course sur plusieurs tours repose sur deux comportements. Un `Checkpoint` placé sur le volume de déclenchement de chaque point de passage utilise l’événement de jeu `OnPlayerTriggerEnter` pour signaler le passage du joueur local à un `RaceController` unique. Le contrôleur vérifie l’ordre de passage, suit le tour en cours et le meilleur temps au tour, puis met à jour le HUD TextMeshPro.

## Configuration de la scène (contexte de monde)

1. Construisez la hiérarchie du circuit. Créez un GameObject racine `Race` dans le monde et ajoutez-lui `RaceController`. Créez des GameObjects enfants `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, etc., à raison d’un par point de passage sur le circuit. Sur chaque GameObject de point de passage, ajoutez un `BoxCollider` (ou un autre collider de forme simple) avec `Is Trigger = true`. Donnez-lui des dimensions qui permettent au joueur de le traverser, puis ajoutez le composant `Checkpoint`. Réglez `Race Controller` sur la racine et `Index` sur `0` pour la ligne de départ et d’arrivée, puis sur `1`, `2`, etc., dans l’ordre de passage des joueurs pendant un tour.

2. Ajoutez le HUD. Placez un `Canvas` dans le repère du monde à la racine du circuit (ou sur un panneau près de la piste). Ajoutez des enfants `TextMeshProUGUI` pour le tour, le temps au tour et le meilleur temps, avec un libellé d’état facultatif. Reliez-les à `lapLabel`, `timeLabel`, `bestLabel` et `statusLabel` sur le `RaceController`. Remplissez `orderedCheckpoints` en faisant glisser les composants des points de passage dans l’ordre de la course, en commençant par la ligne de départ et d’arrivée, puis réglez `totalLaps` (`3` par défaut).

3. Placez un `CCKWasmProjectDescriptor` à la racine du monde.

## Checkpoint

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

Dans un comportement WASM, les colliders des joueurs ne déclenchent jamais l’événement Unity `OnTriggerEnter(Collider)`. Lorsqu’un collider portant l’étiquette `LocalPlayer` ou `NetworkPlayer` entre dans le volume de déclenchement, `WasmRuntimeBehaviour` transmet directement l’événement de jeu `OnPlayerTriggerEnter(Player)` au comportement concerné sans passer par l’événement Unity (voir la signature dans [Événements](../events.md)). Comme l’événement est envoyé à chaque comportement concerné, `this.index` suffit pour indiquer à `RaceController` quel point a été franchi. Le script ne retient que les passages du joueur local.

## RaceController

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

Pour limiter les écritures dans TextMeshPro, `Update` actualise le libellé du temps uniquement lorsque les centièmes affichés changent.

## Machine à états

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

Si le joueur franchit un point dans le désordre, le script affiche un message d’état (`"Missed checkpoint N -- go back!"`) et laisse le tour en cours. Pour des règles plus strictes, modifiez `ReportCheckpoint` pour remettre le tour à zéro ou invalider son temps.

## Modèle d’autorisation

L’hôte transmet `OnPlayerTriggerEnter` directement au comportement placé sur le déclencheur sans contrôle d’accès. `LocalPlayer.PlayerObject` n’en effectue pas non plus. Pour modifier du texte dans TextMeshPro, le libellé doit faire partie de votre propre contenu (portée `Self`). Les libellés du monde répondent à cette condition.

## Pourquoi la course reste côté client

`ReportCheckpoint` est appelé uniquement pour le joueur local. Chaque client fait tourner son propre chronomètre sans l’envoyer aux autres. C’est le client du joueur qui fait foi pour déterminer si ce joueur a franchi un point. Il n’y a donc aucun problème d’ordre des événements ou d’autorité à résoudre entre clients.

Pour créer un classement multijoueur, envoyez un message `Reliable` de fin de course avec `WasmScripting.Networking.SendMessage` au dernier tour. Sur chaque client, rassemblez les messages reçus et affichez le classement dans un autre libellé. La page [Réseau](../networking.md) décrit l’envoi et la réception.

## Pour aller plus loin

| Extension | Mise en œuvre |
| --- | --- |
| Mode fantôme | Enregistrez `LocalPlayer.CharacterController.GetPosition()` à chaque `FixedUpdate` dans un tampon circulaire pendant un meilleur tour. À la tentative suivante, rejouez la trajectoire avec un GameObject translucide. |
| Compte à rebours | Ajoutez un compte à rebours de départ (3, 2, 1, partez) avant que `raceActive` passe à true, en calculant le temps écoulé avec `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` maintient le joueur sur la grille jusqu’au départ. |
| Temps intermédiaires | Relevez `Time.time - lapStartTime` à chaque point de passage et affichez l’écart `+/-` par rapport au meilleur tour. |
| Bouton pour recommencer | Ajoutez un bouton d’interface dans le repère du monde dont l’événement `OnClick ()` appelle `RaceController.ResetRace()`. |

Pour le bouton de redémarrage, la section [Relier un UnityEvent à une méthode de script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) explique ce que la compilation fait de l’entrée `OnClick ()`.
