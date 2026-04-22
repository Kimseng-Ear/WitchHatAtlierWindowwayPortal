using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;
using UnityEngine;
using Newtonsoft.Json;

public class HandDataReceiver : MonoBehaviour
{
    [Header("Connection Settings")]
    public string host = "127.0.0.1";
    public int port = 5005;

    private TcpClient client;
    private Thread receiveThread;
    private bool isRunning = false;

    // Thread-safe queue to hold incoming hand data strings
    private ConcurrentQueue<string> dataQueue = new ConcurrentQueue<string>();

    public event Action<string> OnDataReceived;

    void Start()
    {
        ConnectToServer();
    }

    private void ConnectToServer()
    {
        try
        {
            isRunning = true;
            receiveThread = new Thread(new ThreadStart(ListenForData));
            receiveThread.IsBackground = true;
            receiveThread.Start();
            Debug.Log("TCP Receiver started...");
        }
        catch (Exception e)
        {
            Debug.LogError("Error starting TCP Receiver: " + e.Message);
        }
    }

    private void ListenForData()
    {
        try
        {
            client = new TcpClient(host, port);
            Byte[] bytes = new Byte[16384]; // Large buffer for landmark data

            using (NetworkStream stream = client.GetStream())
            {
                int length;
                StringBuilder messageBuilder = new StringBuilder();

                while (isRunning && (length = stream.Read(bytes, 0, bytes.Length)) != 0)
                {
                    var incomingData = new byte[length];
                    Array.Copy(bytes, 0, incomingData, 0, length);
                    string chunk = Encoding.UTF8.GetString(incomingData);
                    
                    // Split by newline in case multiple JSONs came in one packet
                    string[] lines = (messageBuilder.Append(chunk).ToString()).Split('\n');
                    
                    // Process all complete lines
                    for (int i = 0; i < lines.Length - 1; i++)
                    {
                        if (!string.IsNullOrEmpty(lines[i]))
                        {
                            dataQueue.Enqueue(lines[i]);
                        }
                    }

                    // Keep the last partial line
                    messageBuilder.Clear();
                    messageBuilder.Append(lines[lines.Length - 1]);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("TCP Client Error (Restarting...): " + e.Message);
            if (isRunning)
            {
                Thread.Sleep(2000); // Wait before retry
                ListenForData();
            }
        }
    }

    void Update()
    {
        // Process ONLY the latest data to prevent input lag (Discard stale frames)
        string latestJson = null;
        while (dataQueue.TryDequeue(out string json))
        {
            latestJson = json;
        }

        if (latestJson != null)
        {
            OnDataReceived?.Invoke(latestJson);
        }
    }

    private void OnApplicationQuit()
    {
        isRunning = false;
        if (client != null) client.Close();
        if (receiveThread != null) receiveThread.Abort();
    }
}
