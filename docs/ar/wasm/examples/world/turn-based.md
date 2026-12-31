---
title: لعبة بالأدوار
description: لعبة إكس أو بين لاعبين في العالم، يتولّى فيها صاحب أصغر معرّف شبكة التحقّق من كل حركة وبثّ حالة لوحة اللعب.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

تُقام لعبة إكس أو في هذا المثال على لوحة من 3×3 خانات، ويحصل اللاعبان صاحبا أصغر معرّفين للشبكة على الرمزين X وO بالترتيب. وينفرد اللاعب صاحب أصغر معرّف شبكة بسلطة التحقّق من كل حركة، أي اللاعب X ما دام في الجلسة. عندما ينقر لاعب على خانة، يرسل عميله رسالة `MSG_MOVE` إلى صاحب سلطة التحكّم، الذي ينفّذ الحركة إن كانت جائزة ويبثّ الحالة الجديدة إلى الجميع. يقدّم المثال نموذجًا مبسّطًا ومتكاملًا للعب بالأدوار تحت سلطة لاعب واحد. صُمّم النص البرمجي للعوالم، ومع أنه يقتصر على استدعاءات متاحة أيضًا للعناصر القابلة للاستدعاء، فإن العالم هو المكان المناسب للوحة لعب مشتركة.

## إعداد المشهد [#scene-setup]

يتطلّب إعداد اللعبة مكوّن Canvas في العالم، يضمّ شبكة أزرار من 3×3. يُضبط حدث On Click () لكل زر لاستدعاء الدالة `OnCellClicked(int)` في مكوّن `TurnBasedGame`، ويُكتب في مدخل الحدث وسيط ثابت من نوع int، بقيمة تبدأ من `0` للخانة العلوية اليسرى وتنتهي عند `8` للخانة السفلية اليمنى.

يُضاف إلى كل خانة كائن فرعي يحمل مكوّن `TextMeshProUGUI`، ويوضع مكوّن `TurnBasedGame` على كائن GameObject في العالم، ثم تُملأ مصفوفته `Cell Labels` بالترتيب من 0 إلى 8. ويُضاف `statusLabel` (TMP) لعرض رسائل الدور والفوز، وزر Reset يُربط بالدالة `OnResetClicked`. كلتا الدالتين المرتبطتين بالأزرار معرّفتان باستخدام `public` وتحملان السمة `[ExternallyVisible]`.

## بروتوكول الرسائل [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

تُستخدم `SendType.Reliable` لإرسال جميع الرسائل. ولا تصل حركات اللاعبين الآخرين وطلبات إعادة الضبط الصادرة عنهم إلا إلى صاحب سلطة التحكّم (`new short[] { owner.GetNetworkId() }`، حيث يمثّل `owner` ناتج `GetAuthority()`)، بينما يبثّ صاحب السلطة لقطات الحالة إلى الجميع (`playerIds: null`). تُنشأ كل رسالة بواسطة `BufferWriter` وتُقرأ بواسطة `BufferReader`.

## دورة معالجة الحركات لدى صاحب سلطة التحكّم [#the-authority-loop]

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant A as All players
  P->>O: clicks a cell, MSG_MOVE
  Note over O: Validate: correct turn, empty cell, no winner yet
  O->>A: apply, then broadcast MSG_STATE
  Note over O: The authority's own click is applied directly, then MSG_STATE goes out
