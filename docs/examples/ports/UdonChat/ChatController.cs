// CVR WASM port of UdonChat's ChatController. The original forwards the
// InputField contents to an EventReceiver (a string-dispatch cross-
// behaviour event bus unique to Udon). In CVR WASM we just broadcast over
// the explicit networking API and route the receive through the handler
// reference directly.

using System;
using UnityEngine;
using UnityEngine.UI;
using WasmScripting;
using CVR;

public partial class ChatController : WasmBehaviour
{
    public InputField input;
    public ChatEventHandler receiver;

    [Tooltip("Words filtered out before broadcasting. Case-insensitive.")]
    public string[] badWords;

    public int maxMessageLength = 50;

    private const byte MSG_CHAT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Hooked from a CCK button OnClick.
    [ExternallyVisible]
    public void OnSendClicked()
    {
        if (input == null) return;
        string text = input.text;
        if (string.IsNullOrEmpty(text)) return;
        if (text.Length > maxMessageLength) text = text.Substring(0, maxMessageLength);
        if (BadWordsFound(text)) return;

        Broadcast(text);
        input.text = string.Empty;
    }

    private void Broadcast(string text)
    {
        using var w = new BufferWriter(128);
        w.Write(MSG_CHAT);
        w.Write(text);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable, loopback: true);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_CHAT) return;
        r.Read(out string text);
        if (string.IsNullOrEmpty(text)) return;
        if (text.Length > maxMessageLength) text = text.Substring(0, maxMessageLength);
        // Take the author from the network sender, not from the payload, so
        // nobody can post under someone else's name.
        string author = sender.GetUsername() ?? "???";
        if (receiver != null) receiver.Handle(author, text);
    }

    private bool BadWordsFound(string text)
    {
        if (badWords == null || badWords.Length == 0) return false;
        string normalized = Normalize(text);
        for (int i = 0; i < badWords.Length; i++)
        {
            string bw = badWords[i];
            if (string.IsNullOrEmpty(bw)) continue;
            if (normalized.IndexOf(Normalize(bw), StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    private static string Normalize(string s)
    {
        return s.ToLowerInvariant()
            .Replace('1', 'i').Replace('!', 'i')
            .Replace('3', 'e').Replace('4', 'a').Replace('@', 'a')
            .Replace('5', 's').Replace('7', 't').Replace('0', 'o')
            .Replace('9', 'g');
    }
}
