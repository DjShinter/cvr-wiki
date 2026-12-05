---
title: "オーバーライドスロットとレイヤー"
description: "Animator のクリップのオーバーライド名（Emote1..Emote8、ToggleDefault..ToggleState7、LocSitting）、ゲームが参照するレイヤー名の定数、従来のエモートによる手のレイヤーの制御を解説します。"
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

ゲームは、エモート、トグル、着席、死亡アニメーションを処理する際に、アバターの `AnimatorOverrideController` で決められた名前のオーバーライドを探します。また、4 つの Animator レイヤーを名前で参照します。従来のエモートの再生中は、手の動きがエモートのアニメーションと競合しないように、`LeftHand` と `RightHand` のレイヤーのウェイトを `0` にします。

## エモートのスロット

| スロット名 | 既定のクリップ名 | 用途 |
|-----------|-------------------|------|
| `Emote1` | `Wave` | 既定のエモート 1 |
| `Emote2` | `Bow` | 既定のエモート 2 |
| `Emote3` | `Die` | 既定のエモート 3。死亡アニメーションのオーバーライドにも一時的に使われます（後述）。 |
| `Emote4` | `Backflip` | 既定のエモート 4 |
| `Emote5` | `Point` | 既定のエモート 5 |
| `Emote6` | `Sad` | 既定のエモート 6 |
| `Emote7` | `Salute` | 既定のエモート 7 |
| `Emote8` | `Dance` | 既定のエモート 8 |

どちらの列も配列で参照できます。`AvatarAnimatorManager.DefaultEmoteSlotNames` には `AnimatorOverrideController` が検索に使うスロット名が入り、`AvatarAnimatorManager.DefaultEmoteNames` には既定のクリップ名が入ります。

アバターのセットアップ時に、`FindLegacyEmotesAndToggles()` は `_originalOverrides` を調べ、差し替え済みの各スロットについて、差し替え先のクリップ名を `_legacyOverrideEmoteNames` に記録します。メニューは `AvatarAnimatorManager.GetLegacyEmoteNames()` でこの一覧を取得し、エモート名として表示します。クリップに付けた名前がそのままプレイヤーに見えます。

## トグルのスロット

| スロット名 | トグル一覧でのインデックス |
|-----------|----------------------|
| `ToggleDefault` | `0`（Default） |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

トグルのメニューでも、オーバーライド先のクリップ名がラベルになります（`AvatarAnimatorManager.GetLegacyToggleNames()`）。既定のラベルは `Default, State 1..State 7` です。どのスロットを使うかは、整数型の Animator パラメーター `Toggle` で決まります。詳しくは [Animator パラメーター](/avatars/animator-parameters/)を参照してください。

## 特殊なスロット

### `LocSitting`

座席にカスタムの着席アニメーションが設定されている場合、`CVRSeat` はこのスロットを使います。`PlayerSetup.SetSittingAnimation(AnimationClip clip)` は、次のように呼び出します。

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

標準コントローラーには、この名前の既定クリップがありません。このスロットは、オーバーライド先としてのみ使われます。

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降は、座席のカスタム着席アニメーションが全クライアントのアバターの `LocSitting` スロットに設定されるため、ほかのプレイヤーにもそのアニメーションが見えます。座ったままアバターが読み込まれたり切り替わったりした場合も、再度適用されます。
:::

### `Emote3`（死亡アニメーション）

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` は、`Emote3` のオーバーライドを一時的に差し替えて再生し、再生後に元に戻します。

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

`Emote3`（「Die」）に自分のクリップを設定している場合は、死亡アニメーションの再生が終わると、そのクリップに戻ります。死亡アニメーションのクリップ自体は、ワールドから戦闘システムを通じて渡されます。

## Animator レイヤー名の定数

`AvatarDefinitions` では、ゲームが参照する 4 つのレイヤー名を定義しています。

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

ゲームは `Toggles` レイヤーのウェイトを変更しません。この定数は、既定のアバターコントローラーとオーバーライドの処理で使うために用意されています。

## コントローラーのセットアップ

アバターの読み込み時に、`AvatarAnimatorManager.SetupManager` は Animator のコントローラーを確認します。`AnimatorOverrideController` であれば、差し替えていないスロットにゲームの既定のアニメーションを設定します（`CVRAnimatorManager.ReplaceDefaultAnimations`）。ほかの種類のコントローラーは、ゲームの既定のアバターコントローラーに置き換わります。

## 従来のエモートによるレイヤーのウェイト制御

ローカルアバターでは、後段の更新処理のたびに `PlayerBase.LegacyEmoteCheck()` が実行され、`AnimatorManager.IsLegacyEmotePlaying()` の結果を `ApplyEmoteState` に渡します。

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` は、`Locomotion/Emotes` レイヤーで現在再生中のクリップを確認します。`true` を返すのは、クリップ名に `Emote` が含まれるか、オーバーライドされたエモートの名前のいずれかと一致するときです。自作クリップも含め、オーバーライド一覧にあるエモートの再生中は、手のレイヤーが無効になります。

リモートアバターでは、このチェックは実行されません。使用者側のクライアントが移動パケットにエモート再生中かどうかを示す IK の状態を載せ、受信側の各クライアントがその状態を渡して `ApplyEmoteState` を呼び出します。これにより、リモート側の手のレイヤーにも使用者側の状態が反映されます。

手のレイヤーのウェイトを 0 にせずに `Locomotion/Emotes` レイヤーでエモート以外のクリップを使うには、クリップ名に `Emote` を含めず、オーバーライド名とも重複させないでください。クリップ名を変更したときにこの条件を崩しやすいため、別のレイヤーに置くほうが管理しやすくなります。
