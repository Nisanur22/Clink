// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
namespace Clink.Core
{
    /// <summary>Anything the player can use with E (scrap, power cell, exit panel).</summary>
    public interface IInteractable
    {
        /// <summary>Text for the HUD prompt, e.g. "E – Pick up". Empty when it cannot be used right now.</summary>
        string Prompt { get; }
        void Interact(Player.PlayerInventory inventory);
    }
}
