// CVR WASM port of UdonChat's ChatEventHandler. The original implements
// a string-dispatch "switch on event name" pattern because Udon had no
// richer cross-behaviour call mechanism. In WASM we just call Handle()
// directly with the parsed author + message.

using UnityEngine;
using WasmScripting;

public partial class ChatEventHandler : WasmBehaviour
{
    public UdonChatLog logger;

    public void Handle(string author, string message)
    {
        if (logger == null) return;
        logger.Notice(author + ": " + message);
    }
}
