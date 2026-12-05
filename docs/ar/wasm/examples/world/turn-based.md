---
title: لعبة بالأدوار
description: لعبة إكس أو للاعبين في العالم، يتحقّق فيها صاحب أصغر معرّف شبكة من كل حركة ويبثّ حالة اللوحة.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

في لعبة إكس أو هذه، تتألّف اللوحة من 3×3 خانات، ويشغل صاحبا أصغر معرّفَي شبكة دورَي X وO. يتحقّق لاعب واحد من كل حركة، وهو صاحب أصغر معرّف شبكة (أي X ما دام في الجلسة). عندما ينقر لاعب على خانة، يرسل عميله رسالة `MSG_MOVE` إلى صاحب سلطة التحكّم، فينفّذ الحركة إن كانت مسموحة ويبثّ الحالة الجديدة للجميع. هذا مثال صغير ومتكامل للعب بالأدوار بسلطة تحكّم يتولّاها لاعب واحد. تكفيه الاستدعاءات المتاحة أيضًا للعناصر القابلة للاستدعاء، لكنّ العالم هو المكان المناسب للوحة لعب مشتركة.

## إعداد المشهد

أنشئ Canvas في العالم وضع فيه شبكة أزرار بحجم 3×3. اربط حدث `onClick` لكل زر بالدالة `OnCellClicked(int)` على مكوّن `TurnBasedGame`، واضبط له وسيطًا ثابتًا من نوع int، من `0` للخانة العلوية اليسرى إلى `8` للخانة السفلية اليمنى. تعيد عملية البناء ربط الحدث بـ`TriggerScriptEventInt`.

أضف إلى كل خانة كائنًا فرعيًا يحمل مكوّن `TextMeshProUGUI`، واملأ مصفوفة `cellLabels[]` بالترتيب 0..8. أضف `statusLabel` (TMP) لعرض رسائل الدور والفوز، وزرّ «إعادة الضبط» واربطه بالدالة `OnResetClicked`. كلتا الدالتين `public` وتحملان السمة `[ExternallyVisible]`.

## بروتوكول الرسائل

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

تستخدم جميع الرسائل `SendType.Reliable`. تذهب حركات اللاعبين الآخرين وطلبات إعادة الضبط منهم إلى صاحب سلطة التحكّم وحده (`new short[] { owner.GetNetworkId() }`، حيث `owner` هو ناتج `GetAuthority()`). أما لقطات الحالة التي يرسلها صاحب السلطة فتصل إلى الجميع (`playerIds: null`). تُنشأ كل رسالة باستخدام `BufferWriter` وتُقرأ باستخدام `BufferReader`.

## حلقة معالجة الحركات لدى صاحب سلطة التحكّم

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

لا يغيّر نقر اللاعب لوحته المحلية مباشرةً. تتغيّر اللوحة لدى صاحب سلطة التحكّم وحده، ولدى الآخرين عند وصول `MSG_STATE` منه. هكذا تظلّ اللعبة متّسقة حتى لو تأخّر عرض اللوحة لدى أحد اللاعبين بمقدار إطار.

## ملاحظات على التصميم

يكتب صاحب سلطة التحكّم وحده إلى الحالة المشتركة. في بنية اللعبة الحالية، لا تصلح `Networking.GetInstanceOwner()` لتحديده، فهي تنفيذ صوري لا يرجع لاعبًا فعليًا. لذلك يشغّل كل عميل `GetAuthority()`، التي تختار صاحب أصغر معرّف شبكة من `Player.GetAllPlayers()`. يتّفق جميع العملاء على اللاعب نفسه لأن الخادم يعيّن المعرّفات وتظهر لهم بالقيم نفسها. لا تُستدعى الدالتان اللتان تغيّران اللوحة (`ApplyMove` و`ResetLocal`) إلا من فرع يشترط `IsAuthority()` أو من معالج رسالة تلقّاها صاحب السلطة. ولا تغيّر `OnCellClicked` مصفوفة `board[]` مباشرةً إلا عندما ينقر صاحب السلطة نفسه. أبقِ هذا المسار مخصّصًا لنقراته.

