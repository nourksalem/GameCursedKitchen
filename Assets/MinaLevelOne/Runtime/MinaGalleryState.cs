using UnityEngine;

namespace MinaLevelOne
{
    /// <summary>Replays one animation in the gallery, including non-looping clips.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class MinaGalleryState : MonoBehaviour
    {
        [Range(0, 7)] public int motion;
        private Animator animator;
        private float timer;
        private static readonly string[] States = { "Idle", "Walk", "Jump", "Fall", "Land", "Hurt", "Defeat", "Celebrate" };
        private void Start()
        {
            animator = GetComponent<Animator>();
            animator.SetInteger("Motion", motion);
            animator.Play(States[motion], 0, 0);
        }
        private void Update()
        {
            timer += Time.deltaTime;
            if (timer < 1.6f) return;
            timer = 0;
            animator.Play(States[motion], 0, 0);
        }
    }
}
