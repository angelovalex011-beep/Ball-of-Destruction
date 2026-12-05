using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BouncyBallController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform ballMesh;
    [Tooltip("Fallback only. The launch reads Camera.main (the camera Cinemachine drives) when one exists.")]
    [SerializeField] private Transform cameraTransform;

    [Header("Movement & Bouncing")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float autoBounceForce = 6f;

    [Header("Rolling (Hold Ctrl)")]
    [Tooltip("Top speed while rolling.")]
    [SerializeField] private float rollSpeed = 9f;
    [Tooltip("How quickly the ball speeds up while rolling.")]
    [SerializeField] private float rollAcceleration = 25f;
    [Tooltip("How quickly the ball slows down when rolling with no input. Lower = coasts longer.")]
    [SerializeField] private float rollDeceleration = 8f;
    [Tooltip("World-space radius of the ball. Used so the visual spin matches the ground speed.")]
    [SerializeField] private float rollVisualRadius = 0.5f;
    [Tooltip("How fast the roll rotation resets to upright while charging a jump. Higher = snaps back faster.")]
    [SerializeField] private float rollResetSpeed = 14f;

    [Header("Ground Bouncing")]
    [Tooltip("How much speed is kept when landing hard on the ground. 1 = perfectly bouncy, 0.5 = loses half, 0 = no extra bounce.")]
    [SerializeField, Range(0f, 1.5f)] private float groundBounciness = 0.6f;
    [Tooltip("Minimum downward landing speed for the bigger bounce. Gentle hops below this use the normal auto bounce.")]
    [SerializeField] private float minGroundBounceSpeed = 8f;
    [Tooltip("Upper limit on how fast a ground bounce can send you up. Stops runaway bounces if bounciness is above 1.")]
    [SerializeField] private float maxGroundBounceSpeed = 20f;

    [Header("Air Control")]
    [SerializeField] private float airAcceleration = 40f;
    [SerializeField] private float airDeceleration = 30f;        // stopping speed after a normal bounce (no input)
    [SerializeField] private float launchCarryDeceleration = 1f; // slow drag while carrying a charged launch / wall bounce / hard landing

    [Header("Charge Jump")]
    [SerializeField] private float minChargeForce = 8f;
    [SerializeField] private float maxChargeForce = 18f;
    [SerializeField] private float maxChargeTime = 1.2f;
    [Tooltip("Off = launch sideways where the ball is facing. On = launch sideways where the camera is looking.")]
    [SerializeField] private bool useCameraDirection = true;
    [Tooltip("If true, you can still turn the ball with the movement keys while charging (to aim). It will not move.")]
    [SerializeField] private bool allowTurnWhileCharging = true;

    [Header("Launch Direction (Camera)")]
    [Tooltip("On = looking DOWN at the ball by X degrees launches you UP by X degrees. Off = looking down is clamped to Min Launch Angle.")]
    [SerializeField] private bool mirrorDownwardLook = true;
    [Tooltip("Extra degrees added to the launch angle.")]
    [SerializeField, Range(-45f, 45f)] private float pitchOffset = 0f;
    [Tooltip("Lowest launch angle allowed, so you always leave the ground.")]
    [SerializeField, Range(0f, 90f)] private float minLaunchAngle = 8f;
    [Tooltip("Highest launch angle allowed.")]
    [SerializeField, Range(0f, 90f)] private float maxLaunchAngle = 85f;
    [Tooltip("Prints the camera pitch and launch angle to the Console every time you launch.")]
    [SerializeField] private bool debugLogLaunchPitch = false;

    [Header("Wall Bouncing")]
    [Tooltip("How much speed is kept after hitting a wall. 1 = perfectly bouncy, 0.5 = loses half.")]
    [SerializeField, Range(0f, 1.5f)] private float wallBounciness = 0.8f;
    [Tooltip("Minimum speed into the wall required to bounce. Prevents jitter when just touching walls.")]
    [SerializeField] private float minWallBounceSpeed = 3f;
    [Tooltip("Seconds that input is ignored after a wall bounce so the bounce can play out.")]
    [SerializeField] private float bounceControlLockTime = 0.25f;

    [Header("Squash & Stretch Visuals")]
    [SerializeField] private float maxSquashY = 0.45f;
    [SerializeField] private float maxStretchY = 1.35f;
    [SerializeField] private float visualReturnSpeed = 12f;

    [Header("Impact Squish")]
    [Tooltip("How flat the ball gets at a full-force hit. 0.5 = squashed to half its size.")]
    [SerializeField, Range(0f, 0.9f)] private float impactMaxSquash = 0.5f;
    [Tooltip("Impact speed that gives the maximum squish. Slower hits squish less.")]
    [SerializeField] private float fullSquashSpeed = 12f;
    [Tooltip("Hits slower than this don't squish at all.")]
    [SerializeField] private float minImpactSquashSpeed = 1.5f;
    [Tooltip("Seconds for the squish to spring back to normal.")]
    [SerializeField] private float impactRecoverTime = 0.25f;

    private Rigidbody rb;
    private float currentChargeTime;
    private bool isGrounded;
    private bool isHoldingSpace;
    private bool isRolling;
    private bool wasRolling;
    private bool isCarryingLaunch;
    private float controlLockTimer;
    private Vector3 lastVelocity;
    private Vector3 targetScale = Vector3.one;

    // Visual roll orientation of the mesh (local to the ball)
    private Quaternion meshRoll = Quaternion.identity;

    // Impact squish state
    private float impactSquash;          // 0 = none, 1 = full squish (decays over time)
    private Vector3 impactNormal = Vector3.up;
    private bool wasImpactSquashing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Auto-assign Main Camera if left empty in the Inspector
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    void Start()
    {
        Cursor.visible = false;
    }

    // The camera Cinemachine is actually driving (Main Camera), with the Inspector reference as a fallback
    private Transform GetAimCamera()
    {
        if (Camera.main != null) return Camera.main.transform;
        return cameraTransform;
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        // Holding Ctrl = roll mode (no bouncing, no charging)
        isRolling = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;

        isHoldingSpace = Keyboard.current.spaceKey.isPressed && !isRolling;

        // Cancel any charge in progress if we start rolling
        if (isRolling)
        {
            currentChargeTime = 0f;
        }

        // 1. Handle Charging while holding Space
        if (isHoldingSpace)
        {
            currentChargeTime = Mathf.Clamp(currentChargeTime + Time.deltaTime, 0f, maxChargeTime);
            float chargeRatio = currentChargeTime / maxChargeTime;

            if (isGrounded)
            {
                float squashY = Mathf.Lerp(1f, maxSquashY, chargeRatio);
                float bulgeXZ = 1f + (1f - squashY) * 0.5f;
                targetScale = new Vector3(bulgeXZ, squashY, bulgeXZ);
            }
        }

        // 2. Launch on Release (not allowed while rolling)
        if (Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            if (isGrounded && !isRolling)
            {
                float chargeRatio = currentChargeTime / maxChargeTime;
                float launchSpeed = Mathf.Lerp(minChargeForce, maxChargeForce, chargeRatio);

                // Launch along the camera's pitch: charge = speed, camera = direction
                float angle = GetLaunchAngle();
                float angleRad = angle * Mathf.Deg2Rad;

                Vector3 launchDir = GetLaunchDirection();
                float horizontalSpeed = launchSpeed * Mathf.Cos(angleRad);
                float verticalSpeed = launchSpeed * Mathf.Sin(angleRad);

                Vector3 horizontalVelocity = launchDir * horizontalSpeed;

                ChargedLaunch(verticalSpeed, horizontalVelocity);

                // Cancel any leftover impact squish so it doesn't fight the stretch
                impactSquash = 0f;

                float stretchY = Mathf.Lerp(1.1f, maxStretchY, chargeRatio);
                float thinXZ = 1f - (stretchY - 1f) * 0.4f;
                ballMesh.localScale = new Vector3(thinXZ, stretchY, thinXZ);
            }

            currentChargeTime = 0f;
            targetScale = Vector3.one;
        }

        // 3. Smoothly return visual mesh to normal shape & keep bottom planted
        if (!isHoldingSpace || !isGrounded)
        {
            targetScale = Vector3.one;
        }

        ballMesh.localScale = Vector3.Lerp(ballMesh.localScale, targetScale, Time.deltaTime * visualReturnSpeed);

        float yOffset = (ballMesh.localScale.y - 1f) * 0.5f;
        ballMesh.localPosition = new Vector3(0f, yOffset, 0f);

        // 4. Visual rolling spin while rolling on the ground (and reset it while charging)
        UpdateRollVisual();

        // 5. Impact squish: overrides the visuals briefly after hitting something
        UpdateImpactSquish();
    }

    private void UpdateRollVisual()
    {
        // Charging a jump: smoothly reset the roll rotation so the squash looks clean
        if (isHoldingSpace && isGrounded)
        {
            meshRoll = Quaternion.Slerp(meshRoll, Quaternion.identity, Time.deltaTime * rollResetSpeed);
            return;
        }

        if (!isRolling || !isGrounded) return;

        Vector3 vel = rb.linearVelocity;
        Vector3 horizontalVel = new Vector3(vel.x, 0f, vel.z);
        float speed = horizontalVel.magnitude;
        if (speed < 0.01f) return;

        // Spin around the axis perpendicular to the travel direction
        Vector3 worldAxis = Vector3.Cross(Vector3.up, horizontalVel / speed);
        Vector3 localAxis = transform.InverseTransformDirection(worldAxis);

        float radius = Mathf.Max(0.01f, rollVisualRadius);
        float angleDeg = (speed * Time.deltaTime / radius) * Mathf.Rad2Deg;

        meshRoll = Quaternion.AngleAxis(angleDeg, localAxis) * meshRoll;
    }

    private void UpdateImpactSquish()
    {
        if (impactSquash > 0.001f)
        {
            wasImpactSquashing = true;
            impactSquash = Mathf.MoveTowards(impactSquash, 0f, Time.deltaTime / impactRecoverTime);

            // Ease so the squish snaps in hard and relaxes smoothly
            float eased = impactSquash * impactSquash * (3f - 2f * impactSquash);

            float squashAlong = 1f - eased * impactMaxSquash;      // flattened along the surface normal
            float bulge = 1f + (1f - squashAlong) * 0.5f;          // sideways bulge

            // Point the mesh's Y axis along the surface normal so it flattens against the wall
            ballMesh.rotation = Quaternion.FromToRotation(Vector3.up, impactNormal);
            ballMesh.localScale = new Vector3(bulge, squashAlong, bulge);

            // Shift toward the surface so the flat side stays touching it
            Vector3 worldOffset = impactNormal * ((squashAlong - 1f) * 0.5f);
            ballMesh.localPosition = transform.InverseTransformDirection(worldOffset);
        }
        else
        {
            // No squish active: show the mesh with its current roll orientation
            wasImpactSquashing = false;
            ballMesh.localRotation = meshRoll;
        }
    }

    private void TriggerImpactSquash(Collision collision, Vector3 normal)
    {
        // Speed of the hit along the surface normal
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
        if (impactSpeed < minImpactSquashSpeed) return;

        float strength = Mathf.Clamp01(impactSpeed / fullSquashSpeed);

        // Keep the stronger squish if two hits land close together
        if (strength >= impactSquash)
        {
            impactSquash = strength;
            impactNormal = normal;
        }
    }

    private void FixedUpdate()
    {
        if (Keyboard.current == null) return;

        Transform cam = GetAimCamera();
        if (cam == null) return;

        // Let go of Ctrl while on the ground: pop back into bouncing right away
        if (wasRolling && !isRolling && isGrounded)
        {
            isCarryingLaunch = false;
            Launch(autoBounceForce);
        }
        wasRolling = isRolling;

        bool isLocked = controlLockTimer > 0f;
        if (isLocked) controlLockTimer -= Time.fixedDeltaTime;

        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;

        // 1. Get flattened camera forward and right directions
        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        // 2. Calculate movement direction relative to camera
        Vector3 moveDir = (camForward * moveZ + camRight * moveX).normalized;
        bool hasInput = moveDir.sqrMagnitude > 0.001f;
        bool isCharging = isGrounded && isHoldingSpace;

        // 3. Apply horizontal velocity (skipped briefly after a wall bounce)
        if (!isLocked)
        {
            Vector3 vel = rb.linearVelocity;
            Vector3 horizontalVel = new Vector3(vel.x, 0f, vel.z);

            if (isCharging)
            {
                // Charging on the ground: no movement at all
                horizontalVel = Vector3.zero;
            }
            else if (isGrounded && isRolling)
            {
                // Rolling on the ground: accelerate toward the roll speed, coast to a stop with no input
                if (hasInput)
                {
                    horizontalVel = Vector3.MoveTowards(horizontalVel, moveDir * rollSpeed, rollAcceleration * Time.fixedDeltaTime);
                }
                else
                {
                    horizontalVel = Vector3.MoveTowards(horizontalVel, Vector3.zero, rollDeceleration * Time.fixedDeltaTime);
                }
            }
            else if (isGrounded)
            {
                // On the ground: direct control
                horizontalVel = moveDir * moveSpeed;
            }
            else
            {
                if (hasInput)
                {
                    // Steer in the air without killing launch momentum
                    float speedCap = Mathf.Max(moveSpeed, horizontalVel.magnitude);
                    horizontalVel += moveDir * (airAcceleration * Time.fixedDeltaTime);
                    horizontalVel = Vector3.ClampMagnitude(horizontalVel, speedCap);
                }
                else
                {
                    // No input: carry a charged launch / wall bounce / hard landing, but stop quickly after a normal bounce
                    float decel = isCarryingLaunch ? launchCarryDeceleration : airDeceleration;
                    horizontalVel = Vector3.MoveTowards(horizontalVel, Vector3.zero, decel * Time.fixedDeltaTime);
                }
            }

            rb.linearVelocity = new Vector3(horizontalVel.x, vel.y, horizontalVel.z);
        }

        // 4. Smoothly rotate player to face movement direction
        if (!isLocked && hasInput && (!isCharging || allowTurnWhileCharging))
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
        }

        // Remember our velocity going into the physics step, so a collision can reflect it
        lastVelocity = rb.linearVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount == 0) return;

        Vector3 normal = collision.GetContact(0).normal;

        // Squish on ANY hit (floor, wall, ceiling, props...)
        TriggerImpactSquash(collision, normal);

        // Ground / floor-like surface
        if (normal.y > 0.6f)
        {
            isGrounded = true;
            isCarryingLaunch = false; // landing ends the carried launch momentum

            if (isRolling)
            {
                // Rolling: no bounce at all, just land and keep rolling along the ground
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
            else if (isHoldingSpace)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
            else
            {
                // How fast we were falling into the floor just before landing
                float landingSpeed = Mathf.Max(0f, -lastVelocity.y);

                if (landingSpeed >= minGroundBounceSpeed && groundBounciness > 0f)
                {
                    // Hard landing: keep a share of the energy, like the wall bounce
                    float bounceUp = Mathf.Min(landingSpeed * groundBounciness, maxGroundBounceSpeed);
                    bounceUp = Mathf.Max(bounceUp, autoBounceForce); // never lower than a normal bounce

                    Vector3 keptHorizontal = new Vector3(lastVelocity.x, 0f, lastVelocity.z) * groundBounciness;

                    isGrounded = false;
                    isCarryingLaunch = true; // keep the horizontal momentum instead of stopping fast
                    rb.linearVelocity = new Vector3(keptHorizontal.x, bounceUp, keptHorizontal.z);
                }
                else
                {
                    Launch(autoBounceForce);
                }
            }
            return;
        }

        // Wall / ceiling / steep surface: bounce off it
        bool chargingOnGround = isGrounded && isHoldingSpace;
        if (chargingOnGround) return;

        // Rolling on the ground: don't bounce off walls, just roll into them
        if (isRolling && isGrounded) return;

        float impactSpeed = Vector3.Dot(lastVelocity, -normal);
        if (impactSpeed < minWallBounceSpeed) return;

        Vector3 reflected = Vector3.Reflect(lastVelocity, normal) * wallBounciness;
        rb.linearVelocity = reflected;

        controlLockTimer = bounceControlLockTime;
        isCarryingLaunch = true; // keep the bounce momentum instead of stopping fast
    }

    private void OnCollisionStay(Collision collision)
    {
        // Re-confirm ground contact (OnCollisionExit fires for walls too).
        // Ignore while moving upward so we don't cancel a launch.
        if (rb.linearVelocity.y > 0.1f) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.6f)
            {
                isGrounded = true;
                return;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }

    // Horizontal direction of the launch (ball facing, or camera facing)
    private Vector3 GetLaunchDirection()
    {
        Transform cam = GetAimCamera();
        Vector3 dir = (useCameraDirection && cam != null) ? cam.forward : transform.forward;

        // When the camera looks nearly straight down, its forward has almost no horizontal part,
        // so use the camera's up vector (the screen's "forward" along the ground) instead.
        if (useCameraDirection && cam != null)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.01f)
            {
                dir = cam.up;
            }
        }

        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f) return Vector3.zero;
        return dir.normalized;
    }

    // Launch angle in degrees above the ground, taken from the camera's pitch
    private float GetLaunchAngle()
    {
        Transform cam = GetAimCamera();
        if (cam == null) return minLaunchAngle;

        // Camera pitch: 0 = looking level, positive = looking up, negative = looking down
        float pitch = Mathf.Asin(Mathf.Clamp(cam.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

        // Looking down at the ball by X degrees launches up by X degrees
        float angle = mirrorDownwardLook ? Mathf.Abs(pitch) : pitch;
        angle = Mathf.Clamp(angle + pitchOffset, minLaunchAngle, maxLaunchAngle);

        if (debugLogLaunchPitch)
        {
            Debug.Log($"Launch: camera pitch = {pitch:F1}, launch angle = {angle:F1}");
        }

        return angle;
    }

    // Normal bounce: straight up, keeps whatever horizontal velocity it has
    private void Launch(float upwardForce)
    {
        isGrounded = false;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, upwardForce, rb.linearVelocity.z);
    }

    // Charged jump: sets both vertical and horizontal velocity
    private void ChargedLaunch(float upwardForce, Vector3 horizontalVelocity)
    {
        isGrounded = false;
        isCarryingLaunch = true;
        rb.linearVelocity = new Vector3(horizontalVelocity.x, upwardForce, horizontalVelocity.z);
    }
}