using UnityEngine;

namespace UniversalVarietyStore
{
    public interface IInteractable
    {
        Transform Transform { get; }
        string GetPrompt(IHoldableCard heldItem);
        bool CanInteract(IHoldableCard heldItem);
        void OnPrimaryInteract(PlayerController player);
        void OnSecondaryInteract(PlayerController player);
        void SetHighlighted(bool highlighted);
    }

    public interface IHoldInteractable
    {
        bool CanHoldInteract(IHoldableCard heldItem);
        float HoldProgress01 { get; }
        bool IsHoldInteracting { get; }
        bool TickHoldInteract(PlayerController player, float deltaTime);
        void CancelHoldInteract();
    }

    public interface IHoldableCard
    {
        Transform Transform { get; }
        string DisplayName { get; }
        ItemTag CurrentTags { get; }
        int StackCount { get; }
        bool IsHeld { get; }
        void OnPickedUp(Transform holdAnchor);
        void OnPlacedAt(Vector2 worldPos);
        void OnThrown(Vector2 origin, Vector2 velocity, float initialHeightZ, float initialVerticalVelocity);
        void TriggerSecondaryAction();
    }
}
