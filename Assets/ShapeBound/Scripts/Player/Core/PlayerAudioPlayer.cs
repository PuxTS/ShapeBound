using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(InputReader), typeof(PlayerGroundCheck), typeof(PlayerLauncher))]
[RequireComponent(typeof(PlayerFormHandler))]
public class PlayerAudioPlayer : MonoBehaviour
{
    [SerializeField] private PlayerAudioData audioData;
    [SerializeField, Min(0.05f)] private float walkingStepInterval = 0.35f;
    [SerializeField, Range(0.01f, 0.5f)] private float pitchVariation = 0.08f;

    private AudioSource audioSource;
    private InputReader input;
    private PlayerGroundCheck ground;
    private PlayerLauncher launcher;
    private PlayerFormHandler form;

    private float nextWalkingSoundTime;
    private float basePitch;
    private float previousPitch;
    private bool hasPreviousPitch;
    private bool hasPreviousForm;
    private ShapeForm previousForm;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        basePitch = Mathf.Max(0.1f, Mathf.Abs(audioSource.pitch));

        input = GetComponent<InputReader>();
        ground = GetComponent<PlayerGroundCheck>();
        launcher = GetComponent<PlayerLauncher>();
        form = GetComponent<PlayerFormHandler>();
    }

    private void OnEnable()
    {
        launcher.ChargeStarted += HandleChargeStarted;
        launcher.Launched += HandleLaunched;
        form.OnFormChanged += HandleFormChanged;
    }

    private void OnDisable()
    {
        launcher.ChargeStarted -= HandleChargeStarted;
        launcher.Launched -= HandleLaunched;
        form.OnFormChanged -= HandleFormChanged;
    }

    private void Update()
    {
        bool isWalking = ground.IsGrounded
                         && !launcher.IsCharging
                         && !launcher.IsRecovering
                         && Mathf.Abs(input.MoveInput) > 0.01f;

        if (!isWalking)
        {
            nextWalkingSoundTime = 0f;
            return;
        }

        if (Time.time < nextWalkingSoundTime)
            return;

        PlaySound(PlayerSoundType.Walking);
        nextWalkingSoundTime = Time.time + Mathf.Max(0.05f, walkingStepInterval);
    }

    private void HandleChargeStarted()
    {
        PlaySound(PlayerSoundType.SlingshotAiming);
    }

    private void HandleLaunched()
    {
        PlaySound(PlayerSoundType.SlingshotLaunch);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);
            float impactSpeed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal));
            if (impactSpeed > 0.1f)
            {
                PlaySound(PlayerSoundType.Bouncing);
                return;
            }
        }
    }

    private void HandleFormChanged(ShapeForm newForm)
    {
        if (hasPreviousForm && previousForm != newForm)
            PlaySound(PlayerSoundType.ShapeSwitch);

        previousForm = newForm;
        hasPreviousForm = true;
    }

    private void PlaySound(PlayerSoundType soundType)
    {
        if (audioData == null)
            return;

        IReadOnlyList<AudioClip> clips = audioData.GetSounds(soundType);
        if (clips.Count == 0)
            return;

        int startIndex = Random.Range(0, clips.Count);
        for (int i = 0; i < clips.Count; i++)
        {
            AudioClip clip = clips[(startIndex + i) % clips.Count];
            if (clip == null)
                continue;

            PlayAtRandomPitch();
            audioSource.PlayOneShot(clip);
            return;
        }
    }

    private void PlayAtRandomPitch()
    {
        float variation = Mathf.Clamp(pitchVariation, 0.01f, 0.5f);
        float minPitch = basePitch * (1f - variation);
        float maxPitch = basePitch * (1f + variation);
        float pitch = Random.Range(minPitch, maxPitch);

        if (hasPreviousPitch && Mathf.Approximately(pitch, previousPitch))
            pitch = Mathf.Approximately(pitch, minPitch) ? maxPitch : minPitch;

        audioSource.pitch = pitch;
        previousPitch = pitch;
        hasPreviousPitch = true;
    }
}
