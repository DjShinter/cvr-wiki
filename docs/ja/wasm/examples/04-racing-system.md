---
title: "04：周回レースシステム"
description: "順番に通過するチェックポイント、周回カウンター、ベストラップの記録、HUD、リセット機能を備えたワールド用のレースシステムです。"
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

２つのビヘイビアーを組み合わせて、ワールドで周回レースを行うサンプルです。各チェックポイントのトリガー領域に `Checkpoint` を配置し、ローカルプレイヤーが通過すると、ゲームイベント `OnPlayerTriggerEnter` を使って１つの `RaceController` に通知します。コントローラーは通過順を確認し、現在の周回とベストラップタイムを記録して、TMP の HUD を更新します。

## シーンの設定（ワールドコンテキスト）

1. コースの階層を作ります。ワールド内にルートとなるゲームオブジェクト `Race` を作成し、`RaceController` を追加してください。その子に `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2` のように、チェックポイントごとにゲームオブジェクトを１つ作ってください。各ゲームオブジェクトに `BoxCollider` などの基本形状のコライダーを追加し、`Is Trigger = true` にして、プレイヤーが中を通過できる大きさに調整してください。続いて `Checkpoint` コンポーネントを追加してください。`Race Controller` にルートを指定し、`Index` はスタート兼フィニッシュラインを `0` として、１周の通過順に `1`、`2` と設定してください。

2. HUD を追加します。コースのルートかコース脇の看板に、ワールド空間の `Canvas` を配置してください。その子に周回数、タイム、ベストラップ用の `TextMeshProUGUI` を作り、必要に応じてステータス表示も追加してください。それぞれを `RaceController` の `lapLabel`、`timeLabel`、`bestLabel`、`statusLabel` に割り当ててください。`orderedCheckpoints` には、スタート兼フィニッシュラインを先頭にして、チェックポイントのコンポーネントを通過順にドラッグしてください。`totalLaps` で周回数を設定してください（既定値は `3` です）。

3. ワールドのルートに `CCKWasmProjectDescriptor` を追加してください。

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

WASM ビヘイビアーでは、プレイヤーのコライダーは Unity の `OnTriggerEnter(Collider)` に渡りません。`LocalPlayer` または `NetworkPlayer` タグの付いたコライダーがトリガーに入ると、`WasmRuntimeBehaviour` は Unity のイベントをスキップし、そのビヘイビアーのゲームイベント `OnPlayerTriggerEnter(Player)` に処理を渡します（シグネチャは[イベント](../events.md)を参照）。イベントはビヘイビアーごとに届くため、`this.index` を渡すだけで `RaceController` に通過したチェックポイントを伝えられます。スクリプトはローカルプレイヤーの通過だけを処理します。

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

`Update` は、表示する百分の１秒の値が変わったときだけタイムのラベルを書き換え、TMP への書き込み回数を抑えます。

## ステートマシン

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| 遷移元 | トリガー | 遷移先 | 変更内容 |
| --- | --- | --- | --- |
| 待機中（`raceActive` と `raceFinished` がどちらも偽） | プレイヤーがチェックポイント 0 を通過する | レース中 | `raceActive = true`、`currentLap = 1`、`expectedIndex = 1`、`lapStartTime = now` |
| レース中 | プレイヤーが次に通過すべきチェックポイント（1 から N-1）を通過する | レース中 | `expectedIndex` が次に進みます。 |
| レース中 | `expectedIndex` が 0 のときに、プレイヤーがチェックポイント 0 を通過する | 周回完了 | 今回のラップが速ければ `bestLapTime` が更新されます。 |
| 周回完了 | `currentLap` が `totalLaps` 未満 | レース中 | `currentLap++`、`lapStartTime = now`、`expectedIndex = 1` |
| 周回完了 | `currentLap` が `totalLaps` と等しい | レース終了 | `raceFinished = true`、`raceActive = false` |

通過順を間違えるとステータスメッセージ（`"Missed checkpoint N -- go back!"`）が表示されますが、周回はリセットされません。ルールを厳しくするなら、`ReportCheckpoint` を変更して周回をリセットするか、ラップタイムを無効にしてください。

## 権限モデル

ホストはアクセスチェックを行わず、`OnPlayerTriggerEnter` をトリガー上のビヘイビアーに直接配信します。`LocalPlayer.PlayerObject` もアクセスチェックを行いません。TMP のテキストに書き込むには、ラベルが自分のコンテンツ内（スコープ `Self`）にある必要があります。同じワールド内のラベルなら、この条件を満たします。

## クライアント内で処理を完結させる理由

`ReportCheckpoint` が呼ばれるのはローカルプレイヤーの通過時だけです。各クライアントは個別にタイムを計測し、同期は行いません。チェックポイントを通過したかどうかはプレイヤー自身のクライアントで確定するため、クライアント間でイベントの順序や判定の決定権を調整する必要がありません。

マルチプレイヤーのランキングを作るなら、最終ラップを終えたときに、`WasmScripting.Networking.SendMessage` で完走を知らせる `Reliable` メッセージを送ってください。各クライアントでメッセージを集め、別のラベルに結果を表示します。送受信の方法は[ネットワーク通信](../networking.md)を参照してください。

## 機能を追加する

| 追加機能 | 実装方法 |
| --- | --- |
| ゴーストモード | ベストラップ中の `LocalPlayer.CharacterController.GetPosition()` を `FixedUpdate` ごとにリングバッファーに記録し、次の走行で半透明のゴースト用ゲームオブジェクトに再現させます。 |
| カウントダウン | `raceActive` が真になる前に、`Time.time` の差分を使って「3、2、1、GO」のフェーズを追加します。`LocalPlayer.CharacterController.SetImmobilized(true)` で、GO までプレイヤーをスターティンググリッドに固定します。 |
| セクタータイム | 各チェックポイントで `Time.time - lapStartTime` を記録し、自己ベストとの差を `+/-` で表示します。 |
| リスタートボタン | ワールド空間に UI ボタンを置き、`OnClick ()` から `RaceController.ResetRace()` を呼び出します。 |

リスタートボタンの `OnClick ()` の設定がビルド時にどう処理されるかは、[UnityEvent からスクリプトのメソッドを呼び出す方法](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)を参照してください。
