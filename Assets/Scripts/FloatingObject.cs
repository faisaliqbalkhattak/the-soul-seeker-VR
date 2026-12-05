using UnityEngine;

public class FloatingObject : MonoBehaviour
{
    public bool floatUpDown = true;
    public float floatHeight = 0.12f;
    public float floatSpeed = 1.2f;

    public bool rotateObject = false;
    public Vector3 rotationSpeed = new Vector3(0f, 35f, 0f);

    public bool gentleSway = false;
    public float swayAngle = 2.0f;
    public float swaySpeed = 1.0f;

    private Vector3 startPos;
    private Quaternion startRot;
    private float timeOffset;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
        timeOffset = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        float t = Time.time + timeOffset;

        if (floatUpDown)
        {
            float y = Mathf.Sin(t * floatSpeed) * floatHeight;
            transform.localPosition = startPos + new Vector3(0f, y, 0f);
        }

        if (gentleSway)
        {
            float rx = Mathf.Sin(t * swaySpeed) * swayAngle;
            float rz = Mathf.Cos(t * swaySpeed * 0.8f) * (swayAngle * 0.7f);
            transform.localRotation = startRot * Quaternion.Euler(rx, 0f, rz);
        }

        if (rotateObject)
        {
            transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}
