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

[RequireComponent(typeof(Renderer))]
public class AudioMaterialBinder : MonoBehaviour
{
    public AudioBeatController driver;

    Renderer rend;
    MaterialPropertyBlock mpb;

    static readonly int BeatTimeID   = Shader.PropertyToID("_BeatTime");
    static readonly int AudioBandsID = Shader.PropertyToID("_AudioBands");
    static readonly int AudioHitsID  = Shader.PropertyToID("_AudioHits");

    void Awake()
    {
        rend = GetComponent<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (!driver || !rend) return;

        // Update MaterialPropertyBlock values
        mpb.SetFloat(BeatTimeID, driver.beatTime);
        mpb.SetVector(AudioBandsID, new Vector4(driver.bass, driver.mid, driver.high, 0));
        mpb.SetVector(AudioHitsID, new Vector4(driver.bassEnv, driver.midEnv, driver.highEnv, 0));

        rend.SetPropertyBlock(mpb);
    }
}
