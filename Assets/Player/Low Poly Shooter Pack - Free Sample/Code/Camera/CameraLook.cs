// Copyright 2021, Infima Games. All Rights Reserved.

using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    /// <summary>
    /// Camera Look. Handles the rotation of the camera.
    /// </summary>
    public class CameraLook : MonoBehaviour
    {
        #region FIELDS SERIALIZED
        
        [Header("Settings")]
        
        [Tooltip("Sensitivity when looking around.")]
        [SerializeField]
        private Vector2 sensitivity = new Vector2(1, 1);

        [Tooltip("Minimum and maximum up/down rotation angle the camera can have.")]
        [SerializeField]
        private Vector2 yClamp = new Vector2(-60, 60);

        [Tooltip("Should the look rotation be interpolated?")]
        [SerializeField]
        private bool smooth;

        [Tooltip("The speed at which the look rotation is interpolated.")]
        [SerializeField]
        private float interpolationSpeed = 25.0f;
        
        #endregion
        
        #region FIELDS
        
        /// <summary>
        /// Player Character.
        /// </summary>
        private CharacterBehaviour playerCharacter;
        /// <summary>
        /// The player character's rigidbody component.
        /// </summary>
        private Rigidbody playerCharacterRigidbody;

        /// <summary>
        /// Camera pitch (rotation around X axis).
        /// </summary>
        private float pitch = 0f;

        /// <summary>
        /// Yaw (rotation around Y axis) of the player.
        /// </summary>
        private float yaw = 0f;

        #endregion
        
        #region UNITY

        private void Awake()
        {
            // Get Player Character
            playerCharacter = ServiceLocator.Current.Get<IGameModeService>().GetPlayerCharacter();
            playerCharacterRigidbody = playerCharacter.GetComponent<Rigidbody>();
        }

        private void Start()
        {
            // Initialize pitch and yaw
            Vector3 euler = transform.localRotation.eulerAngles;
            pitch = euler.x;
            yaw = playerCharacter.transform.rotation.eulerAngles.y;
        }

        private void LateUpdate()
        {
            // Get input
            Vector2 input = playerCharacter.IsCursorLocked() ? playerCharacter.GetInputLook() : Vector2.zero;
            input *= sensitivity;

            // Update yaw and pitch
            yaw += input.x;
            pitch -= input.y; // Invert Y

            // Clamp pitch
            pitch = Mathf.Clamp(pitch, yClamp.x, yClamp.y);

            // Calculate rotations
            Quaternion targetCameraRotation = Quaternion.Euler(pitch, 0f, 0f);
            Quaternion targetPlayerRotation = Quaternion.Euler(0f, yaw, 0f);

            if (smooth)
            {
                // Smooth interpolation
                transform.localRotation = Quaternion.Slerp(transform.localRotation, targetCameraRotation, Time.deltaTime * interpolationSpeed);
                playerCharacterRigidbody.MoveRotation(Quaternion.Slerp(playerCharacterRigidbody.rotation, targetPlayerRotation, Time.deltaTime * interpolationSpeed));
            }
            else
            {
                // Direct rotation
                transform.localRotation = targetCameraRotation;
                playerCharacterRigidbody.MoveRotation(targetPlayerRotation);
            }
        }

        #endregion
    }
}