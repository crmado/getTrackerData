using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class test : MonoBehaviour
{
    public GameObject Tracker;

    private void Start()
    {
        Vector3 position = Tracker.transform.position;
        Debug.Log("position="+position.x);
    }

    private void Update()
    {

    }
}
