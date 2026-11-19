using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float touchSpeed = 1f;
    public float keyboardSpeed = 10f;
    private Touch theTouch;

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
                // Normalize by screen width for DPI-independent dragging
                float screenFactor = 1080f / Mathf.Max(1f, Screen.width);
                moveDelta += theTouch.deltaPosition.x * touchSpeed * screenFactor * Time.deltaTime * 5f;
            }
        }

        if (Mathf.Abs(moveDelta) > 0.0001f)
        {
            transform.Translate(Vector3.right * moveDelta);
        }

        // Strictly enforce lane boundary clamp [-2.99f, 2.99f]
        float clampedX = Mathf.Clamp(transform.position.x, -2.99f, 2.99f);
        if (transform.position.x != clampedX)
        {
            transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
        }
    }
}
