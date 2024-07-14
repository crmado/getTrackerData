using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System;
using System.Threading;

public class changer_text : MonoBehaviour
{
    public UnityEngine.UI.Text dis; // 定義一個公共變數，用於引用UI Text元件
    public GameObject Tracker; // 定義一個公共變數，用於引用要追蹤的GameObject
    private Vector3 initialPosition; // 用於存儲Tracker的初始位置
    private Vector3 currentPosition; // 用於存儲Tracker的當前位置
    private Vector3 initialDistance; // 用於存儲初始位置和當前位置的距離差
    private Quaternion initialRotation; // 用於存儲 Tracker 的初始旋轉
    private Quaternion currentRotation; // 用於存儲 Tracker 的當前旋轉
    private float startTime; // 用於存儲開始時間
    private string filePath; // 文件路徑
    int i = 0; // 用於確保初始位置只被設置一次

    private int frameCount = 0; // 用於計算幀數
    private float lastTime = 0f; // 用於計算取樣率的上一次時間
    private float samplingRate = 0f; // 取樣率
    private float targetSamplingRate = 100f; // 目標取樣率，例如 100Hz

    private Queue<string> dataQueue = new Queue<string>();
    private Thread writeThread;
    private bool isRunning = true;

    void Start()
    {
        // 當腳本啟動時設置開始時間
        startTime = Time.time;
        lastTime = startTime;

        // 生成帶有時間戳記的檔案名稱
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"tracking_data_{timestamp}.csv";
        filePath = Path.Combine(Application.dataPath, "data", fileName);
        // 寫入CSV檔案標頭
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