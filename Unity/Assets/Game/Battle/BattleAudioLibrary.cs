using System;
using UnityEngine;

namespace YuanQi3D.Battle
{
    [CreateAssetMenu(menuName = "YuanQi3D/Battle audio")]
    public sealed class BattleAudioLibrary : ScriptableObject
    {
        [SerializeField] private AudioClip selection;
        [SerializeField] private AudioClip shot;
        [SerializeField] private AudioClip charge;
        [SerializeField] private AudioClip death;
        public AudioClip Selection => selection;
        public AudioClip Shot => shot;
        public AudioClip Charge => charge;
        public AudioClip Death => death;

        public void Configure(AudioClip selectionClip, AudioClip shotClip, AudioClip chargeClip, AudioClip deathClip)
        {
            if (selectionClip == null || shotClip == null || chargeClip == null || deathClip == null)
                throw new ArgumentException("All battle audio cues must be assigned.");
            selection = selectionClip;
            shot = shotClip;
            charge = chargeClip;
            death = deathClip;
        }

        public void Validate()
        {
            if (selection == null || shot == null || charge == null || death == null)
                throw new InvalidOperationException("Battle audio library has missing cues.");
        }
    }
}