```

لا يكتب اللاعبون شيئًا في نسختهم المحلية من اللوحة عند النقر. فاللوحة لا تتغيّر إلا بتحديث من صاحب سلطة التحكّم أو بتلقّي رسالة `MSG_STATE` منه، مما يحافظ على اتّساق اللعبة حتى لو تأخّر عرضها عند لاعب آخر بمقدار إطار واحد.

## ملاحظات على التصميم [#design-notes]

صاحب سلطة التحكّم وحده مخوّل بكتابة الحالة المشتركة. ولا تصلح `Networking.GetInstanceOwner()` لهذا الغرض، فهي دالة صورية في نسخة اللعبة الحالية ولا تُرجع لاعبًا فعليًا. لذلك يستدعي كل عميل `GetAuthority()` لاختيار صاحب أصغر معرّف شبكة من بين اللاعبين الذين تُرجعهم `Player.GetAllPlayers()`. يعيّن الخادم معرّفات الشبكة وتكون قيمها متطابقة لدى جميع العملاء، فيتّفقون على اللاعب نفسه. ولا تُستدعى دوال تغيير اللوحة (`ApplyMove` و`ResetLocal`) إلا في فرع يتحقّق فيه شرط `IsAuthority()` أو في معالج رسالة تلقّاها صاحب السلطة. ولا تعدّل `OnCellClicked` المصفوفة `board[]` مباشرةً إلا إذا كان الناقر صاحب السلطة. هذا المسار مخصّص لنقراته وحدها، ويجب أن يظلّ مغلقًا أمام سائر اللاعبين.

يلزم فحص هوية مرسِل كل رسالة واردة لمنع أي عميل آخر من تزوير رسالة `MSG_STATE` وإعادة كتابة اللوحة. لذا تُرفض الرسائل التي لا يطابق مرسِلها ناتج `GetAuthority()`. وعند معالجة `MSG_MOVE`، يُحدّد الرمز (X أو O) من هوية المرسِل الممثّلة بكائن Player، دون الاعتماد على ما يدّعيه العميل.

تُبثّ رسالة `MSG_STATE` مرة واحدة لكل حركة جائزة بدلًا من بثّها في كل إطار، وهو ما يعادل بضع رسائل في الدقيقة عندما يلعب الاثنان بوتيرة معتادة. ويبثّ صاحب سلطة التحكّم الحالة أيضًا عند `OnPlayerJoined` حتى يحصل المنضمّون لاحقًا على الحالة الراهنة فورًا. وعندما يغادر لاعب، يمرّره `OnPlayerLeft` إلى `IsAuthority(player)` لاستبعاده (فقد يبقى مدرجًا في القائمة أثناء تنفيذ الحدث). فإذا غادر صاحب السلطة، يتولّاها صاحب أصغر معرّف شبكة بين الباقين ويعيد بثّ اللوحة فورًا. تُرسل الحركات باستخدام `SendType.Reliable` بدلًا من `SendType.Unreliable`، لأن إسقاط رسالة حركة يعني ضياع الدور وإحباط اللاعب.

لا تُرتّب الحركات المتزامنة بحسب الطوابع الزمنية. فالترتيب المعتمد هو ترتيب معالجتها محليًا لدى صاحب سلطة التحكّم، وتُفحص الحركات المتأخّرة وفق حالة اللوحة لحظة تلقّيها. وتُرجع `Player.GetAllPlayers()` اللاعبين بترتيب مختلف لدى كل عميل، لذا لا يجوز إسناد الأدوار بحسب موضع اللاعب في القائمة. تعتمد `BindPlayers()` ترتيب معرّفات الشبكة، وتُنفّذ مجددًا عند `OnPlayerJoined` و`OnPlayerLeft`.

لا يعرض Unity الحقول الخاصة الموسومة بالسمة `[WasmSerialized]` في لوحة Inspector، لذا تبدأ اللوحة فارغة عند كل تحميل. ولضبط وضعية لعب للاختبار في لوحة Inspector، يُعرّف الحقل بالشكل `[SerializeField] private byte[] board = new byte[9];`.

## اختبار اللعبة [#test-it]

تحتاج اللعبة إلى لاعبين، لذا يلزم رفع العالم والانضمام إلى الجلسة نفسها من عميلين (بمشاركة لاعب آخر أو باستخدام حساب ثانٍ). أما Build & Test فيحمّل العالم على العميل المحلي فقط.

1. يظهر في سطر الحالة النص "X's turn". انقر على خانة من العميل الذي يلعب بالرمز X، فيظهر الرمز X لدى العميلين.
2. انتقل إلى العميل الآخر الذي يلعب بالرمز O ونفّذ الحركة التالية. لا أثر للنقر خارج الدور أو على خانة مشغولة.
3. أكمل خطًا من الرموز المتطابقة لرؤية رسالة الفوز، ثم اضغط على Reset.
4. أدخل عميلًا آخر إلى الجلسة أثناء المباراة. تعرض لوحته الحالة الراهنة فور جاهزية نسخته من العالم.

## أداة التحقّق [#validator]

يُفحص محتوى `TurnBasedGame.cs` بلصقه في [أداة التحقّق](../../validator.mdx) واختيار سياق **World**. يعرّف النص البرمجي حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

## توسيع المثال [#extending-it]

| الإضافة | الفكرة |
| --- | --- |
| أكثر من لاعبين | طابور انتظار في الردهة باستخدام `Queue<Player>`، يتناوب منه المتفرّجون على دور X أو O كلما شغر أحدهما. |
| إعادة المباراة | إظهار زر «اللعب مجددًا؟» بعد الفوز، ليرسل `MSG_RESET`. |
| عرض اللوحة للمتفرّجين | تظهر اللوحة لغير المشاركين للقراءة فقط، إذ تُرجع `MyMarker` القيمة 0 ولا أثر لنقراتهم. |
| التعامل مع انقطاع الاتصال | إذا غادر X أثناء المباراة، يُسند دوره إلى اللاعب التالي في الطابور وتُبثّ الحالة. |
| مؤقّت الدور | يفرض صاحب سلطة التحكّم مهلة قدرها 30 ثانية لكل دور، ويخسر صاحب الدور إذا لم يلعب خلال المهلة. |

## الشيفرة المصدرية الكاملة [#full-source]

يمكن أيضًا تنزيل الملف [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class TurnBasedGame : WasmBehaviour
{
    public TextMeshProUGUI[] cellLabels = new TextMeshProUGUI[9];
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private byte[] board = new byte[9];
    [WasmSerialized] private byte currentTurn = 1;
    [WasmSerialized] private byte winner;

    private Player _playerX;
    private Player _playerO;

    private const byte MSG_MOVE  = 1;
    private const byte MSG_STATE = 2;
    private const byte MSG_RESET = 3;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        BindPlayers();
        RefreshCells();
        RefreshStatus();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    public void OnPlayerJoined(Player player) { BindPlayers(); if (IsAuthority()) BroadcastState(); }
    public void OnPlayerLeft(Player player)
    {
        BindPlayers(player);
        RefreshStatus();
        if (IsAuthority(player)) BroadcastState(); // the next authority takes over
    }

    // Bind each cell's Button.onClick here with a static int argument 0..8.
    [ExternallyVisible]
    public void OnCellClicked(int idx)
    {
        if (winner != 0) return;
        if (idx < 0 || idx >= 9 || board[idx] != 0) return;

        byte me = MyMarker();
        if (me == 0 || me != currentTurn) return;

        if (IsAuthority())
        {
            ApplyMove(idx, me);
            BroadcastState();
        }
        else
        {
            SendMove(idx);
        }
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) { SendReset(); return; }
        ResetLocal();
        BroadcastState();
    }

    // --- logic ---

    private void ApplyMove(int idx, byte marker)
    {
        if (idx < 0 || idx >= 9 || board[idx] != 0 || marker == 0) return;
        board[idx] = marker;
        byte w = CheckWinner();
        if (w != 0) { winner = w; }
        else { currentTurn = (byte)(3 - marker); }
        RefreshCells();
        RefreshStatus();
    }

    private void ResetLocal()
    {
        for (int i = 0; i < 9; i++) board[i] = 0;
        currentTurn = 1; winner = 0;
        RefreshCells(); RefreshStatus();
    }

    private byte CheckWinner()
    {
        int[,] lines = new int[,] { {0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6} };
        for (int i = 0; i < lines.GetLength(0); i++)
        {
            byte a = board[lines[i, 0]], b = board[lines[i, 1]], c = board[lines[i, 2]];
            if (a != 0 && a == b && b == c) return a;
        }
        return 0;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_MOVE:
                r.Read(out int moveIdx);
                if (!IsAuthority()) return;
                if (sender == null) return;
                byte marker = (sender == _playerX) ? (byte)1 : (sender == _playerO ? (byte)2 : (byte)0);
                if (marker != currentTurn || winner != 0) return;
                ApplyMove(moveIdx, marker);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender == null || sender != owner) return;
                for (int i = 0; i < 9; i++) { r.Read(out byte v); board[i] = v; }
                r.Read(out byte turnByte);
                r.Read(out byte winByte);
                currentTurn = turnByte; winner = winByte;
                RefreshCells(); RefreshStatus();
                break;

            case MSG_RESET:
                if (!IsAuthority()) return;
                if (sender != _playerX && sender != _playerO) return;
                ResetLocal();
                BroadcastState();
                break;
        }
    }

    private void SendMove(int idx)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(8);
        w.Write(MSG_MOVE);
        w.Write(idx);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendReset()
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_RESET);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void BroadcastState()
    {
        using var w = new BufferWriter(20);
        w.Write(MSG_STATE);
        for (int i = 0; i < 9; i++) w.Write(board[i]);
        w.Write(currentTurn);
        w.Write(winner);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    // --- players ---

    // X and O are the two players with the lowest network ids, so every client agrees.
    // GetAllPlayers lists players in a different order on each client.
    private void BindPlayers(Player ignore = null)
    {
        _playerX = null; _playerO = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            short id = p.GetNetworkId();
            if (_playerX == null || id < _playerX.GetNetworkId()) { _playerO = _playerX; _playerX = p; }
            else if (_playerO == null || id < _playerO.GetNetworkId()) _playerO = p;
        }
    }

    private byte MyMarker()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return 0;
        if (_playerX == me) return 1;
        if (_playerO == me) return 2;
        return 0;
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    // --- UI ---

    private void RefreshCells()
    {
        if (cellLabels == null) return;
        for (int i = 0; i < 9 && i < cellLabels.Length; i++)
        {
            if (cellLabels[i] == null) continue;
            cellLabels[i].text = board[i] == 1 ? "X" : board[i] == 2 ? "O" : "";
        }
    }

    private void RefreshStatus()
    {
        if (statusLabel == null) return;
        if (winner == 1) { statusLabel.text = "X wins!"; return; }
        if (winner == 2) { statusLabel.text = "O wins!"; return; }
        bool full = true;
        for (int i = 0; i < 9; i++) if (board[i] == 0) { full = false; break; }
        if (full) { statusLabel.text = "Draw."; return; }
        statusLabel.text = currentTurn == 1 ? "X's turn" : "O's turn";
    }
}
```

## صفحات ذات صلة [#related]

تشرح صفحة [الاتصال عبر الشبكة](../../networking.md) أسلوب إسناد سلطة التحكّم إلى صاحب أصغر معرّف شبكة، ويسرد قسم [أحداث اللاعبين](../../events.md#player-events) الحدثين `OnPlayerJoined` و`OnPlayerLeft`. ويعرض [المثال 06، عدّاد متزامن عبر الشبكة](../06-networked-counter.md) مثالًا أبسط للاتصال عبر الشبكة يقتصر على قيمة واحدة.
