using UnityEngine;

// The pack's one-shot effects (Spill, CollectSparkle, ShadowVanish) hold their last frame; this removes a spawned copy
// once its four frames have played (README: "Disable/destroy one-shot effects after playback").
public class OneShotEffect : MonoBehaviour
{
    public float lifetime = 0.55f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }
}
