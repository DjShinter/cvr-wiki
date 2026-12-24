---
title: "オーバーライドスロットとレイヤー"
description: "Animator のオーバーライドスロット名（Emote1..Emote8、ToggleDefault..ToggleState7、LocSitting）とレイヤー名の定数、従来のエモート再生中の手のレイヤー制御を解説します。"
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

エモートやトグル、着席・死亡アニメーションに使うクリップは、ゲームがアバターの `AnimatorOverrideController` から所定のスロット名で探します。ゲームは Animator の 4 つのレイヤーも名前で参照し、従来のエモートの再生中は、手の動きとエモートが競合しないように `LeftHand` と `RightHand` のウェイトを `0` にします。

## エモートスロット [#emote-slots]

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

表のスロット名と既定のクリップ名は、それぞれ配列で参照できます。`AvatarAnimatorManager.DefaultEmoteSlotNames` に入っているのは `AnimatorOverrideController` が検索に使うスロット名で、`AvatarAnimatorManager.DefaultEmoteNames` に入っているのは既定のクリップ名です。

アバターのセットアップ時に `FindLegacyEmotesAndToggles()` が `_originalOverrides` を調べ、差し替えに使われたクリップの名前をスロットごとに `_legacyOverrideEmoteNames` に記録します。メニューは `AvatarAnimatorManager.GetLegacyEmoteNames()` でその一覧を取得するため、クリップに付けた名前がそのままエモート名としてプレイヤーに表示されます。

## トグルスロット [#toggle-slots]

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

トグルのメニューでも、`AvatarAnimatorManager.GetLegacyToggleNames()` が取得した差し替え後のクリップ名をラベルに使い、既定のラベルは `Default, State 1..State 7` です。有効になるスロットは、整数型の Animator パラメーター `Toggle` の値で決まります。値の詳細は [Animator パラメーター](/avatars/animator-parameters/)で確認できます。

## 特殊用途のスロット [#special-slots]

### `LocSitting` [#locsitting]

座席にカスタムの着席アニメーション（`overrideAnimation`）が設定されていると、`CVRSeat` はこのスロットを使います。プレイヤーが座っている座席が変わると、`PlayerBase.SetSeat` が次のように適用します。

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

アバターを使用しているプレイヤーと、ほかのプレイヤーの両方のクライアントでこの処理が実行されるため、着席アニメーションはほかのプレイヤーにも見えます。リモートクライアントは、着席フラグと、着席中のプレイヤーが追従している移動親から座席を特定します。着席したままアバターが読み込まれたり切り替わったりした場合も、クリップが再適用されます。2026.4.0 より前は、アバターを使用しているプレイヤーのクライアントでのみ、座席のアニメーションが適用されていました。

標準コントローラーにはこの名前の既定クリップがなく、このスロットはオーバーライド先としてのみ使われます。

### `Emote3`（死亡アニメーション） [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` は、`Emote3` のクリップを一時的に死亡アニメーションへ差し替え、再生が終わると元のオーバーライドに戻します。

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

`Emote3`（「Die」）をカスタムクリップに差し替えている場合は、死亡アニメーションの再生後にそのクリップが復元されます。死亡アニメーション用のクリップの供給元はワールドで、戦闘システムを介してアバターに渡されます。

## Animator レイヤー名の定数 [#animator-layer-name-constants]

ゲームが名前で参照する 4 つのレイヤーについて、`AvatarDefinitions` には次の定数があります。

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

ゲームが `Toggles` レイヤーのウェイトを変更することはありません。この定数は、既定のアバターコントローラーとクリップのオーバーライド用に定義されています。

## コントローラーのセットアップ [#controller-setup]

アバターを読み込むと、`AvatarAnimatorManager.SetupManager` が Animator のコントローラーを確認します。`AnimatorOverrideController` なら `CVRAnimatorManager.ReplaceDefaultAnimations` を呼び出し、差し替えが指定されていないスロットにゲームの既定のアニメーションを設定します。それ以外のコントローラーは、ゲームの既定のアバターコントローラーに置き換えます。

## 従来のエモートによるレイヤーのウェイト制御 [#legacy-emote-layer-weight-gating]

ローカルアバターでは、各フレームの後段の更新処理で `PlayerBase.LegacyEmoteCheck()` が `AnimatorManager.IsLegacyEmotePlaying()` を呼び出し、その結果を `ApplyEmoteState` に渡します。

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

`IsLegacyEmotePlaying()` は `Locomotion/Emotes` レイヤーで再生中のクリップを調べ、従来のエモートに該当すれば `true` を返します。該当するのは、クリップ名に `Emote` が含まれるか、差し替え後のエモート名のいずれかと一致する場合です。このため、カスタムクリップを含め、オーバーライド一覧にあるエモートの再生中は手のレイヤーが無効になります。

リモートアバターで同じ判定を行う代わりに、アバターを使用しているプレイヤーのクライアントが、エモートの再生中かどうかを示す IK の状態を移動パケットで送ります。受信側の各クライアントは、その状態を引数にして `ApplyEmoteState` を呼び出し、リモートアバターの手のレイヤーにも送信元と同じ状態を反映します。

手のレイヤーのウェイトを 0 にせずに `Locomotion/Emotes` レイヤーでエモート以外のクリップを使うには、クリップ名に `Emote` を含めず、オーバーライド一覧のどのクリップ名とも重ならないようにする必要があります。クリップの名前を変えるとこの条件を外れやすいため、別のレイヤーに置くほうが管理しやすくなります。
