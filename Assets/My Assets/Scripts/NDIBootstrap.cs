// Copyright (c) 2025 Michael Thomas
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
//

using UnityEngine;

/// <summary>
/// Sets environment variables for NDI before anything else runs.
/// Place this script in your first-loaded scene.
/// </summary>
public class NDIBootstrap : MonoBehaviour
{
    [Header("NDI Discovery Configuration")]
    [Tooltip("IP of the machine running NDI Discovery Server (e.g., your PC). Leave empty to disable.")]
    public string discoveryServerIp = "192.168.1.10";

    [Tooltip("Enable verbose NDI debug logging.")]
    public bool enableDebugLogging = false;

    [Tooltip("Optional: force IPv4 or IPv6 (leave empty for default).")]
    public string ndiNetworkAdapter = ""; // e.g. "ipv4" or "ipv6"

    [Tooltip("Optional: specify NDI recv queue depth (default: 4).")]
    public int recvQueueDepth = 4;

    void Awake()
    {
        ApplyConfiguration();
        DontDestroyOnLoad(this.gameObject);
    }

    void ApplyConfiguration()
    {
        if (!string.IsNullOrEmpty(discoveryServerIp))
        {
            System.Environment.SetEnvironmentVariable("NDI_DISCOVERY_SERVER", discoveryServerIp);
            Debug.Log($"[NDI] Discovery Server set to {discoveryServerIp}");
        }

        if (enableDebugLogging)
        {
            System.Environment.SetEnvironmentVariable("NDI_DEBUG", "true");
            Debug.Log("[NDI] Debug logging enabled");
        }

        if (!string.IsNullOrEmpty(ndiNetworkAdapter))
        {
            System.Environment.SetEnvironmentVariable("NDI_NETWORK_INTERFACES", ndiNetworkAdapter);
            Debug.Log($"[NDI] Network interface forced to {ndiNetworkAdapter}");
        }

        System.Environment.SetEnvironmentVariable("NDI_RECV_QUEUE_DEPTH", recvQueueDepth.ToString());
        Debug.Log($"[NDI] Receive queue depth set to {recvQueueDepth}");
    }
}
