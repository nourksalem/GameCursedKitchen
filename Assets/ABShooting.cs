using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ABShooting : MonoBehaviour
{
    // Start is called before the first frame update
    public KeyCode Return;
    public Transform shootingPoint;
    public GameObject bullet;
    public SpriteRenderer sr;
    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(Return)){
        Shooting();
        }
    }
    public void Shooting(){
        Instantiate(bullet, shootingPoint.position, shootingPoint.rotation);
    }
}
