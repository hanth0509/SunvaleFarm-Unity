using Inventory;
using UnityEngine;

namespace StateMachine.Player
{
    /// <summary>
    /// State where player is playing tool animation
    /// </summary>
    public class PlayerUsingToolState : PlayerBaseState
    {
        public PlayerUsingToolState(PlayerStateMachine context, PlayerStateFactory stateFactory) : base(context, stateFactory)
        {

        }

        public override void Enter()
        {
            switch (this.Context.CurrentTool)
            {
                case ToolData.ToolType.Hoe:
                    this.Context.Animator.SetBool(this.Context.WorkAnimationHash, true);
                    break;
                case ToolData.ToolType.WateringCan:
                    this.Context.Animator.SetBool(this.Context.PourAnimationHash, true);
                    break;
                case ToolData.ToolType.Planning:
                    this.Context.Animator.SetBool(this.Context.PlanAnimationHash, true);
                    break;
            }

            this.Context.ApplyMovementX = 0;
            this.Context.ApplyMovementZ = 0;
        }

        public override void Update()
        {
            if(this.Context.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime > 1 && !this.Context.Animator.IsInTransition(0))
            {
                this.Context.UsingTool = false;
                this.Context.ToolEvent?.Invoke();
                this.Context.ToolEvent.RemoveAllListeners();
            }

            this.CheckSwitchState();
        }

        public override void Exit()
        {
            this.Context.Animator.SetBool(this.Context.PourAnimationHash, false);
            this.Context.Animator.SetBool(this.Context.WorkAnimationHash, false);
            this.Context.Animator.SetBool(this.Context.PlanAnimationHash, false);
        }

        public override void InitializeSubState()
        {
            
        }

        public override void CheckSwitchState()
        {
            if (this.Context.UsingTool)
            {
                return;
            }

            PlayerBaseState state;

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

            this.SwitchState(state);
        }
    }
}
