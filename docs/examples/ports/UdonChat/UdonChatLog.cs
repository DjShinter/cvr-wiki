// CVR WASM port of UdonChat's UdonLogger. The original pushes messages
// into a rotating Text block. This port keeps the same idea with a uGUI
// `Text`; swap to `TMP_Text` / `TextMeshProUGUI` if you prefer.

using UnityEngine;
using UnityEngine.UI;
using WasmScripting;

public partial class UdonChatLog : WasmBehaviour
{
    public Text output;
    public int maxLines = 50;

    private readonly string[] lines = new string[128];
    private int head;
    private int count;

    public void Notice(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        maxLines = Mathf.Clamp(maxLines, 1, lines.Length);
        lines[head] = line;
        head = (head + 1) % maxLines;
        if (count < maxLines) count++;
        Render();
    }

    private void Render()
    {
        if (output == null) return;
        var sb = new System.Text.StringBuilder(count * 32);
        int start = (head - count + maxLines) % maxLines;
        for (int i = 0; i < count; i++)
        {
            sb.AppendLine(lines[(start + i) % maxLines]);
        }
        output.text = sb.ToString();
    }
}
