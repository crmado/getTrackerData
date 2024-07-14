using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class LineRendering : MonoBehaviour
{
    public GameObject target; 
    public LineRenderer lineRenderer;
    public float updateInterval = 0.1f;
    public float pointLifetime = 1f;


    private List<Vector3> positions = new List<Vector3>();
    private Queue<float> pointCreationTimes = new Queue<float>();

    void Start()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        StartCoroutine(UpdatePath());
    }

    IEnumerator UpdatePath()
    {
        yield return new WaitForSeconds(3);
        while (true)
        {
            if (target.transform != null)
            {
                positions.Add(target.transform.position);
                /*pointCreationTimes.Enqueue(Time.time);

                while (pointCreationTimes.Count > 0 && Time.time - pointCreationTimes.Peek() > pointLifetime)
                {
                    pointCreationTimes.Dequeue();
                    positions.RemoveAt(0);
                }*/

                lineRenderer.positionCount = positions.Count; 
                lineRenderer.SetPositions(positions.ToArray()); 
            }

            yield return new WaitForSeconds(updateInterval); 
        }
    }
}
