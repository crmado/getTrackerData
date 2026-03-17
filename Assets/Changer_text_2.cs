using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System;
using System.Threading;
using System.Text;

public class changer_text_2 : MonoBehaviour
{
    public UnityEngine.UI.Text dis;
    public GameObject Tracker;
    private Vector3 initialPosition;
    private Vector3 currentPosition;
    private Vector3 initialDistance;
    private Quaternion initialRotation;
    private Quaternion currentRotation;
    private float startTime;
    private string filePath;

    private int frameCount = 0;
    private float lastTime = 0f;
    private float samplingRate = 0f;
    private float targetSamplingRate = 200f; // 目標採樣率設置為 200Hz

    private Queue<string> dataQueue = new Queue<string>();
    private Thread writeThread;
    private bool isRunning = true;

    private StringBuilder stringBuilder = new StringBuilder();

    void Start()
    {
        startTime = Time.time;
        lastTime = startTime;

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"tracking_data_2_{timestamp}.csv";
        filePath = Path.Combine(UnityEngine.Application.dataPath, "data", fileName);

        UnityEngine.Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        Time.fixedDeltaTime = 1f / targetSamplingRate; // 設置固定更新間隔為 1/200 秒

        if (Tracker != null)
        {
            initialPosition = Tracker.transform.position;
            initialRotation = Tracker.transform.rotation;
        }

        writeThread = new Thread(WriteThread);
        writeThread.Start();

        if (dis == null)
        {
            UnityEngine.Debug.LogError("UI Text component not assigned!");
        }

        if (Tracker == null)
        {
            UnityEngine.Debug.LogError("Tracker GameObject not assigned!");
        }

        string dataPath = Path.Combine(UnityEngine.Application.dataPath, "data");
        if (!Directory.Exists(dataPath))
        {
            Directory.CreateDirectory(dataPath);
        }

        WriteToCSV("Time,X axis (m),Y axis (m),Z axis (m),Quaternion X,Quaternion Y,Quaternion Z,Quaternion W,Euler X,Euler Y,Euler Z,Sampling Rate");

        StartCoroutine(UpdateUI());
    }

    void OnDestroy()
    {
        isRunning = false;
        writeThread.Join();
    }

    void FixedUpdate()
    {
        if (Tracker == null)
        {
            return;
        }
        UpdateTracking();
    }

    void UpdateTracking()
    {
        if (Tracker != null)
        {
            currentPosition = Tracker.transform.position;
            currentRotation = Tracker.transform.rotation;
            initialDistance = currentPosition - initialPosition;
            float elapsedTime = Time.time - startTime;
            Vector3 eulerRotation = currentRotation.eulerAngles;

            frameCount++;
            if (Time.time - lastTime >= 0.5f) // 每 0.5 秒更新採樣率
            {
                samplingRate = frameCount / (Time.time - lastTime);
                frameCount = 0;
                lastTime = Time.time;
            }

            stringBuilder.Clear();
            stringBuilder.AppendFormat("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11}",
                elapsedTime, initialDistance.x, initialDistance.y, initialDistance.z,
                currentRotation.x, currentRotation.y, currentRotation.z, currentRotation.w,
                eulerRotation.x, eulerRotation.y, eulerRotation.z, samplingRate);

            lock (dataQueue)
            {
                dataQueue.Enqueue(stringBuilder.ToString());
            }
        }
    }

    IEnumerator UpdateUI()
    {
        while (true)
        {
            if (Tracker != null)
            {
                float distance = Vector3.Distance(initialPosition, currentPosition);
                stringBuilder.Clear();
                stringBuilder.AppendFormat("直線距離: {0:F3}\n", distance);
                stringBuilder.AppendFormat("X axis (m): {0:F3}\n", initialDistance.x);
                stringBuilder.AppendFormat("Y axis (m): {0:F3}\n", initialDistance.y);
                stringBuilder.AppendFormat("Z axis (m): {0:F3}\n", initialDistance.z);
                stringBuilder.AppendFormat("Quaternion: ({0:F3}, {1:F3}, {2:F3}, {3:F3})\n",
                    currentRotation.x, currentRotation.y, currentRotation.z, currentRotation.w);
                stringBuilder.AppendFormat("Euler: ({0:F3}, {1:F3}, {2:F3})\n",
                    currentRotation.eulerAngles.x, currentRotation.eulerAngles.y, currentRotation.eulerAngles.z);
                stringBuilder.AppendFormat("取樣率: {0:F2} Hz", samplingRate);

                dis.text = stringBuilder.ToString();
            }
            yield return new WaitForSeconds(0.1f); // 每 100ms 更新一次 UI
        }
    }

    void WriteThread()
    {
        while (isRunning)
        {
            if (dataQueue.Count > 0)
            {
                string data;
                lock (dataQueue)
                {
                    data = dataQueue.Dequeue();
                }
                File.AppendAllText(filePath, data + "\n");
            }
            else
            {
                Thread.Sleep(1);
            }
        }
    }

    void WriteToCSV(string data)
    {
        try
        {
            File.AppendAllText(filePath, data + "\n");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error writing to CSV: {e.Message}");
        }
    }
}