using UnityEngine;

namespace MinaLevelOne
{
    /// <summary>Art preview only. Remove this component when connecting a gameplay controller.</summary>
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class MinaAnimationPreview : MonoBehaviour
    {
        public bool cycleAutomatically = true;
        [Min(0.5f)] public float secondsPerAnimation = 2f;
        public bool faceLeft;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private float elapsed;
        private int motion;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            spriteRenderer.flipX = faceLeft;
            if (!cycleAutomatically) return;
            elapsed += Time.deltaTime;
            if (elapsed < secondsPerAnimation) return;
            elapsed = 0f;
            motion = (motion + 1) % 8;
            animator.SetInteger("Motion", motion);
        }
    }
}
