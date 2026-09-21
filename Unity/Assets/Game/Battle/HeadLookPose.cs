using UnityEngine;

namespace YuanQi3D.Battle
{
    /// <summary>Presentation-only look pose, evaluated after the body animation.</summary>
    public sealed class HeadLookPose
    {
        private readonly Transform actor, head;
        private readonly Quaternion rest;
        private Vector2 current;

        public HeadLookPose(Transform actor)
        {
            this.actor = actor;
            foreach (Transform child in actor.GetComponentsInChildren<Transform>(true))
                if (child.name == "Head") { head = child; rest = child.localRotation; break; }
        }

        public void Apply(Vector2 viewAngles, float deltaTime, bool frozen = false)
        {
            if (head == null) return;
            Vector2 target = new Vector2(
                Mathf.Clamp(Mathf.DeltaAngle(actor.eulerAngles.y, viewAngles.x), -65f, 65f),
                Mathf.Clamp(viewAngles.y, -25f, 35f));
            if (!frozen) current = Vector2.Lerp(current, target, 1f - Mathf.Exp(-12f * deltaTime));
            // Imported bones do not share the actor's XYZ axes. Rotate in actor space,
            // then convert back to the animated parent's space; never accumulate a pose.
            Quaternion parent = head.parent.rotation;
            Quaternion offset = Quaternion.AngleAxis(current.x, actor.up) * Quaternion.AngleAxis(current.y, actor.right);
            head.localRotation = Quaternion.Inverse(parent) * offset * parent * rest;
        }

        public void Reset()
        {
            current = Vector2.zero;
            if (head != null) head.localRotation = rest;
        }
    }
}
