using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class changer_text_2 : MonoBehaviour
{
    public UnityEngine.UI.Text dis;
    public GameObject Tracker;
    private Vector3 initialPosition;
    private Vector3 currentPosition;
    private Vector3 initialDistance;
    private Quaternion currentRotation;
    private float startTime;
    private string filePath;
    private int frameCount = 0;
    private float lastTime = 0f;
    private float samplingRate = 0f;
    private float targetSamplingRate = 1000f; // 提高目標取樣率

    private Queue<string> dataQueue = new Queue<string>();
    private Thread writeThread;
    private bool isRunning = true;

    void Start()
    {
        startTime = Time.time;
        lastTime = startTime;
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"tracking_data_2_{timestamp}.csv";
        filePath = Path.Combine(Application.dataPath, "data", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath));
        WriteToCSV("Time, X axis (unit meter), Y axis (unit meter), Z axis (unit meter), Quaternion X, Quaternion Y, Quaternion Z, Quaternion W, Euler X, Euler Y, Euler Z, Sampling Rate");

        Application.targetFrameRate = -1; // 解除幀率限制
        QualitySettings.vSyncCount = 0; // 關閉垂直同步
        Time.fixedDeltaTime = 0.001f; // 設置固定更新間隔為1ms（1000Hz）

        if (Tracker != null)
        {
            initialPosition = Tracker.transform.position;
        }

        // 啟動寫入線程
        writeThread = new Thread(WriteThread);
        writeThread.Start();
    }

    void OnDestroy()
    {
        isRunning = false;
        writeThread.Join();
    }

    void Update()
    {
        UpdateTracking();
    }

    void UpdateTracking()
    {
        if (Tracker != null && initialPosition != null)
        {
            currentPosition = Tracker.transform.position;
            currentRotation = Tracker.transform.rotation;
            initialDistance = currentPosition - initialPosition;
            float elapsedTime = Time.time - startTime;
            float distance = Vector3.Distance(initialPosition, currentPosition);
            Vector3 eulerRotation = currentRotation.eulerAngles;

            frameCount++;
            if (Time.time - lastTime >= 1f)
            {
                samplingRate = frameCount / (Time.time - lastTime);
                frameCount = 0;
                lastTime = Time.time;
            }

            string setText = $"直線距離: {distance:F3}\nX axis (unit meter): {initialDistance.x:F3}\nY axis (unit meter): {initialDistance.y:F3}\nZ axis (unit meter): {initialDistance.z:F3}\nQuaternion X: {currentRotation.x:F3}\nQuaternion Y: {currentRotation.y:F3}\nQuaternion Z: {currentRotation.z:F3}\nQuaternion W: {currentRotation.w:F3}\nEuler X: {eulerRotation.x:F3}\nEuler Y: {eulerRotation.y:F3}\nEuler Z: {eulerRotation.z:F3}\n取樣率: {samplingRate:F2} Hz";
            dis.text = setText;

            string csvData = $"{elapsedTime},{initialDistance.x},{initialDistance.y},{initialDistance.z},{currentRotation.x},{currentRotation.y},{currentRotation.z},{currentRotation.w},{eulerRotation.x},{eulerRotation.y},{eulerRotation.z},{samplingRate}";
            lock (dataQueue)
            {
                dataQueue.Enqueue(csvData);
            }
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
        File.AppendAllText(filePath, data + "\n");
    }
}