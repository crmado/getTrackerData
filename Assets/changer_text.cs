using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System;
using System.Threading;
using System.Text;
using Valve.VR;

public class changer_text : MonoBehaviour
{
    public UnityEngine.UI.Text dis;
    public GameObject Tracker;
    //public UnityEngine.UI.Button resetButton; // 新增這一行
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

    private Queue<string> dataQueue = new Queue<string>();
    private Thread writeThread;
    private bool isRunning = true;

    private StringBuilder stringBuilder = new StringBuilder();
    private SteamVR_TrackedObject trackedObject;

    void Start()
    {
        startTime = Time.time;
        lastTime = startTime;

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"tracking_data_1_{timestamp}.csv";
        filePath = Path.Combine(UnityEngine.Application.dataPath, "data", fileName);

        trackedObject = Tracker.GetComponent<SteamVR_TrackedObject>();
        if (trackedObject == null)
        {
            Debug.LogError("No SteamVR_TrackedObject found on Tracker!");
            return;
        }

        // 等待 SteamVR 完全初始化並獲得有效數據
        StartCoroutine(WaitForValidPose());

        // 使用世界座標
        initialPosition = Tracker.transform.position;
        initialRotation = Tracker.transform.rotation;

        // 重要：確保這些值被正確設定
        Debug.Log($"Initial Position: {initialPosition}");
        Debug.Log($"Initial Rotation: {initialRotation}");

        //// 設定按鈕點擊事件
        //if (resetButton != null)
        //{
        //    resetButton.onClick.AddListener(ResetInitialPosition);
        //}
        //else
        //{
        //    Debug.LogError("Reset Button not assigned!");
        //}

        // 添加更多除錯資訊
        StartCoroutine(LogTrackerStatus());

        writeThread = new Thread(WriteThread);
        writeThread.Start();

        string dataPath = Path.Combine(UnityEngine.Application.dataPath, "data");
        if (!Directory.Exists(dataPath))
        {
            Directory.CreateDirectory(dataPath);
        }

        WriteToCSV("Time,X axis (m),Y axis (m),Z axis (m),Quaternion X,Quaternion Y,Quaternion Z,Quaternion W,Euler X,Euler Y,Euler Z,Sampling Rate");

        StartCoroutine(UpdateUI());
    }

    IEnumerator LogTrackerStatus()
    {
        while (true)
        {
            if (Tracker != null && trackedObject != null)
            {
                Debug.Log($"Tracker Status:\n" +
                         $"Is Valid: {trackedObject.isValid}\n" +
                         $"Position: {Tracker.transform.position}\n" +
                         $"Initial Position: {initialPosition}\n" +
                         $"Distance: {initialDistance}");
            }
            yield return new WaitForSeconds(5f); // 每 5 秒記錄一次
        }
    }

    IEnumerator WaitForValidPose()
    {
        // 等待追蹤器獲得有效姿態
        while (!trackedObject.isValid)
        {
            yield return new WaitForSeconds(0.1f);
        }

        // 獲得初始位置
        initialPosition = Tracker.transform.localPosition;
        initialRotation = Tracker.transform.localRotation;
        currentPosition = initialPosition;
        currentRotation = initialRotation;
        initialDistance = Vector3.zero;

        Debug.Log($"Initial position set to: {initialPosition}");
    }

    void OnDestroy()
    {
        isRunning = false;
        writeThread.Join();
    }

    void Update()
    {
        if (Tracker == null || !trackedObject.isValid)
        {
            return;
        }

        // 使用世界座標
        currentPosition = Tracker.transform.position;
        currentRotation = Tracker.transform.rotation;

        // 計算相對位移
        initialDistance = currentPosition - initialPosition;

        float currentTime = Time.time;
        frameCount++;
        if (currentTime - lastTime >= 0.5f)
        {
            samplingRate = frameCount / (currentTime - lastTime);
            frameCount = 0;
            lastTime = currentTime;
        }

        if (frameCount % 3 == 0) // 降低記錄頻率
        {
            UpdateTracking();
        }
    }

    public void ResetInitialPosition()
    {
        initialPosition = Tracker.transform.position;
        initialRotation = Tracker.transform.rotation;
        initialDistance = Vector3.zero;
        Debug.Log("Position Reset");
    }

    void UpdateTracking()
    {
        float elapsedTime = Time.time - startTime;
        Vector3 eulerRotation = currentRotation.eulerAngles;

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

    IEnumerator UpdateUI()
    {
        while (true)
        {
            if (Tracker != null && trackedObject.isValid)
            {
                float distance = Vector3.Distance(Vector3.zero, initialDistance);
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
            yield return new WaitForSeconds(0.1f);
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