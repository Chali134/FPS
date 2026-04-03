// Copyright 2021, Infima Games. All Rights Reserved.

using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace InfimaGames.LowPolyShooterPack
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class MovementWithVisuals : MovementBehaviour
    {
        #region SERIALIZED FIELDS

        [Header("Audio Clips")]
        [SerializeField] private AudioClip audioClipWalking;
        [SerializeField] private AudioClip audioClipRunning;

        [Header("Speeds")]
        [SerializeField] private float speedWalking = 5.0f;
        [SerializeField] private float speedRunning = 9.0f;

        [Header("Jumping")]
        [SerializeField] private float jumpForce = 7.0f;
        [SerializeField] private float fallMultiplier = 2.5f;
        [SerializeField] private float lowJumpMultiplier = 2.0f;

        [Header("Bunny Hop Skill")]
        [SerializeField] private float bunnyHopMultiplierBase = 1.1f;
        [SerializeField] private float maxBunnyHopMultiplier = 2.5f;
        [SerializeField] private float bunnyHopDecaySpeed = 1.5f;

        [Header("Manual Jump Timing")]
        [SerializeField] private float jumpGraceTime = 0.25f;

        [Header("Auto Jump Key")]
        [SerializeField] private KeyCode autoJumpKey = KeyCode.BackQuote;

        [Header("Player Camera")]
        [SerializeField] private Transform playerCamera;

        [Header("Momentum Visuals")]
        [SerializeField] private Camera fpsCamera;
        [SerializeField] private float maxFOVBoost = 10f;
        [SerializeField] private float fovSpeed = 5f;

        [Header("Post Processing Effects")]
        [SerializeField] private PostProcessVolume postProcessVolume;
        [SerializeField] private float maxVignetteIntensity = 0.45f;
        [SerializeField] private float vignetteSmooth = 5f;

        #endregion

        #region PRIVATE FIELDS

        private Rigidbody rigidBody;
        private CapsuleCollider capsule;
        private AudioSource audioSource;

        private bool grounded;
        private bool lastJumpSuccessful = false;

        [HideInInspector] public float currentBunnyHopMultiplier = 1f;
        private float timeSinceGrounded = 0f;

        private CharacterBehaviour playerCharacter;
        private WeaponBehaviour equippedWeapon;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];

        private float originalFOV;
        private Vignette vignette;

        #endregion

        #region UNITY FUNCTIONS

        protected override void Awake()
        {
            playerCharacter = ServiceLocator.Current.Get<IGameModeService>().GetPlayerCharacter();
        }

        protected override void Start()
        {
            rigidBody = GetComponent<Rigidbody>();
            rigidBody.constraints = RigidbodyConstraints.FreezeRotation;

            capsule = GetComponent<CapsuleCollider>();

            audioSource = GetComponent<AudioSource>();
            audioSource.clip = audioClipWalking;
            audioSource.loop = true;

            if (playerCamera == null)
                playerCamera = Camera.main.transform;

            if (fpsCamera == null)
                fpsCamera = Camera.main;

            originalFOV = fpsCamera.fieldOfView;

            if (postProcessVolume != null)
                postProcessVolume.profile.TryGetSettings(out vignette);
        }

        private void OnCollisionStay()
        {
            Bounds bounds = capsule.bounds;
            Vector3 extents = bounds.extents;
            float radius = extents.x - 0.01f;

            Physics.SphereCastNonAlloc(bounds.center, radius, Vector3.down,
                groundHits, extents.y - radius * 0.5f, ~0, QueryTriggerInteraction.Ignore);

            if (!groundHits.Any(hit => hit.collider != null && hit.collider != capsule))
                return;

            for (var i = 0; i < groundHits.Length; i++)
                groundHits[i] = new RaycastHit();

            grounded = true;
            timeSinceGrounded = 0f;
        }

        protected override void FixedUpdate()
        {
            MoveCharacter();

            // Better jump physics
            if (Velocity.y < 0)
                Velocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
            else if (Velocity.y > 0 && !Input.GetKey(KeyCode.Space))
                Velocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;

            grounded = false;
            timeSinceGrounded += Time.fixedDeltaTime;
        }

        protected override void Update()
        {
            equippedWeapon = playerCharacter.GetInventory().GetEquipped();
            PlayFootstepSounds();

            HandleBunnyHop();
            UpdateMomentumVisuals();
        }

        #endregion

        #region METHODS

        private Vector3 Velocity
        {
            get => rigidBody.linearVelocity;
            set => rigidBody.linearVelocity = value;
        }

        private void MoveCharacter()
        {
            Vector2 frameInput = playerCharacter.GetInputMovement();
            var movement = new Vector3(frameInput.x, 0.0f, frameInput.y);

            float baseSpeed = playerCharacter.IsRunning() ? speedRunning : speedWalking;
            float finalSpeed = baseSpeed * currentBunnyHopMultiplier;

            movement *= finalSpeed;
            movement = transform.TransformDirection(movement);

            Velocity = new Vector3(movement.x, Velocity.y, movement.z);
        }

        private void PlayFootstepSounds()
        {
            if (grounded && rigidBody.linearVelocity.sqrMagnitude > 0.1f)
            {
                audioSource.clip = playerCharacter.IsRunning() ? audioClipRunning : audioClipWalking;
                if (!audioSource.isPlaying)
                    audioSource.Play();
            }
            else if (audioSource.isPlaying)
                audioSource.Pause();
        }

        private void Jump()
        {
            Velocity = new Vector3(Velocity.x, jumpForce, Velocity.z);
        }

        private void HandleBunnyHop()
        {
            bool autoKeyHeld = Input.GetKey(autoJumpKey);
            bool manualJumpPressed = Input.GetKeyDown(KeyCode.Space);

            if (grounded && (autoKeyHeld || (manualJumpPressed && timeSinceGrounded <= jumpGraceTime)))
            {
                Jump();
                ApplyBunnyHopReward();
            }
            else if (grounded)
            {
                lastJumpSuccessful = false;
                currentBunnyHopMultiplier = Mathf.Lerp(currentBunnyHopMultiplier, 1f, Time.deltaTime * bunnyHopDecaySpeed);
            }
        }

        private void ApplyBunnyHopReward()
        {
            if (lastJumpSuccessful)
            {
                currentBunnyHopMultiplier *= bunnyHopMultiplierBase + (currentBunnyHopMultiplier - 1f) * 0.15f;
                currentBunnyHopMultiplier = Mathf.Min(currentBunnyHopMultiplier, maxBunnyHopMultiplier);
            }
            else
            {
                currentBunnyHopMultiplier = bunnyHopMultiplierBase;
            }

            lastJumpSuccessful = true;
        }

        private void UpdateMomentumVisuals()
        {
            // FOV boost
            float targetFOV = originalFOV + (currentBunnyHopMultiplier - 1f) / (maxBunnyHopMultiplier - 1f) * maxFOVBoost;
            fpsCamera.fieldOfView = Mathf.Lerp(fpsCamera.fieldOfView, targetFOV, Time.deltaTime * fovSpeed);

            // Vignette effect
            if (vignette != null)
            {
                float t = (currentBunnyHopMultiplier - 1f) / (maxBunnyHopMultiplier - 1f);
                float targetIntensity = t * maxVignetteIntensity;
                vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetIntensity, Time.deltaTime * vignetteSmooth);
            }
        }

        #endregion
    }
}