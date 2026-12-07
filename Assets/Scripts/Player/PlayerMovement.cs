using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private const float LaneLimit = 2.99f;
    public float touchSpeed = 1f;
    public float keyboardSpeed = 10f;
    private float movementSensitivity = Prefs.DefaultTouchSensitivity;
    private Touch theTouch;
    private bool hasLoggedInvalidMovement;

    private void Awake()
    {
        ApplySensitivity(Prefs.GetTouchSensitivity());
    }

    internal void ApplySensitivity(float sensitivity)
    {
        movementSensitivity = Mathf.Clamp(sensitivity, Prefs.MinimumTouchSensitivity, Prefs.MaximumTouchSensitivity);
    }

    private void Update()
    {
        float moveDelta = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            moveDelta -= keyboardSpeed * Time.deltaTime;
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            moveDelta += keyboardSpeed * Time.deltaTime;
        }

        if (Input.touchCount > 0)
        {
            theTouch = Input.GetTouch(0);
            if (theTouch.phase == TouchPhase.Moved || theTouch.phase == TouchPhase.Stationary)
            {
                // Normalize by screen width for DPI-independent dragging with user sensitivity
                float sensitivity = movementSensitivity;
                float screenFactor = 1080f / Mathf.Max(1f, Screen.width);
                if (IsFinite(sensitivity))
                {
                    moveDelta += theTouch.deltaPosition.x * touchSpeed * sensitivity * screenFactor * Time.deltaTime * 5f;
                }
                else
                {
                    LogInvalidMovementOnce("Touch sensitivity was not finite; movement input was ignored.");
                }
            }
        }

        float currentX = transform.position.x;
        float safeX = CalculateSafeX(currentX, moveDelta, movementSensitivity, out bool rejectedInput);
        if (rejectedInput)
        {
            LogInvalidMovementOnce("Movement input or player position was not finite; movement input was ignored.");
        }

        if (safeX != currentX)
        {
            transform.position = new Vector3(safeX, transform.position.y, transform.position.z);
        }
    }

    internal static float CalculateSafeX(float currentX, float movementDelta, float sensitivity, out bool rejectedInput)
    {
        rejectedInput = !IsFinite(currentX) || !IsFinite(movementDelta) || !IsFinite(sensitivity);
        float safeCurrentX = IsFinite(currentX) ? currentX : 0f;
        float safeDelta = IsFinite(movementDelta) && IsFinite(sensitivity) ? movementDelta : 0f;
        float candidateX = safeCurrentX + safeDelta;
        if (!IsFinite(candidateX))
        {
            candidateX = safeCurrentX;
            rejectedInput = true;
        }

        // The value is checked above before it reaches Mathf.Clamp.
        return Mathf.Clamp(candidateX, -LaneLimit, LaneLimit);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void LogInvalidMovementOnce(string message)
    {
        if (hasLoggedInvalidMovement)
            return;
        hasLoggedInvalidMovement = true;
        Debug.LogWarning(message, this);
    }
}
