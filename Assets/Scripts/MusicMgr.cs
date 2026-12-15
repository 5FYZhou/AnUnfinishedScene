using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MusicMgr : SingletonAutomatic<MusicMgr>
{
    private AudioSource bgmMusic = null;
    public float bgmValue = 1f;

    private List<AudioSource> activeSounds = new List<AudioSource>();
    private Stack<AudioSource> poolStack = new Stack<AudioSource>(); // 精简对象池

    public float soundValue = 1f;
    private bool soundIsPlay = true;

    private int maxSoundCount = 10;

    private void Update()
    {
        if (!soundIsPlay)
            return;

        for (int i = activeSounds.Count - 1; i >= 0; i--)
        {
            AudioSource src = activeSounds[i];
            if (src == null)
            {
                activeSounds.RemoveAt(i);
                continue;
            }

            if (!src.isPlaying)
                RecycleSource(src);
        }
    }
    #region 对象池
    // 从池中取 AudioSource
    private AudioSource GetSource()
    {
        AudioSource source;

        if (poolStack.Count > 0)
        {
            source = poolStack.Pop();
            source.gameObject.SetActive(true);
        }
        else
        {
            if (activeSounds.Count >= maxSoundCount)
            {
                source = activeSounds[0];
                activeSounds.RemoveAt(0);
                source.Stop();
            }
            else
            {
                GameObject obj = new GameObject("SoundObj");
                obj.transform.SetParent(this.transform); // 父物体为 MusicMgr
                source = obj.AddComponent<AudioSource>();
            }
        }

        if (!activeSounds.Contains(source))
            activeSounds.Add(source);

        return source;
    }

    // 回收音效
    private void RecycleSource(AudioSource source)
    {
        if (source == null) return;

        source.Stop();
        source.clip = null;
        source.gameObject.SetActive(false);
        activeSounds.Remove(source);
        poolStack.Push(source);
    }
    #endregion

    public string BGMName() => bgmMusic?.clip == null ? "" : bgmMusic.clip.name;

    // 播放背景音乐
    public void PlayBGM(string name)
    {
        if (bgmMusic == null)
        {
            GameObject obj = new GameObject("bgmAudio");
            obj.transform.SetParent(this.transform); // 父物体为 MusicMgr
            bgmMusic = obj.AddComponent<AudioSource>();
        }

        AudioClip clip = Resources.Load<AudioClip>("music/" + name);

        if (bgmMusic.clip != clip || !bgmMusic.isPlaying)
            bgmMusic.clip = clip;

        bgmMusic.loop = true;
        bgmMusic.volume = bgmValue;
        bgmMusic.Play();
    }

    public void StopBGM() => bgmMusic?.Stop();
    public void PauseBGM() => bgmMusic?.Pause();

    public void ChangeBGMValue(float v)
    {
        bgmValue = v;
        if (bgmMusic != null)
            bgmMusic.volume = v;
    }

    // 播放音效
    public void PlaySound(string name, bool isLoop = false, float volume = 1f, float pitch = 1f)
    {
        AudioClip clip = Resources.Load<AudioClip>("sound/" + name);

        if (isLoop)
        {
            // 如果已经在播放该循环音效，则不重复播放
            foreach (var src in activeSounds)
            {
                if (src != null && src.clip != null && src.clip.name == name && src.loop)
                    return;
            }
        }

        AudioSource source = GetSource();
        source.clip = clip;
        source.loop = isLoop;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
    }

    // 停止音效
    public void StopSound(string name)
    {
        for (int i = activeSounds.Count - 1; i >= 0; i--)
        {
            AudioSource src = activeSounds[i];
            if (src != null && src.clip != null && src.clip.name == name)
                RecycleSource(src);
        }
    }

    public void ChangeSoundValue(float v)
    {
        soundValue = v;
        foreach (var s in activeSounds)
            s.volume = v;
    }

    public void PlayOrPauseAllSound(bool isPlay)
    {
        soundIsPlay = isPlay;

        foreach (var s in activeSounds)
        {
            if (s == null) continue;
            if (isPlay) s.Play();
            else s.Pause();
        }
    }

    public void ClearSound()
    {
        for (int i = activeSounds.Count - 1; i >= 0; i--)
            RecycleSource(activeSounds[i]);
        activeSounds.Clear();
    }

}
