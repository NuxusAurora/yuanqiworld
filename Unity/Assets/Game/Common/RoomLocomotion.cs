using System;
using UnityEngine;
namespace YuanQi3D.Common
{
    public sealed class RoomLocomotion
    {
        private readonly Transform actor;
        private readonly Animator animator;
        private readonly float floor;
        private float verticalVelocity;
        private bool jumpHeld;
        public bool Grounded => actor.position.y <= floor + .001f;
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Running = Animator.StringToHash("Running");
        public RoomLocomotion(Transform actor)
        { this.actor = actor; animator = actor.GetComponentInChildren<Animator>(true); floor = actor.position.y; }
        public void Tick(Vector2 move, bool run, bool jump, float yaw, float deltaTime,
            float jumpSpeed, float gravity, Func<Vector3, Vector3> constrain)
        {
            Vector3 direction = LocomotionMath.WorldDirection(move, yaw);
            float speed = run ? 3f : .8f;
            Vector3 next = actor.position + direction * (speed * deltaTime);
            if (next.y <= floor + .001f && jump && !jumpHeld) verticalVelocity = jumpSpeed;
            jumpHeld = jump;
            verticalVelocity += gravity * deltaTime;
            next.y = Mathf.Max(floor, next.y + verticalVelocity * deltaTime);
            if (next.y <= floor && verticalVelocity < 0f) verticalVelocity = 0f;
            actor.position = constrain(next);
            if (direction.sqrMagnitude > .01f)
                actor.rotation = Quaternion.Slerp(actor.rotation, Quaternion.LookRotation(direction), deltaTime * 10f);
            if (animator != null)
            {
                animator.SetFloat(MoveSpeed, direction.sqrMagnitude > .01f ? speed / .8f : 0f);
                animator.SetBool(Running, run && direction.sqrMagnitude > .01f);
                animator.SetBool("Grounded", actor.position.y <= floor + .001f);
                animator.SetFloat("VerticalSpeed", verticalVelocity);
            }
        }
    }
}
