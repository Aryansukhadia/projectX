using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>Turns the local player's device input and camera into a <see cref="CharacterCommand"/>.</summary>
    public sealed class LocalPlayerInput : MonoBehaviour, ICharacterCommandSource
    {
        InputRouter input;
        CameraRig rig;

        public void Init(InputRouter inputRouter, CameraRig cameraRig)
        {
            input = inputRouter;
            rig = cameraRig;
        }

        public CharacterCommand Read()
        {
            var command = new CharacterCommand();
            if (input == null) return command;
            if (rig != null)
            {
                command.ViewYaw = rig.Yaw;
                command.HasAimPoint = rig.TryGetAimPoint(out command.AimPoint);
            }
            command.Move = input.Move;
            command.Sprint = input.Held(GameButton.Sprint);
            command.Jump = input.Pressed(GameButton.Jump);
            command.Dodge = input.Pressed(GameButton.Dodge);
            command.AttackPressed = input.Pressed(GameButton.Attack);
            command.AttackHeld = input.Held(GameButton.Attack);
            command.Aim = input.Held(GameButton.Aim);
            command.Block = input.Held(GameButton.Block);
            command.Interact = input.Pressed(GameButton.Interact);
            command.Special = input.Pressed(GameButton.Special);
            return command;
        }
    }
}
