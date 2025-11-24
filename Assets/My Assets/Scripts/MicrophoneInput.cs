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

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MicrophoneInput : MonoBehaviour
{
    public AudioSource source;
    private string mic;
    public Microphone micro;
    public int sampleRate = 48000;
    public int maxDelay = 4800;
    // Start is called before the first frame update
    void Start()
    {

#if UNITY_EDITOR
        mic = Microphone.devices[Microphone.devices.Length - 1];
#elif UNITY_ANDROID
        mic = Microphone.devices[0];     
#else
        mic = Microphone.devices[Microphone.devices.Length - 1];
#endif

    }

    // Update is called once per frame
    void Update()
    {

        if (!Microphone.IsRecording(mic))
        {

            source.clip = Microphone.Start(mic, true, 1, sampleRate);
            //while (!(Microphone.GetPosition(mic) > 0)) { }
            StartCoroutine(MicrophoneSyncCheck());
            source.loop = true;
            // source.mute = true;
            source.Play();
        }
        else
        {
            int micSamples = Microphone.GetPosition(mic);
            int delay = Mathf.Min(Mathf.Abs((micSamples - source.timeSamples)), Mathf.Abs(micSamples + sampleRate - source.timeSamples), Mathf.Abs(micSamples - source.timeSamples - sampleRate));
            if (delay > maxDelay)
            {
                Debug.Log("Calculated delay:" + delay + "; playhead time = " + source.time * 48000 + "; recording time = " + Microphone.GetPosition(mic));
                source.timeSamples = micSamples;
            }
        }


        //while (!(Microphone.GetPosition(mic) > 0)) { }
    }

    IEnumerator MicrophoneSyncCheck()
    {

        while (!(Microphone.GetPosition(mic) > 0)) { }
        Debug.Log(mic.ToString() + " position = " + Microphone.GetPosition(mic));
        yield return null;

    }

    void OnDestroy()
    {
        Microphone.End(mic);
        source.Stop();
        StopAllCoroutines();
    }

    void OnDisable()
    {
        Microphone.End(mic);
        source.Stop();
        StopAllCoroutines();
    }
}