تحقّق من المرسِل في كل رسالة واردة. لمنع عميل آخر من تزوير `MSG_STATE` وتغيير اللوحة، ارفض الرسالة إن اختلف مرسِلها عن اللاعب الذي ترجعه `GetAuthority()`. وفي `MSG_MOVE`، حدّد الرمز (X أو O) من هوية Player الخاصة بالمرسِل، دون الاعتماد على أي قيمة يدّعيها العميل.

أرسل `MSG_STATE` مرةً واحدة لكل حركة مسموحة. إذا لعب الاثنان بوتيرة معتادة، فلن يتجاوز ذلك بضع رسائل في الدقيقة. ويبثّ صاحب السلطة الحالة من `OnPlayerJoined` أيضًا حتى يتلقّاها فورًا من ينضمّ متأخرًا. عندما يغادر لاعب، يمرّره `OnPlayerLeft` إلى `IsAuthority(player)` لاستثنائه لأنه قد يظلّ في القائمة أثناء معالجة الحدث. فإذا كان المغادر صاحب السلطة، تولّاها صاحب أصغر معرّف شبكة بين الباقين وأعاد بثّ اللوحة فورًا. أرسل الحركات باستخدام `SendType.Reliable` عوضًا عن `SendType.Unreliable`، فضياع رسالة الحركة يعني ضياع دور اللاعب.

تجنّب ترتيب الحركات المتزامنة بحسب الطابع الزمني. اعتمد ترتيب وصولها لدى صاحب السلطة، وتحقّق من الحركات المتأخّرة وفق حالة اللوحة لحظة وصولها. تُرجع `Player.GetAllPlayers()` اللاعبين بترتيب يختلف من عميل إلى آخر، لذا تجنّب توزيع الأدوار حسب الموضع في القائمة. ترتّبهم `BindPlayers()` حسب معرّف الشبكة وتُشغّل من جديد عند `OnPlayerJoined` و`OnPlayerLeft`.

تتيح لك السمة `[WasmSerialized]` على مصفوفة اللوحة تمرير حالة الاختبار التي تضبطها في Inspector إلى بيئة التشغيل.

## أداة التحقّق

الصق `TurnBasedGame.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. يعرّف النص البرمجي حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

## توسيع المثال

| الإضافة | الفكرة |
| --- | --- |
| أكثر من 2 من اللاعبين | استخدم `Queue<Player>` لإنشاء طابور انتظار في الردهة، وأسنِد إلى المتفرّجين دورَي X أو O كلما شغر أحدهما. |
| إعادة المباراة | بعد الفوز، أظهر زرّ «العب مجددًا» ليرسل `MSG_RESET`. |
| عرض اللوحة للمتفرّجين | اعرض اللوحة لغير المشاركين للقراءة فقط. تُرجع `MyMarker` القيمة 0، ولا أثر لنقراتهم. |
| التعامل مع انقطاع الاتصال | إذا غادر X أثناء المباراة، فأسنِد دوره إلى اللاعب التالي في الطابور وابثّ الحالة. |
| مؤقّت الحركة | اجعل صاحب سلطة التحكّم يضبط مؤقّتًا مدّته 30 ثانية لكل دور. يخسر اللاعب الذي عليه الدور إذا لم يتحرّك في الوقت المحدّد. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

تشرح صفحة [الشبكات](../../networking.md) طريقة إسناد سلطة التحكّم إلى صاحب أصغر معرّف شبكة. ويعرض قسم [أحداث الشبكة](../../events.md#networking-events) الحدثين `OnPlayerJoined` و`OnPlayerLeft`. ولمثال أبسط يزامن قيمة واحدة، راجع [المثال 06، عدّاد متزامن عبر الشبكة](../06-networked-counter.md).
