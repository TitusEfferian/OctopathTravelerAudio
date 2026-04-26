using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(AudioSource))]
public class MusicSystem : MonoBehaviour
{
    [SerializeField] private CharacterTheme[] themes;
    private AudioSource audioSource;
    private CharacterTheme currentTheme;

    private bool pendingBuildUp;
    private CharacterTheme.BuildUpPath activePath;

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
            if (theme.buildUpPaths == null)
            {
                continue;
            }
            foreach (var path in theme.buildUpPaths)
            {
                if (path != null && path.battleClip != null)
                {
                    path.battleClip.LoadAudioData();
                }
            }
        }
    }

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        foreach (var theme in themes)
        {
            if (theme == null)
            {
                continue;
            }
            var capturedTheme = theme;

            // Bind one main button per theme
            var mainBtn = root.Q<Button>(capturedTheme.mainButtonName);
            if (mainBtn != null)
            {
                Action handler = () => PlayTheme(capturedTheme);
                mainBtn.clicked += handler;
                subscriptions.Add((mainBtn, handler));
            }

            // Bind one button per build-up path
            if (capturedTheme.buildUpPaths == null)
            {
                continue;
            }
            foreach (var path in capturedTheme.buildUpPaths)
            {
                if (path == null || string.IsNullOrEmpty(path.buttonName))
                {
                    continue;
                }
                var capturedPath = path;
                var buildBtn = root.Q<Button>(capturedPath.buttonName);
                if (buildBtn == null)
                {
                    continue;
                }
                Action handler = () => RequestBuildUp(capturedTheme, capturedPath);
                buildBtn.clicked += handler;
                subscriptions.Add((buildBtn, handler));
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (currentTheme == null || !audioSource.isPlaying)
        {
            return;
        }

        float currentTime = audioSource.time;

        // (1) build-up jump on next bar boundary
        if (pendingBuildUp && activePath != null && MarkerCrossed(lastTime, currentTime))
        {
            audioSource.time = activePath.buildUpJumpTo;
            pendingBuildUp = false;
            isLoopingMain = false;
            lastTime = activePath.buildUpJumpTo;
            return;
        }

        // (2) main loop wrap
        if (isLoopingMain && currentTime >= currentTheme.loopEnd)
        {
            audioSource.time = currentTheme.loopStart;
            lastTime = currentTheme.loopStart;
            return;
        }

        // (3) battle clip swap at end of build-up
        if (!isLoopingMain
            && activePath != null
            && activePath.battleClip != null
            && audioSource.clip != activePath.battleClip
            && currentTime >= activePath.buildUpEnd)
        {
            audioSource.clip = activePath.battleClip;
            audioSource.loop = false;
            audioSource.time = activePath.battleLoopStart;
            audioSource.Play();
            isLoopingBattle = true;
            lastTime = activePath.battleLoopStart;
            return;
        }

        // (4) battle loop wrap
        if (isLoopingBattle && activePath != null && currentTime >= activePath.battleLoopEnd)
        {
            audioSource.time = activePath.battleLoopStart;
            lastTime = activePath.battleLoopStart;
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
        activePath = null;
        isLoopingMain = true;
        isLoopingBattle = false;
        lastTime = theme.loopStart;
    }

    private void RequestBuildUp(CharacterTheme theme, CharacterTheme.BuildUpPath path)
    {
        if (currentTheme != theme || !audioSource.isPlaying) return;
        if (!isLoopingMain) return;
        pendingBuildUp = true;
        activePath = path;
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
