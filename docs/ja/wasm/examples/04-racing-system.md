---
title: "04：周回レースシステム"
description: "チェックポイントの通過順を判定し、周回数のカウントやベストラップタイムの記録を行うワールド用のレースシステムです。HUD とリセット機能を備えます。"
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

2 種類のビヘイビアーを組み合わせて、ワールドに周回レースを組み込むサンプルです。各チェックポイントのトリガー領域に置いた `Checkpoint` は、ローカルプレイヤーの通過をゲームイベント `OnPlayerTriggerEnter` で検知し、全チェックポイントで共通の `RaceController` に通知します。コントローラーは受け取った通知をもとに通過順を確認し、現在の周回とベストラップタイムを記録して、TMP を使った HUD を更新します。

## シーンの設定（ワールドコンテキスト） [#scene-setup-world-context]

1. ワールド内にコースのルートとなるゲームオブジェクト `Race` を作成して `RaceController` を追加し、その子に `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2` のようにチェックポイントごとのゲームオブジェクトを作成します。それぞれに `BoxCollider` などの基本形状のコライダーを追加し、`Is Trigger = true` に設定して、プレイヤーが中を通過できる大きさに調整します。続いて、各チェックポイントに `Checkpoint` コンポーネントを追加し、`Race Controller` にコースのルートを指定します。`Index` はスタート兼フィニッシュラインを `0` とし、以降は 1 周の通過順に `1`、`2` と割り当てます。

2. HUD 用に、コースのルートかコース脇の看板にワールド空間の `Canvas` を配置し、その子に周回数、タイム、ベストラップタイムを表示する `TextMeshProUGUI` を作成します。必要に応じてステータス表示用のラベルも作成し、用意したラベルを `RaceController` の `lapLabel`、`timeLabel`、`bestLabel`、`statusLabel` にそれぞれ割り当てます。`orderedCheckpoints` には、スタート兼フィニッシュラインを先頭に、各チェックポイントのコンポーネントを通過順にドラッグして登録します。レース全体の周回数は `totalLaps` に設定します。既定値は `3` です。

3. ワールドのルートに `CCKWasmProjectDescriptor` を追加します。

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

WASM ビヘイビアーでは、プレイヤーのコライダーは Unity の `OnTriggerEnter(Collider)` に渡されません。`LocalPlayer` または `NetworkPlayer` タグの付いたコライダーがトリガーに入ると、`WasmRuntimeBehaviour` は Unity のイベントをスキップし、そのトリガー上のビヘイビアーにゲームイベント `OnPlayerTriggerEnter(Player)` を配信します。シグネチャは[イベント](../events.md)に記載しています。ビヘイビアーごとにイベントを受け取るため、`this.index` を `RaceController` に渡すだけで、通過したチェックポイントを伝えられます。このサンプルでは、ローカルプレイヤーが通過した場合に限って通知します。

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

TMP への書き込み回数を抑えるため、`Update` でタイムのラベルを書き換えるのは、100 分の 1 秒単位で見たタイムが変わったときだけです。

## ステートマシン [#the-state-machine]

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

チェックポイントを順番どおりに通過しなかった場合は、ステータスメッセージ（`"Missed checkpoint N -- go back!"`）が表示され、周回はそのまま続きます。ルールを厳しくする場合は、`ReportCheckpoint` を変更し、その周回をリセットするか、ラップタイムを無効にします。

## 権限モデル [#permission-model]

ホストは `OnPlayerTriggerEnter` をトリガー上のビヘイビアーに直接配信し、その際にアクセスチェックは行いません。`LocalPlayer.PlayerObject` を読み取るときもアクセスチェックはありません。TMP のラベルを書き換えるには、スクリプトが属するコンテンツ内（スコープ `Self`）にラベルがある必要があり、同じワールド内のラベルはこの条件を満たします。

## クライアントごとの通過判定と計時 [#why-this-is-client-local]

チェックポイントの通過判定は、通過したプレイヤーのクライアントだけで確定できます。そのため、このサンプルではローカルプレイヤーの通過時だけ `ReportCheckpoint` を呼び出し、各クライアントが個別に計時して、データの同期は行いません。この構成なら、クライアント間でイベントの順序や、どのクライアントが判定を確定するかを調整する必要がありません。

複数のプレイヤーのランキングを表示するには、最終周回を終えた時点で `WasmScripting.Networking.SendMessage` を使い、完走を知らせる `Reliable` メッセージを送信します。各クライアントでそのメッセージを集めれば、別のラベルに結果を表示できます。メッセージの送受信の方法は[ネットワーク通信](../networking.md)で確認できます。

## 拡張例 [#extending-it]

| 追加機能 | 実装方法 |
| --- | --- |
| ゴーストモード | ベストラップ中の `LocalPlayer.CharacterController.GetPosition()` を `FixedUpdate` ごとにリングバッファーに記録し、次の走行で半透明のゴースト用ゲームオブジェクトに再現させます。 |
| カウントダウン | `raceActive` が真になる前に、`Time.time` の差分を使って「3、2、1、GO」のフェーズを追加します。`LocalPlayer.CharacterController.SetImmobilized(true)` で、GO までプレイヤーをスターティンググリッドに固定します。 |
| セクタータイム | 各チェックポイントで `Time.time - lapStartTime` を記録し、自己ベストとの差を `+/-` で表示します。 |
| リスタートボタン | ワールド空間に UI ボタンを置き、`OnClick ()` から `RaceController.ResetRace()` を呼び出します。 |

リスタートボタンの `OnClick ()` に設定した呼び出しがビルド時にどう処理されるかは、[UnityEvent からスクリプトのメソッドを呼び出す設定](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)で確認できます。
