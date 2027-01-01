using Farming;
using GameDateTime;
using Interactable;
using Inventory;
using UnityEngine;

namespace StateMachine.Player
{
    public class PlayerGroundedState : PlayerBaseState
    {
        public PlayerGroundedState(PlayerStateMachine context, PlayerStateFactory stateFactory) : base(context, stateFactory)
        {
            this.IsRootState = true;
        }

        public override void Enter()
        {
            this.InitializeSubState();

            this.Context.Animator.SetBool(this.Context.FallingAnimationHash, false);
            this.Context.CurrentMovementY = this.Context.Gravity;
            this.Context.ApplyMovementY = this.Context.Gravity;

            this.Context.ApplyMovementX = 0;
            this.Context.ApplyMovementZ = 0;
        }

        public override void Update()
        {
            this.CheckSwitchState();
        }

        public override void Exit()
        {

        }

        public override void InitializeSubState()
        {
            PlayerBaseState state;
            if (this.Context.UsingTool)
            {
                state = this.StateFactory.UsingTool();
            }
            else
            {
                // Idle when character not moving / running
                if (!this.Context.MoveInputPress && !this.Context.WalkInputPress)
                {
                    state = this.StateFactory.Idle();
                }
                else if (this.Context.MoveInputPress && !this.Context.WalkInputPress)
                {
                    state = this.StateFactory.Run();
                }
                else // Pressing shift to walk
                {
                    state = this.StateFactory.Walk();
                }
            }

            state.Enter();
            this.SetSubState(state);
        }

        public override void CheckSwitchState()
        {
            // If player is grounded, pressing jump button will switch to jump state
            if (this.Context.JumpInputPress && !this.Context.RequireJumpAgain)
            {
                this.SwitchState(this.StateFactory.Jump());
            }
            else if (!this.Context.CharacterController.isGrounded)
            {
                this.SwitchState(this.StateFactory.Fall());
            }
            else if (this.Context.PickupInputPress)
            {
                this.Context.PickupInputPress = false;
                OnPickupPress(this.Context.PlayerInteractor.SelectedtInteractable);
            }
            else if (this.Context.InteractInputPress)
            {
                this.Context.InteractInputPress = false;
                OnInteractPress(this.Context.PlayerInteractor.SelectedtInteractable);
            }
        }

        private void OnPickupPress(IInteractable interactable)
        {
            if (interactable == null)
            {
                return;
            }

            switch (interactable.GetInteractableType())
            {
                case InteractableType.Tool:
                case InteractableType.Item:
                case InteractableType.HarvestItem:
                    interactable.Interact();
                    break;
                case InteractableType.Crop:
                case InteractableType.Farm:
                    interactable.Interact();
                    break;
                case InteractableType.NPC:
                    interactable.Interact();
                    break;
            }
        }

        private void OnInteractPress(IInteractable interactable)
        {
            if (interactable == null) return;

            switch (interactable.GetInteractableType())
            {
                case InteractableType.Farm:
                    ItemData item = InventoryManager.Instance.GetHoldingItem();
                    if (item != null && item is ToolData)
                    {
                        //FarmLand farm = this.Context.PlayerInteractor.SelectedtInteractable as FarmLand;
                        ToolData toolData = (ToolData)item;

                        this.Context.CurrentTool = toolData.toolType;
                        this.Context.ToolEvent.AddListener(FarmEvent);
                        this.Context.UsingTool = true;
                    }
                    else if (item != null && item is SeedData)
                    {
                        this.Context.CurrentTool = ToolData.ToolType.Planning;
                        this.Context.ToolEvent.AddListener(PlantEvent);
                        this.Context.UsingTool = true;
                    }
                    break;
                case InteractableType.Environmental:
                    interactable.Interact(); // Use the environmental object
                    break;
            }
        }

        private void PlantEvent()
        {
            FarmLand farm = this.Context.PlayerInteractor.SelectedtInteractable as FarmLand;
            ItemData item = InventoryManager.Instance.GetHoldingItem();
            if (item == null) return;

            SeedData seedData = (SeedData)item;
            if (seedData != null)
            {
                if (farm.Plant(seedData))
                {
                    InventoryManager.Instance.Consume();
                }
            }

            this.Context.PlayerStatus.UpdateStatus(stamina: 1);
        }

        private void FarmEvent()
        {
            FarmLand farm = this.Context.PlayerInteractor.SelectedtInteractable as FarmLand;
            ItemData item = InventoryManager.Instance.GetHoldingItem();
            if (item == null) return;

            if (item != null && item is ToolData)
            {
                ToolData toolData = (ToolData)item;
                switch (toolData.toolType)
                {
                    case ToolData.ToolType.Hoe:
                        farm.Hoe();
                        break;
                    case ToolData.ToolType.WateringCan:
                        farm.Water();
                        break;
                }
            }
            this.Context.PlayerStatus.UpdateStatus(stamina: 1);
        }
    }
}
