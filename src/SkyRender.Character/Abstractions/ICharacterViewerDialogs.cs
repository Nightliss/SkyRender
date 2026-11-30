namespace SkyRender.Character;

/// <summary>The modal prompts <see cref="VM_CharacterViewer"/> raises from its preset commands; the host shows them.</summary>
public interface ICharacterViewerDialogs
{
    void ShowInfo(string title, string message);

    /// <summary>True when the user answered Yes.</summary>
    bool Confirm(string title, string message);

    /// <summary>The entered text, or null when cancelled.</summary>
    string? PromptForName(string title, string message, string defaultValue);
}

/// <summary>Used when a host supplies no dialogs (offscreen): nothing is shown, confirmations decline and prompts cancel.</summary>
internal sealed class NoCharacterViewerDialogs : ICharacterViewerDialogs
{
    public void ShowInfo(string title, string message) { }
    public bool Confirm(string title, string message) => false;
    public string? PromptForName(string title, string message, string defaultValue) => null;
}
