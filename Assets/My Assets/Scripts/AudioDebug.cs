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
using UnityEngine.UI;

public class VRDebugText : MonoBehaviour
{
    public AudioBeatController driver;
    public Transform xrCamera;
    public float distance = 1.2f;
    Text text;

    void Start()
    {
        text = GetComponentInChildren<Text>();
    }

    void LateUpdate()
    {
        if (!driver || !xrCamera) return;

        // Follow camera
        transform.position = xrCamera.position + xrCamera.forward * distance;
        transform.rotation = Quaternion.LookRotation(xrCamera.forward);

        // Show values
        text.text =
            $"Bass: {driver.bass:F3}\n" +
            $"Mid: {driver.mid:F3}\n" +
            $"High: {driver.high:F3}\n" +
            $"BassEnv: {driver.bassEnv:F3}\n" +
            $"Gain: {(driver.sensitivity):F2}";
    }
}
