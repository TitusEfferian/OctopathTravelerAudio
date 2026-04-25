using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(AudioSource))]
public class MusicSystem : MonoBehaviour
{
    [SerializeField] private CharacterTheme[] themes;
    [SerializeField] private string buildUpButtonName = "Battle1";
    private AudioSource audioSource;
    private CharacterTheme currentTheme;

    private bool pendingBuildUp;
    private bool isLoopingMain;
    private bool isLoopingBattle;
    private float lastTime;

    private readonly List<(Button button, Action handler)> subscriptions = new();

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Preload all clips so first play has no decode glitch.
        foreach (var theme in themes)
        {
            if (theme == null)
            {
                continue;
            }
            if (theme.mainLoopClip != null)
            {
                theme.mainLoopClip.LoadAudioData();
            }
            if (theme.battleClip != null)
            {
                theme.battleClip.LoadAudioData();
            }
        }
    }
    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        // Bind one main button per theme
        foreach (var theme in themes)
        {
            if (theme == null)
            {
                continue;
            }
            var capturedTheme = theme;
            var mainBtn = root.Q<Button>(capturedTheme.mainButtonName);
            if (mainBtn != null)
            {
                Action handler = () => PlayTheme(capturedTheme);
                mainBtn.clicked += handler;
                subscriptions.Add((mainBtn, handler));
            }
        }

        // Bind one global build-up button
        var buildBtn = root.Q<Button>(buildUpButtonName);
        if (buildBtn != null)
        {
            Action handler = () => RequestBuildUp();
            buildBtn.clicked += handler;
            subscriptions.Add((buildBtn, handler));

        }
    }
    // Update is called once per frame
    void Update()
    {
        if(currentTheme == null || !audioSource.isPlaying)
        {
            return;
        }

        float currentTime = audioSource.time;
        // (1) build-up jump on next bar boundary
        if (pendingBuildUp && MarkerCrossed(lastTime ,currentTime))
        {
            audioSource.time = currentTheme.buildUpJumpTo;
            pendingBuildUp = false;
            isLoopingMain = false;
            lastTime = currentTheme.buildUpJumpTo;
            return;
        }

        // (2) main loop wrap
        if(isLoopingMain&&currentTime>=currentTheme.loopEnd)
        {
            audioSource.time = currentTheme.loopStart;
            lastTime = currentTheme.loopStart;
            return;
        }

        // (3) battle clip swap at end of build-up
        if(!isLoopingMain && currentTheme.battleClip != null && audioSource.clip != currentTheme.battleClip && currentTime>=currentTheme.buildUpEnd)
        {
            audioSource.clip = currentTheme.battleClip;
            audioSource.loop = false;
            audioSource.time = currentTheme.battleLoopStart;
            audioSource.Play();
            isLoopingBattle = true;
            lastTime = currentTheme.battleLoopStart;
            return;
        }

        // (4) battle loop wrap
        if(isLoopingBattle && currentTime>=currentTheme.battleLoopEnd)
        {
            audioSource.time = currentTheme.battleLoopStart;
            lastTime = currentTheme.battleLoopStart;
            return;
        }
        lastTime = currentTime;
    }

    void OnDisable()
    {
        foreach (var (button, handler) in subscriptions)
        {
            if (button != null)
            {
                button.clicked -= handler;
            }
        }
        subscriptions.Clear();
    }


    private void PlayTheme(CharacterTheme theme)
    {
        currentTheme = theme;
        audioSource.clip = theme.mainLoopClip;
        audioSource.loop = false;
        audioSource.time = theme.loopStart;
        audioSource.Play();

        pendingBuildUp = false;
        isLoopingMain = true;
        isLoopingBattle = false;
        lastTime = theme.loopStart;
    }

    private void RequestBuildUp()
    {
        if (currentTheme == null || !audioSource.isPlaying) return;
        pendingBuildUp = true;
    }

    private bool MarkerCrossed(float prev, float curr)
    {
        if (curr >= prev)
        {
            return AnyMarketIn(prev, curr);

        }

        return AnyMarketIn(prev, currentTheme.loopEnd) || AnyMarketIn(currentTheme.loopStart, curr);
    }

    private bool AnyMarketIn(float lo, float hi)
    {
        float offset = currentTheme.gridOffset;
        float barLength = currentTheme.BarLength;

        float bar;
        if (lo <= offset)
        {
            bar = offset;
        }
        else
        {
            bar = offset + Mathf.Ceil((lo - offset) / barLength) * barLength;
        }
        return bar < hi;
    }
}
