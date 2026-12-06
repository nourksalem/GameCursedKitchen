using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public static bool[] ingredients = new bool[5];
    public static bool hasBucket = false;
    public static bool bucketFull = false;

    public Image[] ingredientSlots;
    public Image bucketSlot;
    public Sprite bucketEmpty;
    public Sprite bucketWithHerb;

    public bool startOfLevel3 = true;
    public bool testingLevel3Alone = true;

    void Start()
    {
        if (startOfLevel3)
        {
        hasBucket = false;
        bucketFull = false;
        ingredients[2] = false;
        }

        if (testingLevel3Alone)
        {
            ingredients[0] = true;
            ingredients[1] = true;
        }
    }

    void Update()
    {
        for (int i = 0; i < ingredientSlots.Length; i++)
        {
            ingredientSlots[i].enabled = ingredients[i];
        }

        bucketSlot.enabled = hasBucket;

        if (bucketFull)
        {
            bucketSlot.sprite = bucketWithHerb;
        }
        else
        {
            bucketSlot.sprite = bucketEmpty;
        }
    }
}