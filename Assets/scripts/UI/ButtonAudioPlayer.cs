using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ButtonAudioPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip mainLoopClip;

    [Tooltip("loop region start, in seconds")]
    [SerializeField] private float loopStart = 0f;

    [Tooltip("loop region end, in seconds. Playback wraps from here back to loopStart")]
    [SerializeField] private float loopEnd = 26f;

    [Tooltip("where to jump to when the build up")]
    [SerializeField] private float buildUpJumpTo = 27f;

    [Tooltip("Transition allowed position in seconds. the build-up jump waits until one of these is crossed")]
    [SerializeField] private float[] markers = { 0.3f, 1.7634f, 3.2268f, 4.6902f, 6.1537f, 7.6171f, 9.0805f, 10.5439f, 12.0073f, 13.4707f, 14.9341f, 16.3976f, 17.8610f, 19.3244f, 20.7878f, 22.2512f, 23.7146f, 25.1780f };

    private Button forLightButton;
    private Button forLightBuilUpButton;

    private bool pendingBuildUp;
    private bool isLoopingMain;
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
        for (int a = 0; a < markers.Length; a++)
        {
            float m = markers[a];
            if (m >= lo && m < hi)
            {
                return true;
            }
        }
        return false;

    }
}
