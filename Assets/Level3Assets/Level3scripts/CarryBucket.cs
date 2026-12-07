using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarryBucket : MonoBehaviour
{
    public RuntimeAnimatorController normalController;
    public AnimatorOverrideController bucketController;

    private Animator anim;
    private bool carrying = false;

    void Start()
    {
        anim = GetComponent<Animator>();
        anim.runtimeAnimatorController = normalController;
    }

    void Update()
    {
        if (Inventory.hasBucket == true && carrying == false)
        {
            carrying = true;
            anim.runtimeAnimatorController = bucketController;
        }
        else if (Inventory.hasBucket == false && carrying == true)
        {
            carrying = false;
            anim.runtimeAnimatorController = normalController;
        }
    }
}