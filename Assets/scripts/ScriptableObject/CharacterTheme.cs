using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterTheme", menuName = "Audio/Character Theme", order = 0)]
public class CharacterTheme : ScriptableObject
{
    [Header("Identity")]
    public string characterName;
    [Tooltip("UXML name attribute of the button that starts this theme. e.g., 'ForLight'")]
    public string mainButtonName;

    [Header("Main Loop")]
    public AudioClip mainLoopClip;
    public float loopStart = 0f;
    public float loopEnd = 26f;

    [Header("Tempo / Bar Grid")]
    public float bpm = 164f;
    public int beatsPerBar = 4;
    public float gridOffset = 0f;

    [Header("Build-Up Paths (one per battle button)")]
    public BuildUpPath[] buildUpPaths;

    public float BarLength => 60f / bpm * beatsPerBar;

    [Serializable]
    public class BuildUpPath
    {
        [Tooltip("UXML name attribute of the build-up button, e.g., 'Battle1'")]
        public string buttonName = "Battle1";

        public float buildUpJumpTo = 27f;
        public float buildUpEnd = 40f;

        [Tooltip("Leave null to skip the battle swap.")]
        public AudioClip battleClip;
        public float battleLoopStart = 0f;
        public float battleLoopEnd = 60f;
    }
}
