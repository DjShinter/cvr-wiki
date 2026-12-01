using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
