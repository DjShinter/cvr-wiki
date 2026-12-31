---
title: "04：周回レースシステム"
description: "チェックポイントの通過順を判定し、周回数とベストラップタイムを記録するワールド用のレースシステムです。HUD とリセット機能も備えています。"
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

2 つのスクリプトを連携させて、ワールドに周回レースを実装するサンプルです。各チェックポイントのトリガー領域に配置した `Checkpoint` は、ローカルプレイヤーが通過すると通知を送ります。1 つの `RaceController` が通過順の判定、周回数のカウント、計時を担当し、TextMeshPro の HUD を更新します。トリガーに入ったプレイヤーの検出方法と、スクリプト間でメソッドを呼び出す方法を確認できます。

## シーンの設定 [#scene-setup]

1. ワールド内にゲームオブジェクト `Race` を作成し、`RaceController` を追加します。
2. `Checkpoint_Start`、`Checkpoint_1`、`Checkpoint_2` のように、チェックポイントごとに子のゲームオブジェクトを作成します。それぞれに `BoxCollider` などのコライダーを追加し、Is Trigger を有効にして、プレイヤーが通り抜けられる大きさに調整します。さらに `Checkpoint` コンポーネントを追加します。コライダーと `Checkpoint` は同じゲームオブジェクトに配置する必要があります。
3. 各 `Checkpoint` の `Race Controller` に `Race` オブジェクトを設定します。`Index` はスタート兼フィニッシュラインを `0` とし、以降はプレイヤーの通過順に `1`、`2` と割り当てます。
4. コース脇にワールド空間の `Canvas` を配置し、周回数、タイム、ベストラップタイムを表示する `TextMeshProUGUI` のラベルを作成します。必要に応じてステータス表示用のラベルも作成し、`RaceController` の `Lap Label`、`Time Label`、`Best Label`、`Status Label` にそれぞれドラッグして割り当てます。
5. `Ordered Checkpoints` に、スタート兼フィニッシュラインを先頭にしてチェックポイントのコンポーネントを通過順にドラッグします。`Total Laps` にレースの周回数を設定します（既定値は `3`）。

## Checkpoint [#checkpoint]

ワールド用のスクリプトです。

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

WASM スクリプトでは、プレイヤーのコライダーが Unity の `OnTriggerEnter(Collider)` に渡されることはありません。プレイヤーがトリガーに入ると、ゲームはそのゲームオブジェクトのスクリプトで `OnPlayerTriggerEnter(Player)` を呼び出し、入ったプレイヤーを引数に渡します。トリガーから出ると `OnPlayerTriggerExit` を呼び出します（シグネチャは[イベント](../events.md)を参照）。チェックポイントに配置したスクリプトでイベントを受け取るため、`this.index` だけでどのチェックポイントを通過したかを `RaceController` に伝えられます。リモートプレイヤーが通過した場合もイベントが発生するので、ローカルプレイヤー以外の通過は無視します。

`raceController.ReportCheckpoint(index)` は通常の C# のメソッド呼び出しです。1 つのワールド内のスクリプトはすべて同じモジュールにビルドされるため、フィールドで互いの参照を保持し、直接メソッドを呼び出せます。

## RaceController [#racecontroller]

ワールド用のスクリプトです。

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

両方のスクリプトは [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) と [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs) からもダウンロードできます。

`Update` では、100 分の 1 秒単位の表示値が変化した場合だけタイムのラベルを書き換え、テキストへの書き込み回数を抑えます。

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
| 待機中（`raceActive` と `raceFinished` がともに偽） | プレイヤーがチェックポイント 0 を通過 | レース中 | `raceActive = true`、`currentLap = 1`、`expectedIndex = 1`、`lapStartTime = now` |
| レース中 | プレイヤーが次に通過すべきチェックポイント（1 から N-1）を通過 | レース中 | `expectedIndex` が次に進みます。 |
| レース中 | `expectedIndex` が 0 のときにプレイヤーがチェックポイント 0 を通過 | 周回完了 | 今回のラップタイムが短ければ `bestLapTime` を更新します。 |
| 周回完了 | `currentLap` が `totalLaps` 未満 | レース中 | `currentLap++`、`lapStartTime = now`、`expectedIndex = 1` |
| 周回完了 | `currentLap` が `totalLaps` と等しい | レース終了 | `raceFinished = true`、`raceActive = false` |

通過順が違うとステータスメッセージ（`"Missed checkpoint N -- go back!"`）が表示されますが、周回はリセットされません。ルールを厳しくする場合は、`ReportCheckpoint` を変更して周回をリセットするか、ラップタイムを無効にします。

## クライアントごとの通過判定と計時 [#why-this-is-client-local]

各クライアントは 2 つのスクリプトを個別に実行し、ローカルプレイヤーの通過だけを通知して独自に計時します。データの同期は意図的に行いません。チェックポイントを通過した正確な時刻が分かるのは、そのプレイヤーのクライアントだけです。この構成なら、イベントの順序や更新権限をクライアント間で調整する必要がありません。

全員で共有するランキングを作る場合は、最終周回を終えた時点で `Networking.SendMessage` と `SendType.Reliable` を使い、完走を知らせるメッセージを送信します。各クライアントでメッセージを集め、別のラベルに結果を表示します。送受信の方法は[ネットワーク通信](../networking.md)、簡単な実装例は[06：ネットワーク同期カウンター](06-networked-counter.md)で確認できます。

## 動作するコンテンツ [#where-it-works]

ワールドでのレースを想定しています。トリガーイベントはプロップでも利用できますが、HUD のラベルを書き換えられるのはスクリプトが属するコンテンツ内にあるラベルに限られます。また、後述のカウントダウンのように `LocalPlayer.CharacterController` で変更を加えても、そのクライアントのプレイヤーにしか影響しません。

## 動作確認 [#test-it]

CCK のビルドパネルで Build & Test を実行します。ゲーム内でスタートラインを通過すると、周回数の表示が `Lap 1 / 3` に変わり、計時が始まります。チェックポイントを順に通過し、再びスタートラインを通ると 1 周が完了します。途中のチェックポイントをわざと飛ばすと「Missed checkpoint」のメッセージを確認できます。何も反応しない場合は、各チェックポイントのコライダーで Is Trigger が有効になっているか、同じゲームオブジェクトに `Checkpoint` が配置されているかを確認します。[ゲームログ](/logs/)に例外が記録されていないかも確認します。

## 拡張例 [#extending-it]

| 追加機能 | 実装方法 |
| --- | --- |
| ゴーストモード | ベストラップの走行中に `LocalPlayer.CharacterController.GetPosition()` を `FixedUpdate` ごとにリングバッファーに記録し、次の走行時に半透明のゴースト用ゲームオブジェクトで再生します。 |
| カウントダウン | `raceActive` が真になる前に、`Time.time` の差分を使って「3、2、1、GO」の段階を設けます。`LocalPlayer.CharacterController.SetImmobilized(true)` で GO までスターティンググリッド上のプレイヤーの移動を固定します。 |
| セクタータイム | 各チェックポイントで `Time.time - lapStartTime` を記録し、自己ベストとの差を `+/-` で表示します。 |
| リスタートボタン | ワールド空間の UI ボタンを用意し、On Click () から `RaceController.ResetRace()` を呼び出します。 |

リスタートボタンから呼び出すメソッドの要件は、[UnityEvent からスクリプトのメソッドを呼び出す設定](../events.md#calling-your-methods-from-unity-events)で確認できます。
