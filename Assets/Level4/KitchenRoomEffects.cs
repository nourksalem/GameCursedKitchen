using System;
using UnityEngine;

public sealed class KitchenRoomEffects : MonoBehaviour
{
    [Serializable]
    public sealed class Loop
    {
        public SpriteRenderer renderer;
        public Sprite[] frames;
        public float framesPerSecond;
        public float drift;
        public float phase;
        [NonSerialized] public Vector3 home;
        [NonSerialized] public Color tint;
    }

    public Loop[] loops;

    private void Awake()
    {
        foreach (Loop loop in loops)
        {
            loop.home = loop.renderer.transform.localPosition;
            loop.tint = loop.renderer.color;
        }
    }

    private void LateUpdate()
    {
        foreach (Loop loop in loops)
        {
            if (!loop.renderer.isVisible) continue;
            float time = Time.time + loop.phase;
            int frame = Mathf.FloorToInt(Mathf.Repeat(time * loop.framesPerSecond, loop.frames.Length));
            loop.renderer.sprite = loop.frames[frame];
            if (loop.drift == 0) continue;

            float wave = Mathf.Sin(time * 1.7f);
            loop.renderer.transform.localPosition = loop.home + new Vector3(wave * loop.drift, wave * .08f);
            Color tint = loop.tint;
            tint.a *= .78f + wave * .22f;
            loop.renderer.color = tint;
        }
    }
}
