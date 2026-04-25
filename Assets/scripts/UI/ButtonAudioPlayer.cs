using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ButtonAudioPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip mainLoopClip;
    [SerializeField] private AudioClip battleClip;

    [Tooltip("loop region start, in seconds")]
    [SerializeField] private float loopStart = 0f;

    [Tooltip("loop region end, in seconds. Playback wraps from here back to loopStart")]
    [SerializeField] private float loopEnd = 26f;

    [Tooltip("where to jump to when the build up")]
    [SerializeField] private float buildUpJumpTo = 27f;

    [Tooltip("when build-up section ends. At this time, playback automatically swaps to battleClip.")]
    [SerializeField] private float buildUpEnd = 40f;

    [Tooltip("battle loop region start, in seconds (within battleClip). Battle music starts here on swap.")]
    [SerializeField] private float battleLoopStart = 0f;

    [Tooltip("battle loop region end, in seconds (within battleClip). Battle music wraps from here back to battleLoopStart.")]
    [SerializeField] private float battleLoopEnd = 60f;

    [Tooltip("Tempo of the music in beats per minute")]
    [SerializeField] private float bpm = 164f;

    [Tooltip("Beats per bar (4 for 4/4 time signature)")]
    [SerializeField] private int beatsPerBar = 4;

    [Tooltip("Time offset (in seconds) of bar 0. Use this to align the bar grid to the music's first downbeat.")]
    [SerializeField] private float gridOffset = 0.3f;

    private float BarLength => 60f / bpm * beatsPerBar;

    private Button forLightButton;
    private Button forLightBuilUpButton;

    private bool pendingBuildUp;
    private bool isLoopingMain;
    private bool isLoopingBattle;
    private float lastTime;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        forLightButton = root.Q<Button>("ForLight");
        forLightButton.clicked += PlayForLight;

        forLightBuilUpButton = root.Q<Button>("ForLightBuildUp");
        forLightBuilUpButton.clicked += RequestBuildUp;
    }

    void OnDisable()
    {
        if (forLightButton != null)
            forLightButton.clicked -= PlayForLight;

        if (forLightBuilUpButton != null)
            forLightBuilUpButton.clicked -= RequestBuildUp;
    }

    private void PlayForLight()
    {
        audioSource.clip = mainLoopClip;
        audioSource.loop = false;
        audioSource.time = loopStart;
        audioSource.Play();

        pendingBuildUp = false;
        isLoopingMain = true;
        isLoopingBattle = false;
        lastTime = loopStart;
    }

    private void RequestBuildUp()
    {
        if (audioSource.isPlaying)
        {
            Debug.Log("trigger at build up");
            pendingBuildUp = true;
        }
    }

    void Update()
    {
        if (!audioSource.isPlaying)
        {
            return;
        }

        float currentTime = audioSource.time;
        if (pendingBuildUp && MarkerCrossed(lastTime, currentTime))
        {
            Debug.Log("trigger at update");
            audioSource.time = buildUpJumpTo;
            pendingBuildUp = false;
            isLoopingMain = false;
            lastTime = buildUpJumpTo;
            return;
        }
        if (isLoopingMain && currentTime >= loopEnd)
        {
            audioSource.time = loopStart;
            lastTime = loopStart;
            return;
        }

        if (!isLoopingMain && battleClip != null && audioSource.clip != battleClip && currentTime >= buildUpEnd)
        {
            Debug.Log("trigger at battle swap");
            audioSource.clip = battleClip;
            audioSource.loop = false;
            audioSource.time = battleLoopStart;
            audioSource.Play();
            isLoopingBattle = true;
            lastTime = battleLoopStart;
            return;
        }

        if (isLoopingBattle && currentTime >= battleLoopEnd)
        {
            audioSource.time = battleLoopStart;
            lastTime = battleLoopStart;
            return;
        }

        lastTime = currentTime;
    }

    private bool MarkerCrossed(float prev, float curr)
    {
        if (curr >= prev)
        {
            return AnyMarkerIn(prev, curr);
        }
        return AnyMarkerIn(prev, loopEnd) || AnyMarkerIn(loopStart, curr);
    }

    private bool AnyMarkerIn(float lo, float hi)
    {
        // Smallest bar boundary B such that B >= lo
        float bar;
        if (lo <= gridOffset)
            bar = gridOffset;
        else
            bar = gridOffset + Mathf.Ceil((lo - gridOffset) / BarLength) * BarLength;

        return bar < hi;
    }
}
