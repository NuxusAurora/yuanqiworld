using System;
using System.Collections.Generic;
using UnityEngine;
namespace YuanQi3D.Battle
{
    public sealed class BattleRoster : MonoBehaviour
    {
        private readonly List<Transform> actors = new List<Transform>();
        private readonly List<GameObject> markers = new List<GameObject>();
        private Transform template;
        private Material lineMaterial;
        private MaterialPropertyBlock ringColors;
        private float arenaYaw;
        private bool fixedRoster;
        public IReadOnlyList<Transform> Actors => actors;
        public bool IsFixed => fixedRoster;
        public void InitializeFixed(IReadOnlyList<Transform> participants)
        {
            if (actors.Count != 0 || participants == null || participants.Count < 2)
                throw new InvalidOperationException("Invalid fixed battle roster.");
            fixedRoster = true;
            actors.AddRange(participants);
            ringColors = new MaterialPropertyBlock();
        }
        public void Initialize(Transform player, Transform enemy, float yaw)
        {
            if (actors.Count != 0) throw new InvalidOperationException("Roster already initialized.");
            actors.Add(player); actors.Add(enemy); template = enemy; arenaYaw = yaw;
            ringColors = new MaterialPropertyBlock();
            var material = Resources.Load<Material>("BattleSeatRing");
            if (material == null) throw new InvalidOperationException("Missing Resources/BattleSeatRing material.");
            lineMaterial = new Material(material);
            SetParticipantCount(2);
        }
        public static Vector3 SeatPosition(int seat, int count, float yaw = 0f)
        {
            if (count < 2 || seat < 0 || seat >= count) throw new ArgumentOutOfRangeException();
            return Quaternion.Euler(0f, yaw + seat * 360f / count, 0f) * Vector3.back * 6f;
        }
        public void SetParticipantCount(int count)
        {
            if (fixedRoster) throw new InvalidOperationException("A fixed roster cannot be rearranged.");
            if (count < 2 || count > 6) throw new ArgumentOutOfRangeException(nameof(count));
            while (actors.Count > count)
            {
                var actor = actors[actors.Count - 1];
                actors.RemoveAt(actors.Count - 1);
                actor.gameObject.SetActive(false);
                Destroy(actor.gameObject);
            }
            while (actors.Count < count)
            {
                var actor = Instantiate(template.gameObject, transform).transform;
                actor.name = "Layout opponent " + (actors.Count + 1);
                actors.Add(actor);
            }
            foreach (var marker in markers) { marker.SetActive(false); Destroy(marker); }
            markers.Clear();
            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].position = SeatPosition(i, count, arenaYaw);
                actors[i].rotation = Quaternion.LookRotation(-actors[i].position.normalized, Vector3.up);
                var marker = new GameObject("Seat ring " + (i + 1));
                marker.transform.SetParent(transform);
                var line = marker.AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial;
                line.useWorldSpace = true;
                line.loop = true;
                line.widthMultiplier = .025f;
                line.positionCount = 64;
                for (int k = 0; k < 64; k++)
                {
                    float t = k * Mathf.PI * 2f / 64;
                    line.SetPosition(k, actors[i].position + new Vector3(Mathf.Cos(t) * .8f, .025f, Mathf.Sin(t) * .8f));
                }
                markers.Add(marker);
            }
        }
        public void HighlightTarget(int locked, int pointed)
        {
            for (int i = 0; i < markers.Count; i++)
            {
                var line = markers[i].GetComponent<LineRenderer>();
                line.widthMultiplier = i + 1 == locked ? .08f : i + 1 == pointed ? .05f : .025f;
                ringColors.SetColor("_BaseColor", i + 1 == locked ? new Color(1f, .72f, .24f) : new Color(.15f, .70f, .77f));
                line.SetPropertyBlock(ringColors);
            }
        }
        private void OnDestroy()
        {
            foreach (var marker in markers) if (marker != null) Destroy(marker);
            // Only the additional actors are owned by this roster; initial actors belong to the scene.
            if (!fixedRoster)
                for (int i = 2; i < actors.Count; i++) if (actors[i] != null) Destroy(actors[i].gameObject);
            if (lineMaterial != null) Destroy(lineMaterial);
        }
    }
}
