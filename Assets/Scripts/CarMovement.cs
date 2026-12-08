using System;
using UnityEngine;
using YawVR;

/// <summary>
/// Basic rally car controller using four WheelColliders.
/// Features: AWD/FWD/RWD toggle, speed-sensitive steering, braking,
/// anti-roll bars, downforce, wheel mesh syncing (with left-side flip),
/// and animated steering wheel + speedometer needle.
/// Input comes from an InputReader (MoveEvent: x = steering, y = throttle/brake).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class RallyCarController : MonoBehaviour
{
    /// <summary>All the handling values that change with the assist level.</summary>
    [Serializable]
    public class AssistPreset
    {
        [Tooltip("Sideways grip of the rear tyres. Higher than front (1.0) = car pushes wide instead of spinning.")]
        public float rearSidewaysStiffness;
        [Tooltip("Sideways grip kept once a tyre slides past its peak (1 = no drop-off). Higher = easier to catch slides.")]
        [Range(0.5f, 1f)] public float sidewaysGripAfterPeak;
        [Tooltip("Forward slip at which traction control cuts torque (friction peak is 0.4; above ~0.5 = effectively off).")]
        public float tcSlipThreshold;
        [Tooltip("Sideways slip on a driven wheel at which traction control cuts torque (~1 = effectively off).")]
        public float tcSideSlipThreshold;
        [Tooltip("How hard traction control cuts torque once sideways slip passes the threshold.")]
        public float tcSideSlipCut;
        [Tooltip("How strongly the car resists spinning once it slides. 0 = off.")]
        public float stabilityAssist;
        [Tooltip("Slide angle (deg) where the stability assist starts, and where it reaches full strength.")]
        public Vector2 stabilityAssistAngles;
        [Tooltip("How fast throttle ramps up to full (per second). 2.5 = 0.4 s from 0 to full.")]
        public float throttleRiseRate;

        public AssistPreset(float rearStiffness, float gripAfterPeak, float tcSlip, float tcSideSlip, float tcSideCut,
                            float stability, Vector2 stabilityAngles, float throttleRise)
        {
            rearSidewaysStiffness = rearStiffness;
            sidewaysGripAfterPeak = gripAfterPeak;
            tcSlipThreshold = tcSlip;
            tcSideSlipThreshold = tcSideSlip;
            tcSideSlipCut = tcSideCut;
            stabilityAssist = stability;
            stabilityAssistAngles = stabilityAngles;
            throttleRiseRate = throttleRise;
        }

        public static AssistPreset Lerp(AssistPreset a, AssistPreset b, float t) => new AssistPreset(
            Mathf.Lerp(a.rearSidewaysStiffness, b.rearSidewaysStiffness, t),
            Mathf.Lerp(a.sidewaysGripAfterPeak, b.sidewaysGripAfterPeak, t),
            Mathf.Lerp(a.tcSlipThreshold, b.tcSlipThreshold, t),
            Mathf.Lerp(a.tcSideSlipThreshold, b.tcSideSlipThreshold, t),
            Mathf.Lerp(a.tcSideSlipCut, b.tcSideSlipCut, t),
            Mathf.Lerp(a.stabilityAssist, b.stabilityAssist, t),
            Vector2.Lerp(a.stabilityAssistAngles, b.stabilityAssistAngles, t),
            Mathf.Lerp(a.throttleRiseRate, b.throttleRiseRate, t));
    }

    [Header("Assist Level")]
    [Tooltip("0 = Pro (no assists), 0.4 = Baseline (default tune), 1 = Beginner (first time in VR). Can be changed live.")]
    [Range(0f, 1f)] [SerializeField] private float assistLevel = BaselineLevel;
    [Tooltip("Values at assist level 0: no traction control, no stability assist, neutral tyres.")]
    [SerializeField] private AssistPreset proPreset =
        new AssistPreset(1.0f, 0.75f, 0.5f, 1.0f, 2f, 0f, new Vector2(20f, 45f), 5f);
    [Tooltip("Values at assist level 0.4: slides allowed, help only on big ones.")]
    [SerializeField] private AssistPreset baselinePreset =
        new AssistPreset(1.07f, 0.8f, 0.25f, 0.35f, 2f, 2f, new Vector2(12f, 35f), 2.5f);
    [Tooltip("Values at assist level 1: very hard to get the car out of line.")]
    [SerializeField] private AssistPreset beginnerPreset =
        new AssistPreset(1.3f, 0.9f, 0.2f, 0.12f, 5f, 3f, new Vector2(4f, 20f), 2f);

    private const float BaselineLevel = 0.4f;

    [Header("Input")]
    [SerializeField] private InputReader inputReader;

    [Header("Wheel Colliders")]
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider rearLeft;
    [SerializeField] private WheelCollider rearRight;

    [Header("Wheel Meshes")]
    [SerializeField] private Transform frontLeftMesh;
    [SerializeField] private Transform frontRightMesh;
    [SerializeField] private Transform rearLeftMesh;
    [SerializeField] private Transform rearRightMesh;

    [Header("Wheel Mesh Offsets")]
    [Tooltip("Extra rotation applied to the LEFT wheel meshes so they face outward. Tweak live in play mode.")]
    [SerializeField] private Vector3 leftWheelRotationOffset = new Vector3(0f, 180f, 0f);

    [Header("Drivetrain")]
    [SerializeField] private bool driveFront = true;    // both true = AWD
    [SerializeField] private bool driveRear = true;
    [Tooltip("Max total wheel torque at launch (Nm), split across driven wheels. Limits low-speed punch.")]
    [SerializeField] private float maxWheelTorque = 2600f;
    [Tooltip("Engine power in kW. Above low speed, drive force = power / speed, like a real car.")]
    [SerializeField] private float enginePowerKw = 110f;
    [SerializeField] private float maxSpeedKmh = 160f;
    [Tooltip("Torque fades out smoothly from this fraction of max speed up to max speed.")]
    [Range(0.5f, 1f)] [SerializeField] private float topSpeedFadeStart = 0.85f;
    [SerializeField] private float maxReverseSpeedKmh = 30f;
    [Tooltip("Brake torque on the driven wheels when off the throttle (Nm, total).")]
    [SerializeField] private float engineBrakeTorque = 500f;

    [Header("Resistance")]
    [Tooltip("Aerodynamic drag: F = coefficient * v^2.")]
    [SerializeField] private float dragCoefficient = 0.42f;
    [Tooltip("Rolling resistance as a fraction of the car's weight.")]
    [SerializeField] private float rollingResistance = 0.015f;

    [Header("Throttle & Tyres (not affected by assist level)")]
    [Tooltip("How fast throttle drops when released (per second).")]
    [SerializeField] private float throttleFallRate = 8f;
    [Tooltip("Sideways grip of the front tyres.")]
    [SerializeField] private float frontSidewaysStiffness = 1.0f;

    [Header("Brakes")]
    [Tooltip("Total brake torque across all four wheels (Nm).")]
    [SerializeField] private float totalBrakeTorque = 7000f;
    [Tooltip("Share of brake torque on the front axle.")]
    [Range(0f, 1f)] [SerializeField] private float frontBrakeBias = 0.6f;
    [SerializeField] private bool abs = true;
    [Tooltip("Forward slip at which ABS releases the brake (friction curve peak is 0.4).")]
    [SerializeField] private float absSlipThreshold = 0.3f;
    [Tooltip("Fraction of brake torque kept while ABS is releasing.")]
    [Range(0f, 1f)] [SerializeField] private float absReleaseFactor = 0.3f;

    [Header("Steering (front wheels)")]
    [SerializeField] private float maxSteerAngle = 30f;       // real wheel angle at low speed
    [SerializeField] private float highSpeedSteerAngle = 8f;  // real wheel angle at max speed
    [SerializeField] private float steerSpeed = 6f;           // how fast wheels turn toward target angle

    [Header("Stability")]
    [SerializeField] private Vector3 centerOfMass = new Vector3(0f, -0.4f, 0.1f);
    [SerializeField] private float antiRollForce = 6000f;
    [Tooltip("Downforce = coefficient * v^2 (N). 2.3 gives ~2600 N (~18% of car weight) at 120 km/h.")]
    [SerializeField] private float downforceCoefficient = 2.3f;
    [Tooltip("Height (m) above the bottom of the wheel where tyre forces act. Higher = less body roll. Applied to all wheels on start.")]
    [SerializeField] private float wheelForceAppPointDistance = 0.25f;

    [Header("Visual Animations")]
    [SerializeField] private Transform steeringWheel;
    [Tooltip("Visual steering wheel turns this many times the real wheel angle (30 deg wheels x 3 = 90 deg).")]
    [SerializeField] private float steeringWheelRatio = 3f;
    [SerializeField] private Transform speedometerNeedle;
    [SerializeField] private float speedometerMaxKmh = 200f;
    [Tooltip("Needle Z rotation at 0 km/h and at the speedometer max. Adjust to match your model.")]
    [SerializeField] private float needleAngleAtZero = 135f;
    [SerializeField] private float needleAngleAtMax = -135f;

    [Header("Scripts")]
    [SerializeField] private TrafficLight trafficLight;

    private Rigidbody rb;
    private Vector2 moveInput;
    private float steerInput, throttleInput;
    private float currentSteerAngle;
    private float smoothedThrottle;
    private AssistPreset assist;
    private float appliedAssistLevel = -1f;

    public float SpeedKmh => rb.linearVelocity.magnitude * 3.6f;

    // Read by the spectator HUD
    public float ThrottleInput => throttleInput;   // smoothed, -1..1
    public float SteerInput => steerInput;         // -1..1
    public bool IsBraking { get; private set; }

    /// <summary>0 = Pro, 0.4 = Baseline, 1 = Beginner. Safe to change at runtime (e.g. from a menu).</summary>
    public float AssistLevel
    {
        get => assistLevel;
        set => assistLevel = Mathf.Clamp01(value);
    }

    private void OnEnable()
    {
        inputReader.EnablePlayerInput();
        inputReader.MoveEvent += OnMove;
    }

    private void OnDisable()
    {
        inputReader.MoveEvent -= OnMove;
        OnMove(Vector2.zero); // don't leave the car with throttle held
    }

    private void OnMove(Vector2 moveInput)
    {
        this.moveInput = moveInput;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMass;

        // Applies to all wheels on this rigidbody: more sub-steps at speed = more stable handling
        frontLeft.ConfigureVehicleSubsteps(5f, 12, 15);

        foreach (var wheel in new[] { frontLeft, frontRight, rearLeft, rearRight })
            wheel.forceAppPointDistance = wheelForceAppPointDistance;

        UpdateAssists();
    }

    // Blends Pro -> Baseline -> Beginner presets and applies tyre grip. Only does work when the level changes.
    private void UpdateAssists()
    {
        if (Mathf.Approximately(assistLevel, appliedAssistLevel)) return;
        appliedAssistLevel = assistLevel;

        assist = assistLevel <= BaselineLevel
            ? AssistPreset.Lerp(proPreset, baselinePreset, assistLevel / BaselineLevel)
            : AssistPreset.Lerp(baselinePreset, beginnerPreset, (assistLevel - BaselineLevel) / (1f - BaselineLevel));

        SetSidewaysGrip(frontLeft, frontSidewaysStiffness);
        SetSidewaysGrip(frontRight, frontSidewaysStiffness);
        SetSidewaysGrip(rearLeft, assist.rearSidewaysStiffness);
        SetSidewaysGrip(rearRight, assist.rearSidewaysStiffness);
    }

    private void SetSidewaysGrip(WheelCollider wheel, float stiffness)
    {
        WheelFrictionCurve f = wheel.sidewaysFriction;
        f.stiffness = stiffness;
        f.asymptoteValue = f.extremumValue * assist.sidewaysGripAfterPeak;
        wheel.sidewaysFriction = f;
    }

#if UNITY_EDITOR
    // Re-apply when presets are edited in the Inspector during play mode
    private void OnValidate() => appliedAssistLevel = -1f;
#endif

    private void Update()
    {
        steerInput = moveInput.x;

        UpdateWheelMeshes();
        UpdateSteeringWheel();
        UpdateSpeedometer();
    }

    private void FixedUpdate()
    {
        UpdateAssists();
        SmoothThrottle();
        ApplySteering();
        ApplyDrive();
        ApplyStabilityAssist();
        ApplyResistance();

        ApplyAntiRoll(frontLeft, frontRight);
        ApplyAntiRoll(rearLeft, rearRight);

        // Aero downforce grows with speed squared: little effect at low speed, real grip at high speed
        float speed = rb.linearVelocity.magnitude;
        rb.AddForce(-transform.up * downforceCoefficient * speed * speed);

        if (YawController.Instance != null)
            YawController.Instance.TrackerObject.SetRotation(transform.localEulerAngles);
    }

    // Ramp throttle up gradually (keyboard/controller input is all-or-nothing), release quickly
    private void SmoothThrottle()
    {
        float target = moveInput.y;

        // Braking (input against the direction of travel) stays instant
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        if (target * forwardSpeed < -0.5f)
        {
            smoothedThrottle = throttleInput = target;
            return;
        }

        bool increasing = Mathf.Abs(target) > Mathf.Abs(smoothedThrottle) && target * smoothedThrottle >= 0f;
        float rate = increasing ? assist.throttleRiseRate : throttleFallRate;
        smoothedThrottle = Mathf.MoveTowards(smoothedThrottle, target, rate * Time.fixedDeltaTime);
        throttleInput = smoothedThrottle;
    }

    // Damps yaw rotation once the car slides, so small slides don't turn into spins
    // and counter-steering doesn't overshoot into a slide the other way.
    private void ApplyStabilityAssist()
    {
        if (assist.stabilityAssist <= 0f) return;

        Vector3 flatVel = Vector3.ProjectOnPlane(rb.linearVelocity, transform.up);
        if (flatVel.magnitude < 3f) return;

        float slideAngle = Vector3.Angle(transform.forward, flatVel);
        if (slideAngle > 90f) slideAngle = 180f - slideAngle; // reversing
        float strength = Mathf.InverseLerp(assist.stabilityAssistAngles.x, assist.stabilityAssistAngles.y, slideAngle);
        if (strength <= 0f) return;

        float yawRate = Vector3.Dot(rb.angularVelocity, transform.up);
        rb.AddTorque(transform.up * (-yawRate * assist.stabilityAssist * strength), ForceMode.Acceleration);
    }

    private void ApplySteering()
    {
        // Less steering angle at high speed so the car isn't twitchy
        float speedFactor = Mathf.Clamp01(SpeedKmh / maxSpeedKmh);
        float targetAngle = steerInput * Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetAngle, steerSpeed * Time.fixedDeltaTime);

        frontLeft.steerAngle = currentSteerAngle;
        frontRight.steerAngle = currentSteerAngle;
    }

    private void ApplyDrive()
    {
        // If the traffic light is red, don't allow the car to move forward
        if (trafficLight != null && !trafficLight.GO) return;

        // Are we pressing the opposite direction to the way we're rolling? Then brake.
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        bool braking = throttleInput * forwardSpeed < -0.5f;
        IsBraking = braking;
        bool coasting = Mathf.Abs(throttleInput) < 0.05f;

        int drivenWheels = (driveFront ? 2 : 0) + (driveRear ? 2 : 0);

        float torquePerWheel = 0f;
        if (!braking && !coasting && drivenWheels > 0)
            torquePerWheel = throttleInput * GetDriveTorque(Mathf.Abs(forwardSpeed), throttleInput < 0f) / drivenWheels;

        float engineBrake = coasting && drivenWheels > 0 ? engineBrakeTorque / drivenWheels : 0f;
        float frontBrake = braking ? totalBrakeTorque * frontBrakeBias * 0.5f : 0f;
        float rearBrake = braking ? totalBrakeTorque * (1f - frontBrakeBias) * 0.5f : 0f;

        SetWheel(frontLeft, driveFront ? torquePerWheel : 0f, frontBrake + (driveFront ? engineBrake : 0f));
        SetWheel(frontRight, driveFront ? torquePerWheel : 0f, frontBrake + (driveFront ? engineBrake : 0f));
        SetWheel(rearLeft, driveRear ? torquePerWheel : 0f, rearBrake + (driveRear ? engineBrake : 0f));
        SetWheel(rearRight, driveRear ? torquePerWheel : 0f, rearBrake + (driveRear ? engineBrake : 0f));
    }

    // Total wheel torque available at this speed: torque-limited at launch, power-limited after,
    // fading smoothly to zero at the top speed instead of cutting off.
    private float GetDriveTorque(float speedMs, bool reverse)
    {
        float radius = rearLeft.radius;
        float powerForce = enginePowerKw * 1000f / Mathf.Max(speedMs, 1f);
        float torque = Mathf.Min(maxWheelTorque, powerForce * radius);

        float topSpeed = (reverse ? maxReverseSpeedKmh : maxSpeedKmh) / 3.6f;
        float fade = Mathf.InverseLerp(topSpeed, topSpeed * topSpeedFadeStart, speedMs);
        return torque * fade;
    }

    private void SetWheel(WheelCollider wheel, float motor, float brake)
    {
        if (wheel.GetGroundHit(out WheelHit hit))
        {
            float slip = Mathf.Abs(hit.forwardSlip);

            // ABS: let the wheel roll again when it starts to lock
            if (abs && brake > 0f && slip > absSlipThreshold)
                brake *= absReleaseFactor;

            // Traction control: cut torque progressively when the wheel spins up
            // or when the driven wheels start sliding sideways (power oversteer)
            if (motor != 0f)
            {
                if (slip > assist.tcSlipThreshold)
                    motor *= Mathf.Clamp01(1f - (slip - assist.tcSlipThreshold) * 4f);

                float sideSlip = Mathf.Abs(hit.sidewaysSlip);
                if (sideSlip > assist.tcSideSlipThreshold)
                    motor *= Mathf.Clamp01(1f - (sideSlip - assist.tcSideSlipThreshold) * assist.tcSideSlipCut);
            }
        }

        wheel.motorTorque = motor;
        wheel.brakeTorque = brake;
    }

    private void ApplyResistance()
    {
        Vector3 v = rb.linearVelocity;
        float speed = v.magnitude;
        if (speed < 0.1f) return;

        float drag = dragCoefficient * speed * speed;
        float rolling = rollingResistance * rb.mass * Physics.gravity.magnitude;
        rb.AddForce(-v / speed * (drag + rolling));
    }

    // Transfers load between left/right wheels on the same axle to reduce body roll
    private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
    {
        float travelL = 1f, travelR = 1f;

        bool groundedL = left.GetGroundHit(out WheelHit hitL);
        if (groundedL)
            travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius)
                      / left.suspensionDistance;

        bool groundedR = right.GetGroundHit(out WheelHit hitR);
        if (groundedR)
            travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius)
                      / right.suspensionDistance;

        float force = (travelL - travelR) * antiRollForce;

        if (groundedL)
            rb.AddForceAtPosition(left.transform.up * -force, left.transform.position);
        if (groundedR)
            rb.AddForceAtPosition(right.transform.up * force, right.transform.position);
    }

    private void UpdateWheelMeshes()
    {
        Quaternion leftOffset = Quaternion.Euler(leftWheelRotationOffset);

        SyncWheel(frontLeft, frontLeftMesh, leftOffset);
        SyncWheel(frontRight, frontRightMesh, Quaternion.identity);
        SyncWheel(rearLeft, rearLeftMesh, leftOffset);
        SyncWheel(rearRight, rearRightMesh, Quaternion.identity);
    }

    private static void SyncWheel(WheelCollider wheelCollider, Transform mesh, Quaternion offset)
    {
        if (mesh == null) return;
        wheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.SetPositionAndRotation(pos, rot * offset);
    }

    private void UpdateSteeringWheel()
    {
        if (steeringWheel == null) return;
        steeringWheel.localRotation = Quaternion.Euler(0f, 0f, -currentSteerAngle * steeringWheelRatio);
    }

    private void UpdateSpeedometer()
    {
        if (speedometerNeedle == null) return;
        float t = Mathf.Clamp01(SpeedKmh / speedometerMaxKmh);
        float angle = Mathf.Lerp(needleAngleAtZero, needleAngleAtMax, t);
        speedometerNeedle.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}