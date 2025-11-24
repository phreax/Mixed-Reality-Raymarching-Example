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

public class AudioUIBinder : MonoBehaviour
{
    public AudioBeatController driver;
    public Slider gain, sensitivity, baseSpeed, beatIntensity, riseLerp, fallLerp;//, attack, hold, decay, baseSpeed, beatIntensity;

    void Start()
    {
        gain.onValueChanged.AddListener(v => driver.gain  = v);
        sensitivity.onValueChanged.AddListener(v => driver.sensitivity  = v);
        baseSpeed.onValueChanged.AddListener(v => driver.baseSpeed  = v);
        beatIntensity.onValueChanged.AddListener(v => driver.beatIntensity  = v);
        riseLerp.onValueChanged     .AddListener(v => driver.riseLerp       = v);
        fallLerp.onValueChanged     .AddListener(v => driver.fallLerp       = v);
        // attack.onValueChanged     .AddListener(v => driver.attack       = v);
        // hold.onValueChanged       .AddListener(v => driver.hold         = v);
        // decay.onValueChanged      .AddListener(v => driver.decay        = v);
        // baseSpeed.onValueChanged  .AddListener(v => driver.baseSpeed    = v);
        // beatIntensity.onValueChanged.AddListener(v => driver.beatIntensity = v);
    }
}
