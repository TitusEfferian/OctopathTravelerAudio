using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ButtonAudioPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip forLightClip;

    private Button forLightButton;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        forLightButton = root.Q<Button>("ForLight");
        forLightButton.clicked += PlayForLight;
    }

    private void OnDisable()
    {
        if (forLightButton != null)
            forLightButton.clicked -= PlayForLight;
    }

    private void PlayForLight()
    {
        audioSource.PlayOneShot(forLightClip);
    }
}
