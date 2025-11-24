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

public class BeatTransform : MonoBehaviour
{
    public AudioBeatController driver;
    public Vector3 baseScale = Vector3.one;
    public float bassAmount = 0.5f;
    public bool move = false;
    public bool circular = false;
    public bool rotate = false;
    public bool useOsc = false;
    public float moveAmplitude = 0.1f;
    public float speed = 1.0f;
    public float speedY = 0.0f;
    
    private float oscBass = 0.0f;
    private float oscTime = 0.0f;
    private Vector3 p0; // original position

   void Start()
    {
        // Store the starting local position once
        p0 = transform.localPosition;
    }
    public void SetOSCBass(float v)
    {
        Debug.Log("bass osc received: " + v);
        oscBass = v;
    }
    public void SetOSCTime(float v)
    {
        Debug.Log("osc time received: " + v);
        oscBass = v;
    }
    void Update()
    {
        if (!driver) return;

        oscTime = Shader.GetGlobalFloat("_BassTime");
        oscBass = Shader.GetGlobalFloat("_BassHit");

        if (move)
        {
            float beatTime = driver.beatTime;
            if (useOsc) beatTime += .5f * oscTime;

            // Copy the position, modify, then assign back
            Vector3 pos = p0;
            pos.z += Mathf.Sin(beatTime * speed) * moveAmplitude; // animated vertical motion
            if(circular)
            {
                pos.x += Mathf.Cos(beatTime * speed) * moveAmplitude; // animated vertical motion
                pos.y += Mathf.Sin(driver.beatTime* speedY) * moveAmplitude; // animated vertical motion
            }
            transform.localPosition = pos;
        }
        else
        {
            Debug.Log("osc bass: " + oscBass);
            float bass = useOsc ? oscBass : driver.bass;
            float s = 1f + bass * bassAmount;
            transform.localScale = baseScale * s;
        }
        if(rotate) {
            Vector3 rotationSpeed = new Vector3(45f, 90f, 0f);
            transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}

