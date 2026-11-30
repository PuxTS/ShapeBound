using System.Collections.Generic;
using UnityEngine;

public enum PlayerSoundType
{
    Walking,
    SlingshotAiming,
    Bouncing,
    ShapeSwitch,
    SlingshotLaunch
}

[CreateAssetMenu(menuName = "Player/Player Audio Data", fileName = "PlayerAudioData")]
public class PlayerAudioData : ScriptableObject
{
    private static readonly IReadOnlyList<AudioClip> EmptySounds = new AudioClip[0];

    [Header("Walking")]
    [SerializeField] private List<AudioClip> walkingSounds = new List<AudioClip>();

    [Header("Slingshot Aiming")]
    [SerializeField] private List<AudioClip> slingshotAimingSounds = new List<AudioClip>();

    [Header("Slingshot Launch")]
    [SerializeField] private List<AudioClip> slingshotLaunchSounds = new List<AudioClip>();

    [Header("Bouncing")]
    [SerializeField] private List<AudioClip> bouncingSounds = new List<AudioClip>();

    [Header("Shape Switch")]
    [SerializeField] private List<AudioClip> shapeSwitchSounds = new List<AudioClip>();

    public IReadOnlyList<AudioClip> GetSounds(PlayerSoundType soundType)
    {
        List<AudioClip> sounds;

        switch (soundType)
        {
            case PlayerSoundType.Walking:
                sounds = walkingSounds;
                break;
            case PlayerSoundType.SlingshotAiming:
                sounds = slingshotAimingSounds;
                break;
            case PlayerSoundType.SlingshotLaunch:
                sounds = slingshotLaunchSounds;
                break;
            case PlayerSoundType.Bouncing:
                sounds = bouncingSounds;
                break;
            case PlayerSoundType.ShapeSwitch:
                sounds = shapeSwitchSounds;
                break;
            default:
                return EmptySounds;
        }

        return sounds ?? EmptySounds;
    }
}
