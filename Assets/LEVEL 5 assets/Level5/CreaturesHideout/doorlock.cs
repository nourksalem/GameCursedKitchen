using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class doorlock : MonoBehaviour
{
     public Animator lockAnimator;

    public void PlayLockEffect()
    {
        lockAnimator.SetTrigger("Shake");
    }
    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
