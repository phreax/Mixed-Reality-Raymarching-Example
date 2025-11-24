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

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;

public class EnableMulticastLock : MonoBehaviour
{
    AndroidJavaObject _lock;

    void Awake()
    {
        const string perm = "android.permission.CHANGE_WIFI_MULTICAST_STATE";
        if (!Permission.HasUserAuthorizedPermission(perm))
            Permission.RequestUserPermission(perm);

        using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var wifi = activity.Call<AndroidJavaObject>("getSystemService", "wifi"))
        {
            _lock = wifi.Call<AndroidJavaObject>("createMulticastLock", "ndi");
            _lock.Call("acquire");
        }
    }

    void OnDestroy() { try { _lock?.Call("release"); } catch {} }
}
#endif

